/// <summary>Engine-free checks of <see cref="PicassoModerationPages"/>: keyset cursors forward and back, the end, a reset.</summary>
public static class PicassoModerationPagesTests
{
	public static List<string> Run()
	{
		var failures = new List<string>();
		var pages = new PicassoModerationPages();
		Check( failures, "first cursor empty", pages.Cursor == "" && pages.Page == 0 && !pages.HasPrevious );
		Check( failures, "no next before an answer", !pages.Forward() );
		pages.Answered( "c2" );
		Check( failures, "has next", pages.HasNext );
		Check( failures, "forward", pages.Forward() && pages.Cursor == "c2" && pages.Page == 1 );
		pages.Answered( "c3" );
		pages.Forward();
		pages.Answered( "" );
		Check( failures, "end", !pages.HasNext && !pages.Forward() && pages.Cursor == "c3" );
		Check( failures, "back", pages.Back() && pages.Cursor == "c2" && !pages.HasNext );
		Check( failures, "back to first", pages.Back() && pages.Cursor == "" && !pages.Back() );
		pages.Answered( "x" );
		pages.Forward();
		pages.Reset();
		Check( failures, "reset", pages.Cursor == "" && pages.Page == 0 && !pages.HasNext );
		return failures;
	}

	static void Check( List<string> failures, string what, bool ok )
	{
		if ( !ok ) failures.Add( "ModerationPages: " + what );
	}
}
