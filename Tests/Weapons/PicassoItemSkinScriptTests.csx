/// <summary>
/// Engine-free checks of a weapon skin written in the effect language: script statements (variables, layers,
/// functions, a Skin field set to something that isn't a plain value) give no errors, are kept by Rewrite and keep
/// their lines in ScriptOf (and compile as an effect); look statements only at the top level; stickers round trip and
/// are checked; the new paint fields (Metalness, Roughness, Glow, PatternScale, Hidden) round trip, clamp and merge;
/// statements respect braces and know where they lie. <see cref="Run"/> returns the failures.
/// </summary>
public static class PicassoItemSkinScriptTests
{
	const string Source = "// Look\n"
		+ "Skin.Color = Color.Parse( \"#0b1f1c\" );\n"
		+ "Skin.Finish = \"Gloss\";  Skin.Metalness = 0.8;  // the finish's values\n"
		+ "Effects.Add( \"Ember hands\" );\n"
		+ "\n"
		+ "// Script\n"
		+ "var flash = Light();\n"
		+ "flash.Color = Color.Parse( \"#19e6c8\" );\n"
		+ "void OnShoot( Shot shot ) { Part( \"Front\" ).Glow = 1; Skin.Revert( 0.15 ); }\n"
		+ "void OnUpdate( float dt )\n"
		+ "{\n"
		+ "\tPart( \"Front\" ).Color = Color.Lerp( Color.Parse( \"#2bffb0\" ), Color.Parse( \"#1fd2ff\" ), Math.Sin( t ) * 0.5 + 0.5 );\n"
		+ "}\n"
		+ "Part( \"Grip\" ).Color = Color.Parse( \"#295fc4\" );\n";

	public static List<string> Run()
	{
		var failures = new List<string>();
		Script( failures );
		Lines( failures );
		NotPlain( failures );
		Stickers( failures );
		Fields( failures );
		Statements( failures );
		return failures;
	}

	static void Check( List<string> failures, bool ok, string what )
	{
		if ( !ok ) failures.Add( what );
	}

	// Text without any spaces or line breaks, to compare code whatever its layout
	static string Squash( string text )
	{
		var kept = new System.Text.StringBuilder();
		var t = text ?? "";
		for ( int i = 0; i < t.Length; i++ )
			if ( !char.IsWhiteSpace( t[i] ) ) kept.Append( t[i] );
		return kept.ToString();
	}

