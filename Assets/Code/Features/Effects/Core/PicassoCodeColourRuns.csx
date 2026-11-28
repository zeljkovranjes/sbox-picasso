/// <summary>
/// A script's colours as runs (<see cref="PicassoFxHighlighter.Runs"/>): each token and comment once, in order, with
/// its <see cref="PicassoFxHighlighter"/> class; what lies between is <see cref="PicassoFxHighlighter.Plain"/>. The
/// editor asks one place (<see cref="ClassAt"/>, a binary search) or fills only the part of the text it paints
/// (<see cref="Fill"/>), so a 100 KB text never costs a loop a character to colour.
/// </summary>
public sealed class PicassoCodeColourRuns
{
	public List<int> Starts { get; private set; } = new List<int>();
	public List<int> Ends { get; private set; } = new List<int>();
	public List<int> Classes { get; private set; } = new List<int>();

	/// <summary>Adds a run; runs come in order and don't overlap.</summary>
	public void Add( int start, int end, int kind )
	{
		if ( end <= start ) return;
		Starts.Add( start );
		Ends.Add( end );
		Classes.Add( kind );
	}

	/// <summary>The first run ending after <paramref name="at"/> (Count when none does).</summary>
	public int RunFrom( int at )
	{
		var low = 0;
		var high = Starts.Count;
		while ( low < high )
		{
			var mid = (low + high) / 2;
			if ( Ends[mid] <= at ) low = mid + 1;
			else high = mid;
		}
		return low;
	}

	/// <summary>The class of the character at <paramref name="at"/>.</summary>
	public int ClassAt( int at )
	{
		var run = RunFrom( at );
		return run < Starts.Count && Starts[run] <= at ? Classes[run] : PicassoFxHighlighter.Plain;
	}

	/// <summary>
	/// Follows an edit without reading the text again (until it is read, after a pause): full places
	/// <paramref name="start"/> to <paramref name="oldEnd"/> became <paramref name="start"/> to <paramref name="newEnd"/>.
	/// Runs after it move; a run it falls in (or that ends where text is typed) stretches or shrinks; runs it deleted go.
	/// </summary>
	public void Shift( int start, int oldEnd, int newEnd )
	{
		var delta = newEnd - oldEnd;
		if ( delta == 0 && oldEnd == start ) return;
		var starts = new List<int>();
		var ends = new List<int>();
		var classes = new List<int>();
		for ( int i = 0; i < Starts.Count; i++ )
		{
			var s = Starts[i];
			var e = Ends[i];
			if ( s >= oldEnd && !(s == start && oldEnd == start && e > s) )
			{
				s += delta;
				e += delta;
			}
			else if ( e > start || (e == start && oldEnd == start) )
			{
				// The edit is inside it (or types on at its end): its start stays, its end moves with the edit
				if ( s > start ) s = start;
				e = e >= oldEnd ? e + delta : newEnd;
			}

			if ( e <= s ) continue;
			if ( starts.Count > 0 && s < ends[ends.Count - 1] ) s = ends[ends.Count - 1];
			if ( e <= s ) continue;
			starts.Add( s );
			ends.Add( e );
			classes.Add( Classes[i] );
		}
		Starts = starts;
		Ends = ends;
		Classes = classes;
	}

	/// <summary>Writes the classes of full places <paramref name="from"/> to <paramref name="to"/> into <paramref name="into"/> from <paramref name="at"/> on.</summary>
	public void Fill( int[] into, int at, int from, int to )
	{
		var run = RunFrom( from );
		var place = from;
		while ( place < to )
		{
			var next = run < Starts.Count ? Math.Min( Starts[run], to ) : to;
			for ( ; place < next; place++ ) into[at + place - from] = PicassoFxHighlighter.Plain;
			if ( place >= to ) break;
			var end = Math.Min( Ends[run], to );
			var kind = Classes[run];
			for ( ; place < end; place++ ) into[at + place - from] = kind;
			run++;
		}
	}
}
