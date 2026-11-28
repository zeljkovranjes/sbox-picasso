/// <summary>
/// Whether the Picasso workshop server answers, from what its requests really got. Engine-free: the cloud store feeds
/// it every request's outcome (an answer, or nothing: a timeout, the engine's placeholder picture, a refused
/// connection) and the clock.
/// - Online until <see cref="MissesToOffline"/> requests in a row get nothing; any answer resets the count. The first
///   contact (hello) missed once is asked again after <see cref="RetrySeconds"/>.
/// - Offline, nothing goes out but one check at a time: after 30 s, then 1, 2 and 5 minutes, then every 5 minutes
///   (<see cref="Delay"/>). "Try again" brings the next check forward, at most once every <see cref="TryAgainGap"/>
///   seconds and never while one is on its way.
/// - Any answer, from a check or from anything else that reached the server, is online again at once.
/// <see cref="Version"/> moves on every change the interface shows.
/// </summary>
public sealed class PicassoCloudReach
{
	/// <summary>The reason everything that needs the server shows while it can't be reached.</summary>
	public const string Reason = "The Picasso workshop is offline right now";

	/// <summary>The one note when the workshop goes offline.</summary>
	public const string Note = "The Picasso workshop is offline right now. Everything else in Picasso still works, and the workshop comes back by itself when it answers.";

	public const int MissesToOffline = 2;
	public const double RetrySeconds = 5.0;
	public const double TryAgainGap = 10.0;

	double _checkedAt = -1000.0;

	/// <summary>Whether the server answers (true until it is known not to).</summary>
	public bool Online { get; private set; } = true;

	/// <summary>When it went offline (the clock fed in).</summary>
	public double OfflineSince { get; private set; }

	/// <summary>Requests in a row that got nothing.</summary>
	public int Misses { get; private set; }

	/// <summary>Checks that failed since it went offline (the back-off step).</summary>
	public int FailedChecks { get; private set; }

	/// <summary>Whether a check is on its way.</summary>
	public bool Checking { get; private set; }

	/// <summary>When the next check goes out while offline.</summary>
	public double NextCheckAt { get; private set; }

	/// <summary>Moves on every change: online or not, a check going out or failing.</summary>
	public int Version { get; private set; }

	/// <summary>Seconds before the next check after <paramref name="failedChecks"/> failed ones: 30, 60, 120, then 300.</summary>
	public static double Delay( int failedChecks )
	{
		switch ( Math.Clamp( failedChecks, 0, 3 ) )
		{
			case 0: return 30.0;
			case 1: return 60.0;
			case 2: return 120.0;
		}
		return 300.0;
	}

	/// <summary>A request got an answer (any answer: a refusal is the server answering).</summary>
	public void Answered( double now )
	{
		Misses = 0;
		if ( Online && !Checking ) return;
		Online = true;
		Checking = false;
		FailedChecks = 0;
		Version++;
	}

	/// <summary>A request got nothing.</summary>
	public void Missed( double now )
	{
		if ( !Online )
		{
			// Only the check counts: anything else was on its way before
			if ( !Checking ) return;
			Checking = false;
			FailedChecks++;
			NextCheckAt = now + Delay( FailedChecks );
			Version++;
			return;
		}
		Misses++;
		if ( Misses < MissesToOffline ) return;
		Online = false;
		OfflineSince = now;
		FailedChecks = 0;
		Checking = false;
		_checkedAt = now;
		NextCheckAt = now + Delay( 0 );
		Version++;
	}

	/// <summary>Whether a check should go out now.</summary>
	public bool Due( double now ) => !Online && !Checking && now >= NextCheckAt;

	/// <summary>A check went out.</summary>
	public void Checked( double now )
	{
		Checking = true;
		_checkedAt = now;
		Version++;
	}

	/// <summary>Whether "Try again" may check now (offline, none on its way, the last one long enough ago).</summary>
	public bool CanTryNow( double now ) => !Online && !Checking && now - _checkedAt >= TryAgainGap;

	/// <summary>"Try again": the next check goes out now when <see cref="CanTryNow"/>; false when it can't.</summary>
	public bool TryNow( double now )
	{
		if ( !CanTryNow( now ) ) return false;
		NextCheckAt = now;
		Version++;
		return true;
	}

	/// <summary>Whole seconds until the next check (0 online or while one is on its way).</summary>
	public int SecondsToCheck( double now ) => Online || Checking ? 0 : (int)Math.Ceiling( Math.Max( 0.0, NextCheckAt - now ) );
}
