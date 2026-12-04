/// <summary>
/// Custom animations: your saved ones, playing them on your character, showing them to everyone, the editor's live
/// preview, and the APIs other features use.
/// - **Yours** (<see cref="Play"/>, <see cref="Stop"/>): a <see cref="PicassoAnimationPlayer"/> on your body (the
///   hidden citizen under a retargeted model, which the model follows), third person while it plays in game, walking
///   stops it, one that doesn't loop lets go at its end. Starting one stops your emote (<see cref="PicassoPoseSystem.Stop"/>);
///   starting an emote stops it.
/// - **The editor's preview** (<see cref="Preview"/>): code shown on your body as you type, sent to no one, until
///   <see cref="StopPreview"/>.
/// - **To others:** your <see cref="PicassoAnimationState"/> (the code and a serial) goes to the host when it changes
///   (<see cref="PicassoAppearanceNet.SendAnimation"/>, at most one a second after a burst of 3); the host meters each
///   connection, checks owner, size and every cap (<see cref="PicassoAnimationLimits"/>) and writes the synced
///   <see cref="PicassoAppearanceNet.Animation"/>, which late joiners get with the object.
/// - **Theirs:** each frame at most one changed state is read for all players; driven only within
///   <see cref="DriveReach"/>; stepping aside while their emote state shows an emote or pose.
/// - **Saved** (<see cref="Saved"/>): <c>picasso/animations/library.json</c>, at most 50.
/// - **APIs:** Poses (<see cref="Saved"/>, <see cref="Play"/>, <see cref="WhyNot"/>, <see cref="Stop"/>,
///   <see cref="Playing"/>, <see cref="Changes"/>, <see cref="OpenEditor"/>), Scenes (<see cref="CodeOf"/>,
///   <see cref="PicassoAnimationPlayer.Play"/>), the Workshop (<see cref="PicassoWorkshopAnimationHooks"/>).
/// </summary>
public sealed class PicassoAnimationSystem : GameObjectSystem
{
	public const float SendRate = 1f;
	public const float SendBurst = 3f;
	/// <summary>How far away (inches) another player's animation is still driven bone by bone.</summary>
	public const float DriveReach = 3000f;
	const float ScanSeconds = 1f;
	// Walking faster than this (inches a second of wish) stops your animation in play
	const float MoveStops = 5f;
	// Walking doesn't stop an animation in its first moments (the key that started it may still be held)
	const float MoveGraceSeconds = 0.5f;
	// Clips kept read, by text
	const int MostClips = 24;
	const string CitizenPath = "models/citizen/citizen.vmdl";

	PicassoAnimationLibrary _library;
	PicassoAnimationState _state = new PicassoAnimationState();
	string _playing = "";
	PicassoAnimationPlayer _mine = new PicassoAnimationPlayer();
	PicassoAnimationClip _preview;
	int _previewSerial;
	SkinnedModelRenderer _shownOn;
	Model _shownModel;
	string _shownKey = "";
	bool _thirdPersonTaken;
	bool _thirdPersonWas;
	bool _hooked;

	// Sending
	PicassoTokenBucket _pace = new PicassoTokenBucket( "", SendRate, SendBurst, 0.0 );
	string _sent = "";
	bool _pending;
	PicassoAppearanceNet _net;
	PicassoTokenBuckets _meters = new PicassoTokenBuckets( SendRate, SendBurst + 2f );

	// Other players
	List<PicassoAnimationRemote> _remotes = new List<PicassoAnimationRemote>();
	float _scannedAt = -1000f;
	int _nextRemote;

	// Read once: clips by text, rigs by model path, the citizen's rest
	Dictionary<string, PicassoAnimationClip> _clips = new Dictionary<string, PicassoAnimationClip>();
	List<string> _clipOrder = new List<string>();
	Dictionary<string, PicassoAnimationRig> _rigs = new Dictionary<string, PicassoAnimationRig>();
	PicassoAnimationRest _citizen;

