/// <summary>
/// Makes a wrapping grid's cards share its width, so no strip is left empty on the right: as many columns of at least
/// the minimum width as fit, each widened to fill (the last row keeps the same width, starting at the left). Call
/// <see cref="Fit"/> each frame: it allocates nothing and only restyles when the width or the cards change. The cards'
/// insides must follow their width (pictures at 100%).
/// </summary>
public sealed class PicassoGridFit
{
	float _minWidth;
	float _gap;
	float _width;
	// How much narrower than its column a card is set so its outer width (borders included) fits; kept for the column
	// width it was found at, cards made again included
	float _trim;
	int _columns;
	int _count;
	Sandbox.UI.Panel _first;

	/// <param name="minWidth">The narrowest a card may be, in pixels at 1080p.</param>
	/// <param name="gap">The grid's column gap, in pixels at 1080p (as its stylesheet sets it).</param>
	public PicassoGridFit( float minWidth, float gap )
	{
		_minWidth = minWidth;
		_gap = gap;
	}

	/// <summary>The width every card has now, in pixels at 1080p (0 before the first fit).</summary>
	public float CardWidth => _width;

	/// <summary>The cards a row now (0 before the first fit).</summary>
	public int Columns => _columns;

	/// <summary>Sizes <paramref name="grid"/>'s children (only those with <paramref name="cardClass"/>) to fill its rows.</summary>
	public void Fit( Sandbox.UI.Panel grid, string cardClass )
	{
		if ( grid is null || !grid.IsValid() ) return;
		var scale = grid.ScaleFromScreen;
		var inner = grid.Box.RectInner.Width * scale;
		if ( inner <= 0f ) return;
		var columns = Math.Max( 1, (int)((inner + _gap) / (_minWidth + _gap)) );
		var width = MathF.Floor( (inner - _gap * (columns - 1)) / columns );
		// The cards only: a grid that overflows gets the engine's scroll bar as a child, and counting it started the fit
		// over (the full column width again) whenever the bar came or went. A card a hair too wide then wrapped to a
		// column fewer, the rows overflowed, the bar came, the trimmed width fitted, the bar went: the Dresser's catalog in
		// a 1280x720 game view flipped between 3 and 4 cards a row every frame
		var count = 0;
		Sandbox.UI.Panel first = null;
		var children = grid.ChildrenCount;
		for ( int i = 0; i < children; i++ )
		{
			var child = grid.GetChild( i, false );
			if ( !child.HasClass( cardClass ) ) continue;
			if ( first is null ) first = child;
			count++;
		}
		if ( width != _width )
		{
			_width = width;
			_columns = columns;
			_trim = 0f;
		}
		else if ( count == _count && first == _first )
		{
			// Once laid out: a card's borders sit outside its width, so the width set is trimmed until the card's
			// outer width fits the column. Only ever narrower: the drawn width is whole screen pixels, so at a UI scale
			// like 1.51 it never equals the column, and trimming both ways flipped a card across the wrap point every
			// few frames (the grid jumping between 6 and 5 columns)
			if ( first is null ) return;
			var outer = first.Box.Rect.Width * scale;
			if ( outer <= 0f || outer <= width + 0.5f ) return;
			_trim += outer - width;
		}
		// Cards made again (a rebuild, another page) at the same column width keep the trim found: they fit at once
		_count = count;
		_first = first;
		var set = width - _trim;
		for ( int i = 0; i < children; i++ )
		{
			var child = grid.GetChild( i, false );
			if ( child.HasClass( cardClass ) ) child.Style.Width = Sandbox.UI.Length.Pixels( set );
		}
	}
}
