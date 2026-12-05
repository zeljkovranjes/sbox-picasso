/// <summary>
/// Engine-free checks of appearance code (<see cref="PicassoAppearanceWriter"/>, <see cref="PicassoAppearanceReader"/>,
/// <see cref="PicassoAppearanceDocs"/>): reading back what was written gives exactly the same appearance (empty, full,
/// every finish and motion, awkward texts and numbers), mistakes come with their line and column, oversized code is
/// refused, and every reference entry's example reads. <see cref="Run"/> returns the failures.
/// </summary>
public static class PicassoAppearanceCodeTests
{
	public static List<string> Run()
	{
		var failures = new List<string>();
		var catalog = Catalog();

		RoundTrip( failures, "empty", new PicassoAppearance(), catalog );
		RoundTrip( failures, "full", Full(), catalog );
		RoundTrip( failures, "full without a catalog", Full(), null );
		Finishes( failures, catalog );
		Motions( failures, catalog );
		Numbers( failures );
		Mistakes( failures, catalog );
		Oversize( failures, catalog );
		CosmeticPaintCap( failures, catalog );
		Docs( failures, catalog );
		return failures;
	}

	static PicassoAppearanceCatalog Catalog()
	{
		var catalog = new PicassoAppearanceCatalog();
		var halo = new PicassoEffectShare();
		halo.Name = "Halo";
		halo.Source = "var ring = Sprite();\nring.Size = 4;";
		catalog.Effects.Add( halo );
		return catalog;
	}

