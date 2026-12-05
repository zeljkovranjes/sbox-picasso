/// <summary>
/// The Paint section: a workspace (<see cref="PicassoWorkspace"/>, the section rail hidden) laid out like MS Paint,
/// Krita or Procreate, painting straight onto your character, the cosmetics you wear and the weapon in your hands in
/// the 3D view in the middle.
/// - Top bar: what you paint on ("Painting: under the brush", Body, a cosmetic, the weapon; then its part) and, while
///   one is isolated, a chip that lets go of it; Undo, Redo and More (clear the part, paint as code, the weapon's skin).
/// - Options bar over the 3D view (<see cref="PicassoPaintOptions"/>): the picked tool's name and only its settings.
/// - Left dock (<see cref="PicassoPaintToolColumn"/>): the tools and shapes, two to a row, then the colour well. Its side
///   tools, between it and the 3D view: Eyes only, while the eyes are what you paint on.
/// - Right side, separate glass panels stacked (each folds from its head, remembered): Colour
///   (<see cref="PicassoPaintSwatches"/>), Layers (<see cref="PicassoPaintLayersPanel"/>: a page of layers at a time,
///   New layer and More in its head) and History (<see cref="PicassoPaintHistoryPanel"/>, folded at first).
/// - In the 3D view: left-drag paints (a stroke keeps to the part it started on), a shape is dragged from corner to
///   corner (Shift keeps it even; a curve is then bent by moving the mouse and kept with a click); a click picks what to
///   paint on (the rest shaded); right-click opens the menu for the stroke under the mouse; a ring shows where and how
///   big a dab lands; Ctrl+wheel sizes the brush.
/// - Keys: V select, K stickers, Q pencil, B brush, C calligraphy, A airbrush, S spray, M marker, Y crayon,
///   W watercolour, N glow, E eraser, G fill, I eyedropper, L line, R rectangle, O ellipse, U the next shape, X swap
///   colours, D black and white, [ and ] size, 1 to 0 opacity, Ctrl+Z undo, Ctrl+Y or Ctrl+Shift+Z redo,
///   Ctrl+Shift+N new layer, Escape lets go of one thing at a time, then leaves.
/// Settings (tool, colours, size, opacity, hardness, finish, shape mode, sides) are remembered (<see cref="PicassoUiMemory"/>).
/// </summary>
public sealed class PicassoPaintPage : PicassoWorkspace
{
	const string StyleSheetPath = "/Code/Features/Paint/PicassoPaintPage.scss";
	// The cursor ring: how many straight pieces it is drawn with, and how far off the surface it floats
	const int RingSegments = 24;
	const float RingLift = 0.08f;
	// Its line's width per inch away from the camera (about 1.5px)
	const float RingWidth = 0.0016f;
	// [ and ] (and a wheel notch with Ctrl) change the size by this share of the range
	const float SizeStep = 0.05f;
	// How far your character's outline reaches past its bones (a limb's half thickness), in inches
	const float BodyPad = 5f;
	// What the brush is over is looked up again when the mouse moves, or this often while it rests (the body breathes)
	const float HoverSeconds = 0.1f;
	// The targets (worn cosmetics, the weapon) are looked at again this often
	const float TargetsSeconds = 0.5f;
	const string Anything = "any";
	const string Memory = "paint/";

	Scene _scene;
	PicassoBodyPaintSystem _paint;
	PicassoPaintToolColumn _tools;
	PicassoPaintOptions _options;
	// Customize's eye view while the eyes are painted: Eyes only, or Eyes and body (remembered), whether it is on, and
	// the tool column's side tool that switches it (shown only then)
	PicassoEyesView _eyesView = new PicassoEyesView();
	bool _eyesOnly;
	bool _eyesViewing;
	PicassoSideTools _side;
	PicassoIconButton _eyesOnlyTool;
	// The right side's column and its Layers and History panels (hidden while you paint someone else's character as
	// their guest)
	Sandbox.UI.Panel _sidePanels;
	PicassoPaintPanel _layersPanel;
	PicassoPaintPanel _historyPanel;
	PicassoPaintLayersPanel _layers;
	int _guestShown = -1;
	PicassoPaintSwatches _swatches;
	PicassoDropdown _things;
	PicassoDropdown _parts;
	Sandbox.UI.Panel _chip;
	Sandbox.UI.Label _chipText;
	PicassoIconButton _undo;
	PicassoIconButton _redo;
	string _picked = "brush";
	// The last shape picked (U picks it, or the next one when a shape is picked)
	string _lastShape = PicassoPaintShapes.Rectangle;
	bool _held;
	// Select mode (V): no painting; the stroke under the mouse is outlined, a click opens its menu
	bool _selecting;
	// The stroke outlined (hovered in select mode, or whose menu is open) and that menu
	PicassoPaintStrokePick _outlined;
	PicassoContextMenu _strokeMenu;
	// A live colour edit: the step that undoes it (kept once the colour is chosen) and when it was last shown
	PicassoPaintUndo _colourStep;
	float _colourShownAt;
	// The brush ring, in real lines the menu's studio camera sees (it doesn't draw the debug overlay)
	PicassoLines _ring = new PicassoLines( "Picasso brush ring", PicassoLines.StudioTag );
	// The Stickers tool (K): its panel on the stage while it is on; clicks, keys and the menu go to it
	PicassoStickerTool _stickerTool;

