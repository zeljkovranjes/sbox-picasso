/// <summary>
/// Emotes and poses: plays them on your character and shows them to everyone.
/// - **Yours** (<see cref="Play"/>, <see cref="Hold"/>, <see cref="UsePose"/>, <see cref="Stop"/>): a
///   <see cref="PicassoPosePlayer"/> on your body; the weapon and chosen cosmetics hidden while it lasts (your
///   settings); a one-shot emote lets go at its end; walking or jumping stops it in play. Third person while it
///   plays, back to how you were after.
/// - **To others:** your <see cref="PicassoPoseState"/> goes to the host as one small text on each change
///   (<see cref="PicassoAppearanceNet.SendEmote"/>, paced by a token bucket: a burst of 4, then 2 a second, the last
///   one winning). The host meters each connection, checks the owner, size and shape, and writes the synced
///   <see cref="PicassoAppearanceNet.Emote"/>, which late joiners get with the object.
/// - **Theirs:** each frame at most one changed state is read for all players together; each player's body gets its
///   own player, hider and props (props only from games mounted here and models installed here, never an error
///   model). Recordings are driven only within <see cref="DriveReach"/> and on screen; a body switched to another
///   model gets it again.
/// - **Saved poses** per character (<see cref="Library"/>), your emote settings (<see cref="Prefs"/>), undo and redo
///   of what you play, hide and save (<see cref="Undo"/>, <see cref="Redo"/>), the workshop's pose API, and the emote
///   wheel and photo mode keys.
/// </summary>
public sealed class PicassoPoseSystem : GameObjectSystem
{
	public const float SendRate = 2f;
	public const float SendBurst = 4f;
	/// <summary>How far away (inches) another player's recorded emote is still driven bone by bone.</summary>
	public const float DriveReach = 3000f;
	const float ScanSeconds = 1f;
	// Walking faster than this (inches a second of wish) stops your emote in play
	const float MoveStops = 5f;

	PicassoEmoteCatalog _catalog = new PicassoEmoteCatalog();
	Dictionary<string, PicassoEmoteTrack> _tracks = new Dictionary<string, PicassoEmoteTrack>();
	Dictionary<string, PicassoPoseBody> _bodies = new Dictionary<string, PicassoPoseBody>();
	Dictionary<string, PicassoPoseFile> _aims = new Dictionary<string, PicassoPoseFile>();
	PicassoPosePlayer _mine = new PicassoPosePlayer();
	PicassoPoseHider _hider = new PicassoPoseHider();
	PicassoPoseProps _props = new PicassoPoseProps();
	PicassoPoseState _state = new PicassoPoseState();
	PicassoPosePrefs _prefs;
	PicassoPoseLibrary _library;
	string _libraryCharacter;
	PicassoUndoHistory _history = new PicassoUndoHistory();
	SkinnedModelRenderer _shownOn;
	Model _shownModel;
	string _shownState = "";
	bool _thirdPersonTaken;
	bool _thirdPersonWas;
	float _keepUntil = -1f;

	// Sending
	PicassoTokenBucket _pace = new PicassoTokenBucket( "", SendRate, SendBurst, 0.0 );
	string _sent = "";
	bool _pending;
	PicassoAppearanceNet _net;

	// The host's meter per connection
	PicassoTokenBuckets _meters = new PicassoTokenBuckets( SendRate, SendBurst + 2f );

	// Other players
	List<PicassoPoseRemote> _remotes = new List<PicassoPoseRemote>();
	float _scannedAt = -1000f;
	int _nextRemote;
	bool _partRegistered;
	PicassoEmoteWheelInput _wheel = new PicassoEmoteWheelInput();

	/// <summary>The emote wheel's key in play (its picked slot for the wheel panel).</summary>
	public PicassoEmoteWheelInput Wheel => _wheel;

	public PicassoPoseSystem( Scene scene ) : base( scene )
	{
		// Only in a game's scene: a reload in the editor can't carry a script listener across
		if ( scene.IsEditor ) return;
		Listen( GameObjectSystem.Stage.FinishUpdate, 20, Update, "PicassoPoses" );
	}

	public PicassoEmoteCatalog Catalog => _catalog;

	/// <summary>What you show now (don't change it: use the methods).</summary>
	public PicassoPoseState State => _state;

	/// <summary>Your body's player (the editor and photo mode drive it).</summary>
	public PicassoPosePlayer Mine => _mine;

	/// <summary>Your pose scene's props on your body.</summary>
	public PicassoPoseProps Props => _props;

	/// <summary>Bumps on every change of what you show, your settings or your saved poses.</summary>
	public int Changes { get; private set; }

	/// <summary>Your settings (read from disk the first time).</summary>
	public PicassoPosePrefs Prefs
	{
		get
		{
			if ( _prefs is null ) _prefs = PicassoPoseStore.ReadPrefs();
			return _prefs;
		}
	}