	// The workshop's picture of an animation share: its hooks and the stand-in's player
	PicassoWorkshopStillHooks _stills;
	PicassoAnimationPlayer _still = new PicassoAnimationPlayer();

	// Pictures of your saved animations (the Poses window's cards): your body posed at each one's most telling
	// moment, kept on disk by the code and body, and the stand-in's player
	PicassoStillCache _cards;
	PicassoAnimationPlayer _cardStill = new PicassoAnimationPlayer();
	const string CardTag = "picasso-animation-still";
	const string CardFolder = "picasso/animations/stills";
	const int CardSize = 192;

	/// <summary>The still hooks registered with the workshop (probes drive them), null until the workshop is there.</summary>
	public PicassoWorkshopStillHooks Stills => _stills;

	public PicassoAnimationSystem( Scene scene ) : base( scene )
	{
		_mine.GraphOnAfter = true;
		// Only in a game's scene: a reload in the editor can't carry a script listener across
		if ( scene.IsEditor ) return;
		Listen( GameObjectSystem.Stage.FinishUpdate, 21, Update, "PicassoAnimations" );
		// After the animation and the look's proportions (Customize's shape, 50): the eyes' look
		Listen( GameObjectSystem.Stage.UpdateBones, 60, Eyes, "PicassoAnimationEyes" );
	}

	/// <summary>A player QA probes keep between their steps, stepped each frame, paused or not (nothing in the game uses it).</summary>
	public PicassoAnimationPlayer ProbeHold { get; set; }

	// Players whose clips look somewhere with the eyes (anyone's: yours, other players', scene characters)
	List<PicassoAnimationPlayer> _lookers = new List<PicassoAnimationPlayer>();

	/// <summary>Turns <paramref name="player"/>'s eyes to its clip's look each frame after the animation, while it plays.</summary>
	public void WatchEyes( PicassoAnimationPlayer player )
	{
		if ( player is not null && !_lookers.Contains( player ) ) _lookers.Add( player );
	}

	void Eyes()
	{
		for ( int i = _lookers.Count - 1; i >= 0; i-- )
			if ( !_lookers[i].LookEyes() ) _lookers.RemoveAt( i );
	}

	// ------------------------------------------------------------------ the API

	/// <summary>Your saved animations, newest first (the same list each time: read it, don't change it).</summary>
	public List<PicassoAnimationEntry> Saved => Library.Entries;

	/// <summary>The id of yours playing now ("" for none).</summary>
	public string Playing => _state.IsActive ? _playing : "";

	/// <summary>Bumps when your saved animations or the one playing change.</summary>
	public int Changes { get; private set; }

	/// <summary>Your body's player (the editor's transport reads and drives it while previewing).</summary>
	public PicassoAnimationPlayer Mine => _mine;

	/// <summary>Whether the editor's preview shows on you.</summary>
	public bool Previewing => _preview is not null;

	PicassoAnimationLibrary Library
	{
		get
		{
			if ( _library is null ) _library = PicassoAnimationStore.ReadLibrary();
			return _library;
		}
	}

	/// <summary>Saved animation <paramref name="id"/>, or null.</summary>
	public PicassoAnimationEntry Find( string id ) => Library.Find( id );

	/// <summary>Saved animation <paramref name="id"/>'s code ("" for none).</summary>
	public string CodeOf( string id )
	{
		var entry = Library.Find( id );
		return entry is null ? "" : entry.Code;
	}

	/// <summary>Plays your saved animation <paramref name="id"/> for everyone: "" when it started, else why not.</summary>
	public string Play( string id )
	{
		var entry = Library.Find( id );
		if ( entry is null ) return "That animation isn't among yours any more";
		var why = WhyNot( id );
		if ( why != "" ) return why;
		Scene.GetSystem<PicassoPoseSystem>()?.Stop();
		_preview = null;
		_state.Code = entry.Code;
		_state.Serial++;
		_playing = id;
		_moveAfter = RealTime.Now + MoveGraceSeconds;
		LastStop = "";
		_pending = true;
		Changes++;
		return "";
	}