	// What is shown, so the docks change only when something did
	int _undoShown = -1;
	int _redoShown = -1;
	int _isolationShown = -1;
	string _thingsShown = "";
	string _partsShown = "";
	float _targetsAt = -1f;
	List<PicassoPaintTarget> _targets = new List<PicassoPaintTarget>();
	List<PicassoPaintTarget> _partTargets = new List<PicassoPaintTarget>();
	Vector2 _hoverMouse = new Vector2( -1f, -1f );
	float _hoverAt;
	PicassoPaintHit _hit;
	// Whether a stroke may land where the mouse is (looked up with the hit)
	bool _allowed;
	bool _remember;
	// Why the prop under the mouse can't take paint ("" for none), shown in the options bar
	string _hoverProblem = "";

	/// <summary>Clicks over your character and keys, from the menu's viewport.</summary>
	public PicassoWorldInput World { get; private set; }

	public PicassoPaintPage( Scene scene )
	{
		Title = "Paint";
		_scene = scene;
		_paint = scene.GetSystem<PicassoBodyPaintSystem>();
		_paint.Active = true;
		StyleSheet.Load( StyleSheetPath );
		AddClass( "picasso-paint" );
		Recall();

		BuildBar();
		_tools = LeftDock.AddChild( new PicassoPaintToolColumn() );
		System.Action<string> pick = Pick;
		_tools.Picked = pick;
		System.Action<bool> edit = OpenPicker;
		_tools.EditColour = edit;
		System.Action swap = Swap;
		_tools.Swap = swap;
		System.Action defaults = Defaults;
		_tools.Defaults = defaults;

		// The tool column's side tools, facing the 3D view: Eyes only, while the eyes are painted (ShowEyes)
		_eyesOnly = PicassoUiMemory.Get( Memory + "eyes-view", "body" ) == "eyes";
		_side = PicassoSideTools.Beside( LeftDock, false );
		System.Action eyesView = () =>
		{
			_eyesOnly = !_eyesOnly;
			_eyesOnlyTool.Active = _eyesOnly;
			PicassoUiMemory.Set( Memory + "eyes-view", _eyesOnly ? "eyes" : "body" );
		};
		_eyesOnlyTool = _side.Add( "preview", "Eyes only: only the eyes are drawn while you paint them", "", eyesView );
		_eyesOnlyTool.Active = _eyesOnly;
		_side.Show( _eyesOnlyTool, false );

		_options = Stage.AddChild( new PicassoPaintOptions( _paint ) );
		System.Action told = () => { ShowBrush(); _remember = true; };
		_options.Changed = told;

		// The right side: a column of its own in the workspace's row (the right dock stays empty, so unseen), one glass
		// panel per task with the stage between them
		_sidePanels = WorkspaceMain.AddChild<Sandbox.UI.Panel>( "paint-side" );
		var colour = _sidePanels.AddChild( new PicassoPaintPanel( "Colour", true ) );
		colour.AddClass( "paint-colour-panel" );
		_swatches = colour.Body.AddChild( new PicassoPaintSwatches() );
		System.Action<string> swatch = hex => Swatch( hex, false );
		_swatches.Picked = swatch;
		System.Action<string> swatchSecond = hex => Swatch( hex, true );
		_swatches.PickedSecond = swatchSecond;
		_layersPanel = _sidePanels.AddChild( new PicassoPaintPanel( "Layers", true ) );
		_layersPanel.AddClass( "paint-layers-panel" );
		_layersPanel.Heading.Tooltip = "Layers hold paint on your body. Items keep their paint in one layer.";
		_layersPanel.Heading.TooltipClass = "picasso-tooltip";
		_layers = _layersPanel.Body.AddChild( new PicassoPaintLayersPanel( _paint, _layersPanel ) );
		_historyPanel = _sidePanels.AddChild( new PicassoPaintPanel( "History", false ) );
		_historyPanel.AddClass( "paint-history-panel" );
		_historyPanel.Body.AddChild( new PicassoPaintHistoryPanel( _paint ) );

		Pick( _picked );

		World = new PicassoWorldInput();
		System.Action<string> pressed = Pressed;
		System.Action<string> released = Released;
		System.Action<PicassoKey> key = pressedKey => pressedKey.Used = KeyUsed( pressedKey );
		System.Action<PicassoContextMenu> menu = WorldMenu;
		System.Func<float, bool> wheel = Wheel;
		World.Pressed = pressed;
		World.Released = released;
		World.Key = key;
		World.Menu = menu;
		World.Wheel = wheel;

		// The colour picker opens clear of your character, so the colour shows beside what you paint
		System.Func<Rect> keepClear = BodyOnScreen;
		PicassoKeepClear.Set( this, keepClear );
	}

	// Your character on screen (screen pixels): its bones, grown by a limb's thickness
	Rect BodyOnScreen()
	{
		var camera = _scene.Camera;
		var body = _scene.GetSystem<PicassoCharacterWatch>().Body;
		if ( !camera.IsValid() || !body.IsValid() ) return new Rect( 0f, 0f, 0f, 0f );
		return PicassoScreenBounds.OfBones( camera, body, null, BodyPad );
	}

	/// <summary>
	/// Escape or the back arrow, one thing at a time: keeps a curve being bent, leaves Stickers for the brush, lets go of
	/// what is isolated; false when there was nothing (the workspace closes).
	/// </summary>
	public bool Back()
	{
		if ( _paint.Bending )
		{
			_paint.Lift();
			return true;
		}
		if ( _stickerTool is not null )
		{
			Pick( "brush" );
			return true;
		}
		return _paint.Unisolate();
	}

