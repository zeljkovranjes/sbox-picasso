/// <summary>
/// The Poses page in the menu's page frame. Tabs: Emotes (looping and one-shot), Poses (held presets) and Mine (poses
/// you saved for this character), as cards of 12 a page with small pictures made one at a time. A click plays or holds
/// it; right-click or More: Play, Hold this frame, Favourite, Put on the wheel ▸, Edit a copy, and for yours Rename,
/// Publish, Delete (with Undo). Footer: Stop (secondary), New pose (primary, the editor). Folded In play: hide the
/// weapon, the wheel key, the photo mode key. While editing, the page holds the editor's panel (see
/// <see cref="PicassoPoseEditorPanel"/>) and the world takes joint clicks.
/// </summary>
public sealed class PicassoPosesPage : Sandbox.UI.Panel
{
	const string StyleSheetPath = "/Code/Features/Poses/PicassoPoses.scss";
	const string ControlsPath = "/Code/Core/Controls/PicassoControls.scss";
	const string TabMemory = "poses/tab";
	const string PageMemory = "poses/page";
	const int PerPage = 12;
	const string ListHelp = "Click an emote or pose to play it, or make your own with New pose.";

	Scene _scene;
	PicassoPoseSystem _poses;
	PicassoPageFrame _frame;
	Sandbox.UI.Panel _body;
	PicassoPager _pager;
	PicassoPoseThumbs _thumbs = new PicassoPoseThumbs();
	PicassoPoseEditor _editor;
	PicassoPoseEditorPanel _editorPanel;
	PicassoIconButton _undo;
	PicassoIconButton _redo;
	List<Sandbox.UI.Panel> _waiting = new List<Sandbox.UI.Panel>();
	List<string> _waitingKeys = new List<string>();
	List<PicassoEmote> _waitingEmotes = new List<PicassoEmote>();
	List<PicassoPoseFile> _waitingPoses = new List<PicassoPoseFile>();
	string _tab = "emotes";
	string _query = "";
	int _page;
	int _shownChanges = -1;
	string _shownPlaying = "";

	public PicassoPosesPage( Scene scene )
	{
		_scene = scene;
		_poses = scene.GetSystem<PicassoPoseSystem>();
		StyleSheet.Load( ControlsPath );
		StyleSheet.Load( StyleSheetPath );
		AddClass( "picasso-poses" );
		_editor = new PicassoPoseEditor( scene, _poses );

		_frame = AddChild( new PicassoPageFrame( "Poses", "Search emotes and poses" ) );
		_body = _frame.Body;
		System.Action fold = () => PicassoMenuSection.Fold( this );
		_frame.AddClose( fold );
		System.Action photo = () => PicassoPhotoMode.Open( _scene );
		_frame.Tools.AddChild( new PicassoIconButton( "camera", "Photo mode", PicassoMenuKeyName.Label( _poses.Prefs.PhotoKey ), photo ) );
		System.Action undo = () => Undo();
		_undo = _frame.Tools.AddChild( new PicassoIconButton( "undo", "Undo", "Ctrl+Z", undo ) );
		System.Action redo = () => Redo();
		_redo = _frame.Tools.AddChild( new PicassoIconButton( "redo", "Redo", "Ctrl+Y", redo ) );
		_frame.SetHelp( ListHelp );
		System.Action<string> searched = query =>
		{
			_query = (query ?? "").Trim().ToLowerInvariant();
			_page = 0;
			Rebuild();
		};
		_frame.SearchChanged = searched;

		World = new PicassoWorldInput();
		System.Action<PicassoKey> key = OnKey;
		World.Key = key;
		System.Action<string> pressed = button =>
		{
			var props = Props;
			if ( props is null || !props.Pressed( button ) ) _editor.Pressed( button );
		};
		World.Pressed = pressed;
		System.Action<string> released = button =>
		{
			var props = Props;
			if ( props is null || !props.Released( button ) ) _editor.Released( button );
		};
		World.Released = released;
		System.Func<bool> busy = () => _editor.Busy || (Props is not null && Props.Busy);
		World.Busy = busy;

		_tab = PicassoUiMemory.Get( TabMemory, "emotes" );
		_page = PicassoUiMemory.GetNumber( PageMemory, 0 );
		Rebuild();
	}

	public Sandbox.UI.Panel MouseOwner => this;