	/// <summary>
	/// Why saved animation <paramref name="id"/> can't play on your character now ("" when it can). Lists call it for
	/// every card, so a saved animation's code (read when it was kept) isn't read again here: only once it plays.
	/// </summary>
	public string WhyNot( string id )
	{
		var entry = Library.Find( id );
		if ( entry is null ) return "That animation isn't among yours any more";
		if ( IsRead( entry.Code ) )
		{
			var clip = ClipOf( entry.Code );
			if ( !clip.IsGood ) return PicassoAnimationCode.Why( clip );
		}
		return WhyBody();
	}

	/// <summary>Why <paramref name="code"/> can't play on your character now ("" when it can).</summary>
	public string WhyCode( string code )
	{
		var clip = ClipOf( code );
		if ( !clip.IsGood ) return PicassoAnimationCode.Why( clip );
		return WhyBody();
	}

	// Why your body can't play an animation now ("" when it can)
	string WhyBody()
	{
		var body = Scene.GetSystem<PicassoCharacterWatch>().Body;
		if ( !body.IsValid() ) return "You have no character to play it on yet";
		var driven = Driven( body );
		var rig = RigOf( driven.Model );
		return rig is null ? "This character has no human skeleton to play it on" : rig.Why;
	}

	/// <summary>Stops yours (nothing when none plays).</summary>
	public void Stop() => StopFor( "stopped" );

	/// <summary>Why yours last stopped: "stopped" (asked), "ended", "walked" or "" (playing, or never played).</summary>
	public string LastStop { get; private set; } = "";

	float _moveAfter;

	void StopFor( string why )
	{
		if ( !_state.IsActive && _playing == "" ) return;
		LastStop = why;
		_state.Code = "";
		_playing = "";
		_pending = true;
		Changes++;
	}

	/// <summary>Whether <paramref name="code"/> was read already (the editor's check reads long code only once it is).</summary>
	public bool IsRead( string code ) => _clips.ContainsKey( code ?? "" );

	/// <summary>Shows <paramref name="code"/> on your body as a preview (no one else sees it): "" or why not (the last good preview stays).</summary>
	public string Preview( string code )
	{
		var clip = ClipOf( code );
		if ( !clip.IsGood ) return PicassoAnimationCode.Why( clip );
		if ( _preview is null ) _previewSerial++;
		else if ( _mine.Active ) _mine.Swap( clip );
		_preview = clip;
		return WhyCode( code );
	}

	/// <summary>Ends the preview: what you play for everyone (or nothing) shows again.</summary>
	public void StopPreview()
	{
		if ( _preview is null ) return;
		_preview = null;
		_previewSerial++;
	}

	/// <summary>
	/// Keeps <paramref name="code"/> as your animation <paramref name="id"/> ("" or unknown: a new one): "" when kept
	/// (its id is then <see cref="LastKept"/>), else why not (mistakes in the code, 50 already kept).
	/// </summary>
	public string Keep( string id, string code )
	{
		var library = Library;
		var why = library.KeepRead( id, code, ClipOf( code ), Character(), System.Guid.NewGuid().ToString(), System.DateTime.UtcNow.Ticks );
		if ( why != "" ) return why;
		LastKept = library.Last.Id;
		PicassoAnimationStore.WriteLibrary( library );
		// The one playing for everyone was this: what plays now is the kept code
		if ( _playing == LastKept && _state.Code != library.Last.Code )
		{
			_state.Code = library.Last.Code;
			_state.Serial++;
			_pending = true;
		}
		Changes++;
		return "";
	}

	/// <summary>The id the last <see cref="Keep"/> kept.</summary>
	public string LastKept { get; private set; } = "";