	public override void Tick()
	{
		base.Tick();
		ShowState();
		ShowTargets();
		ShowEyes();
		if ( _remember ) Remember();
		// The stroke menu closed: its stroke is no longer outlined
		if ( _strokeMenu is not null && !_strokeMenu.IsValid() )
		{
			_strokeMenu = null;
			if ( !_selecting ) Outline( null );
		}

		if ( _stickerTool is not null )
		{
			_ring.Hide();
			_paint.Hover( null );
			if ( MouseOwner is null ) _stickerTool.Drag();
			return;
		}

		if ( _held )
		{
			_paint.StrokeTo( Mouse.Position );
			// No ring while painting: the stroke spends the frame's rays
			_ring.Hide();
			return;
		}
		if ( _paint.Bending )
		{
			_ring.Hide();
			if ( MouseOwner is null ) _paint.BendTo( Mouse.Position );
			return;
		}
		if ( MouseOwner is not null )
		{
			_ring.Hide();
			_paint.Hover( null );
			return;
		}
		var mouse = Mouse.Position;
		if ( mouse != _hoverMouse || RealTime.Now - _hoverAt >= HoverSeconds )
		{
			_hoverMouse = mouse;
			_hoverAt = RealTime.Now;
			_hit = _paint.HitAt( mouse );
			_allowed = _hit is not null && _paint.Allows( _hit );
			_paint.Hover( _hit );
			_hoverProblem = _hit is not null ? "" : _paint.CoverNote != "" ? _paint.CoverNote : _paint.ObjectProblemAt( mouse );
			// Select mode: the stroke under the mouse is outlined (one lookup in its canvas's stroke ids)
			if ( _selecting && (_strokeMenu is null || !_strokeMenu.IsValid()) ) Outline( _paint.StrokeAt( mouse ) );
		}
		Ring( _allowed && !_selecting ? _hit : null );
	}

	// The buttons' states and what the options bar says: set only when they change
	void ShowState()
	{
		var canUndo = _paint.CanUndo ? 1 : 0;
		if ( canUndo != _undoShown )
		{
			_undoShown = canUndo;
			_undo.SetEnabled( canUndo == 1, "Nothing to undo yet" );
		}
		var canRedo = _paint.CanRedo ? 1 : 0;
		if ( canRedo != _redoShown )
		{
			_redoShown = canRedo;
			_redo.SetEnabled( canRedo == 1, "Nothing to redo" );
		}
		SetClass( "busy", !_paint.Ready );
		_options.Status( _paint.Refused != "" ? _paint.Refused
			: !_paint.Ready ? "Getting your character ready to paint"
			: _paint.Bending ? "Move to bend the curve, click to keep it"
			: _hoverProblem != "" ? _hoverProblem
			: _paint.EyesIsolated && _paint.EyesShared ? "Both eyes share one picture: what you paint on one eye also shows on the other"
			: _paint.Guest ? GuestWords()
			: "" );
		// A guest's layers and history would be its preview's: the owner keeps both
		var guest = _paint.Guest ? 1 : 0;
		if ( guest != _guestShown )
		{
			_guestShown = guest;
			_layersPanel.SetClass( "hidden", guest == 1 );
			_historyPanel.SetClass( "hidden", guest == 1 );
		}
	}

	// What a guest is told in the bar: whose body it paints and who keeps the strokes
	string GuestWords()
	{
		var co = _scene.GetSystem<PicassoCoEditSystem>();
		var session = co is null ? null : co.Joined;
		var owner = session is null || session.OwnerName == "" ? "the owner" : session.OwnerName;
		return "Painting " + owner + "'s character: " + owner + " keeps your strokes, and their undo";
	}

	// While the eyes are what you paint on: the Eyes only side tool, and Customize's eye view kept as it says (every
	// frame); anything else puts everything back
	void ShowEyes()
	{
		var body = _paint.Body;
		var eyes = !_paint.Guest && _paint.EyesIsolated && body.IsValid() && PicassoEyesView.Supports( body );
		_side.Show( _eyesOnlyTool, eyes );
		if ( eyes )
		{
			_eyesView.Show( body, _eyesOnly );
			_eyesViewing = true;
			return;
		}
		if ( !_eyesViewing ) return;
		_eyesViewing = false;
		_eyesView.Restore();
	}

	public override void OnDeleted()
	{
		base.OnDeleted();
		PicassoKeepClear.Clear( this );
		_ring.Destroy();
		_paint.HighlightStroke( null );
		if ( _held ) _paint.EndStroke();
		_paint.Lift();
		_held = false;
		_paint.Active = false;
		_eyesView.Restore();
		_eyesViewing = false;
		if ( _remember ) Remember();
	}

	void Pressed( string button )
	{
		if ( _stickerTool is not null )
		{
			if ( !_stickerTool.HasHovered ) _stickerTool.Pressed( button );
			return;
		}
		if ( button != "left" ) return;
		if ( _selecting )
		{
			var pick = _paint.StrokeAt( Mouse.Position );
			if ( pick is null ) return;
			var menu = PicassoContextMenu.OpenAt( this, Mouse.Position );
			StrokeMenu( menu, pick );
			return;
		}
		var bending = _paint.Bending;
		_held = _paint.BeginStrokeAt( Mouse.Position );
		if ( bending ) Painted();
	}