	static PicassoAppearance Full()
	{
		var appearance = new PicassoAppearance();
		var outfit = appearance.Outfit;
		outfit.Name = "Night \"runner\" \\ two\nlines";
		outfit.Model = "models/citizen/citizen.vmdl";
		outfit.Created = 638700000123456789L;

		var look = outfit.Look;
		look.Skin = "skin02";
		look.SetBodyGroup( "head", 1 );
		look.SetBodyGroup( "legs", 0 );
		look.SetMorph( "brow_raise", 0.4f );
		look.SetMorph( "smile", 1f / 3f );
		look.SetMorph( "jaw", 0f );
		look.SetMorph( "tiny", 0.000012345f );
		var chest = look.Paint( "chest" );
		chest.Finish = "Gold";
		chest.Hue = 0.12f;
		chest.Tint = 0.8f;
		chest.Motion = "Rainbow";
		chest.Speed = 2.5f;
		chest.Palette = "#ff3333 #00ff00";
		var face = look.Paint( "face" );
		face.Hue = 0.987654f;
		face.Tint = 0.5f;
		var feet = look.Paint( "feet" );
		feet.Finish = "Matte black";
		feet.Speed = 3f;
		// Body proportions and eyes travel too (the proportions were once dropped by code)
		look.SetBodyAmount( "height", 0.5f );
		look.SetBodyAmount( "arm_thickness", -1f / 3f );
		look.SetBodyAmount( "head", 0.000012345f );
		var eyes = look.EyesOrNew();
		eyes.Colour = "#3a6ea5";
		eyes.IrisSize = 1.1f;
		eyes.PupilSize = 0.9f;
		eyes.Sclera = "#f2e3c4";
		eyes.RightColour = "#6d8065";
		eyes.Glow = "#ffd400";
		eyes.GlowStrength = 0.6f;
		eyes.Pattern = 42f;

		var beanie = new PicassoCosmetic();
		beanie.Item = "models/citizen_clothes/hat/beanie/beanie.clothing";
		beanie.Forward = 0.5f;
		beanie.Up = -1.25f;
		beanie.Yaw = 15f;
		beanie.Roll = -370.5f;
		beanie.Scale = 1.1f;
		beanie.Paint.Finish = "Clay";
		beanie.Paint.Hue = 0.7f;
		beanie.Paint.Tint = 1f;
		var trim = new PicassoPaint();
		trim.Part = "beanie_trim";
		trim.Finish = "Chrome";
		trim.Hue = 0.1f;
		trim.Tint = 0.5f;
		trim.Motion = "Pulse";
		beanie.Parts.Add( trim );
		var plain = new PicassoPaint();
		plain.Part = "band";
		beanie.Parts.Add( plain );
		beanie.PaintCode = PaintedCode();
		outfit.Cosmetics.Add( beanie );

		var second = new PicassoCosmetic();
		second.Item = "models/citizen_clothes/hat/beanie/beanie.clothing";
		second.Paint.Motion = "Glow";
		outfit.Cosmetics.Add( second );

		var odd = new PicassoCosmetic();
		odd.Item = "models/9 odd/var.clothing";
		odd.Pitch = 1e-7f;
		outfit.Cosmetics.Add( odd );

		// One of your s&box avatar's own items, edited, and two taken off
		var shirt = new PicassoCosmetic();
		shirt.Item = "models/citizen_clothes/shirt/chef_shirt/chef_shirt.clothing";
		shirt.Avatar = true;
		shirt.Paint.Finish = "Clay";
		shirt.Paint.Tint = 0.5f;
		outfit.Cosmetics.Add( shirt );
		appearance.AvatarRemoved.Add( "models/citizen_clothes/shoes/trainers/trainers.clothing" );
		appearance.AvatarRemoved.Add( "models/cosmetics/bugulma/teashade_sunglasses/black_teashade.clothing" );

		appearance.PaintModel = "models/citizen/citizen.vmdl";
		var small = new PicassoAppearancePicture();
		small.Key = "citizen_skin";
		small.Png = "iVBORw0KGgo=";
		appearance.Pictures.Add( small );
		var big = new PicassoAppearancePicture();
		big.Key = "citizen_head";
		var png = new System.Text.StringBuilder();
		for ( int i = 0; i < 1500; i++ ) png.Append( "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789+/"[(i * 7) % 64] );
		big.Png = png.ToString();
		appearance.Pictures.Add( big );

		var halo = new PicassoEffectShare();
		halo.Name = "Halo";
		halo.Source = "var ring = Sprite();\nring.Size = 4;";
		appearance.Effects.Add( halo );
		var glow = new PicassoEffectShare();
		glow.Name = "Glow \"mine\"";
		var source = new System.Text.StringBuilder();
		source.Append( "// a long effect\nvar glow = Sprite();\n\tglow.Color = Color.Parse( \"#7af0ff\" ); // a \\ backslash\n" );
		for ( int i = 0; i < 40; i++ ) source.Append( "glow.Size = 2 + Math.Sin( t * " + i + " );" );
		source.Append( "\n" );
		glow.Source = source.ToString();
		appearance.Effects.Add( glow );

		var named = new PicassoAppearanceWeapon();
		named.Weapon = "weapons/pistol/w_pistol.vmdl";
		named.Skin = "Gold rush";
		appearance.Weapons.Add( named );
		var coded = new PicassoAppearanceWeapon();
		coded.Weapon = "weapons/smg/w_smg.vmdl";
		coded.Source = "Skin.Finish = \"Gold\";\nPart( \"Barrel\" ).Color = Color.Parse( \"#e11103\" );\n";
		var paintedLook = new PicassoItemSkinSource().Read( coded.Source + PaintedCode() );
		coded.Source = new PicassoItemSkinSource().Write( paintedLook );
		appearance.Weapons.Add( coded );
		var both = new PicassoAppearanceWeapon();
		both.Weapon = "weapons/rpg/w_rpg.vmdl";
		both.Skin = "Mine";
		both.Source = "Skin.Motion = \"Rainbow\";";
		appearance.Weapons.Add( both );
		return appearance;
	}

	// Brush strokes as item code: a spray stroke long enough to be written in pieces, a fill, and a marker on "Barrel"
	static string PaintedCode()
	{
		var points = new System.Text.StringBuilder();
		for ( int i = 0; i < 60; i++ ) PicassoItemPaintPoints.Add( points, i * 61, 4000 - i * 33, 64 + i );
		var look = new PicassoItemLook();
		var spray = new PicassoItemPaintStroke();
		spray.Tool = "spray";
		spray.Colour = "#e11103";
		spray.Softness = 0.35f;
		spray.Seed = 1907;
		spray.Points = points.ToString();
		look.Part( "Body" ).Strokes.Add( spray );
		var fill = new PicassoItemPaintStroke();
		fill.Tool = "fill";
		fill.Colour = "#295fc4";
		look.Part( "Grip" ).Strokes.Add( fill );
		var marker = new PicassoItemPaintStroke();
		marker.Tool = "marker";
		marker.Colour = "#ffffff";
		marker.Softness = 0f;
		marker.Seed = 3;
		marker.Points = "AAAAAgBBBBBg";
		look.Part( "Barrel" ).Strokes.Add( marker );
		return new PicassoItemSkinSource().Write( look );
	}