	/// <summary>Deletes your animation <paramref name="id"/> (it stops if it plays).</summary>
	public void Delete( string id )
	{
		if ( !Library.Remove( id ) ) return;
		PicassoAnimationStore.WriteLibrary( Library );
		if ( _playing == id ) Stop();
		Changes++;
	}

	/// <summary>Opens the animation code window on your animation <paramref name="id"/> ("" for a new one), opening the menu when it is closed.</summary>
	public void OpenEditor( string id )
	{
		var menu = Scene.GetSystem<PicassoMenuSystem>().OpenMenu();
		if ( menu is null ) return;
		var scene = Scene;
		var which = id ?? "";
		System.Func<PicassoCodeWindowPanel> make = () => new PicassoAnimationCodePanel( scene, which );
		menu.OpenCodePanel( make );
	}

	/// <summary>Opens the workshop's publish form on your animation <paramref name="id"/>.</summary>
	public void Publish( string id )
	{
		var at = Library.IndexOf( id );
		if ( at < 0 ) return;
		var menu = Scene.GetSystem<PicassoMenuSystem>().OpenMenu();
		if ( menu is not null ) menu.OpenPublish( "animation", at.ToString() );
	}

	/// <summary><paramref name="code"/> read (once per text, the last few kept).</summary>
	public PicassoAnimationClip ClipOf( string code )
	{
		var text = code ?? "";
		if ( _clips.ContainsKey( text ) ) return _clips[text];
		var clip = PicassoAnimationCode.Read( text );
		Remember( text, clip );
		return clip;
	}

	/// <summary>Keeps <paramref name="clip"/> as <paramref name="code"/> read (a conversion read it already), so it isn't read again.</summary>
	public void Remember( string code, PicassoAnimationClip clip )
	{
		var text = code ?? "";
		if ( clip is null || _clips.ContainsKey( text ) ) return;
		if ( _clipOrder.Count >= MostClips )
		{
			_clips.Remove( _clipOrder[0] );
			_clipOrder.RemoveAt( 0 );
		}
		_clips[text] = clip;
		_clipOrder.Add( text );
	}

	/// <summary>What playing needs of <paramref name="model"/>, read once per model (null for none).</summary>
	public PicassoAnimationRig RigOf( Model model )
	{
		if ( model is null ) return null;
		var path = model.ResourcePath ?? "";
		if ( _rigs.ContainsKey( path ) ) return _rigs[path];
		var rig = PicassoAnimationRig.Read( Scene.GetSystem<PicassoPoseSystem>().RigOf( model ), Citizen );
		_rigs[path] = rig;
		return rig;
	}

	/// <summary>The citizen's rest, what animations are made on (a stand-in when the model can't be read).</summary>
	public PicassoAnimationRest Citizen
	{
		get
		{
			if ( _citizen is not null ) return _citizen;
			var model = Model.Load( CitizenPath );
			var poses = Scene.GetSystem<PicassoPoseSystem>();
			var body = model is null || model.IsError || poses is null ? null : poses.RigOf( model );
			if ( body is not null && body.Skeleton.IsValid )
			{
				var rest = new PicassoAnimationRest();
				for ( int b = 0; b < PicassoAnimationBones.Count; b++ )
				{
					var at = body.Skeleton.IndexOf( PicassoAnimationBones.NameOf( b ) );
					if ( at >= 0 ) rest.Set( b, body.Skeleton.BindPositions[at] );
				}
				if ( rest.Height > 0f ) _citizen = rest;
			}
			if ( _citizen is null ) _citizen = PicassoAnimationRest.Standard();
			return _citizen;
		}
	}

	/// <summary>
	/// The renderer an animation drives for <paramref name="shown"/>: the hidden citizen under a model Picasso
	/// retargets (the model follows it), the citizen a model is bone-merged onto, else the body itself.
	/// </summary>
	public static SkinnedModelRenderer Driven( SkinnedModelRenderer shown )
	{
		if ( !shown.IsValid() ) return shown;
		var worn = shown.GameObject.Components.Get<PicassoModelsBody>();
		if ( worn is not null && worn.IsValid() && worn.Animation == PicassoModelAnimation.Retarget && worn.Source.IsValid() ) return worn.Source;
		return PicassoPoseSystem.Driven( shown );
	}

