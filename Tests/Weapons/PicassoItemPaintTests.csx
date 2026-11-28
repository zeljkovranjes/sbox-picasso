/// <summary>
/// Engine-free checks of painting on items: packed points read back exactly (and wrap), a stroke written as skin code
/// reads back the same (spray, fill, eraser; mistakes reported, the cap kept), a stroke played back from its points lays
/// exactly the pixels it laid live, a fill and dabs keep to their part's mask, the triangle maths (ray hits, barycentric
/// weights, texture coordinates, texture units per inch), paint targets, and a named weapon skin's strokes written as
/// appearance code read back to the same skin. <see cref="Run"/> returns the failures.
/// </summary>
public static class PicassoItemPaintTests
{
	public static List<string> Run()
	{
		var failures = new List<string>();
		Points( failures );
		Code( failures );
		PlayBack( failures );
		Masks( failures );
		Triangles( failures );
		Targets( failures );
		NamedSkin( failures );
		return failures;
	}

	static void Points( List<string> failures )
	{
		var packed = new System.Text.StringBuilder();
		PicassoItemPaintPoints.Add( packed, 0, 4095, 1 );
		PicassoItemPaintPoints.Add( packed, 1234, 77, 4095 );
		var text = packed.ToString();
		if ( text.Length != PicassoItemPaintPoints.Width * 2 || !PicassoItemPaintPoints.Valid( text ) ) failures.Add( "Two packed points aren't 12 valid characters: " + text );
		if ( PicassoItemPaintPoints.Count( text ) != 2 ) failures.Add( "Packed points don't count 2" );
		var wanted = new int[] { 0, 4095, 1, 1234, 77, 4095 };
		for ( int i = 0; i < 6; i++ )
			if ( PicassoItemPaintPoints.Read( text, i / 3, i % 3 ) != wanted[i] ) failures.Add( "Packed value " + i + " read back as " + PicassoItemPaintPoints.Read( text, i / 3, i % 3 ) );
		if ( PicassoItemPaintPoints.Coordinate( 1.25f ) != 1024 || PicassoItemPaintPoints.Coordinate( -0.25f ) != 3072 ) failures.Add( "Coordinates don't wrap into 0 to 1" );
		if ( PicassoItemPaintPoints.Radius( 0f ) != 1 || PicassoItemPaintPoints.Radius( 2.5f ) != 160 ) failures.Add( "Radii aren't kept in 64ths of a texel" );
		if ( PicassoItemPaintPoints.Valid( "AAAAA" ) || PicassoItemPaintPoints.Valid( "AAAAA\"" ) ) failures.Add( "Broken points were taken as valid" );
	}

	static PicassoItemPaintStroke Stroke( string tool, string colour, float softness, int seed, string points )
	{
		var stroke = new PicassoItemPaintStroke();
		stroke.Tool = tool;
		stroke.Colour = colour;
		stroke.Softness = softness;
		stroke.Seed = seed;
		stroke.Points = points;
		return stroke;
	}

	static string Packed( int count, int start )
	{
		var packed = new System.Text.StringBuilder();
		for ( int i = 0; i < count; i++ ) PicassoItemPaintPoints.Add( packed, start + i * 40, 2048 + (i % 7) * 30, 300 + i * 9 );
		return packed.ToString();
	}

