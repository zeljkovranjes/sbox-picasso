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
	float _set;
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

	/// <summary>Sizes <paramref name="grid"/>'s children (only those with <paramref name="cardClass"/>) to fill its rows.</summary>
	public void Fit( Sandbox.UI.Panel grid, string cardClass )
	{
		if ( grid is null || !grid.IsValid() ) return;
		var scale = grid.ScaleFromScreen;
		var inner = grid.Box.RectInner.Width * scale;
		// A scrolling grid's stable scroll bar gutter (4px bar, 5px with its edge) is inside its inner box
		if ( grid.HasClass( "picasso-scroll" ) ) inner -= 5f;
		if ( inner <= 0f ) return;
		var columns = Math.Max( 1, (int)((inner + _gap) / (_minWidth + _gap)) );
		var width = MathF.Floor( (inner - _gap * (columns - 1)) / columns );
		var count = grid.ChildrenCount;
		// A rebuilt grid has new card panels even when it holds as many
		var first = count > 0 ? grid.GetChild( 0, false ) : null;
		if ( width == _width && count == _count && first == _first )
		{
			// Once laid out: a card's borders sit outside its width, so the width set is trimmed until the card's
			// outer width fits the column. Only ever narrower: the drawn width is whole screen pixels, so at a UI scale
			// like 1.51 it never equals the column, and trimming both ways flipped a card across the wrap point every
			// few frames (the grid jumping between 6 and 5 columns)
			if ( first is null || !first.HasClass( cardClass ) ) return;
			var outer = first.Box.Rect.Width * scale;
			if ( outer <= 0f || outer <= width + 0.5f ) return;
			_set -= outer - width;
		}
		else
		{
			_width = width;
			_count = count;
			_first = first;
			_set = width;
		}
		for ( int i = 0; i < count; i++ )
		{
			var child = grid.GetChild( i, false );
			if ( child.HasClass( cardClass ) ) child.Style.Width = Sandbox.UI.Length.Pixels( _set );
		}
	}
}
