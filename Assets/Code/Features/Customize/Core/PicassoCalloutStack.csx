/// <summary>
/// Stacks one column of labels so none overlap: each label wants to sit level with its anchor, and is pushed down
/// past the one above, then the column is pushed back up if it runs off the bottom. Works in any units.
/// </summary>
public sealed class PicassoCalloutStack
{
	/// <summary>
	/// The tops of <paramref name="count"/> labels of one height, written to <paramref name="tops"/>.
	/// <paramref name="centres"/> are where each would like its middle, sorted top to bottom. Labels keep
	/// <paramref name="gap"/> apart and stay between <paramref name="top"/> and <paramref name="bottom"/> while
	/// they fit; a column too tall for the space starts at the top and runs over the bottom.
	/// </summary>
	public void Spread( float[] centres, int count, float height, float gap, float top, float bottom, float[] tops )
	{
		if ( count == 0 ) return;

		// Down: each at its anchor, or just below the one above
		var limit = top;
		for ( int i = 0; i < count; i++ )
		{
			tops[i] = MathF.Max( centres[i] - height * 0.5f, limit );
			limit = tops[i] + height + gap;
		}

		// Up: back inside the bottom edge, pushing the ones above along
		limit = bottom - height;
		for ( int i = count - 1; i >= 0; i-- )
		{
			tops[i] = MathF.Min( tops[i], limit );
			limit = tops[i] - gap - height;
		}

		// Too many to fit: the top wins
		limit = top;
		for ( int i = 0; i < count; i++ )
		{
			tops[i] = MathF.Max( tops[i], limit );
			limit = tops[i] + height + gap;
		}
	}
}
