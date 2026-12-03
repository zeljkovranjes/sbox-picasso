/// <summary>
/// A part's paint in its panel (<see cref="PicassoPaint"/>), two rows: the skin itself and the Player Model Selector's
/// finishes as circles (the picked one ringed), a square for any colour (the colour picker: palette, recent,
/// eyedropper; the colour becomes the nearest hue and strength the finish can show, Escape gives the paint back) on the
/// second row, then after a hairline one line icon per other painted part: a click matches it. Changes show at once and save once they
/// settle.
/// </summary>
public sealed class PicassoPartPaint : Sandbox.UI.Panel
{
	const string SkinName = "The skin itself";

	PicassoLookSystem _looks;
	// The piece painted: its paint is asked of your look each time (a reset or another look puts in a new one)
	string _piece;
	PicassoFinishes _finishes = new PicassoFinishes();
	PicassoFaceColours _colours = new PicassoFaceColours();
	List<Sandbox.UI.Panel> _swatches = new List<Sandbox.UI.Panel>();
	List<string> _swatchFinishes = new List<string>();
	PicassoColourSwatch _colourSwatch;
	// What the row last showed, so an unchanged paint costs nothing a frame
	string _shownFinish = null;
	float _shownHue = -1f;
	float _shownTint = -1f;

	/// <param name="parts">Every part, for the ones whose paint this one can match.</param>
	public PicassoPartPaint( PicassoCalloutPart part, PicassoLookSystem looks, PicassoCalloutParts parts )
	{
		_looks = looks;
		_piece = part.Paint;
		AddClass( "picasso-part-paint" );

		// The finishes on one row; any colour and the parts to match on the next
		var finishes = AddChild<Sandbox.UI.Panel>( "paint-row" );
		var more = AddChild<Sandbox.UI.Panel>( "paint-row" );
		Swatch( finishes, "", SkinName );
		foreach ( var finish in _finishes.All ) Swatch( finishes, finish.Name, finish.Name );

		_colourSwatch = more.AddChild( new PicassoColourSwatch() );
		_colourSwatch.AddClass( "colour-pick" );
		_colourSwatch.Tooltip = "Any colour";
		_colourSwatch.TooltipClass = "picasso-tooltip";
		System.Action pickColour = PickColour;
		_colourSwatch.Clicked = pickColour;

		// One icon per other piece's paint (the torso and arms share the chest's)
		var matched = new List<string>();
		foreach ( var other in parts.All )
		{
			if ( other.Paint == "" || other.Paint == part.Paint || matched.Contains( other.Paint ) ) continue;
			if ( matched.Count == 0 ) more.AddChild<Sandbox.UI.Panel>( "paint-divider" );
			matched.Add( other.Paint );
			var match = more.AddChild<Sandbox.UI.Panel>( "match" );
			match.Style.SetBackgroundImage( $"/ui/callouts/part-{other.Name.ToLowerInvariant()}.svg" );
			match.Tooltip = $"Match the {other.Name.ToLowerInvariant()}";
			match.TooltipClass = "picasso-tooltip";
			var piece = other.Paint;
			System.Action copy = () => Match( piece );
			match.AddEventListener( "onclick", copy );
		}
	}

	void Swatch( Sandbox.UI.Panel row, string finish, string title )
	{
		var swatch = row.AddChild<Sandbox.UI.Panel>( "swatch" );
		swatch.Tooltip = title;
		swatch.TooltipClass = "picasso-tooltip";
		var known = _finishes.Find( finish );
		if ( known is null ) swatch.AddClass( "skin" );
		else swatch.Style.BackgroundColor = new Color( known.Red, known.Green, known.Blue );

		System.Action pick = () =>
		{
			Current.Finish = finish;
			_looks.SaveSoon();
		};
		swatch.AddEventListener( "onclick", pick );
		_swatches.Add( swatch );
		_swatchFinishes.Add( finish );
	}

	PicassoPaint Current => _looks.Look.Paint( _piece );

	// Opens the colour picker by the square; Escape gives the paint back as it was
	void PickColour()
	{
		var paint = Current;
		var finish = _finishes.Find( paint.Finish );
		var start = PicassoColours.Hex( _colours.Of( finish, paint.Hue, paint.Tint ) );
		var hue = paint.Hue;
		var tint = paint.Tint;
		System.Action<string> preview = hex =>
		{
			var colour = PicassoColours.Parse( hex );
			if ( !colour.HasValue ) return;
			if ( hex == start )
			{
				paint.Hue = hue;
				paint.Tint = tint;
			}
			else
			{
				var near = _colours.Nearest( _finishes.Find( paint.Finish ), colour.Value.r, colour.Value.g, colour.Value.b );
				paint.Hue = near[0];
				paint.Tint = near[1];
			}
			_looks.SaveSoon();
		};
		PicassoColourPanel.OpenBelow( _colourSwatch, start, preview, preview );
	}

	// Takes another part's paint
	void Match( string piece )
	{
		Current.CopyFrom( _looks.Look.Paint( piece ) );
		_looks.SaveSoon();
	}

	public override void Tick()
	{
		base.Tick();
		// The picked finish and the colour now (a reset or the code editor may change them too)
		var paint = Current;
		if ( paint.Finish == _shownFinish && paint.Hue == _shownHue && paint.Tint == _shownTint ) return;
		_shownFinish = paint.Finish;
		_shownHue = paint.Hue;
		_shownTint = paint.Tint;
		for ( int i = 0; i < _swatches.Count; i++ ) _swatches[i].SetClass( "picked", _swatchFinishes[i] == paint.Finish );
		_colourSwatch.Show( PicassoColours.Hex( _colours.Of( _finishes.Find( paint.Finish ), paint.Hue, paint.Tint ) ) );
	}
}