	/// <summary>The saved poses of the character you are now.</summary>
	public PicassoPoseLibrary Library
	{
		get
		{
			var character = Character;
			if ( _library is null || _libraryCharacter != character )
			{
				_library = PicassoPoseStore.ReadLibrary( character );
				_libraryCharacter = character;
			}
			return _library;
		}
	}

	/// <summary>Your body now, or null.</summary>
	public SkinnedModelRenderer Body => Scene.GetSystem<PicassoCharacterWatch>().Body;

	/// <summary>
	/// The renderer a pose drives for <paramref name="shown"/>: a worn model bone-merged onto the hidden citizen (Models,
	/// another player-model selector) takes its bones from that citizen every frame, overriding any of its own, so the
	/// citizen plays the pose and the model follows it as it follows walking; any other body itself.
	/// </summary>
	public static SkinnedModelRenderer Driven( SkinnedModelRenderer shown ) => shown.IsValid() && shown.BoneMergeTarget.IsValid() ? shown.BoneMergeTarget : shown;

	/// <summary>Your character's model path ("" while there is none).</summary>
	public string Character
	{
		get
		{
			var body = Body;
			return body.IsValid() && body.Model is not null ? body.Model.ResourcePath ?? "" : "";
		}
	}

	/// <summary>What posing knows of <paramref name="model"/>, read once per model.</summary>
	public PicassoPoseBody RigOf( Model model )
	{
		if ( model is null ) return null;
		var path = model.ResourcePath ?? "";
		if ( _bodies.ContainsKey( path ) ) return _bodies[path];
		var rig = PicassoPoseBody.Read( model );
		_bodies[path] = rig;
		return rig;
	}

	/// <summary>
	/// A held weapon's arms for <paramref name="model"/> (see <see cref="PicassoPoseAim"/>): "pistol", "rifle",
	/// "shotgun" or "rpg"; made once per model and hold type. Null when the model's bones can't be posed or the hold
	/// type is unknown. Hold it with <see cref="PicassoPosePlayer.HoldOver"/> so the rest stays the animgraph's.
	/// </summary>
	public PicassoPoseFile AimPose( Model model, string holdtype )
	{
		if ( model is null || holdtype is null ) return null;
		var key = (model.ResourcePath ?? "") + "|" + holdtype;
		if ( _aims.ContainsKey( key ) ) return _aims[key];
		var aim = PicassoPoseAim.Make( RigOf( model ), holdtype, model.Bounds.Maxs.z );
		_aims[key] = aim;
		return aim;
	}

	/// <summary>Picasso's recording <paramref name="id"/>, read once; null when there is none.</summary>
	public PicassoEmoteTrack TrackOf( string id )
	{
		if ( string.IsNullOrEmpty( id ) ) return null;
		if ( _tracks.ContainsKey( id ) ) return _tracks[id];
		PicassoEmoteTrack track = null;
		var text = PicassoEmoteTracks.Text( id );
		if ( text != "" )
		{
			track = Json.Deserialize<PicassoEmoteTrack>( text );
			if ( track is not null && !track.IsValid ) track = null;
		}
		_tracks[id] = track;
		return track;
	}

	/// <summary>Why <paramref name="emote"/> can't play on your body ("" when it can).</summary>
	public string WhyNot( PicassoEmote emote )
	{
		var body = Driven( Body );
		if ( !body.IsValid() || body.Model is null ) return "No character yet.";
		if ( emote.Track != "" )
		{
			var rig = RigOf( body.Model );
			return rig is not null && rig.TakesPoses ? "" : "This model has no humanoid bones to play it on.";
		}
		foreach ( var name in body.Sequence.SequenceNames )
			if ( name == emote.Sequence ) return "";
		return "This model doesn't have this animation.";
	}

	// ------------------------------------------------------------------ yours

	/// <summary>Plays emote <paramref name="id"/> (a pose id holds it). Undoable.</summary>
	public void Play( string id )
	{
		var emote = _catalog.Find( id );
		if ( emote is null ) return;
		StopAnimation();
		Change( "Play " + emote.Name, () =>
		{
			_state.Emote = id;
			_state.Frame = emote.IsPose ? emote.Frame : -1f;
			_state.Pose = null;
			_state.Serial++;
		} );
	}

	/// <summary>Holds emote <paramref name="id"/> at <paramref name="frame"/> (0 to 1): a pose taken from any frame. Undoable.</summary>
	public void Hold( string id, float frame )
	{
		var emote = _catalog.Find( id );
		if ( emote is null ) return;
		StopAnimation();
		Change( "Hold " + emote.Name, () =>
		{
			_state.Emote = id;
			_state.Frame = Math.Clamp( frame, 0f, 1f );
			_state.Pose = null;
			_state.Serial++;
		} );
	}

