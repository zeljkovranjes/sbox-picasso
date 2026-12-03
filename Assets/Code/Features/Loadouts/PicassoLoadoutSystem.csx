/// <summary>
/// Loadouts: complete saved setups (player model, look, cosmetics, paint, effects, weapon skins, view model, and
/// whatever other features add through <see cref="PicassoLoadoutPart"/>) you switch to in one click, from the menu's
/// Loadouts page (1 to 9 there), or in play with the quick-switch key (tap: the next loadout; hold: the wheel).
/// Kept in <c>picasso/loadouts/</c> in the game's data folder, which Steam Cloud syncs (see <see cref="PicassoLoadoutStore"/>).
/// Applying goes through each feature's own saving API, so it is kept and other players see it as usual; it is one
/// Undo step (what the included sections were before is put back the same way).
/// </summary>
public sealed class PicassoLoadoutSystem : GameObjectSystem
{
	// The quick-switch key in picasso/ui.json ("" unbound, the default)
	const string KeyMemory = "loadouts/key";
	// A press shorter than this, with the mouse kept still, is a tap (the next loadout); longer opens the wheel
	const float TapSeconds = 0.25f;
	// Frames to wait after a save or an apply before the picture is taken (the body shows what it now wears)
	const int PictureFrames = 20;

	List<PicassoLoadoutPart> _parts = new List<PicassoLoadoutPart>();
	PicassoLoadoutBook _book = new PicassoLoadoutBook();
	PicassoLoadoutStore _store = new PicassoLoadoutStore();
	PicassoLoadoutThumbs _thumbs = new PicassoLoadoutThumbs();
	bool _loaded;
	PicassoLoadoutApply _applying;
	string _pictureFor = "";
	int _pictureIn;
	float _keyDownAt = -1f;
	// What the last switch replaced (its Undo), null when there is nothing to undo
	PicassoLoadout _undo;
	// The menu and the wheel's screen, kept once found (a hotload makes a fresh system, which finds them again) and
	// looked for at most every LookSeconds while there is none: a frame in play costs no scan of the scene
	const float LookSeconds = 0.5f;
	PicassoMenu _menu;
	float _menuLookedAt = -1f;
	PicassoLoadoutWheel _hud;
	float _hudLookedAt = -1f;

	/// <summary>Bumps on every change to the list or a loadout (pages rebuild on it).</summary>
	public int Version { get; private set; }

	/// <summary>Why the last call refused, in plain words; "" after one that worked.</summary>
	public string LastError { get; private set; } = "";

	/// <summary>The id of the loadout last put on (its card shows it), "" for none yet.</summary>
	public string LastApplied { get; private set; } = "";

	/// <summary>What the last apply left out (probes), one sentence each.</summary>
	public List<string> LastNotes { get; private set; } = new List<string>();

	public PicassoLoadoutSystem( Scene scene ) : base( scene )
	{
		Register( new PicassoLoadoutLookPart() );
		Register( new PicassoLoadoutCosmeticsPart() );
		Register( new PicassoLoadoutPaintPart() );
		Register( new PicassoLoadoutEffectsPart() );
		Register( new PicassoLoadoutWeaponsPart() );
		Register( new PicassoLoadoutViewModelPart() );
		if ( scene.IsEditor ) return;
		Listen( GameObjectSystem.Stage.StartUpdate, 2, Update, "PicassoLoadouts" );
	}

	// ------------------------------------------------------------------ parts

	/// <summary>Adds a feature's section (one with the same key is replaced), kept in <see cref="PicassoLoadoutPart.Order"/>.</summary>
	public void Register( PicassoLoadoutPart part )
	{
		if ( part is null || part.Key() == "" ) return;
		for ( int i = _parts.Count - 1; i >= 0; i-- )
			if ( _parts[i].Key() == part.Key() ) _parts.RemoveAt( i );
		var at = _parts.Count;
		for ( int i = 0; i < _parts.Count; i++ )
		{
			if ( _parts[i].Order() <= part.Order() ) continue;
			at = i;
			break;
		}
		_parts.Insert( at, part );
		Version++;
	}

	/// <summary>Every section known here, in the order they go on.</summary>
	public List<PicassoLoadoutPart> Parts => _parts;

