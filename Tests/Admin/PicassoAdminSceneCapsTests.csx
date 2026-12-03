/// <summary>
/// Engine-free checks of the world editor limits (<see cref="PicassoAdminSceneCaps"/>, <see cref="PicassoServerRules"/>):
/// the server's limits, one player's own outranking them kind by kind, Unlimited, the host's none, giving a player the
/// server's again (an empty override goes), unknown kinds, and limits read from the network held in bounds.
/// </summary>
public static class PicassoAdminSceneCapsTests
{
	const string Player = "76561190000000001";

	public static List<string> Run()
	{
		var failures = new List<string>();
		var rules = new PicassoServerRules();
		Check( failures, "default props", rules.SceneCap( PicassoAdminSceneCaps.PropsKind, Player, false ) == 60 );
		Check( failures, "host none", rules.SceneCap( PicassoAdminSceneCaps.PropsKind, Player, true ) == PicassoAdminSceneCaps.Unlimited );

		Check( failures, "server set", rules.SceneCaps.Set( PicassoAdminSceneCaps.LightsKind, 4, false ) && rules.SceneCap( PicassoAdminSceneCaps.LightsKind, Player, false ) == 4 );
		Check( failures, "same again changes nothing", !rules.SceneCaps.Set( PicassoAdminSceneCaps.LightsKind, 4, false ) );
		Check( failures, "unknown kind", !rules.SceneCaps.Set( "rockets", 4, false ) && rules.SceneCaps.Get( "rockets" ) == PicassoAdminSceneCaps.Unset );

		Check( failures, "own set", rules.SetSceneCapFor( Player, "Tester", PicassoAdminSceneCaps.PropsKind, PicassoAdminSceneCaps.Unlimited ) );
		Check( failures, "own outranks", rules.SceneCap( PicassoAdminSceneCaps.PropsKind, Player, false ) == PicassoAdminSceneCaps.Unlimited );
		Check( failures, "other kinds follow the server", rules.SceneCap( PicassoAdminSceneCaps.LightsKind, Player, false ) == 4 );
		Check( failures, "others follow the server", rules.SceneCap( PicassoAdminSceneCaps.PropsKind, "76561190000000002", false ) == 60 );
		Check( failures, "one override", rules.SceneOverrides.Count == 1 );

		Check( failures, "back to the server's", rules.SetSceneCapFor( Player, "Tester", PicassoAdminSceneCaps.PropsKind, PicassoAdminSceneCaps.Unset ) );
		Check( failures, "empty override goes", rules.SceneOverrides.Count == 0 && rules.SceneCap( PicassoAdminSceneCaps.PropsKind, Player, false ) == 60 );
		Check( failures, "clearing nothing", !rules.SetSceneCapFor( Player, "Tester", PicassoAdminSceneCaps.NpcsKind, PicassoAdminSceneCaps.Unset ) && rules.SceneOverrides.Count == 0 );
		Check( failures, "no player", !rules.SetSceneCapFor( "", "", PicassoAdminSceneCaps.NpcsKind, 3 ) );

		// From the network: anything may come
		var sent = new PicassoServerRules();
		sent.SceneCaps.Props = 99999;
		sent.SceneCaps.Npcs = -7;
		var bad = new PicassoAdminSceneOverride();
		bad.Player = Player;
		bad.Caps.Paint = -5;
		sent.SceneOverrides.Add( bad );
		sent.SceneOverrides.Add( null );
		var blank = new PicassoAdminSceneOverride();
		blank.Player = "76561190000000003";
		sent.SceneOverrides.Add( blank );
		sent.Tidy();
		Check( failures, "most held", sent.SceneCaps.Props == PicassoAdminSceneCaps.Most );
		Check( failures, "below unset held to 0 for the server's", sent.SceneCaps.Npcs == 0 );
		Check( failures, "bad and blank overrides go " + sent.SceneOverrides.Count, sent.SceneOverrides.Count == 0 );
		return failures;
	}

	static void Check( List<string> failures, string what, bool ok )
	{
		if ( !ok ) failures.Add( "AdminSceneCaps: " + what );
	}
}
