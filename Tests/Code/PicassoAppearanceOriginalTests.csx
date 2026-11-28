/// <summary>
/// Engine-free checks of <c>.Original()</c> in appearance code and of body paint kept as strokes: a weapon worn as made
/// (<c>Weapon( "…" ).Original();</c>), a named skin put back to the plain look, a cosmetic's and your character's
/// colours and paint cleared, each read, written and read back the same; body strokes with their finish, opacity and
/// size, the base and the finish pictures read back the same. <see cref="Run"/> returns the failures.
/// </summary>
public static class PicassoAppearanceOriginalTests
{
	const string M4 = "weapons/m4a1/w_m4a1.vmdl";
	const string Pistol = "weapons/pistol/w_pistol.vmdl";
	const string Beanie = "models/citizen_clothes/hat/beanie/beanie.clothing";

	public static List<string> Run()
	{
		var failures = new List<string>();
		Weapons( failures );
		Cosmetic( failures );
		Character( failures );
		BodyStrokes( failures );
		return failures;
	}

	static PicassoAppearance Read( List<string> failures, string name, string code )
	{
		var result = new PicassoAppearanceReader().Read( code, null );
		if ( !result.IsGood ) failures.Add( $"{name}: doesn't read: line {result.FirstError().Line}: {result.FirstError().Message}\n{code}" );
		return result.Appearance;
	}

	// Written and read back: the same code again
	static PicassoAppearance Again( List<string> failures, string name, PicassoAppearance appearance )
	{
		var code = new PicassoAppearanceWriter().Write( appearance, null );
		var back = Read( failures, name + " written", code );
		var twice = new PicassoAppearanceWriter().Write( back, null );
		if ( twice != code ) failures.Add( $"{name}: written, read and written again it changed:\n{code}\n---\n{twice}" );
		return back;
	}

	static void Weapons( List<string> failures )
	{
		var code = "Weapon( \"" + M4 + "\" ).Original();\nWeapon( \"" + Pistol + "\" ).Skin( \"Gold rush\" ).Original();\n";
		var read = Read( failures, "weapons", code );
		var back = Again( failures, "weapons", read );
		foreach ( var appearance in new PicassoAppearance[] { read, back } )
		{
			if ( appearance.Weapons.Count != 2 )
			{
				failures.Add( "Two weapon lines didn't give two weapons" );
				continue;
			}
			var m4 = appearance.Weapons[0];
			if ( m4.Weapon != M4 || !m4.Original || m4.Plain || m4.Skin != "" || m4.Source != "" ) failures.Add( $"Weapon( m4 ).Original() read as original {m4.Original}, plain {m4.Plain}, skin [{m4.Skin}]" );
			var pistol = appearance.Weapons[1];
			if ( pistol.Weapon != Pistol || pistol.Original || !pistol.Plain || pistol.Skin != "Gold rush" || pistol.Source != "" ) failures.Add( $"A skin's .Original() read as original {pistol.Original}, plain {pistol.Plain}, skin [{pistol.Skin}]" );
		}
		var painted = new PicassoAppearanceReader().Read( "Weapon( \"" + M4 + "\" ).Original().Paint( \"Body\", Brush.Fill, Color.Parse( \"#ff0000\" ) );", null );
		if ( painted.IsGood ) failures.Add( "An original weapon with paint read without a mistake" );
	}

	static void Cosmetic( List<string> failures )
	{
		var code = "var hat = Wear( \"" + Beanie + "\" );\nhat.Size( 1.2 );\nhat.Colour( Finish.Clay, \"#e11103\", 1 );\nhat.Part( \"beanie_trim\", Finish.Chrome, 0.1, 0.5 );\n"
			+ "hat.Paint( \"Body\", Brush.Fill, Color.Parse( \"#295fc4\" ) );\nhat.Original();\n";
		var read = Read( failures, "cosmetic", code );
		var back = Again( failures, "cosmetic", read );
		foreach ( var appearance in new PicassoAppearance[] { read, back } )
		{
			var worn = appearance.Outfit.Cosmetics;
			if ( worn.Count != 1 )
			{
				failures.Add( "hat.Original() lost the hat" );
				continue;
			}
			var hat = worn[0];
			if ( hat.Item != Beanie || hat.Scale != 1.2f ) failures.Add( "hat.Original() changed where the hat sits or what it is" );
			if ( hat.Parts.Count != 0 || (hat.PaintCode ?? "") != "" || hat.Paint.Finish != "" || hat.Paint.Tint != new PicassoPaint().Tint )
				failures.Add( $"hat.Original() left colour or paint: parts {hat.Parts.Count}, paint [{hat.PaintCode}], finish [{hat.Paint.Finish}]" );
		}
		var later = Read( failures, "cosmetic then colour", "var cap = Wear( \"" + Beanie + "\" );\ncap.Original();\ncap.Colour( Finish.Clay, \"#e11103\", 1 );\n" );
		if ( later.Outfit.Cosmetics.Count != 1 || later.Outfit.Cosmetics[0].Paint.Finish != "Clay" ) failures.Add( "A colour after .Original() didn't stay" );
	}

