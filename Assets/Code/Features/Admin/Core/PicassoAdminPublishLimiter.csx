/// <summary>
/// The host's count of each player's publishes, to hold them to the server's rate (so many in so many minutes). Kept
/// in memory only: a restart starts everyone afresh.
/// </summary>
public sealed class PicassoAdminPublishLimiter
{
	// Each player's publishes (UTC ticks) within the last window, by Steam id
	Dictionary<string, List<long>> _times = new Dictionary<string, List<long>>();

	/// <summary>
	/// Counts a publish by <paramref name="player"/> at <paramref name="now"/> if they are within
	/// <paramref name="limit"/> per <paramref name="minutes"/>; otherwise counts nothing and says when to try again.
	/// </summary>
	public string Take( string player, long now, int limit, int minutes )
	{
		var window = minutes * PicassoAdminDuration.TicksPerMinute;
		if ( !_times.ContainsKey( player ) ) _times[player] = new List<long>();
		var times = _times[player];
		for ( int i = times.Count - 1; i >= 0; i-- )
			if ( times[i] <= now - window ) times.RemoveAt( i );

		if ( times.Count >= limit )
		{
			var oldest = times[0];
			for ( int i = 1; i < times.Count; i++ ) oldest = Math.Min( oldest, times[i] );
			return "You can publish " + limit + " every " + minutes + " min on this server: try again in "
				+ PicassoAdminDuration.Left( oldest + window, now ).Replace( " left", "" ) + ".";
		}

		times.Add( now );
		return "";
	}
}