	void Released( string button )
	{
		if ( _stickerTool is not null )
		{
			_stickerTool.Released( button );
			return;
		}
		if ( button != "left" || !_held ) return;
		_held = false;
		_paint.EndStroke();
		if ( !_paint.Bending ) Painted();
	}

	// A stroke or shape kept: its colour goes to the recent colours
	void Painted()
	{
		if ( _selecting || _paint.Brush.Tool.Erases ) return;
		_swatches.Painted( PicassoColours.Hex( _paint.Brush.Colour() ) );
	}

	bool Wheel( float y )
	{
		if ( !Input.Keyboard.Down( "ctrl" ) || _stickerTool is not null ) return false;
		Resize( y < 0f );
		return true;
	}

	void Resize( bool grow )
	{
		var step = (PicassoPaintBrush.MaxSize - PicassoPaintBrush.MinSize) * SizeStep;
		_paint.Brush.Size = Math.Clamp( _paint.Brush.Size + (grow ? step : -step), PicassoPaintBrush.MinSize, PicassoPaintBrush.MaxSize );
		_options.ShowValues();
		_remember = true;
	}

	bool KeyUsed( PicassoKey key )
	{
		if ( _stickerTool is not null && _stickerTool.Key( key ) ) return true;
		if ( key.Button == "escape" ) return Back();
		if ( key.Ctrl && key.Button == "z" )
		{
			if ( key.Shift ) _paint.Redo();
			else _paint.Undo();
			return true;
		}
		if ( key.Ctrl && key.Button == "y" )
		{
			_paint.Redo();
			return true;
		}
		if ( key.Ctrl && key.Shift && key.Button == "n" )
		{
			_paint.AddSheet();
			return true;
		}
		if ( key.Ctrl || key.Alt ) return false;
		// Left and Right turn the layers' page while the mouse is over them
		if ( _layers.Key( key.Button ) ) return true;
		if ( key.Button == "[" || key.Button == "leftbracket" || key.Button == "]" || key.Button == "rightbracket" )
		{
			Resize( key.Button == "]" || key.Button == "rightbracket" );
			return true;
		}
		var digit = key.Button.Length == 1 ? key.Button[0] - '0' : -1;
		if ( digit >= 0 && digit <= 9 )
		{
			// 1 is 10% … 9 is 90%, 0 is 100%, as in Photoshop
			_paint.Brush.Opacity = digit == 0 ? 1f : digit / 10f;
			_options.ShowValues();
			_remember = true;
			return true;
		}
		switch ( key.Button )
		{
			case "x":
				Swap();
				return true;
			case "d":
				Defaults();
				return true;
			case "u":
				NextShape();
				return true;
		}
		foreach ( var id in _tools.Ids )
		{
			if ( PicassoPaintToolColumn.KeyOf( id ) != key.Button ) continue;
			Pick( id );
			return true;
		}
		return false;
	}

	// U: the last shape picked, or the next one while a shape is picked
	void NextShape()
	{
		var kinds = PicassoPaintShapes.Kinds();
		if ( _picked.StartsWith( PicassoPaintToolColumn.ShapePrefix ) )
		{
			var at = kinds.IndexOf( _lastShape );
			_lastShape = kinds[(at + 1) % kinds.Count];
		}
		Pick( PicassoPaintToolColumn.ShapePrefix + _lastShape );
	}

	// The 3D context menu: the stroke under the mouse first, then let go of the isolation, or pick what is under it
	void WorldMenu( PicassoContextMenu menu )
	{
		if ( _stickerTool is not null )
		{
			_stickerTool.Menu( menu );
			return;
		}
		var stroke = _paint.StrokeAt( Mouse.Position );
		if ( stroke is not null )
		{
			StrokeMenu( menu, stroke );
			menu.AddSeparator();
		}
		var isolated = _paint.Isolated;
		if ( isolated is not null )
		{
			System.Action stop = () => { _paint.Unisolate(); };
			menu.Add( "preview", "Stop isolating " + isolated.Label().ToLowerInvariant(), "Esc", true, "", stop );
		}
		var under = _paint.TargetOf( _paint.HitAt( Mouse.Position ) );
		if ( under is null || (isolated is not null && isolated.Same( under )) ) return;
		System.Action pick = () => { _paint.Isolate( under ); };
		menu.Add( "frame", "Paint only on " + under.Label().ToLowerInvariant(), "Click", true, "", pick );
		if ( under.Whole ) return;
		var whole = under.WholeThing();
		System.Action pickWhole = () => { _paint.Isolate( whole ); };
		menu.Add( "frame", "Paint only on " + whole.Label().ToLowerInvariant(), "", true, "", pickWhole );
	}

	// ---- Colours

	// A colour from the screen under the cursor becomes the brush's
	void OpenEyedropper()
	{
		System.Action<string> picked = hex =>
		{
			var colour = PicassoColours.Parse( hex );
			if ( !colour.HasValue ) return;
			_paint.Brush.SetColour( colour.Value );
			ShowBrush();
			_remember = true;
		};
		PicassoEyedropper.Open( this, picked );
	}

