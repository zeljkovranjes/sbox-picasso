/// <summary>Engine-free checks of <see cref="PicassoDownloadGate"/>: one at a time, the short queue, the rate limit and its countdown, cancel.</summary>
public static class PicassoDownloadGateTests
{
	public static List<string> Run()
	{
		var failures = new List<string>();
		Queue( failures );
		Rate( failures );
		Cancel( failures );
		return failures;
	}

	static void Queue( List<string> failures )
	{
		var gate = new PicassoDownloadGate( 1, 3, 8, 300.0 );
		var a = gate.Ask( "a", 0.0 );
		Check( failures, a.Running, "the first runs at once" );
		var b = gate.Ask( "b", 1.0 );
		gate.Ask( "c", 1.0 );
		gate.Ask( "d", 1.0 );
		Check( failures, b.Waiting && gate.WaitingCount == 3, "three wait" );
		var e = gate.Ask( "e", 1.0 );
		Check( failures, e.Refused && e.Reason == PicassoDownloadGate.BusyWords, "a fifth is refused while busy" );
		gate.Release( a );
		Check( failures, b.Running && gate.RunningCount == 1 && gate.WaitingCount == 2, "the next waiting one runs when the first ends" );
	}

	static void Rate( List<string> failures )
	{
		var gate = new PicassoDownloadGate( 1, 3, 8, 300.0 );
		for ( int i = 0; i < 8; i++ )
		{
			var t = gate.Ask( "k" + i, i );
			gate.Release( t );
		}
		var over = gate.Ask( "late", 10.0 );
		Check( failures, over.Refused && over.Reason == "You can download again in 290 s", "the ninth in five minutes is refused with a countdown: " + over.Reason );
		Check( failures, gate.SecondsLeft( 10.0 ) == 290, "seconds left" );
		Check( failures, gate.Ask( "later", 300.5 ).Running, "after the window it is let in again" );
	}

	static void Cancel( List<string> failures )
	{
		var gate = new PicassoDownloadGate( 1, 3, 2, 300.0 );
		var a = gate.Ask( "a", 0.0 );
		gate.Release( a );
		Check( failures, a.State == PicassoDownloadState.Released && gate.RunningCount == 0, "cancelling frees the slot" );
		var b = gate.Ask( "a", 1.0 );
		gate.Release( b );
		Check( failures, gate.Ask( "a", 2.0 ).Refused, "a cancelled download still counts toward the rate" );
		gate.Release( b );
		Check( failures, gate.RunningCount == 0 && gate.WaitingCount == 0, "releasing twice changes nothing" );
	}

	static void Check( List<string> failures, bool ok, string what )
	{
		if ( !ok ) failures.Add( "PicassoDownloadGate: " + what );
	}
}
