/// <summary>
/// Engine-free checks of <see cref="PicassoCloudReach"/>: one miss is a blip, two in a row are offline; offline checks
/// back off 30 s, 1, 2, 5 minutes and then every 5 minutes, one at a time; "Try again" respects the gap; any answer is
/// online again at once; and the service notice's board follows the shared state. <see cref="Run"/> returns the failures.
/// </summary>
public static class PicassoCloudReachTests
{
	public static List<string> Run()
	{
		var failures = new List<string>();
		GoingOffline( failures );
		BackingOff( failures );
		TryingAgain( failures );
		Recovering( failures );
		Board( failures );
		return failures;
	}

	static void GoingOffline( List<string> failures )
	{
		var reach = new PicassoCloudReach();
		if ( !reach.Online || reach.Due( 0.0 ) ) failures.Add( "Didn't start online with nothing to check" );
		reach.Missed( 1.0 );
		if ( !reach.Online ) failures.Add( "One miss went offline" );
		reach.Answered( 2.0 );
		reach.Missed( 3.0 );
		if ( !reach.Online ) failures.Add( "Misses with an answer between them went offline" );
		var version = reach.Version;
		reach.Missed( 4.0 );
		if ( reach.Online || reach.OfflineSince != 4.0 ) failures.Add( "Two misses in a row didn't go offline at 4: " + reach.OfflineSince );
		if ( reach.Version == version ) failures.Add( "Going offline didn't move the version" );
		// Requests that were on their way and get nothing don't push the checks back
		var next = reach.NextCheckAt;
		reach.Missed( 5.0 );
		if ( reach.NextCheckAt != next || reach.FailedChecks != 0 ) failures.Add( "A late miss while offline changed the back-off" );
	}

	static void BackingOff( List<string> failures )
	{
		var reach = new PicassoCloudReach();
		reach.Missed( 0.0 );
		reach.Missed( 0.0 );
		var expected = new double[] { 30.0, 60.0, 120.0, 300.0, 300.0, 300.0 };
		var now = 0.0;
		for ( int i = 0; i < expected.Length; i++ )
		{
			if ( reach.Due( now + expected[i] - 0.5 ) ) failures.Add( "Check " + (i + 1) + " came before " + expected[i] + " s" );
			now += expected[i];
			if ( !reach.Due( now ) )
			{
				failures.Add( "Check " + (i + 1) + " wasn't due after " + expected[i] + " s" );
				return;
			}
			reach.Checked( now );
			if ( reach.Due( now ) || reach.Due( now + 1000.0 ) ) failures.Add( "A second check went out while one was on its way" );
			reach.Missed( now + 1.0 );
			now += 1.0;
		}
		if ( PicassoCloudReach.Delay( 0 ) != 30.0 || PicassoCloudReach.Delay( 3 ) != 300.0 || PicassoCloudReach.Delay( 50 ) != 300.0 ) failures.Add( "Delays aren't 30 s to 5 min" );
		// Never more than once every few minutes once it has backed off: about 12 checks an hour at most
		var checks = 0;
		var until = now + 3600.0;
		while ( now < until )
		{
			if ( reach.Due( now ) )
			{
				checks++;
				reach.Checked( now );
				reach.Missed( now );
			}
			now += 1.0;
		}
		if ( checks > 12 ) failures.Add( "Backed off, it checked " + checks + " times in an hour" );
	}

	static void TryingAgain( List<string> failures )
	{
		var reach = new PicassoCloudReach();
		if ( reach.TryNow( 0.0 ) ) failures.Add( "Try again did something while online" );
		reach.Missed( 100.0 );
		reach.Missed( 100.0 );
		if ( reach.CanTryNow( 105.0 ) || reach.TryNow( 105.0 ) ) failures.Add( "Try again checked right after going offline" );
		if ( !reach.TryNow( 110.0 ) || !reach.Due( 110.0 ) ) failures.Add( "Try again after the gap didn't make a check due" );
		reach.Checked( 110.0 );
		if ( reach.TryNow( 111.0 ) ) failures.Add( "Try again while a check was on its way" );
		reach.Missed( 112.0 );
		if ( reach.FailedChecks != 1 || reach.NextCheckAt != 112.0 + 60.0 ) failures.Add( "A failed Try again didn't back off to a minute: " + reach.NextCheckAt );
		if ( reach.TryNow( 115.0 ) ) failures.Add( "Try again within the gap after a check" );
		if ( !reach.TryNow( 120.0 ) ) failures.Add( "Try again after the gap was refused" );
		if ( reach.SecondsToCheck( 120.0 ) != 0 ) failures.Add( "Seconds to the check after Try again weren't 0" );
	}

	static void Recovering( List<string> failures )
	{
		var reach = new PicassoCloudReach();
		reach.Missed( 0.0 );
		reach.Missed( 0.0 );
		reach.Checked( 30.0 );
		var version = reach.Version;
		reach.Answered( 31.0 );
		if ( !reach.Online || reach.Checking || reach.Due( 1000.0 ) || reach.Version == version ) failures.Add( "An answer to a check wasn't online at once" );
		// An answer from elsewhere (the status check) while offline is online too
		reach.Missed( 40.0 );
		reach.Missed( 40.0 );
		reach.Answered( 41.0 );
		if ( !reach.Online || reach.Misses != 0 ) failures.Add( "Any answer while offline wasn't online again" );
		// Back online, it takes two misses again
		reach.Missed( 50.0 );
		if ( !reach.Online ) failures.Add( "One miss after recovering went offline" );
	}

	static void Board( List<string> failures )
	{
		var board = new PicassoServiceBoard();
		board.Opened( 0.0 );
		board.Offline( true, 0.0 );
		if ( !board.Shown || board.Lines.Count != 1 || board.Lines[0].Message != PicassoServiceBoard.Unreachable ) failures.Add( "Offline didn't show the unreachable line at once" );
		if ( board.Due( 0.0 ) || board.Due( 10000.0 ) ) failures.Add( "The board asked on its own while the workshop was offline" );
		board.Offline( false, 500.0 );
		if ( board.Shown ) failures.Add( "Back online still showed the unreachable line" );
		if ( !board.Due( 500.0 ) ) failures.Add( "Back online didn't ask the status at once" );
	}
}