	// The colour picker beside the colour well, for the colour or the second colour: it follows every move; Escape puts
	// it back
	void OpenPicker( bool second )
	{
		var brush = _paint.Brush;
		var was = second ? brush.Second() : brush.Colour();
		var start = PicassoColours.Hex( was );
		System.Action<string> preview = hex =>
		{
			var parsed = PicassoColours.Parse( hex );
			var colour = hex == start || !parsed.HasValue ? was : parsed.Value;
			if ( second ) _paint.Brush.SetSecond( colour );
			else _paint.Brush.SetColour( colour );
			ShowBrush();
			_remember = true;
		};
		PicassoColourPanel.OpenBelow( _tools.Well, start, preview, preview );
	}

	void Swatch( string hex, bool second )
	{
		var colour = PicassoColours.Parse( hex );
		if ( !colour.HasValue ) return;
		if ( second ) _paint.Brush.SetSecond( colour.Value );
		else _paint.Brush.SetColour( colour.Value );
		ShowBrush();
		_remember = true;
	}

	void Swap()
	{
		_paint.Brush.Swap();
		ShowBrush();
		_remember = true;
	}

	void Defaults()
	{
		_paint.Brush.SetColour( Color.Black );
		_paint.Brush.SetSecond( Color.White );
		ShowBrush();
		_remember = true;
	}

	// ---- The top bar: what you paint on, Undo, Redo, More

	void BuildBar()
	{
		var target = BarTools.AddChild<Sandbox.UI.Panel>( "paint-target" );
		_things = target.AddChild( new PicassoDropdown() );
		_things.AddClass( "things" );
		_things.Tooltip = "What to paint on: whatever is under the brush, or only one thing";
		_things.TooltipClass = "picasso-tooltip";
		System.Action<string> thing = PickThing;
		_things.Changed = thing;

		_parts = target.AddChild( new PicassoDropdown() );
		_parts.AddClass( "parts" );
		_parts.Tooltip = "Which part: the whole thing, or only one part";
		_parts.TooltipClass = "picasso-tooltip";
		System.Action<string> part = PickPart;
		_parts.Changed = part;

		_chip = target.AddChild<Sandbox.UI.Panel>( "isolated" );
		_chipText = _chip.AddChild( new Sandbox.UI.Label( "" ) );
		_chipText.AddClass( "isolated-text" );
		PicassoText.Clip( _chipText );
		System.Action stop = () => { _paint.Unisolate(); };
		_chip.AddChild( new PicassoIconButton( "preview", "Stop isolating: paint whatever is under the brush", "Esc", stop ) ).AddClass( "isolated-stop" );

		BarTools.AddChild<Sandbox.UI.Panel>( "bar-divider" );
		BarTools.AddChild( new PicassoCoEditButton( "paint" ) );
		System.Action undo = () => { _paint.Undo(); };
		_undo = BarTools.AddChild( new PicassoIconButton( "undo", "Undo", "Ctrl+Z", undo ) );
		System.Action redo = () => { _paint.Redo(); };
		_redo = BarTools.AddChild( new PicassoIconButton( "redo", "Redo", "Ctrl+Y", redo ) );
		System.Action<PicassoContextMenu> more = MoreMenu;
		System.Action openMore = () => more( PicassoContextMenu.OpenAt( this, Mouse.Position ) );
		BarTools.AddChild( new PicassoIconButton( "more", "More", "", openMore ) );
	}

	// The things and parts lists, in step with what you wear and hold and with what is isolated (a click picks too)
	void ShowTargets()
	{
		var isolationChanged = _paint.IsolationVersion != _isolationShown;
		if ( !isolationChanged && RealTime.Now - _targetsAt < TargetsSeconds ) return;
		_targetsAt = RealTime.Now;
		_isolationShown = _paint.IsolationVersion;

		var targets = _paint.Targets();
		var signature = "";
		foreach ( var target in targets ) signature += target.Key() + "/" + target.Title + ";";
		if ( signature != _thingsShown )
		{
			_thingsShown = signature;
			_targets = targets;
			_things.ClearChoices();
			_things.Add( Anything, "Painting: under the brush" );
			for ( int i = 0; i < targets.Count; i++ ) _things.Add( "" + i, "Painting: " + (targets[i].BodyPart == PicassoPaintParts.Eyes ? "Eyes" : targets[i].Title) );
		}

		var isolated = _paint.Isolated;
		var thing = isolated is null ? -1 : IndexOfThing( isolated );
		_things.Set( thing < 0 ? Anything : "" + thing, false );

		var parts = thing < 0 ? new List<PicassoPaintTarget>() : _paint.PartsOf( _targets[thing] );
		var partSignature = thing < 0 ? "" : _targets[thing].Key() + ":" + parts.Count;
		if ( partSignature != _partsShown )
		{
			_partsShown = partSignature;
			_partTargets = parts;
			_parts.ClearChoices();
			_parts.Add( "", thing < 0 ? "Any part" : "Whole " + _targets[thing].Title.ToLowerInvariant() );
			for ( int i = 0; i < parts.Count; i++ ) _parts.Add( "" + i, parts[i].Part );
		}
		var part = isolated is null || isolated.Whole ? -1 : IndexOfPart( isolated );
		_parts.Set( part < 0 ? "" : "" + part, false );
		_parts.SetClass( "off", thing < 0 || _targets[thing].BodyPart == PicassoPaintParts.Eyes );

		_chip.SetClass( "shown", isolated is not null );
		if ( isolated is not null ) _chipText.Text = "ISOLATED: " + isolated.Label();
	}