	static void Code( List<string> failures )
	{
		var source = new PicassoItemSkinSource();
		var look = new PicassoItemLook();
		look.Whole.Colour = "#3a3d42";
		var front = look.Part( "Front" );
		front.Colour = "#e11103";
		front.Strokes.Add( Stroke( "spray", "#e11103", 0.5f, 1907, Packed( 30, 100 ) ) );
		front.Strokes.Add( Stroke( "eraser", "#ffffff", 0.25f, 12, Packed( 5, 900 ) ) );
		look.Part( "Grip" ).Strokes.Add( Stroke( "fill", "#295fc4", 0.5f, 0, "" ) );

		var code = source.Write( look );
		var back = source.Read( code );
		if ( source.Errors.Count > 0 ) failures.Add( "Painted skin code has mistakes: " + source.Errors[0] + "\n" + code );
		if ( source.Write( back ) != code ) failures.Add( "Painted skin code didn't read back the same:\n" + code + "\n---\n" + source.Write( back ) );
		var readFront = back.Find( "Front" );
		if ( readFront is null || readFront.Strokes.Count != 2 || readFront.Strokes[0].Seed != 1907 || readFront.Strokes[0].Points != front.Strokes[0].Points || readFront.Strokes[1].Tool != "eraser" )
			failures.Add( "The Front part's strokes didn't read back" );
		var grip = back.Find( "Grip" );
		if ( grip is null || grip.Strokes.Count != 1 || !grip.Strokes[0].Fills || grip.Strokes[0].Colour != "#295fc4" ) failures.Add( "The Grip fill didn't read back" );
		if ( !back.HasPaint || back.HasParts != true ) failures.Add( "A painted look doesn't say it has paint and a part's look" );
		if ( !code.Contains( "Part( \"Grip\" ).Paint( Brush.Fill, Color.Parse( \"#295fc4\" ) );" ) ) failures.Add( "A fill isn't written as Paint( Brush.Fill, colour ):\n" + code );

		// Strokes aren't a look: a part with only strokes still follows the whole item's colour
		var merged = new PicassoItemPaint();
		merged.Merge( grip, back.Whole );
		if ( merged.Colour != "#3a3d42" || merged.Strokes.Count != 0 ) failures.Add( "Merging a stroked part changed its look or carried its strokes" );

		var bad = source.Read( "Skin.Paint( Brush.Spray, Color.Parse( \"#ffffff\" ), 0.5, 1, \"AAAAAA\" );\nPart( \"A\" ).Paint( Brush.Mop, Color.Parse( \"#ffffff\" ) );\nPart( \"A\" ).Paint( Brush.Spray, Color.Parse( \"#ffffff\" ), 2, 1, \"AAAAAA\" );\nPart( \"A\" ).Paint( Brush.Spray, Color.Parse( \"#ffffff\" ), 0.5, 1, \"AAA\" );\nPart( \"A\" ).Paint( Brush.Fill, Color.Parse( \"#ffffff\" ) );" );
		if ( source.Errors.Count != 4 ) failures.Add( "Expected 4 mistakes in bad paint code, got " + source.Errors.Count + ": " + string.Join( " | ", source.Errors ) );
		var a = bad.Find( "A" );
		if ( a is null || a.Strokes.Count != 1 ) failures.Add( "The good fill among bad paint statements wasn't kept" );

		// The cap: strokes past MostPaint are refused
		var big = new PicassoItemLook();
		var part = big.Part( "Body" );
		for ( int i = 0; i < 30; i++ ) part.Strokes.Add( Stroke( "brush", "#ffffff", 0.5f, i, Packed( 60, i ) ) );
		var capped = source.Read( source.Write( big ) );
		if ( capped.PaintLength() > PicassoItemLook.MostPaint || capped.Find( "Body" ).Strokes.Count >= 30 || source.Errors.Count == 0 ) failures.Add( "Paint past the cap was read" );
	}

	// A stroke laid live (points added as they come, the ones too close passed over) and the same stroke played back
	// from what was kept lay the same pixels
	static void PlayBack( List<string> failures )
	{
		var tools = new PicassoPaintTools();
		foreach ( var name in new List<string> { "brush", "spray", "glow", "airbrush", "marker" } )
		{
			var stroke = Stroke( name, "#40a0ff", 0.4f, 77, "" );
			var live = new PicassoPaintRaster( PicassoItemPaintPoints.Size );
			var brush = new PicassoPaintBrush();
			PicassoItemPaintPlayer.Dress( brush, stroke, tools );
			var run = new PicassoPaintStrokeRun();
			run.Begin( live, brush, 1, stroke.Seed );
			var kept = new System.Text.StringBuilder();
			for ( int i = 0; i < 40; i++ )
			{
				var u = PicassoItemPaintPoints.Coordinate( 0.2f + i * 0.004f + (i % 5) * 0.0003f );
				var v = PicassoItemPaintPoints.Coordinate( 0.5f + MathF.Sin( i * 0.3f ) * 0.05f );
				var r = PicassoItemPaintPoints.Radius( 3f + (i % 3) );
				if ( run.Add( PicassoItemPaintPoints.CoordinateOf( u ), PicassoItemPaintPoints.CoordinateOf( v ), PicassoItemPaintPoints.RadiusOf( r ) ) )
					PicassoItemPaintPoints.Add( kept, u, v, r );
			}
			stroke.Points = kept.ToString();

			var played = new PicassoPaintRaster( PicassoItemPaintPoints.Size );
			var player = new PicassoItemPaintPlayer();
			player.Start( played, new List<PicassoItemPaintStroke> { stroke }, 1 );
			var steps = 0;
			while ( !player.Step( 5000f ) && steps < 10000 ) steps++;
			if ( !live.HasPaint ) failures.Add( name + ": the live stroke laid nothing" );
			var different = 0;
			for ( int i = 0; i < live.Pixels.Length; i++ )
			{
				var x = live.Pixels[i];
				var y = played.Pixels[i];
				if ( x.r != y.r || x.g != y.g || x.b != y.b || x.a != y.a ) different++;
			}
			if ( different > 0 ) failures.Add( name + ": played back, " + different + " pixels differ from the live stroke" );
		}
	}

