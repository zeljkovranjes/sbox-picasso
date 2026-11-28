/// <summary>
/// Engine-free checks of the menu's service notice (<see cref="PicassoServiceBoard"/>): when it asks (on open, every two
/// minutes, never closed, sooner after a miss), what it shows (worst first, two lines and "and N more", the unreachable
/// workshop after two misses), dismissing until the state changes, and recovery. <see cref="Run"/> returns the failures.
/// </summary>
public static class PicassoServiceBoardTests
{
	public static List<string> Run()
	{
		var failures = new List<string>();
		Asking( failures );
		Lines( failures );
		Unreachable( failures );
		Dismissing( failures );
		return failures;
	}

	static PicassoServiceStatusReply Reply( string steam, string review, string cloudflare )
	{
		var reply = new PicassoServiceStatusReply();
		reply.Ok = true;
		reply.Services.Add( Service( "Steam", steam ) );
		reply.Services.Add( Service( "Automated review", review ) );
		reply.Services.Add( Service( "Cloudflare", cloudflare ) );
		reply.Services.Add( Service( "Workshop", "ok" ) );
		return reply;
	}

	static PicassoServiceState Service( string name, string state )
	{
		var service = new PicassoServiceState();
		service.Name = name;
		service.State = state;
		service.Message = state == "ok" ? "" : name + " is having trouble.";
		return service;
	}

	static void Asking( List<string> failures )
	{
		var board = new PicassoServiceBoard();
		if ( board.Due( 0.0 ) ) failures.Add( "Asked while the menu was closed" );
		board.Opened( 10.0 );
		if ( !board.Due( 10.0 ) ) failures.Add( "Didn't ask when the menu opened" );
		board.Asked();
		if ( board.Due( 11.0 ) ) failures.Add( "Asked again while an answer was on its way" );
		board.Heard( Reply( "ok", "ok", "ok" ), 12.0 );
		if ( board.Due( 12.0 + PicassoServiceBoard.PollSeconds - 1.0 ) ) failures.Add( "Asked before two minutes" );
		if ( !board.Due( 12.0 + PicassoServiceBoard.PollSeconds ) ) failures.Add( "Didn't ask after two minutes" );
		board.Closed();
		if ( board.Due( 1000.0 ) ) failures.Add( "Asked after the menu closed" );
		// An answer arriving after closing is ignored
		board.Heard( Reply( "down", "ok", "ok" ), 1000.0 );
		if ( board.Shown ) failures.Add( "An answer after closing was shown" );
		board.Opened( 2000.0 );
		if ( !board.Due( 2000.0 ) ) failures.Add( "Didn't ask at once when the menu opened again" );
		board.Asked();
		board.Heard( null, 2001.0 );
		if ( board.Due( 2001.0 + PicassoServiceBoard.RetrySeconds - 1.0 ) || !board.Due( 2001.0 + PicassoServiceBoard.RetrySeconds ) ) failures.Add( "A miss wasn't asked again after the retry delay" );
	}

	static void Lines( List<string> failures )
	{
		var board = new PicassoServiceBoard();
		board.Opened( 0.0 );
		board.Heard( Reply( "ok", "ok", "ok" ), 0.0 );
		if ( board.Shown || board.Lines.Count != 0 || board.Worst != "" ) failures.Add( "All ok showed something" );
		board.Heard( Reply( "degraded", "ok", "ok" ), 1.0 );
		if ( !board.Shown || board.Lines.Count != 1 || board.Lines[0].Name != "Steam" || board.Worst != "degraded" || board.MoreText != "" ) failures.Add( "Degraded Steam wasn't one amber line" );
		board.Heard( Reply( "degraded", "degraded", "down" ), 2.0 );
		if ( board.Lines.Count != 2 || board.Lines[0].Name != "Cloudflare" || board.Lines[1].Name != "Steam" ) failures.Add( "Down wasn't first, or more than two lines: " + board.Lines.Count );
		if ( board.More != 1 || board.MoreText != "and 1 more" || board.Worst != "down" ) failures.Add( "Three in trouble didn't say and 1 more: " + board.MoreText );
		board.Heard( Reply( "ok", "ok", "ok" ), 3.0 );
		if ( board.Shown || board.Lines.Count != 0 ) failures.Add( "Recovery didn't hide it" );
	}

	static void Unreachable( List<string> failures )
	{
		var board = new PicassoServiceBoard();
		board.Opened( 0.0 );
		board.Heard( Reply( "degraded", "ok", "ok" ), 0.0 );
		board.Heard( null, 1.0 );
		if ( board.CantReach || board.Lines.Count != 1 || board.Lines[0].Name != "Steam" ) failures.Add( "One miss replaced what was known" );
		var refused = new PicassoServiceStatusReply();
		refused.Error = "The workshop had a problem: try again in a moment.";
		board.Heard( refused, 2.0 );
		if ( !board.CantReach || !board.Shown || board.Lines.Count != 1 || board.Lines[0].Message != PicassoServiceBoard.Unreachable || board.Worst != "down" )
			failures.Add( "Two misses didn't say the workshop can't be reached" );
		board.Heard( Reply( "ok", "ok", "ok" ), 3.0 );
		if ( board.CantReach || board.Shown ) failures.Add( "Reaching it again didn't clear the notice" );
	}

	static void Dismissing( List<string> failures )
	{
		var board = new PicassoServiceBoard();
		board.Opened( 0.0 );
		board.Heard( Reply( "degraded", "ok", "ok" ), 0.0 );
		var version = board.Version;
		board.Dismiss();
		if ( board.Shown || board.Version == version ) failures.Add( "Dismissing didn't hide it" );
		board.Heard( Reply( "degraded", "ok", "ok" ), 1.0 );
		if ( board.Shown ) failures.Add( "The same state came back after dismissing" );
		board.Heard( Reply( "down", "ok", "ok" ), 2.0 );
		if ( !board.Shown ) failures.Add( "A changed state stayed dismissed" );
		board.Dismiss();
		board.Heard( Reply( "ok", "ok", "ok" ), 3.0 );
		board.Heard( Reply( "down", "ok", "ok" ), 4.0 );
		if ( !board.Shown ) failures.Add( "The same trouble after a recovery stayed dismissed" );
	}
}
