/// <summary>
/// The Scenes section: a workspace (the section rail hidden) that edits the real world you play in, everyone seeing it.
/// - Top bar: the scene you add to (your scenes, scenes you were invited to, the World for the map itself; New scene),
///   the mode (Select V, Paint B, Sticker K), grid snapping, Undo and Redo, who may edit the scene, Files (save and
///   load, on this computer only), and for the host the history of everyone's changes.
/// - Stage, bottom middle: the place bar (<see cref="PicassoScenesShelf"/>: Prop, Character, Light, then the last things
///   placed). Prop and Character open the add palette over it (<see cref="PicassoScenesPalette"/>); Shift+A, or Add in
///   the 3D view's menu, opens it at the mouse and places what you pick on that spot.
/// - Left dock: the scene's objects (its outliner: the count and Pick all in its header, a search once it is long, your
///   caps at its foot while you have any); an empty scene has none, so it hides.
/// - Right dock: the picked objects' properties (<see cref="PicassoScenesInspector"/>), or the brush in Paint and
///   Sticker modes; with nothing picked it holds nothing, so it hides.
/// - Stage, just above the place bar: what the gizmo does or the mode asks, the keys as chips, or what an empty scene needs.
/// - 3D view: <see cref="PicassoScenesEditor"/>; other editors' cursors and names (<see cref="PicassoScenesPresence"/>).
/// </summary>
public sealed class PicassoScenesPage : PicassoWorkspace
{
	const string StyleSheetPath = "/Code/Features/Scenes/PicassoScenes.scss";
	const string Memory = "scenes/";
	const float LoadPerSecond = 8f;

	Scene _scene;
	PicassoScenesSystem _system;
	PicassoScenesEditor _editor;
	PicassoDropdown _scenes;
	PicassoSegmented _modes;
	PicassoIconButton _snap;
	PicassoIconButton _undo;
	PicassoIconButton _redo;
	PicassoIconButton _people;
	PicassoIconButton _history;
	Sandbox.UI.Panel _outliner;
	Sandbox.UI.Panel _list;
	Sandbox.UI.Label _count;
	PicassoTextField _search;
	string _searchShown = "";
	int _objectCount;
	Sandbox.UI.Panel _hint;
	Sandbox.UI.Panel _caps;
	Sandbox.UI.Label _capsProps;
	Sandbox.UI.Label _capsNpcs;
	PicassoScenesShelf _shelf;
	Sandbox.UI.Panel _names;
	Sandbox.UI.Panel _closed;
	PicassoScenesInspector _inspector;
	PicassoScenesBrush _brush;
	List<Sandbox.UI.Label> _nameLabels = new List<Sandbox.UI.Label>();
	int _changesShown = -1;
	string _workingShown = "?";
	string _modeShown = "";
	string _statusShown = "";
	// The caps as last shown: props, their cap, characters, their cap (-2: never shown)
	int[] _capsShown = new int[] { -2, -2, -2, -2 };
	// When a new scene was last asked for (the scene you worked in was deleted: one more, at most every 3 s)
	float _askedAt = -10f;
	// A scene being loaded: its items, sent a few a second
	List<PicassoSceneItem> _loading = new List<PicassoSceneItem>();
	float _loadedAt;
	int _loadTotal;
	int _loadRefused;
	string _loadName = "";

	public PicassoWorldInput World { get; private set; }

	/// <summary>The 3D editing and the right dock (checks and probes drive them as a player would).</summary>
	public PicassoScenesEditor Editor => _editor;
	public PicassoScenesInspector Inspector => _inspector;

	/// <summary>The pictures of the add palette's rows and the place bar's recent things.</summary>
	public PicassoScenesStills Stills { get; private set; } = new PicassoScenesStills();

	/// <summary>The last things placed, newest first (remembered); <see cref="RecentVersion"/> counts their changes.</summary>
	public List<PicassoSceneItem> Recent { get; private set; } = new List<PicassoSceneItem>();
	public int RecentVersion { get; private set; }

