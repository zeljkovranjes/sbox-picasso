/// <summary>
/// Engine-free checks of the Dresser's initials tile: initials read right. <see cref="Run"/> returns the failures.
/// </summary>
public static class PicassoCosmeticPictureTests
{
	public static List<string> Run()
	{
		var failures = new List<string>();
		var pictures = new PicassoCosmeticPicture();

		if ( pictures.Initials( "Bandana Mask" ) != "BM" ) failures.Add( "Bandana Mask's initials aren't BM" );
		if ( pictures.Initials( "Beanie" ) != "B" ) failures.Add( "Beanie's initials aren't B" );
		if ( pictures.Initials( "baseball cap (red) old" ) != "BC" ) failures.Add( "Initials aren't two capitals" );
		if ( pictures.Initials( "" ) != "?" ) failures.Add( "No title doesn't give ?" );
		return failures;
	}
}
