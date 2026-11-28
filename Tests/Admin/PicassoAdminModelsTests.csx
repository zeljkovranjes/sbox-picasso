/// <summary>
/// Engine-free checks of the server's player-model rules and forced characters: strict keys (no URLs, no ".."),
/// bans by game, model, package, organisation and tag, the modes, animals and birds, the default citizen always
/// allowed, tidying what comes from the network, and forces (per player outranks everyone, leaving ends it).
/// <see cref="Run"/> returns the failures.
/// </summary>
public static class PicassoAdminModelsTests
{
	public static List<string> Run()
	{
		var failures = new List<string>();
		Keys( failures );
		Bans( failures );
		Modes( failures );
		Tidying( failures );
		Forces( failures );
		return failures;
	}

	static void Keys( List<string> failures )
	{
		if ( !PicassoAdminModelRule.Valid( PicassoAdminModelRule.Game, "hl2" ) ) failures.Add( "hl2 wasn't a game" );
		if ( PicassoAdminModelRule.Valid( PicassoAdminModelRule.Game, "hl 2" ) ) failures.Add( "A game with a space was taken" );
		if ( !PicassoAdminModelRule.Valid( PicassoAdminModelRule.Workshop, "facepunch.boxer" ) ) failures.Add( "A package ident was refused" );
		if ( PicassoAdminModelRule.Valid( PicassoAdminModelRule.Workshop, "https://sbox.game/facepunch/boxer" ) ) failures.Add( "A URL was taken as a package" );
		if ( PicassoAdminModelRule.Valid( PicassoAdminModelRule.Workshop, "a.b.c" ) ) failures.Add( "Two dots were taken as a package" );
		if ( !PicassoAdminModelRule.Valid( PicassoAdminModelRule.Model, "mount://hl2/models/humans/group01/male_01.mdl.vmdl" ) ) failures.Add( "A mount path was refused" );
		if ( !PicassoAdminModelRule.Valid( PicassoAdminModelRule.Model, "models/citizen/citizen.vmdl" ) ) failures.Add( "A game path was refused" );
		if ( PicassoAdminModelRule.Valid( PicassoAdminModelRule.Model, "mount://hl2/../secret.vmdl" ) ) failures.Add( "A path with .. was taken" );
		if ( PicassoAdminModelRule.Valid( PicassoAdminModelRule.Model, "http://evil/x.vmdl" ) ) failures.Add( "An http path was taken" );
		if ( PicassoAdminModelRule.Valid( PicassoAdminModelRule.Model, "models\\x.vmdl" ) ) failures.Add( "A backslash path was taken" );
		if ( PicassoAdminModelRule.Valid( PicassoAdminModelRule.Model, "/models/x.vmdl" ) ) failures.Add( "A rooted path was taken" );
		if ( PicassoAdminModelRule.Valid( PicassoAdminModelRule.Model, "models/x.png" ) ) failures.Add( "A picture was taken as a model" );
		if ( PicassoAdminModelRule.Valid( "nonsense", "hl2" ) ) failures.Add( "An unknown kind was taken" );
		if ( PicassoAdminModelRule.Normal( PicassoAdminModelRule.Game, "  HL2 " ) != "hl2" ) failures.Add( "A key wasn't trimmed and lowered" );
		if ( PicassoAdminModelRule.GameOf( "mount://css/models/x.vmdl" ) != "css" ) failures.Add( "GameOf misread a mount path" );
		if ( PicassoAdminModelRule.OrgOf( "facepunch.boxer" ) != "facepunch" ) failures.Add( "OrgOf misread an ident" );
	}

	static PicassoAdminModelRule Rule( string kind, string key, string title, string reason )
	{
		var rule = new PicassoAdminModelRule();
		rule.Kind = kind;
		rule.Key = key;
		rule.Title = title;
		rule.Reason = reason;
		return rule;
	}

