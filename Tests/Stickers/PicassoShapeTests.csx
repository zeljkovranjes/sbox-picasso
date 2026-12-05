/// <summary>
/// Engine-free checks of the shape API: primitives cover the area they should (anti-aliased coverage summed against
/// the exact area), booleans, outlines and strokes match their geometry, transforms move and keep area, text and
/// stock outlines draw, the distance field is right, shape and sticker code round-trip (the owner's examples too),
/// packing round-trips and stays small, limits hold and mistakes say where. <see cref="Run"/> returns the failures.
/// </summary>
public static class PicassoShapeTests
{
	const int Size = 128;
	const float Extent = 1.2f;

	public static List<string> Run()
	{
		var failures = new List<string>();
		Primitives( failures );
		Booleans( failures );
		Outlines( failures );
		Transforms( failures );
		Lettering( failures );
		Stock( failures );
		Distance( failures );
		ShapeCode( failures );
		StickerCode( failures );
		Packing( failures );
		Limits( failures );
		Mistakes( failures );
		Raster( failures );
		Steps( failures );
		return failures;
	}

	// Area in sticker units² from summed coverage
	static float Area( PicassoShape shape )
	{
		var raster = new PicassoShapeRaster();
		raster.Begin( shape, Size, Extent );
		var mask = raster.Run();
		var sum = 0.0;
		for ( var i = 0; i < mask.Data.Length; i++ ) sum += mask.Data[i];
		var pixel = 2.0 * Extent / Size;
		return (float)( sum * pixel * pixel );
	}

	static void Near( List<string> failures, string what, float got, float want, float tolerance )
	{
		if ( Math.Abs( got - want ) > tolerance ) failures.Add( $"{what}: got {got}, wanted {want} (±{tolerance})" );
	}

	static void Primitives( List<string> failures )
	{
		Near( failures, "rect area", Area( PicassoShape.Rect( 1.6f, 1f ) ), 1.6f, 0.01f );
		Near( failures, "circle area", Area( PicassoShape.Circle( 0.8f ) ), (float)Math.PI * 0.64f, 0.01f );
		Near( failures, "ellipse area", Area( PicassoShape.Ellipse( 0.9f, 0.5f ) ), (float)Math.PI * 0.45f, 0.01f );
		var r = 0.9f;
		Near( failures, "hexagon area", Area( PicassoShape.Polygon( 6, r ) ), 1.5f * (float)Math.Sqrt( 3 ) * r * r, 0.01f );
		// A star of n tips: 2n triangles between outer and inner radii
		var tips = 5;
		var star = 2 * tips * 0.5f * 0.95f * 0.4f * (float)Math.Sin( Math.PI / tips );
		Near( failures, "star area", Area( PicassoShape.Star( tips, 0.95f, 0.4f ) ), star, 0.01f );
		// A rounded rect loses (4 - pi) r² at its corners
		Near( failures, "rounded rect area", Area( PicassoShape.RoundRect( 1.6f, 1f, 0.3f ) ), 1.6f - ( 4f - (float)Math.PI ) * 0.09f, 0.015f );
		// A path triangle, its curves, and a line (w × length plus round ends)
		Near( failures, "path triangle", Area( PicassoShape.Path( "M -0.5 -0.5 L 0.5 -0.5 L 0 0.5 Z" ) ), 0.5f, 0.01f );
		Near( failures, "relative path square", Area( PicassoShape.Path( "m -0.5 -0.5 h 1 v 1 h -1 z" ) ), 1f, 0.01f );
		var q = Area( PicassoShape.Path( "M -0.5 0 Q 0 1 0.5 0 Z" ) );
		Near( failures, "quadratic segment area (2/3 × base × height)", q, 2f / 3f * 1f * 0.5f, 0.015f );
		var c = Area( PicassoShape.Path( "M -0.5 0 C -0.5 0.5 0.5 0.5 0.5 0 Z" ) );
		Near( failures, "cubic segment area (3/5 of base × height of the control points)", c, 0.3f, 0.015f );
		Near( failures, "line area", Area( PicassoShape.Line( "M -0.5 0 L 0.5 0", 0.1f ) ), 0.1f + (float)Math.PI * 0.0025f, 0.012f );
		// Off the canvas on one side still fills up to the edge
		Near( failures, "rect half off canvas", Area( PicassoShape.Rect( 2f, 1f ).Move( -1.2f, 0f ) ), 1f, 0.02f );
		// A path with a hole turned the other way cuts it
		Near( failures, "path with a hole", Area( PicassoShape.Path( "M -0.8 -0.8 L 0.8 -0.8 L 0.8 0.8 L -0.8 0.8 Z M -0.4 -0.4 L -0.4 0.4 L 0.4 0.4 L 0.4 -0.4 Z" ) ), 2.56f - 0.64f, 0.02f );
	}

