/// <summary>
/// "Draw your eye": a window over the menu (the code windows' place, <see cref="PicassoCodeWindowPanel"/>) with a big
/// round iris to draw on (<see cref="PicassoEyeDrawCanvas"/>) and its tools beside it: pen, eraser, line, circle, fill,
/// select and stamp, the pen's size and colour, the iris and pupil, the symmetry new marks get (1 to 12 copies,
/// mirrored or not), the selection's actions (copy, paste, duplicate, flip, take the symmetry, delete, save as a shape)
/// and the shapes to stamp (built-in, and yours: <see cref="PicassoEyeShapeLibrary"/>); copy as code is the window's
/// side tool, outside it. Your eyes show the drawing as you go: exact code when the drawing can be written exactly
/// (<see cref="PicassoEyeDrawCode.Exact"/>), else traced from its picture once you pause (<see cref="PicassoEyeTracer"/>,
/// a little each frame). Done puts it on with Undo and opens your look as code. Leaving keeps the drawing for next
/// time. Undo/redo: Ctrl+Z, Ctrl+Y.
/// </summary>
public sealed class PicassoEyeDrawPad : PicassoCodeWindowPanel
{
	const string StyleSheetPath = "/Code/Features/Customize/PicassoEyeDraw.scss";
	const string WindowPath = "picasso/eye-draw-window.json";
	// Seconds after the last change before your eyes show exact code, and before a drawing that needs tracing is traced
	const float PreviewSeconds = 0.35f;
	const float TraceSeconds = 0.8f;
	// Work a frame: the picture painted for the tracer (pixels) and the tracer's units (EyeTrace's measured budget)
	const int PaintPerFrame = 60000;
	const int TracePerFrame = 12000;
	const int TileSide = 64;
	const string ToolKey = "eyes.draw.tool";
	const string SizeKey = "eyes.draw.size";
	const string ColourKey = "eyes.draw.colour";
	const string FilledKey = "eyes.draw.filled";

	Scene _scene;
	PicassoLookSystem _looks;
	PicassoEyeShapeLibrary _library;
	PicassoEyeDrawing _drawing;
	PicassoWindow _window;
	PicassoEyeDrawCanvas _canvas;
	List<string> _toolNames = new List<string> { "pen", "eraser", "line", "circle", "fill", "select", "stamp" };
	List<PicassoIconButton> _toolButtons = new List<PicassoIconButton>();
	List<string> _palette = new List<string> { "#000000", "#ffffff", "#d40c0c", "#7a0a0a", "#ff8a00", "#ffd400", "#3bd05a", "#19a7e6", "#8a3fd1", "#808080" };
	PicassoSlider _size;
	PicassoToggle _filled;
	PicassoColourSwatch _colour;
	PicassoColourSwatch _iris;
	PicassoColourSwatch _pupilColour;
	PicassoDropdown _pupil;
	PicassoSlider _pupilSize;
	PicassoSlider _symmetry;
	PicassoToggle _mirrored;
	List<PicassoIconButton> _selectionButtons = new List<PicassoIconButton>();
	PicassoIconButton _paste;
	PicassoIconButton _undo;
	PicassoIconButton _redo;
	Sandbox.UI.TextEntry _name;
	PicassoButton _save;
	Sandbox.UI.Panel _tiles;
	Sandbox.UI.Label _status;
	PicassoButton _done;

	// Shape tiles: their marks, whether built in, their pictures (made a tile a frame) and textures
	int _tilesFor = -1;
	List<string> _tileMarks = new List<string>();
	List<bool> _tileBuiltin = new List<bool>();
	List<Sandbox.UI.Panel> _tilePictures = new List<Sandbox.UI.Panel>();
	List<Texture> _tileTextures = new List<Texture>();
	int _nextTile;

	// Preview and tracing: the revision seen and when it changed, the exact code worked out for it, what your eyes show,
	// the trace under way (its revision, picture and tracer) and the last traced code with its revision
	int _seen = -1;
	float _changedAt;
	int _exactFor = -1;
	string _exact = "";
	int _previewed = -1;
	bool _tried;
	int _job = -1;
	PicassoEyeDrawRaster _picture = new PicassoEyeDrawRaster( 256 );
	PicassoEyeTracer _tracer;
	string _traced = "";
	int _tracedFor = -1;
	bool _finishing;
	bool _closed;
	int _picksSeen = -1;

