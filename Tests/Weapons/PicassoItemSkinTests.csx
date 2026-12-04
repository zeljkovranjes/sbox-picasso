/// <summary>
/// Engine-free checks of item skins: skin code round trips (write → read → write gives the same code, every field and
/// every part), bad statements reported and skipped, duplicates found by the fingerprint of their code whatever the
/// spacing or name, an imported effect renamed in the skin's code, deleted skins and the one in use, and the presets
/// (each finish a different material, every pattern and motion shown by one, every pattern, motion and finish they name
/// known). <see cref="Run"/> returns the failures.
/// </summary>
public static class PicassoItemSkinTests
{
	public static List<string> Run()
	{
		var failures = new List<string>();
		RoundTrip( failures );
		Errors( failures );
		Duplicates( failures );
		EffectRename( failures );
		Removal( failures );
		Presets( failures );
		Matching( failures );
		return failures;
	}

	static void Check( List<string> failures, bool ok, string what )
	{
		if ( !ok ) failures.Add( what );
	}

	static PicassoItemLook Full()
	{
		var look = new PicassoItemLook();
		look.Whole.Colour = "#3a3d42";
		look.Whole.Finish = "Satin metal";
		look.Whole.Motion = "Rainbow";
		look.Whole.Speed = 2.5f;
		look.Whole.Bands = 8;
		look.Whole.Palette = "#ff3333 #00ff00";
		var magazine = look.Part( "Magazine" );
		magazine.Colour = "#e11103";
		magazine.Finish = "Candy";
		var covers = look.Part( "Handguard covers" );
		covers.Pattern = "Tiger";
		covers.PatternColour = "#101010";
		covers.PatternScroll = 0.5f;
		look.Effects.Add( "Ember hands" );
		look.Effects.Add( "Halo" );
		return look;
	}

	static void RoundTrip( List<string> failures )
	{
		var code = new PicassoItemSkinSource();
		var first = code.Write( Full() );
		var read = code.Read( first );
		Check( failures, code.Errors.Count == 0, "full skin read with errors: " + string.Join( "; ", code.Errors ) );
		var second = code.Write( read );
		Check( failures, first == second, "round trip changed the code:\n" + first + "\n---\n" + second );
		Check( failures, read.Whole.Colour == "#3a3d42" && read.Whole.Finish == "Satin metal" && read.Whole.Bands == 8, "whole paint lost in the round trip" );
		Check( failures, read.Find( "Magazine" ) is not null && read.Find( "Magazine" ).Finish == "Candy", "a part's finish lost in the round trip" );
		Check( failures, read.Find( "Handguard covers" ) is not null && read.Find( "Handguard covers" ).PatternScroll == 0.5f, "a part's scroll lost in the round trip" );
		Check( failures, read.Effects.Count == 2 && read.Effects[1] == "Halo", "effects lost in the round trip" );
		Check( failures, code.Write( new PicassoItemLook() ) == "", "an empty look should write no code" );
	}

	static void Errors( List<string> failures )
	{
		var code = new PicassoItemSkinSource();
		var look = code.Read( "Skin.Color = Color.Parse( \"#ffcc00\" );\nSkin.Wobble = 3;\nPart( \"Grip\" ).Finish = \"Gold\";" );
		Check( failures, code.Errors.Count == 1 && code.Errors[0].Contains( "2" ), "an unknown field should be one error on line 2" );
		Check( failures, look.Whole.Colour != "" && look.Find( "Grip" ) is not null, "statements around a bad one should still be read" );
	}