	static void RoundTrip( List<string> failures, string name, PicassoAppearance appearance, PicassoAppearanceCatalog catalog )
	{
		var code = new PicassoAppearanceWriter().Write( appearance, catalog );
		var again = new PicassoAppearanceWriter().Write( appearance, catalog );
		if ( code != again ) failures.Add( $"{name}: writing twice gave different code" );

		var result = new PicassoAppearanceReader().Read( code, catalog );
		if ( !result.IsGood )
		{
			failures.Add( $"{name}: its code doesn't read: {result.FirstError()}\n{code}" );
			return;
		}

		var wanted = Describe( appearance );
		var got = Describe( result.Appearance );
		if ( wanted != got ) failures.Add( $"{name}: read back differently:\n{Difference( wanted, got )}\n{code}" );
	}

	static void Finishes( List<string> failures, PicassoAppearanceCatalog catalog )
	{
		foreach ( var finish in new PicassoFinishes().All )
		{
			var appearance = new PicassoAppearance();
			var paint = appearance.Outfit.Look.Paint( "chest" );
			paint.Finish = finish.Name;
			paint.Tint = 0.5f;
			var cosmetic = new PicassoCosmetic();
			cosmetic.Item = "models/citizen_clothes/shoes/trainers/trainers.clothing";
			cosmetic.Paint.Finish = finish.Name;
			appearance.Outfit.Cosmetics.Add( cosmetic );
			RoundTrip( failures, "finish " + finish.Name, appearance, catalog );

			var code = new PicassoAppearanceWriter().Write( appearance, catalog );
			if ( code.IndexOf( "Finish." + PicassoAppearanceReader.FinishIdentifier( finish.Name ) ) < 0 ) failures.Add( $"Finish {finish.Name} isn't written as a Finish name" );
		}
	}

	static void Motions( List<string> failures, PicassoAppearanceCatalog catalog )
	{
		foreach ( var motion in catalog.Motions )
		{
			var appearance = new PicassoAppearance();
			var paint = appearance.Outfit.Look.Paint( "hands" );
			paint.Motion = motion;
			paint.Speed = 0.75f;
			RoundTrip( failures, "motion " + motion, appearance, catalog );
		}

		if ( catalog.Motions.Count < 8 ) failures.Add( $"Only {catalog.Motions.Count} motions" );
	}

	static void Numbers( List<string> failures )
	{
		var numbers = new PicassoAppearanceNumbers();
		var lexer = new PicassoFxLexer();
		var values = new List<float> { 0f, 1f, -1f, 0.1f, 0.4f, 1f / 3f, 2f / 3f, 0.6f, 1.1f, 123.456f, -370.5f, 1e-7f, 3.4e38f, 1e9f, 16777217f, 0.000012345f, 0.99999994f };
		for ( int i = 1; i < 200; i++ ) values.Add( i * 0.0137f );
		foreach ( var value in values )
		{
			var text = numbers.Write( value );
			var negative = text.StartsWith( "-" );
			if ( !lexer.Read( negative ? text.Substring( 1 ) : text ) || lexer.Tokens[0].Kind != PicassoFxToken.Number )
			{
				failures.Add( $"Number {text} doesn't read" );
				continue;
			}

			var back = (float)lexer.Tokens[0].Amount;
			if ( negative ) back = -back;
			if ( back != value ) failures.Add( $"Number {text} reads back as another float" );
		}

		if ( numbers.Write( 0.4f ) != "0.4" ) failures.Add( $"0.4 was written {numbers.Write( 0.4f )}" );
		if ( numbers.Write( -12f ) != "-12" ) failures.Add( $"-12 was written {numbers.Write( -12f )}" );
	}