	public PicassoScenesPage( Scene scene )
	{
		Title = "Scenes";
		_scene = scene;
		_system = scene.GetSystem<PicassoScenesSystem>();
		StyleSheet.Load( StyleSheetPath );
		AddClass( "picasso-scenes" );
		_editor = new PicassoScenesEditor( _system, scene );
		System.Action picked = PickChanged;
		_editor.PickChanged = picked;
		System.Action<string> told = Tell;
		_editor.Told = told;
		_editor.ToastHost = this;
		System.Action<string> add = AddHere;
		_editor.AddAt = add;
		_editor.Snap = PicassoUiMemory.GetFlag( Memory + "snap", false );

		BuildBar();
		BuildOutliner();
		// In the right dock only while something is picked (see Tick)
		_inspector = new PicassoScenesInspector( scene, _system, _editor );
		_brush = new PicassoScenesBrush( _editor );
		_names = Stage.AddChild<Sandbox.UI.Panel>( "scenes-names" );
		_hint = Stage.AddChild<Sandbox.UI.Panel>( "scenes-hint" );
		ReadRecent();
		_shelf = Stage.AddChild( new PicassoScenesShelf( this ) );
		BottomStrips.Add( _shelf );

		World = new PicassoWorldInput();
		System.Action<string> pressed = _editor.Pressed;
		World.Pressed = pressed;
		System.Action<string> released = _editor.Released;
		World.Released = released;
		System.Action<PicassoKey> key = Key;
		World.Key = key;
		System.Func<bool> busy = () => _editor.Busy;
		World.Busy = busy;
		System.Action<PicassoContextMenu> menu = _editor.Menu;
		World.Menu = menu;
		System.Action<PicassoContextMenu> rows = _inspector.MenuRows;
		_editor.AskMenu = rows;
		_system.Presence.Visible = true;

		var refusal = _system.Refusal();
		if ( refusal != "" ) ShowClosed( refusal );
	}

	/// <summary>Escape: the editor's mode, then its picks; false when there is nothing left to back out of.</summary>
	public bool Back()
	{
		if ( _editor.Busy ) return true;
		if ( _editor.Mode != PicassoScenesEditor.Select )
		{
			SetMode( PicassoScenesEditor.Select );
			return true;
		}
		if ( _editor.Picked.Count > 0 )
		{
			_editor.LetGo();
			return true;
		}
		return false;
	}

	// ---- Building

	void BuildBar()
	{
		_scenes = BarTools.AddChild( new PicassoDropdown() );
		_scenes.AddClass( "scenes-picker" );
		_scenes.Tooltip = "The scene you add to";
		System.Action<string> pick = PickScene;
		_scenes.Changed = pick;

		_modes = BarTools.AddChild( new PicassoSegmented() );
		_modes.AddClass( "scenes-modes" );
		_modes.Add( PicassoScenesEditor.Select, "", "select", "Select and move (V)" );
		_modes.Add( PicassoScenesEditor.PaintMode, "", "brush", "Paint on anything (B)" );
		_modes.Add( PicassoScenesEditor.StickerMode, "", "sticker", "Stickers (K)" );
		_modes.Set( PicassoScenesEditor.Select, false );
		System.Action<string> mode = SetMode;
		_modes.Changed = mode;

		System.Action snap = () =>
		{
			_editor.Snap = !_editor.Snap;
			_snap.Active = _editor.Snap;
			PicassoUiMemory.SetFlag( Memory + "snap", _editor.Snap );
		};
		_snap = BarTools.AddChild( new PicassoIconButton( "grid", "Snap to the grid", "Ctrl while dragging", snap ) );
		_snap.Active = _editor.Snap;
		System.Action undo = _editor.Undo;
		_undo = BarTools.AddChild( new PicassoIconButton( "undo", "Undo", "Ctrl+Z", undo ) );
		System.Action redo = _editor.Redo;
		_redo = BarTools.AddChild( new PicassoIconButton( "redo", "Redo", "Ctrl+Y", redo ) );
		System.Action people = () => { PicassoScenesPeople.Open( _people, _system ); };
		_people = BarTools.AddChild( new PicassoIconButton( "person", "Who may edit this scene", "", people ) );
		System.Action files = () => { PicassoScenesFiles.Open( this, _system, this ); };
		BarTools.AddChild( new PicassoIconButton( "save", "Save and load scenes", "Ctrl+S", files ) );
		System.Action history = () => { PicassoScenesHistoryPanel.Open( _history, _system ); };
		_history = BarTools.AddChild( new PicassoIconButton( "timer", "Everyone's changes", "", history ) );
	}

