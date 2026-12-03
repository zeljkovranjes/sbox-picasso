/// <summary>
/// The Scenes section: a workspace (the section rail hidden) that edits the real world you play in, everyone seeing it.
/// - Top bar: the scene you add to (your scenes, scenes you were invited to, the World for the map itself; New scene),
///   the mode (Select V, Paint B, Sticker K), grid snapping, Undo and Redo, who may edit the scene, Files (save and
///   load, on this computer only), and for the host the history of everyone's changes.
/// - Left dock: Add (Prop, Character, Light) and the scene's objects (its outliner).
/// - Right dock: the picked objects' properties (<see cref="PicassoScenesInspector"/>), or the brush in Paint and
///   Sticker modes.
/// - Bottom: what the gizmo does, the keys, and how much of your caps the scene uses.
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
	Sandbox.UI.Panel _list;
	Sandbox.UI.Label _listNote;
	Sandbox.UI.Label _status;
	Sandbox.UI.Label _caps;
	Sandbox.UI.Panel _names;
	Sandbox.UI.Panel _closed;
	PicassoScenesInspector _inspector;
	PicassoScenesBrush _brush;
	List<Sandbox.UI.Label> _nameLabels = new List<Sandbox.UI.Label>();
	int _changesShown = -1;
	string _workingShown = "?";
	string _modeShown = "";
	string _statusShown = "";
	string _capsShown = "";
	bool _asked;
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
		System.Action<string> add = OpenAdd;
		_editor.AddAt = add;
		_editor.Snap = PicassoUiMemory.GetFlag( Memory + "snap", false );

		BuildBar();
		BuildLeft();
		_inspector = RightDock.AddChild( new PicassoScenesInspector( scene, _system, _editor ) );
		_brush = new PicassoScenesBrush( _editor );
		var bottom = BottomDock.AddChild<Sandbox.UI.Panel>( "scenes-status" );
		_status = bottom.AddChild( new Sandbox.UI.Label( "" ) );
		_status.AddClass( "scenes-status-text" );
		PicassoText.Clip( _status );
		_caps = bottom.AddChild( new Sandbox.UI.Label( "" ) );
		_caps.AddClass( "scenes-caps" );
		_names = Stage.AddChild<Sandbox.UI.Panel>( "scenes-names" );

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

	void BuildLeft()
	{
		var add = LeftDock.AddChild( new PicassoPropertySection( "Add", true ) );
		var tiles = add.Content.AddChild<Sandbox.UI.Panel>( "scenes-tiles" );
		Tile( tiles, "prop", "Prop", "Props from the game, your mounted games and sbox.game", "prop" );
		Tile( tiles, "person", "Character", "A character, an NPC with its own behaviour, or a ragdoll", "character" );
		Tile( tiles, "glow", "Light", "A light you can move, colour and switch off", "light" );

		var objects = LeftDock.AddChild( new PicassoPropertySection( "Objects", true ) );
		var tools = objects.Content.AddChild<Sandbox.UI.Panel>( "scenes-list-tools" );
		_listNote = tools.AddChild( new Sandbox.UI.Label( "" ) );
		_listNote.AddClass( "scenes-list-note" );
		System.Action all = _editor.PickScene;
		tools.AddChild( new PicassoIconButton( "select", "Pick the whole scene", "Ctrl+A", all ) );
		_list = objects.Content.AddChild<Sandbox.UI.Panel>( "scenes-list picasso-scroll" );
	}

	void Tile( Sandbox.UI.Panel parent, string icon, string label, string tip, string what )
	{
		var tile = parent.AddChild<Sandbox.UI.Panel>( "scenes-tile" );
		PicassoIcons.Add( tile, icon );
		tile.AddChild( new Sandbox.UI.Label( label ) ).AddClass( "scenes-tile-label" );
		tile.Tooltip = tip;
		System.Action open = () => { OpenAdd( what ); };
		tile.AddEventListener( "onclick", open );
	}

	// ---- Adding

	void OpenAdd( string what )
	{
		if ( Closed() ) return;
		if ( what == "prop" )
		{
			var poses = _scene.GetSystem<PicassoPoseSystem>();
			System.Action<PicassoPoseProp> picked = prop =>
			{
				var item = new PicassoSceneItem();
				item.Kind = PicassoSceneRules.Prop;
				item.Source = prop.Package != "" ? "prop:" + prop.Package : prop.Mount != "" ? "mount:" + prop.Model : "prop:" + prop.Model;
				item.Name = NameOfPath( prop.Package != "" ? prop.Package : prop.Model );
				_editor.StartPlacing( item );
				Tell( "Click where it goes. Shift places more." );
			};
			PicassoPosePropBrowser.Open( this, poses, picked );
			return;
		}
		if ( what == "light" )
		{
			var item = new PicassoSceneItem();
			item.Kind = PicassoSceneRules.Light;
			item.Name = "Light";
			item.LightColour = "#fff1d6";
			item.Brightness = 2f;
			item.Radius = 400f;
			_editor.StartPlacing( item );
			Tell( "Click where it goes. Shift places more." );
			return;
		}
		var menu = PicassoContextMenu.OpenAt( this, Mouse.Position );
		menu.AddHeading( "Characters" );
		var bodies = PicassoSceneCatalog.Bodies();
		var names = PicassoSceneCatalog.BodyNames();
		for ( int i = 0; i < bodies.Length; i++ )
		{
			string path = bodies[i];
			string name = names[i];
			System.Action place = () => { PlaceCharacter( PicassoSceneRules.Npc, "npc:" + path, name, "" ); };
			menu.Add( "person", name, "", true, "", place );
		}
		System.Action me = PlaceMe;
		menu.Add( "look", "Looking like you", "", true, "", me );
		menu.AddSeparator();
		menu.AddHeading( "With their own behaviour" );
		var npcs = PicassoSceneCatalog.Npcs();
		var npcNames = PicassoSceneCatalog.NpcNames();
		for ( int i = 0; i < npcs.Length; i++ )
		{
			string path = npcs[i];
			string name = npcNames[i];
			System.Action place = () => { PlaceCharacter( PicassoSceneRules.Entity, "entity:" + path, name, "" ); };
			menu.Add( "person", name, "", true, "", place );
		}
		menu.AddSeparator();
		System.Action<PicassoContextMenu> ragdolls = sub =>
		{
			for ( int i = 0; i < bodies.Length; i++ )
			{
				string path = bodies[i];
				string name = names[i];
				System.Action place = () => { PlaceCharacter( PicassoSceneRules.Ragdoll, "prop:" + path, name + " ragdoll", "" ); };
				sub.Add( "person", name, "", true, "", place );
			}
		};
		menu.AddSubmenu( "person", "Ragdoll", ragdolls );
	}

	void PlaceCharacter( string kind, string source, string name, string look )
	{
		var item = new PicassoSceneItem();
		item.Kind = kind;
		item.Source = source;
		item.Name = name;
		item.Look = look;
		item.Frozen = kind != PicassoSceneRules.Entity;
		_editor.StartPlacing( item );
		Tell( "Click where they stand. Shift places more." );
	}

	// A character with your body and everything you wear (your look, cosmetics, paint and effects as others see them)
	void PlaceMe()
	{
		var watch = _scene.GetSystem<PicassoCharacterWatch>();
		var body = watch is null ? null : watch.Body;
		var path = body is not null && body.Model is not null ? body.Model.ResourcePath ?? "" : "";
		if ( !PicassoSceneRules.SafePath( path, ".vmdl" ) ) path = PicassoSceneCatalog.Citizen;
		PlaceCharacter( PicassoSceneRules.Npc, "npc:" + path, _system.MyName == "" ? "You" : _system.MyName, PicassoScenesInspector.MyLook( _scene ) );
	}

	static string NameOfPath( string path )
	{
		var name = path ?? "";
		var slash = name.LastIndexOf( '/' );
		if ( slash >= 0 ) name = name.Substring( slash + 1 );
		var dot = name.LastIndexOf( '.' );
		if ( dot > 0 ) name = name.Substring( 0, dot );
		name = name.Replace( '_', ' ' );
		return PicassoSceneRules.CleanName( name.Length > 0 ? char.ToUpperInvariant( name[0] ) + name.Substring( 1 ) : name );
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
		if ( _asked || _system.Net is null ) return;
		_asked = true;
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
			_inspector.SetClass( "hidden", brush );
			_modes.Set( _editor.Mode == PicassoScenesEditor.Place || _editor.Mode == PicassoScenesEditor.CopyMaterial ? PicassoScenesEditor.Select : _editor.Mode, false );
		}
		_undo.SetEnabled( _editor.CanUndo, "Nothing to undo" );
		_redo.SetEnabled( _editor.CanRedo, "Nothing to redo" );
		var mine = share is not null && (share.Owner == _system.Me || _system.Unlimited);
		_people.SetEnabled( mine, "Only the scene's owner decides who may edit it" );
		_history.SetClass( "hidden", !_system.IsHost );
		_inspector.Follow();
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
		_scenes.Set( _system.Working, false );
	}

	void ShowList()
	{
		_list.DeleteChildren( true );
		var count = 0;
		var objects = _system.Objects;
		for ( int i = 0; i < objects.Count; i++ )
		{
			var o = objects[i];
			if ( !o.IsValid() || o.SceneId != _system.Working ) continue;
			count++;
			if ( count > 200 ) continue;
			_list.AddChild( new PicassoScenesRow( o, _system, _editor ) );
		}
		_listNote.Text = count == 0 ? "Nothing here yet. Add a prop, a character or a light." : count == 1 ? "1 object" : count + " objects";
	}

	void ShowStatus( PicassoSceneShare share )
	{
		var text = _editor.Status;
		if ( text == "" && _loading.Count > 0 ) text = "Loading " + _loadName + ": " + (_loadTotal - _loading.Count) + " of " + _loadTotal;
		if ( text == "" ) text = Hint();
		if ( text != _statusShown )
		{
			_statusShown = text;
			_status.Text = text;
		}
		var caps = "";
		if ( share is not null && !_system.Unlimited )
		{
			var props = _system.CapOf( "props", share.Owner );
			var npcs = _system.CapOf( "npcs", share.Owner );
			caps = "Props " + Of( _system.CountOf( share.Owner, "props" ), props ) + "   Characters " + Of( _system.CountOf( share.Owner, "npcs" ), npcs );
		}
		else if ( share is not null ) caps = "No limits";
		if ( caps != _capsShown )
		{
			_capsShown = caps;
			_caps.Text = caps;
		}
	}

	static string Of( int have, int cap ) => cap < 0 ? have.ToString() : have + " of " + cap;

	string Hint()
	{
		var mode = _editor.Mode;
		if ( mode == PicassoScenesEditor.Place ) return "Click to place. Shift places more. Esc stops.";
		if ( mode == PicassoScenesEditor.PaintMode ) return "Drag to paint on anything. Esc stops.";
		if ( mode == PicassoScenesEditor.StickerMode ) return "Click to stick. Esc stops.";
		if ( mode == PicassoScenesEditor.CopyMaterial ) return "Click the prop whose material you want.";
		if ( _editor.Picked.Count == 0 ) return "Click to pick. Hold the right mouse button and use W A S D to fly.";
		return "G move   R turn   S size   F frame   Ctrl+D duplicate   Delete";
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
		_editor.Clear();
		_system.Studio.Remove();
		_system.Presence.Visible = false;
		_system.Presence.Clear();
	}
}
