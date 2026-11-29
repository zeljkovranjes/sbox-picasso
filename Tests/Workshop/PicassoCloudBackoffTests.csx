/// <summary>
/// Engine-free checks of <see cref="PicassoCloudBackoff"/>: full speed while answers come; after a failure one request
/// at a time, after a pause that doubles to 5 minutes; an answer ends it; and a server that stays down for an hour costs
/// few requests. <see cref="Run"/> returns the failures.
/// </summary>
public static class PicassoCloudBackoffTests
{
	public static List<string> Run()
	{
		var failures = new List<string>();
		FullSpeed( failures );
		Pausing( failures );
		Recovering( failures );
		AnHourDown( failures );
		return failures;
	}

	static void FullSpeed( List<string> failures )
	{
		var backoff = new PicassoCloudBackoff();
		if ( !backoff.MayStart( 0.0, 3 ) ) failures.Add( "A fresh link didn't start with three on their way" );
		backoff.Answered();
		if ( !backoff.MayStart( 1.0, 3 ) ) failures.Add( "An answer held the link" );
	}

	static void Pausing( List<string> failures )
	{
		var backoff = new PicassoCloudBackoff();
		backoff.Missed( 10.0 );
		if ( backoff.MayStart( 11.0, 0 ) ) failures.Add( "Started 1 s after a failure" );
		if ( !backoff.MayStart( 12.0, 0 ) ) failures.Add( "Didn't start 2 s after a failure" );
		if ( backoff.MayStart( 12.0, 1 ) ) failures.Add( "Started a second request while failing" );
		backoff.Missed( 12.0 );
		if ( backoff.MayStart( 15.9, 0 ) || !backoff.MayStart( 16.0, 0 ) ) failures.Add( "The second pause wasn't 4 s" );
		for ( int i = 0; i < 20; i++ ) backoff.Missed( 100.0 );
		if ( backoff.HoldUntil != 100.0 + PicassoCloudBackoff.MostSeconds ) failures.Add( "The pause grew past 5 minutes: " + backoff.HoldUntil );
	}

	static void Recovering( List<string> failures )
	{
		var backoff = new PicassoCloudBackoff();
		backoff.Missed( 0.0 );
		backoff.Missed( 2.0 );
		backoff.Answered();
		if ( backoff.Fails != 0 || !backoff.MayStart( 2.5, 3 ) ) failures.Add( "An answer didn't end the pause" );
	}

	static void AnHourDown( List<string> failures )
	{
		// A queue that always has something to send, every request failing: a frame every 0.1 s for an hour
		var backoff = new PicassoCloudBackoff();
		var sent = 0;
		for ( double now = 0.0; now < 3600.0; now += 0.1 )
		{
			if ( !backoff.MayStart( now, 0 ) ) continue;
			sent++;
			backoff.Missed( now );
		}
		if ( sent > 20 ) failures.Add( "An hour of failures sent " + sent + " requests" );
	}
}