	/// <summary>Holds a custom pose (a saved one, the editor's, a workshop share). Undoable.</summary>
	public void UsePose( PicassoPoseFile pose )
	{
		if ( pose is null || PicassoPoseLimits.Refusal( pose, false ) != "" ) return;
		StopAnimation();
		var copy = PicassoPoseStore.Copy( pose );
		copy.Picture = null;
		Change( "Pose " + (copy.Name == "" ? "" : copy.Name), () =>
		{
			_state.Emote = "";
			_state.Frame = -1f;
			_state.Pose = copy;
			_state.Serial++;
		} );
		_props.Show( null, null, null, "" );
	}

	// A custom animation of yours (Features/Animations) gives way: one body plays one thing
	void StopAnimation()
	{
		var animations = Scene.GetSystem<PicassoAnimationSystem>();
		if ( animations is not null ) animations.Stop();
	}

	/// <summary>Stops what plays or is held. Undoable.</summary>
	public void Stop()
	{
		if ( !_state.IsActive ) return;
		Change( "Stop", () =>
		{
			_state.Emote = "";
			_state.Frame = -1f;
			_state.Pose = null;
		} );
	}

	/// <summary>Hides your weapon while posing (kept in your settings). Undoable.</summary>
	public void SetHideWeapon( bool hide )
	{
		if ( Prefs.HideWeapon == hide ) return;
		Change( hide ? "Hide weapon" : "Show weapon", () => Prefs.HideWeapon = hide );
	}

	/// <summary>Hides the worn cosmetic <paramref name="path"/> while posing (kept in your settings). Undoable.</summary>
	public void SetHideCosmetic( string path, bool hide )
	{
		if ( string.IsNullOrEmpty( path ) || Prefs.HiddenCosmetics.Contains( path ) == hide ) return;
		Change( hide ? "Hide cosmetic" : "Show cosmetic", () =>
		{
			if ( hide ) Prefs.HiddenCosmetics.Add( path );
			else Prefs.HiddenCosmetics.Remove( path );
		} );
	}

	/// <summary>Shows your pose's props to other players too (kept in your settings). Undoable.</summary>
	public void SetShowProps( bool show )
	{
		if ( Prefs.ShowProps == show ) return;
		Change( show ? "Show props to others" : "Keep props to yourself", () => Prefs.ShowProps = show );
	}

	/// <summary>Makes <paramref name="id"/> a favourite or not. Undoable.</summary>
	public void ToggleFavourite( string id )
	{
		Change( Prefs.IsFavourite( id ) ? "Unfavourite" : "Favourite", () => Prefs.ToggleFavourite( id ) );
	}

	/// <summary>Puts <paramref name="id"/> on wheel slot <paramref name="slot"/> ("" empties it). Undoable.</summary>
	public void SetWheel( int slot, string id )
	{
		if ( slot < 0 || slot >= PicassoPosePrefs.WheelSlots || Prefs.Wheel[slot] == (id ?? "") ) return;
		Change( "Wheel slot " + (slot + 1), () => Prefs.Wheel[slot] = id ?? "" );
	}

	/// <summary>Sets the wheel's key ("" unbinds).</summary>
	public void SetWheelKey( string key )
	{
		Prefs.WheelKey = PicassoMenuKeyName.Normalize( key );
		SavePrefs();
	}

	/// <summary>Sets photo mode's key ("" unbinds).</summary>
	public void SetPhotoKey( string key )
	{
		Prefs.PhotoKey = PicassoMenuKeyName.Normalize( key );
		SavePrefs();
	}

	/// <summary>
	/// A loadout's emotes: favourites and wheel slots as kept, and the saved pose <paramref name="selected"/> held when
	/// this character has it. Returns what was left out ("" for nothing). One undo step.
	/// </summary>
	public string ApplyKept( List<string> favourites, List<string> wheel, string selected )
	{
		var skipped = "";
		var at = string.IsNullOrEmpty( selected ) ? -1 : Library.IndexOf( selected );
		if ( !string.IsNullOrEmpty( selected ) && at < 0 ) skipped = "Skipped: the pose \"" + selected + "\" isn't saved for this character.";
		Change( "Loadout emotes", () =>
		{
			Prefs.Favourites = new List<string>( favourites );
			Prefs.Wheel = new List<string>( wheel );
			Prefs.Selected = at >= 0 ? selected : Prefs.Selected;
			Prefs.Tidy();
		} );
		if ( at >= 0 ) UsePose( Library.Poses[at] );
		return skipped;
	}

	/// <summary>Keeps what you show while you move this frame (the menu, photo mode and the editor hold you still anyway).</summary>
	public void KeepStill()
	{
		_keepUntil = RealTime.Now + 0.25f;
	}

	// A change to what you show or your settings, kept for undo: before and after snapshots
	void Change( string label, System.Action change )
	{
		var before = Snapshot();
		change();
		var after = Snapshot();
		_history.Record( label, before, after );
		Changed();
	}

