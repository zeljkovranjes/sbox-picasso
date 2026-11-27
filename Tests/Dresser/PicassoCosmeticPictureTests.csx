/// <summary>
/// Engine-free checks of the Dresser's picture judge: the engine's orange error model is caught, a real picture (an
/// orange beanie with its shading and blue in it, a grey cap) isn't, an empty thumbnail waits, and initials read
/// right. <see cref="Run"/> returns the failures.
/// </summary>
public static class PicassoCosmeticPictureTests
{
	public static List<string> Run()
	{
		var failures = new List<string>();
		var judge = new PicassoCosmeticPicture();

		// The error model sampled on this install: (136, 78, 0) lit, darker where shaded, a transparent background
		if ( Judge( judge, new float[] { 136f, 78f, 0f, 255f, 200f, 110f, 0f, 255f, 90f, 50f, 0f, 255f, 0f, 0f, 0f, 0f } ) != PicassoCosmeticPicture.Failed )
			failures.Add( "The error model's orange wasn't caught" );
		// A rust beanie: orange, but with blue in its texture
		if ( Judge( judge, new float[] { 150f, 70f, 40f, 255f, 120f, 60f, 35f, 255f, 0f, 0f, 0f, 0f } ) != PicassoCosmeticPicture.Drawn )
			failures.Add( "A rust beanie was taken for the error model" );
		// A grey cap
		if ( Judge( judge, new float[] { 90f, 92f, 95f, 255f, 60f, 60f, 64f, 255f } ) != PicassoCosmeticPicture.Drawn )
			failures.Add( "A grey cap was taken for the error model" );
		// Nothing drawn yet
		if ( Judge( judge, new float[] { 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f } ) != PicassoCosmeticPicture.Unknown )
			failures.Add( "An empty thumbnail wasn't left to finish drawing" );

		if ( judge.Initials( "Bandana Mask" ) != "BM" ) failures.Add( "Bandana Mask's initials aren't BM" );
		if ( judge.Initials( "Beanie" ) != "B" ) failures.Add( "Beanie's initials aren't B" );
		if ( judge.Initials( "baseball cap (red) old" ) != "BC" ) failures.Add( "Initials aren't two capitals" );
		if ( judge.Initials( "" ) != "?" ) failures.Add( "No title doesn't give ?" );
		return failures;
	}

	// Pixels as r, g, b, a in 0..255
	static int Judge( PicassoCosmeticPicture judge, float[] rgba )
	{
		var red = new List<float>();
		var green = new List<float>();
		var blue = new List<float>();
		var alpha = new List<float>();
		for ( int i = 0; i + 3 < rgba.Length; i += 4 )
		{
			red.Add( rgba[i] / 255f );
			green.Add( rgba[i + 1] / 255f );
			blue.Add( rgba[i + 2] / 255f );
			alpha.Add( rgba[i + 3] / 255f );
		}
		return judge.Judge( red, green, blue, alpha );
	}
}