	static void Script( List<string> failures )
	{
		var code = new PicassoItemSkinSource();
		var look = code.Read( Source );
		Check( failures, code.Errors.Count == 0, "a skin with a script read with errors: " + string.Join( "; ", code.Errors ) );
		Check( failures, look.Whole.Colour == "#0b1f1c" && look.Whole.Finish == "Gloss" && look.Whole.Metalness == 0.8f, "the look around the script wasn't read" );
		Check( failures, look.Find( "Grip" ) is not null && look.Find( "Grip" ).Colour == "#295fc4", "a look statement after the script wasn't read" );
		Check( failures, look.Find( "Front" ) is null, "a Part( … ) set inside a function was read as the look" );
		Check( failures, look.Effects.Count == 1 && look.HasScript, "the effect or the script was lost" );
		Check( failures, look.Script.Contains( "var flash = Light();" ) && look.Script.Contains( "void OnUpdate( float dt )" ) && !look.Script.Contains( "#0b1f1c" ), "the script isn't the code without its look:\n" + look.Script );

		var program = new PicassoFxCompiler( new PicassoFxLibrary() ).Compile( code.ScriptOf( Source ) );
		Check( failures, program.IsGood, "the skin's script doesn't compile as an effect: " + (program.IsGood ? "" : program.Errors[0].Message) );

		look.Whole.Colour = "#ff0000";
		var rewritten = code.Rewrite( Source, look );
		var again = code.Read( rewritten );
		Check( failures, code.Errors.Count == 0 && again.Whole.Colour == "#ff0000" && again.Whole.Finish == "Gloss", "a rewritten skin didn't read back its new look:\n" + rewritten );
		Check( failures, Squash( code.ScriptOf( rewritten ) ) == Squash( code.ScriptOf( Source ) ), "Rewrite changed the script:\n" + rewritten );
		Check( failures, rewritten.Contains( "// Script" ) && rewritten.Contains( "// the finish's values" ), "Rewrite dropped the comments" );
		Check( failures, rewritten.IndexOf( "Skin.Color" ) < rewritten.IndexOf( "var flash" ), "Rewrite should put the look first" );
		Check( failures, code.Rewrite( rewritten, look ) == rewritten, "Rewrite twice changed the code:\n" + rewritten + "\n---\n" + code.Rewrite( rewritten, look ) );
		var plain = code.Write( look );
		Check( failures, code.Rewrite( plain, look ) == plain, "Rewrite of code with no script should be Write" );

		var renamed = code.RenameEffect( Source, "Ember hands", "My embers" );
		Check( failures, code.Read( renamed ).Effects.Contains( "My embers" ) && Squash( code.ScriptOf( renamed ) ) == Squash( code.ScriptOf( Source ) ), "RenameEffect lost the script" );

		var without = code.WithoutScript( Source );
		Check( failures, !without.Contains( "flash" ) && !without.Contains( "OnUpdate" ) && code.ScriptOf( without ) == "", "WithoutScript kept script:\n" + without );
		Check( failures, code.Write( code.Read( without ) ) == code.Write( code.Read( Source ) ), "WithoutScript changed the look" );
		Check( failures, code.WithoutScript( plain ) == plain, "WithoutScript should leave code with no script as it is" );
		Check( failures, code.ScriptOf( "// only a note\nSkin.Finish = \"Gold\";" ) == "", "comments alone aren't a script" );
		Check( failures, !code.Read( plain ).HasScript, "a look's code has no script" );
	}

	static void Lines( List<string> failures )
	{
		var code = new PicassoItemSkinSource();
		var script = code.ScriptOf( Source );
		var before = Source.Split( '\n' );
		var after = script.Split( '\n' );
		Check( failures, before.Length == after.Length, "ScriptOf changed the number of lines: " + before.Length + " to " + after.Length );
		for ( int i = 0; i < before.Length && i < after.Length; i++ )
		{
			var scriptLine = before[i].StartsWith( "var " ) || before[i].StartsWith( "flash" ) || before[i].StartsWith( "void " ) || before[i].StartsWith( "\t" );
			if ( scriptLine ) Check( failures, after[i] == before[i], "ScriptOf moved line " + (i + 1) + ": " + after[i] );
			if ( before[i].StartsWith( "Skin.Color" ) || before[i].StartsWith( "Part( \"Grip\" )" ) ) Check( failures, after[i].Trim() == "", "ScriptOf kept look line " + (i + 1) + ": " + after[i] );
		}
		Check( failures, after.Length > 2 && after[2].Contains( "// the finish's values" ) && !after[2].Contains( "Gloss" ), "a comment after look statements should stay on its line" );
	}

	static void NotPlain( List<string> failures )
	{
		var code = new PicassoItemSkinSource();
		var look = code.Read( "Skin.Color = Color.Lerp( Color.Red, Color.Blue, 0.5 );\nSkin.Finish = \"Gold\";\nPart( \"Front\" ).Glow = t;\nSkin.Speed += 1;\nSkin.Revert( 1 );" );
		Check( failures, code.Errors.Count == 0, "script Skin statements gave errors: " + string.Join( "; ", code.Errors ) );
		Check( failures, look.Whole.Colour == "" && look.Whole.Finish == "Gold" && look.Find( "Front" ) is null, "a Skin field set to something not plain was read as the look" );
		Check( failures, look.HasScript && look.Script.Contains( "Color.Lerp" ) && look.Script.Contains( "Skin.Revert" ), "a Skin field set to something not plain isn't the script" );

		code.Read( "Skin.Wobble = 3;\nSkin.Hidden = true;\nEffects.Add( name );\nPart( \"A\" ).Paint( Brush.Fill, colour );" );
		Check( failures, code.Errors.Count == 4, "an unknown field, Skin.Hidden, and Effects.Add / Paint without plain values should be 4 errors: " + string.Join( "; ", code.Errors ) );
		Check( failures, code.Errors.Count > 2 && code.Errors[2].Contains( "plain values" ), "Effects.Add( name ) should ask for plain values" );

		var part = code.Read( "Skin.Part( \"Grip\" ).Color = Color.Parse( \"#ff0000\" );" );
		Check( failures, code.Errors.Count == 0 && part.Find( "Grip" ) is not null && part.Find( "Grip" ).Colour == "#ff0000" && !part.HasScript, "Skin.Part( \"Grip\" ) should read as Part( \"Grip\" )" );
	}

