/// <summary>
/// Keeps downloads asked for from being spammed: at most <see cref="AtOnce"/> run, at most <see cref="MostWaiting"/>
/// wait behind them (more are refused: "Wait for the current download to finish"), and at most <see cref="PerWindow"/>
/// are let in per <see cref="WindowSeconds"/> (more are refused: "You can download again in N s"). A download counts
/// toward the rate when it is let in, so cancelling and asking again can't get round it; cancelling frees its slot.
/// Ask only for real downloads (cached ones never come here). Times are seconds on any clock that doesn't go back.
/// </summary>
public sealed class PicassoDownloadGate
{
	public const string BusyWords = "Wait for the current download to finish";

	List<PicassoDownloadTicket> _running = new List<PicassoDownloadTicket>();
	List<PicassoDownloadTicket> _waiting = new List<PicassoDownloadTicket>();
	// When each download in the window was let in, oldest first
	List<double> _stamps = new List<double>();

	public PicassoDownloadGate( int atOnce, int mostWaiting, int perWindow, double windowSeconds )
	{
		Set( atOnce, mostWaiting, perWindow, windowSeconds );
	}

	public int AtOnce { get; private set; }
	public int MostWaiting { get; private set; }
	public int PerWindow { get; private set; }
	public double WindowSeconds { get; private set; }

	/// <summary>Bumped whenever a ticket changes state (for anyone showing the gate).</summary>
	public int Version { get; private set; }

	public int RunningCount => _running.Count;
	public int WaitingCount => _waiting.Count;

	/// <summary>New limits (settings read live); what already runs or waits stays.</summary>
	public void Set( int atOnce, int mostWaiting, int perWindow, double windowSeconds )
	{
		AtOnce = Math.Max( 1, atOnce );
		MostWaiting = Math.Max( 0, mostWaiting );
		PerWindow = Math.Max( 1, perWindow );
		WindowSeconds = Math.Max( 1.0, windowSeconds );
	}

	/// <summary>Why a download asked at <paramref name="now"/> would be refused ("" when it would be let in).</summary>
	public string Refusal( double now )
	{
		Forget( now );
		if ( _running.Count >= AtOnce && _waiting.Count >= MostWaiting ) return BusyWords;
		if ( _stamps.Count >= PerWindow ) return "You can download again in " + SecondsLeft( now ) + " s";
		return "";
	}

	/// <summary>Whole seconds until the rate limit lets one more in (0 when it would now).</summary>
	public int SecondsLeft( double now )
	{
		Forget( now );
		if ( _stamps.Count < PerWindow ) return 0;
		return Math.Max( 1, (int)Math.Ceiling( _stamps[_stamps.Count - PerWindow] + WindowSeconds - now ) );
	}

	/// <summary>How many more may be let in at <paramref name="now"/> before the rate limit.</summary>
	public int Left( double now )
	{
		Forget( now );
		return Math.Max( 0, PerWindow - _stamps.Count );
	}

	/// <summary>Asks to download <paramref name="key"/>: running at once when a slot is free, waiting, or refused.</summary>
	public PicassoDownloadTicket Ask( string key, double now )
	{
		var refusal = Refusal( now );
		if ( refusal != "" ) return new PicassoDownloadTicket( key, PicassoDownloadState.Refused, refusal );
		_stamps.Add( now );
		var ticket = new PicassoDownloadTicket( key, PicassoDownloadState.Waiting, "" );
		_waiting.Add( ticket );
		Promote();
		Version++;
		return ticket;
	}

	/// <summary>A download finished or was cancelled: its slot (or place in the queue) is free; the next waiting one runs.</summary>
	public void Release( PicassoDownloadTicket ticket )
	{
		if ( ticket is null || (ticket.State != PicassoDownloadState.Running && ticket.State != PicassoDownloadState.Waiting) ) return;
		_running.Remove( ticket );
		_waiting.Remove( ticket );
		ticket.State = PicassoDownloadState.Released;
		Promote();
		Version++;
	}

	void Promote()
	{
		while ( _running.Count < AtOnce && _waiting.Count > 0 )
		{
			var next = _waiting[0];
			_waiting.RemoveAt( 0 );
			next.State = PicassoDownloadState.Running;
			_running.Add( next );
		}
	}

	void Forget( double now )
	{
		var from = now - WindowSeconds;
		var drop = 0;
		while ( drop < _stamps.Count && _stamps[drop] <= from ) drop++;
		if ( drop > 0 ) _stamps.RemoveRange( 0, drop );
	}
}