	// The editor's props, while editing
	PicassoPoseScene Props => _editorPanel is not null && _editorPanel.IsValid() ? _editorPanel.Props : null;

	/// <summary>Set by the menu: opens the workshop's publish wizard for saved pose <c>index</c>.</summary>
	public System.Action<int> Publish { get; set; }
	public PicassoWorldInput World { get; private set; }

	/// <summary>Opens the editor on <paramref name="start"/> (null: what your character shows now).</summary>
	public void EditPose( PicassoPoseFile start, int savedIndex )
	{
		if ( _poses is null ) return;
		var why = _editor.WhyNot;
		if ( why != "" )
		{
			PicassoToasts.Show( this, why, "error", "", null );
			return;
		}
		_editor.Open( start );
		_body.DeleteChildren( true );
		_frame.Footer.DeleteChildren( true );
		_frame.Title = "Edit pose";
		// The editor has its own undo and redo beside its tools, and its own status line
		_undo.AddClass( "hidden" );
		_redo.AddClass( "hidden" );
		_frame.SetHelp( "" );
		System.Action done = CloseEditor;
		_editorPanel = _body.AddChild( new PicassoPoseEditorPanel( _scene, _poses, _editor, _thumbs, _frame.Footer, start, savedIndex, done ) );
	}

	/// <summary>Go back: the editor first (its joint, then the editor itself).</summary>
	public bool Back()
	{
		if ( _editor.IsOpen )
		{
			if ( _editor.Picked >= 0 || _editor.Busy ) return _editor.Key( EscapeKey() );
			CloseEditor();
			return true;
		}
		return false;
	}

	public override void OnDeleted()
	{
		base.OnDeleted();
		_editor.Destroy();
		_thumbs.Destroy();
	}

	public override void Tick()
	{
		base.Tick();
		if ( _poses is null ) return;
		var body = _poses.Body;
		_thumbs.Step( _poses, body is not null && body.IsValid() ? body.Model : null );
		if ( _editor.IsOpen )
		{
			_editor.Tick();
			if ( !_editor.IsOpen ) CloseEditor();
			return;
		}
		FillWaiting();
		var playing = _poses.State.Emote + "|" + (_poses.State.Pose is null ? "" : _poses.State.Pose.Name);
		if ( _poses.Changes != _shownChanges || playing != _shownPlaying ) Rebuild();
	}

	void CloseEditor()
	{
		_editor.Close();
		_editorPanel = null;
		_frame.Title = "Poses";
		_undo.RemoveClass( "hidden" );
		_redo.RemoveClass( "hidden" );
		_frame.SetHelp( ListHelp );
		Rebuild();
	}

	void Undo()
	{
		if ( _editor.IsOpen ) _editor.Undo();
		else if ( _poses.Undo() ) Rebuild();
	}

	void Redo()
	{
		if ( _editor.IsOpen ) _editor.Redo();
		else if ( _poses.Redo() ) Rebuild();
	}

	void OnKey( PicassoKey key )
	{
		if ( _editor.IsOpen )
		{
			var props = Props;
			if ( (props is not null && props.Key( key )) || _editor.Key( key ) ) key.Used = true;
			return;
		}
		if ( key.Ctrl && key.Button == "z" )
		{
			Undo();
			key.Used = true;
			return;
		}
		if ( key.Ctrl && key.Button == "y" )
		{
			Redo();
			key.Used = true;
			return;
		}
		if ( _pager is not null && _pager.Key( key.Button ) ) key.Used = true;
	}

	static PicassoKey EscapeKey()
	{
		var key = new PicassoKey();
		key.Button = "escape";
		return key;
	}

	// ------------------------------------------------------------------ building

