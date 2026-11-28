/// <summary>
/// Engine-free checks of <see cref="PicassoModelsMountScans"/>, <see cref="PicassoModelsMountScan"/> and
/// <see cref="PicassoModelsMountOwners"/>: a kept scan is used for the same model counts (its own and its owners'),
/// started again for another count or other rules, bodies and rejections are kept by kind, the caps hold, and a path
/// belongs to the first game that has it.
/// </summary>
public static class PicassoModelsMountScanTests
{
	public static List<string> Run()
	{
		var f = new List<string>();
		var scans = new PicassoModelsMountScans();
		var hl2 = scans.For( "hl2", 5000, 0 );
		hl2.Engine = "source1";
		hl2.Keep( "mount://hl2/models/humans/group01/male_07.mdl.vmdl", "Human" );
		hl2.Keep( "mount://hl2/models/crow.mdl.vmdl", "Bird" );
		hl2.Keep( "mount://hl2/models/props_c17/chair02a.mdl.vmdl", "NotBody" );
		hl2.Complete = true;
		Check( f, hl2.Bodies.Count == 2 && hl2.Rejected.Count == 1 && hl2.Classified == 3, "bodies and rejections kept apart" );
		Check( f, hl2.Humans == 1 && hl2.Birds == 1 && hl2.Animals == 0, "counted by kind" );
		Check( f, PicassoModelsMountScan.PathOf( hl2.Bodies[0] ) == "mount://hl2/models/humans/group01/male_07.mdl.vmdl", "a body's path" );
		Check( f, PicassoModelsMountScan.KindOf( hl2.Bodies[1] ) == "Bird", "a body's kind" );
		Check( f, scans.For( "hl2", 5000, 0 ).Complete && scans.BodiesOf( "hl2" ) == 2, "the same count keeps the scan" );
		Check( f, !scans.For( "hl2", 5001, 0 ).Complete && scans.BodiesOf( "hl2" ) == 0, "another count scans again" );
		Check( f, scans.Games.Count == 1, "one scan per game" );

		var css = scans.For( "css", 1868, 1868 );
		css.Complete = true;
		Check( f, scans.For( "css", 1868, 1868 ).Complete, "the same owners' count keeps the scan" );
		Check( f, !scans.For( "css", 1868, 0 ).Complete, "owners that changed scan it again" );

		var old = scans.For( "gmod", 100, 0 );
		old.Keep( "mount://gmod/models/player/alyx.mdl.vmdl", "Human" );
		old.Complete = true;
		old.Rules = PicassoModelsMountScans.RulesVersion - 1;
		Check( f, scans.BodiesOf( "gmod" ) == 0, "a scan under older rules counts nothing" );
		Check( f, !scans.For( "gmod", 100, 0 ).Complete, "a scan under older rules is made again" );

		var many = new PicassoModelsMountScans();
		for ( int i = 0; i < PicassoModelsMountScans.MostGames + 5; i++ ) many.For( "game" + i, i, 0 );
		Check( f, many.Games.Count == PicassoModelsMountScans.MostGames, "at most MostGames games" );
		many.Games.Add( null );
		many.Tidy();
		Check( f, many.Games.Count == PicassoModelsMountScans.MostGames, "Tidy drops a null game" );
		Check( f, hl2.Summary().Contains( "humans" ) && hl2.Summary().Contains( "p99" ), "the report line" );

		// Who owns a path: HL2's files are HL2's, CS:S's player models CS:S's, even when another game's mount lists them
		Check( f, string.Join( ",", PicassoModelsMountOwners.Before( "css" ) ) == "hl2", "CS:S's base is HL2" );
		Check( f, string.Join( ",", PicassoModelsMountOwners.Before( "gmod" ) ) == "hl2,css", "Garry's Mod carries HL2's and CS:S's files" );
		Check( f, PicassoModelsMountOwners.Before( "hl2" ).Length == 0, "HL2 owns all it lists" );
		Check( f, PicassoModelsMountOwners.Before( "" ).Length == 0 && PicassoModelsMountOwners.Before( null ).Length == 0, "no game owns nothing" );
		Check( f, PicassoModelsMountOwners.Inside( "mount://css/Models/Humans/Group03m/Male_09.mdl.vmdl" ) == "models/humans/group03m/male_09.mdl.vmdl", "a path inside its game" );
		Check( f, PicassoModelsMountOwners.Inside( "mount://hl2/models/humans/group03m/male_09.mdl.vmdl" ) == PicassoModelsMountOwners.Inside( "mount://css/models/humans/group03m/male_09.mdl.vmdl" ), "the same file in two games compares equal" );
		Check( f, PicassoModelsMountOwners.GameOf( "mount://gmod/models/player/ct_urban.mdl.vmdl" ) == "gmod" && PicassoModelsMountOwners.GameOf( "models/citizen/citizen.vmdl" ) == "", "a path's game" );
		var words = PicassoModelsMountOwners.OnlyOwners( "Counter-Strike: Source", new List<string> { "Half-Life 2" } );
		Check( f, words.Contains( "Half-Life 2" ) && words.Contains( "Counter-Strike: Source" ) && !words.Contains( "—" ) && !words.Contains( "·" ), "the words for a game with only its base: " + words );
		return f;
	}

	static void Check( List<string> failures, bool ok, string what )
	{
		if ( !ok ) failures.Add( "PicassoModelsMountScan: " + what );
	}
}
