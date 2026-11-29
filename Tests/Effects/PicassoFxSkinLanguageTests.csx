/// <summary>
/// Engine-free checks of the weapon skin in the effect language: <c>Skin.&lt;Field&gt;</c> sets the whole held weapon
/// (skin part "weapon") while <c>Skin.Part</c> and <c>Skin.Revert</c> stay Skin's own, <c>Part( "x" )</c> is the held
/// weapon's part "weapon/x", every skin field reads back and holds to its range, a palette takes text or a list, and
/// the item skins get every field as skin code. <see cref="Run"/> returns the failures.
/// </summary>
public static class PicassoFxSkinLanguageTests
{
	const string Script = "Part( \"Front\" ).Glow = 1;\n"
		+ "Skin.Color = Color.Red;\n"
		+ "Skin.Metalness = 0.75;\n"
		+ "Skin.Roughness = 0.2;\n"
		+ "Skin.Palette = \"#2bffb0 #19E6C8 nothing\";\n"
		+ "Skin.Pattern = \"Carbon\";\n"
		+ "Skin.PatternColor = Color.Blue;\n"
		+ "Skin.PatternScale = 0.1;\n"
		+ "Skin.PatternScroll = -9;\n"
		+ "Skin.Motion = \"Rain\";\n"
		+ "Skin.Speed = 2;\n"
		+ "Skin.Finish = \"Gold\";\n"
		+ "Part( \"Magazine\" ).Hidden = true;\n"
		+ "Part( \"Front\" ).Palette = new[] { Color.Red, Color.Blue };\n"
		+ "Part( \"Front\" ).Bands = 100;\n"
		+ "var glow = Part( \"Front\" ).Glow;\n"
		+ "Part( \"Front\" ).Roughness = glow * 0.5;\n"
		+ "Skin.Part( \"head\" ).Finish = \"Chrome\";\n"
		+ "void OnShoot( Shot shot )\n{\n\tPart( \"Front\" ).Glow = 1;\n\tSkin.Revert( 0.15 );\n}\n";

	public static List<string> Run()
	{
		var failures = new List<string>();
		var library = new PicassoFxLibrary();
		var compiler = new PicassoFxCompiler( library );

		var program = compiler.Compile( Script );
		if ( !program.IsGood )
		{
			failures.Add( "the skin script doesn't compile: line " + program.Errors[0].Line + ": " + program.Errors[0].Message );
			return failures;
		}
		var effect = new PicassoFxEffect();
		var machine = new PicassoFxMachine( library, program, effect );
		if ( !machine.Build( 30000 ) )
		{
			failures.Add( "the skin script faults at line " + machine.FaultLine + ": " + machine.Fault );
			return failures;
		}

		var weapon = Find( effect.Skin, "weapon" );
		if ( weapon is null ) failures.Add( "Skin.Color didn't make the skin part \"weapon\"" );
		else
		{
			Check( failures, weapon.HasColour && weapon.Colour.r == 1f && weapon.Colour.g == 0f, "Skin.Color didn't set the whole weapon's colour" );
			Check( failures, weapon.Metalness == 0.75f && weapon.Roughness == 0.2f && weapon.Glow < 0f, "Skin.Metalness / Roughness didn't set, or Glow did" );
			Check( failures, weapon.Palette == "#2bffb0 #19e6c8", "a palette as text should keep its colours, lower case: " + weapon.Palette );
			Check( failures, weapon.Pattern == "Carbon" && weapon.HasPatternColour && weapon.PatternColour.b == 1f, "Skin.Pattern / PatternColor didn't set" );
			Check( failures, weapon.PatternScale == 0.25f && weapon.HasPatternScroll && weapon.PatternScroll == -4f, "PatternScale and PatternScroll should clamp to 0.25 and -4" );
			Check( failures, weapon.Motion == "Rain" && weapon.Speed == 2f && weapon.Finish == "Gold", "Skin.Motion / Speed / Finish didn't set" );
			Check( failures, !weapon.HasHidden, "the whole weapon was hidden" );
		}

		var front = Find( effect.Skin, PicassoFxSkin.WeaponPrefix + "front" );
		if ( front is null ) failures.Add( "Part( \"Front\" ) didn't make the skin part \"weapon/front\"" );
		else
		{
			Check( failures, front.Glow == 1f && front.Roughness == 0.5f, "Part( \"Front\" ).Glow didn't set or read back: " + front.Glow + ", " + front.Roughness );
			Check( failures, front.Palette == "#ff0000 #0000ff", "a palette as a list of colours didn't set: " + front.Palette );
			Check( failures, front.Bands == 32, "Bands should clamp to 32: " + front.Bands );
			Check( failures, !front.HasColour && front.IsSet(), "a part with only skin fields should be set and keep no colour" );
		}

		var magazine = Find( effect.Skin, PicassoFxSkin.WeaponPrefix + "magazine" );
		Check( failures, magazine is not null && magazine.HasHidden && magazine.Hidden, "Part( \"Magazine\" ).Hidden = true didn't set" );
		var head = Find( effect.Skin, "head" );
		Check( failures, head is not null && head.Finish == "Chrome", "Skin.Part( \"head\" ) should still be a body part" );

		var version = effect.Skin.Version;
		effect.Skin.Clear();
		Check( failures, !effect.Skin.IsSet() && effect.Skin.Version > version, "Clear should take every field off" );
		Check( failures, front is null || (front.Metalness < 0f && front.Palette == "" && !front.HasHidden && front.Bands == 0 && !front.HasPatternScroll), "Clear left a skin field set" );

		// Changing nothing doesn't move the version (the engine puts the skin on only when it changed)
		var part = effect.Skin.Part( "weapon" );
		part.SetGlow( 0.5f );
		var after = effect.Skin.Version;
		part.SetGlow( 0.5f );
		Check( failures, effect.Skin.Version == after, "setting the same glow again moved the version" );

		Compiles( failures, compiler, "Skin.Revert( 0.5 );\nvoid OnKill()\n{\n\tSkin.Part( \"hands\" ).Finish = \"Gold\";\n}", true, "Skin.Revert and Skin.Part" );
		Compiles( failures, compiler, "Skin.Wobble = 1;", false, "an unknown Skin field" );
		Compiles( failures, compiler, "Part( \"Front\" ).Hidden = 1;", true, "a wrongly typed value (it fails when run)" );
		Compiles( failures, compiler, "var Part = 1;", false, "a variable named Part" );

		var faults = new PicassoFxMachine( library, compiler.Compile( "Part( \"Front\" ).Hidden = 1;" ), new PicassoFxEffect() );
		Check( failures, !faults.Build( 30000 ), "Hidden = 1 should fault when run" );
		return failures;
	}

	static void Check( List<string> failures, bool ok, string what )
	{
		if ( !ok ) failures.Add( what );
	}

	static void Compiles( List<string> failures, PicassoFxCompiler compiler, string source, bool good, string what )
	{
		var program = compiler.Compile( source );
		if ( program.IsGood != good ) failures.Add( what + (good ? " should compile: " + program.Errors[0].Message : " should not compile") );
	}

	static PicassoFxSkinPart Find( PicassoFxSkin skin, string name )
	{
		foreach ( var part in skin.Parts )
			if ( part.Name == name ) return part;
		return null;
	}
}