	string Character()
	{
		var body = Scene.GetSystem<PicassoCharacterWatch>().Body;
		return body.IsValid() && body.Model is not null ? body.Model.ResourcePath ?? "" : "";
	}

	// ------------------------------------------------------------------ each frame

	void Update()
	{
		if ( !PicassoGameScene.Is( Scene ) ) return;
		if ( !_hooked ) Hook();
		ShowMine();
		Send();
		var now = RealTime.Now;
		if ( now - _scannedAt >= ScanSeconds )
		{
			_scannedAt = now;
			Scan();
		}
		ShowRemotes();
		if ( ProbeHold is not null && ProbeHold.Active ) ProbeHold.Update( Time.Delta );
		if ( _cards is not null ) _cards.Step();
	}

	void ShowMine()
	{
		var watch = Scene.GetSystem<PicassoCharacterWatch>();
		var body = watch.Body;
		var player = watch.Player;
		var key = _preview is not null ? "preview " + _previewSerial : _state.IsActive ? "play " + _state.Serial : "";
		if ( body != _shownOn || (body.IsValid() && body.Model != _shownModel) || key != _shownKey )
		{
			_shownKey = key;
			_shownOn = body;
			_shownModel = body.IsValid() ? body.Model : null;
			Apply( body, player );
		}
		if ( !_mine.Active ) return;
		_mine.Update( Time.Delta );
		if ( _mine.Done )
		{
			// The preview plays again; yours lets go at its end
			if ( _preview is not null ) _shownKey = "";
			else StopFor( "ended" );
			return;
		}
		if ( _preview is null && player.IsValid() && RealTime.Now > _moveAfter && player.WishVelocity.Length > MoveStops && !MenuOpen() ) StopFor( "walked" );
	}

	void Apply( SkinnedModelRenderer body, PlayerController player )
	{
		_mine.Release();
		var clip = _preview is not null ? _preview : _state.IsActive ? ClipOf( _state.Code ) : null;
		if ( !body.IsValid() || clip is null || !clip.IsGood )
		{
			ThirdPerson( player, false );
			return;
		}
		var driven = Driven( body );
		var why = _mine.PlayClip( driven, RigOf( driven.Model ), clip );
		ThirdPerson( player, why == "" && _preview is null );
	}

	// Third person while it plays in game (first person would see nothing of it); back as you were after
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

	bool MenuOpen()
	{
		foreach ( var menu in Scene.GetAllComponents<PicassoMenu>() )
			if ( menu.GameObject.Enabled ) return true;
		return false;
	}

	// The workshop's way to animations, set once it is there
	void Hook()
	{
		var workshop = Scene.GetSystem<PicassoWorkshopSystem>();
		if ( workshop is null || workshop.AnimationHooks is null ) return;
		_hooked = true;
		var hooks = workshop.AnimationHooks;
		System.Func<string, string> why = WhyCode;
		hooks.Why = why;
		System.Func<PicassoWorkshopAnimationAsk, string> preview = PreviewShare;
		hooks.Preview = preview;
		System.Action stop = StopPreview;
		hooks.StopPreview = stop;
		System.Func<PicassoWorkshopAnimationAsk, string> use = UseShare;
		hooks.Use = use;
		System.Func<PicassoWorkshopAnimationAsk, string> keep = KeepShare;
		hooks.Keep = keep;
		System.Func<int> count = () => Library.Entries.Count;
		hooks.Count = count;
		System.Func<int, string> nameAt = i => i >= 0 && i < Library.Entries.Count ? Library.Entries[i].Name : "";
		hooks.NameAt = nameAt;
		System.Func<int, string> codeAt = i => i >= 0 && i < Library.Entries.Count ? Library.Entries[i].Code : "";
		hooks.CodeAt = codeAt;
		System.Func<int, string> modelAt = i => i >= 0 && i < Library.Entries.Count ? Library.Entries[i].Model : "";
		hooks.ModelAt = modelAt;

		// The workshop's pictures of animation shares: a stand-in posed at the animation's most telling moment
		var stills = new PicassoWorkshopStillHooks();
		stills.Kind = "animation";
		System.Func<PicassoWorkshopStillAsk, string> stillModel = StillModel;
		stills.Model = stillModel;
		System.Func<SkinnedModelRenderer, bool> dress = StillDress;
		stills.Dress = dress;
		System.Action<SkinnedModelRenderer> undress = StillUndress;
		stills.Undress = undress;
		_stills = stills;
		workshop.RegisterStill( stills );
	}