	// The outliner: in the left dock only while the scene has objects (see ShowList)
	void BuildOutliner()
	{
		_outliner = new Sandbox.UI.Panel();
		_outliner.AddClass( "scenes-outliner" );
		var head = _outliner.AddChild<Sandbox.UI.Panel>( "scenes-outliner-head" );
		head.AddChild( new Sandbox.UI.Label( "Objects" ) ).AddClass( "scenes-caption" );
		_count = head.AddChild( new Sandbox.UI.Label( "" ) );
		_count.AddClass( "scenes-count" );
		System.Action all = _editor.PickScene;
		head.AddChild( new PicassoIconButton( "select", "Pick the whole scene", "Ctrl+A", all ) ).AddClass( "scenes-edge" );
		var field = _outliner.AddChild<Sandbox.UI.Panel>( "picasso-search-field" );
		field.AddClass( "scenes-search" );
		field.AddClass( "hidden" );
		PicassoIcons.Add( field, "search" );
		_search = field.AddChild( new PicassoTextField() );
		_search.AddClass( "picasso-search" );
		_search.Placeholder = "Search objects";
		_list = _outliner.AddChild<Sandbox.UI.Panel>( "scenes-list picasso-scroll" );
		_caps = _outliner.AddChild<Sandbox.UI.Panel>( "scenes-caps" );
		_capsProps = _caps.AddChild( new Sandbox.UI.Label( "" ) );
		PicassoText.Separator( _caps );
		_capsNpcs = _caps.AddChild( new Sandbox.UI.Label( "" ) );
	}

	// ---- Adding

	/// <summary>The place bar's Prop or Character: the add palette over <paramref name="anchor"/>; Light: a light follows the mouse.</summary>
	public void OpenAdd( string what, Sandbox.UI.Panel anchor )
	{
		if ( Closed() ) return;
		if ( what == "light" )
		{
			_editor.StartPlacing( LightItem() );
			return;
		}
		PicassoScenesPalette.Over( this, anchor, what );
	}

	// Add in the 3D view's menu: on the spot it opened on
	void AddHere( string what )
	{
		if ( Closed() ) return;
		if ( what == "light" )
		{
			_editor.PlaceAt( LightItem(), _editor.MenuAt );
			return;
		}
		PicassoScenesPalette.AtMouse( this, what, _editor.MenuAt, true );
	}

	static PicassoSceneItem LightItem()
	{
		var item = new PicassoSceneItem();
		item.Kind = PicassoSceneRules.Light;
		item.Name = "Light";
		item.LightColour = "#fff1d6";
		item.Brightness = 2f;
		item.Radius = 400f;
		return item;
	}

	/// <summary>Places <paramref name="item"/> from the palette: on <paramref name="at"/> at once when <paramref name="hasAt"/>, else it follows the mouse until a click.</summary>
	public void Place( PicassoSceneItem item, bool hasAt, Vector3 at )
	{
		if ( Closed() ) return;
		if ( hasAt ) _editor.PlaceAt( item, at );
		else _editor.StartPlacing( item );
		Remember( item );
	}

	/// <summary>A recent thing from the place bar: it follows the mouse again.</summary>
	public void PlaceAgain( PicassoSceneItem item )
	{
		if ( Closed() ) return;
		_editor.StartPlacing( item );
		Remember( item );
	}

	/// <summary>
	/// Opens the Models window in picker mode: the model picked stands as a character (or lies as a ragdoll), and Scenes
	/// comes back placing it. Only its catalog's models: the game's own, mounted games' (mount://) and sbox.game
	/// packages; the host checks the server's rules.
	/// </summary>
	public void PickModel( string kind )
	{
		var models = _scene.GetSystem<PicassoModelsSystem>();
		if ( models is null ) return;
		var system = _system;
		System.Action<PicassoModelEntry> chosen = entry =>
		{
			var item = ItemOf( entry, kind );
			if ( item is null ) return;
			// Picking left Scenes for the Models window: it opens again and starts placing
			system.ComeBackPlacing( item );
		};
		models.Pick( kind == PicassoSceneRules.Ragdoll ? "Pick a model for the ragdoll" : "Pick a model for the character", chosen );
	}