	static PicassoStickerPlacement Holo()
	{
		var sticker = new PicassoStickerPlacement();
		sticker.Sticker = "Picasso holo";
		sticker.Target = PicassoStickerPlacement.TargetWeapon;
		sticker.Px = 4.2f;
		sticker.Pz = 1.5f;
		sticker.Nz = 1f;
		sticker.Size = 2.5f;
		sticker.Turn = 15f;
		sticker.Wear = 0.2f;
		sticker.Mirror = true;
		sticker.Material = PicassoStickerMaterials.Gold;
		sticker.Tint = "#ffcc00";
		sticker.Seed = 7;
		return sticker;
	}

	static void Stickers( List<string> failures )
	{
		var code = new PicassoItemSkinSource();
		var look = new PicassoItemLook();
		look.Whole.Finish = "Gloss";
		look.Stickers.Add( Holo() );
		var written = code.Write( look );
		Check( failures, written.Contains( "Sticker( \"Picasso holo\" ).At( 4.2, 0, 1.5, 0, 0, 1 ).Size( 2.5 ).Turn( 15 ).Wear( 0.2 ).Mirror().Material( \"Gold\" ).Tint( Color.Parse( \"#ffcc00\" ) ).Seed( 7 );" ), "a sticker isn't written as Sticker( … ).At( … ).Size( … )…:\n" + written );
		var read = code.Read( written );
		Check( failures, code.Errors.Count == 0, "a sticker read with errors: " + string.Join( "; ", code.Errors ) );
		Check( failures, code.Write( read ) == written, "a sticker didn't round trip:\n" + written + "\n---\n" + code.Write( read ) );
		var back = read.Stickers.Count == 1 ? read.Stickers[0] : null;
		Check( failures, back is not null && back.Sticker == "Picasso holo" && back.Target == PicassoStickerPlacement.TargetWeapon && back.Key == ""
			&& back.Px == 4.2f && back.Pz == 1.5f && back.Nz == 1f && back.Size == 2.5f && back.Turn == 15f && back.Wear == 0.2f && back.Mirror
			&& back.Material == PicassoStickerMaterials.Gold && back.Tint == "#ffcc00" && back.Seed == 7, "a sticker's values didn't read back" );
		Check( failures, !read.HasScript, "a sticker isn't script" );

		var chained = code.Read( "Sticker( \"Star\" )\n\t.Size( 50 )\n\t.At( 1, 2, 3, 0, 2, 0 );" );
		var star = chained.Stickers.Count == 1 ? chained.Stickers[0] : null;
		Check( failures, code.Errors.Count == 0 && star is not null && star.Size == PicassoStickerPlacement.MaxSize && star.Ny == 1f && star.Material == -1 && !star.Mirror && star.Tint == "", "a sticker over several lines, in any order, should read clamped and its normal made unit" );

		var short3 = code.Read( "Sticker( \"Star\" ).At( 1, 2, 3, 0, 0, 1 ).Size( 2 ).Tint( \"#F00\" );" );
		Check( failures, code.Errors.Count == 0 && short3.Stickers.Count == 1 && short3.Stickers[0].Tint == "#ff0000", "a sticker's tint as \"#F00\" should read as #ff0000" );

		code.Read( "Sticker( \"Star\" ).At( 1, 2, 3, 0, 0, 1 );\nSticker( \"Star\" ).At( x, 2, 3, 0, 0, 1 ).Size( 2 );\nSticker( \"Star\" ).At( 1, 2, 3, 0, 0, 0 ).Size( 2 );\nSticker( \"Star\" ).At( 1, 2, 3, 0, 0, 1 ).Size( 2 ).Material( \"Wood\" );\nSticker( \"Star\" ).At( 1, 2, 3, 0, 0, 1 ).Size( 2 ).Wobble( 1 );\nSticker( \"Star\" ).At( 1, 2, 3, 0, 0, 1 ).Size( 2 ).Tint( \"red\" );" );
		Check( failures, code.Errors.Count == 6, "no Size, a value not plain, a zero normal, an unknown material, an unknown call and a tint that isn't a colour should be 6 errors: " + string.Join( "; ", code.Errors ) );
		Check( failures, code.Errors.Count > 1 && code.Errors[1].Contains( "plain values" ), "a sticker's value that isn't plain should ask for plain values" );

		var many = new System.Text.StringBuilder();
		for ( int i = 0; i < PicassoItemLook.MaxStickers + 1; i++ ) many.Append( "Sticker( \"Star\" ).At( " + i + ", 0, 0, 0, 0, 1 ).Size( 1 );\n" );
		var full = code.Read( many.ToString() );
		Check( failures, full.Stickers.Count == PicassoItemLook.MaxStickers && code.Errors.Count == 1, "a skin should carry at most " + PicassoItemLook.MaxStickers + " stickers" );
	}