	static void Booleans( List<string> failures )
	{
		var a = PicassoShape.Circle( 0.5f ).Move( -0.25f, 0f );
		var b = PicassoShape.Circle( 0.5f ).Move( 0.25f, 0f );
		// Two circles of radius r, centres d apart: the lens is 2r² acos(d/2r) − (d/2) √(4r² − d²)
		var r = 0.5;
		var d = 0.5;
		var lens = (float)( 2 * r * r * Math.Acos( d / ( 2 * r ) ) - d / 2 * Math.Sqrt( 4 * r * r - d * d ) );
		var circle = (float)( Math.PI * r * r );
		Near( failures, "intersect", Area( a.Intersect( b ) ), lens, 0.015f );
		Near( failures, "union", Area( a.Union( b ) ), 2 * circle - lens, 0.015f );
		Near( failures, "subtract", Area( a.Subtract( b ) ), circle - lens, 0.015f );
		var three = a.Union( b ).Union( PicassoShape.Rect( 0.2f, 0.2f ).Move( 0f, 0.8f ) );
		if ( three.Kind != PicassoShape.KindUnion || three.Children.Count != 3 ) failures.Add( "a.Union( b ).Union( c ) should be one union of three" );
		Near( failures, "union of three", Area( three ), 2 * circle - lens + 0.04f, 0.02f );
		var list = new List<PicassoShape>();
		list.Add( PicassoShape.Rect( 0.4f, 0.4f ).Move( -0.5f, 0f ) );
		list.Add( PicassoShape.Rect( 0.4f, 0.4f ).Move( 0.5f, 0f ) );
		Near( failures, "group", Area( PicassoShape.Group( list ).ScaleBy( 1.5f, 1.5f ) ), 0.36f * 2f, 0.02f );
		Near( failures, "subtract a bigger one leaves nothing", Area( PicassoShape.Circle( 0.3f ).Subtract( PicassoShape.Circle( 0.6f ) ) ), 0f, 0.003f );
	}

	static void Outlines( List<string> failures )
	{
		var pixel = 2f * Extent / Size;
		Near( failures, "outline grows a circle", Area( PicassoShape.Circle( 0.5f ).Outline( 0.2f ) ), (float)Math.PI * 0.49f, 0.03f );
		Near( failures, "outline shrinks a circle", Area( PicassoShape.Circle( 0.5f ).Outline( -0.2f ) ), (float)Math.PI * 0.09f, 0.03f );
		// The field is exact between pixel centres; at the edge it is good to about half a pixel each side, so a band
		// may come out up to a pixel wider along its length (here 167 px long, a pixel 0.0188 wide)
		Near( failures, "stroke is a ring", Area( PicassoShape.Circle( 0.5f ).Stroke( 0.1f ) ), 2f * (float)Math.PI * 0.5f * 0.1f, 0.06f );
		// Two strips 0.25 × 1, each grown by 0.1: area + perimeter × d + pi d²
		Near( failures, "outline of a boolean", Area( PicassoShape.Rect( 1f, 1f ).Subtract( PicassoShape.Rect( 0.5f, 2f ) ).Outline( 0.1f ) ), 2f * ( 0.25f + 2.5f * 0.1f + (float)Math.PI * 0.01f ), 0.04f );
		// An outline under a scale grows by the scaled amount
		Near( failures, "outline under scale", Area( PicassoShape.Circle( 0.25f ).Outline( 0.1f ).ScaleBy( 2f, 2f ) ), (float)Math.PI * 0.49f, 0.04f );
		if ( pixel <= 0f ) failures.Add( "pixel size" );
	}

