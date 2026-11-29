/// <summary>
/// The Paint section: paint straight onto your character, the cosmetics you wear and the weapon in your hands, in the
/// 3D view.
/// - Along the bottom, the tool dock: Select (V), the main tools (Brush B, Fill G, Eraser E, Stickers K; the picked one
///   full strength with a line under it) and a flyout of more brushes (Airbrush A, Spray S, Marker M, Glow N; its icon
///   is the last one picked), with the picked tool's name in mono capitals under them; the colour (white at first; its
///   swatch and hex; a click opens the colour picker above) and the eyedropper (I: a colour from the screen), the size
///   and softness sliders (typed values too; [ and ] step the size), then Undo, Redo and the more menu (Clear part,
///   Edit paint as code, and while a weapon is what you paint, Clear paint on this skin and Original). The dock keeps
///   its width whatever you paint.
/// - Over it, the target bar: the thing ("Painting: under the brush", Body, each cosmetic, the weapon), its part once a
///   thing is picked (the whole thing, or one part: the weapon's and cosmetics' parts as the Weapons page names them),
///   and while one is isolated a chip that lets go of it (also Escape, a click on empty space, or the right-click
///   menu). Then one line of help.
/// - Left-drag paints where the mouse is; a stroke keeps to the part it started on. A click on something picks it:
///   strokes then go only there, the rest shaded, until you pick something else or let go. A fine ring shows where and
///   how big a dab lands, a faint outline what it is on.
/// - Ctrl+Z undoes, Ctrl+Y or Ctrl+Shift+Z redoes: a step is a stroke until the brush lifts or pauses.
/// </summary>
public sealed class PicassoPaintPage : Sandbox.UI.Panel
{
	const string StyleSheetPath = "/Code/Features/Paint/PicassoPaintPage.scss";
	// The cursor ring: how many straight pieces it is drawn with, and how far off the surface it floats
	const int RingSegments = 24;
	const float RingLift = 0.08f;
	// Its line's width per inch away from the camera (about 1.5px)
	const float RingWidth = 0.0016f;
	// [ and ] change the size by this share of the range
	const float SizeStep = 0.05f;
	// How far your character's outline reaches past its bones (a limb's half thickness), in inches
	const float BodyPad = 5f;
	// What the brush is over is looked up again when the mouse moves, or this often while it rests (the body breathes)
	const float HoverSeconds = 0.1f;
	// The targets (worn cosmetics, the weapon) are looked at again this often
	const float TargetsSeconds = 0.5f;
	const string Anything = "any";

	Scene _scene;
	PicassoBodyPaintSystem _paint;
	Sandbox.UI.Panel _dock;
	Sandbox.UI.Panel _bar;
	// The picked tool's name under the tools, and the flyout of more brushes (its icon: the last one picked)
	Sandbox.UI.Label _toolCaption;
	PicassoIconButton _brushesButton;
	string _brushesIcon = "airbrush";
	PicassoDropdown _things;
	PicassoDropdown _parts;
	Sandbox.UI.Panel _chip;
	Sandbox.UI.Label _chipText;
	Sandbox.UI.Panel _colour;
	Sandbox.UI.Panel _colourSwatch;
	Sandbox.UI.Label _colourHex;
	Sandbox.UI.Label _help;
	PicassoIconButton _undo;
	PicassoIconButton _redo;
	// The tools with their own button, and every tool's name and key (the flyout's included)
	List<PicassoIconButton> _toolButtons = new List<PicassoIconButton>();
	List<string> _buttonNames = new List<string>();
	List<string> _toolNames = new List<string>();
	List<string> _toolKeys = new List<string>();
	PicassoSlider _size;
	PicassoSlider _softness;
	bool _held;
	// Select mode (V): no painting; the stroke under the mouse is outlined, a click opens its menu
	bool _selecting;
	PicassoIconButton _selectButton;
	// The stroke outlined (hovered in select mode, or whose menu is open) and that menu
	PicassoPaintStrokePick _outlined;
	PicassoContextMenu _strokeMenu;
	// A live colour edit: the step that undoes it (kept once the colour is chosen) and when it was last shown
	PicassoPaintUndo _colourStep;
	float _colourShownAt;
	// The brush ring, in real lines the menu's studio camera sees (it doesn't draw the debug overlay)
	PicassoLines _ring = new PicassoLines( "Picasso brush ring", PicassoLines.StudioTag );
	// The Stickers tool (K): its panel over the dock while it is on; clicks, keys and the menu go to it
	PicassoStickerTool _stickerTool;
	PicassoIconButton _stickerButton;