	/// <summary>The drawing (probes draw into it).</summary>
	public PicassoEyeDrawing Drawing => _drawing;
	public PicassoEyeDrawCanvas Canvas => _canvas;
	public PicassoEyeShapeLibrary Library => _library;
	/// <summary>The code Done put on ("" before).</summary>
	public string Code { get; private set; } = "";
	/// <summary>Whether Done is waiting for the trace.</summary>
	public bool Finishing => _finishing;
	public string Status => _status.Text;
	/// <summary>The name Save shape keeps the selection under (its field's text).</summary>
	public string ShapeName
	{
		get => _name.Text;
		set => _name.Text = value;
	}

	/// <summary>Opens the pad over the menu (opening the menu when it is closed).</summary>
	public static void Open( Scene scene )
	{
		var menu = scene.GetSystem<PicassoMenuSystem>().OpenMenu();
		if ( menu is null ) return;
		System.Func<PicassoCodeWindowPanel> make = () => new PicassoEyeDrawPad( scene );
		menu.OpenCodePanel( make );
	}

	public PicassoEyeDrawPad( Scene scene )
	{
		_scene = scene;
		_looks = scene.GetSystem<PicassoLookSystem>();
		_library = PicassoEyeShapeStore.Load();
		_drawing = new PicassoEyeDrawing();
		if ( _library.Draft == "" || !_drawing.Read( _library.Draft ) )
		{
			var eyes = _looks.Look.Eyes;
			var own = eyes is null ? "" : eyes.Colour ?? "";
			if ( !(PicassoEyes.Rgb( own ) is null) ) _drawing.Iris = own.ToLowerInvariant();
		}
		StyleSheet.Load( StyleSheetPath );
		AddClass( "picasso-eye-draw" );

		_window = AddChild( new PicassoWindow( "Draw your eye", WindowPath, 760f, 580f, 880f, 660f, true ) );
		System.Action close = GoBack;
		_window.AddClose( close );
		System.Action undo = Undo;
		_undo = _window.Tools.AddChild( new PicassoIconButton( "undo", "Undo", "Ctrl+Z", undo ) );
		System.Action redo = Redo;
		_redo = _window.Tools.AddChild( new PicassoIconButton( "redo", "Redo", "Ctrl+Y", redo ) );
		// Outside the window, its helper: the selection or the whole drawing as code
		System.Action asCode = CopyAsCode;
		PicassoSideTools.On( _window ).Add( "code", "Copy as code: the selection, or the whole drawing, as Look.EyePath lines", "", asCode );

		var body = _window.Body.AddChild<Sandbox.UI.Panel>( "ed-body" );
		_canvas = body.AddChild( new PicassoEyeDrawCanvas( this, _drawing ) );
		var side = body.AddChild<Sandbox.UI.Panel>( "ed-side picasso-scroll" );
		BuildTools( side );
		BuildEye( side );
		BuildSymmetry( side );
		BuildSelection( side );
		var shapes = side.AddChild( new PicassoPropertySection( "Shapes", true ) );
		_tiles = shapes.Content.AddChild<Sandbox.UI.Panel>( "ed-tiles" );

		_status = PicassoText.Clip( _window.Footer.AddChild( new Sandbox.UI.Label( "" ) ) );
		_status.AddClass( "ed-status" );
		System.Action clear = ClearAll;
		_window.Footer.AddChild( new PicassoButton( "Clear", "ghost", clear ) );
		System.Action done = Done;
		_done = _window.Footer.AddChild( new PicassoButton( "Done", "primary", done ) );

		SetTool( PicassoUiMemory.Get( ToolKey, "pen" ) );
		ShowSettings();
	}

