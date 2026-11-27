/// <summary>
/// The Paint section: paint straight onto your character in the 3D view.
/// - Along the bottom, the tool dock: a 52px button per tool (Brush B, Airbrush A, Spray S, Marker M, Glow N, Fill G,
///   Eraser E; the picked one gold with a clipped corner), the colour (its swatch and hex; a click opens the colour
///   picker above) and the eyedropper (I: a colour from your character or the scene), the size and softness sliders
///   (typed values too; [ and ] step the size), then Undo and Clear part.
/// - Over it, one line of help: what to do, or what the brush does.
/// - Left-drag over your character paints where the mouse is; a stroke keeps to the part it started on (face, chest,
///   arms, hands, legs or feet). A fine ring in the brush's colour shows where and how big a dab lands.
/// - Ctrl+Z undoes the last stroke, fill or clear; Clear part takes the paint off the part last painted.
/// Escape or "Go back" closes the picker first.
/// </summary>
public sealed class PicassoPaintPage : Sandbox.UI.Panel
{
	const string StyleSheetPath = "/Code/Features/Paint/PicassoPaintPage.scss";
	// The cursor ring: how many straight pieces it is drawn with, and how far off the skin it floats
	const int RingSegments = 24;
	const float RingLift = 0.08f;
	// Its line's width per inch away from the camera (about 1.5px)
	const float RingWidth = 0.0016f;
	// [ and ] change the size by this share of the range
	const float SizeStep = 0.05f;
	// How far your character's outline reaches past its bones (a limb's half thickness), in inches
	const float BodyPad = 5f;

	Scene _scene;
	PicassoBodyPaintSystem _paint;
	Sandbox.UI.Panel _dock;
	Sandbox.UI.Panel _colour;
	Sandbox.UI.Panel _colourSwatch;
	Sandbox.UI.Label _colourHex;
	Sandbox.UI.Label _help;
	PicassoIconButton _undo;
	PicassoIconButton _clear;
	List<PicassoIconButton> _toolButtons = new List<PicassoIconButton>();
	List<string> _toolNames = new List<string>();
	List<string> _toolKeys = new List<string>();
	PicassoSlider _size;
	PicassoSlider _softness;
	bool _held;
	int _clearShown = -2;
	PlayerController _player;
	// The brush ring, in real lines the menu's studio camera sees (it doesn't draw the debug overlay)
	PicassoLines _ring = new PicassoLines( "Picasso brush ring", PicassoLines.StudioTag );

	/// <summary>Clicks over your character and keys, from the menu's viewport.</summary>
	public PicassoWorldInput World { get; private set; }

	/// <summary>The panel the mouse belongs to: the dock.</summary>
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
		ShowBrush();

		World = new PicassoWorldInput();
		System.Action<string> pressed = Pressed;
		System.Action<string> released = Released;
		System.Action<PicassoKey> key = pressedKey => pressedKey.Used = KeyUsed( pressedKey );
		World.Pressed = pressed;
		World.Released = released;
		World.Key = key;