	static void Bans( List<string> failures )
	{
		var rules = new PicassoAdminModelRules();
		var alyx = "mount://hl2/models/alyx.mdl.vmdl";
		if ( rules.Refusal( "mount", "", alyx, "Human", "" ) != "" ) failures.Add( "A model was refused with no rules" );
		if ( rules.Limits ) failures.Add( "Empty rules said they limit" );

		if ( !rules.Ban( Rule( PicassoAdminModelRule.Game, "HL2", "Half-Life 2", "" ) ) ) failures.Add( "Banning a game failed" );
		var words = rules.Refusal( "mount", "", "mount://HL2/models/Alyx.mdl.vmdl", "Human", "" );
		if ( words != "The server owner turned off Half-Life 2." ) failures.Add( "A banned game's model said: " + words );
		if ( rules.Refusal( "mount", "", "mount://css/models/player/ct_urban.mdl.vmdl", "Human", "" ) != "" ) failures.Add( "Another game was refused" );
		if ( rules.Refusal( "default", "", "", "", "" ) != "" ) failures.Add( "The default citizen was refused" );
		if ( !rules.Unban( PicassoAdminModelRule.Game, "hl2" ) || rules.Refusal( "mount", "", alyx, "Human", "" ) != "" ) failures.Add( "Unbanning the game didn't give it back" );

		rules.Ban( Rule( PicassoAdminModelRule.Model, alyx, "Alyx", "Not here" ) );
		if ( rules.Refusal( "mount", "", alyx, "Human", "" ) != "The server owner turned off Alyx: Not here." ) failures.Add( "A banned model's reason was missing" );
		if ( rules.Refusal( "mount", "", "mount://hl2/models/barney.mdl.vmdl", "Human", "" ) != "" ) failures.Add( "Banning one model took another" );

		rules.Ban( Rule( PicassoAdminModelRule.Workshop, "facepunch.boxer", "Boxer", "" ) );
		if ( rules.Refusal( "workshop", "Facepunch.Boxer", "models/boxer.vmdl", "", "" ) == "" ) failures.Add( "A banned package was allowed" );
		if ( rules.Refusal( "workshop", "facepunch.other", "models/other.vmdl", "", "" ) != "" ) failures.Add( "Banning a package took its organisation" );

		rules.Ban( Rule( PicassoAdminModelRule.Org, "badorg", "", "" ) );
		if ( rules.Refusal( "workshop", "badorg.thing", "", "", "" ) != "The server owner turned off badorg." ) failures.Add( "A banned organisation's package was allowed or misworded" );

		rules.Ban( Rule( PicassoAdminModelRule.Tag, "anime", "", "" ) );
		if ( rules.Refusal( "workshop", "good.one", "", "", "playermodel, Anime" ) == "" ) failures.Add( "A banned tag was allowed" );
		if ( rules.Refusal( "workshop", "good.one", "", "", "playermodel" ) != "" ) failures.Add( "An untagged package was refused" );

		// The same thing again replaces (one rule a thing), and an invalid key is refused
		rules.Ban( Rule( PicassoAdminModelRule.Tag, "ANIME", "", "again" ) );
		var tags = 0;
		foreach ( var rule in rules.Bans )
			if ( rule.Kind == PicassoAdminModelRule.Tag ) tags++;
		if ( tags != 1 ) failures.Add( "A second ban of the same tag was added" );
		if ( rules.Ban( Rule( PicassoAdminModelRule.Workshop, "https://x.y/z", "", "" ) ) ) failures.Add( "A URL was banned as a package" );
		if ( rules.BanOf( PicassoAdminModelRule.Org, "BadOrg" ) is null ) failures.Add( "BanOf didn't find the organisation" );
	}

	static void Modes( List<string> failures )
	{
		var rules = new PicassoAdminModelRules();
		var hl2 = "mount://hl2/models/alyx.mdl.vmdl";
		rules.SetMode( PicassoAdminModelRules.OnlyWorkshop );
		if ( rules.Refusal( "mount", "", hl2, "Human", "" ) == "" ) failures.Add( "Only sbox.game allowed a mount" );
		if ( rules.Refusal( "workshop", "a.b", "", "Human", "" ) != "" ) failures.Add( "Only sbox.game refused a package" );
		rules.SetMode( PicassoAdminModelRules.OnlyMounts );
		if ( rules.Refusal( "workshop", "a.b", "", "Human", "" ) == "" ) failures.Add( "Only games allowed a package" );
		if ( rules.Refusal( "mount", "", hl2, "Human", "" ) != "" ) failures.Add( "Only games refused a mount" );
		rules.SetMode( PicassoAdminModelRules.OnlyListed );
		if ( rules.Refusal( "mount", "", hl2, "Human", "" ) == "" ) failures.Add( "Only listed allowed an unlisted model" );
		rules.Allow( Rule( PicassoAdminModelRule.Game, "hl2", "Half-Life 2", "" ) );
		if ( rules.Refusal( "mount", "", hl2, "Human", "" ) != "" ) failures.Add( "A listed game's model was refused" );
		if ( rules.Refusal( "default", "", "", "", "" ) != "" ) failures.Add( "Only listed refused the default citizen" );
		// A ban outranks the list
		rules.Ban( Rule( PicassoAdminModelRule.Model, hl2, "Alyx", "" ) );
		if ( rules.Refusal( "mount", "", hl2, "Human", "" ) == "" ) failures.Add( "A banned model on a listed game was allowed" );
		if ( rules.SetMode( "nonsense" ) || rules.Mode != PicassoAdminModelRules.OnlyListed ) failures.Add( "An unknown mode was taken" );

		var animals = new PicassoAdminModelRules();
		animals.Animals = false;
		if ( animals.Refusal( "mount", "", "mount://hl2/models/dog.mdl.vmdl", "Animal", "" ) != "The server owner turned off animal models." ) failures.Add( "Animals off allowed a dog" );
		if ( animals.Refusal( "mount", "", "mount://hl2/models/crow.mdl.vmdl", "Bird", "" ) != "" ) failures.Add( "Animals off took birds" );
		if ( animals.Refusal( "mount", "", "mount://hl2/models/dog.mdl.vmdl", "", "" ) != "" ) failures.Add( "A model not read yet was refused as an animal" );
		animals.Birds = false;
		if ( animals.Refusal( "mount", "", "mount://hl2/models/crow.mdl.vmdl", "Bird", "" ) == "" ) failures.Add( "Birds off allowed a crow" );
	}