	/// <summary>A character (or ragdoll) of the Models catalog's <paramref name="entry"/>; null for one that can't be made.</summary>
	public static PicassoSceneItem ItemOf( PicassoModelEntry entry, string kind )
	{
		if ( entry is null ) return null;
		var choice = entry.Choice();
		var item = new PicassoSceneItem();
		item.Kind = kind;
		item.Name = PicassoSceneRules.CleanName( entry.Title != "" ? entry.Title : PicassoModelEntry.TitleOf( entry.Model ?? "" ) );
		var ragdoll = kind == PicassoSceneRules.Ragdoll;
		if ( choice.Source == PicassoModelChoice.Workshop ) item.Source = (ragdoll ? "prop:" : "npcpkg:") + choice.Ident;
		else if ( choice.Source == PicassoModelChoice.Mount ) item.Source = (ragdoll ? "mount:" : "npcmount:") + choice.Model;
		else if ( choice.Source == PicassoModelChoice.Local ) item.Source = (ragdoll ? "prop:" : "npc:") + choice.Model;
		else item.Source = (ragdoll ? "prop:" : "npc:") + PicassoSceneCatalog.Citizen;
		if ( item.Name == "" ) item.Name = ragdoll ? "Ragdoll" : "Character";
		item.Frozen = !ragdoll;
		return PicassoSceneRules.SafeSource( kind, item.Source ) ? item : null;
	}

	/// <summary>A character with your body and everything you wear (your look, cosmetics, paint and effects as others see them).</summary>
	public PicassoSceneItem MeItem()
	{
		var item = new PicassoSceneItem();
		item.Kind = PicassoSceneRules.Npc;
		item.Source = PicassoScenesInspector.MySource( _scene );
		item.Name = _system.MyName == "" ? "You" : _system.MyName;
		item.Look = PicassoScenesInspector.MyLook( _scene, false );
		item.Frozen = true;
		return item;
	}

	// ---- The last things placed (remembered; one looking like you isn't: its look is yours at the time)

	const int MostRecent = 6;

	void ReadRecent()
	{
		Recent.Clear();
		foreach ( var line in PicassoUiMemory.Get( Memory + "recent", "" ).Split( '\n' ) )
		{
			if ( line == "" || Recent.Count >= MostRecent ) continue;
			var item = PicassoSceneText.ReadItem( line );
			if ( item is null || item.Kind == PicassoSceneRules.Light || !PicassoSceneRules.SafeSource( item.Kind, item.Source ) ) continue;
			item.Name = PicassoSceneRules.CleanName( item.Name );
			Recent.Add( item );
		}
		RecentVersion++;
	}

	void Remember( PicassoSceneItem item )
	{
		if ( item.Kind == PicassoSceneRules.Light || (item.Look ?? "") != "" ) return;
		for ( int i = Recent.Count - 1; i >= 0; i-- )
			if ( Recent[i].Kind == item.Kind && Recent[i].Source == item.Source ) Recent.RemoveAt( i );
		var kept = new PicassoSceneItem();
		kept.Kind = item.Kind;
		kept.Source = item.Source;
		kept.Name = item.Name;
		kept.Frozen = item.Frozen;
		Recent.Insert( 0, kept );
		while ( Recent.Count > MostRecent ) Recent.RemoveAt( Recent.Count - 1 );
		var text = "";
		for ( int i = 0; i < Recent.Count; i++ ) text += (i == 0 ? "" : "\n") + PicassoSceneText.WriteItem( Recent[i], false );
		PicassoUiMemory.Set( Memory + "recent", text );
		RecentVersion++;
	}

	// ---- Modes and keys

	void SetMode( string mode )
	{
		_editor.SetMode( mode );
		_modes.Set( mode, false );
	}