	void BuildTools( Sandbox.UI.Panel side )
	{
		var section = side.AddChild( new PicassoPropertySection( "Tools", true ) );
		var row = section.Content.AddChild<Sandbox.UI.Panel>( "ed-icons" );
		var icons = new List<string> { "paint-pencil", "eraser", "paint-line", "paint-ellipse", "fill", "select", "shapes" };
		var names = new List<string> { "Pen", "Eraser", "Line", "Circle", "Fill", "Select", "Stamp" };
		var keys = new List<string> { "P", "E", "L", "C", "F", "S", "" };
		for ( int i = 0; i < _toolNames.Count; i++ )
		{
			var tool = _toolNames[i];
			System.Action pick = () => SetTool( tool );
			_toolButtons.Add( row.AddChild( new PicassoIconButton( icons[i], names[i], keys[i], pick ) ) );
		}

		var size = section.Add( new PicassoPropertyRow( "Size", "eye-draw" ) );
		size.SetTip( "The pen's width, in hundredths of the iris's radius" );
		_size = size.AddSlider();
		_size.Min = 0.005f;
		_size.Max = 0.3f;
		_size.Default = 0.04f;
		_size.DisplayScale = 100f;
		_size.Decimals = 1;
		System.Action<float> setSize = value =>
		{
			_canvas.PenWidth = value;
			PicassoUiMemory.SetNumber( SizeKey, (int)MathF.Round( value * 1000f ) );
		};
		_size.Changed = setSize;
		_size.Set( PicassoUiMemory.GetNumber( SizeKey, 40 ) / 1000f, true );

		var colour = section.Add( new PicassoPropertyRow( "Colour", "eye-draw" ) );
		colour.SetTip( "What the pen, line, circle, fill and the built-in shapes draw in" );
		var swatches = colour.AddControl( new Sandbox.UI.Panel() );
		swatches.AddClass( "ed-swatches" );
		foreach ( var hex in _palette )
		{
			var circle = swatches.AddChild<Sandbox.UI.Panel>( "ed-swatch" );
			circle.Style.BackgroundColor = PicassoColours.Parse( hex ) ?? Color.Black;
			var value = hex;
			System.Action use = () => SetColour( value );
			circle.AddEventListener( "onclick", use );
		}
		_colour = swatches.AddChild( new PicassoColourSwatch() );
		System.Action any = () => PickColour( _colour, _canvas.Colour, "pen" );
		_colour.Clicked = any;
		SetColour( PicassoUiMemory.Get( ColourKey, "#000000" ) );

		var filled = section.Add( new PicassoPropertyRow( "Filled circles", "eye-draw" ) );
		filled.SetTip( "Off: circles are a line of the pen's size" );
		_filled = filled.AddToggle();
		System.Action<bool> setFilled = on =>
		{
			_canvas.FilledCircles = on;
			PicassoUiMemory.SetFlag( FilledKey, on );
		};
		_filled.Changed = setFilled;
		_filled.Set( PicassoUiMemory.GetFlag( FilledKey, true ), true );
	}

	void BuildEye( Sandbox.UI.Panel side )
	{
		var section = side.AddChild( new PicassoPropertySection( "Eye", true ) );
		var iris = section.Add( new PicassoPropertyRow( "Iris", "eye-draw" ) );
		iris.SetTip( "The colour behind your drawing" );
		_iris = new PicassoColourSwatch();
		iris.AddControl( _iris );
		System.Action pickIris = () => PickColour( _iris, _drawing.Iris, "iris" );
		_iris.Clicked = pickIris;

		var pupil = section.Add( new PicassoPropertyRow( "Pupil", "eye-draw" ) );
		_pupil = pupil.AddDropdown();
		var shapes = new List<string> { "round", "slit", "bar", "cross", "star", "ring", "none" };
		var labels = new List<string> { "Round", "Slit", "Bar", "Cross", "Star", "Ring", "None" };
		for ( int i = 0; i < shapes.Count; i++ ) _pupil.Add( shapes[i], labels[i] );
		_pupil.Default = "round";
		System.Action<string> setPupil = value =>
		{
			_drawing.Remember();
			_drawing.Pupil = value;
			_drawing.Changed();
		};
		_pupil.Changed = setPupil;

		var size = section.Add( new PicassoPropertyRow( "Pupil size", "eye-draw" ) );
		_pupilSize = size.AddSlider();
		_pupilSize.Min = 0.2f;
		_pupilSize.Max = 3f;
		_pupilSize.Default = 1f;
		System.Action<float> setPupilSize = value =>
		{
			_drawing.Gesture( "pupil size" );
			_drawing.PupilSize = value;
			_drawing.Changed();
		};
		_pupilSize.Changed = setPupilSize;

		var pupilColour = section.Add( new PicassoPropertyRow( "Pupil colour", "eye-draw" ) );
		_pupilColour = new PicassoColourSwatch();
		pupilColour.AddControl( _pupilColour );
		System.Action pickPupil = () => PickColour( _pupilColour, _drawing.PupilColour, "pupil" );
		_pupilColour.Clicked = pickPupil;
	}

