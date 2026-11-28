/// <summary>
/// Engine-free checks of the model selector's core: strict model names (<see cref="PicassoModelChoice.Valid"/>),
/// the Body section's limits, picks (recent, favourites), the verdict cache's cap, the sequence picker and plans
/// (<see cref="PicassoModelMotion"/>). <see cref="Run"/> returns the failures.
/// </summary>
public static class PicassoModelsTests
{
	public static List<string> Run()
	{
		var failures = new List<string>();
		Choices( failures );
		Sections( failures );
		Picks( failures );
		Verdicts( failures );
		Motion( failures );
		return failures;
	}

	static void Choices( List<string> failures )
	{
		Valid( failures, PicassoModelChoice.Original(), true, "the original" );
		Valid( failures, PicassoModelChoice.FromWorkshop( "facepunch.hazmatsuit", "models/hazmat/hazmat.vmdl", "Human", "Hazmat" ), true, "a workshop package" );
		Valid( failures, PicassoModelChoice.FromWorkshop( "Sboxmp.Hazmatsuit", "", "", "" ), true, "a workshop ident in capitals (lowered)" );
		Valid( failures, PicassoModelChoice.FromMount( "mount://hl2/models/humans/group01/male_07.vmdl", "Human", "Male 07" ), true, "a mount path" );
		Valid( failures, PicassoModelChoice.FromModel( "models/citizen_human/citizen_human_female.vmdl", "Human", "" ), true, "a game path" );

		Valid( failures, PicassoModelChoice.FromWorkshop( "https://evil.example/x", "", "", "" ), false, "a URL as an ident" );
		Valid( failures, PicassoModelChoice.FromWorkshop( "org.name.extra", "", "", "" ), false, "three-part ident" );
		Valid( failures, PicassoModelChoice.FromWorkshop( "org", "", "", "" ), false, "one-part ident" );
		Valid( failures, PicassoModelChoice.FromWorkshop( "org.na me", "", "", "" ), false, "an ident with a space" );
		Valid( failures, PicassoModelChoice.FromMount( "mount://hl2/../../etc/passwd.vmdl", "", "" ), false, "a mount path climbing out" );
		Valid( failures, PicassoModelChoice.FromMount( "mount://hl2\\models\\x.vmdl", "", "" ), false, "backslashes" );
		Valid( failures, PicassoModelChoice.FromMount( "http://hl2/models/x.vmdl", "", "" ), false, "another scheme as a mount" );
		Valid( failures, PicassoModelChoice.FromMount( "mount://hl2/models/x.vmdl_c", "", "" ), false, "a compiled path" );
		Valid( failures, PicassoModelChoice.FromMount( "mount://h l2/models/x.vmdl", "", "" ), false, "a mount ident with a space" );
		Valid( failures, PicassoModelChoice.FromModel( "/models/x.vmdl", "", "" ), false, "a rooted path" );
		Valid( failures, PicassoModelChoice.FromModel( "models//x.vmdl", "", "" ), false, "an empty folder" );
		Valid( failures, PicassoModelChoice.FromModel( "https://x/models/x.vmdl", "", "" ), false, "a URL as a path" );
		Valid( failures, PicassoModelChoice.FromModel( "models/x.vmdl", "Robot", "" ), false, "an unknown kind" );
		Valid( failures, PicassoModelChoice.FromModel( "models/" + new string( 'a', 300 ) + ".vmdl", "", "" ), false, "a path over the cap" );
		var control = PicassoModelChoice.FromModel( "models/x.vmdl", "", "" );
		control.Title = "a\nb";
		Valid( failures, control, false, "a title with a control character (set directly)" );
		var wrongSource = PicassoModelChoice.Original();
		wrongSource.Source = "steam";
		Valid( failures, wrongSource, false, "an unknown source" );
		var defaultWithModel = PicassoModelChoice.Original();
		defaultWithModel.Model = "models/x.vmdl";
		Valid( failures, defaultWithModel, false, "the default naming a model" );
		if ( PicassoModelChoice.FromWorkshop( "a.b", "", "", "x" ).Title != "x" ) failures.Add( "Choice: title" );
		if ( PicassoModelChoice.FromWorkshop( "a.b", "", "", new string( 'x', 200 ) ).Title.Length != PicassoModelChoice.MostTitle ) failures.Add( "Choice: long titles aren't clipped" );

		if ( PicassoModelChoice.GameOf( "mount://hl2/models/x.vmdl" ) != "hl2" ) failures.Add( "Choice: GameOf" );
		if ( PicassoModelChoice.GameOf( "models/x.vmdl" ) != "" ) failures.Add( "Choice: GameOf a game path" );
		var a = PicassoModelChoice.FromMount( "mount://hl2/models/X.vmdl", "", "" );
		var b = PicassoModelChoice.FromMount( "MOUNT://hl2/models/x.vmdl", "", "" );
		if ( a.Key != PicassoModelChoice.FromMount( "mount://hl2/models/x.vmdl", "", "" ).Key ) failures.Add( "Choice: keys ignore case" );
		if ( !PicassoModelChoice.FromWorkshop( "a.b", "models/m.vmdl", "", "" ).Same( PicassoModelChoice.FromWorkshop( "a.b", "", "", "" ) ) ) failures.Add( "Choice: a package is the same with or without its path" );
		if ( a.Same( PicassoModelChoice.Original() ) ) failures.Add( "Choice: a model is the original" );
	}

