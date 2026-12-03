/// <summary>
/// Engine-free checks of the eyes in a look: unset reads as your avatar's, colours parse only as "#rrggbb", sizes,
/// strength and pattern are read within their limits whatever was sent (out of range, not a number), only the white,
/// glow and pattern need Picasso's shader, and a look with eyes counts as changed until it is cleared.
/// </summary>
public static class PicassoEyesTests
{
	public static List<string> Run()
	{
		var failures = new List<string>();

		var eyes = new PicassoEyes();
		if ( eyes.IsSet() ) failures.Add( "New eyes count as set" );
		if ( eyes.NeedsShader() ) failures.Add( "New eyes need the shader" );
		if ( eyes.ColourRgb() is not null || eyes.PatternSeed() != -1f || eyes.Iris() != 1f || eyes.Pupil() != 1f ) failures.Add( "New eyes aren't the avatar's" );

		// Colours
		var rgb = PicassoEyes.Rgb( "#FF8000" );
		if ( rgb is null || rgb[0] != 1f || Math.Abs( rgb[1] - 128f / 255f ) > 1e-6f || rgb[2] != 0f ) failures.Add( "#FF8000 read wrong" );
		if ( PicassoEyes.Rgb( "3a6ea5" ) is null ) failures.Add( "A colour without # wasn't read" );
		foreach ( var bad in new string[] { "", "#12345", "#1234567", "#gg0000", "blue", null } )
			if ( PicassoEyes.Rgb( bad ) is not null ) failures.Add( $"'{bad}' read as a colour" );

		eyes.Colour = "#3a6ea5";
		if ( !eyes.IsSet() || eyes.NeedsShader() ) failures.Add( "An iris colour alone should be set without the shader" );
		eyes.Colour = "not a colour";
		if ( eyes.IsSet() ) failures.Add( "A bad colour counts as set" );

		// Limits: whatever was sent reads within them
		eyes.IrisSize = 9f;
		Near( failures, "iris past most", eyes.Iris(), PicassoEyes.MostIris );
		eyes.IrisSize = -3f;
		Near( failures, "iris below least", eyes.Iris(), PicassoEyes.LeastIris );
		eyes.IrisSize = float.NaN;
		Near( failures, "iris not a number", eyes.Iris(), 1f );
		eyes.PupilSize = 0f;
		Near( failures, "pupil below least", eyes.Pupil(), PicassoEyes.LeastPupil );
		eyes.PupilSize = float.NaN;
		eyes.IrisSize = 1f;
		if ( eyes.IsSet() ) failures.Add( "Not-a-number sizes count as set" );

		eyes.Glow = "#ffd400";
		eyes.GlowStrength = 5f;
		Near( failures, "glow past most", eyes.Strength(), 1f );
		if ( !eyes.GlowOn() || !eyes.NeedsShader() ) failures.Add( "A glow should be on and need the shader" );
		eyes.GlowStrength = 0f;
		if ( eyes.GlowOn() ) failures.Add( "A glow at no strength is on" );
		eyes.GlowStrength = float.NaN;
		if ( eyes.GlowOn() ) failures.Add( "A glow of not-a-number strength is on" );
		eyes.Glow = "";

		eyes.Pattern = 250f;
		Near( failures, "pattern past most", eyes.PatternSeed(), PicassoEyes.MostPattern );
		if ( !eyes.NeedsShader() ) failures.Add( "A pattern should need the shader" );
		eyes.Pattern = float.NaN;
		Near( failures, "pattern not a number", eyes.PatternSeed(), -1f );
		eyes.Pattern = -5f;
		if ( eyes.IsSet() ) failures.Add( "A pattern below 0 counts as set" );

		eyes.Sclera = "#ffffff";
		if ( !eyes.NeedsShader() ) failures.Add( "A white colour should need the shader" );
		eyes.Sclera = "";

		// Each eye its own: the right eye's colour needs the shader
		eyes.RightColour = "#6d8065";
		if ( !eyes.IsSet() || !eyes.NeedsShader() ) failures.Add( "A right eye colour should be set and need the shader" );
		eyes.RightColour = "red";
		if ( eyes.RightRgb() is not null ) failures.Add( "A bad right eye colour read" );
		eyes.RightColour = "";
		eyes.Sclera = "#ffffff";

		// Copied whole, cleared whole
		var copy = new PicassoEyes();
		copy.CopyFrom( eyes );
		if ( copy.Sclera != "#ffffff" ) failures.Add( "CopyFrom missed the white" );
		eyes.Clear();
		if ( eyes.IsSet() ) failures.Add( "Cleared eyes still set" );

		// In a look: changed while set, and Clear forgets them; an older look without eyes reads as none
		var look = new PicassoLook();
		look.EyesOrNew().Colour = "#3a6ea5";
		if ( !look.IsChanged ) failures.Add( "A look with eyes isn't changed" );
		look.Clear();
		if ( look.IsChanged || look.Eyes is null || look.Eyes.IsSet() ) failures.Add( "Clear kept the eyes" );
		look.Eyes = null;
		if ( look.IsChanged ) failures.Add( "A look without eyes counts as changed" );
		if ( look.EyesOrNew() is null || look.Eyes is null ) failures.Add( "EyesOrNew made none" );
		return failures;
	}

	static void Near( List<string> failures, string what, float got, float want )
	{
		if ( MathF.Abs( got - want ) > 0.0001f ) failures.Add( $"{what}: got {got}, want {want}" );
	}
}