	void BuildSymmetry( Sandbox.UI.Panel side )
	{
		var section = side.AddChild( new PicassoPropertySection( "Symmetry", true ) );
		var copies = section.Add( new PicassoPropertyRow( "Copies", "eye-draw" ) );
		copies.SetTip( "New marks are drawn this many times round the centre: one stroke draws them all" );
		_symmetry = copies.AddSlider();
		_symmetry.Min = 1f;
		_symmetry.Max = 12f;
		_symmetry.Step = 1f;
		_symmetry.Default = 1f;
		_symmetry.Decimals = 0;
		System.Action<float> setCopies = value =>
		{
			_drawing.Gesture( "symmetry" );
			_drawing.Symmetry = Math.Clamp( (int)MathF.Round( value ), 1, 12 );
		};
		_symmetry.Changed = setCopies;
		var mirrored = section.Add( new PicassoPropertyRow( "Mirrored", "eye-draw" ) );
		mirrored.SetTip( "Each copy is mirrored too, left to right" );
		_mirrored = mirrored.AddToggle();
		System.Action<bool> setMirrored = on =>
		{
			_drawing.Remember();
			_drawing.Mirrored = on;
		};
		_mirrored.Changed = setMirrored;
	}

	void BuildSelection( Sandbox.UI.Panel side )
	{
		var section = side.AddChild( new PicassoPropertySection( "Selection", true ) );
		var row = section.Content.AddChild<Sandbox.UI.Panel>( "ed-icons" );
		System.Action copy = () => Key( "ctrl+c" );
		_selectionButtons.Add( row.AddChild( new PicassoIconButton( "copy", "Copy", "Ctrl+C", copy ) ) );
		System.Action paste = () => Key( "ctrl+v" );
		_paste = row.AddChild( new PicassoIconButton( "paste", "Paste", "Ctrl+V", paste ) );
		System.Action duplicate = () => Key( "ctrl+d" );
		_selectionButtons.Add( row.AddChild( new PicassoIconButton( "duplicate", "Duplicate", "Ctrl+D", duplicate ) ) );
		System.Action flip = Flip;
		_selectionButtons.Add( row.AddChild( new PicassoIconButton( "mirror", "Flip", "", flip ) ) );
		System.Action snap = Snap;
		_selectionButtons.Add( row.AddChild( new PicassoIconButton( "grid", "Take the symmetry", "", snap ) ) );
		System.Action delete = () => Key( "delete" );
		_selectionButtons.Add( row.AddChild( new PicassoIconButton( "delete", "Delete", "Delete", delete ) ) );

		var keep = section.Content.AddChild<Sandbox.UI.Panel>( "ed-keep" );
		_name = keep.AddChild( new Sandbox.UI.TextEntry() );
		_name.AddClass( "picasso-field" );
		_name.Placeholder = "Shape name";
		_name.MaxLength = PicassoEyeShapeLibrary.MostName;
		System.Action save = SaveShape;
		_save = keep.AddChild( new PicassoButton( "Save shape", "secondary", save ) );
	}

	// Tools

	void SetTool( string tool )
	{
		var index = _toolNames.IndexOf( tool );
		if ( index < 0 ) index = 0;
		_canvas.Tool = _toolNames[index];
		if ( _canvas.Tool == "stamp" && _canvas.StampMarks == "" ) Arm( 0 );
		for ( int i = 0; i < _toolButtons.Count; i++ ) _toolButtons[i].Active = i == index;
		_canvas.SetClass( "selecting", _canvas.Tool == "select" );
		PicassoUiMemory.Set( ToolKey, _canvas.Tool );
		ShowHint();
	}

	void SetColour( string hex )
	{
		var colour = PicassoColours.Parse( hex );
		var clean = colour.HasValue ? PicassoColours.Hex( colour.Value ).ToLowerInvariant() : "#000000";
		if ( clean.Length != 7 ) clean = "#000000";
		_canvas.Colour = clean;
		_colour.Show( clean );
		PicassoUiMemory.Set( ColourKey, clean );
	}

	// The colour picker by a swatch: what it shows applies at once (one undo step), Escape gives back what you had
	void PickColour( PicassoColourSwatch swatch, string start, string what )
	{
		System.Action<string> preview = hex =>
		{
			var colour = PicassoColours.Parse( hex );
			if ( !colour.HasValue ) return;
			var clean = PicassoColours.Hex( colour.Value ).ToLowerInvariant();
			if ( clean.Length != 7 ) return;
			if ( what == "pen" )
			{
				SetColour( clean );
				return;
			}
			_drawing.Gesture( what );
			if ( what == "iris" ) _drawing.Iris = clean;
			else _drawing.PupilColour = clean;
			_drawing.Changed();
		};
		PicassoColourPanel.OpenBelow( swatch, start, preview, preview );
	}