	void Changed()
	{
		Changes++;
		_pending = true;
		SavePrefs();
	}

	void SavePrefs()
	{
		PicassoPoseStore.WritePrefs( Prefs );
	}

	string Snapshot() => "S" + Json.Serialize( _state ) + "\n" + Json.Serialize( Prefs );

	// ------------------------------------------------------------------ undo

	public bool CanUndo => _history.CanUndo;
	public bool CanRedo => _history.CanRedo;
	public string UndoLabel => _history.UndoLabel;
	public string RedoLabel => _history.RedoLabel;

	/// <summary>Steps back one change (Ctrl+Z on the Poses page).</summary>
	public bool Undo() => Restore( _history.Undo() );

	/// <summary>Steps forward again (Ctrl+Y).</summary>
	public bool Redo() => Restore( _history.Redo() );

	bool Restore( string snapshot )
	{
		if ( snapshot is null ) return false;
		if ( snapshot.StartsWith( "S" ) )
		{
			var cut = snapshot.IndexOf( '\n' );
			var state = Json.Deserialize<PicassoPoseState>( snapshot.Substring( 1, cut - 1 ) );
			var prefs = Json.Deserialize<PicassoPosePrefs>( snapshot.Substring( cut + 1 ) );
			if ( state is not null ) _state = state;
			if ( prefs is not null )
			{
				prefs.Tidy();
				_prefs = prefs;
			}
			Changed();
			return true;
		}
		// Saved poses: "L|index|json" (json "" when there is none at index), "R|index|json" an edit
		var first = snapshot.IndexOf( '|' );
		var second = first < 0 ? -1 : snapshot.IndexOf( '|', first + 1 );
		if ( second < 0 ) return false;
		var kind = snapshot.Substring( 0, first );
		var index = snapshot.Substring( first + 1, second - first - 1 ).ToInt( -1 );
		var json = snapshot.Substring( second + 1 );
		var library = Library;
		if ( kind == "R" )
		{
			var pose = PicassoPoseStore.ReadPose( json );
			if ( pose is null ) return false;
			library.Replace( index, pose, PicassoPoseStore.Print( pose ) );
		}
		else if ( json == "" ) library.RemoveAt( index );
		else
		{
			var pose = PicassoPoseStore.ReadPose( json );
			if ( pose is null ) return false;
			library.Insert( index, pose, PicassoPoseStore.Print( pose ) );
		}
		SaveLibrary();
		return true;
	}

	// ------------------------------------------------------------------ saved poses

	/// <summary>Saves <paramref name="pose"/> for your character (its picture taken by the caller); its index, or -1 (full, or refused). Undoable.</summary>
	public int Save( PicassoPoseFile pose )
	{
		PicassoPoseLimits.Tidy( pose );
		if ( PicassoPoseLimits.Refusal( pose, false ) != "" ) return -1;
		var library = Library;
		var count = library.Poses.Count;
		var at = library.Add( pose, PicassoPoseStore.Print( pose ) );
		if ( at < 0 || library.Poses.Count == count ) return at;
		_history.Record( "Save " + pose.Name, "L|" + at + "|", "L|" + at + "|" + Json.Serialize( pose ) );
		SaveLibrary();
		return at;
	}

	/// <summary>Replaces saved pose <paramref name="index"/> (an edit or a rename). Undoable.</summary>
	public void Replace( int index, PicassoPoseFile pose )
	{
		var library = Library;
		if ( index < 0 || index >= library.Poses.Count ) return;
		PicassoPoseLimits.Tidy( pose );
		if ( PicassoPoseLimits.Refusal( pose, false ) != "" ) return;
		var before = Json.Serialize( library.Poses[index] );
		library.Replace( index, pose, PicassoPoseStore.Print( pose ) );
		_history.Record( "Edit " + pose.Name, "R|" + index + "|" + before, "R|" + index + "|" + Json.Serialize( pose ) );
		SaveLibrary();
	}

	/// <summary>Deletes saved pose <paramref name="index"/>. Undoable.</summary>
	public void Delete( int index )
	{
		var library = Library;
		if ( index < 0 || index >= library.Poses.Count ) return;
		var was = Json.Serialize( library.Poses[index] );
		var name = library.Poses[index].Name;
		library.RemoveAt( index );
		_history.Record( "Delete " + name, "L|" + index + "|" + was, "L|" + index + "|" );
		SaveLibrary();
	}

	void SaveLibrary()
	{
		PicassoPoseStore.WriteLibrary( _libraryCharacter ?? Character, Library );
		Changes++;
	}

	// ------------------------------------------------------------------ the workshop's pose API

	/// <summary>How many poses you have saved for this character.</summary>
	public int Count => Library.Poses.Count;

	public string NameAt( int index ) => index >= 0 && index < Count ? Library.Poses[index].Name : "";

