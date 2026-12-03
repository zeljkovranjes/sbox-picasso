/// <summary>Engine-free checks of <see cref="PicassoInboxWords"/>: marks per type, labels, bodies, caps, badge, refresh rule.</summary>
public static class PicassoInboxWordsTests
{
	public static List<string> Run()
	{
		var failures = new List<string>();
		Check( failures, "ban mark", PicassoInboxWords.Mark( Item( "notice", "ban" ) ) == "ban" );
		Check( failures, "strike mark", PicassoInboxWords.Mark( Item( "notice", "strike" ) ) == "strike" );
		Check( failures, "upvotes mark", PicassoInboxWords.Mark( Item( "notice", "upvotes" ) ) == "vote-up" );
		Check( failures, "review mark", PicassoInboxWords.Mark( Item( "notice", "review" ) ) == "star" );
		Check( failures, "message mark", PicassoInboxWords.Mark( Item( "message", "message" ) ) == "message" );
		Check( failures, "unknown mark", PicassoInboxWords.Mark( Item( "notice", "zzz" ) ) == "inbox" );
		var staff = Item( "message", "message" );
		staff.FromRole = "moderator";
		Check( failures, "moderator label", PicassoInboxWords.Label( staff ) == "MODERATOR" );
		Check( failures, "notice label", PicassoInboxWords.Label( Item( "notice", "strike" ) ) == "NOTICE: STRIKE" );
		Check( failures, "denied label", PicassoInboxWords.Label( Item( "notice", "denied" ) ) == "NOT APPROVED" );
		Check( failures, "denied mark", PicassoInboxWords.Mark( Item( "notice", "denied" ) ) == "ban" );
		Check( failures, "lift mark", PicassoInboxWords.Mark( Item( "notice", "lift" ) ) == "unlock" );
		var up = Item( "notice", "upvotes" );
		up.ShareName = "Gold Physgun";
		up.Stars = 4;
		Check( failures, "upvotes body", PicassoInboxWords.Body( up ) == "Gold Physgun got 4 upvotes today" );
		up.Share = "abc";
		Check( failures, "opens share", PicassoInboxWords.OpensShare( up ) && !PicassoInboxWords.OpensShare( Item( "notice", "ban" ) ) );
		var review = Item( "notice", "review" );
		review.FromName = "Ann";
		review.Stars = 2;
		review.Text = "Nice";
		Check( failures, "review body", PicassoInboxWords.Body( review ) == "Ann gave 2 of 5 stars: Nice" );
		Check( failures, "caps", PicassoInboxWords.Caps( 12, 500, 3 ) == "12 / 500 characters. You can send 3 more replies today" );
		Check( failures, "caps one", PicassoInboxWords.Caps( 0, 500, 1 ).EndsWith( "1 more reply today" ) );
		Check( failures, "caps none", PicassoInboxWords.Caps( 0, 500, 0 ).EndsWith( "No replies left today" ) );
		Check( failures, "badge", PicassoInboxWords.Badge( 0 ) == "" && PicassoInboxWords.Badge( 7 ) == "7" && PicassoInboxWords.Badge( 120 ) == "99+" );
		Check( failures, "refresh first", PicassoInboxWords.OpenRefreshDue( 5.0, -1.0 ) );
		Check( failures, "refresh soon", !PicassoInboxWords.OpenRefreshDue( 20.0, 5.0 ) );
		Check( failures, "refresh later", PicassoInboxWords.OpenRefreshDue( 40.0, 5.0 ) );
		return failures;
	}

	static PicassoInboxItem Item( string kind, string type )
	{
		var item = new PicassoInboxItem();
		item.Kind = kind;
		item.Type = type;
		return item;
	}

	static void Check( List<string> failures, string what, bool ok )
	{
		if ( !ok ) failures.Add( "InboxWords: " + what );
	}
}