	// The controls show the drawing's settings (after an undo, a redo, a fresh start)
	void ShowSettings()
	{
		_iris.Show( _drawing.Iris );
		_pupilColour.Show( _drawing.PupilColour );
		_pupil.Set( _drawing.Pupil, false );
		_pupilSize.Set( _drawing.PupilSize, false );
		_symmetry.Set( _drawing.Symmetry, false );
		_mirrored.Set( _drawing.Mirrored, false );
	}

	void ShowHint()
	{
		if ( _finishing || _closed ) return;
		var tool = _canvas.Tool;
		var words = tool == "select" ? "Click a mark or draw round some. Drag to move; the round handle turns, the corner scales"
			: tool == "stamp" ? "Click to stamp the shape picked under Shapes"
			: tool == "fill" ? "Click a colour to flood it"
			: tool == "eraser" ? "Paints the iris back"
			: "Every copy follows your stroke";
		_status.Text = words;
		_status.SetClass( "error", false );
	}

	/// <summary>The canvas did something: the buttons follow.</summary>
	public void Edited()
	{
		ShowButtons();
	}

	void ShowButtons()
	{
		var picked = _drawing.HasSelection;
		foreach ( var button in _selectionButtons ) button.SetEnabled( picked, "Select something first" );
		_save.SetEnabled( picked, "Select something first" );
		_paste.SetEnabled( _library.Clipboard != "", "Copy something first" );
		_undo.SetEnabled( _drawing.CanUndo, "Nothing to undo" );
		_redo.SetEnabled( _drawing.CanRedo, "Nothing to redo" );
	}

	/// <summary>A key typed on the canvas ("ctrl+z", "delete", "p"); true when it did something.</summary>
	public bool Key( string name )
	{
		if ( name == "ctrl+z" ) Undo();
		else if ( name == "ctrl+y" || name == "ctrl+shift+z" ) Redo();
		else if ( name == "ctrl+c" ) Copy();
		else if ( name == "ctrl+v" ) Paste();
		else if ( name == "ctrl+d" ) Duplicate();
		else if ( name == "delete" || name == "backspace" ) DeleteSelection();
		else if ( name == "p" ) SetTool( "pen" );
		else if ( name == "e" ) SetTool( "eraser" );
		else if ( name == "l" ) SetTool( "line" );
		else if ( name == "c" ) SetTool( "circle" );
		else if ( name == "f" ) SetTool( "fill" );
		else if ( name == "s" ) SetTool( "select" );
		else return false;
		ShowButtons();
		return true;
	}

	void Undo()
	{
		if ( _drawing.Undo() ) ShowSettings();
		ShowButtons();
	}

	void Redo()
	{
		if ( _drawing.Redo() ) ShowSettings();
		ShowButtons();
	}

	/// <summary>The selection onto the pad's clipboard (kept with your shapes, so it lasts).</summary>
	public void Copy()
	{
		if ( !_drawing.HasSelection ) return;
		_library.Clipboard = _drawing.SelectionText();
		PicassoEyeShapeStore.Save( _library );
		PicassoToasts.Show( this, "Copied", "info", "", null );
	}

	/// <summary>The clipboard's marks beside where they were, selected (a select tool to move them).</summary>
	public void Paste()
	{
		if ( _library.Clipboard == "" ) return;
		if ( _drawing.Paste( _library.Clipboard, 0.05f, -0.05f, false, "" ) > 0 ) SetTool( "select" );
	}

	public void Duplicate()
	{
		if ( _drawing.Duplicate() > 0 ) SetTool( "select" );
	}

	void DeleteSelection()
	{
		if ( !_drawing.HasSelection ) return;
		_drawing.DeleteSelection();
		UndoToast( "Deleted" );
	}

	void ClearAll()
	{
		if ( _drawing.Marks.Count == 0 ) return;
		_drawing.Clear();
		UndoToast( "Cleared" );
	}

	// A toast whose Undo undoes the change just made, while nothing else has changed since
	void UndoToast( string text )
	{
		var revision = _drawing.Revision;
		System.Action undo = () =>
		{
			if ( _drawing.Revision != revision ) return;
			Undo();
		};
		PicassoToasts.Show( this, text, "info", "Undo", undo );
	}

	/// <summary>Flips the selection left to right round its middle.</summary>
	public void Flip()
	{
		var box = new float[4];
		if ( !_drawing.SelectionBox( box ) ) return;
		_drawing.Remember();
		_drawing.TransformSelection( (box[0] + box[2]) * 0.5f, (box[1] + box[3]) * 0.5f, 0f, 1f, true );
	}

