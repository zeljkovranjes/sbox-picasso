/// <summary>
/// Engine-free checks of <see cref="PicassoModelPaths"/> and the lists it migrates: old mount paths of Source games
/// move to ".mdl.vmdl", gone ones drop out of recents, favourites and the server's model rules, and nothing that can't
/// be told is touched. <see cref="Run"/> returns the failures.
/// </summary>
public static class PicassoModelPathsTests
{
	const string Old07 = "mount://hl2/models/humans/group01/male_07.vmdl";
	const string New07 = "mount://hl2/models/humans/group01/male_07.mdl.vmdl";
	const string Old01 = "mount://hl2/models/humans/group01/male_01.vmdl";
	const string New01 = "mount://hl2/models/humans/group01/male_01.mdl.vmdl";

	public static List<string> Run()
	{
		var failures = new List<string>();
		Paths( failures );
		Picks( failures );
		Rules( failures );
		return failures;
	}

	static PicassoModelsMountScans Scans( bool complete )
	{
		var scans = new PicassoModelsMountScans();
		var hl2 = new PicassoModelsMountScan();
		hl2.Game = "hl2";
		hl2.Complete = complete;
		hl2.Keep( New07, "Human" );
		hl2.Keep( "mount://hl2/models/props/crate.mdl.vmdl", "NotBody" );
		scans.Games.Add( hl2 );
		var s2 = new PicassoModelsMountScan();
		s2.Game = "s2game";
		s2.Complete = true;
		s2.Keep( "mount://s2game/models/hero.vmdl", "Human" );
		scans.Games.Add( s2 );
		return scans;
	}

	static void Check( List<string> failures, string what, string got, string want )
	{
		if ( got != want ) failures.Add( "Paths: " + what + " gave '" + got + "', not '" + want + "'" );
	}

	static void Paths( List<string> failures )
	{
		var done = Scans( true );
		var going = Scans( false );
		Check( failures, "a game path", PicassoModelPaths.Current( "models/citizen/citizen.vmdl", done ), "models/citizen/citizen.vmdl" );
		Check( failures, "a game never scanned", PicassoModelPaths.Current( "mount://css/models/player/t.vmdl", done ), "mount://css/models/player/t.vmdl" );
		Check( failures, "today's path", PicassoModelPaths.Current( New07, done ), New07 );
		Check( failures, "an old path the scan has", PicassoModelPaths.Current( Old07, done ), New07 );
		Check( failures, "an old path, scan unfinished", PicassoModelPaths.Current( Old01, going ), New01 );
		Check( failures, "an old path, scan finished without it", PicassoModelPaths.Current( Old01, done ), "" );
		Check( failures, "a game whose models end in .vmdl", PicassoModelPaths.Current( "mount://s2game/models/villain.vmdl", done ), "mount://s2game/models/villain.vmdl" );
		Check( failures, "no scans", PicassoModelPaths.Current( Old07, null ), Old07 );
	}

	static PicassoModelEntry Mount( string path )
	{
		var entry = new PicassoModelEntry();
		entry.Source = PicassoModelChoice.Mount;
		entry.Model = path;
		entry.Game = "hl2";
		entry.Thumb = "thumb:" + path;
		return entry;
	}

	static void Picks( List<string> failures )
	{
		var scans = Scans( true );
		System.Func<string, string> current = p => PicassoModelPaths.Current( p, scans );
		var picks = new PicassoModelPicks();
		picks.Recent.Add( Mount( New07 ) );
		picks.Recent.Add( Mount( Old07 ) );
		picks.Recent.Add( Mount( Old01 ) );
		picks.Favourites.Add( Mount( Old07 ) );
		picks.Current = Mount( Old07 );
		if ( !picks.Migrate( current ) ) failures.Add( "Picks: nothing changed" );
		if ( picks.Recent.Count != 1 || picks.Recent[0].Model != New07 ) failures.Add( "Picks: recents should be just today's male_07, are " + picks.Recent.Count );
		if ( picks.Favourites.Count != 1 || picks.Favourites[0].Model != New07 || picks.Favourites[0].Thumb != "thumb:" + New07 ) failures.Add( "Picks: the favourite didn't move with its picture" );
		if ( picks.Current is null || picks.Current.Model != New07 ) failures.Add( "Picks: the worn model didn't move" );
		if ( picks.Migrate( current ) ) failures.Add( "Picks: a second pass changed something" );
	}

	static PicassoAdminModelRule Rule( string path )
	{
		var rule = new PicassoAdminModelRule();
		rule.Kind = "model";
		rule.Key = path;
		return rule;
	}

	static void Rules( List<string> failures )
	{
		var scans = Scans( true );
		System.Func<string, string> current = p => PicassoModelPaths.Current( p, scans );
		var rules = new PicassoAdminModelRules();
		rules.Bans.Add( Rule( Old07 ) );
		rules.Bans.Add( Rule( Old01 ) );
		rules.Allowed.Add( Rule( New07 ) );
		rules.Allowed.Add( Rule( Old07 ) );
		if ( !rules.Migrate( current ) ) failures.Add( "Rules: nothing changed" );
		if ( rules.Bans.Count != 1 || rules.Bans[0].Key != New07 ) failures.Add( "Rules: the bans should be today's male_07 only, are " + rules.Bans.Count );
		if ( rules.Allowed.Count != 1 || rules.Allowed[0].Key != New07 ) failures.Add( "Rules: the allowed list kept a copy, " + rules.Allowed.Count );
	}
}