	int IndexOfThing( PicassoPaintTarget target )
	{
		// The eyes are listed apart from the body: an exact match first
		for ( int i = 0; i < _targets.Count; i++ )
			if ( _targets[i].BodyPart == PicassoPaintParts.Eyes && _targets[i].Same( target ) ) return i;
		for ( int i = 0; i < _targets.Count; i++ )
			if ( _targets[i].SameThing( target ) && _targets[i].BodyPart != PicassoPaintParts.Eyes ) return i;
		return -1;
	}

	int IndexOfPart( PicassoPaintTarget target )
	{
		for ( int i = 0; i < _partTargets.Count; i++ )
			if ( _partTargets[i].Same( target ) ) return i;
		return -1;
	}

	void PickThing( string value )
	{
		if ( value == Anything )
		{
			_paint.Unisolate();
			return;
		}
		var index = Index( value, _targets.Count );
		if ( index >= 0 ) _paint.Isolate( _targets[index] );
	}

	void PickPart( string value )
	{
		var isolated = _paint.Isolated;
		if ( isolated is null ) return;
		if ( value == "" )
		{
			_paint.Isolate( isolated.WholeThing() );
			return;
		}
		var index = Index( value, _partTargets.Count );
		if ( index >= 0 ) _paint.Isolate( _partTargets[index] );
	}

	static int Index( string value, int count )
	{
		var index = -1;
		if ( value.Length > 0 && value.Length < 4 )
		{
			index = 0;
			foreach ( var c in value )
			{
				if ( c < '0' || c > '9' ) return -1;
				index = index * 10 + (c - '0');
			}
		}
		return index < count ? index : -1;
	}

	// The bar's more menu: clear the part, the paint as code, and while a weapon is what you paint its skin's actions
	void MoreMenu( PicassoContextMenu menu )
	{
		var clear = _paint.ClearTarget;
		var canClear = clear is not null && _paint.CanClear;
		System.Action clearPart = () => { _paint.ClearPart(); };
		menu.Add( "clear", clear is null ? "Clear part" : "Clear " + clear.Label().ToLowerInvariant(), "", canClear,
			clear is null ? "Paint a part, or pick one" : "Nothing painted on it", clearPart );
		System.Action code = () => Game.ActiveScene.GetSystem<PicassoAppearanceCodeSystem>().Open( "paint" );
		menu.Add( "code", "Edit paint as code", "", true, "", code );

		var weapon = WeaponTarget();
		if ( weapon is null ) return;
		menu.AddSeparator();
		menu.AddHeading( weapon.Title );
		System.Action clearSkin = () => ClearSkinPaint( weapon );
		menu.Add( "remove", "Clear paint on this skin", "", _paint.ItemHasPaint( weapon ), "Nothing painted on this skin", clearSkin );
		System.Action original = () => UseOriginal( weapon );
		menu.Add( "restore", "Original", "", true, "", original );
	}

	// The weapon being painted: the isolated thing, else what the brush is over, else what was painted last
	PicassoPaintTarget WeaponTarget()
	{
		var target = _paint.Isolated ?? _paint.Hovered ?? _paint.LastTarget;
		return target is not null && target.Kind == PicassoPaintTarget.Weapon ? target.WholeThing() : null;
	}

	void ClearSkinPaint( PicassoPaintTarget weapon )
	{
		if ( !_paint.ClearItemPaint( weapon ) ) return;
		System.Action undo = () => { _paint.Undo(); };
		PicassoToasts.Show( this, "Paint cleared from " + weapon.Title, "info", "Undo", undo );
	}

	void UseOriginal( PicassoPaintTarget weapon )
	{
		var weapons = _scene.GetSystem<PicassoWeaponSystem>();
		if ( weapons is null ) return;
		PicassoWeaponOriginal.Use( weapons, weapon.Item, this );
	}

	// ---- One stroke

	// Outlines a stroke on its canvas (null: none)
	void Outline( PicassoPaintStrokePick pick )
	{
		_outlined = pick;
		_paint.HighlightStroke( pick );
	}