	string PreviewShare( PicassoWorkshopAnimationAsk ask ) => ask is null ? "There is nothing to play" : Preview( ask.Code );

	string UseShare( PicassoWorkshopAnimationAsk ask )
	{
		var kept = KeepShare( ask );
		return kept != "" ? kept : Play( LastKept );
	}

	string KeepShare( PicassoWorkshopAnimationAsk ask ) => ask is null ? "There is nothing to keep" : Keep( "", Named( ask.Code, ask.Name ) );

	// The body an animation's picture shows: yours, else the citizen; the share's own model only when it is one of
	// those (never a path read from a share)
	string StillModel( PicassoWorkshopStillAsk ask )
	{
		if ( ask is null ) return "";
		var mine = ask.MyModel ?? "";
		if ( ask.MadeFor != "" && (ask.MadeFor == mine || ask.MadeFor == CitizenPath) ) return ask.MadeFor;
		return mine != "" ? mine : CitizenPath;
	}

	// The workshop's stand-in: posed at the share's most telling moment
	bool StillDress( SkinnedModelRenderer stand ) => _stills is not null && _stills.Making is not null && Pose( stand, _stills.Making.Item, _still );

	// Poses a stand-in at the animation's most telling moment through player. Bone overrides show from the next frame,
	// so it is ready only once it was posed a frame ago (the cache then frames and draws the pose, not the stand it had);
	// false until then and while its bones can't be set
	bool Pose( SkinnedModelRenderer stand, string code, PicassoAnimationPlayer player )
	{
		if ( !stand.IsValid() || stand.SceneModel is null ) return false;
		var clip = ClipOf( code );
		if ( !clip.IsGood ) return true;
		var posed = player.Active && player.Body.IsValid() && player.Body.GameObject.Id == stand.GameObject.Id && player.Body.Model == stand.Model;
		if ( !posed && player.PlayClip( stand, RigOf( stand.Model ), clip ) != "" ) return true;
		player.Seek( StillTime( clip ) );
		return posed;
	}

	/// <summary>
	/// The picture of your saved animation <paramref name="id"/>: your character (the citizen when you have none)
	/// posed at its most telling moment, or null while it waits its turn (or can't be made: see
	/// <see cref="PictureFailed"/>). Made once per code and body and kept on disk.
	/// </summary>
	public Texture Picture( string id )
	{
		var entry = Library.Find( id );
		if ( entry is null ) return null;
		var model = CardModel();
		return Cards.Still( CardKey( entry, model ), model, entry.Code );
	}

	/// <summary>Whether <paramref name="id"/>'s picture couldn't be made (its card shows its length alone).</summary>
	public bool PictureFailed( string id )
	{
		var entry = Library.Find( id );
		return entry is null || Cards.Failed( CardKey( entry, CardModel() ) );
	}

	/// <summary>Before the cards are built: no card picture is in use until asked for again (see <see cref="SweepPictures"/>).</summary>
	public void HoldPictures()
	{
		if ( _cards is not null ) _cards.Hold();
	}

	/// <summary>After the cards are built: the pictures (and queued ones) no card asked for since <see cref="HoldPictures"/> are freed.</summary>
	public void SweepPictures()
	{
		if ( _cards is not null ) _cards.Sweep();
	}