	static void Tidying( List<string> failures )
	{
		var rules = new PicassoServerRules();
		rules.Models = null;
		rules.Tidy();
		if ( rules.Models is null ) failures.Add( "Tidy left the model rules out" );

		var sent = new PicassoAdminModelRules();
		sent.Mode = "evil";
		sent.Bans.Add( Rule( PicassoAdminModelRule.Game, "HL2", "Half-Life 2", "" ) );
		sent.Bans.Add( Rule( PicassoAdminModelRule.Game, "hl2", "dup", "" ) );
		sent.Bans.Add( Rule( PicassoAdminModelRule.Model, "javascript:alert(1)", "", "" ) );
		sent.Bans.Add( null );
		sent.Bans.Add( Rule( PicassoAdminModelRule.Tag, "x", new string( 'a', 500 ), "" ) );
		sent.Tidy();
		if ( sent.Mode != PicassoAdminModelRules.All ) failures.Add( "Tidy kept an unknown mode" );
		if ( sent.Bans.Count != 2 ) failures.Add( "Tidy kept " + sent.Bans.Count + " bans, wanted 2" );
		if ( sent.Bans.Count > 0 && (sent.Bans[0].Key != "hl2" || sent.Bans[0].Title != "Half-Life 2") ) failures.Add( "Tidy kept the wrong duplicate" );
		if ( sent.Bans.Count > 1 && sent.Bans[1].Title.Length > PicassoAdminModelRule.MostTitle ) failures.Add( "Tidy kept a long title" );
	}

	static PicassoAdminForce Force( string player, string connection )
	{
		var force = new PicassoAdminForce();
		force.Player = player;
		force.Connection = connection;
		force.Name = "Pat";
		return force;
	}

	static void Forces( List<string> failures )
	{
		var forces = new PicassoAdminForces();
		var empty = Force( "1", "c1" );
		if ( forces.Set( empty ) ) failures.Add( "A force setting nothing was taken" );

		var pat = Force( "1", "c1" );
		pat.ModelSource = PicassoAdminModelRules.SourceMount;
		pat.ModelPath = "mount://hl2/models/Alyx.mdl.vmdl";
		pat.ModelTitle = "Alyx";
		pat.Reason = "Event night";
		if ( !forces.Set( pat ) ) failures.Add( "A model force was refused" );
		if ( forces.For( "1" ) != pat ) failures.Add( "The player's force wasn't found" );
		if ( forces.For( "2" ) is not null ) failures.Add( "Another player was forced" );
		if ( pat.Words != "The server owner set your character: Event night" ) failures.Add( "The force's words were " + pat.Words );

		var everyone = Force( "", "" );
		everyone.Paint = true;
		everyone.Effects = true;
		forces.Set( everyone );
		if ( forces.For( "2" ) != everyone ) failures.Add( "The force for everyone missed a player" );
		if ( forces.For( "1" ) != pat ) failures.Add( "The force for everyone outranked a player's own" );
		if ( !everyone.Sets( 2 ) || everyone.Sets( 0 ) ) failures.Add( "Sets misread the parts" );

		var bad = Force( "3", "c3" );
		bad.ModelSource = PicassoAdminModelRules.SourceWorkshop;
		bad.ModelIdent = "https://evil";
		if ( forces.Set( bad ) ) failures.Add( "A force with a URL ident was taken" );
		bad.ModelSource = PicassoAdminModelRules.SourceMount;
		bad.ModelIdent = "";
		bad.ModelPath = "models/x.vmdl";
		if ( forces.Set( bad ) ) failures.Add( "A mount force with a non-mount path was taken" );

		// Leaving ends a player's force; the one for everyone stays
		if ( forces.Leave( new List<string> { "c9" } ) != 1 || forces.For( "1" ) != everyone ) failures.Add( "Leaving didn't end the player's force" );
		if ( !forces.Remove( "" ) || forces.Players.Count != 0 ) failures.Add( "Reverting everyone didn't empty the forces" );

		// From the network: invalid models dropped, empty forces dropped
		var sent = new PicassoAdminForces();
		var evil = Force( "4", "c4" );
		evil.ModelSource = "mount";
		evil.ModelPath = "mount://hl2/../../x.vmdl";
		sent.Players.Add( evil );
		var kept = Force( "5", "c5" );
		kept.ModelSource = "mount";
		kept.ModelPath = "mount://hl2/../x.vmdl";
		kept.Look = true;
		sent.Players.Add( kept );
		sent.Players.Add( null );
		sent.Tidy();
		if ( sent.Players.Count != 1 || sent.Players[0].HasModel ) failures.Add( "Tidy kept a bad force or its model" );
	}
}