	static void Duplicates( List<string> failures )
	{
		var code = new PicassoItemSkinSource();
		var library = new PicassoItemSkinLibrary();
		var key = "weapons/m4a1/w_m4a1.vmdl";
		var source = code.Write( Full() );
		var first = library.AddSkin( key, "Night", source );
		var spaced = "  " + source.Replace( "\n", "\n\n   " ).Replace( " = ", "   =   " );
		Check( failures, library.SameSkin( key, spaced ) == first, "re-spaced code should match the skin already there" );
		Check( failures, library.SameSkin( key, source + "Part( \"Grip\" ).Color = Color.Parse( \"#ffffff\" );" ) < 0, "different code shouldn't match" );
		Check( failures, library.SameSkin( "weapons/physgun/w_physgun.vmdl", source ) < 0, "another item's skins shouldn't match" );

		var finish = new PicassoItemFinish();
		finish.Name = "Lava";
		finish.Source = "Finish.Base = \"Plain\";\nFinish.Glow = 0.8;";
		library.Finishes.Add( finish );
		Check( failures, library.SameFinish( "Finish.Base =  \"Plain\";   Finish.Glow = 0.8;" ) == 0, "a re-spaced finish should match yours" );
		Check( failures, library.UniqueFinishName( "lava", new List<string>(), -1 ) == "lava 2", "a taken finish name should get a number" );
	}

	static void EffectRename( List<string> failures )
	{
		var code = new PicassoItemSkinSource();
		var source = code.Write( Full() );
		var renamed = code.RenameEffect( source, "Halo", "My halo" );
		var look = code.Read( renamed );
		Check( failures, look.Effects.Contains( "My halo" ) && !look.Effects.Contains( "Halo" ), "an imported effect should be renamed to the library's name" );
		Check( failures, look.Find( "Magazine" ) is not null, "renaming an effect shouldn't touch the paint" );
		var merged = code.Read( code.RenameEffect( source, "Halo", "Ember hands" ) );
		Check( failures, merged.Effects.Count == 1, "renaming onto an effect already attached should keep it once" );
		Check( failures, code.RenameEffect( source, "Nope", "Other" ) == source, "a name the skin doesn't attach leaves the code as it is" );
	}

	static void Removal( List<string> failures )
	{
		var library = new PicassoItemSkinLibrary();
		var key = "weapons/physgun/w_physgun.vmdl";
		library.AddSkin( key, "A", "Skin.Finish = \"Gold\";" );
		library.AddSkin( key, "B", "Skin.Finish = \"Chrome\";" );
		library.AddSkin( key, "C", "Skin.Finish = \"Copper\";" );
		library.Find( key ).Active = 2;
		library.RemoveSkin( key, 0 );
		Check( failures, library.Find( key ).Active == 1, "removing an earlier skin should keep the one in use" );
		library.RemoveSkin( key, 1 );
		Check( failures, library.Find( key ).Active == -1, "removing the skin in use should leave none in use" );
		for ( int i = 0; i < PicassoItemSkinLibrary.MaxSkinsPerItem + 2; i++ ) library.AddSkin( key, "S" + i, "" );
		Check( failures, library.Find( key ).Skins.Count == PicassoItemSkinLibrary.MaxSkinsPerItem, "an item should hold at most " + PicassoItemSkinLibrary.MaxSkinsPerItem + " skins" );
		var hat = "models/citizen_clothes/hat/beanie/beanie.clothing";
		library.AddSkin( hat, "Only", "Skin.Color = Color.Parse( \"#ff00aa\" );" );
		library.RemoveSkin( hat, 0 );
		Check( failures, library.Find( hat ) is null, "an unnamed item with its last skin removed should be dropped" );
		library.Find( key ).Name = "Physgun";
		while ( library.Find( key ).Skins.Count > 0 ) library.RemoveSkin( key, 0 );
		Check( failures, library.Find( key ) is not null, "a named item should stay when its last skin is removed" );
	}

