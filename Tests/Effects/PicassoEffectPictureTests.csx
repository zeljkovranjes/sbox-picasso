/// <summary>
/// Engine-free checks of <see cref="PicassoEffectPicture"/>: an effect's picture takes the first colour bright enough
/// to see, in any written form, and the icon of the part it is on. <see cref="Run"/> returns the failures.
/// </summary>
public static class PicassoEffectPictureTests
{
	public static List<string> Run()
	{
		var failures = new List<string>();
		Colour( failures, "a.Color = Color.Parse( \"#FF7A1F\" );", "#ff7a1f", "a six-digit hex" );
		Colour( failures, "a.Color = Color.Parse( \"#f0a\" );", "#ff00aa", "a three-digit hex" );
		Colour( failures, "a.Color = Color.Parse( \"#33e0ff80\" );", "#33e0ff", "a hex with alpha" );
		Colour( failures, "a.Color = Color.Parse( \"#101010\" );\nb.Color = Color.Parse( \"#ffd84a\" );", "#ffd84a", "a dark first colour" );
		Colour( failures, "var c = Color.Lerp( x, y, 0.5 );\na.Color = Color.Cyan;", "#00ffff", "a named colour after Color.Lerp" );
		Colour( failures, "Print( \"#nothex\" );\na.Color = Color.Parse( \"#abc\" );", "#aabbcc", "a text that only starts like a hex" );
		Colour( failures, "a.Size = 2;", "", "no colour" );
		Colour( failures, "", "", "an empty script" );

		if ( PicassoEffectPicture.Icon( "hands" ) != "/ui/callouts/part-hands.svg" ) failures.Add( "the hands' icon was " + PicassoEffectPicture.Icon( "hands" ) );
		if ( PicassoEffectPicture.Icon( "" ) != "/ui/badges/effects.svg" ) failures.Add( "several parts didn't show the effects badge" );
		var picture = new PicassoEffectPicture();
		if ( picture.PartOf( "var a = Sprite();\na.Joint = Joint.LeftHand;" ) != "hands" ) failures.Add( "a left-hand layer wasn't on the hands" );
		return failures;
	}

	static void Colour( List<string> failures, string source, string wanted, string what )
	{
		var got = PicassoEffectPicture.Colour( source );
		if ( got != wanted ) failures.Add( what + ": wanted '" + wanted + "', got '" + got + "'" );
	}
}