	// A finished stroke's actions, each one undo step: remove, colour, finish, opacity, size, order, duplicate
	void StrokeMenu( PicassoContextMenu menu, PicassoPaintStrokePick pick )
	{
		Outline( pick );
		_strokeMenu = menu;
		menu.AddHeading( pick.Label() );
		var stroke = pick.Stroke;
		var size = pick.CanvasSize;
		var locked = pick.OnBody && _paint.Sheets.Of( stroke.Layer ).Locked;
		var why = locked ? _paint.Sheets.Of( stroke.Layer ).Name + " is locked" : "";
		System.Action colour = () => OpenStrokeColour( pick );
		menu.Add( "colour", "Colour…", "", !locked, why, colour );
		// The option already in use only closes the menu: choosing it again would make an undo step that changes nothing
		System.Action keep = null;
		System.Action<PicassoContextMenu> finishes = sub =>
		{
			for ( int i = 0; i < PicassoPaintFinishes.Count; i++ )
			{
				var finish = PicassoPaintFinishes.NameAt( i );
				var current = PicassoPaintFinishes.Canonical( stroke.Finish ) == finish;
				System.Action use = () => Edit( pick, PicassoPaintStrokeEdit.Refinish( _paint.StrokesOf( pick ), pick.Index, finish, size ) );
				sub.Add( current ? "check" : "", PicassoPaintFinishes.TitleAt( i ), "", !locked, why, current ? keep : use );
			}
		};
		menu.AddSubmenu( "finish", "Finish", finishes );
		System.Action<PicassoContextMenu> opacities = sub =>
		{
			foreach ( var percent in new int[] { 100, 75, 50, 25 } )
			{
				var amount = percent / 100f;
				var current = MathF.Abs( stroke.Opacity - amount ) < 0.01f;
				System.Action use = () => Edit( pick, PicassoPaintStrokeEdit.Fade( _paint.StrokesOf( pick ), pick.Index, amount, size ) );
				sub.Add( current ? "check" : "", percent + "%", "", !locked, why, current ? keep : use );
			}
		};
		menu.AddSubmenu( "preview", "Opacity", opacities );
		System.Action<PicassoContextMenu> sizes = sub =>
		{
			foreach ( var percent in new int[] { 50, 75, 100, 150, 200 } )
			{
				var scale = percent / 100f;
				var current = MathF.Abs( stroke.Scale - scale ) < 0.01f;
				System.Action use = () => Edit( pick, PicassoPaintStrokeEdit.Resize( _paint.StrokesOf( pick ), pick.Index, scale, size ) );
				var can = !stroke.Fills && !locked;
				sub.Add( current ? "check" : "", percent + "% wide", "", can, locked ? why : "A fill covers its whole part", current ? keep : use );
			}
		};
		menu.AddSubmenu( "size", "Size", sizes );
		menu.AddSeparator();
		var top = pick.Index == pick.Count - 1;
		var bottom = pick.Index == 0;
		System.Action front = () => Edit( pick, PicassoPaintStrokeEdit.Reorder( _paint.StrokesOf( pick ), pick.Index, true, size ) );
		menu.Add( "chevron-up", "Bring to front", "", !top && !locked, locked ? why : "It is on top already", front );
		System.Action back = () => Edit( pick, PicassoPaintStrokeEdit.Reorder( _paint.StrokesOf( pick ), pick.Index, false, size ) );
		menu.Add( "chevron-down", "Send to back", "", !bottom && !locked, locked ? why : "It is underneath already", back );
		System.Action duplicate = () => Edit( pick, PicassoPaintStrokeEdit.Duplicate( _paint.StrokesOf( pick ), pick.Index, size ) );
		menu.Add( "duplicate", "Duplicate", "", !locked, why, duplicate );
		menu.AddSeparator();
		System.Action remove = () => Edit( pick, PicassoPaintStrokeEdit.Remove( _paint.StrokesOf( pick ), pick.Index, size ) );
		menu.Add( "delete", "Remove", "Del", !locked, why, remove );
	}

	// One stroke edit kept as one undo step; a toast when it couldn't be
	void Edit( PicassoPaintStrokePick pick, PicassoPaintStrokeEdit edit )
	{
		Outline( null );
		if ( edit is null || _paint.EditStroke( pick, edit, true ) is null )
			PicassoToasts.Show( this, _paint.Refused != "" ? _paint.Refused : "That stroke is still being drawn: try again in a moment", "error", "", null );
	}

	// The colour picker on a stroke: the stroke follows every move (shown a few times a second), one undo step once chosen
	void OpenStrokeColour( PicassoPaintStrokePick pick )
	{
		var start = pick.Stroke.Colour ?? "#ffffff";
		var size = pick.CanvasSize;
		_colourStep = null;
		_colourShownAt = -1f;
		System.Action<string> show = hex =>
		{
			var parsed = PicassoColours.Parse( hex );
			if ( !parsed.HasValue || RealTime.Now - _colourShownAt < 0.08f ) return;
			_colourShownAt = RealTime.Now;
			var step = _paint.EditStroke( pick, PicassoPaintStrokeEdit.Recolour( _paint.StrokesOf( pick ), pick.Index, PicassoColours.Hex( parsed.Value ).ToLowerInvariant(), size ), false );
			_colourStep ??= step;
		};
		System.Action<string> chosen = hex =>
		{
			var parsed = PicassoColours.Parse( hex );
			var unchanged = !parsed.HasValue || PicassoColours.Hex( parsed.Value ).ToLowerInvariant() == start.ToLowerInvariant();
			if ( unchanged ) _paint.Revert( _colourStep );
			else
			{
				var step = _paint.EditStroke( pick, PicassoPaintStrokeEdit.Recolour( _paint.StrokesOf( pick ), pick.Index, PicassoColours.Hex( parsed.Value ).ToLowerInvariant(), size ), false );
				_colourStep ??= step;
				_paint.KeepStep( _colourStep );
			}
			_colourStep = null;
			Outline( null );
		};
		Outline( pick );
		PicassoColourPanel.OpenBelow( _tools.Well, start, show, chosen );
	}

	// ---- Tools