	void Rebuild()
	{
		if ( _editor.IsOpen ) return;
		_body.DeleteChildren( true );
		_frame.Footer.DeleteChildren( true );
		_pager = null;
		_waiting.Clear();
		_waitingKeys.Clear();
		_waitingEmotes.Clear();
		_waitingPoses.Clear();
		if ( _poses is null ) return;
		_shownChanges = _poses.Changes;
		_shownPlaying = _poses.State.Emote + "|" + (_poses.State.Pose is null ? "" : _poses.State.Pose.Name);

		var tabs = _body.AddChild( new PicassoSegmented() );
		tabs.Add( "emotes", "Emotes", "", "Moves that play" );
		tabs.Add( "poses", "Poses", "", "Held still" );
		tabs.Add( "mine", "Mine", "", "Poses you made for this character" );
		tabs.Set( _tab, false );
		System.Action<string> picked = value =>
		{
			_tab = value;
			_page = 0;
			PicassoUiMemory.Set( TabMemory, value );
			Rebuild();
		};
		tabs.Changed = picked;

		var grid = _body.AddChild<Sandbox.UI.Panel>( "pose-grid" );
		var count = 0;
		if ( _tab == "mine" ) count = MineCards( grid );
		else count = CatalogCards( grid, _tab == "poses" );

		var pages = Math.Max( 1, (count + PerPage - 1) / PerPage );
		if ( pages > 1 )
		{
			_pager = _body.AddChild( new PicassoPager() );
			_pager.Set( _page, pages );
			System.Action<int> turned = page =>
			{
				_page = page;
				PicassoUiMemory.SetNumber( PageMemory, page );
				Rebuild();
			};
			_pager.Changed = turned;
		}
		InPlay();

		System.Action stop = () => _poses.Stop();
		var stopButton = _frame.Footer.AddChild( new PicassoButton( "Stop", "secondary", stop ) );
		if ( !_poses.State.IsActive ) stopButton.SetEnabled( false, "Nothing plays" );
		System.Action create = () => EditPose( null, -1 );
		var newButton = _frame.Footer.AddChild( new PicassoButton( "New pose", "primary", create ) );
		var why = _editor.WhyNot;
		if ( why != "" ) newButton.SetEnabled( false, why );
	}

	int CatalogCards( Sandbox.UI.Panel grid, bool poses )
	{
		var all = _poses.Catalog.Matching( poses, _query );
		// Favourites first, the catalog's order otherwise
		var shown = new List<PicassoEmote>();
		foreach ( var emote in all )
			if ( _poses.Prefs.IsFavourite( emote.Id ) ) shown.Add( emote );
		foreach ( var emote in all )
			if ( !_poses.Prefs.IsFavourite( emote.Id ) ) shown.Add( emote );
		_page = Math.Clamp( _page, 0, Math.Max( 0, (shown.Count - 1) / PerPage ) );
		for ( int i = _page * PerPage; i < Math.Min( shown.Count, (_page + 1) * PerPage ); i++ ) EmoteCard( grid, shown[i] );
		if ( shown.Count == 0 ) Hint( grid, "Nothing matches the search." ).AddClass( "empty" );
		return shown.Count;
	}

	int MineCards( Sandbox.UI.Panel grid )
	{
		var library = _poses.Library;
		var shown = new List<int>();
		for ( int i = 0; i < library.Poses.Count; i++ )
			if ( _query == "" || library.Poses[i].Name.ToLowerInvariant().Contains( _query ) ) shown.Add( i );
		_page = Math.Clamp( _page, 0, Math.Max( 0, (shown.Count - 1) / PerPage ) );
		for ( int i = _page * PerPage; i < Math.Min( shown.Count, (_page + 1) * PerPage ); i++ ) SavedCard( grid, shown[i] );
		if ( library.Poses.Count == 0 ) Hint( grid, "No poses yet. New pose makes one, joint by joint." ).AddClass( "empty" );
		else if ( shown.Count == 0 ) Hint( grid, "No pose matches the search." ).AddClass( "empty" );
		return shown.Count;
	}

	void EmoteCard( Sandbox.UI.Panel grid, PicassoEmote emote )
	{
		var id = emote.Id;
		var why = _poses.WhyNot( emote );
		var card = Card( grid, "e:" + id, emote, null, emote.Name, emote.IsPose ? "Pose" : emote.Kind == PicassoEmoteKind.Loop ? "Loops" : "Once" );
		card.SetClass( "playing", _poses.State.Emote == id );
		card.SetClass( "unavailable", why != "" );
		if ( why != "" ) card.Tooltip = why;
		if ( _poses.Prefs.IsFavourite( id ) ) PicassoIcons.Add( card, "star-filled" ).AddClass( "pose-favourite" );
		System.Action play = () =>
		{
			if ( why != "" ) PicassoToasts.Show( this, why, "error", "", null );
			else _poses.Play( id );
		};
		card.AddEventListener( "onclick", play );
		System.Action<Sandbox.UI.PanelEvent> right = e => EmoteMenu( emote );
		card.AddEventListener( "onrightclick", right );
		System.Action more = () => EmoteMenu( emote );
		card.AddChild( new PicassoIconButton( "more", "More", "", more ) ).AddClass( "pose-more" );
	}