	void Key( PicassoKey key )
	{
		if ( Closed() ) return;
		if ( _editor.Key( key ) )
		{
			key.Used = true;
			return;
		}
		if ( key.Ctrl || key.Alt )
		{
			if ( key.Ctrl && key.Button == "s" )
			{
				PicassoScenesFiles.Open( this, _system, this );
				key.Used = true;
			}
			return;
		}
		var name = key.Button;
		// Shift+A (Blender's add): the palette at the mouse, placing on the spot under it
		if ( key.Shift && name == "a" )
		{
			if ( _editor.Mode == PicassoScenesEditor.Select || _editor.Mode == PicassoScenesEditor.Place ) PicassoScenesPalette.AtMouse( this, "", _editor.HitPosition, _editor.HasHit );
			key.Used = true;
			return;
		}
		var mode = name == "v" ? PicassoScenesEditor.Select : name == "b" ? PicassoScenesEditor.PaintMode : name == "k" ? PicassoScenesEditor.StickerMode : "";
		if ( mode == "" ) return;
		SetMode( mode );
		key.Used = true;
	}

	void Tell( string text )
	{
		System.Action none = null;
		PicassoToasts.Show( this, text, "info", "", none );
	}

	bool Closed() => _closed is not null;

	// The server turned the world editor off for you: the reason, in place, and nothing else
	void ShowClosed( string refusal )
	{
		_closed = Stage.AddChild<Sandbox.UI.Panel>( "scenes-closed" );
		_closed.AddChild( new Sandbox.UI.Label( "World editor off" ) ).AddClass( "scenes-closed-title" );
		_closed.AddChild( new Sandbox.UI.Label( refusal ) ).AddClass( "scenes-closed-text" );
		System.Action leave = Leave;
		_closed.AddChild( new PicassoButton( "Close the editor", "secondary", leave ) );
		LeftDock.SetClass( "hidden", true );
		RightDock.SetClass( "hidden", true );
		_shelf.SetClass( "hidden", true );
	}

	// ---- Scenes

	void PickScene( string id )
	{
		if ( id == "new" )
		{
			System.Action<string> made = answer =>
			{
				if ( !_editor.Good( answer ) ) return;
				Work( PicassoScenesEditor.Id( answer ) );
			};
			_system.Send( "op=scene.new;t=;", made );
			return;
		}
		Work( id );
	}

	void Work( string id )
	{
		if ( id == _system.Working ) return;
		_editor.LetGo();
		_system.Working = id;
		PicassoUiMemory.Set( Memory + "scene", id );
	}

	// The scene you add to: the one you had, else your first, else a new one; then what the prompt asked for
	void Settle()
	{
		var shares = _system.Shares;
		var me = _system.Me;
		var share = shares.Find( _system.Working );
		if ( share is null ) share = shares.Find( PicassoUiMemory.Get( Memory + "scene", "" ) );
		if ( share is not null && !share.MayEdit( me, _system.Unlimited ) ) share = null;
		if ( share is null )
		{
			var owned = shares.OwnedBy( me );
			for ( int i = 0; i < owned.Count && share is null; i++ )
				if ( owned[i].Id != PicassoScenesHost.WorldId ) share = owned[i];
		}
		if ( share is not null )
		{
			if ( _system.Working != share.Id ) Work( share.Id );
			Wanted();
			return;
		}
		if ( _system.Net is null || RealTime.Now - _askedAt < 3f ) return;
		_askedAt = RealTime.Now;
		System.Action<string> made = answer =>
		{
			if ( !_editor.Good( answer ) ) return;
			Work( PicassoScenesEditor.Id( answer ) );
		};
		_system.Send( "op=scene.new;t=" + PicassoSceneText.Escape( "My scene" ) + ";", made );
	}

	void Wanted()
	{
		var wanted = _system.Wanted;
		if ( wanted == "" ) return;
		_system.Wanted = "";
		_editor.Pick( _system.ObjectOf( wanted ) is not null ? wanted : "go:" + wanted, false );
		_editor.FramePicked();
	}

	// ---- Every frame