	static void Mistakes( List<string> failures, PicassoAppearanceCatalog catalog )
	{
		Mistake( failures, catalog, "Look.Skin( 1 );", "1", "text" );
		Mistake( failures, catalog, "Look.Morph( \"a\", 0.2 );\nfor ( ;; ) { }", "for", "isn't read" );
		Mistake( failures, catalog, "Look.Colour( \"chest\", Finish.Platinum, 0.1, 0.2 );", "Platinum", "No finish" );
		Mistake( failures, catalog, "Look.Colour( \"tail\", Finish.Gold, 0.1, 0.2 );", "\"tail\"", "No piece" );
		Mistake( failures, catalog, "Look.Morph( \"a\", 2 );", "2", "0 to 1" );
		Mistake( failures, catalog, "Look.Body( \"tail\", 0.5 );", "\"tail\"", "No body proportion" );
		Mistake( failures, catalog, "Look.Body( \"height\", 1.5 );", "1.5", "-1 to 1" );
		Mistake( failures, catalog, "Look.Eyes( \"blue\", 1, 1 );", "\"blue\"", "#rrggbb" );
		Mistake( failures, catalog, "Look.Eyes( \"#3a6ea5\", 3, 1 );", "3, 1", "iris size" );
		Mistake( failures, catalog, "Look.EyeGlow( \"#ffd400\", 2 );", "2", "0 to 1" );
		Mistake( failures, catalog, "Look.EyePattern( 101 );", "101", "0 to 100" );
		Mistake( failures, catalog, "hat.Move( 1, 2, 3 );", "hat", "Nothing called" );
		Mistake( failures, catalog, "var hat = Wear( \"a\" );\nhat.Spin( 1 );", "Spin", "no 'Spin'" );
		Mistake( failures, catalog, "var hat = Wear( \"a\" );\nhat.Move( 1, 2 );", "Move", "Takes 3" );
		Mistake( failures, catalog, "var hat = Wear( \"a\" );\nhat.Motion( \"Pulse\" );", "Motion", "follows" );
		Mistake( failures, catalog, "Look.Colour( \"chest\", Finish.Gold, 0.1, 0.2 ).Motion( \"Disco\" );", "\"Disco\"", "No motion" );
		Mistake( failures, catalog, "Look.Colour( \"chest\", Finish.Gold, 0.1, 0.2 ).Motion( \"Pulse\", 1, \"#ff0000 red\" );", "\"#ff0000 red\"", "palette" );
		Mistake( failures, catalog, "Effects.Wear( \"Nope\" );", "\"Nope\"", "None of your effects" );
		Mistake( failures, catalog, "Weapon( \"w\" );", ";", "Give the weapon a skin" );
		Mistake( failures, catalog, "Look.Skin( \"a\" )", "", "Expected ;" );
		Mistake( failures, catalog, "Look.Skin( \"a );", "\"a", "never closed" );
		Mistake( failures, catalog, "Look.Skin( \"a\" ); Log.Info( \"hi\" );", "Log", "Nothing called" );
		Mistake( failures, catalog, "var Look = Wear( \"a\" );", "Look =", "Name the cosmetic" );
		Mistake( failures, catalog, "Look.Colour( \"chest\", Finish.Gold, new Color( 2, 0, 0 ), 0.2 );", "2,", "channels" );

		var items = Catalog();
		items.Items = new List<string> { "models/citizen_clothes/hat/beanie/beanie.clothing" };
		Mistake( failures, items, "var hat = Wear( \"models/unknown.clothing\" );", "\"models/unknown.clothing\"", "No cosmetic" );
		var groups = Catalog();
		groups.BodyGroups = new List<string> { "head" };
		groups.BodyGroupChoices = new List<int> { 3 };
		Mistake( failures, groups, "Look.BodyGroup( \"head\", 3 );", "3", "choices 0 to 2" );
		Mistake( failures, groups, "Look.BodyGroup( \"tail\", 0 );", "\"tail\"", "no body group" );

		// A look for another character isn't checked against this one's names
		groups.Character = "models/citizen/citizen.vmdl";
		var result = new PicassoAppearanceReader().Read( "Outfit.Character( \"models/other.vmdl\" );\nLook.BodyGroup( \"tail\", 7 );", groups );
		if ( !result.IsGood ) failures.Add( $"Another character's look was checked against this one: {result.FirstError()}" );
		Mistake( failures, groups, "Outfit.Character( \"models/citizen/citizen.vmdl\" );\nLook.BodyGroup( \"tail\", 0 );", "\"tail\"", "no body group" );

		// Every mistake is found, and the good lines between still read
		result = new PicassoAppearanceReader().Read( "Look.Skin( 1 );\nLook.Morph( \"brow\", 0.5 );\nLook.Fly( 2 );\n", catalog );
		if ( result.Errors.Count != 2 || result.Errors[0].Line != 1 || result.Errors[1].Line != 3 ) failures.Add( $"Two mistakes gave {result.Errors.Count}: {string.Join( "; ", result.Errors )}" );
		if ( result.Appearance.Outfit.Look.Morph( "brow" ) != 0.5f ) failures.Add( "A good line between mistakes wasn't read" );

		// A colour as a hue
		result = new PicassoAppearanceReader().Read( "Look.Colour( \"chest\", Finish.None, \"#00ff00\", 1 );\nLook.Colour( \"face\", Finish.None, Color.Parse( \"#0000ff\" ), 1 );\nLook.Colour( \"legs\", Finish.None, new Color( 1, 0, 0 ), 1 );", catalog );
		var look = result.Appearance.Outfit.Look;
		if ( !result.IsGood || Math.Abs( look.FindPaint( "chest" ).Hue - 1f / 3f ) > 1e-5f || Math.Abs( look.FindPaint( "face" ).Hue - 2f / 3f ) > 1e-5f || look.FindPaint( "legs" ).Hue != 0f )
			failures.Add( $"Colours as hues read wrong: {result.FirstError()}" );
	}

