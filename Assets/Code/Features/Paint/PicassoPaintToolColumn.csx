/// <summary>
/// The Paint workspace's tool column (its left dock), as in MS Paint or Krita: icon buttons two to a row in groups
/// split by hairlines (Select and Stickers; the brushes and the eraser; fill and the eyedropper; the shapes), the
/// picked one full white with its line, then the colour well: the colour over the second colour (a click on either opens
/// the picker), swap (X) and back to black and white (D). Tools are named by id: a tool's name, "select", "stickers",
/// "eyedropper" (an action, never picked) or "shape:&lt;kind&gt;" (see <see cref="PicassoPaintShapes"/>). Each one's
/// icon, name and key come from the static helpers, which the page's keys use too.
/// </summary>
public sealed class PicassoPaintToolColumn : Sandbox.UI.Panel
{
	public const string Select = "select";
	public const string Stickers = "stickers";
	public const string Eyedropper = "eyedropper";
	public const string ShapePrefix = "shape:";

	List<PicassoIconButton> _buttons = new List<PicassoIconButton>();
	List<string> _ids = new List<string>();
	Sandbox.UI.Panel _first;
	Sandbox.UI.Panel _second;

	/// <summary>Told the id of a tool clicked.</summary>
	public System.Action<string> Picked { get; set; }

	/// <summary>Told a click on the colour (false) or the second colour (true): the picker opens for it.</summary>
	public System.Action<bool> EditColour { get; set; }

	/// <summary>Told the swap and default buttons.</summary>
	public System.Action Swap { get; set; }
	public System.Action Defaults { get; set; }

	/// <summary>The colour well (the colour picker opens beside it).</summary>
	public Sandbox.UI.Panel Well { get; private set; }

	public PicassoPaintToolColumn()
	{
		AddClass( "paint-tools" );
		Group( new List<string> { Select, Stickers } );
		Group( new List<string> { "pencil", "brush", "calligraphy", "airbrush", "spray", "marker", "crayon", "watercolour", "glow", "eraser" } );
		Group( new List<string> { "fill", Eyedropper } );
		var shapes = new List<string>();
		foreach ( var kind in PicassoPaintShapes.Kinds() ) shapes.Add( ShapePrefix + kind );
		Group( shapes );

		Well = AddChild<Sandbox.UI.Panel>( "paint-well" );
		_second = Well.AddChild<Sandbox.UI.Panel>( "well-second" );
		_second.Tooltip = "Second colour: a shape's fill when drawn with both";
		_second.TooltipClass = "picasso-tooltip";
		System.Action editSecond = () => { var edit = EditColour; if ( edit is not null ) edit( true ); };
		_second.AddEventListener( "onclick", editSecond );
		_first = Well.AddChild<Sandbox.UI.Panel>( "well-first" );
		_first.Tooltip = "Colour: click to pick one";
		_first.TooltipClass = "picasso-tooltip";
		System.Action editFirst = () => { var edit = EditColour; if ( edit is not null ) edit( false ); };
		_first.AddEventListener( "onclick", editFirst );
		var actions = AddChild<Sandbox.UI.Panel>( "well-actions" );
		System.Action swap = () => { var act = Swap; if ( act is not null ) act(); };
		actions.AddChild( new PicassoIconButton( "paint-swap", "Swap colours", "X", swap ) );
		System.Action defaults = () => { var act = Defaults; if ( act is not null ) act(); };
		actions.AddChild( new PicassoIconButton( "reset", "Black and white", "D", defaults ) );
	}

	void Group( List<string> ids )
	{
		if ( _ids.Count > 0 ) AddChild<Sandbox.UI.Panel>( "tools-divider" );
		var grid = AddChild<Sandbox.UI.Panel>( "tools-grid" );
		foreach ( var id in ids )
		{
			string picked = id;
			System.Action pick = () => { var act = Picked; if ( act is not null ) act( picked ); };
			var button = grid.AddChild( new PicassoIconButton( IconOf( id ), TitleOf( id ), KeyOf( id ).ToUpperInvariant(), pick ) );
			button.AddClass( "tool" );
			_buttons.Add( button );
			_ids.Add( id );
		}
	}

	/// <summary>Marks the picked tool (full white with its line).</summary>
	public void Show( string picked )
	{
		for ( int i = 0; i < _buttons.Count; i++ ) _buttons[i].Active = _ids[i] == picked;
	}

	/// <summary>Shows the colour and the second colour.</summary>
	public void ShowColours( Color first, Color second )
	{
		_first.Style.BackgroundColor = first;
		_second.Style.BackgroundColor = second;
	}

	/// <summary>Every tool id, in the column's order.</summary>
	public List<string> Ids => _ids;

	/// <summary>A tool's icon (Assets/ui/actions).</summary>
	public static string IconOf( string id )
	{
		switch ( id )
		{
			case "select": return "select";
			case "stickers": return "sticker";
			case "pencil": return "paint-pencil";
			case "calligraphy": return "paint-calligraphy";
			case "crayon": return "paint-crayon";
			case "watercolour": return "paint-watercolour";
			case "eyedropper": return "eyedropper";
		}
		if ( id.StartsWith( ShapePrefix ) ) return "paint-" + id.Substring( ShapePrefix.Length );
		return id;
	}

	/// <summary>A tool's name for players.</summary>
	public static string TitleOf( string id )
	{
		switch ( id )
		{
			case "select": return "Select a stroke to change it";
			case "stickers": return "Stickers: place, move and edit them";
			case "eyedropper": return "Pick a colour from the screen";
		}
		if ( id.StartsWith( ShapePrefix ) ) return PicassoPaintShapes.Title( id.Substring( ShapePrefix.Length ) );
		return new PicassoPaintTools().Find( id ).Title;
	}

	/// <summary>A tool's key, lower case ("" for none).</summary>
	public static string KeyOf( string id )
	{
		switch ( id )
		{
			case "select": return "v";
			case "stickers": return "k";
			case "pencil": return "q";
			case "brush": return "b";
			case "calligraphy": return "c";
			case "airbrush": return "a";
			case "spray": return "s";
			case "marker": return "m";
			case "crayon": return "y";
			case "watercolour": return "w";
			case "glow": return "n";
			case "eraser": return "e";
			case "fill": return "g";
			case "eyedropper": return "i";
			case "shape:line": return "l";
			case "shape:rectangle": return "r";
			case "shape:ellipse": return "o";
		}
		return "";
	}

	/// <summary>The short name the options bar shows ("BRUSH", "RECTANGLE").</summary>
	public static string CaptionOf( string id )
	{
		switch ( id )
		{
			case "select": return "Select";
			case "stickers": return "Stickers";
			case "spray": return "Spray";
			case "fill": return "Fill";
			case "calligraphy": return "Calligraphy";
		}
		return TitleOf( id );
	}
}
