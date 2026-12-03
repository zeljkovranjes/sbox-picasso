/// <summary>
/// Engine-free checks of shapes and the new tools as other players get them: every shape's points stay inside the
/// canvas and a closed shape ends on its first point; a filled rectangle covers its inside and nothing outside, with
/// smoothed edges; a shape or freehand stroke laid live (the page's path, recording only the points it laid) gives
/// exactly the pixels and stroke ids that play-back of the recorded stroke gives (what other players and a reload
/// see); the preview taken off puts the canvas back exactly; the paper grain is fixed; the calligraphy nib is flat.
/// <see cref="Run"/> returns the failures.
/// </summary>
public static class PicassoPaintShapesTests
{
	const int Size = 128;

	public static List<string> Run()
	{
		var failures = new List<string>();
		Points( failures );
		Filled( failures );
		RoundTrips( failures );
		Preview( failures );
		Grain( failures );
		Nib( failures );
		return failures;
	}

	static void Points( List<string> failures )
	{
		foreach ( var kind in PicassoPaintShapes.Kinds() )
		{
			var packed = PicassoPaintShapes.Points( kind, 0.9f, 0.1f, 1.3f, 0.6f, 1.1f, 0.2f, 5, 2f );
			var count = PicassoItemPaintPoints.Count( packed );
			if ( count < 2 )
			{
				failures.Add( kind + ": no points" );
				continue;
			}
			if ( !PicassoItemPaintPoints.Valid( packed ) ) failures.Add( kind + ": its points don't read as packed points" );
			if ( PicassoPaintShapes.Open( kind ) ) continue;
			if ( PicassoItemPaintPoints.Read( packed, 0, 0 ) != PicassoItemPaintPoints.Read( packed, count - 1, 0 ) || PicassoItemPaintPoints.Read( packed, 0, 1 ) != PicassoItemPaintPoints.Read( packed, count - 1, 1 ) )
				failures.Add( kind + ": a closed shape doesn't end on its first point" );
		}
		if ( PicassoPaintShapes.Points( "blob", 0.1f, 0.1f, 0.3f, 0.3f, 0.2f, 0.2f, 5, 2f ) != "" ) failures.Add( "An unknown shape gave points" );
		if ( PicassoPaintShapes.Points( PicassoPaintShapes.Rectangle, 0.4f, 0.4f, 0.4f, 0.4f, 0.4f, 0.4f, 5, 2f ) != "" ) failures.Add( "A shape with no size gave points" );
		var star = PicassoPaintShapes.Points( PicassoPaintShapes.Star, 0.1f, 0.1f, 0.6f, 0.6f, 0f, 0f, 7, 2f );
		if ( PicassoItemPaintPoints.Count( star ) != 15 ) failures.Add( "A 7 point star has " + PicassoItemPaintPoints.Count( star ) + " points, not 15" );
		var even = PicassoPaintShapes.Constrained( PicassoPaintShapes.Rectangle, 0.1f, 0.1f, 0.3f, 0.2f, 1 );
		if ( MathF.Abs( even - 0.3f ) > 0.0001f ) failures.Add( "Shift didn't make the rectangle square" );
	}

	static PicassoItemPaintStroke Shape( string tool, string kind, string colour, float radius )
	{
		var stroke = new PicassoItemPaintStroke();
		stroke.Tool = tool;
		stroke.Colour = colour;
		stroke.Softness = 0.5f;
		stroke.Seed = 77;
		stroke.Points = PicassoPaintShapes.Points( kind, 0.2f, 0.25f, 0.7f, 0.8f, 0.6f, 0.3f, 6, radius );
		return stroke;
	}

