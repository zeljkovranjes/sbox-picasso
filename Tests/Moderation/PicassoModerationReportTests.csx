/// <summary>
/// Engine-free checks of reports and the hold number (<see cref="PicassoModerationReportChoice"/>,
/// <see cref="PicassoModerationAuto"/>, <see cref="PicassoModerationWords.ReasonsText"/>): Other needs words, notes
/// are tidied and cut to the server's length, the reasons are the server's, the hold number stays in the server's
/// range, and the words follow the UI text rule.
/// </summary>
public static class PicassoModerationReportTests
{
	public static List<string> Run()
	{
		var failures = new List<string>();

		Check( failures, "reasons are the server's", string.Join( ",", PicassoModerationReportChoice.Reasons() ) == "spam,offensive,stolen,broken,other" );
		Check( failures, "nothing picked", PicassoModerationReportChoice.Of( "", "words" ) is null && PicassoModerationReportChoice.Missing( "", "" ) != "" );
		Check( failures, "unknown reason", PicassoModerationReportChoice.Of( "rude", "" ) is null );
		Check( failures, "other needs words", PicassoModerationReportChoice.Of( "other", "  \n " ) is null );
		var spam = PicassoModerationReportChoice.Of( "spam", "" );
		Check( failures, "spam alone", spam is not null && spam.Reason == "spam" && spam.Note == "" );
		var other = PicassoModerationReportChoice.Of( "other", "  Copied   from\nmy outfit\t " );
		Check( failures, "note tidied '" + (other is null ? "" : other.Note) + "'", other is not null && other.Note == "Copied from my outfit" );
		var longNote = PicassoModerationReportChoice.TidyNote( new string( 'x', 150 ) + " " + new string( 'y', 150 ) );
		Check( failures, "note cut " + longNote.Length, longNote.Length == PicassoModerationReportChoice.MostNote );

		Check( failures, "hold in range", PicassoModerationAuto.HoldOf( 0f ) == 1 && PicassoModerationAuto.HoldOf( 2.6f ) == 3 && PicassoModerationAuto.HoldOf( 99f ) == 50 );
		Check( failures, "hold words", PicassoModerationAuto.HoldWords( 1 ).StartsWith( "One report" ) && PicassoModerationAuto.HoldWords( 0 ).StartsWith( "3 players" ) );
		Check( failures, "reasons text " + PicassoModerationWords.ReasonsText( "2 stolen, 1 other" ), PicassoModerationWords.ReasonsText( "2 stolen, 1 other" ) == "2 stolen work, 1 other" && PicassoModerationWords.ReasonsText( "" ) == "" );
		Check( failures, "player kind", PicassoModerationWords.KindLabel( "player" ) == "PLAYER" && PicassoModerationWords.KindIcon( "player" ) == "person" );

		foreach ( var reason in PicassoModerationReportChoice.Reasons() )
		{
			Words( failures, "label " + reason, PicassoModerationReportChoice.Label( reason ) );
			Words( failures, "hint " + reason, PicassoModerationReportChoice.Hint( reason ) );
		}
		Words( failures, "missing", PicassoModerationReportChoice.Missing( "other", "" ) );
		Words( failures, "hold words", PicassoModerationAuto.HoldWords( 5 ) );
		return failures;
	}

	static void Words( List<string> failures, string what, string text )
	{
		if ( string.IsNullOrEmpty( text ) ) failures.Add( "ModerationReport: " + what + " is empty" );
		foreach ( var c in PicassoUiTextTests.Banned )
			if ( text.IndexOf( c ) >= 0 ) failures.Add( "ModerationReport: " + what + " has a banned character" );
	}

	static void Check( List<string> failures, string what, bool ok )
	{
		if ( !ok ) failures.Add( "ModerationReport: " + what );
	}
}