		// The colour picker opens clear of your character, so the colour shows beside what you paint
		System.Func<Rect> keepClear = BodyOnScreen;
		PicassoKeepClear.Set( this, keepClear );
	}

	// Your character on screen (screen pixels): its bones, grown by a limb's thickness
	Rect BodyOnScreen()
	{
		var camera = _scene.Camera;
		if ( !_player.IsValid() ) _player = _scene.GetAllComponents<PlayerController>().FirstOrDefault( x => !x.IsProxy );
		var body = _player.IsValid() ? _player.Renderer : null;
		if ( !camera.IsValid() || !body.IsValid() ) return new Rect( 0f, 0f, 0f, 0f );
		return PicassoScreenBounds.OfBones( camera, body, null, BodyPad );
	}

	/// <summary>Escape or "Go back": nothing of its own (the picker is a layer the menu closes first).</summary>
	public bool Back() => false;

	public override void Tick()
	{
		base.Tick();
		_undo.SetEnabled( _paint.CanUndo, "Nothing to undo yet" );
		var last = _paint.LastPart;
		if ( last != _clearShown )
		{
			_clearShown = last;
			_clear.SetEnabled( last != PicassoPaintParts.None, "Paint a part first" );
			_clear.Rename( last == PicassoPaintParts.None ? "Clear part" : $"Clear the {_paint.Parts.Name( last )}" );
		}
		_dock.SetClass( "busy", !_paint.Ready );
		_help.Text = !_paint.Ready ? "Getting your character ready to paint…"
			: _paint.CanUndo ? "Left-drag to paint  ·  [ ] size  ·  Ctrl+Z undo"
			: "Pick a brush and paint on your character";

		if ( _held )
		{
			_paint.StrokeTo( Mouse.Position );
			// No ring while painting: the stroke spends the frame's rays
			_ring.Hide();
			return;
		}
		if ( !_dock.HasHovered ) Ring( _paint.HitAt( Mouse.Position ) );
		else _ring.Hide();
	}

	public override void OnDeleted()
	{
		base.OnDeleted();
		PicassoKeepClear.Clear( this );
		_ring.Destroy();
		if ( _held ) _paint.EndStroke();
		_held = false;
		_paint.Active = false;
	}

	void Pressed( string button )
	{
		if ( button != "left" ) return;
		_held = _paint.BeginStrokeAt( Mouse.Position );
	}

	void Released( string button )
	{
		if ( button != "left" || !_held ) return;
		_held = false;
		_paint.EndStroke();
	}

	bool KeyUsed( PicassoKey key )
	{
		if ( key.Button == "z" && key.Ctrl )
		{
			_paint.Undo();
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
		for ( int i = 0; i < _toolKeys.Count; i++ )
		{
			if ( key.Button != _toolKeys[i] ) continue;
			PickTool( _toolNames[i] );
			return true;
		}
		return false;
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

	void BuildDock( Sandbox.UI.Panel dock )
	{
		var tools = dock.AddChild<Sandbox.UI.Panel>( "dock-group tools" );
		foreach ( PicassoPaintTool tool in _paint.Tools.All )
		{
			string name = tool.Name;
			var shortcut = ToolKey( name );
			System.Action pick = () => PickTool( name );
			var button = tools.AddChild( new PicassoIconButton( name, tool.Title, shortcut.ToUpperInvariant(), pick ) );
			button.AddClass( "tool" );
			_toolButtons.Add( button );
			_toolNames.Add( name );
			_toolKeys.Add( shortcut );
		}

		dock.AddChild<Sandbox.UI.Panel>( "dock-divider" );

		// The colour: its swatch and hex; a click opens the picker above the dock
		_colour = dock.AddChild<Sandbox.UI.Panel>( "colour" );
		_colourSwatch = _colour.AddChild<Sandbox.UI.Panel>( "colour-swatch" );
		var words = _colour.AddChild<Sandbox.UI.Panel>( "colour-words" );
		words.AddChild( new Sandbox.UI.Label( "Colour" ) ).AddClass( "dock-type" );
		_colourHex = words.AddChild( new Sandbox.UI.Label( "" ) );
		_colourHex.AddClass( "colour-hex" );
		_colour.Tooltip = "Pick a colour";
		_colour.TooltipClass = "picasso-tooltip";
		System.Action open = OpenPicker;
		_colour.AddEventListener( "onclick", open );
		System.Action dropper = OpenEyedropper;
		dock.AddChild( new PicassoIconButton( "eyedropper", "Pick a colour from your character or the scene", "I", dropper ) ).AddClass( "dock-eyedropper" );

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
		System.Action clear = () => { _paint.ClearPart(); };
		_clear = actions.AddChild( new PicassoIconButton( "clear", "Clear part", "", clear ) );
		System.Action code = () => Game.ActiveScene.GetSystem<PicassoAppearanceCodeSystem>().Open( "paint" );
		actions.AddChild( new PicassoIconButton( "code", "Edit your paint as code", "", code ) );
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
		_paint.Brush.Tool = _paint.Tools.Find( name );
		ShowBrush();
	}

	// The picked tool, the colour swatch and its hex
	void ShowBrush()
	{
		var brush = _paint.Brush;
		for ( int i = 0; i < _toolButtons.Count; i++ ) _toolButtons[i].Active = _toolNames[i] == brush.Tool.Name;

		var colour = brush.Colour();
		_colourSwatch.Style.BackgroundColor = colour;
		_colourHex.Text = PicassoColours.Hex( colour );
	}

	// A fine ring on the skin where the mouse is, as wide as a dab, in the brush's colour (white for the eraser)
	void Ring( PicassoPaintHit hit )
	{
		var camera = _scene.Camera;
		if ( hit is null || hit.Layer == "" || !camera.IsValid() )
		{
			_ring.Hide();
			return;
		}

		var normal = hit.Normal;
		var centre = hit.Position + normal * RingLift;
		var colour = _paint.Brush.Tool.Erases ? Color.White : _paint.Brush.Colour();
		_ring.Begin();
		_ring.Ring( centre, normal, _paint.Brush.Radius(), colour, (centre - camera.WorldPosition).Length * RingWidth, RingSegments );
		_ring.End();
	}
}