	/// <summary>The part of <paramref name="key"/>, null when it isn't known here.</summary>
	public PicassoLoadoutPart PartOf( string key )
	{
		foreach ( var part in _parts )
			if ( part.Key() == key ) return part;
		return null;
	}

	// ------------------------------------------------------------------ the list

	/// <summary>Your loadouts in order (read from disk the first time).</summary>
	public List<PicassoLoadout> Loadouts
	{
		get
		{
			Load();
			return _book.Loadouts;
		}
	}

	/// <summary>Loadout <paramref name="id"/>, null when there is none.</summary>
	public PicassoLoadout Find( string id )
	{
		Load();
		return _book.Find( id );
	}

	/// <summary>Loadout <paramref name="id"/>'s picture, null when it has none yet.</summary>
	public Texture Picture( string id ) => _thumbs.Of( id );

	/// <summary>
	/// Frees the pictures replaced or deleted since the last call: the Loadouts page calls it as it builds its cards
	/// again (the wheel, hidden then, lets go of its own cards; it builds them again when it next shows).
	/// </summary>
	public void DropRetiredPictures()
	{
		if ( !_thumbs.HasRetired ) return;
		var wheel = FindHud( true );
		if ( wheel is not null )
		{
			if ( wheel.IsShown ) return;
			wheel.Release();
		}
		_thumbs.DropRetired();
	}

	/// <summary>Reads the folder again: loadouts that arrived (Steam Cloud, another PC) or went show up.</summary>
	public void Reload()
	{
		_loaded = false;
		Load();
	}

	void Load()
	{
		if ( _loaded ) return;
		_loaded = true;
		try
		{
			_store.Load( _book );
		}
		catch ( Exception e )
		{
			Log.Warning( $"Picasso loadouts: couldn't read the folder: {e.Message}" );
		}
		Version++;
	}

	/// <summary>Whether files were added or removed in the folder since it was read (another PC's, synced).</summary>
	public bool FolderChanged()
	{
		Load();
		var ids = _store.Ids();
		if ( ids.Count != _book.Count ) return true;
		foreach ( var id in ids )
			if ( _book.IndexOf( id ) < 0 ) return true;
		return false;
	}

	// ------------------------------------------------------------------ keeping

	/// <summary>
	/// Keeps everything you wear now as a new loadout named <paramref name="name"/> ("" for the next "Loadout N"), with
	/// every section (choose fewer with <see cref="SetIncluded"/>); its id, or "" with <see cref="LastError"/>.
	/// </summary>
	public string SaveCurrent( string name )
	{
		Load();
		LastError = "";
		if ( _book.IsFull ) return Fail( $"You have {PicassoLoadoutBook.MostLoadouts} loadouts: delete one first." );

		var loadout = Capture( null );
		loadout.Id = NewId();
		loadout.Name = name is null || name.Trim() == "" ? _book.NextName() : name;
		loadout.Created = loadout.Updated;
		if ( !_book.Insert( -1, loadout ) ) return Fail( "It couldn't be added." );
		if ( !_store.Write( loadout ) )
		{
			_book.Remove( loadout.Id );
			return Fail( TooBig( loadout ) );
		}
		Changed();
		WantPicture( loadout.Id, 0 );
		return loadout.Id;
	}

	/// <summary>Takes what you wear now into loadout <paramref name="id"/>'s included sections; false with <see cref="LastError"/>.</summary>
	public bool UpdateFromCurrent( string id )
	{
		var loadout = Find( id );
		if ( loadout is null ) return Refuse( "That loadout is gone." );
		var keys = loadout.SectionKeys();
		var fresh = Capture( keys );
		var updated = loadout.Copy();
		// Sections not known here (another version's) stay as they were
		foreach ( var key in fresh.SectionKeys() ) updated.Sections[key] = fresh.Sections[key];
		updated.Character = fresh.Character;
		updated.Updated = fresh.Updated;
		if ( !_store.Write( updated ) ) return Refuse( TooBig( updated ) );
		Replace( updated );
		WantPicture( id, 0 );
		return true;
	}