	/// <summary>Saved pose <paramref name="index"/> as a share's item (JSON, picture included); "" for none.</summary>
	public string Export( int index ) => index >= 0 && index < Count ? Json.Serialize( Library.Poses[index] ) : "";

	/// <summary>Keeps a copy of a shared pose: the index of the same content kept already, else the new one's; -1 when invalid or full.</summary>
	public int Import( string json )
	{
		var pose = PicassoPoseStore.ReadPose( json );
		if ( pose is null ) return -1;
		return Save( pose );
	}

	/// <summary>The fingerprint of a shared pose (its bones, face and props, not its name or picture); "" when invalid.</summary>
	public string FingerprintOf( string json )
	{
		var pose = PicassoPoseStore.ReadPose( json );
		return pose is null ? "" : PicassoPoseStore.Print( pose );
	}

	/// <summary>The mounted games a shared pose needs.</summary>
	public List<string> MountsOf( string json )
	{
		var pose = PicassoPoseStore.ReadPose( json );
		return pose is null ? new List<string>() : pose.Mounts;
	}

	/// <summary>The games a shared pose needs that aren't mounted here.</summary>
	public List<string> MissingMounts( string json )
	{
		var pose = PicassoPoseStore.ReadPose( json );
		return pose is null ? new List<string>() : PicassoPoseMounts.Missing( pose );
	}

	/// <summary>A mounted game's name ("Half-Life 2"); the ident when unknown.</summary>
	public string MountTitle( string ident ) => PicassoPoseMounts.Title( ident );

	/// <summary>A shared pose's picture (PNG, checked: at most 12 KB), or null.</summary>
	public byte[] PictureOf( string json )
	{
		var pose = PicassoPoseStore.ReadPose( json );
		return pose is null || pose.Picture is null || pose.Picture.Length > PicassoPoseLimits.MostPicture ? null : pose.Picture;
	}

	/// <summary>Why a shared pose can't be tried on or used here ("" when it can).</summary>
	public string Why( string json )
	{
		var pose = PicassoPoseStore.ReadPose( json );
		if ( pose is null ) return "That pose can't be read.";
		var missing = PicassoPoseMounts.Missing( pose );
		if ( missing.Count > 0 ) return PicassoPoseMounts.Needs( missing );
		var body = Driven( Body );
		if ( !body.IsValid() ) return "No character yet.";
		var rig = RigOf( body.Model );
		if ( rig is null || !rig.Skeleton.IsValid ) return "This model has no bones to pose.";
		var turns = new Rotation[rig.Skeleton.Count];
		var given = new bool[rig.Skeleton.Count];
		return rig.Skeleton.Read( pose, rig.BoneForRole, turns, given ) == 0 ? "None of this pose's bones are on your model." : "";
	}

	PicassoPoseState _tryOnWas;

	/// <summary>Holds a shared pose on you without keeping it (Stop puts back what you showed).</summary>
	public bool TryOn( string json )
	{
		if ( Why( json ) != "" ) return false;
		StopAnimation();
		var pose = PicassoPoseStore.ReadPose( json );
		if ( _tryOnWas is null ) _tryOnWas = Json.Deserialize<PicassoPoseState>( Json.Serialize( _state ) );
		pose.Picture = null;
		_state.Emote = "";
		_state.Pose = pose;
		_state.Serial++;
		Changes++;
		_pending = true;
		return true;
	}

	public bool IsTryingOn => _tryOnWas is not null;

	public void StopTryOn()
	{
		if ( _tryOnWas is null ) return;
		_state = _tryOnWas;
		_tryOnWas = null;
		Changes++;
		_pending = true;
	}

	/// <summary>Keeps a shared pose and holds it.</summary>
	public bool Use( string json )
	{
		if ( Why( json ) != "" ) return false;
		_tryOnWas = null;
		var at = Import( json );
		if ( at < 0 ) return false;
		Prefs.Selected = Library.Poses[at].Name;
		UsePose( Library.Poses[at] );
		return true;
	}

	// ------------------------------------------------------------------ each frame

	void Update()
	{
		if ( !Game.IsPlaying || Scene != Game.ActiveScene ) return;
		if ( !_partRegistered ) RegisterLoadoutPart();

		ShowMine();
		Publish();

		var now = RealTime.Now;
		if ( now - _scannedAt >= ScanSeconds )
		{
			_scannedAt = now;
			Scan();
		}
		ShowRemotes();
		_wheel.Follow( this );
		// Photo mode's key opens it in play and closes it again (photo mode leaves the key to this, so one press is
		// never both)
		var photoKey = Prefs.PhotoKey;
		if ( photoKey != "" && Input.Keyboard.Pressed( photoKey ) )
		{
			if ( PicassoPhotoMode.IsOpen( Scene ) ) PicassoPhotoMode.Close( Scene );
			else if ( !MenuOpen() ) PicassoPhotoMode.Open( Scene );
		}
	}

