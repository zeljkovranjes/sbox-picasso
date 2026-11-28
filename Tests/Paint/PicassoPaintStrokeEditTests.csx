/// <summary>
/// Engine-free checks of editing single strokes: each edit (recolour, finish, opacity, size, bring to front, send to
/// back, duplicate, remove), drawn again only over its rectangle with the stroke ids renumbered, gives exactly the
/// pixels, stroke ids and surface that playing the edited list from scratch gives; a click's lookup finds the stroke
/// on top; finishes fill the surface channels; strokes keep their edits through skin code; paint saved before strokes
/// were kept reads as a base picture. <see cref="Run"/> returns the failures.
/// </summary>
public static class PicassoPaintStrokeEditTests
{
	const int Size = 128;

	public static List<string> Run()
	{
		var failures = new List<string>();
		Edits( failures );
		Lookup( failures );
		Finishes( failures );
		Code( failures );
		Saves( failures );
		return failures;
	}

	static PicassoItemPaintStroke Stroke( string tool, string colour, int seed, int start, int count, int v )
	{
		var stroke = new PicassoItemPaintStroke();
		stroke.Tool = tool;
		stroke.Colour = colour;
		stroke.Softness = 0.5f;
		stroke.Seed = seed;
		var packed = new System.Text.StringBuilder();
		for ( int i = 0; i < count; i++ ) PicassoItemPaintPoints.Add( packed, start + i * 60, v + (i % 5) * 40, 200 + i * 7 );
		stroke.Points = packed.ToString();
		return stroke;
	}

	// Three crossing strokes (a brush, a spray, a marker) over a base picture
	static List<PicassoItemPaintStroke> Strokes()
	{
		var strokes = new List<PicassoItemPaintStroke>();
		strokes.Add( Stroke( "brush", "#e11103", 11, 400, 20, 1800 ) );
		strokes.Add( Stroke( "spray", "#295fc4", 12, 900, 14, 1700 ) );
		strokes.Add( Stroke( "marker", "#fab103", 13, 600, 25, 2000 ) );
		return strokes;
	}

	static PicassoPaintRaster Played( List<PicassoItemPaintStroke> strokes )
	{
		var raster = new PicassoPaintRaster( Size );
		raster.Base = new Color[Size * Size];
		for ( int i = 0; i < raster.Base.Length; i += 3 ) raster.Base[i] = new Color( 0.2f, 0.4f, 0.6f, 0.5f );
		var replay = new PicassoPaintReplay();
		replay.Whole( raster, strokes, 1 );
		replay.Finish();
		return raster;
	}

	static void Edits( List<string> failures )
	{
		var strokes = Strokes();
		Check( failures, "recolour", strokes, PicassoPaintStrokeEdit.Recolour( strokes, 1, "#00ff00", Size ) );
		Check( failures, "finish", strokes, PicassoPaintStrokeEdit.Refinish( strokes, 0, "Metal", Size ) );
		Check( failures, "opacity", strokes, PicassoPaintStrokeEdit.Fade( strokes, 2, 0.4f, Size ) );
		Check( failures, "size", strokes, PicassoPaintStrokeEdit.Resize( strokes, 0, 1.8f, Size ) );
		Check( failures, "size down", strokes, PicassoPaintStrokeEdit.Resize( strokes, 1, 0.5f, Size ) );
		Check( failures, "front", strokes, PicassoPaintStrokeEdit.Reorder( strokes, 0, true, Size ) );
		Check( failures, "back", strokes, PicassoPaintStrokeEdit.Reorder( strokes, 2, false, Size ) );
		Check( failures, "duplicate", strokes, PicassoPaintStrokeEdit.Duplicate( strokes, 1, Size ) );
		Check( failures, "remove", strokes, PicassoPaintStrokeEdit.Remove( strokes, 1, Size ) );
		Check( failures, "remove last", strokes, PicassoPaintStrokeEdit.Remove( strokes, 2, Size ) );
		if ( strokes[1].Colour != "#295fc4" ) failures.Add( "An edit changed the stroke list it was worked out from" );
		if ( PicassoPaintStrokeEdit.Remove( strokes, 3, Size ) is not null ) failures.Add( "An edit of a stroke that isn't there was made" );
	}