	static void Character( List<string> failures )
	{
		var code = "Look.Skin( \"skin02\" );\nLook.Morph( \"smile\", 0.5 );\nPaint.Model( \"models/citizen/citizen.vmdl\" );\nPaint.Picture( \"skin\", new[] { \"iVBORw0KGgo=\" } );\nCharacter.Original();\n";
		var read = Read( failures, "character", code );
		var back = Again( failures, "character", read );
		foreach ( var appearance in new PicassoAppearance[] { read, back } )
		{
			var look = appearance.Outfit.Look;
			if ( look.Skin != "" || look.Morphs.Count != 0 || appearance.HasPaint() ) failures.Add( $"Character.Original() left skin [{look.Skin}], {look.Morphs.Count} morphs, paint {appearance.HasPaint()}" );
		}
		var after = Read( failures, "character then look", "Character.Original();\nLook.Skin( \"skin03\" );\n" );
		if ( after.Outfit.Look.Skin != "skin03" ) failures.Add( "A look after Character.Original() didn't stay" );
	}

	static void BodyStrokes( List<string> failures )
	{
		var appearance = new PicassoAppearance();
		appearance.PaintModel = "models/citizen/citizen.vmdl";
		var picture = new PicassoAppearancePicture();
		picture.Key = "body_mode_dark_03";
		picture.Png = "iVBORw0KGgoAAAANSUhEUg==";
		picture.Channels = "iVBORw0KGgoCHANNELS==";
		picture.Base = "iVBORw0KGgoBASE==";
		picture.Strokes = new List<PicassoItemPaintStroke>();
		var spray = new PicassoItemPaintStroke();
		spray.Tool = "spray";
		spray.Colour = "#e11103";
		spray.Softness = 0.25f;
		spray.Seed = 1907;
		spray.Points = "AAAAAgBBBBBg";
		spray.Part = PicassoPaintParts.Chest;
		spray.Finish = "Glow";
		spray.Opacity = 0.75f;
		spray.Scale = 2f;
		picture.Strokes.Add( spray );
		var fill = new PicassoItemPaintStroke();
		fill.Tool = "fill";
		fill.Colour = "#295fc4";
		fill.Part = PicassoPaintParts.Legs;
		picture.Strokes.Add( fill );
		appearance.Pictures.Add( picture );

		var back = Again( failures, "body strokes", appearance );
		if ( back.Pictures.Count != 1 )
		{
			failures.Add( "Body paint with strokes read back as " + back.Pictures.Count + " layers" );
			return;
		}
		var got = back.Pictures[0];
		if ( got.Key != picture.Key || got.Png != picture.Png || got.Channels != picture.Channels || got.Base != picture.Base || got.BaseChannels is not null )
			failures.Add( $"A layer's pictures read back as [{got.Key}] [{got.Png}] [{got.Channels}] [{got.Base}] [{got.BaseChannels}]" );
		if ( got.Strokes is null || got.Strokes.Count != 2 )
		{
			failures.Add( "A layer's strokes didn't read back" );
			return;
		}
		var a = got.Strokes[0];
		if ( a.Tool != "spray" || a.Colour != "#e11103" || a.Softness != 0.25f || a.Seed != 1907 || a.Points != spray.Points || a.Part != PicassoPaintParts.Chest
			|| a.Finish != "Glow" || a.Opacity != 0.75f || a.Scale != 2f )
			failures.Add( $"A body stroke read back as {a.Tool} {a.Colour} {a.Softness} {a.Seed} part {a.Part} {a.Finish} {a.Opacity} {a.Scale}" );
		var b = got.Strokes[1];
		if ( !b.Fills || b.Part != PicassoPaintParts.Legs || b.Edited ) failures.Add( $"A body fill read back as {b.Tool} part {b.Part} edited {b.Edited}" );

		// A picture alone (paint saved before strokes were kept) stays a picture: no strokes
		var plain = Read( failures, "picture only", "Paint.Model( \"m\" );\nPaint.Picture( \"skin\", new[] { \"AAAA\" } );\n" );
		if ( plain.Pictures.Count != 1 || plain.Pictures[0].Strokes is not null ) failures.Add( "A picture alone read as kept strokes" );
	}
}