	static void Fields( List<string> failures )
	{
		var code = new PicassoItemSkinSource();
		var look = new PicassoItemLook();
		look.Whole.Finish = "Gloss";
		look.Whole.Metalness = 0.8f;
		look.Whole.Roughness = 0.2f;
		look.Whole.Glow = 0f;
		look.Whole.Pattern = "Carbon";
		look.Whole.PatternScale = 2f;
		var front = look.Part( "Front" );
		front.Glow = 1f;
		front.Hidden = true;
		look.Part( "Magazine" ).Hidden = true;
		var written = code.Write( look );
		var read = code.Read( written );
		Check( failures, code.Errors.Count == 0, "new fields read with errors: " + string.Join( "; ", code.Errors ) );
		Check( failures, code.Write( read ) == written, "new fields didn't round trip:\n" + written + "\n---\n" + code.Write( read ) );
		Check( failures, read.Whole.Metalness == 0.8f && read.Whole.Roughness == 0.2f && read.Whole.Glow == 0f && read.Whole.PatternScale == 2f, "the whole item's new fields didn't read back" );
		var magazine = read.Find( "Magazine" );
		Check( failures, magazine is not null && magazine.Hidden && magazine.HasLook && read.HasParts, "a hidden part should be a part with a look" );
		Check( failures, written.Contains( "Part( \"Magazine\" ).Hidden = true;" ), "Hidden isn't written:\n" + written );

		var empty = new PicassoItemPaint();
		Check( failures, empty.Metalness < 0f && empty.Roughness < 0f && empty.Glow < 0f && empty.PatternScale == 0f && !empty.HasLook && !empty.NeedsMaterial, "new fields should start unset" );
		var shiny = new PicassoItemPaint();
		shiny.Roughness = 0.1f;
		Check( failures, shiny.NeedsMaterial && shiny.HasLook, "a roughness needs a material of its own" );

		var merged = new PicassoItemPaint();
		var whole = new PicassoItemPaint();
		whole.Metalness = 0.5f;
		whole.Hidden = true;
		var part = new PicassoItemPaint();
		part.Name = "Front";
		part.Glow = 1f;
		merged.Merge( part, whole );
		Check( failures, merged.Metalness == 0.5f && merged.Glow == 1f && !merged.Hidden, "a part should take the whole's metalness, keep its glow, and never its Hidden" );
		part.Hidden = true;
		merged.Merge( part, whole );
		Check( failures, merged.Hidden, "a hidden part should merge hidden" );
		Check( failures, part.Key() != whole.Key(), "the key should tell the new fields apart" );
		merged.Reset();
		Check( failures, !merged.HasLook && merged.Metalness < 0f, "Reset should unset the new fields" );
		var copy = new PicassoItemPaint();
		copy.CopyFrom( part );
		Check( failures, copy.Glow == 1f && copy.Hidden && copy.Key() == part.Key(), "CopyFrom should take the new fields" );

		var clamped = code.Read( "Skin.Metalness = 3;\nSkin.Roughness = -1;\nSkin.Glow = 0.5f;\nSkin.PatternScale = 100;\nPart( \"A\" ).PatternScale = 0.01;\nPart( \"A\" ).Hidden = false;\nPart( \"B\" ).Hidden = 1;" );
		Check( failures, code.Errors.Count == 1, "Hidden = 1 should be the one error: " + string.Join( "; ", code.Errors ) );
		Check( failures, clamped.Whole.Metalness == 1f && clamped.Whole.Roughness == 0f && clamped.Whole.Glow == 0.5f && clamped.Whole.PatternScale == 8f, "the new fields should clamp to their ranges" );
		Check( failures, clamped.Find( "A" ) is not null && clamped.Find( "A" ).PatternScale == 0.25f && !clamped.Find( "A" ).Hidden, "a part's pattern scale should clamp" );

		// An effect's lower-case part lands on the skin's own part
		var lower = code.Read( "Part( \"Front\" ).Color = Color.Parse( \"#ff0000\" );\nPart( \"front\" ).Hidden = true;" );
		Check( failures, lower.Parts.Count == 1 && lower.Find( "Front" ).Hidden, "Part( \"front\" ) should be the skin's Part( \"Front\" )" );
	}