	/// <summary>
	/// Undo of <see cref="Rename"/>, <see cref="SetIncluded"/> or <see cref="UpdateFromCurrent"/>: puts back
	/// <paramref name="before"/> (a <see cref="PicassoLoadout.Copy"/> taken first) over the loadout with its id. Its
	/// picture stays the newest. False with <see cref="LastError"/> when that loadout is gone.
	/// </summary>
	public bool Revert( PicassoLoadout before )
	{
		if ( before is null || Find( before.Id ) is null ) return Refuse( "That loadout is gone." );
		var kept = before.Copy();
		kept.Name = _book.UniqueName( kept.Name, kept.Id );
		if ( !_store.Write( kept ) ) return Refuse( TooBig( kept ) );
		Replace( kept );
		return true;
	}

	/// <summary>Puts section <paramref name="key"/> in (taken from what you wear now) or leaves it out; at least one stays. False with <see cref="LastError"/>.</summary>
	public bool SetIncluded( string id, string key, bool included )
	{
		var loadout = Find( id );
		if ( loadout is null ) return Refuse( "That loadout is gone." );
		if ( loadout.Has( key ) == included ) return true;
		var updated = loadout.Copy();
		if ( included )
		{
			var part = PartOf( key );
			if ( part is null ) return Refuse( "That section isn't in this version." );
			updated.Sections[key] = ExportOf( part );
			if ( part.ForCharacter() ) updated.Character = CurrentCharacter();
		}
		else
		{
			if ( updated.Sections.Count <= 1 ) return Refuse( "A loadout keeps at least one section." );
			updated.Sections.Remove( key );
		}
		updated.Updated = Now();
		if ( !_store.Write( updated ) ) return Refuse( TooBig( updated ) );
		Replace( updated );
		return true;
	}

	/// <summary>Renames loadout <paramref name="id"/> (made unique); the name it got, or "" with <see cref="LastError"/>.</summary>
	public string Rename( string id, string name )
	{
		var loadout = Find( id );
		if ( loadout is null ) return Fail( "That loadout is gone." );
		var updated = loadout.Copy();
		updated.Name = _book.UniqueName( name, id );
		updated.Updated = Now();
		if ( !_store.Write( updated ) ) return Fail( TooBig( updated ) );
		Replace( updated );
		return updated.Name;
	}

	/// <summary>A copy of loadout <paramref name="id"/> just after it, "Name (copy)"; its id, or "" with <see cref="LastError"/>.</summary>
	public string Duplicate( string id )
	{
		var loadout = Find( id );
		if ( loadout is null ) return Fail( "That loadout is gone." );
		if ( _book.IsFull ) return Fail( $"You have {PicassoLoadoutBook.MostLoadouts} loadouts: delete one first." );
		var copy = loadout.Copy();
		copy.Id = NewId();
		copy.Created = Now();
		copy.Updated = copy.Created;
		_book.Insert( _book.IndexOf( id ) + 1, copy );
		_store.Write( copy );
		_thumbs.CopyPicture( id, copy.Id );
		Changed();
		return copy.Id;
	}

	/// <summary>Deletes loadout <paramref name="id"/> (file and picture); what <see cref="Restore"/> needs to bring it back, or null.</summary>
	public PicassoLoadoutGone Delete( string id )
	{
		Load();
		var index = _book.IndexOf( id );
		if ( index < 0 ) return null;
		var gone = new PicassoLoadoutGone();
		gone.Index = index;
		gone.Loadout = _book.Remove( id );
		// The picture stays until the folder is next read without its loadout (Undo brings the loadout back to it)
		_store.Delete( id );
		_thumbs.Forget( id );
		Changed();
		return gone;
	}

	/// <summary>Undo of <see cref="Delete"/>: puts it back in its place, with its picture.</summary>
	public bool Restore( PicassoLoadoutGone gone )
	{
		if ( gone is null || gone.Loadout is null ) return false;
		Load();
		if ( !_book.Insert( gone.Index, gone.Loadout ) ) return Refuse( "There is no room to bring it back." );
		_store.Write( gone.Loadout );
		Changed();
		return true;
	}

	/// <summary>Moves loadout <paramref name="id"/> to place <paramref name="index"/> (number keys follow the order).</summary>
	public void Move( string id, int index )
	{
		Load();
		if ( !_book.Move( id, index ) ) return;
		Changed();
	}

	// ------------------------------------------------------------------ sharing as code

	/// <summary>Loadout <paramref name="id"/> as text to share (its file's JSON without its id); "" when there is none.</summary>
	public string ExportCode( string id )
	{
		var loadout = Find( id );
		if ( loadout is null ) return "";
		var copy = loadout.Copy();
		copy.Id = "";
		return PicassoLoadoutStore.TextOf( copy );
	}