	static void Transforms( List<string> failures )
	{
		var rect = PicassoShape.Rect( 0.4f, 0.2f );
		Near( failures, "turned rect keeps its area", Area( rect.Turn( 30f ) ), 0.08f, 0.006f );
		Near( failures, "scaled rect", Area( rect.ScaleBy( 2f, 3f ) ), 0.48f, 0.01f );
		Near( failures, "mirror keeps area", Area( PicassoShape.Path( "M 0 0 L 0.8 0 L 0.8 0.5 Z" ).Mirror() ), 0.2f, 0.01f );
		// Order matters: move then turn puts it elsewhere than turn then move
		var raster = new PicassoShapeRaster();
		raster.Begin( PicassoShape.Rect( 0.2f, 0.2f ).Move( 0.6f, 0f ).Turn( 90f ), Size, Extent );
		var mask = raster.Run();
		var cx = ( mask.MinX + mask.MaxX ) * 0.5f;
		var cy = ( mask.MinY + mask.MaxY ) * 0.5f;
		// 0.6 up from the middle: x at the middle, y above it (rows run down)
		Near( failures, "move then turn: x", cx, Size * 0.5f - 0.5f, 1.5f );
		Near( failures, "move then turn: y", cy, Size * 0.5f - 0.6f / ( 2f * Extent ) * Size - 0.5f, 1.5f );
		var flip = new PicassoShapeRaster();
		flip.Begin( PicassoShape.Rect( 0.2f, 0.2f ).Move( 0f, 0.6f ).Flip(), Size, Extent );
		var flipped = flip.Run();
		if ( flipped.MinY < Size / 2 ) failures.Add( "Flip should put a shape above the middle below it" );
	}

	static void Lettering( List<string> failures )
	{
		var sans = Area( PicassoShape.Lettering( "PICASSO", "Sans" ) );
		var bold = Area( PicassoShape.Lettering( "PICASSO", "Bold" ) );
		var thin = Area( PicassoShape.Lettering( "PICASSO", "Thin" ) );
		if ( !( thin > 0.02f && sans > thin && bold > sans ) ) failures.Add( $"text areas should grow thin < sans < bold: {thin} {sans} {bold}" );
		var raster = new PicassoShapeRaster();
		raster.Begin( PicassoShape.Lettering( "PICASSO", "Sans" ), Size, Extent );
		var mask = raster.Run();
		var width = ( mask.MaxX - mask.MinX + 1 ) * 2f * Extent / Size;
		Near( failures, "text fitted 1.8 wide (plus its line)", width, 1.8f + 0.06f, 0.12f );
		if ( Area( PicassoShape.Lettering( "", "Sans" ) ) != 0f ) failures.Add( "empty text should draw nothing" );
		if ( Area( PicassoShape.Lettering( "\u00e9\u00e9", "Sans" ) ) != 0f ) failures.Add( "letters the font lacks are spaces" );
		if ( Area( PicassoShape.Lettering( ".", "Bold" ) ) <= 0f ) failures.Add( "a full stop should draw a dot" );
	}

	static void Stock( List<string> failures )
	{
		var names = new List<string>( "Picasso Shard1 Shard2 Shard3 Shard4 Shard5 Shard6 Shard7 Heart Flame FlameCore Crown Skull Lightning Drop Moon Gem Shield Banner Burst Shards Splat".Split( ' ' ) );
		var code = new PicassoShapeCode();
		foreach ( var name in names )
		{
			var source = PicassoShapeStock.CodeOf( name );
			if ( source == "" ) { failures.Add( $"stock {name} has no code" ); continue; }
			if ( code.Parse( source ) is null ) { failures.Add( $"stock {name} doesn't read: {Describe( code.Errors )}" ); continue; }
			var area = Area( PicassoShape.Stock( name ) );
			if ( area < 0.05f || area > 4f ) failures.Add( $"stock {name} area {area}" );
		}

		if ( PicassoShapeStock.CodeOf( "Nope" ) != "" ) failures.Add( "unknown stock name should have no code" );
		// The skull's eyes are holes
		var skull = new PicassoShapeRaster();
		skull.Begin( PicassoShape.Stock( "Skull" ), Size, Extent );
		var mask = skull.Run();
		var eye = mask.At( (int)( Size * 0.5f - 0.3f / ( 2f * Extent ) * Size ), (int)( Size * 0.5f - 0.1f / ( 2f * Extent ) * Size ) );
		if ( eye > 0.1f ) failures.Add( $"skull eye should be empty, coverage {eye}" );
	}

