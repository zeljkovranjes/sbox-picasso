/// <summary>
/// Lets each caller (a Steam id, as text) do something at most a number of times in a window of seconds, the window
/// starting with their first call after the last one ran out. The host's guard against a player flooding it. The
/// clock is passed in, so it needs no engine.
/// </summary>
public sealed class PicassoShareLimiter
{
	int _most;
	double _seconds;
	Dictionary<string, double> _windowStart = new Dictionary<string, double>();
	Dictionary<string, int> _used = new Dictionary<string, int>();

	/// <param name="most">Calls allowed per window.</param>
	/// <param name="seconds">The window's length, in seconds.</param>
	public PicassoShareLimiter( int most, double seconds )
	{
		_most = most;
		_seconds = seconds;
	}

	/// <summary>Whether <paramref name="caller"/> may go ahead at <paramref name="now"/> (seconds); counts the call when so.</summary>
	public bool Allows( string caller, double now )
	{
		if ( !_windowStart.ContainsKey( caller ) || now - _windowStart[caller] >= _seconds )
		{
			_windowStart[caller] = now;
			_used[caller] = 1;
			return true;
		}

		var used = _used[caller];
		if ( used >= _most ) return false;
		_used[caller] = used + 1;
		return true;
	}
}