	// The edit drawn over its rectangle only must match the edited strokes played from scratch
	static void Check( List<string> failures, string name, List<PicassoItemPaintStroke> strokes, PicassoPaintStrokeEdit edit )
	{
		if ( edit is null )
		{
			failures.Add( name + ": no edit made" );
			return;
		}
		var edited = Played( strokes );
		edited.SurfaceShown();
		var replay = new PicassoPaintReplay();
		// Renumbered a share a step, as the game does, then the rectangle drawn
		replay.Renumber( edited, edit.Map );
		replay.Rect( edited, edit.Strokes, 1, edit.Left, edit.Top, edit.Right, edit.Bottom );
		replay.Finish();
		var fresh = Played( edit.Strokes );

		var pixels = 0;
		var ids = 0;
		var channels = 0;
		for ( int i = 0; i < Size * Size; i++ )
		{
			var a = edited.Pixels[i];
			var b = fresh.Pixels[i];
			if ( MathF.Abs( a.r - b.r ) > 0.0001f || MathF.Abs( a.g - b.g ) > 0.0001f || MathF.Abs( a.b - b.b ) > 0.0001f || MathF.Abs( a.a - b.a ) > 0.0001f ) pixels++;
			if ( edited.Ids[i] != fresh.Ids[i] ) ids++;
			var ca = edited.Channels is null ? new Color( 0f, 0f, 0f, 0f ) : edited.Channels[i];
			var cb = fresh.Channels is null ? new Color( 0f, 0f, 0f, 0f ) : fresh.Channels[i];
			if ( MathF.Abs( ca.r - cb.r ) > 0.0001f || MathF.Abs( ca.g - cb.g ) > 0.0001f || MathF.Abs( ca.b - cb.b ) > 0.0001f ) channels++;
		}
		if ( pixels > 0 ) failures.Add( $"{name}: {pixels} pixels differ from the edited strokes played from scratch" );
		if ( ids > 0 ) failures.Add( $"{name}: {ids} stroke ids differ from the edited strokes played from scratch" );
		if ( channels > 0 ) failures.Add( $"{name}: {channels} surface texels differ from the edited strokes played from scratch" );
		var area = (edit.Right - edit.Left + 1) * (edit.Bottom - edit.Top + 1);
		if ( area >= Size * Size ) failures.Add( $"{name}: the whole canvas was drawn again ({edit.Left},{edit.Top})-({edit.Right},{edit.Bottom})" );
		// Only the edit's rectangle of the surface is marked for the finish maps (each texel there costs script time)
		if ( edited.SurfaceChanged && (edited.SurfaceLeft < edit.Left || edited.SurfaceTop < edit.Top || edited.SurfaceRight > edit.Right || edited.SurfaceBottom > edit.Bottom) )
			failures.Add( $"{name}: the surface was marked outside the edit ({edited.SurfaceLeft},{edited.SurfaceTop})-({edited.SurfaceRight},{edited.SurfaceBottom})" );
	}

	static void Lookup( List<string> failures )
	{
		var strokes = Strokes();
		var raster = Played( strokes );
		// The marker's first point lies over the brush: the marker (laid last, id 3) is on top there
		var points = strokes[2].Points;
		var u = PicassoItemPaintPoints.CoordinateOf( PicassoItemPaintPoints.Read( points, 0, 0 ) );
		var v = PicassoItemPaintPoints.CoordinateOf( PicassoItemPaintPoints.Read( points, 0, 1 ) );
		if ( raster.IdAt( u, v ) != 3 ) failures.Add( "The stroke on top under the marker's first point is " + raster.IdAt( u, v ) + ", not 3" );
		if ( raster.IdAt( 0.99f, 0.01f ) != 0 ) failures.Add( "Bare canvas has a stroke id" );

		// Sent to the back, the brush is under the marker; brought to the front, the brush is on top
		var front = PicassoPaintStrokeEdit.Reorder( strokes, 0, true, Size );
		var top = Played( front.Strokes );
		var bu = PicassoItemPaintPoints.CoordinateOf( PicassoItemPaintPoints.Read( strokes[0].Points, 3, 0 ) );
		var bv = PicassoItemPaintPoints.CoordinateOf( PicassoItemPaintPoints.Read( strokes[0].Points, 3, 1 ) );
		if ( top.IdAt( bu, bv ) != 3 || front.Strokes[2].Colour != "#e11103" ) failures.Add( "Brought to the front, the brush isn't the stroke on top" );

		raster.SetHighlight( 2, 10, 10, 20, 20 );
		raster.Shown();
		raster.SetHighlight( 0, 0, 0, -1, -1 );
		if ( !raster.Changed || raster.DirtyLeft > 10 || raster.DirtyRight < 20 ) failures.Add( "Taking a highlight off doesn't redraw where it was" );
	}