	public override void Tick()
	{
		base.Tick();
		if ( Closed() ) return;
		var share = _system.Shares.Find( _system.Working );
		if ( share is null || _system.Wanted != "" ) Settle();
		_editor.Tick();
		var pending = _system.TakePlacing();
		if ( pending is not null )
		{
			_editor.StartPlacing( pending );
			Remember( pending );
		}
		if ( _search.Text != _searchShown )
		{
			_searchShown = _search.Text ?? "";
			ShowList();
		}
		_system.Studio.Follow( _editor.Picked.Count > 0 ? _editor.ObjectOf( _editor.Picked[0] ) : null, _scene.Camera );
		if ( _system.Changes != _changesShown || _system.Working != _workingShown )
		{
			_changesShown = _system.Changes;
			_workingShown = _system.Working;
			ShowScenes();
			ShowList();
		}
		if ( _editor.Mode != _modeShown )
		{
			_modeShown = _editor.Mode;
			var brush = _editor.Mode == PicassoScenesEditor.PaintMode || _editor.Mode == PicassoScenesEditor.StickerMode;
			if ( brush && _brush.Parent is null ) RightDock.AddChild( _brush );
			if ( !brush && _brush.Parent is not null ) _brush.Parent = null;
			if ( brush ) _brush.Show( _editor.Mode );
			// No placing while painting or sticking: the place bar steps aside
			_shelf.SetClass( "hidden", brush );
			_modes.Set( _editor.Mode == PicassoScenesEditor.Place || _editor.Mode == PicassoScenesEditor.CopyMaterial ? PicassoScenesEditor.Select : _editor.Mode, false );
		}
		// The right dock holds the brush, or the picked things' inspector; nothing picked leaves it empty, so it hides
		var inspecting = _editor.Picked.Count > 0 && _brush.Parent is null;
		if ( inspecting && _inspector.Parent is null ) RightDock.AddChild( _inspector );
		if ( !inspecting && _inspector.Parent is not null ) _inspector.Parent = null;
		_undo.SetEnabled( _editor.CanUndo, "Nothing to undo" );
		_redo.SetEnabled( _editor.CanRedo, "Nothing to redo" );
		var mine = share is not null && (share.Owner == _system.Me || _system.Unlimited);
		_people.SetEnabled( mine, "Only the scene's owner decides who may edit it" );
		_history.SetClass( "hidden", !_system.IsHost );
		_inspector.Follow();
		_shelf.Follow();
		Stills.Tick();
		ShowStatus( share );
		ShowNames();
		LoadSome();
	}

	void ShowScenes()
	{
		var me = _system.Me;
		_scenes.ClearChoices();
		var editable = _system.Shares.EditableBy( me, _system.Unlimited );
		for ( int i = 0; i < editable.Count; i++ )
		{
			var share = editable[i];
			var label = share.Id == PicassoScenesHost.WorldId ? "World (the map itself)" : share.Owner == me ? share.Name : share.Name + ", " + share.OwnerName;
			_scenes.Add( share.Id, label );
		}
		_scenes.Add( "new", "New scene" );
		// A scene just deleted (cleared by its owner or the host) is never shown by its id: the picker waits for the next
		if ( _system.Shares.Find( _system.Working ) is not null ) _scenes.Set( _system.Working, false );
		else _scenes.Set( "", false );
	}

	void ShowList()
	{
		_list.DeleteChildren( true );
		var count = 0;
		var shown = 0;
		var query = (_search.Text ?? "").Trim().ToLowerInvariant();
		var objects = _system.Objects;
		for ( int i = 0; i < objects.Count; i++ )
		{
			var o = objects[i];
			if ( !o.IsValid() || o.SceneId != _system.Working ) continue;
			count++;
			if ( query != "" && !PicassoScenesHost.NameOf( o ).ToLowerInvariant().Contains( query ) ) continue;
			shown++;
			if ( shown > 200 ) continue;
			_list.AddChild( new PicassoScenesRow( o, _system, _editor ) );
		}
		_objectCount = count;
		// The outliner stands in the left dock only while the scene has objects: an empty scene's dock hides
		var any = count > 0 || query != "";
		if ( any && _outliner.Parent is null ) LeftDock.AddChild( _outliner );
		if ( !any && _outliner.Parent is not null ) _outliner.Parent = null;
		// The search shows once the list is long (or while it holds a search)
		_search.Parent.SetClass( "hidden", count <= 8 && query == "" );
		_count.Text = query != "" ? shown + " of " + count : count.ToString();
	}