	static void Distance( List<string> failures )
	{
		var raster = new PicassoShapeRaster();
		raster.Begin( PicassoShape.Circle( 0.6f ), Size, Extent );
		var mask = raster.Run();
		var field = new PicassoShapeDistance();
		field.Begin( mask, 20 );
		field.Run();
		var pixel = 2f * Extent / Size;
		var middle = Size / 2;
		Near( failures, "distance at the middle", field.At( middle, middle ) * pixel, -0.6f, 0.03f );
		Near( failures, "distance on the edge", field.At( middle + (int)Math.Round( 0.6f / pixel ), middle ) * pixel, 0f, 0.03f );
		Near( failures, "distance outside", field.At( middle + (int)Math.Round( 0.9f / pixel ), middle ) * pixel, 0.3f, 0.03f );
		if ( field.At( 0, 0 ) < 1000f ) failures.Add( "beyond the region is far outside" );
	}

	static void ShapeCode( List<string> failures )
	{
		var code = new PicassoShapeCode();
		var examples = new List<string>();
		examples.Add( "Shape.Star( 5, 0.5 )" );
		examples.Add( "Shape.Star( 5, 0.95, 0.4 ).Union( Shape.Circle( 0.3 ) )" );
		examples.Add( "Text( \"PICASSO\", Font.Bold )" );
		examples.Add( "Shape.Text( \"Hi \\\"there\\\"\", Font.Thin ).Scale( 0.5 ).Move( 0, -0.7 )" );
		examples.Add( "Shape.Rect( 1.6, 1 ).Subtract( Shape.Circle( 0.3 ).Move( 0.2, 0 ) ).Subtract( Shape.Rect( 0.1, 2 ) )" );
		examples.Add( "( Shape.Circle( 0.5 ).Intersect( Shape.Rect( 1, 0.5 ) ) ).Union( Shape.Polygon( 6, 0.2 ) ).Outline( 0.05 )" );
		examples.Add( "Shape.Group( Shape.Stock( \"Heart\" ), Shape.Ellipse( 0.2, 0.1 ).Turn( 45 ).Mirror().Flip() ).Stroke( 0.03 ).Scale( 1, 0.5 )" );
		examples.Add( "Shape.Path( \"M 0 1 Q 1 1 1 0 C 1 -1 -1 -1 -1 0 Z\" ).Union( Shape.Line( \"M -1 0 L 1 0\", 0.1 ) )" );
		examples.Add( "Shape.RoundRect( 1.8, 0.6, 0.1 ).Intersect( Shape.Circle( 0.9 ) ).Union( Shape.Circle( 0.1 ) ).Turn( -12.5 )" );
		foreach ( var example in examples )
		{
			var shape = code.Parse( example );
			if ( shape is null ) { failures.Add( $"shape code didn't read: {example}: {Describe( code.Errors )}" ); continue; }
			var written = code.Write( shape );
			var again = code.Parse( written );
			if ( again is null ) { failures.Add( $"written shape didn't read back: {written}: {Describe( code.Errors )}" ); continue; }
			var rewritten = code.Write( again );
			if ( rewritten != written ) failures.Add( $"shape round trip changed:\n{written}\n{rewritten}" );
			var a = Area( shape );
			var b = Area( again );
			if ( Math.Abs( a - b ) > 0.0001f ) failures.Add( $"round trip changed the area of {example}: {a} {b}" );
		}

		// Precedence: a.Union( b ).Subtract( c ) is (a ∪ b) − c
		var p = code.Parse( "Shape.Circle( 0.5 ).Union( Shape.Rect( 2, 0.2 ) ).Subtract( Shape.Rect( 0.2, 2 ) )" );
		if ( p is null || p.Kind != PicassoShape.KindSubtract || p.Children[0].Kind != PicassoShape.KindUnion ) failures.Add( "a.Union( b ).Subtract( c ) should subtract c from the union" );
		// A long path text is written in pieces and read back whole
		var longPath = "M 0 0";
		for ( var i = 0; i < 60; i++ ) longPath += $" L {i * 0.01} {( i % 2 ) * 0.5}";
		longPath += " Z";
		var long1 = PicassoShape.Path( longPath );
		var longText = code.Write( long1 );
		var long2 = code.Parse( longText );
		if ( long2 is null || long2.Text != longPath ) failures.Add( "a long path should round-trip through pieces joined with +" );
	}