	/// <summary>Turns the selection round its middle by <paramref name="degrees"/> (probes; the canvas's handle does it by hand).</summary>
	public void Turn( float degrees )
	{
		var box = new float[4];
		if ( !_drawing.SelectionBox( box ) ) return;
		_drawing.Remember();
		_drawing.TransformSelection( (box[0] + box[2]) * 0.5f, (box[1] + box[3]) * 0.5f, degrees, 1f, false );
	}

	void Snap()
	{
		_drawing.SnapSelection();
		ShowButtons();
	}

	/// <summary>Keeps the selection as a shape under the name typed (or "Shape N"), with Undo.</summary>
	public void SaveShape()
	{
		var marks = _drawing.SelectionShape();
		if ( marks == "" ) return;
		var entry = _library.Add( _name.Text, marks );
		if ( entry is null )
		{
			PicassoToasts.Show( this, $"You have {PicassoEyeShapeLibrary.Most} shapes: remove one first", "error", "", null );
			return;
		}
		PicassoEyeShapeStore.Save( _library );
		_name.Text = "";
		var name = entry.Name;
		System.Action undo = () =>
		{
			_library.Remove( name );
			PicassoEyeShapeStore.Save( _library );
		};
		PicassoToasts.Show( this, "Saved as " + name, "info", "Undo", undo );
	}

	void RemoveShape( string name )
	{
		var entry = _library.Find( name );
		if ( entry is null ) return;
		var at = _library.Remove( name );
		PicassoEyeShapeStore.Save( _library );
		System.Action undo = () =>
		{
			_library.Insert( at, entry );
			PicassoEyeShapeStore.Save( _library );
		};
		PicassoToasts.Show( this, "Removed " + name, "info", "Undo", undo );
	}

	// Scripts can't reach the clipboard: the code shows selected in a field, for Ctrl+C
	void CopyAsCode()
	{
		var which = new List<int>();
		for ( int i = 0; i < _drawing.Marks.Count; i++ )
			if ( !_drawing.HasSelection || _drawing.Selected.Contains( i ) ) which.Add( i );
		var code = PicassoEyeDrawCode.Paths( _drawing, which, false );
		if ( code == "" )
		{
			PicassoToasts.Show( this, "Nothing to write: fills and the eraser have no outline", "error", "", null );
			return;
		}
		var modal = PicassoModal.Open( this, "m", "Copy as code", _drawing.HasSelection ? "The selection" : "The whole drawing" );
		modal.AddClass( "ed-code" );
		var field = modal.Body.AddChild( new Sandbox.UI.TextEntry() );
		field.AddClass( "picasso-field" );
		field.AddClass( "ed-code-text" );
		field.Multiline = true;
		field.Text = code;
		modal.Body.AddChild( new Sandbox.UI.Label( "Press Ctrl+C to copy" ) ).AddClass( "picasso-hint" );
		System.Action close = modal.Close;
		modal.AddAction( "Close", "primary", close );
		field.Focus();
		var label = field.Children.OfType<Sandbox.UI.Label>().FirstOrDefault();
		if ( !(label is null) ) label.SetSelection( 0, code.Length );
	}

	// Shapes

	void BuildTiles()
	{
		_tilesFor = _library.Changes();
		_tiles.DeleteChildren( true );
		foreach ( var texture in _tileTextures ) texture.Dispose();
		_tileTextures.Clear();
		_tileMarks.Clear();
		_tileBuiltin.Clear();
		_tilePictures.Clear();
		for ( int i = 0; i < PicassoEyeShapeLibrary.BuiltinCount(); i++ ) Tile( PicassoEyeShapeLibrary.BuiltinName( i ), PicassoEyeShapeLibrary.BuiltinMarks( i ), true );
		foreach ( var entry in _library.Shapes ) Tile( entry.Name, entry.Marks, false );
		_nextTile = 0;
		if ( _canvas.Tool == "stamp" && _canvas.StampMarks == "" ) Arm( 0 );
	}

	void Tile( string name, string marks, bool builtin )
	{
		var index = _tileMarks.Count;
		var tile = _tiles.AddChild<Sandbox.UI.Panel>( "ed-tile" );
		var picture = tile.AddChild<Sandbox.UI.Panel>( builtin ? "ed-tile-picture builtin" : "ed-tile-picture" );
		tile.Tooltip = builtin ? name : name + ". Right-click to remove";
		tile.TooltipClass = "picasso-tooltip";
		System.Action pick = () => Arm( index );
		tile.AddEventListener( "onclick", pick );
		if ( !builtin )
		{
			System.Action remove = () => RemoveShape( name );
			tile.AddEventListener( "onrightclick", remove );
		}
		_tileMarks.Add( marks );
		_tileBuiltin.Add( builtin );
		_tilePictures.Add( picture );
	}