	bool MenuOpen()
	{
		foreach ( var menu in Scene.GetAllComponents<PicassoMenu>() )
			if ( menu.GameObject.Enabled ) return true;
		return false;
	}

	void RegisterLoadoutPart()
	{
		_partRegistered = true;
		PicassoPosesLoadout.Register( Scene );
	}

	// Your state on your body: made again when it, the body or the model changes; a one-shot's end and walking stop it
	void ShowMine()
	{
		var watch = Scene.GetSystem<PicassoCharacterWatch>();
		var body = watch.Body;
		var player = watch.Player;
		// The Dresser's own pose stepper has your body while it is open
		var dresser = Scene.GetSystem<PicassoDresserSystem>();
		var busy = dresser is not null && dresser.Posing;

		var text = _state.IsActive && !busy ? Json.Serialize( _state ) : "";
		if ( body != _shownOn || (body.IsValid() && body.Model != _shownModel) || text != _shownState )
		{
			_shownState = text;
			_shownOn = body;
			_shownModel = body.IsValid() ? body.Model : null;
			Apply( body, player );
		}

		if ( _mine.Active )
		{
			_mine.Update( Time.Delta );
			if ( _mine.Done ) StopAfterEnd();
			// Walking or jumping in play lets go
			else if ( player.IsValid() && RealTime.Now > _keepUntil && player.WishVelocity.Length > MoveStops ) StopAfterEnd();
		}

		var hide = _state.IsActive && !busy && body.IsValid();
		if ( hide && (Prefs.HideWeapon || Prefs.HiddenCosmetics.Count > 0) ) _hider.Hide( body.GameObject.Root, Prefs.HideWeapon, HiddenObjects() );
		else if ( _hider.Count > 0 ) _hider.Reset();
		_props.Update();
	}

	// A one-shot's end or walking off: not an undo step of its own
	void StopAfterEnd()
	{
		_state.Emote = "";
		_state.Frame = -1f;
		_state.Pose = null;
		_tryOnWas = null;
		Changes++;
		_pending = true;
	}

	void Apply( SkinnedModelRenderer body, PlayerController player )
	{
		_mine.Release();
		_hider.Reset();
		if ( !body.IsValid() || _shownState == "" )
		{
			_props.Show( null, null, null, "" );
			ThirdPerson( player, false );
			return;
		}
		// The bones posed are the followed body's; props go on the body you see
		var driven = Driven( body );
		var drivenRig = RigOf( driven.Model );
		var ok = false;
		if ( _state.Pose is not null ) ok = _mine.HoldPose( driven, drivenRig, _state.Pose );
		else
		{
			var emote = _catalog.Find( _state.Emote );
			ok = emote is not null && _mine.PlayEmote( driven, drivenRig, emote, TrackOf( emote.Track ), _state.Frame );
		}
		var rig = RigOf( body.Model );
		var props = _state.Pose is not null ? _state.Pose.Props : null;
		_props.Show( body, rig, props, props is null ? "" : Json.Serialize( props ) );
		ThirdPerson( player, ok );
	}

	// Third person while you emote in play (you'd see nothing of it in first person); back as you were after
	void ThirdPerson( PlayerController player, bool on )
	{
		if ( !player.IsValid() ) return;
		if ( on && !_thirdPersonTaken )
		{
			_thirdPersonTaken = true;
			_thirdPersonWas = player.ThirdPerson;
			player.ThirdPerson = true;
		}
		else if ( !on && _thirdPersonTaken )
		{
			_thirdPersonTaken = false;
			player.ThirdPerson = _thirdPersonWas;
		}
	}

	// Your worn cosmetics' objects whose model is among the hidden ones
	List<GameObject> HiddenObjects()
	{
		var hidden = Prefs.HiddenCosmetics;
		if ( hidden.Count == 0 ) return null;
		var dresser = Scene.GetSystem<PicassoDresserSystem>();
		var found = new List<GameObject>();
		if ( dresser is null ) return found;
		for ( int i = 0; i < dresser.Cosmetics.Worn.Count; i++ )
		{
			var worn = dresser.WornAt( i );
			if ( worn is null || worn.Item is null || !worn.Object.IsValid() ) continue;
			if ( hidden.Contains( worn.Item.Path ) ) found.Add( worn.Object );
		}
		return found;
	}

	// The slots of the hidden cosmetics in your worn list, as sent
	List<int> HiddenSlots()
	{
		var slots = new List<int>();
		var hidden = Prefs.HiddenCosmetics;
		var dresser = Scene.GetSystem<PicassoDresserSystem>();
		if ( hidden.Count == 0 || dresser is null ) return slots;
		for ( int i = 0; i < dresser.Cosmetics.Worn.Count && slots.Count < 64; i++ )
		{
			var worn = dresser.WornAt( i );
			if ( worn is not null && worn.Item is not null && hidden.Contains( worn.Item.Path ) ) slots.Add( i );
		}
		return slots;
	}