	static void Valid( List<string> failures, PicassoModelChoice choice, bool expected, string what )
	{
		if ( PicassoModelChoice.Valid( choice ) != expected ) failures.Add( "Choice: " + what + (expected ? " refused" : " taken") );
	}

	static void Sections( List<string> failures )
	{
		var section = new PicassoModelsBodySection();
		if ( !PicassoModelsBodySection.Fits( section ) ) failures.Add( "Body: the empty section (original) refused" );
		section.Choice = PicassoModelChoice.FromMount( "mount://hl2/models/crow.vmdl", "Bird", "Crow" );
		section.Citizen = "models/citizen/citizen.vmdl";
		section.CitizenLook = "{\"Character\":\"models/citizen/citizen.vmdl\"}";
		if ( !PicassoModelsBodySection.Fits( section ) ) failures.Add( "Body: a mount model with its citizen fallback refused" );
		section.CitizenLook = new string( 'x', PicassoModelsBodySection.MostLook + 1 );
		if ( PicassoModelsBodySection.Fits( section ) ) failures.Add( "Body: an over-long fallback look taken" );
		section.CitizenLook = "";
		section.Citizen = "https://evil/x.vmdl";
		if ( PicassoModelsBodySection.Fits( section ) ) failures.Add( "Body: a URL as the citizen taken" );
		section.Citizen = "";
		section.CitizenCosmetics = "{}";
		if ( PicassoModelsBodySection.Fits( section ) ) failures.Add( "Body: fallbacks without a citizen taken" );
		if ( PicassoModelsBodySection.Fits( null ) ) failures.Add( "Body: null taken" );
		if ( PicassoModelsBodySection.Cap < PicassoModelsBodySection.MostLook + PicassoModelsBodySection.MostCosmetics ) failures.Add( "Body: the cap can't hold both fallbacks" );
	}

	static PicassoModelEntry Entry( string source, string ident, string model )
	{
		var entry = new PicassoModelEntry();
		entry.Source = source;
		entry.Ident = ident;
		entry.Model = model;
		entry.Title = PicassoModelEntry.TitleOf( model == "" ? ident : model );
		return entry;
	}

	static void Picks( List<string> failures )
	{
		var picks = new PicassoModelPicks();
		var crow = Entry( PicassoModelChoice.Mount, "", "mount://hl2/models/crow.vmdl" );
		var hazmat = Entry( PicassoModelChoice.Workshop, "sboxmp.hazmatsuit", "" );
		picks.Use( crow );
		picks.Use( hazmat );
		picks.Use( crow );
		if ( picks.Recent.Count != 2 || picks.Recent[0].Key != crow.Key ) failures.Add( "Picks: recent isn't newest first without repeats" );
		if ( picks.Current is null || picks.Current.Key != crow.Key ) failures.Add( "Picks: current" );
		picks.Use( null );
		if ( picks.Current is not null ) failures.Add( "Picks: Original keeps a current" );
		if ( !picks.ToggleFavourite( hazmat ) || !picks.IsFavourite( hazmat.Key ) ) failures.Add( "Picks: favourite on" );
		if ( picks.ToggleFavourite( hazmat ) || picks.IsFavourite( hazmat.Key ) ) failures.Add( "Picks: favourite off" );
		for ( int i = 0; i < PicassoModelPicks.MostRecent + 10; i++ ) picks.Use( Entry( PicassoModelChoice.Local, "", "models/m" + i + ".vmdl" ) );
		if ( picks.Recent.Count != PicassoModelPicks.MostRecent ) failures.Add( "Picks: recent over its cap" );
		// Learning a workshop entry's model path and kind updates the lists
		picks.Use( hazmat );
		var learned = Entry( PicassoModelChoice.Workshop, "sboxmp.hazmatsuit", "models/hazmat.vmdl" );
		learned.Kind = "Human";
		picks.Learn( learned );
		if ( picks.Current.Kind != "Human" || picks.Recent[0].Model != "models/hazmat.vmdl" ) failures.Add( "Picks: learn" );
		// Tidy drops what isn't valid
		picks.Recent.Add( Entry( PicassoModelChoice.Mount, "", "mount://x/../y.vmdl" ) );
		picks.Recent.Add( null );
		picks.Tidy();
		foreach ( var entry in picks.Recent )
			if ( entry is null || !PicassoModelChoice.Valid( entry.Choice() ) ) failures.Add( "Picks: tidy kept a bad entry" );
	}