	// The first mistake in code is at 'at' (its first character; "" for the end) and says 'says'
	static void Mistake( List<string> failures, PicassoAppearanceCatalog catalog, string code, string at, string says )
	{
		var result = new PicassoAppearanceReader().Read( code, catalog );
		if ( result.IsGood )
		{
			failures.Add( $"No mistake found in: {code}" );
			return;
		}

		var offset = at == "" ? code.Length : code.IndexOf( at );
		var line = 1;
		var column = 1;
		for ( int i = 0; i < offset; i++ )
		{
			if ( code[i] == '\n' )
			{
				line++;
				column = 1;
			}
			else column++;
		}

		var error = result.FirstError();
		if ( error.Line != line || error.Column != column ) failures.Add( $"Mistake in `{code}` at {error.Line}:{error.Column}, wanted {line}:{column} ({error.Message})" );
		if ( error.Message.IndexOf( says ) < 0 ) failures.Add( $"Mistake in `{code}` says \"{error.Message}\", wanted \"{says}\"" );
	}

	static void Oversize( List<string> failures, PicassoAppearanceCatalog catalog )
	{
		var code = new System.Text.StringBuilder();
		while ( code.Length <= PicassoAppearanceReader.MostLength ) code.Append( "// filler line to make the code too big\n" );
		var result = new PicassoAppearanceReader().Read( code.ToString(), catalog );
		var error = result.FirstError();
		if ( error is null || error.Line != 1 || error.Column != 1 || error.Message.IndexOf( "96 KB" ) < 0 ) failures.Add( $"Oversized code wasn't refused: {error}" );

		var fits = code.ToString().Substring( 0, PicassoAppearanceReader.MostLength - 200 );
		fits = fits.Substring( 0, fits.LastIndexOf( '\n' ) + 1 ) + "Look.Skin( \"a\" );";
		result = new PicassoAppearanceReader().Read( fits, catalog );
		if ( !result.IsGood || result.Appearance.Outfit.Look.Skin != "a" ) failures.Add( $"Code just under the limit didn't read: {result.FirstError()}" );
	}

