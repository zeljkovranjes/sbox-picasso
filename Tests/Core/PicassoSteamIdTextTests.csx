/// <summary>Engine-free checks of <see cref="PicassoSteamIdText"/>: ids, profile links, names, matches.</summary>
public static class PicassoSteamIdTextTests
{
	public static List<string> Run()
	{
		var failures = new List<string>();
		Check( failures, "plain id", PicassoSteamIdText.Find( " 76561199542962865 " ) == "76561199542962865" );
		Check( failures, "profile link", PicassoSteamIdText.Find( "https://steamcommunity.com/profiles/76561199542962865/" ) == "76561199542962865" );
		Check( failures, "profile link no slash", PicassoSteamIdText.Find( "steamcommunity.com/profiles/76561199542962865" ) == "76561199542962865" );
		Check( failures, "vanity link", PicassoSteamIdText.Find( "https://steamcommunity.com/id/someone" ) == "" );
		Check( failures, "name", PicassoSteamIdText.Find( "Picasso Test" ) == "" );
		Check( failures, "short digits", PicassoSteamIdText.Find( "7656119954" ) == "" );
		Check( failures, "match", PicassoSteamIdText.MatchAt( "Picasso Test", "test" ) == 8 );
		Check( failures, "match start", PicassoSteamIdText.MatchAt( "Picasso Test", "PIC" ) == 0 );
		Check( failures, "no match", PicassoSteamIdText.MatchAt( "Picasso Test", "zz" ) == -1 );
		return failures;
	}

	static void Check( List<string> failures, string what, bool ok )
	{
		if ( !ok ) failures.Add( "SteamIdText: " + what );
	}
}