	static void Masks( List<string> failures )
	{
		var size = PicassoItemPaintPoints.Size;
		var raster = new PicassoPaintRaster( size );
		var mask = new Color32[size * size];
		// The left half belongs to the part
		for ( int y = 0; y < size; y++ )
			for ( int x = 0; x < size / 2; x++ ) mask[y * size + x] = new Color32( (byte)1, (byte)0, (byte)0, (byte)255 );
		raster.Mask = mask;
		raster.Fill( 1, new Color( 1f, 0f, 0f ) );
		var inside = 0;
		var outside = 0;
		for ( int i = 0; i < raster.Pixels.Length; i++ )
		{
			if ( raster.Pixels[i].a <= 0f ) continue;
			if ( i % size < size / 2 ) inside++;
			else outside++;
		}
		if ( inside != size * size / 2 || outside != 0 ) failures.Add( $"A fill covered {inside} texels of its part and {outside} outside it" );

		var brush = new PicassoPaintBrush();
		brush.Tool = new PicassoPaintTools().Find( "brush" );
		raster.ClearAll();
		raster.Shown();
		raster.Stamp( size / 2f, size / 2f, 10f, brush, 1, new System.Random( 1 ) );
		var leaked = 0;
		for ( int i = 0; i < raster.Pixels.Length; i++ )
			if ( raster.Pixels[i].a > 0f && i % size >= size / 2 ) leaked++;
		if ( leaked > 0 ) failures.Add( leaked + " texels of a dab on a part's edge landed off the part" );
		if ( !raster.Changed || raster.DirtyLeft > size / 2 - 10 || raster.DirtyRight < size / 2 + 9 || raster.DirtyEverywhere ) failures.Add( "A dab's changed rectangle is wrong: " + raster.DirtyLeft + ".." + raster.DirtyRight );
	}

	static void Triangles( List<string> failures )
	{
		var a = new Vector3( 0f, 0f, 0f );
		var b = new Vector3( 2f, 0f, 0f );
		var c = new Vector3( 0f, 2f, 0f );
		var down = new Vector3( 0f, 0f, -1f );
		var distance = PicassoItemTriangles.Meets( new Vector3( 0.5f, 0.5f, 5f ), down, a, b, c );
		if ( MathF.Abs( distance - 5f ) > 0.0001f ) failures.Add( "A ray straight down didn't meet the triangle 5 away: " + distance );
		if ( PicassoItemTriangles.Meets( new Vector3( 1.5f, 1.5f, 5f ), down, a, b, c ) >= 0f ) failures.Add( "A ray past the hypotenuse met the triangle" );
		if ( PicassoItemTriangles.Meets( new Vector3( 0.5f, 0.5f, 5f ), new Vector3( 0f, 0f, 1f ), a, b, c ) >= 0f ) failures.Add( "A ray pointing away met the triangle in front" );

		var weights = PicassoItemTriangles.Weights( new Vector3( 0.5f, 0.5f, 0f ), a, b, c );
		if ( MathF.Abs( weights.x - 0.5f ) > 0.0001f || MathF.Abs( weights.y - 0.25f ) > 0.0001f || MathF.Abs( weights.z - 0.25f ) > 0.0001f ) failures.Add( "Barycentric weights wrong: " + weights );
		var ta = new Vector2( 0.1f, 0.1f );
		var tb = new Vector2( 0.6f, 0.1f );
		var tc = new Vector2( 0.1f, 0.6f );
		var uv = PicassoItemTriangles.Uv( weights, ta, tb, tc );
		if ( MathF.Abs( uv.x - 0.225f ) > 0.0001f || MathF.Abs( uv.y - 0.225f ) > 0.0001f ) failures.Add( "Texture coordinate wrong: " + uv );
		var corner = PicassoItemTriangles.Uv( PicassoItemTriangles.Weights( c, a, b, c ), ta, tb, tc );
		if ( (corner - tc).Length > 0.0001f ) failures.Add( "A corner's texture coordinate isn't its own" );
		// 2" sides mapped to 0.5 of the texture: a quarter of the texture per inch
		var perInch = PicassoItemTriangles.UvPerInch( a, b, c, ta, tb, tc );
		if ( MathF.Abs( perInch - 0.25f ) > 0.0001f ) failures.Add( "Texture units per inch wrong: " + perInch );
		if ( PicassoItemTriangles.UvPerInch( a, a, c, ta, tb, tc ) != 0f ) failures.Add( "A flat triangle has texture units per inch" );
	}

