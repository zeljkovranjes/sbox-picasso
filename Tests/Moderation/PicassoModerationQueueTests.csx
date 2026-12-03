/// <summary>
/// Engine-free checks of the moderation queue (<see cref="PicassoModerationQueue"/>, <see cref="PicassoModerationWords"/>,
/// <see cref="PicassoModerationAuto"/>): severity order, J/K moves held to the queue, removal keeping the pick's place,
/// the queue's state words and due times, the allowed words as typed, and the words (waits, refusals, dates, bans,
/// Steam ids).
/// </summary>
public static class PicassoModerationQueueTests
{
	public static List<string> Run()
	{
		var failures = new List<string>();
		var list = new List<PicassoModerationEntry>();
		list.Add( Entry( "a", "1 broken", 1, false, false ) );
		list.Add( Entry( "b", "3 offensive, 1 spam", 4, false, false ) );
		list.Add( Entry( "c", "5 spam", 5, true, false ) );
		list.Add( Entry( "d", "9 offensive", 9, false, true ) );
		list.Add( Entry( "e", "1 broken", 1, false, false ) );
		var queue = new PicassoModerationQueue();
		queue.Fill( list, true );
		Check( failures, "order " + Order( queue ), Order( queue ) == "cbaed" );
		Check( failures, "first picked", queue.Picked == 0 && queue.Current.TargetId == "c" );
		Check( failures, "K at the top stays", !queue.Move( -1 ) );
		Check( failures, "J moves", queue.Move( 1 ) && queue.Current.TargetId == "b" );
		queue.Move( 9 );
		Check( failures, "J held to the end", queue.Current.TargetId == "d" );
		queue.Remove( "d" );
		Check( failures, "removing the last picks the new last", queue.Current.TargetId == "e" );
		queue.Pick( 1 );
		queue.Remove( "b" );
		Check( failures, "removing the picked picks the next", queue.Current.TargetId == "a" );
		queue.Remove( "c" );
		Check( failures, "removing one above keeps the pick", queue.Current.TargetId == "a" );
		queue.Remove( "a" );
		queue.Remove( "e" );
		Check( failures, "empty", queue.Picked == -1 && queue.Current is null && !queue.Move( 1 ) );

		var review = new PicassoModerationEntry();
		review.Kind = PicassoModerationEntry.ReviewKind;
		review.Ref = "r1";
		review.Owner = "76561190000000001";
		Check( failures, "review target", review.TargetId == "r1" && review.Owner == "76561190000000001" && review.IsReview && !review.IsShare );

		var asSent = new PicassoModerationQueue();
		asSent.Fill( list, false );
		Check( failures, "denied keeps the server's order " + Order( asSent ), Order( asSent ) == "abcde" );
		asSent.Fill( null, false );
		Check( failures, "nothing sent", asSent.Current is null && asSent.Picked == -1 );

		var name = new PicassoModerationEntry();
		name.Kind = PicassoModerationEntry.NameKind;
		name.State = PicassoModerationEntry.PendingState;
		Check( failures, "manual name waits for you", PicassoModerationWords.StateLabel( name ) == "WAITS FOR YOU" );
		name.Due = 1000;
		Check( failures, "due name not checked", PicassoModerationWords.StateLabel( name ) == "NOT CHECKED YET" );
		name.State = PicassoModerationEntry.DeniedState;
		Check( failures, "denied", PicassoModerationWords.StateLabel( name ) == "DENIED" && name.Denied && !name.IsAuto );
		Check( failures, "due none", PicassoModerationWords.DueText( 0, 5000 ).StartsWith( "Waits for you" ) );
		Check( failures, "due past", PicassoModerationWords.DueText( 4000, 5000 ).Contains( "next run" ) );
		Check( failures, "due in 2 min " + PicassoModerationWords.DueText( 5000 + 61000, 5000 ), PicassoModerationWords.DueText( 5000 + 61000, 5000 ).Contains( "in 2 min" ) );
		Check( failures, "decided by", PicassoModerationWords.DecidedBy( "words" ) == "the word filter" && PicassoModerationWords.DecidedBy( "" ) == "" );
		Check( failures, "kind words", PicassoModerationWords.KindLabel( "name" ) == "DISPLAY NAME" && PicassoModerationWords.KindIcon( "reply" ) == "message" );
		Check( failures, "older server", PicassoModerationWords.QueueRefusal( "That request isn't valid." ) == PicassoModerationWords.NotUpdated );
		Check( failures, "refusal kept", PicassoModerationWords.QueueRefusal( "Only the admin can do that." ) == "Only the admin can do that." && PicassoModerationWords.QueueRefusal( "" ) != "" );
		// The server marks "waits for staff" with a due time far past any date: never formatted, never thrown on
		var manual = 8000000000000000L;
		Check( failures, "no date past 9999", PicassoModerationWords.TimeOf( manual ) == "" && PicassoModerationWords.DateOf( manual ) == "" && PicassoModerationWords.DateOf( -5 ) == "" );
		Check( failures, "far due waits for you", PicassoModerationWords.DueText( manual, 5000 ).StartsWith( "Waits for you" ) );
		var held = new PicassoModerationJev();
		held.State = "pending";
		held.ReviewAfter = manual;
		Check( failures, "far due in the review line " + PicassoModerationWords.JevLine( held ), PicassoModerationWords.JevLine( held ).EndsWith( "waiting for staff" ) );

		var words = PicassoModerationAuto.ParseAllow( " Scunthorpe \r\nclassic,assassin\nscunthorpe\na\ntwo words\n" + new string( 'x', 40 ) );
		Check( failures, "allow parsed " + string.Join( "|", words ), string.Join( "|", words ) == "scunthorpe|classic|assassin" );
		Check( failures, "allow text", PicassoModerationAuto.AllowText( words ) == "scunthorpe\nclassic\nassassin" && PicassoModerationAuto.AllowText( null ) == "" );
		var many = "";
		for ( int i = 0; i < 250; i++ ) many += "word" + i + "\n";
		Check( failures, "allow capped", PicassoModerationAuto.ParseAllow( many ).Count == PicassoModerationAuto.MostAllow );
		Check( failures, "allow empty", PicassoModerationAuto.ParseAllow( null ).Count == 0 );

		Check( failures, "wait 30s", PicassoModerationWords.WaitText( 30 ) == "Try again in 1 min" );
		Check( failures, "wait 61s", PicassoModerationWords.WaitText( 61 ) == "Try again in 2 min" );
		Check( failures, "refusal wait", PicassoModerationWords.Refusal( true, "x", 600 ) == "Try again in 10 min" );
		Check( failures, "refusal words", PicassoModerationWords.Refusal( true, "Only admins can do that.", 0 ) == "Only admins can do that." );
		Check( failures, "refusal nothing", PicassoModerationWords.Refusal( false, "", 0 ).StartsWith( "The server didn't answer" ) );
		Check( failures, "date " + PicassoModerationWords.DateOf( 1795000000000L ), PicassoModerationWords.DateOf( 1795000000000L ) == "2026-11-18" );
		Check( failures, "ban publish", PicassoModerationWords.BanText( "publish", 1795000000000L ) == "Banned from publishing until 2026-11-18" );
		Check( failures, "ban for good", PicassoModerationWords.BanText( "full", 0 ) == "Banned for good" );
		Check( failures, "no ban", PicassoModerationWords.BanText( "", 0 ) == "" );
		Check( failures, "pause until lifted", PicassoModerationWords.PauseText( -1, "" ) == "Publishing paused until lifted" );
		Check( failures, "ago", PicassoModerationWords.Ago( 0, 3 * 3600000L ) == "3h ago" );
		Check( failures, "steam id", PicassoModerationWords.IsSteamId( "76561199542962865" ) && !PicassoModerationWords.IsSteamId( "7656119954296286x" ) && !PicassoModerationWords.IsSteamId( "123" ) );
		Check( failures, "roles", PicassoModerationWords.RoleLabel( "admin" ) == "ADMIN" && PicassoModerationWords.RoleLabel( "moderator" ) == "MODERATOR" && PicassoModerationWords.RoleLabel( "" ) == "" && !PicassoModerationWords.IsStaff( "player" ) );
		Check( failures, "stars", PicassoModerationWords.Stars( 3 ) == "3 of 5 stars" && PicassoModerationWords.Stars( 9 ) == "5 of 5 stars" );
		Check( failures, "star icons", PicassoModerationWords.StarIcon( 2, 3 ) == "star-filled" && PicassoModerationWords.StarIcon( 3, 3 ) == "star-outline" );
		return failures;
	}

	static PicassoModerationEntry Entry( string id, string reasons, int reporters, bool held, bool deleted )
	{
		var entry = new PicassoModerationEntry();
		entry.Ref = id;
		entry.Share = new PicassoModerationShare();
		entry.Share.Id = id;
		entry.Share.Deleted = deleted;
		entry.State = held ? PicassoModerationEntry.HeldState : PicassoModerationEntry.ReportedState;
		entry.Reasons = reasons;
		entry.Reporters = reporters;
		return entry;
	}

	static string Order( PicassoModerationQueue queue )
	{
		var order = "";
		foreach ( var entry in queue.Entries ) order += entry.TargetId;
		return order;
	}

	static void Check( List<string> failures, string what, bool ok )
	{
		if ( !ok ) failures.Add( "ModerationQueue: " + what );
	}
}