	static void Verdicts( List<string> failures )
	{
		var verdicts = new PicassoModelVerdicts();
		for ( int i = 0; i < PicassoModelVerdicts.Most + 5; i++ )
		{
			var verdict = new PicassoModelVerdict();
			verdict.Key = "k" + i;
			verdict.Kind = "Human";
			verdicts.Remember( verdict );
			if ( i == PicassoModelVerdicts.Most - 1 ) verdicts.Find( "k0" );
		}
		if ( verdicts.Count != PicassoModelVerdicts.Most ) failures.Add( "Verdicts: over the cap (" + verdicts.Count + ")" );
		if ( verdicts.Find( "k0" ) is null ) failures.Add( "Verdicts: a recently used one was dropped" );
		if ( verdicts.Find( "k1" ) is not null ) failures.Add( "Verdicts: the least recently used one kept" );
		var again = new PicassoModelVerdict();
		again.Key = "k0";
		again.Kind = "Bird";
		verdicts.Remember( again );
		if ( verdicts.Find( "k0" ).Kind != "Bird" || verdicts.Count != PicassoModelVerdicts.Most ) failures.Add( "Verdicts: replacing" );
		verdicts.Version = PicassoModelVerdicts.RulesVersion - 1;
		verdicts.Tidy();
		if ( verdicts.Count != 0 ) failures.Add( "Verdicts: older rules kept" );
		if ( !again.Wearable ) failures.Add( "Verdicts: a bird isn't wearable" );
	}

	static void Motion( List<string> failures )
	{
		if ( PicassoModelMotion.Plan( PicassoModelKind.Human, 18, true, 400 ) != PicassoModelAnimation.Merge ) failures.Add( "Motion: a citizen-rigged body isn't merged" );
		if ( PicassoModelMotion.Plan( PicassoModelKind.Human, 2, false, 0 ) != PicassoModelAnimation.Retarget ) failures.Add( "Motion: a human of its own isn't retargeted" );
		if ( PicassoModelMotion.Plan( PicassoModelKind.Animal, 0, true, 10 ) != PicassoModelAnimation.Graph ) failures.Add( "Motion: an animal with a graph" );
		if ( PicassoModelMotion.Plan( PicassoModelKind.Bird, 0, false, 10 ) != PicassoModelAnimation.Sequences ) failures.Add( "Motion: a bird with sequences" );
		if ( PicassoModelMotion.Plan( PicassoModelKind.Animal, 0, false, 0 ) != PicassoModelAnimation.Still ) failures.Add( "Motion: an animal with nothing" );

		// HL2's crow and dog, as named in their models
		var crow = new PicassoModelMotion();
		crow.Read( new List<string> { "ragdoll", "Idle01", "Walk", "Run", "Fly01", "Land_A", "takeoff", "Soar", "hop" } );
		if ( crow.Idle != 1 || crow.Walk != 2 || crow.Run != 3 || crow.Fly != 4 ) failures.Add( "Motion: crow sequences " + crow.Idle + "," + crow.Walk + "," + crow.Run + "," + crow.Fly );
		if ( crow.Pick( 0f, true, true ) != crow.Idle ) failures.Add( "Motion: standing still isn't idle" );
		if ( crow.Pick( 80f, true, true ) != crow.Walk || crow.Rate <= 0.5f ) failures.Add( "Motion: walking" );
		if ( crow.Pick( 300f, true, true ) != crow.Run ) failures.Add( "Motion: running" );
		if ( crow.Pick( 100f, false, true ) != crow.Fly ) failures.Add( "Motion: a bird in the air doesn't fly" );

		var dog = new PicassoModelMotion();
		dog.Read( new List<string> { "idle_turn_left", "pound", "walk_all", "run_all", "jump_holding_jump" } );
		if ( dog.Idle == 0 ) failures.Add( "Motion: a turn taken as the idle" );
		if ( dog.Walk != 2 || dog.Run != 3 || dog.Air != 4 ) failures.Add( "Motion: dog sequences" );
		if ( dog.Pick( 50f, false, false ) != dog.Air ) failures.Add( "Motion: an animal in the air doesn't jump" );

		var only = new PicassoModelMotion();
		only.Read( new List<string> { "walk" } );
		if ( only.Idle != 0 || only.Run != 0 ) failures.Add( "Motion: one sequence doesn't stand in for the others" );
		var none = new PicassoModelMotion();
		none.Read( new List<string>() );
		if ( none.Any || none.Pick( 100f, true, false ) != -1 ) failures.Add( "Motion: no sequences" );
	}
}