	void SavedCard( Sandbox.UI.Panel grid, int index )
	{
		var pose = _poses.Library.Poses[index];
		var card = Card( grid, "m:" + index + ":" + PicassoPoseStore.Print( pose ), null, pose, pose.Name, pose.Props.Count > 0 ? pose.Props.Count + " props" : "Pose" );
		card.SetClass( "playing", _poses.State.Pose is not null && _poses.State.Pose.Name == pose.Name );
		var missing = _poses.MissingMounts( Json.Serialize( pose ) );
		if ( missing.Count > 0 )
		{
			card.AddClass( "unavailable" );
			card.Tooltip = "You need these games mounted to use this pose: " + MountTitles( missing );
		}
		System.Action use = () =>
		{
			if ( missing.Count > 0 ) PicassoToasts.Show( this, "You need these games mounted to use this pose: " + MountTitles( missing ), "error", "", null );
			else _poses.UsePose( pose );
		};
		card.AddEventListener( "onclick", use );
		System.Action edit = () => EditPose( pose, index );
		card.AddEventListener( "ondoubleclick", edit );
		System.Action<Sandbox.UI.PanelEvent> right = e => SavedMenu( index );
		card.AddEventListener( "onrightclick", right );
		System.Action more = () => SavedMenu( index );
		card.AddChild( new PicassoIconButton( "more", "More", "", more ) ).AddClass( "pose-more" );
	}

	string MountTitles( List<string> mounts )
	{
		var titles = new List<string>();
		foreach ( var mount in mounts ) titles.Add( _poses.MountTitle( mount ) );
		return string.Join( ", ", titles );
	}

	Sandbox.UI.Panel Card( Sandbox.UI.Panel grid, string key, PicassoEmote emote, PicassoPoseFile pose, string name, string kind )
	{
		var card = grid.AddChild<Sandbox.UI.Panel>( "pose-card" );
		var picture = card.AddChild<Sandbox.UI.Panel>( "pose-picture" );
		var texture = _thumbs.Get( key, emote, pose );
		if ( texture is not null ) picture.Style.SetBackgroundImage( texture );
		else
		{
			// Made later, one at a time: filled in by FillWaiting
			picture.AddClass( "waiting" );
			_waiting.Add( picture );
			_waitingKeys.Add( key );
			_waitingEmotes.Add( emote );
			_waitingPoses.Add( pose );
		}
		var label = card.AddChild( new Sandbox.UI.Label( name ) );
		label.AddClass( "pose-name" );
		PicassoText.Clip( label );
		card.AddChild( new Sandbox.UI.Label( kind ) ).AddClass( "pose-kind" );
		return card;
	}

	// Pictures made since the cards were built
	void FillWaiting()
	{
		for ( int i = _waiting.Count - 1; i >= 0; i-- )
		{
			if ( !_waiting[i].IsValid() )
			{
				Forget( i );
				continue;
			}
			var texture = _thumbs.Get( _waitingKeys[i], _waitingEmotes[i], _waitingPoses[i] );
			if ( texture is null ) continue;
			_waiting[i].Style.SetBackgroundImage( texture );
			_waiting[i].RemoveClass( "waiting" );
			Forget( i );
		}
	}

	void Forget( int i )
	{
		_waiting.RemoveAt( i );
		_waitingKeys.RemoveAt( i );
		_waitingEmotes.RemoveAt( i );
		_waitingPoses.RemoveAt( i );
	}

	void EmoteMenu( PicassoEmote emote )
	{
		var id = emote.Id;
		var why = _poses.WhyNot( emote );
		var menu = PicassoContextMenu.OpenAt( this, Mouse.Position );
		System.Action play = () => _poses.Play( id );
		menu.Add( "play", emote.IsPose ? "Hold" : "Play", "Click", why == "", why, play );
		if ( !emote.IsPose )
		{
			System.Action<PicassoContextMenu> frames = sub =>
			{
				for ( int f = 1; f <= 4; f++ )
				{
					var at = f / 5f;
					System.Action hold = () => _poses.Hold( id, at );
					sub.Add( "pause", "Hold at " + (f * 20) + "%", "", why == "", why, hold );
				}
			};
			menu.AddSubmenu( "pause", "Hold a frame", frames );
		}
		var favourite = _poses.Prefs.IsFavourite( id );
		System.Action star = () => _poses.ToggleFavourite( id );
		menu.Add( favourite ? "star-filled" : "star-outline", favourite ? "Unfavourite" : "Favourite", "", true, "", star );
		System.Action<PicassoContextMenu> slots = sub => FillWheel( sub, id );
		menu.AddSubmenu( "loadout-wheel", "Put on the wheel", slots );
		System.Action edit = () =>
		{
			_poses.Play( id );
			EditPose( null, -1 );
		};
		menu.Add( "edit", "Edit a copy", "", why == "", why, edit );
	}