	/// <summary>The cards are gone: every card picture made is freed and the queue dropped (they are read back from disk next time).</summary>
	public void ReleasePictures()
	{
		if ( _cards is not null ) _cards.Destroy();
	}

	string CardModel()
	{
		var model = Character();
		return model == "" ? CitizenPath : model;
	}

	// The picture's key: a fingerprint of the body and the code, worked out again only when either changed (cards ask
	// every frame while they wait)
	string CardKey( PicassoAnimationEntry entry, string model )
	{
		var at = entry.Id;
		if ( _cardKeys.ContainsKey( at ) && _cardModels[at] == model && _cardCodes[at] == entry.Code ) return _cardKeys[at];
		// "anim2": pictures framed on the pose (the first ones were framed on the stand-in before it)
		var key = ("anim2|" + model + "|" + entry.Code).Md5();
		_cardKeys[at] = key;
		_cardModels[at] = model;
		_cardCodes[at] = entry.Code;
		return key;
	}

	Dictionary<string, string> _cardKeys = new Dictionary<string, string>();
	Dictionary<string, string> _cardModels = new Dictionary<string, string>();
	Dictionary<string, string> _cardCodes = new Dictionary<string, string>();

	PicassoStillCache Cards
	{
		get
		{
			if ( _cards is not null ) return _cards;
			_cards = new PicassoStillCache( CardTag, CardFolder, CardSize );
			_cards.Spot = new Vector3( 0f, -8000f, -30000f );
			System.Func<SkinnedModelRenderer, bool> dress = CardDress;
			_cards.Dress = dress;
			System.Action<SkinnedModelRenderer> undress = CardUndress;
			_cards.Undress = undress;
			return _cards;
		}
	}

	bool CardDress( SkinnedModelRenderer stand ) => Pose( stand, _cards.DressData, _cardStill );

	void CardUndress( SkinnedModelRenderer stand ) => _cardStill.Release();

	void StillUndress( SkinnedModelRenderer stand ) => _still.Release();

	// Of eight moments through the clip, the one furthest from standing
	static float StillTime( PicassoAnimationClip clip )
	{
		if ( clip.Seconds <= 0f ) return 0f;
		var turns = new Rotation[PicassoAnimationBones.Count];
		var best = 0f;
		var most = -1f;
		for ( int i = 0; i < 8; i++ )
		{
			var t = clip.Seconds * (i + 0.5f) / 8f;
			clip.Sample( t, turns );
			var away = 0f;
			for ( int b = 0; b < turns.Length; b++ ) away += 1f - MathF.Abs( turns[b].w );
			if ( away > most )
			{
				most = away;
				best = t;
			}
		}
		return best;
	}

	// A share's code under its workshop name (the code's own when none)
	static string Named( string code, string name ) => string.IsNullOrWhiteSpace( name ) ? code : PicassoAnimationCode.Rename( code, name );

	// ------------------------------------------------------------------ sending

	void Send()
	{
		if ( !Networking.IsActive || !_pending ) return;
		if ( _net is null || !_net.IsValid() ) _net = Scene.GetSystem<PicassoAppearanceSystem>().Mine;
		if ( _net is null || !_net.IsValid() ) return;
		var now = RealTime.Now;
		if ( !_pace.Ready( now ) ) return;
		_pending = false;
		var text = _state.IsActive ? PicassoAnimationStore.WriteState( _state ) : "";
		if ( text is null || text == _sent ) return;
		_pace.Take( now );
		_sent = text;
		_net.SendAnimation( text );
	}

	// ------------------------------------------------------------------ the host

	/// <summary>On the host: dropped by the meter, refused after it, written.</summary>
	public int HostDropped => _meters.Refused;
	public int HostRefused { get; private set; }
	public int HostWrites { get; private set; }