	// ------------------------------------------------------------------ sending

	void Publish()
	{
		if ( !Networking.IsActive ) return;
		if ( _net is null || !_net.IsValid() ) _net = Scene.GetSystem<PicassoAppearanceSystem>().Mine;
		if ( _net is null || !_net.IsValid() || !_pending ) return;
		var now = RealTime.Now;
		if ( !_pace.Ready( now ) ) return;

		var text = ExportState();
		_pending = false;
		if ( text is null || text == _sent ) return;
		_pace.Take( now );
		_sent = text;
		Sends++;
		_net.SendEmote( text );
	}

	/// <summary>How many times your state went to the host (checks).</summary>
	public int Sends { get; private set; }

	/// <summary>Your state as sent: hidden things only while posing, a pose's props only when you show them to others (at most four).</summary>
	public string ExportState()
	{
		var sent = new PicassoPoseState();
		sent.Emote = _state.Emote;
		sent.Frame = _state.Frame;
		sent.Serial = _state.Serial;
		if ( _state.Pose is not null )
		{
			var pose = PicassoPoseStore.Copy( _state.Pose );
			pose.Picture = null;
			pose.Name = "";
			if ( !Prefs.ShowProps ) pose.Props.Clear();
			while ( pose.Props.Count > PicassoPoseLimits.MostSharedProps ) pose.Props.RemoveAt( pose.Props.Count - 1 );
			pose.CollectMounts();
			sent.Pose = pose;
		}
		if ( sent.IsActive )
		{
			sent.HideWeapon = Prefs.HideWeapon;
			sent.Hidden = HiddenSlots();
		}
		return PicassoPoseStore.WriteState( sent );
	}

	// ------------------------------------------------------------------ the host

	/// <summary>On the host: dropped by the meter, refused after it, written.</summary>
	public int HostDropped => _meters.Refused;
	public int HostRefused { get; private set; }
	public int HostWrites { get; private set; }

	/// <summary>
	/// On the host: <paramref name="caller"/> sends their emote state. Metered first (a burst of 6, then 2 a second per
	/// connection; excess dropped unread), then: only the object's owner, at most <see cref="PicassoPoseLimits.MostState"/>
	/// characters, a well-formed state, and the server's rules (<see cref="PicassoPoseRules"/>). Then written.
	/// </summary>
	public void HostReceive( PicassoAppearanceNet net, Connection caller, string text )
	{
		if ( !Networking.IsHost || caller is null ) return;
		if ( !_meters.Take( caller.Id.ToString(), RealTime.Now ) ) return;
		if ( !net.IsValid() || text is null || text.Length > PicassoPoseLimits.MostState || caller.Id.ToString() != net.Owner )
		{
			HostRefused++;
			return;
		}
		var state = PicassoPoseStore.ReadState( text );
		if ( state is null || !PicassoPoseRules.Allows( Scene, caller, state ) )
		{
			HostRefused++;
			return;
		}
		if ( net.Emote == text ) return;
		net.Emote = text;
		HostWrites++;
	}

	// ------------------------------------------------------------------ other players

	/// <summary>How many other players' (and stand-ins') states are shown.</summary>
	public int RemoteCount => _remotes.Count;

	/// <summary>Another player's shown pose player (checks), or null.</summary>
	public PicassoPosePlayer RemotePlayer( string id )
	{
		var remote = RemoteOf( id );
		return remote is null ? null : remote.Pose;
	}

	/// <summary>Another player's hider (checks), or null.</summary>
	public PicassoPoseHider RemoteHider( string id )
	{
		var remote = RemoteOf( id );
		return remote is null ? null : remote.Hider;
	}

	/// <summary>Another player's props (checks), or null.</summary>
	public PicassoPoseProps RemoteProps( string id )
	{
		var remote = RemoteOf( id );
		return remote is null ? null : remote.Props;
	}

	/// <summary>Shows <paramref name="text"/> (an emote state) on <paramref name="body"/> as if another player's (checks); "" lets go.</summary>
	public void StandIn( string id, SkinnedModelRenderer body, string text )
	{
		var remote = RemoteOf( id );
		if ( remote is null )
		{
			remote = new PicassoPoseRemote();
			remote.Id = id;
			_remotes.Add( remote );
		}
		remote.Body = body;
		remote.StandInText = text ?? "";
	}

	PicassoPoseRemote RemoteOf( string id )
	{
		for ( int i = 0; i < _remotes.Count; i++ )
			if ( _remotes[i].Id == id ) return _remotes[i];
		return null;
	}

	/// <summary>The emote a player plays now ("" for you, else another player's id): its catalog id, "" for none or a held pose (effects' <c>Player.Emote</c>).</summary>
	public string EmoteOf( string id )
	{
		if ( id == "" ) return _state.Pose is null ? _state.Emote : "";
		var remote = RemoteOf( id );
		return remote is null || remote.State is null || remote.State.Pose is not null ? "" : remote.State.Emote;
	}

