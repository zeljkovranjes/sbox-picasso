/// <summary>
/// Engine-free checks of <see cref="PicassoAppearanceSections"/>: each part's heading is found in written code at the
/// line it stands on, a part with nothing in it gets a heading and commented example that read as nothing, and mistakes
/// read in plain words with their line and column. <see cref="Run"/> returns the failures.
/// </summary>
public static class PicassoAppearanceSectionsTests
{
	public static List<string> Run()
	{
		var failures = new List<string>();
		var reader = new PicassoAppearanceReader();
		var writer = new PicassoAppearanceWriter();
		var catalog = new PicassoAppearanceCatalog();
		string[] focuses = new string[] { "look", "cosmetics", "paint", "effects", "weapons" };

		// Everything written: each heading found on its own line
		var full = Full();
		var code = writer.Write( full, catalog );
		var lines = code.Split( '\n' );
		foreach ( var focus in focuses )
		{
			var line = PicassoAppearanceSections.LineOf( code, focus );
			if ( line <= 0 || line > lines.Length || !lines[line - 1].StartsWith( PicassoAppearanceSections.Heading( focus ) ) )
				failures.Add( $"Sections: '{focus}' heading not found in written code (line {line})" );
			if ( PicassoAppearanceSections.WithPart( code, focus ) != code ) failures.Add( $"Sections: '{focus}' was added to code that has it" );
		}
		if ( PicassoAppearanceSections.LineOf( code, "" ) != 0 ) failures.Add( "Sections: the top has no heading line" );
		if ( PicassoAppearanceSections.LineOf( code, "nonsense" ) != 0 ) failures.Add( "Sections: an unknown part has no line" );

		// Nothing worn: each part gets its heading, the code still reads as the same (empty) appearance
		var empty = writer.Write( new PicassoAppearance(), catalog );
		foreach ( var focus in focuses )
		{
			var with = PicassoAppearanceSections.WithPart( empty, focus );
			var line = PicassoAppearanceSections.LineOf( with, focus );
			if ( line <= 0 ) failures.Add( $"Sections: empty code got no '{focus}' heading" );
			var result = reader.Read( with, catalog );
			if ( !result.IsGood ) failures.Add( $"Sections: the '{focus}' hint doesn't read: {result.FirstError()}" );
			else if ( writer.Write( result.Appearance, catalog ) != empty ) failures.Add( $"Sections: the '{focus}' hint changed the appearance" );
		}

		// Plain words
		var error = new PicassoFxError();
		error.Line = 3;
		error.Column = 18;
		error.Message = "No finish called \"Velvet\"";
		if ( PicassoAppearanceSections.Describe( error ) != "Line 3, column 18: No finish called \"Velvet\"" ) failures.Add( "Sections: Describe: " + PicassoAppearanceSections.Describe( error ) );
		if ( PicassoAppearanceSections.Describe( null ) != "" ) failures.Add( "Sections: Describe( null ) isn't empty" );
		var bad = reader.Read( "Look.Morph( \"a\", 0.2 );\nLook.Colour( \"chest\", Finish.Velvet, 0.1, 0.2 );\nfor ( ;; ) { }", catalog );
		var summary = PicassoAppearanceSections.Summary( bad.Errors );
		if ( bad.Errors.Count < 2 || !summary.StartsWith( "Line 2, column " ) || !summary.Contains( "more mistake" ) ) failures.Add( "Sections: Summary: " + summary );
		if ( PicassoAppearanceSections.Summary( new List<PicassoFxError>() ) != "" ) failures.Add( "Sections: Summary of none isn't empty" );

		return failures;
	}

	static PicassoAppearance Full()
	{
		var appearance = new PicassoAppearance();
		var outfit = appearance.Outfit;
		outfit.Model = "models/citizen/citizen.vmdl";
		outfit.Look.SetMorph( "brow_raise", 0.4f );
		var hat = new PicassoCosmetic();
		hat.Item = "models/citizen_clothes/hat/beanie/beanie.clothing";
		outfit.Cosmetics.Add( hat );
		appearance.PaintModel = "models/citizen/citizen.vmdl";
		var picture = new PicassoAppearancePicture();
		picture.Key = "citizen_skin";
		picture.Png = "iVBORw0KGgo=";
		appearance.Pictures.Add( picture );
		var effect = new PicassoEffectShare();
		effect.Name = "Glow";
		effect.Source = "var glow = Sprite();";
		appearance.Effects.Add( effect );
		var weapon = new PicassoAppearanceWeapon();
		weapon.Weapon = "weapons/pistol/w_pistol.vmdl";
		weapon.Source = "Skin.Finish = \"Gold\";";
		appearance.Weapons.Add( weapon );
		return appearance;
	}
}