	/// <summary>Adds the loadout in <paramref name="code"/> (from <see cref="ExportCode"/>) at the end; its id, or "" with <see cref="LastError"/>.</summary>
	public string ImportCode( string code )
	{
		Load();
		LastError = "";
		code = (code ?? "").Trim();
		if ( code == "" ) return Fail( "Paste a loadout's code first." );
		if ( code.Length > PicassoLoadoutBook.MostCharacters ) return Fail( $"That code is too long ({code.Length / 1024} KB; at most {PicassoLoadoutBook.MostCharacters / 1024} KB)." );
		if ( _book.IsFull ) return Fail( $"You have {PicassoLoadoutBook.MostLoadouts} loadouts: delete one first." );
		PicassoLoadout loadout = null;
		try
		{
			loadout = Json.Deserialize<PicassoLoadout>( code );
		}
		catch ( Exception )
		{
			loadout = null;
		}
		if ( loadout is null || loadout.Sections is null || loadout.Sections.Count == 0 ) return Fail( "That isn't a loadout's code." );

		loadout.Id = NewId();
		loadout.Created = Now();
		loadout.Updated = loadout.Created;
		loadout.Character = loadout.Character ?? "";
		loadout.Name = loadout.Name ?? "";
		if ( !_book.Insert( -1, loadout ) ) return Fail( "It couldn't be added." );
		if ( !_store.Write( loadout ) )
		{
			_book.Remove( loadout.Id );
			return Fail( TooBig( loadout ) );
		}
		Changed();
		return loadout.Id;
	}

	// ------------------------------------------------------------------ putting on

	/// <summary>The loadout going on now ("" for none).</summary>
	public string Applying => _applying is null ? "" : _applying.Loadout.Id;

	/// <summary>
	/// Puts loadout <paramref name="id"/> on: every included section, through its feature; the model first, the rest
	/// once it has loaded. A toast says what went on, what was skipped, and offers Undo. False with <see cref="LastError"/>.
	/// </summary>
	public bool Apply( string id )
	{
		var loadout = Find( id );
		if ( loadout is null ) return Refuse( "That loadout is gone." );
		if ( _applying is not null ) return Refuse( $"Still putting on {_applying.Loadout.Name}." );
		LastError = "";

		var before = Capture( loadout.SectionKeys() );
		before.Name = "what you wore";
		_applying = new PicassoLoadoutApply( Scene, loadout.Copy(), _parts, before, false );
		LastApplied = id;
		Version++;
		Step();
		return true;
	}

	/// <summary>Puts on the loadout after the one last put on (the quick-switch key's tap); false when there are none.</summary>
	public bool ApplyNext()
	{
		Load();
		if ( _book.Count == 0 ) return Refuse( "You have no loadouts yet: keep one in the Picasso menu, Loadouts." );
		var index = _book.IndexOf( LastApplied );
		return Apply( _book.Loadouts[(index + 1) % _book.Count].Id );
	}

	/// <summary>Puts on loadout number <paramref name="number"/> (1 …) in the list; false when there is no such one.</summary>
	public bool ApplyNumber( int number )
	{
		Load();
		if ( number < 1 || number > _book.Count ) return Refuse( $"There is no loadout {number}." );
		return Apply( _book.Loadouts[number - 1].Id );
	}

	/// <summary>Whether the last switch can be undone (what it replaced is kept until the next one).</summary>
	public bool CanUndo => _undo is not null && _applying is null;

	/// <summary>Puts back what the last switch replaced (its toast's Undo, the wheel's Undo); false with <see cref="LastError"/>.</summary>
	public bool UndoLast()
	{
		if ( _applying is not null ) return Refuse( $"Still putting on {_applying.Loadout.Name}." );
		if ( _undo is null ) return Refuse( "There is no switch to undo." );
		var before = _undo;
		_undo = null;
		_applying = new PicassoLoadoutApply( Scene, before, _parts, null, true );
		Version++;
		Step();
		return true;
	}