	void ShowStatus( PicassoSceneShare share )
	{
		var text = _editor.Status;
		if ( text == "" && _loading.Count > 0 ) text = "Loading " + _loadName + ": " + (_loadTotal - _loading.Count) + " of " + _loadTotal;
		if ( text == "" ) text = Hint();
		if ( text != _statusShown )
		{
			_statusShown = text;
			ShowHint( text );
		}
		// Your caps, while you have any: props and characters, against the scene owner's (text made only on a change)
		var limited = share is not null && !_system.Unlimited;
		var props = limited ? _system.CountOf( share.Owner, "props" ) : -1;
		var propsCap = limited ? _system.CapOf( "props", share.Owner ) : -1;
		var npcs = limited ? _system.CountOf( share.Owner, "npcs" ) : -1;
		var npcsCap = limited ? _system.CapOf( "npcs", share.Owner ) : -1;
		if ( props == _capsShown[0] && propsCap == _capsShown[1] && npcs == _capsShown[2] && npcsCap == _capsShown[3] ) return;
		_capsShown[0] = props;
		_capsShown[1] = propsCap;
		_capsShown[2] = npcs;
		_capsShown[3] = npcsCap;
		_caps.SetClass( "hidden", !limited );
		if ( !limited ) return;
		_capsProps.Text = Of( props, propsCap ) + " props";
		_capsNpcs.Text = Of( npcs, npcsCap ) + " characters";
	}

	static string Of( int have, int cap ) => cap < 0 ? have.ToString() : have + " of " + cap;

	string Hint()
	{
		var mode = _editor.Mode;
		if ( mode == PicassoScenesEditor.Place ) return "Click|Place|Shift|Place more|Esc|Stop";
		if ( mode == PicassoScenesEditor.PaintMode ) return "Drag|Paint|Esc|Stop";
		if ( mode == PicassoScenesEditor.StickerMode ) return "Click|Stick|Esc|Stop";
		if ( mode == PicassoScenesEditor.CopyMaterial ) return "Click|Take its material|Esc|Stop";
		if ( _editor.Picked.Count > 0 ) return "G|Move|R|Turn|S|Size|F|Frame|Ctrl+D|Duplicate|Delete|Remove";
		return _objectCount == 0 ? "Empty scene: add a prop, a character or a light" : "";
	}

	// The stage's hint: a sentence, or key chips with their words ("G|Move|R|Turn"); nothing when there is nothing to say
	void ShowHint( string text )
	{
		_hint.DeleteChildren( true );
		_hint.SetClass( "shown", text != "" );
		if ( text == "" ) return;
		if ( !text.Contains( "|" ) )
		{
			_hint.AddChild( new Sandbox.UI.Label( text ) ).AddClass( "scenes-hint-text" );
			return;
		}
		var parts = text.Split( '|' );
		for ( int i = 0; i + 1 < parts.Length; i += 2 )
		{
			_hint.AddChild( new Sandbox.UI.Label( parts[i] ) ).AddClass( "picasso-kbd" );
			_hint.AddChild( new Sandbox.UI.Label( parts[i + 1] ) ).AddClass( "scenes-hint-text" );
		}
	}