	// Picks shape tile index for the stamp tool
	void Arm( int index )
	{
		if ( index < 0 || index >= _tileMarks.Count ) return;
		_canvas.StampMarks = _tileMarks[index];
		_canvas.StampOwnColours = !_tileBuiltin[index];
		for ( int i = 0; i < _tilePictures.Count; i++ ) _tilePictures[i].Parent.SetClass( "armed", i == index );
		if ( _canvas.Tool != "stamp" ) SetTool( "stamp" );
	}

	// One tile's picture: the shape fitted to the tile on a clear ground (built-in ones white, tinted by the theme)
	void PaintTile( int index )
	{
		var shape = new PicassoEyeDrawing();
		if ( shape.Paste( _tileMarks[index], 0f, 0f, false, _tileBuiltin[index] ? "#ffffff" : "" ) == 0 ) return;
		var box = new float[4];
		shape.SelectionBox( box );
		shape.MoveSelection( -(box[0] + box[2]) * 0.5f, -(box[1] + box[3]) * 0.5f );
		var half = MathF.Max( MathF.Max( box[2] - box[0], box[3] - box[1] ) * 0.5f, 0.01f );
		shape.TransformSelection( 0f, 0f, 0f, 0.85f / half, false );
		var raster = new PicassoEyeDrawRaster( TileSide );
		raster.Begin( shape, false, true );
		raster.Work( int.MaxValue );
		var texture = Texture.Create( TileSide, TileSide ).WithData( raster.Rgba ).Finish();
		_tileTextures.Add( texture );
		_tilePictures[index].Style.SetBackgroundImage( texture );
	}

	// Preview, tracing and Done

	public override void Tick()
	{
		base.Tick();
		if ( _closed ) return;
		if ( _library.Changes() != _tilesFor ) BuildTiles();
		else if ( _nextTile < _tileMarks.Count ) PaintTile( _nextTile++ );

		var revision = _drawing.Revision;
		if ( revision != _seen )
		{
			_seen = revision;
			_changedAt = RealTime.Now;
			ShowSettings();
			ShowButtons();
		}
		if ( _drawing.Picks != _picksSeen )
		{
			_picksSeen = _drawing.Picks;
			ShowButtons();
		}
		StepTrace();
		if ( _canvas.Dragging || _closed ) return;
		var quiet = RealTime.Now - _changedAt;
		if ( _previewed == revision || quiet < PreviewSeconds ) return;
		if ( _exactFor != revision )
		{
			_exactFor = revision;
			_exact = PicassoEyeDrawCode.Exact( _drawing );
		}
		if ( _exact != "" )
		{
			Preview( _exact );
			_previewed = revision;
			if ( _finishing ) Finish( _exact );
		}
		else if ( _tracedFor == revision )
		{
			Preview( _traced );
			_previewed = revision;
		}
		else if ( _job != revision && (quiet >= TraceSeconds || _finishing) ) BeginTrace( revision );
	}

	void Preview( string code )
	{
		var eyes = PicassoEyeDesigns.FromCode( code );
		if ( eyes is null ) return;
		_tried = true;
		_looks.TryOnEyes( eyes );
	}

	// Paints the drawing for the tracer (no pupil: the pad's own goes back in), then traces it
	void BeginTrace( int revision )
	{
		_job = revision;
		_tracer = null;
		_picture.Begin( _drawing, false, false );
	}

	void StepTrace()
	{
		if ( _job < 0 ) return;
		if ( _job != _drawing.Revision )
		{
			// Drawn on since: start again once it settles
			_job = -1;
			_tracer = null;
			ShowProgress();
			return;
		}
		if ( _picture.Busy )
		{
			_picture.Work( PaintPerFrame );
			ShowProgress();
			return;
		}
		if ( _tracer is null )
		{
			_tracer = new PicassoEyeTracer( _picture.Rgba, _picture.Size, _picture.Size );
			_tracer.KnowCircle( _picture.Centre, _picture.Centre, _picture.Radius );
			_tracer.Copies = CommonCopies();
		}
		if ( !_tracer.Step( TracePerFrame ) )
		{
			ShowProgress();
			return;
		}
		var tracer = _tracer;
		_tracer = null;
		_job = -1;
		if ( tracer.Mistake != "" )
		{
			_finishing = false;
			// Not traced again until the drawing changes
			_previewed = _drawing.Revision;
			_status.Text = tracer.Mistake;
			_status.SetClass( "error", true );
			_done.SetEnabled( true, "" );
			return;
		}
		_traced = PicassoEyeDrawCode.Compose( _drawing, tracer.Code );
		_tracedFor = _drawing.Revision;
		Preview( _traced );
		_previewed = _tracedFor;
		if ( _finishing ) Finish( _traced );
		else ShowHint();
	}