	void Step()
	{
		var applying = _applying;
		if ( applying is null || !applying.Step() ) return;
		_applying = null;
		LastNotes = applying.Notes;
		Version++;

		var name = applying.IsUndo ? "" : applying.Loadout.Name;
		var text = applying.IsUndo ? "Back to what you wore" : $"{name} is on";
		if ( applying.Notes.Count > 0 ) text += ". " + string.Join( " ", applying.Notes );
		var kind = applying.Notes.Count > 0 ? "info" : "ok";
		if ( applying.IsUndo )
		{
			Notify( text, kind, "", null );
			return;
		}
		_undo = applying.Before;
		System.Action undo = () =>
		{
			if ( !UndoLast() ) Notify( LastError, "error", "", null );
		};
		Notify( text, kind, "Undo", undo );
		// A loadout without a picture gets one once it shows
		if ( !FileSystem.Data.FileExists( PicassoLoadoutThumbs.PathOf( applying.Loadout.Id ) ) ) WantPicture( applying.Loadout.Id, PictureFrames );
	}

	// ------------------------------------------------------------------ every frame

	void Update()
	{
		if ( !Game.IsPlaying || Scene != Game.ActiveScene ) return;
		if ( _applying is not null ) Step();
		TakePicture();
		QuickKey();
	}

	void TakePicture()
	{
		if ( _pictureFor == "" ) return;
		if ( _pictureIn > 0 )
		{
			_pictureIn--;
			return;
		}
		var id = _pictureFor;
		_pictureFor = "";
		if ( Find( id ) is null ) return;
		var watch = Scene.GetSystem<PicassoCharacterWatch>();
		var body = watch is null ? null : watch.Body;
		if ( _thumbs.Render( Scene, body, id ) ) Version++;
	}

	void WantPicture( string id, int frames )
	{
		_pictureFor = id;
		_pictureIn = frames;
	}

	// The quick-switch key in play (the menu has its own number keys): a tap puts on the next loadout, holding shows
	// the wheel, and letting go puts on the one aimed at
	void QuickKey()
	{
		var key = QuickSwitchKey();
		// While the key is held, a menu not found yet is looked for at once
		if ( key == "" || MenuOpen( Input.Keyboard.Down( key ) ) )
		{
			HideWheel();
			_keyDownAt = -1f;
			return;
		}

		if ( Input.Keyboard.Pressed( key ) ) _keyDownAt = RealTime.Now;
		if ( _keyDownAt < 0f ) return;

		var held = RealTime.Now - _keyDownAt;
		var wheel = FindHud( false );
		if ( Input.Keyboard.Down( key ) )
		{
			if ( held < TapSeconds ) return;
			if ( wheel is null ) wheel = MakeHud();
			wheel.Show( this );
			return;
		}

		_keyDownAt = -1f;
		if ( wheel is not null && wheel.IsShown )
		{
			var picked = wheel.Picked;
			wheel.Hide();
			var ok = picked == "" || (picked == "undo" ? UndoLast() : Apply( picked ));
			if ( !ok ) Notify( LastError, "error", "", null );
			return;
		}
		if ( !ApplyNext() ) Notify( LastError, "error", "", null );
	}

	void HideWheel()
	{
		var wheel = FindHud( false );
		if ( wheel is not null && wheel.IsShown ) wheel.Hide();
	}

	/// <summary>The quick-switch key's name ("g"), "" while unbound (the default).</summary>
	public static string QuickSwitchKey() => PicassoUiMemory.Get( KeyMemory, "" );

	/// <summary>Makes <paramref name="key"/> the quick-switch key ("" unbinds); "" when done, else why not.</summary>
	public static string SetQuickSwitchKey( string key )
	{
		var name = PicassoMenuKeyName.Normalize( key ?? "" );
		if ( name != "" && name == PicassoMenuKeyBinding.Key() ) return $"{PicassoMenuKeyName.Label( name )} opens the Picasso menu: pick another key.";
		if ( name == "escape" ) return "Escape can't switch loadouts.";
		PicassoUiMemory.Set( KeyMemory, name );
		PicassoUiMemory.Flush( true );
		return "";
	}

	bool MenuOpen( bool now )
	{
		var menu = FindMenu( now );
		return menu is not null && menu.Active;
	}

	// The menu (an open one first), null while there is none; looked for now when `now`, else at most every LookSeconds
	PicassoMenu FindMenu( bool now )
	{
		if ( _menu.IsValid() ) return _menu;
		var at = RealTime.Now;
		if ( !now && _menuLookedAt >= 0f && at - _menuLookedAt < LookSeconds ) return null;
		_menuLookedAt = at;
		_menu = null;
		foreach ( var found in Scene.GetAllComponents<PicassoMenu>() )
		{
			if ( _menu is null || found.Active ) _menu = found;
			if ( found.Active ) break;
		}
		return _menu;
	}