	// Other editors' names beside their cursors
	void ShowNames()
	{
		var camera = _scene.Camera;
		var peers = _system.Presence.Peers;
		while ( _nameLabels.Count < peers.Count )
		{
			var label = _names.AddChild( new Sandbox.UI.Label( "" ) );
			label.AddClass( "scenes-name" );
			_nameLabels.Add( label );
		}
		var scale = ScaleFromScreen;
		for ( int i = 0; i < _nameLabels.Count; i++ )
		{
			var label = _nameLabels[i];
			var shown = i < peers.Count && peers[i].Hit && camera is not null && camera.IsValid() && Vector3.Dot( peers[i].At - camera.WorldPosition, camera.WorldRotation.Forward ) > 0f;
			label.SetClass( "hidden", !shown );
			if ( !shown ) continue;
			var peer = peers[i];
			if ( label.Text != peer.Name ) label.Text = peer.Name;
			var at = camera.PointToScreenPixels( peer.At );
			label.Style.Left = Sandbox.UI.Length.Pixels( MathF.Round( at.x * scale ) + 12f );
			label.Style.Top = Sandbox.UI.Length.Pixels( MathF.Round( at.y * scale ) - 24f );
			label.Style.FontColor = peer.Colour;
		}
	}

	// ---- Loading a saved scene, a few objects a second

	/// <summary>Loads <paramref name="file"/> into a new scene of yours, at <paramref name="origin"/> turned to <paramref name="yaw"/>.</summary>
	public void Load( PicassoSceneFile file, Vector3 origin, float yaw )
	{
		var turn = Rotation.FromYaw( yaw - file.Yaw );
		var items = new List<PicassoSceneItem>();
		for ( int i = 0; i < file.Items.Count; i++ )
		{
			var item = file.Items[i].Copy();
			var at = origin + turn * new Vector3( item.X, item.Y, item.Z );
			item.X = at.x;
			item.Y = at.y;
			item.Z = at.z;
			item.Yaw += yaw - file.Yaw;
			items.Add( item );
		}
		System.Action<string> made = answer =>
		{
			if ( !_editor.Good( answer ) ) return;
			Work( PicassoScenesEditor.Id( answer ) );
			_loading = items;
			_loadTotal = items.Count;
			_loadRefused = 0;
			_loadName = file.Name;
		};
		_system.Send( "op=scene.new;t=" + PicassoSceneText.Escape( file.Name ) + ";", made );
	}

	/// <summary>The host loads a World: its map changes in place of the World's, its objects into the World.</summary>
	public void LoadWorld( PicassoSceneFile file )
	{
		_system.Send( "op=scene.clear;id=" + PicassoScenesHost.WorldId + ";v=0;", null );
		_system.Host.ReplaceWorld( file.Edits );
		Work( PicassoScenesHost.WorldId );
		_loading = new List<PicassoSceneItem>();
		for ( int i = 0; i < file.Items.Count; i++ )
		{
			var item = file.Items[i].Copy();
			item.X += file.X;
			item.Y += file.Y;
			item.Z += file.Z;
			_loading.Add( item );
		}
		_loadTotal = _loading.Count;
		_loadRefused = 0;
		_loadName = file.Name;
	}

	void LoadSome()
	{
		if ( _loading.Count == 0 || RealTime.Now - _loadedAt < 1f / LoadPerSecond ) return;
		_loadedAt = RealTime.Now;
		var item = _loading[0];
		_loading.RemoveAt( 0 );
		System.Action<string> placed = answer =>
		{
			if ( PicassoSceneText.Get( PicassoSceneText.Fields( answer ), "r" ) != "ok" ) _loadRefused++;
			if ( _loading.Count > 0 ) return;
			if ( _loadRefused > 0 ) Tell( _loadRefused + " of " + _loadTotal + " objects weren't placed: " + PicassoSceneText.Get( PicassoSceneText.Fields( answer ), "t" ) );
			else Tell( "Loaded " + _loadName );
		};
		_system.Send( "op=spawn;scene=" + PicassoSceneText.Escape( _system.Working ) + ";sit=0;item=" + PicassoSceneText.Escape( PicassoSceneText.WriteItem( item, true ) ) + ";", placed );
	}

	// ---- Leaving

	void PickChanged()
	{
		_inspector.Rebuild();
	}

	public override void OnDeleted()
	{
		base.OnDeleted();
		if ( _outliner.Parent is null ) _outliner.Delete( true );
		if ( _inspector.Parent is null ) _inspector.Delete( true );
		if ( _brush.Parent is null ) _brush.Delete( true );
		Stills.Destroy();
		_editor.Clear();
		_system.Studio.Remove();
		_system.Presence.Visible = false;
		_system.Presence.Clear();
	}
}
