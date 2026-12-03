/// <summary>
/// Engine-free checks of how model names read on Customize's tiles: a choice named for its own group drops the group's
/// word (singular or plural, any case), numbers lose leading zeros, and a name that is nothing but the group's word
/// stays whole.
/// </summary>
public static class PicassoLabelTests
{
	public static List<string> Run()
	{
		var failures = new List<string>();
		Check( failures, PicassoLabel.WordsWithout( "male_head_01", "Head" ), "Male 1" );
		Check( failures, PicassoLabel.WordsWithout( "female_head_04", "head" ), "Female 4" );
		Check( failures, PicassoLabel.WordsWithout( "female_chest", "Chest" ), "Female" );
		Check( failures, PicassoLabel.WordsWithout( "male_hands", "Hands" ), "Male" );
		Check( failures, PicassoLabel.WordsWithout( "boot", "boots" ), "Boot" );
		Check( failures, PicassoLabel.WordsWithout( "female_skin_light", "skin" ), "Female light" );
		Check( failures, PicassoLabel.WordsWithout( "skin_dark", "skin" ), "Dark" );
		Check( failures, PicassoLabel.WordsWithout( "body_07", "skin" ), "Body 7" );
		Check( failures, PicassoLabel.WordsWithout( "default", "skin" ), "Default" );
		// Nothing left: the name stays as it reads
		Check( failures, PicassoLabel.WordsWithout( "head", "Head" ), "Head" );
		Check( failures, PicassoLabel.WordsWithout( "", "Head" ), "" );
		Check( failures, PicassoLabel.WordsWithout( "HairLong", "" ), "Hair long" );
		// A word only containing the group's isn't dropped
		Check( failures, PicassoLabel.WordsWithout( "headband_red", "Head" ), "Headband red" );
		return failures;
	}

	static void Check( List<string> failures, string got, string want )
	{
		if ( got != want ) failures.Add( $"got '{got}', want '{want}'" );
	}
}