	// Objects ↔ proxy players, by owner; gone players let go
	void Scan()
	{
		var me = Connection.Local is not null ? Connection.Local.Id.ToString() : "";
		var players = new List<PlayerController>();
		var owners = new List<string>();
		foreach ( var player in Scene.GetAllComponents<PlayerController>() )
		{
			if ( !player.IsValid() || !player.IsProxy ) continue;
			players.Add( player );
			owners.Add( player.Network.OwnerId.ToString() );
		}
		var seen = new List<string>();
		foreach ( var net in Scene.GetAllComponents<PicassoAppearanceNet>() )
		{
			if ( !net.IsValid() || net.Owner == "" || net.Owner == me || seen.Contains( net.Owner ) ) continue;
			seen.Add( net.Owner );
			var remote = RemoteOf( net.Owner );
			if ( remote is null )
			{
				remote = new PicassoPoseRemote();
				remote.Id = net.Owner;
				_remotes.Add( remote );
			}
			remote.Net = net;
			var at = owners.IndexOf( net.Owner );
			remote.Player = at >= 0 ? players[at] : null;
		}
		for ( int i = _remotes.Count - 1; i >= 0; i-- )
		{
			var remote = _remotes[i];
			var gone = remote.Net is not null ? !seen.Contains( remote.Id ) : !remote.Body.IsValid() || remote.StandInText == "";
			if ( !gone ) continue;
			remote.Let();
			_remotes.RemoveAt( i );
		}
	}

	void ShowRemotes()
	{
		var count = _remotes.Count;
		if ( count == 0 ) return;
		var camera = Scene.Camera;
		var eye = camera.IsValid() ? camera.WorldPosition : Vector3.Zero;
		var read = false;
		_nextRemote = (_nextRemote + 1) % count;
		for ( int n = 0; n < count; n++ )
		{
			var remote = _remotes[(_nextRemote + n) % count];
			// Their body now (a respawn or a switched model lets the old one go)
			var body = remote.Net is null ? remote.Body : remote.Player.IsValid() ? PicassoCharacterWatch.ShownBodyOf( remote.Player.Renderer ) : null;
			if ( body != remote.Body || (body.IsValid() && remote.Pose.Active && remote.Pose.Body != Driven( body )) )
			{
				remote.Let();
				remote.Body = body;
			}
			if ( !body.IsValid() ) continue;
			remote.Distance = (body.WorldPosition - eye).Length;

			// One state read a frame for everyone
			var incoming = remote.Incoming;
			if ( !read && incoming is not null && incoming != remote.Shown )
			{
				read = true;
				ShowRemote( remote, body, incoming );
			}

			if ( remote.Pose.Active && remote.Distance <= DriveReach )
			{
				remote.Pose.Update( Time.Delta );
				if ( remote.Pose.Done ) remote.Pose.Release();
			}
			if ( remote.State.IsActive && (remote.State.HideWeapon || remote.State.Hidden.Count > 0) )
				remote.Hider.Hide( body.GameObject.Root, remote.State.HideWeapon, RemoteHidden( remote ) );
			remote.Props.Update();
		}
	}

	void ShowRemote( PicassoPoseRemote remote, SkinnedModelRenderer body, string text )
	{
		remote.Shown = text;
		remote.Pose.Release();
		remote.Hider.Reset();
		var state = PicassoPoseStore.ReadState( text );
		if ( state is null || !PicassoPoseRules.Shows( Scene, remote.Id, state ) ) state = new PicassoPoseState();
		remote.State = state;
		if ( !state.IsActive )
		{
			remote.Props.Clear();
			return;
		}
		var driven = Driven( body );
		var drivenRig = RigOf( driven.Model );
		if ( state.Pose is not null ) remote.Pose.HoldPose( driven, drivenRig, state.Pose );
		else
		{
			// A body without the sequence (another model) simply doesn't play it
			var emote = _catalog.Find( state.Emote );
			if ( emote is not null ) remote.Pose.PlayEmote( driven, drivenRig, emote, TrackOf( emote.Track ), state.Frame );
		}
		var rig = RigOf( body.Model );
		var props = state.Pose is not null ? state.Pose.Props : null;
		remote.Props.Show( body, rig, props, props is null ? "" : Json.Serialize( props ) );
	}

	List<GameObject> RemoteHidden( PicassoPoseRemote remote )
	{
		if ( remote.State.Hidden.Count == 0 ) return null;
		var dresser = Scene.GetSystem<PicassoDresserSystem>();
		var found = new List<GameObject>();
		if ( dresser is null ) return found;
		foreach ( var slot in remote.State.Hidden )
		{
			var worn = dresser.RemoteWornAt( remote.Id, slot );
			if ( worn is not null && worn.Object.IsValid() ) found.Add( worn.Object );
		}
		return found;
	}
}
