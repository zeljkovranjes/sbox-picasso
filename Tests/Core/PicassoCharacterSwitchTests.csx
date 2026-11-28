/// <summary>
/// Engine-free checks of telling what happened to your character: the first body, a model switch on the same body,
/// a respawn, a body replaced with another model, no body, and another system's rewrites acted on once and backed
/// off while it keeps writing; model paths compared as keys; readable model names and the refusal for things made for
/// another model. <see cref="Run"/> returns the failures.
/// </summary>
public static class PicassoCharacterSwitchTests
{
	const string Male = "models/citizen_human/citizen_human_male.vmdl";
	const string Female = "models/citizen_human/citizen_human_female.vmdl";

	public static List<string> Run()
	{
		var failures = new List<string>();
		Changes( failures );
		Rewrites( failures );
		Names( failures );
		return failures;
	}

	static void Changes( List<string> failures )
	{
		var watch = new PicassoCharacterSwitch();
		Expect( failures, "nothing yet", watch.See( 0, "", false, 0f ), PicassoCharacterChange.None );
		Expect( failures, "the first body", watch.See( 1, Male, false, 0f ), PicassoCharacterChange.First );
		Expect( failures, "the same body again", watch.See( 1, Male, false, 0.1f ), PicassoCharacterChange.None );
		Expect( failures, "the same model, other case and the compiled suffix", watch.See( 1, "Models/Citizen_Human/citizen_human_male.vmdl_c", false, 0.2f ), PicassoCharacterChange.None );
		Expect( failures, "another model on the same body", watch.See( 1, Female, false, 0.3f ), PicassoCharacterChange.Switch );
		if ( watch.Character != Female ) failures.Add( "After a switch the character is " + watch.Character );
		Expect( failures, "a new body, same model", watch.See( 2, Female, false, 0.4f ), PicassoCharacterChange.Respawn );
		Expect( failures, "no body", watch.See( 0, "", false, 0.5f ), PicassoCharacterChange.Gone );
		Expect( failures, "still no body", watch.See( 0, "", false, 0.6f ), PicassoCharacterChange.None );
		Expect( failures, "respawned on the same model", watch.See( 3, Female, false, 0.7f ), PicassoCharacterChange.Respawn );
		Expect( failures, "a new body with another model", watch.See( 4, Male, false, 0.8f ), PicassoCharacterChange.Switch );
		if ( watch.Version != 6 ) failures.Add( "Six changes gave version " + watch.Version );
		if ( watch.Switches != 2 || watch.Respawns != 2 ) failures.Add( "Counted " + watch.Switches + " switches and " + watch.Respawns + " respawns, not 2 and 2" );

		// A rewrite seen in the same look as a switch is part of the switch
		var other = new PicassoCharacterSwitch();
		other.See( 1, Male, false, 0f );
		Expect( failures, "a switch with a rewrite", other.See( 1, Female, true, 10f ), PicassoCharacterChange.Switch );
		Expect( failures, "the frame after a switch", other.See( 1, Female, false, 10.01f ), PicassoCharacterChange.None );
	}

	static void Rewrites( List<string> failures )
	{
		var watch = new PicassoCharacterSwitch();
		watch.See( 1, Male, false, 0f );

		// A selector that re-applies once: put back at once, once
		Expect( failures, "one rewrite", watch.See( 1, Male, true, 5f ), PicassoCharacterChange.Redress );
		Expect( failures, "the frame after one rewrite", watch.See( 1, Male, false, 5.02f ), PicassoCharacterChange.None );

		// Two close together: the second waits for the gap, then is acted on once
		Expect( failures, "a second rewrite inside the gap", watch.See( 1, Male, true, 5.1f ), PicassoCharacterChange.None );
		if ( !watch.Waiting ) failures.Add( "A rewrite inside the gap isn't waiting" );
		var put = PicassoCharacterChange.None;
		for ( float t = 5.12f; t < 6f && put == PicassoCharacterChange.None; t += 0.02f ) put = watch.See( 1, Male, false, t );
		if ( put != PicassoCharacterChange.Redress ) failures.Add( "A waiting rewrite was never acted on" );

		// Quiet for a while: the next one is acted on at once again
		Expect( failures, "a rewrite after a quiet spell", watch.See( 1, Male, true, 20f ), PicassoCharacterChange.Redress );

		// Something that writes every frame for 30 s: only a handful of re-applies, the gap grown to the most
		var fighter = new PicassoCharacterSwitch();
		fighter.See( 1, Male, false, 0f );
		var reapplies = 0;
		for ( int frame = 1; frame <= 1800; frame++ )
			if ( fighter.See( 1, Male, true, frame / 60f ) == PicassoCharacterChange.Redress ) reapplies++;
		if ( reapplies < 3 || reapplies > 10 ) failures.Add( "A system writing every frame for 30 s was answered " + reapplies + " times (3..10 expected)" );
		if ( fighter.Gap != PicassoCharacterSwitch.MostGap ) failures.Add( "The gap against a constant writer is " + fighter.Gap + ", not " + PicassoCharacterSwitch.MostGap );
		if ( fighter.Rewrites != 1800 ) failures.Add( "Counted " + fighter.Rewrites + " rewrites of 1800" );

		// It stops: quiet, then one write is answered at once with the first gap
		Expect( failures, "a rewrite after the writer stopped", fighter.See( 1, Male, true, 40f ), PicassoCharacterChange.Redress );
		if ( fighter.Gap > PicassoCharacterSwitch.FirstGap * 2f ) failures.Add( "The gap didn't shrink after the writer stopped: " + fighter.Gap );
	}

	static void Names( List<string> failures )
	{
		Same( failures, PicassoCharacterName.Of( Male ), "Citizen human male" );
		Same( failures, PicassoCharacterName.Of( "models/citizen/citizen.vmdl" ), "Citizen" );
		Same( failures, PicassoCharacterName.Of( "models/Kenney__Robot-V2.vmdl_c" ), "Kenney Robot V2" );
		Same( failures, PicassoCharacterName.Of( "" ), "another character" );

		if ( !PicassoCharacterBinding.Same( "\\Models\\Citizen\\citizen.vmdl_c", "models/citizen/citizen.vmdl" ) ) failures.Add( "Two spellings of one model aren't the same" );
		if ( PicassoCharacterBinding.Same( Male, Female ) ) failures.Add( "Two models are the same" );
		if ( !PicassoCharacterBinding.Fits( "", Male ) ) failures.Add( "Something made for any model doesn't fit" );
		if ( !PicassoCharacterBinding.Fits( Male, Male ) ) failures.Add( "Something made for this model doesn't fit it" );
		if ( PicassoCharacterBinding.Fits( Female, Male ) ) failures.Add( "Something made for another model fits" );
		if ( PicassoCharacterBinding.Fits( Female, "" ) ) failures.Add( "Something made for a model fits no body" );
		Same( failures, PicassoCharacterBinding.Why( Female, Male ), "Made for Citizen human female: switch to it to wear this" );
		Same( failures, PicassoCharacterBinding.Why( Male, Male ), "" );
	}

	static void Expect( List<string> failures, string what, PicassoCharacterChange got, PicassoCharacterChange wanted )
	{
		if ( got != wanted ) failures.Add( "For " + what + " the change was " + got + ", not " + wanted );
	}

	static void Same( List<string> failures, string got, string wanted )
	{
		if ( got != wanted ) failures.Add( "Got \"" + got + "\", wanted \"" + wanted + "\"" );
	}
}