	void Pick( string id )
	{
		// A guest paints: picking strokes and stickers stay the owner's
		if ( _paint.Guest && (id == PicassoPaintToolColumn.Select || id == PicassoPaintToolColumn.Stickers) ) return;
		if ( id == PicassoPaintToolColumn.Eyedropper )
		{
			OpenEyedropper();
			return;
		}
		// What was being drawn is kept first (a curve waiting to be bent, a stroke)
		if ( _held ) _paint.EndStroke();
		_held = false;
		_paint.Lift();

		var stickers = id == PicassoPaintToolColumn.Stickers;
		if ( stickers && _stickerTool is null ) _stickerTool = Stage.AddChild( new PicassoStickerTool( _scene ) );
		else if ( !stickers && _stickerTool is not null )
		{
			_stickerTool.Delete();
			_stickerTool = null;
		}
		_picked = id;
		_selecting = id == PicassoPaintToolColumn.Select || stickers;
		var brush = _paint.Brush;
		if ( id.StartsWith( PicassoPaintToolColumn.ShapePrefix ) )
		{
			_lastShape = id.Substring( PicassoPaintToolColumn.ShapePrefix.Length );
			brush.ShapeKind = _lastShape;
			brush.Tool = _paint.Tools.Find( "outline" );
		}
		else
		{
			brush.ShapeKind = "";
			if ( !_selecting ) brush.Tool = _paint.Tools.Find( id );
		}
		if ( _selecting ) _paint.Hover( null );
		if ( !_selecting || stickers ) Outline( null );
		_tools.Show( id );
		_options.Show( id );
		ShowBrush();
		_remember = true;
	}

	// The colour well and the swatches' current colour
	void ShowBrush()
	{
		var brush = _paint.Brush;
		_tools.ShowColours( brush.Colour(), brush.Second() );
		_swatches.Current( PicassoColours.Hex( brush.Colour() ) );
	}

	// A fine ring on the surface where the mouse is, as wide as a dab: only where a stroke may land
	void Ring( PicassoPaintHit hit )
	{
		var camera = _scene.Camera;
		if ( hit is null || !camera.IsValid() )
		{
			_ring.Hide();
			return;
		}

		var normal = hit.Normal;
		var centre = hit.Position + normal * RingLift;
		_ring.Begin();
		_ring.Ring( centre, normal, _paint.Brush.Radius(), Color.White, (centre - camera.WorldPosition).Length * RingWidth, RingSegments );
		_ring.End();
	}

	// ---- Remembered settings

	void Recall()
	{
		var brush = _paint.Brush;
		_picked = PicassoUiMemory.Get( Memory + "tool", "brush" );
		if ( !Known( _picked ) ) _picked = "brush";
		_lastShape = PicassoUiMemory.Get( Memory + "shape", PicassoPaintShapes.Rectangle );
		if ( !PicassoPaintShapes.Known( _lastShape ) ) _lastShape = PicassoPaintShapes.Rectangle;
		var first = PicassoColours.Parse( PicassoUiMemory.Get( Memory + "colour", "" ) );
		if ( first.HasValue ) brush.SetColour( first.Value );
		var second = PicassoColours.Parse( PicassoUiMemory.Get( Memory + "second", "" ) );
		if ( second.HasValue ) brush.SetSecond( second.Value );
		brush.Size = Math.Clamp( PicassoUiMemory.GetNumber( Memory + "size", (int)(brush.Size * 1000f) ) / 1000f, PicassoPaintBrush.MinSize, PicassoPaintBrush.MaxSize );
		brush.Softness = Math.Clamp( PicassoUiMemory.GetNumber( Memory + "softness", (int)(brush.Softness * 1000f) ) / 1000f, 0f, 1f );
		brush.Opacity = Math.Clamp( PicassoUiMemory.GetNumber( Memory + "opacity", (int)(brush.Opacity * 1000f) ) / 1000f, PicassoPaintBrush.MinOpacity, 1f );
		brush.Sides = Math.Clamp( PicassoUiMemory.GetNumber( Memory + "sides", brush.Sides ), PicassoPaintShapes.MinSides, PicassoPaintShapes.MaxSides );
		brush.Finish = PicassoPaintFinishes.Canonical( PicassoUiMemory.Get( Memory + "finish", "" ) );
		var mode = PicassoUiMemory.Get( Memory + "mode", PicassoPaintBrush.OutlineMode );
		brush.ShapeMode = mode == PicassoPaintBrush.FillMode || mode == PicassoPaintBrush.BothMode ? mode : PicassoPaintBrush.OutlineMode;
	}

	void Remember()
	{
		_remember = false;
		var brush = _paint.Brush;
		PicassoUiMemory.Set( Memory + "tool", _picked );
		PicassoUiMemory.Set( Memory + "shape", _lastShape );
		PicassoUiMemory.Set( Memory + "colour", PicassoColours.Hex( brush.Colour() ) );
		PicassoUiMemory.Set( Memory + "second", PicassoColours.Hex( brush.Second() ) );
		PicassoUiMemory.SetNumber( Memory + "size", (int)MathF.Round( brush.Size * 1000f ) );
		PicassoUiMemory.SetNumber( Memory + "softness", (int)MathF.Round( brush.Softness * 1000f ) );
		PicassoUiMemory.SetNumber( Memory + "opacity", (int)MathF.Round( brush.Opacity * 1000f ) );
		PicassoUiMemory.SetNumber( Memory + "sides", brush.Sides );
		PicassoUiMemory.Set( Memory + "finish", brush.Finish ?? "" );
		PicassoUiMemory.Set( Memory + "mode", brush.ShapeMode );
	}

	// Whether a remembered tool id is one the column has (Stickers and the eyedropper aren't kept: they open things)
	bool Known( string id )
	{
		if ( id == PicassoPaintToolColumn.Select ) return true;
		if ( id.StartsWith( PicassoPaintToolColumn.ShapePrefix ) ) return PicassoPaintShapes.Known( id.Substring( PicassoPaintToolColumn.ShapePrefix.Length ) );
		foreach ( var tool in _paint.Tools.All )
			if ( tool.Name == id && tool.Name != "outline" && tool.Name != "shape" ) return true;
		return false;
	}
}