	static void Finishes( List<string> failures )
	{
		var strokes = Strokes();
		var plain = Played( strokes );
		if ( plain.Channels is not null ) failures.Add( "Matte strokes made surface channels" );
		strokes[0].Finish = "Glow";
		strokes[2].Finish = "Chrome";
		var finished = Played( strokes );
		var glowing = 0;
		var chrome = 0;
		for ( int i = 0; i < Size * Size; i++ )
		{
			if ( finished.Ids[i] == 1 && finished.Channels[i].b > 0.5f ) glowing++;
			if ( finished.Ids[i] == 3 && finished.Channels[i].g > 0.5f && finished.Channels[i].r > 0.5f ) chrome++;
		}
		if ( glowing == 0 ) failures.Add( "A glow stroke's texels don't glow in the surface channels" );
		if ( chrome == 0 ) failures.Add( "A chrome stroke's texels aren't metal and smooth in the surface channels" );
		if ( PicassoPaintFinishes.Canonical( "matte" ) != "" || PicassoPaintFinishes.Canonical( "METAL" ) != "Metal" || PicassoPaintFinishes.Known( "Velvet" ) )
			failures.Add( "Finish names aren't read as the menu names them" );
	}

	static void Code( List<string> failures )
	{
		var source = new PicassoItemSkinSource();
		var look = new PicassoItemLook();
		var stroke = Stroke( "spray", "#e11103", 1907, 100, 6, 900 );
		stroke.Finish = "Metal";
		stroke.Opacity = 0.5f;
		stroke.Scale = 1.5f;
		look.Part( "Front" ).Strokes.Add( stroke );
		var fill = new PicassoItemPaintStroke();
		fill.Tool = "fill";
		fill.Colour = "#295fc4";
		fill.Finish = "Glow";
		fill.Opacity = 0.8f;
		look.Part( "Grip" ).Strokes.Add( fill );
		var plain = Stroke( "brush", "#ffffff", 3, 50, 3, 500 );
		look.Part( "Grip" ).Strokes.Add( plain );

		var code = source.Write( look );
		var back = source.Read( code );
		if ( source.Errors.Count > 0 ) failures.Add( "Edited strokes' skin code doesn't read: " + string.Join( "; ", source.Errors ) + "\n" + code );
		var front = back.Find( "Front" );
		var grip = back.Find( "Grip" );
		if ( front is null || grip is null || front.Strokes.Count != 1 || grip.Strokes.Count != 2 )
		{
			failures.Add( "Edited strokes didn't read back onto their parts:\n" + code );
			return;
		}
		var a = front.Strokes[0];
		if ( a.Finish != "Metal" || a.Opacity != 0.5f || a.Scale != 1.5f || a.Points != stroke.Points ) failures.Add( $"A stroke's edits read back as {a.Finish} {a.Opacity} {a.Scale}" );
		var b = grip.Strokes[0];
		if ( b.Finish != "Glow" || b.Opacity != 0.8f || !b.Fills ) failures.Add( $"A fill's edits read back as {b.Finish} {b.Opacity}" );
		if ( grip.Strokes[1].Edited ) failures.Add( "A stroke never edited reads back as edited" );
		if ( code.Contains( "\"#ffffff\" ), 0.5, 3, \"" + plain.Points + "\", " ) ) failures.Add( "A stroke never edited is written with edits" );
		source.Read( "Part( \"Front\" ).Paint( Brush.Spray, Color.Parse( \"#e11103\" ), 0.5, 1, \"" + stroke.Points + "\", \"Velvet\", 1, 1 );" );
		if ( source.Errors.Count == 0 ) failures.Add( "An unknown stroke finish was read without a mistake" );
	}

	static void Saves( List<string> failures )
	{
		var old = new PicassoPaintLayerSave();
		old.Key = "body";
		old.Png = new byte[] { 1, 2, 3 };
		if ( old.KeepsStrokes( 0 ) || old.KeepsStrokes( 1 ) ) failures.Add( "Paint saved before strokes were kept reads as strokes" );
		old.Strokes = new List<PicassoItemPaintStroke>();
		if ( old.KeepsStrokes( 1 ) ) failures.Add( "A version 1 record's layer reads as strokes" );
		if ( !old.KeepsStrokes( PicassoPaintSave.StrokesVersion ) ) failures.Add( "A version 2 layer with strokes doesn't read as strokes" );

		// The base stays under the strokes: clearing a part takes the base there too, nowhere else
		var raster = Played( Strokes() );
		var mask = new Color32[Size * Size];
		for ( int i = 0; i < mask.Length; i++ ) mask[i] = new Color32( (byte)(i % Size < Size / 2 ? 1 : 2), (byte)0, (byte)0, (byte)255 );
		raster.Mask = mask;
		raster.ClearPart( 1 );
		var left = 0;
		var right = 0;
		for ( int i = 0; i < mask.Length; i++ )
		{
			if ( mask[i].r == 1 && (raster.Pixels[i].a > 0f || raster.Base[i].a > 0f) ) left++;
			if ( mask[i].r == 2 && raster.Base[i].a > 0f ) right++;
		}
		if ( left > 0 ) failures.Add( left + " texels of a cleared part kept paint or base paint" );
		if ( right == 0 ) failures.Add( "Clearing one part took the base paint off another" );
	}
}