	static void Filled( List<string> failures )
	{
		var raster = new PicassoPaintRaster( Size );
		var tools = new PicassoPaintTools();
		PicassoPaintShapeLay.Lay( raster, Shape( "shape", PicassoPaintShapes.Rectangle, "#ff0000", 1f ), 1, 1, 1f, tools, new PicassoPaintStrokeRun(), new PicassoPaintBrush() );
		// The rectangle spans texels 25.6 to 89.6 across and 32 to 102.4 down
		var inside = raster.Pixels[60 * Size + 50];
		if ( inside.a < 0.99f || inside.r < 0.99f || raster.Ids[60 * Size + 50] != 1 ) failures.Add( "A filled rectangle didn't cover its inside" );
		if ( raster.Pixels[60 * Size + 10].a > 0f || raster.Pixels[110 * Size + 50].a > 0f ) failures.Add( "A filled rectangle painted outside itself" );
		var edge = raster.Pixels[60 * Size + 25].a;
		if ( edge <= 0.05f || edge >= 0.95f ) failures.Add( "A filled rectangle's edge isn't smoothed (" + edge + ")" );

		// Kept to its part: only texels of the part take the fill
		var masked = new PicassoPaintRaster( Size );
		masked.Mask = new Color32[Size * Size];
		for ( int i = 0; i < masked.Mask.Length; i++ ) masked.Mask[i] = new Color32( (byte)(i % Size < 60 ? 3 : 4), (byte)0, (byte)0, (byte)255 );
		var onPart = Shape( "shape", PicassoPaintShapes.Ellipse, "#00ff00", 1f );
		onPart.Part = 3;
		PicassoPaintShapeLay.Lay( masked, onPart, 1, 0, 1f, tools, new PicassoPaintStrokeRun(), new PicassoPaintBrush() );
		var leaked = 0;
		for ( int i = 0; i < masked.Pixels.Length; i++ )
			if ( masked.Mask[i].r == 4 && masked.Pixels[i].a > 0f ) leaked++;
		if ( leaked > 0 ) failures.Add( leaked + " texels off the shape's part were filled" );
		if ( !masked.HasPaint ) failures.Add( "A filled ellipse on its part laid nothing" );
	}

	// Each kind of stroke laid live, then played back from what was recorded: the same pixels and ids
	static void RoundTrips( List<string> failures )
	{
		foreach ( var kind in PicassoPaintShapes.Kinds() )
		{
			var outline = Shape( "outline", kind, "#ffffff", 2.5f );
			RoundTrip( failures, "outline " + kind, outline, true );
			if ( PicassoPaintShapes.Open( kind ) ) continue;
			RoundTrip( failures, "filled " + kind, Shape( "shape", kind, "#295fc4", 1f ), true );
		}
		foreach ( var tool in new string[] { "pencil", "calligraphy", "crayon", "watercolour", "brush", "spray" } )
		{
			var stroke = new PicassoItemPaintStroke();
			stroke.Tool = tool;
			stroke.Colour = "#e11103";
			stroke.Softness = 0.4f;
			stroke.Seed = 31;
			stroke.Opacity = 0.7f;
			var packed = new System.Text.StringBuilder();
			for ( int i = 0; i < 30; i++ ) PicassoItemPaintPoints.Add( packed, 600 + i * 70 + (i % 3) * 5, 1500 + (i % 7) * 90, 160 + i * 3 );
			stroke.Points = packed.ToString();
			RoundTrip( failures, tool, stroke, false );
		}
	}

	// Lays stroke as the page does (a shape through PicassoPaintShapeLay; freehand point by point, keeping only the
	// points that laid dabs), then plays the kept stroke back over a second canvas with the same stroke under it
	static void RoundTrip( List<string> failures, string name, PicassoItemPaintStroke stroke, bool shape )
	{
		var tools = new PicassoPaintTools();
		var under = new PicassoItemPaintStroke();
		under.Tool = "brush";
		under.Colour = "#fab103";
		under.Seed = 5;
		var points = new System.Text.StringBuilder();
		for ( int i = 0; i < 12; i++ ) PicassoItemPaintPoints.Add( points, 900 + i * 180, 2000, 400 );
		under.Points = points.ToString();

		var live = new PicassoPaintRaster( Size );
		PicassoPaintShapeLay.Lay( live, under, 1, 1, 1f, tools, new PicassoPaintStrokeRun(), new PicassoPaintBrush() );
		var kept = stroke;
		if ( shape ) PicassoPaintShapeLay.Lay( live, stroke, 2, 1, 1f, tools, new PicassoPaintStrokeRun(), new PicassoPaintBrush() );
		else kept = Freehand( live, stroke, tools );

		var strokes = new List<PicassoItemPaintStroke>();
		strokes.Add( under );
		strokes.Add( kept );
		var played = new PicassoPaintRaster( Size );
		var replay = new PicassoPaintReplay();
		replay.Whole( played, strokes, 1 );
		replay.Finish();

		var pixels = 0;
		var ids = 0;
		for ( int i = 0; i < Size * Size; i++ )
		{
			var a = live.Pixels[i];
			var b = played.Pixels[i];
			if ( MathF.Abs( a.r - b.r ) > 0.0001f || MathF.Abs( a.g - b.g ) > 0.0001f || MathF.Abs( a.b - b.b ) > 0.0001f || MathF.Abs( a.a - b.a ) > 0.0001f ) pixels++;
			if ( live.Ids[i] != played.Ids[i] ) ids++;
		}
		if ( !live.HasPaint ) failures.Add( name + ": laid nothing" );
		if ( pixels > 0 ) failures.Add( $"{name}: {pixels} pixels played back differ from the ones laid live" );
		if ( ids > 0 ) failures.Add( $"{name}: {ids} stroke ids played back differ from the ones laid live" );
	}