	static void Targets( List<string> failures )
	{
		var physgun = new PicassoPaintTarget();
		physgun.Kind = PicassoPaintTarget.Weapon;
		physgun.Item = "weapons/physgun/w_physgun.vmdl";
		physgun.Title = "Physgun";
		var front = physgun.Copy();
		front.Part = "Front";
		var back = physgun.Copy();
		back.Part = "Back";
		if ( !physgun.Holds( front ) || front.Holds( back ) || !front.Holds( front ) || front.Same( back ) ) failures.Add( "Weapon targets hold the wrong parts" );
		if ( front.Label() != "PHYSGUN, FRONT" || physgun.Label() != "PHYSGUN" ) failures.Add( "Target labels wrong: " + front.Label() );
		var beanie = new PicassoPaintTarget();
		beanie.Kind = PicassoPaintTarget.Cosmetic;
		beanie.Item = physgun.Item;
		beanie.Index = 0;
		if ( beanie.SameThing( physgun ) ) failures.Add( "A cosmetic and a weapon with the same key were the same thing" );
		var body = new PicassoPaintTarget();
		if ( body.Label() != "BODY" || !body.Whole || front.WholeThing().Part != "" ) failures.Add( "The body target or a whole thing is wrong" );
		if ( front.Key() == back.Key() ) failures.Add( "Two parts share an undo key" );
	}

	// A named weapon skin with strokes: written as .Skin( name ).Paint( … ) and read back, it is the named skin unchanged
	static void NamedSkin( List<string> failures )
	{
		var source = new PicassoItemSkinSource();
		var look = new PicassoItemLook();
		look.Part( "Magazine" ).Colour = "#e11103";
		look.Part( "Front" ).Strokes.Add( Stroke( "spray", "#ffcc00", 0.5f, 5, Packed( 12, 10 ) ) );
		look.Part( "Magazine" ).Strokes.Add( Stroke( "fill", "#101010", 0.5f, 0, "" ) );
		var skin = source.Write( look );

		var catalog = new PicassoAppearanceCatalog();
		var share = new PicassoItemSkinShare();
		share.Name = "Painted";
		share.Weapon = "weapons/m4a1/w_m4a1.vmdl";
		share.Source = skin;
		catalog.WeaponSkins = new List<PicassoItemSkinShare> { share };
		var appearance = new PicassoAppearance();
		var weapon = new PicassoAppearanceWeapon();
		weapon.Weapon = share.Weapon;
		weapon.Skin = "Painted";
		appearance.Weapons.Add( weapon );

		var code = new PicassoAppearanceWriter().Write( appearance, catalog );
		if ( !code.Contains( ".Paint( \"Front\", Brush.Spray" ) || !code.Contains( ".Paint( \"Magazine\", Brush.Fill" ) ) failures.Add( "A named skin's strokes weren't written as .Paint:\n" + code );
		var result = new PicassoAppearanceReader().Read( code, catalog );
		if ( !result.IsGood ) failures.Add( "A named painted skin's code didn't read: " + result.FirstError() + "\n" + code );
		else if ( result.Appearance.Weapons.Count != 1 || result.Appearance.Weapons[0].Source != "" || result.Appearance.Weapons[0].Skin != "Painted" ) failures.Add( "Reading a named painted skin back changed it: [" + result.Appearance.Weapons[0].Source + "]" );

		// Changing a stroke in the code gives the skin with that change
		var edited = code.Replace( "Brush.Fill, Color.Parse( \"#101010\" )", "Brush.Fill, Color.Parse( \"#202020\" )" );
		var changed = new PicassoAppearanceReader().Read( edited, catalog );
		if ( !changed.IsGood || !changed.Appearance.Weapons[0].Source.Contains( "#202020" ) || changed.Appearance.Weapons[0].Source.Contains( "#101010" ) ) failures.Add( "An edited stroke didn't make a changed skin" );

		var cosmetic = new PicassoAppearanceReader().Read( "var hat = Wear( \"models/citizen_clothes/hat/beanie/beanie.clothing\" );\nhat.Paint( \"Body\", Brush.Spray, Color.Parse( \"#e11103\" ), 0.5, 1907, \"" + Packed( 3, 0 ) + "\" );\nhat.Paint( \"Body\", Brush.Mop, Color.Parse( \"#e11103\" ) );", catalog );
		if ( cosmetic.Errors.Count != 1 ) failures.Add( "Expected one mistake (Brush.Mop) in cosmetic paint code, got " + cosmetic.Errors.Count );
		var hat = cosmetic.Appearance.Outfit.Cosmetics.Count == 1 ? cosmetic.Appearance.Outfit.Cosmetics[0] : null;
		if ( hat is null || !hat.PaintCode.Contains( "Part( \"Body\" ).Paint( Brush.Spray" ) ) failures.Add( "A cosmetic's .Paint didn't land in its paint code" );
	}
}