	static void Presets( List<string> failures )
	{
		var presets = new PicassoItemPresets();
		var catalog = new PicassoItemFinishCatalog( presets );
		var code = new PicassoItemSkinSource();
		var names = new List<string>();
		var materials = new List<string>();
		foreach ( var finish in catalog.BuiltIn )
		{
			var key = finish.Key();
			Check( failures, !materials.Contains( key ), "finish " + finish.Name + " repeats another built-in finish's material" );
			materials.Add( key );
		}

		var patterns = new PicassoItemPatterns().Names;
		var motions = new PicassoSkinAnimator().Motions;
		var usedPatterns = new List<string>();
		var usedMotions = new List<string>();
		foreach ( var preset in presets.All )
		{
			Check( failures, !names.Contains( preset.Name ), "preset name repeated: " + preset.Name );
			names.Add( preset.Name );
			Check( failures, preset.Name != "Holographic", "Holographic is no longer a preset" );
			if ( preset.Kind != PicassoItemPreset.SkinKind ) continue;

			var look = code.Read( preset.Source );
			Check( failures, code.Errors.Count == 0, "preset " + preset.Name + " has code errors" );
			var pattern = look.Whole.Pattern;
			var motion = look.Whole.Motion;
			if ( pattern != "" )
			{
				Check( failures, patterns.Contains( pattern ), "preset " + preset.Name + " names an unknown pattern " + pattern );
				if ( !usedPatterns.Contains( pattern ) ) usedPatterns.Add( pattern );
			}
			if ( motion != "" )
			{
				Check( failures, motions.Contains( motion ), "preset " + preset.Name + " names an unknown motion " + motion );
				if ( !usedMotions.Contains( motion ) ) usedMotions.Add( motion );
			}
			if ( look.Whole.Finish != "" ) Check( failures, catalog.Find( look.Whole.Finish ) is not null, "preset " + preset.Name + " names an unknown finish " + look.Whole.Finish );
		}
		foreach ( var known in patterns ) Check( failures, usedPatterns.Contains( known ), "no preset shows the pattern " + known );
		foreach ( var kind in motions ) Check( failures, usedMotions.Contains( kind ), "no preset shows the motion " + kind );
	}

	static void Matching( List<string> failures )
	{
		var look = Full();
		look.Part( "Gasblock high" ).Colour = "#00ff00";
		Check( failures, look.FindLike( "Magazine" ) is not null && look.FindLike( "Magazine" ).Finish == "Candy", "an exact part name should match" );
		Check( failures, NameOf( look.FindLike( "Magazine full" ) ) == "Magazine", "'Magazine full' should take the 'Magazine' paint" );
		Check( failures, NameOf( look.FindLike( "magazine empty" ) ) == "Magazine", "matching should ignore case" );
		Check( failures, NameOf( look.FindLike( "Gasblock" ) ) == "Gasblock high", "'Gasblock' should take a 'Gasblock high' paint" );
		Check( failures, look.FindLike( "Magazines" ) is null, "only whole words should match" );
		Check( failures, look.FindLike( "Body" ) is null, "an unpainted part should match nothing" );

		// A skin script's live change arrives as a statement with the part's name lower-cased ("body"), after the skin's
		// code: the model's part "Body" has to find it, whether the skin names the part itself or not
		var code = new PicassoItemSkinSource();
		var live = code.Read( "Skin.Finish = \"Matte black\";\nPart( \"Magazine\" ).Finish = \"Gloss\";\n"
			+ "Part( \"body\" ).Color = Color.Parse( \"#ff0000\" );\nPart( \"magazine\" ).Color = Color.Parse( \"#00ff00\" );\n" );
		Check( failures, code.Errors.Count == 0, "the live statements read with errors: " + string.Join( "; ", code.Errors ) );
		Check( failures, live.Find( "Body" ) is not null && live.Find( "Body" ).Colour == "#ff0000", "a script's colour on \"body\" should reach the part \"Body\"" );
		Check( failures, live.Find( "Magazine" ) is not null && live.Find( "Magazine" ).Colour == "#00ff00" && live.Find( "Magazine" ).Finish == "Gloss",
			"a script's colour on \"magazine\" should join the skin's own \"Magazine\"" );
	}

	static string NameOf( PicassoItemPaint paint ) => paint is null ? "" : paint.Name;
}
