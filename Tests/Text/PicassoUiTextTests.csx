/// <summary>
/// Engine-free check of the owner's UI text rule: player-facing words never contain dot characters used as separators
/// or bullets, em dashes or en dashes. Runs the word tables the tests can reach over sample inputs.
/// </summary>
public static class PicassoUiTextTests
{
	/// <summary>Middle dot, bullet, bullet operator, dot operator, hyphenation point, black circle, em dash, en dash.</summary>
	public static readonly string Banned = "\u00B7\u2022\u2219\u22C5\u2027\u25CF\u2014\u2013";

	public static List<string> Run()
	{
		var failures = new List<string>();

		var notice = new PicassoInboxItem();
		notice.Kind = "notice";
		notice.Type = "strike";
		Check( failures, "inbox label", PicassoInboxWords.Label( notice ) );
		Check( failures, "inbox body", PicassoInboxWords.Body( notice ) );
		Check( failures, "inbox caps", PicassoInboxWords.Caps( 12, 500, 3 ) );
		Check( failures, "inbox caps one", PicassoInboxWords.Caps( 12, 500, 1 ) );
		Check( failures, "inbox caps none", PicassoInboxWords.Caps( 12, 500, 0 ) );

		var jev = new PicassoModerationJev();
		jev.Model = "jev-1.14.0";
		jev.State = "held";
		jev.ReviewedBy = "staff";
		Check( failures, "jev line", PicassoModerationWords.JevLine( jev ) );
		Check( failures, "jev line empty", PicassoModerationWords.JevLine( new PicassoModerationJev() ) );
		Check( failures, "ban", PicassoModerationWords.BanText( "publish", 1790000000000L ) );
		Check( failures, "pause", PicassoModerationWords.PauseText( -1, "spam" ) );
		Check( failures, "wait", PicassoModerationWords.WaitText( 90 ) );
		Check( failures, "refusal", PicassoModerationWords.Refusal( false, "", 0 ) );
		Check( failures, "ago", PicassoModerationWords.Ago( 0, 7200000L ) );
		foreach ( var days in PicassoModerationWords.Durations() ) Check( failures, "duration " + days, PicassoModerationWords.DurationLabel( days ) );
		foreach ( var kind in new string[] { "outfit", "skin", "effect", "review", "" } ) Check( failures, "kind " + kind, PicassoModerationWords.KindLabel( kind ) );
		Check( failures, "stars", PicassoModerationWords.Stars( 3 ) );

		var target = new PicassoPaintTarget();
		target.Title = "Physgun";
		target.Part = "Front";
		Check( failures, "paint target", target.Label() );

		var keys = new PicassoCloudKeys();
		foreach ( var url in new string[] { "", "http://localhost:8080/sbox/picasso", "https://other.example:8443/picasso", "not a url" } )
			Check( failures, "server chip " + url, keys.ServerChip( url ) );

		foreach ( var section in PicassoHistoryWords.Sections() ) Check( failures, "history section " + section, PicassoHistoryWords.Title( section ) );
		foreach ( var text in new string[] { PicassoHistoryWords.Empty, PicassoHistoryWords.Cleared, PicassoHistoryWords.AlreadyOriginal, PicassoHistoryWords.UndoneAll, PicassoHistoryWords.Wait, PicassoHistoryWords.ModelStuck, PicassoHistoryWords.OtherCharacter } )
			Check( failures, "history", text );
		foreach ( var kind in new string[] { "worn", "effect", "removed", "model", "stickers-body", "stickers-weapons", "paint", "face", "hidden" } )
			Check( failures, "history done " + kind, PicassoHistoryWords.Done( kind, "Gas mask" ) );
		var hiddenRow = PicassoHistoryWords.HiddenPart( "Tactical helmet", "tactical_helmet_lense" );
		Check( failures, "history hidden part", hiddenRow );
		Check( failures, "history hidden part shown", PicassoHistoryWords.Done( "hidden", hiddenRow ) );
		Check( failures, "history cleared with", PicassoHistoryWords.ClearedWith( "Your model didn't come off" ) );
		Check( failures, "history count", PicassoHistoryWords.Count( 3, "sticker", "stickers" ) );
		if ( PicassoHistoryWords.NameOfPath( "models/citizen_clothes/hat/gas_mask/gas_mask.clothing" ) != "Gas mask" ) failures.Add( "History: a clothing path should read as its name" );
		if ( PicassoHistoryWords.SectionOf( PicassoHistoryWords.ViewModel ) != PicassoHistoryWords.Weapons ) failures.Add( "History: the view model shows under Weapons" );

		return failures;
	}

	/// <summary>Whether <paramref name="text"/> holds any banned character.</summary>
	public static bool Clean( string text ) => text is null || text.IndexOfAny( Banned.ToCharArray() ) < 0;

	static void Check( List<string> failures, string what, string text )
	{
		if ( !Clean( text ) ) failures.Add( "UiText: " + what + " has a dot or dash character: " + text );
	}
}