	// A cosmetic painted up to its cap reads back stroke for stroke, and each stroke that would take its paint past the
	// cap is refused at its own line, as when its whole paint was read and written again for every stroke
	static void CosmeticPaintCap( List<string> failures, PicassoAppearanceCatalog catalog )
	{
		var items = new PicassoItemSkinSource();
		var painted = new PicassoItemLook();
		for ( int i = 0; items.Write( painted ).Length <= PicassoCosmetic.MostPaint + 400; i++ )
		{
			var stroke = new PicassoItemPaintStroke();
			stroke.Tool = i % 4 == 0 ? "marker" : "spray";
			stroke.Colour = "#e11103";
			stroke.Softness = 0.25f;
			stroke.Seed = i % 3 == 0 ? 7 : 100000 + i;
			stroke.Points = i % 2 == 0 ? "AAAAAgBBBBBg" : "AAAAAgBBBBBgCCCCCg";
			painted.Part( i % 5 == 0 ? "Trim" : "Body" ).Strokes.Add( stroke );
		}

		// What reading stroke by stroke keeps: each stroke in the order written, unless the paint's code goes past the cap
		var kept = new PicassoItemLook();
		var refused = 0;
		foreach ( var part in painted.Parts )
		{
			foreach ( var stroke in part.Strokes )
			{
				var into = kept.Part( part.Name );
				into.Strokes.Add( stroke );
				if ( items.Write( kept ).Length <= PicassoCosmetic.MostPaint ) continue;
				into.Strokes.RemoveAt( into.Strokes.Count - 1 );
				if ( into.Strokes.Count == 0 ) kept.Parts.RemoveAt( kept.Parts.Count - 1 );
				refused++;
			}
		}

		var appearance = new PicassoAppearance();
		var hat = new PicassoCosmetic();
		hat.Item = "models/citizen_clothes/hat/beanie/beanie.clothing";
		hat.PaintCode = items.Write( painted );
		appearance.Outfit.Cosmetics.Add( hat );
		var code = new PicassoAppearanceWriter().Write( appearance, catalog );
		var result = new PicassoAppearanceReader().Read( code, catalog );
		var lines = code.Split( '\n' );
		foreach ( var error in result.Errors )
			if ( error.Message.IndexOf( "characters of paint" ) < 0 || lines[error.Line - 1].IndexOf( ".Paint( " ) < 0 ) failures.Add( $"Cosmetic paint: unexpected mistake {error.Line}:{error.Column} {error.Message}" );
		if ( refused == 0 || result.Errors.Count != refused ) failures.Add( $"Cosmetic paint past its cap: {result.Errors.Count} strokes refused, {refused} expected" );
		var read = result.Appearance.Outfit.Cosmetics.Count == 1 ? result.Appearance.Outfit.Cosmetics[0].PaintCode : null;
		if ( read != items.Write( kept ) ) failures.Add( $"Cosmetic paint read back differently:\n{read}\nexpected\n{items.Write( kept )}" );
	}

	static void Docs( List<string> failures, PicassoAppearanceCatalog catalog )
	{
		var docs = new PicassoAppearanceDocs( catalog );
		var effects = new PicassoFxDocs( new PicassoFxLibrary() );
		var own = effects.Entries.Count;
		// Open in the code window, appearance code's entries stand in for the effects language's of the same key (Wear)
		effects.SetExtra( docs.Entries );
		var keys = new List<string>();
		foreach ( var entry in docs.Entries )
		{
			if ( keys.Contains( entry.Key ) ) failures.Add( $"Reference key {entry.Key} twice" );
			keys.Add( entry.Key );
			var shown = effects.Find( entry.Key );
			if ( shown is null || shown.Summary != entry.Summary ) failures.Add( $"Reference key {entry.Key} shows the effects language's entry in appearance code" );
			if ( entry.Summary == "" || entry.Example == "" || entry.Signature == "" || entry.Name == "" ) failures.Add( $"{entry.Key}: no name, signature, description or example" );
			var result = new PicassoAppearanceReader().Read( entry.Example, catalog );
			if ( !result.IsGood ) failures.Add( $"{entry.Key}: its example doesn't read: {result.FirstError()}" );
		}
		effects.SetExtra( null );
		var fresh = new PicassoFxDocs( new PicassoFxLibrary() );
		if ( effects.Entries.Count != own ) failures.Add( $"Closing appearance code left {effects.Entries.Count - own} entries in the effects reference" );
		foreach ( var entry in docs.Entries )
		{
			var back = effects.Find( entry.Key );
			var language = fresh.Find( entry.Key );
			if ( (back is null) != (language is null) || (back is not null && back.Summary != language.Summary) ) failures.Add( $"Reference key {entry.Key} isn't the effects language's again after appearance code closed" );
		}

		var wanted = new List<string> { "Appearance code", "Outfit.Name", "Outfit.Character", "Outfit.Created", "Look.Skin", "Look.BodyGroup", "Look.Morph", "Look.Colour", "Wear", ".Move", ".Turn", "Wear.Size", ".Colour", "Wear.Part", ".Motion", "Paint.Model", "Paint.Picture", "Effects.Wear", "Effects.Code", "Weapon.Skin", "Weapon.Code", "Finish.None" };
		foreach ( var finish in catalog.Finishes ) wanted.Add( "Finish." + PicassoAppearanceReader.FinishIdentifier( finish ) );
		foreach ( var motion in catalog.Motions ) wanted.Add( "Motion." + motion );
		foreach ( var key in wanted )
			if ( !keys.Contains( key ) ) failures.Add( $"No reference entry for {key}" );
	}