	static PicassoStickerDesign Sample()
	{
		var code = new PicassoStickerCode();
		var d = code.Read( """
			// A test sticker
			var star = Shape.Star( 5, 0.95, 0.4 );
			Sticker.Name( "Lucky \"star\"" );
			Sticker.Material( Material.GlitterHolo ).Tint( Color.Parse( "#FFEECC" ) );
			Sticker.Strength( 0.8 );   Sticker.Pattern( 1.5 );   Sticker.Flakes( 0.65 );   Sticker.Edge( 0.4 );
			Sticker.Border( 0.06, "#f8ebd4" );
			Sticker.Layer( star.Union( Shape.Circle( 0.3 ) ), "#e11103" ).Foil();
			Sticker.Layer( Text( "PICASSO", Font.Bold ).Scale( 0.5 ).Move( 0, -0.7 ), "#ffffff" ).Opacity( 0.9 ).Back();
			Sticker.On( Event.Shoot, React.Flash, 0.4 );
			Sticker.On( Event.Key( "F" ), React.Material( Material.Gold ), 2 );
			Sticker.On( Event.Hit, React.Effect( "Sparks", Along.Border ), 1 );
			Sticker.On( Event.Jump, React.Colour( "#00ff88" ), 1.5 );
			Sticker.Effect( "Sparks", Along.Border );
			Sticker.Effect( "Glow", 0.2, -0.3 );
			""" );
		if ( code.Errors.Count > 0 ) d.Name = "ERRORS: " + Describe( code.Errors );
		return d;
	}

	static void StickerCode( List<string> failures )
	{
		var d = Sample();
		if ( d.Name != "Lucky \"star\"" ) { failures.Add( $"sample sticker didn't read: {d.Name}" ); return; }
		if ( d.Material != PicassoStickerMaterials.GlitterHolo || d.Tint != "#ffeecc" || d.Layers.Count != 2 || !d.Layers[0].Foil || !d.Layers[1].Back
			|| d.Layers[1].Opacity != 0.9f || d.Reactions.Count != 4 || d.Effects.Count != 2 || d.Reactions[1].Key != "f" || d.Reactions[1].Value != "Gold"
			|| !d.Reactions[2].Border || d.Reactions[3].Value != "#00ff88" || !d.Effects[0].Border || d.Effects[1].X != 0.2f || d.Border != 0.06f )
			failures.Add( "sample sticker read wrong" );
		var code = new PicassoStickerCode();
		var written = code.Write( d, "Sticker" );
		var again = code.Read( written );
		if ( code.Errors.Count > 0 ) failures.Add( $"written sticker didn't read back: {Describe( code.Errors )}\n{written}" );
		var rewritten = code.Write( again, "Sticker" );
		if ( rewritten != written ) failures.Add( $"sticker round trip changed:\n{written}\n{rewritten}" );
		// A design that is all defaults writes just its name
		var plain = new PicassoStickerDesign();
		plain.Name = "Plain";
		if ( code.Write( plain, "Sticker" ) != "Sticker.Name( \"Plain\" );\n" ) failures.Add( "a default design should write only its name" );
		// Every material by name, both ways
		for ( var m = 0; m < PicassoStickerMaterials.Count; m++ )
		{
			if ( PicassoStickerMaterials.Find( PicassoStickerMaterials.NameOf( m ) ) != m ) failures.Add( $"material {m} by name" );
			if ( PicassoStickerMaterials.Find( PicassoStickerMaterials.TitleOf( m ) ) != m ) failures.Add( $"material {m} by title" );
		}
	}

