/// <summary>
/// Which entries of a Dresser cache to let go (the body shapes, item points and item parts kept per model): every
/// entry unused for <c>forgetAfter</c> seconds, then the longest unused until at most <c>mostIdle</c> idle entries are
/// left. An entry used within <c>inUse</c> seconds (a body or item shown now) is never let go, so the cache holds what
/// is in use plus a few recent ones, and two bodies in use never wipe each other.
/// </summary>
public static class PicassoDresserCacheTrim
{
	/// <summary>
	/// The indices of <paramref name="used"/> (when each entry was last used, in seconds) to let go at
	/// <paramref name="now"/>, in no particular order.
	/// </summary>
	public static List<int> Drop( List<float> used, float now, float inUse, float forgetAfter, int mostIdle )
	{
		var drop = new List<int>();
		var idle = new List<int>();
		for ( int i = 0; i < used.Count; i++ )
		{
			var unused = now - used[i];
			if ( unused <= inUse ) continue;
			if ( unused > forgetAfter ) drop.Add( i );
			else idle.Add( i );
		}

		// The longest unused of the rest go until few enough are left
		while ( idle.Count > mostIdle )
		{
			var oldest = 0;
			for ( int k = 1; k < idle.Count; k++ )
				if ( used[idle[k]] < used[idle[oldest]] ) oldest = k;
			drop.Add( idle[oldest] );
			idle.RemoveAt( oldest );
		}
		return drop;
	}
}