	void SavedMenu( int index )
	{
		var library = _poses.Library;
		if ( index < 0 || index >= library.Poses.Count ) return;
		var pose = library.Poses[index];
		var menu = PicassoContextMenu.OpenAt( this, Mouse.Position );
		System.Action use = () => _poses.UsePose( pose );
		var missing = _poses.MissingMounts( Json.Serialize( pose ) );
		menu.Add( "play", "Use", "Click", missing.Count == 0, "You need these games mounted to use this pose", use );
		System.Action edit = () => EditPose( pose, index );
		menu.Add( "edit", "Edit", "Double-click", true, "", edit );
		var id = PicassoPosePrefs.SavedId( pose.Name );
		System.Action<PicassoContextMenu> slots = sub => FillWheel( sub, id );
		menu.AddSubmenu( "loadout-wheel", "Put on the wheel", slots );
		System.Action share = () =>
		{
			var publish = Publish;
			if ( publish is not null ) publish( index );
		};
		var offline = PicassoWorkshopSystem.OfflineWhy();
		menu.Add( "upload", "Publish to the workshop", "", offline == "", offline, share );
		System.Action delete = () =>
		{
			_poses.Delete( index );
			System.Action undo = () => _poses.Undo();
			PicassoToasts.Show( this, "Deleted " + pose.Name, "ok", "Undo", undo );
		};
		menu.Add( "delete", "Delete", "", true, "", delete );
	}

	void FillWheel( PicassoContextMenu sub, string id )
	{
		for ( int slot = 0; slot < PicassoPosePrefs.WheelSlots; slot++ )
		{
			var at = slot;
			var now = _poses.Prefs.Wheel[slot];
			var emote = _poses.Catalog.Find( now );
			var said = now == "" ? "empty" : emote is not null ? emote.Name : PicassoPosePrefs.SavedName( now );
			System.Action put = () => _poses.SetWheel( at, id );
			sub.Add( "loadout-wheel", "Slot " + (slot + 1) + ": " + said, "", now != id, "It is there", put );
		}
	}

	// In play (folded): hide the weapon, the wheel's key, photo mode's key
	void InPlay()
	{
		var section = _body.AddChild( new PicassoPropertySection( "In play", false ) );
		var hide = section.Add( new PicassoPropertyRow( "Hide weapon", "toggle" ) );
		hide.SetHint( "While you emote or pose, your weapon is put away (others see it too)." );
		var toggle = hide.AddToggle();
		toggle.Default = true;
		toggle.Set( _poses.Prefs.HideWeapon, false );
		System.Action<bool> hidden = on => _poses.SetHideWeapon( on );
		toggle.Changed = hidden;

		var wheel = section.Add( new PicassoPropertyRow( "Emote wheel key", "key" ) );
		wheel.SetHint( "Hold it in play for the wheel; let go over an emote to play it." );
		System.Func<string> wheelNow = () => _poses.Prefs.WheelKey;
		System.Action<string> wheelKey = value => _poses.SetWheelKey( value );
		wheel.AddControl( new PicassoPoseKeyField( wheelNow, wheelKey ) );

		var photo = section.Add( new PicassoPropertyRow( "Photo mode key", "key" ) );
		photo.SetHint( "Opens photo mode in play." );
		System.Func<string> photoNow = () => _poses.Prefs.PhotoKey;
		System.Action<string> photoKey = value => _poses.SetPhotoKey( value );
		photo.AddControl( new PicassoPoseKeyField( photoNow, photoKey ) );
	}

	static Sandbox.UI.Label Hint( Sandbox.UI.Panel parent, string text )
	{
		var hint = parent.AddChild( new Sandbox.UI.Label( text ) );
		hint.AddClass( "picasso-hint" );
		return hint;
	}
}