	static void Packing( List<string> failures )
	{
		var d = Sample();
		var pack = new PicassoShapePack();
		var packed = pack.PackDesign( d );
		var unpacked = pack.UnpackDesign( packed );
		if ( unpacked is null ) { failures.Add( $"pack didn't unpack: {packed}" ); return; }
		var repacked = pack.PackDesign( unpacked );
		if ( repacked != packed ) failures.Add( $"pack round trip changed:\n{packed}\n{repacked}" );
		var code = new PicassoStickerCode();
		if ( code.Write( unpacked, "Sticker" ) != code.Write( d, "Sticker" ) ) failures.Add( "an unpacked design should write the same code" );
		var written = code.Write( d, "Sticker" );
		if ( packed.Length * 2 > written.Length ) failures.Add( $"packed ({packed.Length}) should be under half the code ({written.Length})" );
		if ( pack.UnpackDesign( packed + "?" ) is not null ) failures.Add( "a broken pack should give null" );
		if ( pack.UnpackDesign( "LU(c.5;r1" ) is not null ) failures.Add( "an unfinished pack should give null" );
		var shape = PicassoShape.Circle( 0.5f ).Union( PicassoShape.Rect( 1f, 0.2f ).Turn( 33.3333f ) ).Outline( 0.05f ).Mirror();
		var s = pack.UnpackShape( pack.PackShape( shape ) );
		if ( s is null || pack.PackShape( s ) != pack.PackShape( shape ) ) failures.Add( "shape pack round trip" );
		if ( PicassoShapePack.Short( 0.25f ) != ".25" || PicassoShapePack.Short( -1.5f ) != "-1.5" || PicassoShapePack.Short( 3f ) != "3" || PicassoShapePack.Short( 0.00001f ) != "0" )
			failures.Add( "short numbers" );
	}

	static void Limits( List<string> failures )
	{
		var big = PicassoShape.Circle( 0.1f );
		for ( var i = 0; i < 200; i++ ) big = big.Union( PicassoShape.Circle( 0.1f ).Move( i * 0.001f, 0f ) );
		var sane = big.Sanitized();
		if ( sane.NodeCount() > PicassoShape.MostNodes ) failures.Add( $"sanitized shape has {sane.NodeCount()} nodes" );
		var nan = PicassoShape.Circle( float.NaN ).Move( float.PositiveInfinity, 1000f ).Sanitized();
		if ( nan.Numbers[0] != 0f || nan.Transforms[1] != 0f || nan.Transforms[2] != PicassoShape.MostSize ) failures.Add( "sanitized numbers" );
		var star = PicassoShape.Star( 500f, 1f, 0.5f ).Sanitized();
		if ( star.Numbers[0] != 32f ) failures.Add( "a star has at most 32 tips" );
		var d = new PicassoStickerDesign();
		d.Material = 99;
		d.Tint = "red";
		d.Border = 5f;
		for ( var i = 0; i < 40; i++ ) d.AddLayer( PicassoShape.Circle( 0.1f ), "#zzzzzz" );
		var r = new PicassoStickerReaction();
		r.Event = "Explode";
		d.Reactions.Add( r );
		var clean = d.Sanitized();
		if ( clean.Material != 0 || clean.Tint != "#ffffff" || clean.Border != PicassoStickerDesign.MostBorder || clean.Layers.Count != PicassoStickerDesign.MostLayers
			|| clean.Layers[0].Colour != "#ffffff" || clean.Reactions.Count != 0 ) failures.Add( "sanitized design" );
	}

	static void Mistakes( List<string> failures )
	{
		var code = new PicassoStickerCode();
		code.Read( "Sticker.Name( \"A\" );\nSticker.Layer( Shape.Star( 5 ), \"#ffffff\" );\nSticker.Material( Material.Wood );\nSticker.Layer( Shape.Path( \"M 0 0 X 1\" ), \"#fff\" );\nSticker.Foil();\nSticker.Name( \"B\" );" );
		var lines = new List<int>();
		foreach ( var e in code.Errors ) lines.Add( e.Line );
		if ( !( lines.Contains( 2 ) && lines.Contains( 3 ) && lines.Contains( 4 ) && lines.Contains( 5 ) && !lines.Contains( 6 ) ) )
			failures.Add( $"mistakes on lines 2 to 5 and none on 6: {Describe( code.Errors )}" );
		foreach ( var e in code.Errors )
		{
			if ( e.Column < 1 ) failures.Add( "a mistake should have a column" );
			if ( e.Message.Contains( "\u2014" ) || e.Message.Contains( "\u00b7" ) ) failures.Add( "no em dashes or dots in messages" );
		}

		var shapes = new PicassoShapeCode();
		if ( shapes.Parse( "Shape.Stock( \"Unicorn\" )" ) is not null ) failures.Add( "unknown stock should be a mistake" );
		if ( shapes.Parse( "Shape.Circle( 0.5 ).Wobble()" ) is not null ) failures.Add( "unknown method should be a mistake" );
	}