	// ------------------------------------------------------------------ toasts and the wheel's screen

	/// <summary>A toast over the menu when it is open, else over the game (the wheel's screen).</summary>
	public void Notify( string text, string kind, string actionLabel, System.Action action )
	{
		var menu = FindMenu( true );
		if ( menu is not null && menu.Active && menu.Panel is not null )
		{
			PicassoToasts.Show( menu.Panel, text, kind, actionLabel, action );
			return;
		}
		var hud = FindHud( false ) ?? MakeHud();
		if ( hud is not null && hud.Panel is not null ) PicassoToasts.Show( hud.Panel, text, kind, actionLabel, action );
	}

	// The wheel's screen, null while there is none; looked for now when `now`, else at most every LookSeconds
	PicassoLoadoutWheel FindHud( bool now )
	{
		if ( _hud.IsValid() ) return _hud;
		var at = RealTime.Now;
		if ( !now && _hudLookedAt >= 0f && at - _hudLookedAt < LookSeconds ) return null;
		_hudLookedAt = at;
		_hud = null;
		foreach ( var found in Scene.GetAllComponents<PicassoLoadoutWheel>() )
		{
			_hud = found;
			break;
		}
		return _hud;
	}

	// The wheel's screen, made when there is none (one left by a hotloaded system is taken instead)
	PicassoLoadoutWheel MakeHud()
	{
		var found = FindHud( true );
		if ( found is not null ) return found;
		var screen = new GameObject( true, "Picasso Loadouts" );
		screen.Flags |= GameObjectFlags.NotSaved | GameObjectFlags.NotNetworked;
		screen.NetworkMode = NetworkMode.Never;
		var panel = screen.AddComponent<ScreenPanel>();
		panel.ZIndex = 200;
		_hud = screen.AddComponent<PicassoLoadoutWheel>();
		return _hud;
	}

	// ------------------------------------------------------------------ helpers

	// What you wear now, for the parts of keys (null: every part)
	PicassoLoadout Capture( List<string> keys )
	{
		var loadout = new PicassoLoadout();
		loadout.Character = CurrentCharacter();
		loadout.Updated = Now();
		foreach ( var part in _parts )
		{
			if ( keys is not null && !keys.Contains( part.Key() ) ) continue;
			loadout.Sections[part.Key()] = ExportOf( part );
		}
		return loadout;
	}

	string ExportOf( PicassoLoadoutPart part )
	{
		try
		{
			return part.Export( Scene ) ?? "";
		}
		catch ( Exception e )
		{
			Log.Warning( $"Picasso loadouts: {part.Key()} couldn't be kept: {e.Message}" );
			return "";
		}
	}

	string CurrentCharacter()
	{
		var watch = Scene.GetSystem<PicassoCharacterWatch>();
		return watch is null || watch.Body is null ? "" : watch.Character;
	}

	void Replace( PicassoLoadout updated )
	{
		var index = _book.IndexOf( updated.Id );
		if ( index >= 0 ) _book.Loadouts[index] = updated;
		Changed();
	}

	void Changed()
	{
		_store.WriteIndex( _book );
		Version++;
	}

	// The biggest section named, so you know what to leave out
	string TooBig( PicassoLoadout loadout )
	{
		var biggest = "";
		var size = 0;
		foreach ( var key in loadout.SectionKeys() )
		{
			var text = loadout.Section( key );
			if ( text.Length <= size ) continue;
			size = text.Length;
			var part = PartOf( key );
			biggest = part is null ? key : part.Title();
		}
		return $"Too big to keep ({PicassoLoadoutStore.TextOf( loadout ).Length / 1024} KB, at most {PicassoLoadoutBook.MostCharacters / 1024} KB): leave {biggest} out.";
	}

	static string NewId() => System.Guid.NewGuid().ToString().Replace( "-", "" ).Substring( 0, 16 );

	static long Now() => System.DateTime.UtcNow.Ticks;

	string Fail( string why )
	{
		LastError = why;
		return "";
	}

	bool Refuse( string why )
	{
		LastError = why;
		return false;
	}
}
