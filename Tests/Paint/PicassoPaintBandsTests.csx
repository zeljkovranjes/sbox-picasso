/// <summary>
/// Engine-free checks of work too big for one frame being spread over frames: a fill laid in bands of rows lays exactly
/// what one whole fill does (colours, stroke ids, inside a clip too); play-back lays a fill over several small steps
/// and ends as at once; a fill appended over a canvas lays over its strokes with its own place as id; whether anything
/// is painted is counted again a share a step (an erased canvas reads as bare, a painted one as painted).
/// <see cref="Run"/> returns the failures.
/// </summary>
public static class PicassoPaintBandsTests
{
	const int Size = 64;

	public static List<string> Run()
	{
		var failures = new List<string>();
		Bands( failures );
		Steps( failures );
		Appending( failures );
		Counting( failures );
		return failures;
	}

	// A mask with part 2 on the left third and part 1 elsewhere
	static Color32[] Mask()
	{
		var mask = new Color32[Size * Size];
		var two = new Color32( (byte)2, (byte)0, (byte)0, (byte)255 );
		var one = new Color32( (byte)1, (byte)0, (byte)0, (byte)255 );
		for ( int y = 0; y < Size; y++ )
			for ( int x = 0; x < Size; x++ ) mask[y * Size + x] = x < Size / 3 ? two : one;
		return mask;
	}

	static PicassoPaintRaster Canvas()
	{
		var raster = new PicassoPaintRaster( Size );
		raster.Mask = Mask();
		return raster;
	}

	static PicassoItemPaintStroke Fill( string colour, float opacity )
	{
		var stroke = new PicassoItemPaintStroke();
		stroke.Tool = "fill";
		stroke.Colour = colour;
		stroke.Part = 2;
		stroke.Opacity = opacity;
		return stroke;
	}

	static PicassoItemPaintStroke Line( int v, string colour )
	{
		var stroke = new PicassoItemPaintStroke();
		stroke.Tool = "marker";
		stroke.Colour = colour;
		stroke.Seed = v;
		stroke.Part = 2;
		var packed = new System.Text.StringBuilder();
		for ( int i = 0; i < 6; i++ ) PicassoItemPaintPoints.Add( packed, 300 + i * 200, v, 300 );
		stroke.Points = packed.ToString();
		return stroke;
	}

	static int Differences( PicassoPaintRaster a, PicassoPaintRaster b )
	{
		var differ = 0;
		for ( int i = 0; i < Size * Size; i++ )
		{
			var p = a.Pixels[i];
			var q = b.Pixels[i];
			if ( MathF.Abs( p.r - q.r ) > 0.0001f || MathF.Abs( p.g - q.g ) > 0.0001f || MathF.Abs( p.a - q.a ) > 0.0001f || a.Ids[i] != b.Ids[i] ) differ++;
		}
		return differ;
	}

	static void Bands( List<string> failures )
	{
		var colour = new Color( 0.2f, 0.6f, 0.9f, 1f );
		var whole = Canvas();
		whole.BeginStroke( 3, 0.7f, "" );
		whole.Fill( 2, colour );
		var banded = Canvas();
		banded.BeginStroke( 3, 0.7f, "" );
		for ( int top = 0; top < Size; top += 5 ) banded.FillRows( 2, colour, top, top + 4 );
		if ( Differences( whole, banded ) != 0 ) failures.Add( "A fill laid in bands differs from one laid whole" );
		if ( whole.Pixels[0].a <= 0f || whole.Pixels[Size - 1].a != 0f ) failures.Add( "A fill painted outside its part or missed it" );

		// Kept inside a clip, band by band
		var clipped = Canvas();
		clipped.BeginStroke( 1, 1f, "" );
		clipped.Clip( 4, 10, 12, 20 );
		for ( int top = 0; top < Size; top += 7 ) clipped.FillRows( 2, colour, top, top + 6 );
		clipped.Unclip();
		if ( clipped.Pixels[15 * Size + 8].a <= 0f || clipped.Pixels[9 * Size + 8].a != 0f || clipped.Pixels[15 * Size + 13].a != 0f )
			failures.Add( "A clipped fill in bands painted outside its clip" );
	}

	static void Steps( List<string> failures )
	{
		var strokes = new List<PicassoItemPaintStroke> { Line( 1000, "#ff0000" ), Fill( "#00ff00", 0.6f ), Line( 1600, "#0000ff" ) };
		var atOnce = Canvas();
		var once = new PicassoPaintReplay();
		once.Whole( atOnce, strokes, 1 );
		once.Finish();

		var spread = Canvas();
		var replay = new PicassoPaintReplay();
		replay.Whole( spread, strokes, 1 );
		var steps = 0;
		// Each step at most a few rows of a fill: the fill takes many
		while ( !replay.Step( Size * 4f ) && steps < 1000 ) steps++;
		if ( steps < 8 ) failures.Add( "A fill was played back in " + steps + " steps, not spread over many" );
		if ( replay.Busy ) failures.Add( "Play-back never finished" );
		if ( Differences( atOnce, spread ) != 0 ) failures.Add( "Play-back spread over steps lays something else than at once" );
		if ( !spread.HasPaint ) failures.Add( "A played canvas with paint reads as bare" );
	}

	static void Appending( List<string> failures )
	{
		var strokes = new List<PicassoItemPaintStroke> { Line( 1000, "#ff0000" ) };
		var raster = Canvas();
		var replay = new PicassoPaintReplay();
		replay.Whole( raster, strokes, 1 );
		replay.Finish();
		strokes.Add( Fill( "#00ff00", 1f ) );
		replay.Append( raster, strokes, 1, new List<int> { 1 } );
		if ( !replay.Drawing ) failures.Add( "An appended fill isn't being drawn" );
		var steps = 0;
		while ( !replay.Step( Size * 4f ) && steps < 1000 ) steps++;

		var whole = Canvas();
		var again = new PicassoPaintReplay();
		again.Whole( whole, strokes, 1 );
		again.Finish();
		if ( Differences( raster, whole ) != 0 ) failures.Add( "A fill appended over the canvas differs from playing every stroke again" );
		if ( raster.Ids[10 * Size + 2] != 2 ) failures.Add( "An appended fill isn't numbered by its place: " + raster.Ids[10 * Size + 2] );
	}

	static void Counting( List<string> failures )
	{
		var raster = Canvas();
		raster.HasPaint = true;
		var replay = new PicassoPaintReplay();
		replay.Recount( raster );
		if ( !replay.Busy || replay.Drawing ) failures.Add( "A count isn't busy, or reads as drawing" );
		var steps = 0;
		while ( !replay.Step( 100f ) && steps < 1000 ) steps++;
		if ( raster.HasPaint ) failures.Add( "A bare canvas counted as painted" );

		raster.Pixels[Size * Size - 1] = new Color( 1f, 0f, 0f, 1f );
		replay.Recount( raster );
		while ( !replay.Step( 100f ) && steps < 2000 ) steps++;
		if ( !raster.HasPaint ) failures.Add( "A canvas painted in its last texel counted as bare" );

		replay.Recount( raster );
		replay.Interrupt();
		if ( replay.Busy ) failures.Add( "An interrupted count is still busy" );
	}
}