	/// <summary>
	/// On the host: <paramref name="caller"/> sends their animation state. Metered first (a burst of 5, then 1 a
	/// second per connection; excess dropped unread), then: only the object's owner, at most
	/// <see cref="PicassoAnimationLimits.MostState"/> characters, a well-formed state whose code keeps every cap.
	/// Then written.
	/// </summary>
	public void HostReceive( PicassoAppearanceNet net, Connection caller, string text )
	{
		if ( !Networking.IsHost || caller is null ) return;
		if ( !_meters.Take( caller.Id.ToString(), RealTime.Now ) ) return;
		if ( !net.IsValid() || text is null || text.Length > PicassoAnimationLimits.MostState || caller.Id.ToString() != net.Owner )
		{
			HostRefused++;
			return;
		}
		var state = PicassoAnimationStore.ReadState( text );
		if ( state is null || (state.IsActive && !ClipOf( state.Code ).IsGood) )
		{
			HostRefused++;
			return;
		}
		if ( net.Animation == text ) return;
		net.Animation = text;
		HostWrites++;
	}

	// ------------------------------------------------------------------ other players

	/// <summary>Another player's animation player (checks), or null.</summary>
	public PicassoAnimationPlayer RemotePlayer( string id )
	{
		var remote = RemoteOf( id );
		return remote is null ? null : remote.Player;
	}

	PicassoAnimationRemote RemoteOf( string id )
	{
		for ( int i = 0; i < _remotes.Count; i++ )
			if ( _remotes[i].Id == id ) return _remotes[i];
		return null;
	}

	// Objects to proxy players, by owner; gone players let go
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
				remote = new PicassoAnimationRemote();
				remote.Id = net.Owner;
				remote.Player.GraphOnAfter = true;
				_remotes.Add( remote );
			}
			remote.Net = net;
			var at = owners.IndexOf( net.Owner );
			remote.Controller = at >= 0 ? players[at] : null;
		}
		for ( int i = _remotes.Count - 1; i >= 0; i-- )
		{
			if ( seen.Contains( _remotes[i].Id ) ) continue;
			_remotes[i].Let();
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
			if ( remote.Net is null || !remote.Net.IsValid() ) continue;
			var body = remote.Controller.IsValid() ? PicassoCharacterWatch.ShownBodyOf( remote.Controller.Renderer ) : null;
			if ( body != remote.Body || (body.IsValid() && remote.Player.Active && remote.Player.Body != Driven( body )) )
			{
				remote.Let();
				remote.Body = body;
			}
			if ( !body.IsValid() ) continue;

			// Their emote or pose shows: theirs steps aside
			var emote = remote.Net.Emote;
			if ( emote != remote.EmoteShown )
			{
				remote.EmoteShown = emote;
				var state = string.IsNullOrEmpty( emote ) ? null : PicassoPoseStore.ReadState( emote );
				remote.Emoting = state is not null && state.IsActive;
				if ( remote.Emoting ) remote.Player.Release();
				else remote.Shown = null;
			}
			if ( remote.Emoting ) continue;

			// One state read a frame for everyone
			var incoming = remote.Net.Animation;
			if ( !read && incoming is not null && incoming != remote.Shown )
			{
				read = true;
				ShowRemote( remote, body, incoming );
			}
			if ( !remote.Player.Active ) continue;
			if ( (body.WorldPosition - eye).Length > DriveReach ) continue;
			remote.Player.Update( Time.Delta );
			if ( remote.Player.Done ) remote.Player.Release();
		}
	}

	void ShowRemote( PicassoAnimationRemote remote, SkinnedModelRenderer body, string text )
	{
		remote.Shown = text;
		remote.Player.Release();
		var state = PicassoAnimationStore.ReadState( text );
		remote.Clip = state is not null && state.IsActive ? ClipOf( state.Code ) : null;
		if ( remote.Clip is null || !remote.Clip.IsGood ) return;
		var driven = Driven( body );
		remote.Player.PlayClip( driven, RigOf( driven.Model ), remote.Clip );
	}
}