	// What is shown, so the dock changes only when something did
	int _undoShown = -1;
	int _redoShown = -1;
	string _helpShown = "";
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

	/// <summary>Clicks over your character and keys, from the menu's viewport.</summary>
	public PicassoWorldInput World { get; private set; }

	/// <summary>The panel the mouse belongs to: the dock (and the target bar over it).</summary>
	public Sandbox.UI.Panel MouseOwner => _dock;

	public PicassoPaintPage( Scene scene )
	{
		_scene = scene;
		_paint = scene.GetSystem<PicassoBodyPaintSystem>();
		_paint.Active = true;
		StyleSheet.Load( StyleSheetPath );
		AddClass( "picasso-paint" );

		_help = AddChild( new Sandbox.UI.Label( "" ) );
		_help.AddClass( "paint-help" );
		_dock = AddChild<Sandbox.UI.Panel>( "dock" );
		BuildDock( _dock );
		// Over the dock, inside it: the mouse over either is the page's, not the world's
		_bar = _dock.AddChild<Sandbox.UI.Panel>( "target-bar" );
		BuildBar( _bar );
		ShowBrush();

		World = new PicassoWorldInput();
		System.Action<string> pressed = Pressed;
		System.Action<string> released = Released;
		System.Action<PicassoKey> key = pressedKey => pressedKey.Used = KeyUsed( pressedKey );
		System.Action<PicassoContextMenu> menu = WorldMenu;
		World.Pressed = pressed;
		World.Released = released;
		World.Key = key;
		World.Menu = menu;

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

	/// <summary>Escape or the back arrow: lets go of what is isolated first (Escape reaches the page as a key before this).</summary>
	public bool Back() => _paint.Unisolate();

	public override void Tick()
	{
		base.Tick();
		ShowState();
		ShowTargets();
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
			if ( !_dock.HasHovered && !_stickerTool.HasHovered ) _stickerTool.Drag();
			return;
		}

		if ( _held )
		{
			_paint.StrokeTo( Mouse.Position );
			// No ring while painting: the stroke spends the frame's rays
			_ring.Hide();
			return;
		}
		if ( _dock.HasHovered )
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
			// Select mode: the stroke under the mouse is outlined (one lookup in its canvas's stroke ids)
			if ( _selecting && (_strokeMenu is null || !_strokeMenu.IsValid()) ) Outline( _paint.StrokeAt( mouse ) );
		}
		Ring( _allowed && !_selecting ? _hit : null );
	}

	// The buttons' states and the help line: set only when they change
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
		_dock.SetClass( "busy", !_paint.Ready );
		var help = _paint.Refused != "" ? _paint.Refused
			: !_paint.Ready ? "Getting your character ready to paint…"
			: _paint.Isolated is not null ? "Painting only on it. Esc or a click on empty space lets go"
			: _paint.CanUndo ? "Left-drag to paint, click to pick what to paint, Ctrl+Z to undo"
			: "Pick a brush and paint on your character, a cosmetic or your weapon";
		if ( help != _helpShown )
		{
			_helpShown = help;
			_help.Text = help;
		}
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
		_held = _paint.BeginStrokeAt( Mouse.Position );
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
	}

	bool KeyUsed( PicassoKey key )
	{
		if ( _stickerTool is not null && _stickerTool.Key( key ) ) return true;
		if ( key.Button == "escape" && _stickerTool is not null )
		{
			PickTool( "brush" );
			return true;
		}
		if ( key.Button == "escape" ) return _paint.Unisolate();
		if ( !key.Ctrl && !key.Alt && key.Button == "k" )
		{
			PickTool( "stickers" );
			return true;
		}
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
		if ( key.Ctrl || key.Alt ) return false;
		if ( key.Button == "[" || key.Button == "leftbracket" || key.Button == "]" || key.Button == "rightbracket" )
		{
			var grow = key.Button == "]" || key.Button == "rightbracket";
			var step = (PicassoPaintBrush.MaxSize - PicassoPaintBrush.MinSize) * SizeStep;
			_size.Set( _size.Value + (grow ? step : -step), true );
			return true;
		}
		if ( key.Button == "i" )
		{
			OpenEyedropper();
			return true;
		}
		if ( key.Button == "v" )
		{
			PickTool( "select" );
			return true;
		}
		for ( int i = 0; i < _toolKeys.Count; i++ )
		{
			if ( key.Button != _toolKeys[i] ) continue;
			PickTool( _toolNames[i] );
			return true;
		}
		return false;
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

	// A colour from the screen under the cursor becomes the brush's
	void OpenEyedropper()
	{
		System.Action<string> picked = hex =>
		{
			var colour = PicassoColours.Parse( hex );
			if ( !colour.HasValue ) return;
			_paint.Brush.SetColour( colour.Value );
			PicassoColours.Remember( hex );
			ShowBrush();
		};
		PicassoEyedropper.Open( this, picked );
	}

	// ---- The target bar

	void BuildBar( Sandbox.UI.Panel bar )
	{
		_things = bar.AddChild( new PicassoDropdown() );
		_things.AddClass( "things" );
		_things.Tooltip = "What to paint on: whatever is under the brush, or only one thing";
		_things.TooltipClass = "picasso-tooltip";
		System.Action<string> thing = PickThing;
		_things.Changed = thing;

		_parts = bar.AddChild( new PicassoDropdown() );
		_parts.AddClass( "parts" );
		_parts.Tooltip = "Which part: the whole thing, or only one part";
		_parts.TooltipClass = "picasso-tooltip";
		System.Action<string> part = PickPart;
		_parts.Changed = part;

		_chip = bar.AddChild<Sandbox.UI.Panel>( "isolated" );
		_chipText = _chip.AddChild( new Sandbox.UI.Label( "" ) );
		_chipText.AddClass( "isolated-text" );
		System.Action stop = () => { _paint.Unisolate(); };
		_chip.AddChild( new PicassoIconButton( "preview", "Stop isolating: paint whatever is under the brush", "Esc", stop ) ).AddClass( "isolated-stop" );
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
			for ( int i = 0; i < targets.Count; i++ ) _things.Add( "" + i, "Painting: " + targets[i].Title );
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
		_parts.SetClass( "off", thing < 0 );

		_chip.SetClass( "shown", isolated is not null );
		if ( isolated is not null ) _chipText.Text = "ISOLATED: " + isolated.Label();
	}

	int IndexOfThing( PicassoPaintTarget target )
	{
		for ( int i = 0; i < _targets.Count; i++ )
			if ( _targets[i].SameThing( target ) ) return i;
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

	// ---- The dock

	void BuildDock( Sandbox.UI.Panel dock )
	{
		// The tools over the picked one's name: Select, the main tools, then the flyout of more brushes
		var toolColumn = dock.AddChild<Sandbox.UI.Panel>( "dock-tools" );
		var tools = toolColumn.AddChild<Sandbox.UI.Panel>( "dock-group tools" );
		System.Action select = () => PickTool( "select" );
		_selectButton = tools.AddChild( new PicassoIconButton( "select", "Select a stroke to edit (right-click works with any tool)", "V", select ) );
		_selectButton.AddClass( "tool" );
		_selectButton.AddClass( "tool-select" );
		foreach ( PicassoPaintTool tool in _paint.Tools.All )
		{
			string name = tool.Name;
			var shortcut = ToolKey( name );
			_toolNames.Add( name );
			_toolKeys.Add( shortcut );
			if ( IsMoreBrush( name ) ) continue;
			System.Action pick = () => PickTool( name );
			var button = tools.AddChild( new PicassoIconButton( name, tool.Title, shortcut.ToUpperInvariant(), pick ) );
			button.AddClass( "tool" );
			_toolButtons.Add( button );
			_buttonNames.Add( name );
		}
		System.Action stickers = () => PickTool( "stickers" );
		_stickerButton = tools.AddChild( new PicassoIconButton( "sticker", "Stickers: place, move and edit stickers", "K", stickers ) );
		_stickerButton.AddClass( "tool" );
		System.Action brushes = OpenMoreBrushes;
		_brushesButton = tools.AddChild( new PicassoIconButton( _brushesIcon, "More brushes: Airbrush (A), Spray (S), Marker (M), Glow (N)", "", brushes ) );
		_brushesButton.AddClass( "tool" );
		_brushesButton.AddClass( "tool-more" );
		_toolCaption = toolColumn.AddChild( new Sandbox.UI.Label( "" ) );
		_toolCaption.AddClass( "tool-caption" );

		dock.AddChild<Sandbox.UI.Panel>( "dock-divider" );

		// The colour: its swatch and hex; a click opens the picker above the dock
		_colour = dock.AddChild<Sandbox.UI.Panel>( "colour" );
		_colourSwatch = _colour.AddChild<Sandbox.UI.Panel>( "colour-swatch" );
		PicassoMotion.Breathe( _colourSwatch, true );
		var words = _colour.AddChild<Sandbox.UI.Panel>( "colour-words" );
		words.AddChild( new Sandbox.UI.Label( "Colour" ) ).AddClass( "dock-type" );
		_colourHex = words.AddChild( new Sandbox.UI.Label( "" ) );
		_colourHex.AddClass( "colour-hex" );
		_colour.Tooltip = "Pick a colour";
		_colour.TooltipClass = "picasso-tooltip";
		System.Action open = OpenPicker;
		_colour.AddEventListener( "onclick", open );
		System.Action dropper = OpenEyedropper;
		dock.AddChild( new PicassoIconButton( "eyedropper", "Pick a colour from the screen", "I", dropper ) ).AddClass( "dock-eyedropper" );

		dock.AddChild<Sandbox.UI.Panel>( "dock-divider" );

		var brush = _paint.Brush;
		_size = Strip( dock, "Size", PicassoPaintBrush.MinSize, PicassoPaintBrush.MaxSize, 0.8f, brush.Size );
		_size.Unit = "\"";
		_softness = Strip( dock, "Softness", 0f, 1f, 0.5f, brush.Softness );
		_softness.DisplayScale = 100f;
		_softness.Decimals = 0;
		_softness.Unit = "%";
		_softness.Set( brush.Softness, false );
		System.Action<float> size = value => { _paint.Brush.Size = value; ShowBrush(); };
		System.Action<float> softness = value => { _paint.Brush.Softness = value; ShowBrush(); };
		_size.Changed = size;
		_softness.Changed = softness;

		dock.AddChild<Sandbox.UI.Panel>( "dock-divider" );

		var actions = dock.AddChild<Sandbox.UI.Panel>( "dock-group" );
		System.Action undo = () => { _paint.Undo(); };
		_undo = actions.AddChild( new PicassoIconButton( "undo", "Undo", "Ctrl+Z", undo ) );
		System.Action redo = () => { _paint.Redo(); };
		_redo = actions.AddChild( new PicassoIconButton( "redo", "Redo", "Ctrl+Y", redo ) );
		System.Action<PicassoContextMenu> more = MoreMenu;
		System.Action openMore = () => more( PicassoContextMenu.OpenAt( this, Mouse.Position ) );
		actions.AddChild( new PicassoIconButton( "more", "More", "", openMore ) );
	}

	// Airbrush, Spray, Marker and Glow: variations of the brush, picked from the flyout or by key
	static bool IsMoreBrush( string tool )
	{
		return tool == "airbrush" || tool == "spray" || tool == "marker" || tool == "glow";
	}

	// The flyout of more brushes, each with its key
	void OpenMoreBrushes()
	{
		var menu = PicassoContextMenu.OpenAt( this, Mouse.Position );
		menu.AddHeading( "More brushes" );
		foreach ( PicassoPaintTool tool in _paint.Tools.All )
		{
			string name = tool.Name;
			if ( !IsMoreBrush( name ) ) continue;
			System.Action pick = () => PickTool( name );
			menu.Add( name, tool.Title, ToolKey( name ).ToUpperInvariant(), true, "", pick );
		}
	}

	// The dock's more menu: clear the part, the paint as code, and while a weapon is what you paint its skin's actions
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
		System.Action colour = () => OpenStrokeColour( pick );
		menu.Add( "colour", "Colour…", "", true, "", colour );
		// The option already in use only closes the menu: choosing it again would make an undo step that changes nothing
		System.Action keep = null;
		System.Action<PicassoContextMenu> finishes = sub =>
		{
			for ( int i = 0; i < PicassoPaintFinishes.Count; i++ )
			{
				var finish = PicassoPaintFinishes.NameAt( i );
				var current = PicassoPaintFinishes.Canonical( stroke.Finish ) == finish;
				System.Action use = () => Edit( pick, PicassoPaintStrokeEdit.Refinish( _paint.StrokesOf( pick ), pick.Index, finish, size ) );
				sub.Add( current ? "check" : "", PicassoPaintFinishes.TitleAt( i ), "", true, "", current ? keep : use );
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
				sub.Add( current ? "check" : "", percent + "%", "", true, "", current ? keep : use );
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
				sub.Add( current ? "check" : "", percent + "% wide", "", !stroke.Fills, "A fill covers its whole part", current ? keep : use );
			}
		};
		menu.AddSubmenu( "size", "Size", sizes );
		menu.AddSeparator();
		var top = pick.Index == pick.Count - 1;
		var bottom = pick.Index == 0;
		System.Action front = () => Edit( pick, PicassoPaintStrokeEdit.Reorder( _paint.StrokesOf( pick ), pick.Index, true, size ) );
		menu.Add( "chevron-up", "Bring to front", "", !top, "It is on top already", front );
		System.Action back = () => Edit( pick, PicassoPaintStrokeEdit.Reorder( _paint.StrokesOf( pick ), pick.Index, false, size ) );
		menu.Add( "chevron-down", "Send to back", "", !bottom, "It is underneath already", back );
		System.Action duplicate = () => Edit( pick, PicassoPaintStrokeEdit.Duplicate( _paint.StrokesOf( pick ), pick.Index, size ) );
		menu.Add( "duplicate", "Duplicate", "", true, "", duplicate );
		menu.AddSeparator();
		System.Action remove = () => Edit( pick, PicassoPaintStrokeEdit.Remove( _paint.StrokesOf( pick ), pick.Index, size ) );
		menu.Add( "delete", "Remove", "Del", true, "", remove );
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
		PicassoColourPanel.OpenBelow( _dock, start, show, chosen );
	}

	// Each tool's key
	static string ToolKey( string tool )
	{
		switch ( tool )
		{
			case "brush": return "b";
			case "airbrush": return "a";
			case "spray": return "s";
			case "marker": return "m";
			case "glow": return "n";
			case "fill": return "g";
			case "eraser": return "e";
		}
		return "";
	}

	PicassoSlider Strip( Sandbox.UI.Panel dock, string title, float min, float max, float start, float value )
	{
		var group = dock.AddChild<Sandbox.UI.Panel>( "dock-slider" );
		group.AddChild( new Sandbox.UI.Label( title ) ).AddClass( "dock-type" );
		var strip = group.AddChild( new PicassoSlider() );
		strip.Min = min;
		strip.Max = max;
		strip.Default = start;
		strip.Set( value, false );
		return strip;
	}

	// The colour picker above the dock: the brush follows every move; Escape puts the brush back
	void OpenPicker()
	{
		var brush = _paint.Brush;
		var start = PicassoColours.Hex( brush.Colour() );
		var was = brush.Colour();
		System.Action<string> preview = hex =>
		{
			var parsed = PicassoColours.Parse( hex );
			if ( hex == start || !parsed.HasValue ) _paint.Brush.SetColour( was );
			else _paint.Brush.SetColour( parsed.Value );
			ShowBrush();
		};
		// Tied to the whole dock, so it never covers the dock's own controls; and clear of your character
		PicassoColourPanel.OpenBelow( _dock, start, preview, preview );
	}

	void PickTool( string name )
	{
		var stickers = name == "stickers";
		if ( stickers && _stickerTool is null )
		{
			_stickerTool = AddChild( new PicassoStickerTool( _scene ) );
			if ( _held ) _paint.EndStroke();
			_held = false;
		}
		else if ( !stickers && _stickerTool is not null )
		{
			_stickerTool.Delete();
			_stickerTool = null;
		}
		if ( stickers ) name = "select";
		_selecting = name == "select";
		if ( !_selecting ) _paint.Brush.Tool = _paint.Tools.Find( name );
		else _paint.Hover( null );
		if ( !_selecting || stickers ) Outline( null );
		ShowBrush();
	}

	// The picked tool and its name, the flyout's icon (the last more brush picked), the colour swatch and its hex
	void ShowBrush()
	{
		var brush = _paint.Brush;
		var tool = brush.Tool.Name;
		for ( int i = 0; i < _toolButtons.Count; i++ ) _toolButtons[i].Active = !_selecting && _buttonNames[i] == tool;
		_selectButton.Active = _selecting && _stickerTool is null;
		_stickerButton.Active = _stickerTool is not null;
		var moreBrush = !_selecting && IsMoreBrush( tool );
		if ( moreBrush && tool != _brushesIcon )
		{
			_brushesIcon = tool;
			_brushesButton.SetIcon( tool );
		}
		_brushesButton.Active = moreBrush;
		var caption = _stickerTool is not null ? "Stickers" : _selecting ? "Select" : tool;
		_toolCaption.Text = caption.ToUpperInvariant();

		var colour = brush.Colour();
		_colourSwatch.Style.BackgroundColor = colour;
		_colourHex.Text = PicassoColours.Hex( colour );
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
}
