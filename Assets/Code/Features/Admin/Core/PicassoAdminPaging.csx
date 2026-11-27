/// <summary>
/// Long lists on the admin page come <see cref="PerPage"/> at a time, with a pager "‹ 1 2 … 9 ›": the first and last
/// page, the current one and its neighbours, gaps between (see <see cref="Slots"/>). Pages count from 0.
/// </summary>
public static class PicassoAdminPaging
{
	public const int PerPage = 20;

	/// <summary>A pager slot that is a gap ("…"), not a page.</summary>
	public const int Gap = -1;

	// Up to this many pages show every number
	const int AllUpTo = 7;

	/// <summary>How many pages <paramref name="count"/> rows make (at least one).</summary>
	public static int Pages( int count ) => Math.Max( 1, (count + PerPage - 1) / PerPage );

	/// <summary><paramref name="page"/> kept on a page that exists for <paramref name="count"/> rows.</summary>
	public static int Clamp( int page, int count ) => Math.Clamp( page, 0, Pages( count ) - 1 );

	/// <summary>The first row of <paramref name="page"/>.</summary>
	public static int First( int page ) => page * PerPage;

	/// <summary>The pages to number, in order, with <see cref="Gap"/> where numbers are left out.</summary>
	public static List<int> Slots( int page, int pages )
	{
		var slots = new List<int>();
		if ( pages <= AllUpTo )
		{
			for ( int i = 0; i < pages; i++ ) slots.Add( i );
			return slots;
		}

		var from = Math.Max( 1, page - 1 );
		var to = Math.Min( pages - 2, page + 1 );
		// Near an end, show three neighbours so the pager keeps its width
		if ( page <= 1 ) to = 3;
		if ( page >= pages - 2 ) from = pages - 4;

		slots.Add( 0 );
		if ( from > 1 ) slots.Add( Gap );
		for ( int i = from; i <= to; i++ ) slots.Add( i );
		if ( to < pages - 2 ) slots.Add( Gap );
		slots.Add( pages - 1 );
		return slots;
	}
}
