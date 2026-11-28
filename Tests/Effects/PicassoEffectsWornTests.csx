/// <summary>Engine-free checks that worn effects belong to the character they were put on, and that an old file's list becomes the citizen's.</summary>
public static class PicassoEffectsWornTests
{
	const string Hl2 = "mount://hl2/models/humans/group01/male_07.vmdl";

	public static List<string> Run()
	{
		var failures = new List<string>();

		// An old file: a worn list and no character, read while on HL2
		var library = new PicassoEffectLibrary();
		library.Add( "A", "var a = 1;", "a" );
		library.Add( "B", "var b = 2;", "b" );
		library.Worn.Add( "a" );
		library.Tidy();
		if ( library.Character != PicassoEffectLibrary.CitizenKey ) failures.Add( "An old worn list wasn't the citizen's: " + library.Character );
		library.SwitchTo( Hl2 );
		if ( library.Worn.Count != 0 ) failures.Add( "The citizen's effects came to HL2" );

		library.Wear( library.IndexOf( "b" ) );
		library.SwitchTo( "models/citizen/citizen.vmdl" );
		if ( string.Join( ",", library.Worn ) != "a" ) failures.Add( "The citizen didn't get A back alone: " + string.Join( ",", library.Worn ) );

		// Tidied as on a load, then back to HL2 (another case and slash, the compiled suffix)
		library.Tidy();
		if ( library.SwitchTo( "/Models/Citizen/citizen.vmdl_c" ) ) failures.Add( "The same citizen counted as a switch" );
		library.SwitchTo( "MOUNT://hl2\\models/humans/group01/male_07.vmdl_c" );
		if ( string.Join( ",", library.Worn ) != "b" ) failures.Add( "HL2 didn't get B back: " + string.Join( ",", library.Worn ) );

		// Removing an effect takes it off every character
		library.Remove( library.IndexOf( "a" ) );
		library.SwitchTo( "" );
		if ( library.Worn.Count != 0 ) failures.Add( "A removed effect stayed on the citizen" );

		return failures;
	}
}