	// Every mark's copies when they all share one count (the tracer then forces it), else 0 (found per colour)
	int CommonCopies()
	{
		var copies = 0;
		foreach ( var mark in _drawing.Marks )
		{
			if ( mark.Erase ) continue;
			if ( copies == 0 ) copies = mark.Copies;
			else if ( copies != mark.Copies ) return 0;
		}
		return copies;
	}

	void ShowProgress()
	{
		if ( !_finishing && _job < 0 )
		{
			ShowHint();
			return;
		}
		var amount = _job < 0 ? 0f : _tracer is null ? 0f : _tracer.Progress;
		_status.Text = (_finishing ? "Tracing your drawing " : "Tracing for the preview ") + (int)(amount * 100f) + "%";
		_status.SetClass( "error", false );
	}

	/// <summary>
	/// Done: your eyes become the drawing (exact code, or once its trace is in) with Undo, it is kept for next time, and
	/// your look opens as code.
	/// </summary>
	public void Done()
	{
		if ( _closed ) return;
		var revision = _drawing.Revision;
		if ( _exactFor != revision )
		{
			_exactFor = revision;
			_exact = PicassoEyeDrawCode.Exact( _drawing );
		}
		if ( _exact != "" )
		{
			Finish( _exact );
			return;
		}
		if ( _tracedFor == revision )
		{
			Finish( _traced );
			return;
		}
		_finishing = true;
		_done.SetEnabled( false, "Tracing your drawing" );
		if ( _job != revision ) BeginTrace( revision );
		ShowProgress();
	}

	void Finish( string code )
	{
		_finishing = false;
		_done.SetEnabled( true, "" );
		var eyes = PicassoEyeDesigns.FromCode( code );
		if ( eyes is null )
		{
			_status.Text = "The drawing did not read as eye code: " + PicassoEyeDesigns.Mistake( code );
			_status.SetClass( "error", true );
			return;
		}
		Code = code;
		var look = _looks.Look;
		var before = look.Eyes is null ? "" : Json.Serialize( look.Eyes );
		_looks.WearEyes( eyes );
		_tried = false;
		var looks = _looks;
		System.Action undo = () =>
		{
			var now = looks.Look;
			if ( before == "" ) now.Eyes = null;
			else now.EyesOrNew().CopyFrom( PicassoEyesJson.Read( before ) ?? new PicassoEyes() );
			looks.Save();
		};
		PicassoToasts.Show( this, "Eyes: your drawing", "info", "Undo", undo );
		GoBack();
		_scene.GetSystem<PicassoAppearanceCodeSystem>().Open( "look" );
	}

	// Leaving

	public override bool Hovered => _window.HasHovered;

	public override Sandbox.UI.Panel MouseOwner => _window;

	public override float CharacterShift( float from, float width ) => _window.CharacterShift( from, width );

	/// <summary>Escape: lets go of the selection, else closes. Always true.</summary>
	public override bool Back()
	{
		if ( _drawing.HasSelection )
		{
			_drawing.Deselect();
			return true;
		}
		GoBack();
		return true;
	}

	/// <summary>Closes: your eyes as they were (unless Done put the drawing on), the drawing kept for next time.</summary>
	public override void GoBack()
	{
		if ( _closed ) return;
		Leave();
		Delete( true );
		var finished = Finished;
		if ( !(finished is null) ) finished();
	}

	void Leave()
	{
		_closed = true;
		if ( _tried ) _looks.TryOnEyes( null );
		_tried = false;
		_library.Draft = _drawing.Text();
		PicassoEyeShapeStore.Save( _library );
		foreach ( var texture in _tileTextures ) texture.Dispose();
		_tileTextures.Clear();
	}

	public override void OnDeleted()
	{
		base.OnDeleted();
		if ( !_closed ) Leave();
	}
}