	// ---- Every field, as text: two appearances are the same when these are

	static string Describe( PicassoAppearance appearance )
	{
		var text = new System.Text.StringBuilder();
		var outfit = appearance.Outfit;
		text.Append( $"outfit [{outfit.Name}] [{outfit.Model}] {outfit.Created} effects [{outfit.Effects}] paint [{outfit.Paint}]\n" );
		var look = outfit.Look;
		text.Append( $"skin [{look.Skin}]\n" );
		foreach ( var choice in look.BodyGroups ) text.Append( $"group [{choice.Group}] {choice.Choice}\n" );
		foreach ( var morph in look.Morphs ) text.Append( $"morph [{morph.Morph}] {Bits( morph.Weight )}\n" );
		foreach ( var paint in look.Paints ) text.Append( "look " + Paint( paint ) + "\n" );
		foreach ( var amount in look.Body ) text.Append( $"body [{amount.Dial}] {Bits( amount.Amount )}\n" );
		var eyes = look.Eyes ?? new PicassoEyes();
		if ( eyes.IsSet() )
			text.Append( $"eyes [{eyes.Colour}] [{eyes.RightColour}] {Bits( eyes.Iris() )} {Bits( eyes.Pupil() )} [{eyes.Sclera}] [{eyes.Glow}] {Bits( eyes.Strength() )} {Bits( eyes.PatternSeed() )}\n" );
		foreach ( var cosmetic in outfit.Cosmetics )
		{
			text.Append( $"cosmetic [{cosmetic.Item}] avatar {cosmetic.Avatar} {Bits( cosmetic.Forward )} {Bits( cosmetic.Left )} {Bits( cosmetic.Up )} {Bits( cosmetic.Pitch )} {Bits( cosmetic.Yaw )} {Bits( cosmetic.Roll )} {Bits( cosmetic.Scale )} {Paint( cosmetic.Paint )}\n" );
			foreach ( var part in cosmetic.Parts ) text.Append( "  part " + Paint( part ) + "\n" );
			text.Append( $"  paint [{cosmetic.PaintCode}]\n" );
		}
		foreach ( var removed in appearance.AvatarRemoved ) text.Append( $"avatar off [{removed}]\n" );

		text.Append( $"paint model [{appearance.PaintModel}]\n" );
		foreach ( var picture in appearance.Pictures ) text.Append( $"picture [{picture.Key}] [{picture.Png}]\n" );
		foreach ( var effect in appearance.Effects ) text.Append( $"effect [{effect.Name}] [{effect.Source}]\n" );
		foreach ( var weapon in appearance.Weapons ) text.Append( $"weapon [{weapon.Weapon}] [{weapon.Skin}] [{weapon.Source}]\n" );
		return text.ToString();
	}

	static string Paint( PicassoPaint paint ) => $"[{paint.Part}] [{paint.Finish}] {Bits( paint.Hue )} {Bits( paint.Tint )} [{paint.Motion}] {Bits( paint.Speed )} [{paint.Palette}]";

	// A float exactly: "R" writes the text that reads back to the same float
	static string Bits( float value ) => value.ToString( "R" );

	static string Difference( string wanted, string got )
	{
		var a = wanted.Split( '\n' );
		var b = got.Split( '\n' );
		for ( int i = 0; i < Math.Max( a.Length, b.Length ); i++ )
		{
			var x = i < a.Length ? a[i] : "(none)";
			var y = i < b.Length ? b[i] : "(none)";
			if ( x != y ) return $"  wanted: {x}\n  got:    {y}";
		}

		return "(same)";
	}
}