	static void Statements( List<string> failures )
	{
		var code = new PicassoItemCode();
		code.Scripts = true;
		var source = "var a = new[] { 1, 2 };\nvoid F()\n{\n\tSkin.Color = \"#ffffff\";\n}\nif ( a.Count > 1 )\n\tSkin.Glow = 1;\nSkin.Finish = \"Gold\"\nPart( \"Grip\" )\n\t.Color = \"#000000\";";
		var statements = code.Read( source );
		Check( failures, code.Errors.Count == 0, "reading script statements gave errors: " + string.Join( "; ", code.Errors ) );
		Check( failures, statements.Count == 5, "braces, an if and a chain over lines should make 5 statements, not " + statements.Count );
		if ( statements.Count != 5 ) return;
		Check( failures, statements[0].IsScript && statements[1].IsScript && statements[2].IsScript, "the variable, the function and the if should be script" );
		Check( failures, source.Substring( statements[1].Start, statements[1].End - statements[1].Start ).EndsWith( "}" ) && statements[1].Line == 2, "a function should be one statement, to its closing brace" );
		var finish = statements[3];
		Check( failures, !finish.IsScript && finish.Target == "Skin" && finish.Field == "Finish" && finish.Line == 8 && source.Substring( finish.Start, finish.End - finish.Start ) == "Skin.Finish = \"Gold\"", "a statement ended by its line should know where it lies" );
		var grip = statements[4];
		Check( failures, grip.Target == "Part" && grip.PartName == "Grip" && grip.Field == "Color" && grip.End == source.Length, "a statement going on over a line starting with '.' should be one" );

		var finishCode = new PicassoItemFinishSource();
		var made = new PicassoItemFinish();
		finishCode.Read( made, "Finish.Base = \"Plain\";\nFinish.Glow = 0.8\nvar x = 1;" );
		Check( failures, made.Glow == 0.8f && made.Base == "Plain" && finishCode.Errors.Count == 1, "a finish's code should still report what isn't a finish" );
	}
}