	// A freehand stroke as the system lays it live: each point added, recorded only when it laid dabs
	static PicassoItemPaintStroke Freehand( PicassoPaintRaster raster, PicassoItemPaintStroke stroke, PicassoPaintTools tools )
	{
		var brush = new PicassoPaintBrush();
		PicassoItemPaintPlayer.Dress( brush, stroke, tools );
		raster.BeginStroke( 2, stroke.Opacity, stroke.Finish );
		var run = new PicassoPaintStrokeRun();
		run.Begin( raster, brush, 1, stroke.Seed );
		var recorded = new System.Text.StringBuilder();
		var points = stroke.Points;
		for ( int i = 0; i < PicassoItemPaintPoints.Count( points ); i++ )
		{
			var u = PicassoItemPaintPoints.Read( points, i, 0 );
			var v = PicassoItemPaintPoints.Read( points, i, 1 );
			var r = PicassoItemPaintPoints.Read( points, i, 2 );
			if ( run.Add( PicassoItemPaintPoints.CoordinateOf( u ), PicassoItemPaintPoints.CoordinateOf( v ), PicassoItemPaintPoints.RadiusOf( r ) ) )
				PicassoItemPaintPoints.Add( recorded, u, v, r );
		}
		var kept = stroke.Copy();
		kept.Points = recorded.ToString();
		return kept;
	}

	// A shape drawn as a preview and taken off again leaves the canvas exactly as it was
	static void Preview( List<string> failures )
	{
		var tools = new PicassoPaintTools();
		var raster = new PicassoPaintRaster( Size );
		var under = Shape( "shape", PicassoPaintShapes.Ellipse, "#123456", 1f );
		PicassoPaintShapeLay.Lay( raster, under, 1, 1, 1f, tools, new PicassoPaintStrokeRun(), new PicassoPaintBrush() );
		var before = raster.Pixels.ToArray();
		var beforeIds = raster.Ids.ToArray();

		var preview = Shape( "outline", PicassoPaintShapes.Star, "#ffffff", 3f );
		preview.Finish = "Chrome";
		var at = PicassoPaintStrokeEdit.Bounds( preview, Size );
		raster.Keep( at[0], at[1], at[2], at[3] );
		PicassoPaintShapeLay.Lay( raster, preview, 2, 1, 1f, tools, new PicassoPaintStrokeRun(), new PicassoPaintBrush() );
		var changed = 0;
		for ( int i = 0; i < before.Length; i++ )
			if ( raster.Ids[i] == 2 ) changed++;
		if ( changed == 0 ) failures.Add( "The preview laid nothing" );
		raster.PutBack();
		var differ = 0;
		for ( int i = 0; i < before.Length; i++ )
		{
			var a = raster.Pixels[i];
			var b = before[i];
			if ( a.r != b.r || a.g != b.g || a.b != b.b || a.a != b.a || raster.Ids[i] != beforeIds[i] ) differ++;
		}
		if ( differ > 0 ) failures.Add( differ + " texels differ after the preview was taken off" );
		if ( raster.Channels is not null ) failures.Add( "The preview's finish left surface channels behind" );
		raster.PutBack();
	}

	static void Grain( List<string> failures )
	{
		var holes = 0;
		var full = 0;
		for ( int y = 0; y < 64; y++ )
		{
			for ( int x = 0; x < 64; x++ )
			{
				var a = PicassoPaintRaster.Grained( x, y, 0.65f );
				if ( a != PicassoPaintRaster.Grained( x, y, 0.65f ) || a < 0f || a > 1f ) failures.Add( "The grain isn't fixed between 0 and 1 at " + x + "," + y );
				if ( a <= 0f ) holes++;
				if ( a >= 1f ) full++;
			}
		}
		if ( holes < 200 || full < 200 ) failures.Add( $"The crayon's grain has {holes} holes and {full} full texels of 4096: no texture" );
	}

	static void Nib( List<string> failures )
	{
		var tools = new PicassoPaintTools();
		var raster = new PicassoPaintRaster( Size );
		var brush = new PicassoPaintBrush();
		brush.Tool = tools.Find( "calligraphy" );
		raster.BeginStroke( 1, 1f, "" );
		raster.Stamp( 64f, 64f, 10f, brush, 0, new System.Random( 1 ) );
		// Along the nib (down-right) it reaches far; across it (up-right) hardly at all
		var along = raster.Pixels[(64 + 6) * Size + 64 + 6].a;
		var across = raster.Pixels[(64 - 6) * Size + 64 + 6].a;
		if ( along <= 0.5f || across > 0f ) failures.Add( $"The calligraphy nib isn't flat ({along} along, {across} across)" );
	}
}
