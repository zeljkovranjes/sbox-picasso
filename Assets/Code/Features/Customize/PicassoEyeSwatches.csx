/// <summary>
/// A row of colour circles for one of the eyes' colours (iris, white, glow), then a square for any colour (the colour
/// picker: palette, recent, eyedropper; Escape puts back what you had). The first circle is "own" (the avatar's or the
/// eye's own colour, or none), drawn hollow. The picked circle is ringed. Changes show at once and save once they settle.
/// </summary>
public sealed class PicassoEyeSwatches : Sandbox.UI.Panel
{
	PicassoLookSystem _looks;
	System.Func<string> _get;
	System.Action<string> _set;
	List<Sandbox.UI.Panel> _circles = new List<Sandbox.UI.Panel>();
	List<string> _values = new List<string>();
	PicassoColourSwatch _any;
	string _shown = null;

	/// <param name="own">The first circle's name ("Your avatar's", "The eye's own", "No glow").</param>
	/// <param name="colours">The other circles, "#rrggbb" each.</param>
	/// <param name="names">Their names, for the tooltips.</param>
	/// <param name="get">The colour your look has now ("" for own).</param>
	/// <param name="set">Puts a colour on your look ("" for own).</param>
	public PicassoEyeSwatches( PicassoLookSystem looks, string own, List<string> colours, List<string> names, System.Func<string> get, System.Action<string> set )
	{
		_looks = looks;
		_get = get;
		_set = set;
		AddClass( "picasso-eye-swatches" );

		Circle( "", own ).AddClass( "own" );
		for ( int i = 0; i < colours.Count; i++ ) Circle( colours[i], names[i] ).Style.BackgroundColor = Parse( colours[i] );

		_any = AddChild( new PicassoColourSwatch() );
		_any.AddClass( "colour-pick" );
		_any.Tooltip = "Any colour";
		_any.TooltipClass = "picasso-tooltip";
		System.Action pick = PickAny;
		_any.Clicked = pick;
	}

	Sandbox.UI.Panel Circle( string value, string name )
	{
		var circle = AddChild<Sandbox.UI.Panel>( "swatch" );
		circle.Tooltip = name;
		circle.TooltipClass = "picasso-tooltip";
		System.Action pick = () =>
		{
			_set( value );
			_looks.SaveSoon();
		};
		circle.AddEventListener( "onclick", pick );
		_circles.Add( circle );
		_values.Add( value );
		return circle;
	}

	static Color Parse( string hex )
	{
		var rgb = PicassoEyes.Rgb( hex );
		return rgb is null ? Color.White : new Color( rgb[0], rgb[1], rgb[2] );
	}

	// The picker by the square; what it shows goes on at once, Escape gives back the colour you had
	void PickAny()
	{
		var start = _get();
		var from = start == "" ? "#ffffff" : start;
		System.Action<string> preview = hex =>
		{
			_set( hex == from ? start : Normal( hex ) );
			_looks.SaveSoon();
		};
		PicassoColourPanel.OpenBelow( _any, from, preview, preview );
	}

	// A colour as "#rrggbb", lower case; "" for anything else
	static string Normal( string hex )
	{
		var colour = PicassoColours.Parse( hex );
		return colour.HasValue ? PicassoColours.Hex( colour.Value ).ToLowerInvariant() : "";
	}

	public override void Tick()
	{
		base.Tick();
		var value = _get();
		if ( value == _shown ) return;
		_shown = value;
		var known = false;
		for ( int i = 0; i < _circles.Count; i++ )
		{
			var picked = _values[i] == value;
			_circles[i].SetClass( "picked", picked );
			if ( picked ) known = true;
		}
		// A colour of your own: the square shows it, ringed
		_any.Show( value == "" ? "" : value );
		_any.SetClass( "picked", !known );
	}
}