	static void Raster( List<string> failures )
	{
		var d = Sample();
		d.Material = PicassoStickerMaterials.Lenticular;
		var raster = new PicassoStickerRaster();
		raster.Begin( d, Size );
		raster.Run();
		if ( raster.ColourWidth != Size * 2 || raster.Colour.Length != Size * Size * 8 || raster.Info.Length != Size * Size * 4 ) failures.Add( "lenticular pictures should be twice as wide" );
		if ( raster.BorderPath.Count != 192 ) failures.Add( $"border path should have 96 points: {raster.BorderPath.Count}" );
		// The middle is printed red (the star over its circle), inside the outline, and shows the foil
		var m = ( Size / 2 * Size + Size / 2 ) * 4;
		var mc = ( Size / 2 * raster.ColourWidth + Size / 2 ) * 4;
		if ( raster.Colour[mc] < 200 || raster.Colour[mc + 1] > 40 || raster.Colour[mc + 3] < 250 ) failures.Add( "middle should be red and opaque" );
		if ( raster.Info[m] <= 128 ) failures.Add( "middle should be inside the field" );
		if ( raster.Info[m + 1] < 250 ) failures.Add( "the foil layer should show the material" );
		if ( raster.Info[0] != 0 || raster.Colour[3] != 0 ) failures.Add( "the corner should be far outside and clear" );
		// The border path lies just outside the print: within the border's reach of the circle of radius ~0.95
		var far = 0f;
		for ( var i = 0; i + 1 < raster.BorderPath.Count; i += 2 ) far = Math.Max( far, (float)Math.Sqrt( raster.BorderPath[i] * raster.BorderPath[i] + raster.BorderPath[i + 1] * raster.BorderPath[i + 1] ) );
		Near( failures, "border path reach", far, 0.95f + 0.06f, 0.08f );
		// A picker's print alone: the front, pixel for pixel as the full picture prints it, with no back or field
		var print = new PicassoStickerRaster();
		print.BeginPrint( d, Size );
		print.Run();
		if ( print.ColourWidth != Size || print.Info is not null || print.BorderPath.Count != 0 ) failures.Add( "a print alone should be the front only" );
		else
		{
			var differs = -1;
			for ( var i = 0; i < Size * Size * 4 && differs < 0; i++ )
			{
				var y = i / ( Size * 4 );
				if ( print.Colour[i] != raster.Colour[y * raster.ColourWidth * 4 + i % ( Size * 4 )] ) differs = y;
			}

			if ( differs >= 0 ) failures.Add( $"the print alone differs from the full picture's front at row {differs}" );
		}

		// Without foil layers the material shows through light ink only
		var ink = new PicassoStickerDesign();
		ink.AddLayer( PicassoShape.Rect( 2f, 2f ), "#ffffff" );
		ink.AddLayer( PicassoShape.Rect( 1f, 2f ).Move( 0.5f, 0f ), "#000000" );
		var r2 = new PicassoStickerRaster();
		r2.Begin( ink, Size );
		r2.Run();
		var left = ( Size / 2 * Size + Size / 4 ) * 4;
		var right = ( Size / 2 * Size + Size * 3 / 4 ) * 4;
		if ( r2.Info[left + 1] < 250 || r2.Info[right + 1] > 5 ) failures.Add( "light ink shows the material, black ink doesn't" );
	}

	// Stepped drawing gives exactly what drawing at once does, in small steps
	static void Steps( List<string> failures )
	{
		var d = Sample();
		var once = new PicassoStickerRaster();
		once.Begin( d, Size );
		once.Run();
		var stepped = new PicassoStickerRaster();
		stepped.Begin( d, Size );
		var steps = 0;
		while ( !stepped.Step( 3000 ) && steps < 100000 ) steps++;
		if ( steps < 10 ) failures.Add( $"stepped drawing took only {steps} steps" );
		for ( var i = 0; i < once.Colour.Length; i++ )
		{
			if ( once.Colour[i] != stepped.Colour[i] ) { failures.Add( $"stepped colour differs at {i}" ); break; }
		}

		for ( var i = 0; i < once.Info.Length; i++ )
		{
			if ( once.Info[i] != stepped.Info[i] ) { failures.Add( $"stepped info differs at {i}" ); break; }
		}
	}

	static string Describe( List<PicassoFxError> errors )
	{
		var parts = new List<string>();
		foreach ( var e in errors ) parts.Add( e.ToString() );
		return string.Join( "; ", parts );
	}
}
