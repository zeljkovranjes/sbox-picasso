/// <summary>
/// Engine-free checks of the eye pad: strokes drawn with symmetry paint every copy (mirrored ones too) and say which
/// copy each pixel is; moving, turning and flipping a selection seen in another copy moves that copy exactly; copy,
/// paste, duplicate, undo and redo; the drawing and your shapes survive their text; exact code for plain strokes and
/// shapes reads back as paths; a drawing with a fill is traced (known circle, its symmetry) into code that reads back.
/// </summary>
public static class PicassoEyeDrawingTests
{
	public static List<string> Run()
	{
		var failures = new List<string>();
		Strokes( failures );
		Transforms( failures );
		Clipboard( failures );
		Texts( failures );
		Library( failures );
		ExactCode( failures );
		Traced( failures );
		return failures;
	}

	static void Strokes( List<string> failures )
	{
		var drawing = new PicassoEyeDrawing();
		drawing.Iris = "#204060";
		drawing.Symmetry = 3;
		var stroke = drawing.BeginStroke( "#000000", 0.06f, false, 0.5f, 0f );
		drawing.Extend( stroke, 0.55f, 0.02f );
		drawing.Extend( stroke, 0.6f, 0.05f );
		drawing.EndStroke( stroke );
		if ( stroke.Copies != 3 || stroke.Mirror ) failures.Add( "A stroke didn't take the symmetry" );
		var raster = Paint( drawing, false );
		// Each copy, turned 120 degrees round the centre
		for ( int k = 0; k < 3; k++ )
		{
			var a = k * MathF.PI * 2f / 3f;
			var id = raster.IdAt( MathF.Cos( a ) * 0.5f, MathF.Sin( a ) * 0.5f );
			if ( id != k ) failures.Add( $"Copy {k} of the stroke isn't painted (id {id})" );
		}
		if ( raster.IdAt( 0f, -0.8f ) != -1 || !Colour( raster, 0f, -0.8f, 0x20, 0x40, 0x60 ) ) failures.Add( "The iris isn't its colour beside the stroke" );
		if ( !Colour( raster, 0.5f, 0f, 0, 0, 0 ) ) failures.Add( "The stroke isn't black" );

		// Mirrored: the stroke's mirror image across the upright line, as slot 1
		drawing.Symmetry = 1;
		drawing.Mirrored = true;
		var mirrored = drawing.BeginStroke( "#ff0000", 0.06f, false, 0.3f, 0.6f );
		drawing.EndStroke( mirrored );
		raster = Paint( drawing, false );
		if ( raster.IdAt( -0.3f, 0.6f ) != 3 * 32 + 1 && raster.IdAt( -0.3f, 0.6f ) != 1 * 32 + 1 ) failures.Add( "A mirrored stroke's mirror image isn't painted" );
		if ( !Colour( raster, -0.3f, 0.6f, 255, 0, 0 ) ) failures.Add( "The mirror image isn't the stroke's colour" );

		// The eraser paints the iris back and picks nothing
		var eraser = drawing.BeginStroke( "#000000", 0.1f, true, 0.5f, 0f );
		drawing.EndStroke( eraser );
		raster = Paint( drawing, false );
		if ( raster.IdAt( 0.5f, 0f ) != -1 || !Colour( raster, 0.5f, 0f, 0x20, 0x40, 0x60 ) ) failures.Add( "The eraser didn't paint the iris back" );

		// The pupil only on the pad's picture
		var withPupil = Paint( drawing, true );
		if ( !Colour( withPupil, 0f, 0f, 0, 0, 0 ) ) failures.Add( "The pad doesn't show the pupil" );
		if ( !Colour( raster, 0f, 0f, 0x20, 0x40, 0x60 ) ) failures.Add( "The tracer's picture has a pupil" );

		// A fill floods the colour under it, every copy's point
		var fill = new PicassoEyeDrawing();
		fill.AddCircle( "#ffffff", 0.03f, 0.4f, 0f, 0.15f );
		fill.AddFill( "#00ff00", 0.4f, 0f );
		raster = Paint( fill, false );
		if ( !Colour( raster, 0.4f, 0f, 0, 255, 0 ) || !Colour( raster, -0.5f, 0.5f, 0x5a, 0x3a, 0x22 ) ) failures.Add( "A fill flooded the wrong pixels" );
	}

	static void Transforms( List<string> failures )
	{
		// A mark turned, scaled and flipped round a point: the formula c + turn(scale × flip(p - c))
		var mark = new PicassoEyeMark();
		mark.Points.Add( 0.2f );
		mark.Points.Add( 0.1f );
		mark.Apply( 0.1f, 0f, 90f, 2f, true );
		mark.Prepare();
		// flip about x = 0.1: (0.0, 0.1); minus c: (-0.1, 0.1); ×2: (-0.2, 0.2); turn 90: (-0.2, -0.2); plus c: (-0.1, -0.2)
		Near( failures, "turned point x", mark.WorldX( 0 ), -0.1f );
		Near( failures, "turned point y", mark.WorldY( 0 ), -0.2f );

		// A selection seen in its second copy: moving and turning it does exactly that to that copy
		var drawing = new PicassoEyeDrawing();
		drawing.Symmetry = 4;
		var stroke = drawing.AddLine( "#000000", 0.05f, 0.4f, 0f, 0.6f, 0f );
		drawing.SelectId( 0 * 32 + 1, false );
		if ( !drawing.HasSelection || drawing.ViewTurn != 90f ) failures.Add( $"Picking copy 1 didn't see the selection there (turn {drawing.ViewTurn})" );
		drawing.MoveSelection( 0.1f, 0f );
		Seen( failures, "moved copy 1", stroke, 1, 0, 0.1f, 0.4f );
		drawing.TransformSelection( 0.1f, 0.5f, 90f, 1f, false );
		Seen( failures, "turned copy 1", stroke, 1, 1, 0.0f, 0.5f );

		// A mirrored copy flipped round its middle's upright line
		var mirrored = new PicassoEyeDrawing();
		mirrored.Mirrored = true;
		var line = mirrored.AddLine( "#000000", 0.05f, 0.2f, 0.3f, 0.5f, 0.3f );
		mirrored.SelectId( 0 * 32 + 1, false );
		if ( !mirrored.ViewMirror ) failures.Add( "Picking the mirror image didn't see the selection mirrored" );
		mirrored.TransformSelection( -0.35f, 0.3f, 0f, 1f, true );
		Seen( failures, "flipped mirror image", line, 1, 0, -0.5f, 0.3f );
		Seen( failures, "flipped mirror image's end", line, 1, 1, -0.2f, 0.3f );
	}

	static void Clipboard( List<string> failures )
	{
		var drawing = new PicassoEyeDrawing();
		drawing.AddCircle( "#123456", 0f, 0.3f, 0.3f, 0.1f );
		drawing.SelectId( 0, false );
		var text = drawing.SelectionText();
		if ( drawing.Paste( text, 0.1f, 0f, false, "" ) != 1 || drawing.Marks.Count != 2 ) failures.Add( "Paste didn't add the copied mark" );
		else
		{
			Near( failures, "pasted x", drawing.Marks[1].X, 0.4f );
			if ( drawing.Marks[1].Colour != "#123456" || !drawing.Selected.Contains( 1 ) || drawing.Selected.Count != 1 ) failures.Add( "The pasted mark isn't selected in its colour" );
		}
		if ( drawing.Duplicate() != 1 || drawing.Marks.Count != 3 ) failures.Add( "Duplicate didn't add a copy" );
		drawing.Symmetry = 6;
		drawing.SnapSelection();
		if ( drawing.Marks[2].Copies != 6 ) failures.Add( "Taking the symmetry didn't give the selection 6 copies" );
		drawing.Selected.Clear();
		drawing.Selected.Add( 0 );
		drawing.DeleteSelection();
		if ( drawing.Marks.Count != 2 ) failures.Add( "Delete didn't remove the selection" );

		// Undo and redo, one step for a run of changes of one thing
		if ( !drawing.Undo() || drawing.Marks.Count != 3 ) failures.Add( "Undo didn't bring the deleted mark back" );
		if ( !drawing.Redo() || drawing.Marks.Count != 2 ) failures.Add( "Redo didn't delete it again" );
		var steps = 0;
		while ( drawing.CanUndo && steps < 100 )
		{
			drawing.Undo();
			steps++;
		}
		if ( drawing.Marks.Count != 0 ) failures.Add( "Undoing everything didn't empty the drawing" );
		var gestures = new PicassoEyeDrawing();
		gestures.Gesture( "iris" );
		gestures.Iris = "#ff0000";
		gestures.Gesture( "iris" );
		gestures.Iris = "#00ff00";
		gestures.Undo();
		if ( gestures.Iris != "#5a3a22" || gestures.CanUndo ) failures.Add( "A run of colour changes isn't one undo step" );
	}

	static void Texts( List<string> failures )
	{
		var drawing = new PicassoEyeDrawing();
		drawing.Pupil = "slit";
		drawing.PupilSize = 1.4f;
		drawing.Symmetry = 5;
		drawing.Mirrored = true;
		var stroke = drawing.BeginStroke( "#abcdef", 0.03f, false, -0.2f, 0.1f );
		drawing.Extend( stroke, 0.1f, 0.3f );
		drawing.EndStroke( stroke );
		drawing.AddFill( "#010203", 0.7f, -0.1f );
		drawing.Marks[0].Apply( 0f, 0f, 33f, 1.5f, true );
		var text = drawing.Text();
		var back = new PicassoEyeDrawing();
		if ( !back.Read( text ) || back.Text() != text ) failures.Add( "A drawing doesn't survive its text" );
		if ( back.Read( "not a drawing" ) || back.Marks.Count != 2 ) failures.Add( "Text that isn't a drawing was read" );
		if ( !(PicassoEyeMark.Read( "0|#000000|1|99|0|0|0|0|0|10000|0|0|0,0" ) is null) ) failures.Add( "A mark of 99 copies was read" );
		if ( !(PicassoEyeMark.Read( "1|#000000|0|1|0|0|0|0|0|10000|0|0,5|0,0,1,1,2,2" ) is null) ) failures.Add( "A mark starting a contour past its points was read" );
		var thin = PicassoEyeDrawing.Thin( new List<float> { 0f, 0f, 0.5f, 0.0001f, 1f, 0f, 1f, 1f }, 0, 4, 0.01f );
		if ( thin.Count != 6 || thin[0] != 0f || thin[4] != 1f || thin[5] != 1f ) failures.Add( "Thinning didn't keep the corner and the ends only" );
	}

	static void Library( List<string> failures )
	{
		var library = new PicassoEyeShapeLibrary();
		var marks = PicassoEyeShapeLibrary.BuiltinMarks( 0 );
		var first = library.Add( "Tomoe", marks );
		var second = library.Add( "tomoe", marks );
		var third = library.Add( "  ", marks );
		if ( first is null || second is null || third is null || first.Name != "Tomoe" || second.Name != "tomoe 2" || third.Name != "Shape 1" )
			failures.Add( "Shape names aren't unique and plain" );
		if ( !(library.Add( "Bad", "nonsense" ) is null) ) failures.Add( "Unreadable marks were kept as a shape" );
		var entry = library.Find( "TOMOE 2" );
		var at = library.Remove( "tomoe 2" );
		library.Insert( at, entry );
		if ( at != 1 || library.Shapes.Count != 3 || library.Shapes[1].Name != "tomoe 2" ) failures.Add( "Removing and putting back a shape lost its place" );
		var junk = new PicassoEyeShapeEntry();
		junk.Name = "Junk";
		junk.Marks = "1|nope";
		library.Shapes.Add( junk );
		library.Shapes.Add( null );
		library.Clean();
		if ( library.Shapes.Count != 3 ) failures.Add( "Cleaning didn't drop the unreadable shapes" );
		for ( int i = 0; i < PicassoEyeShapeLibrary.BuiltinCount(); i++ )
		{
			var shape = PicassoEyeMark.Read( PicassoEyeShapeLibrary.BuiltinMarks( i ) );
			if ( shape is null || PicassoEyeShapeLibrary.BuiltinName( i ) == "" ) failures.Add( $"Built-in shape {i} doesn't read" );
		}

		// A selection kept as a shape is centred, one copy, and stamps with the symmetry of the time
		var drawing = new PicassoEyeDrawing();
		drawing.Symmetry = 3;
		drawing.AddCircle( "#00ff00", 0f, 0.5f, 0.2f, 0.1f );
		drawing.SelectId( 0, false );
		var kept = drawing.SelectionShape();
		var stamped = new PicassoEyeDrawing();
		stamped.Symmetry = 4;
		stamped.Paste( kept, -0.3f, 0f, true, "#ff00ff" );
		var mark = stamped.Marks[0];
		var middle = new float[2];
		mark.Middle( middle );
		Near( failures, "stamped middle x", middle[0], -0.3f );
		Near( failures, "stamped middle y", middle[1], 0f );
		if ( mark.Copies != 4 || mark.Colour != "#ff00ff" ) failures.Add( "A stamp didn't take the symmetry and colour of the time" );
	}

	static void ExactCode( List<string> failures )
	{
		var drawing = new PicassoEyeDrawing();
		drawing.Iris = "#2a1a10";
		drawing.Symmetry = 3;
		Strokes3( drawing );
		var code = PicassoEyeDrawCode.Exact( drawing );
		var eyes = code == "" ? null : PicassoEyeDesigns.FromCode( code );
		if ( eyes is null ) failures.Add( "Three strokes of one colour weren't exact code: " + PicassoEyeDesigns.Mistake( code ) + "\n" + code );
		else
		{
			var layers = eyes.Design.Layers;
			if ( layers.Count != 1 || layers[0].Shape != "path" || layers[0].Count != 3 || MathF.Abs( layers[0].Thickness - 0.05f ) > 0.001f )
				failures.Add( "Three strokes of one colour aren't one outlined path of 3 copies:\n" + code );
			if ( eyes.Design.PupilShape != "round" ) failures.Add( "The pad's pupil isn't in the code" );
		}

		// Each stroke a there-and-back contour
		var outline = PicassoEyeDrawCode.Outline( drawing.Marks[0] );
		if ( outline is null || outline.Count != 1 || outline[0].Length / 2 != 2 * (drawing.Marks[0].PointCount - 1) ) failures.Add( "A stroke's outline isn't there and back" );

		// Filled shapes of one colour that overlap go to paths of their own; a fourth path, or a fill, is traced instead
		var shapes = new PicassoEyeDrawing();
		shapes.AddCircle( "#000000", 0f, 0f, 0f, 0.3f );
		shapes.AddCircle( "#000000", 0f, 0.2f, 0f, 0.3f );
		var two = PicassoEyeDrawCode.Exact( shapes );
		if ( Count( two, "Look.EyePath(" ) != 2 ) failures.Add( "Overlapping filled shapes shared a path:\n" + two );
		shapes.AddCircle( "#000000", 0f, 0.4f, 0f, 0.3f );
		shapes.AddCircle( "#000000", 0f, 0.6f, 0f, 0.3f );
		if ( PicassoEyeDrawCode.Exact( shapes ) != "" ) failures.Add( "Four paths were written as exact code" );
		shapes.Selected.Add( 0 );
		if ( Count( PicassoEyeDrawCode.Paths( shapes, shapes.Selected, false ), "Look.EyePath(" ) != 1 ) failures.Add( "Copy as code didn't write the selection" );
		var filled = new PicassoEyeDrawing();
		filled.AddFill( "#ff0000", 0f, 0f );
		if ( PicassoEyeDrawCode.Exact( filled ) != "" ) failures.Add( "A fill was written as exact code" );
		var composed = PicassoEyeDrawCode.Compose( filled, "Look.EyeIris( \"#ff0000\", \"#ff0000\", 0, 1, 0 );\nLook.EyePupil( \"none\" );\n" );
		if ( composed.Contains( "\"none\"" ) || Count( composed, "Look.EyePupil(" ) != 1 ) failures.Add( "The traced pupil wasn't replaced by the pad's" );
	}

	// Done on a drawing that needs tracing: three black discs (3 copies) on an iris flooded red
	static void Traced( List<string> failures )
	{
		var drawing = new PicassoEyeDrawing();
		drawing.Iris = "#3a2a20";
		drawing.Symmetry = 3;
		drawing.AddCircle( "#000000", 0f, 0.55f, 0.1f, 0.18f );
		drawing.Symmetry = 1;
		drawing.AddFill( "#c01010", 0f, -0.2f );
		if ( PicassoEyeDrawCode.Exact( drawing ) != "" ) failures.Add( "A drawing with a fill wasn't left to the tracer" );
		var raster = Paint( drawing, false );
		var tracer = new PicassoEyeTracer( raster.Rgba, raster.Size, raster.Size );
		tracer.KnowCircle( raster.Centre, raster.Centre, raster.Radius );
		tracer.Copies = 3;
		var steps = 0;
		while ( !tracer.Step( 12000 ) && steps < 5000 ) steps++;
		if ( tracer.Mistake != "" || tracer.Code == "" )
		{
			failures.Add( "The drawing didn't trace: " + tracer.Mistake );
			return;
		}
		var code = PicassoEyeDrawCode.Compose( drawing, tracer.Code );
		var eyes = PicassoEyeDesigns.FromCode( code );
		if ( eyes is null )
		{
			failures.Add( "The traced drawing doesn't read: " + PicassoEyeDesigns.Mistake( code ) + "\n" + code );
			return;
		}
		var paths = 0;
		foreach ( var layer in eyes.Design.Layers )
			if ( layer.Shape == "path" && layer.Count == 3 ) paths++;
		if ( paths != 1 || !code.Contains( "#c01010" ) ) failures.Add( "The traced drawing isn't a red iris with one black path of 3 copies:\n" + code );
	}

	static void Strokes3( PicassoEyeDrawing drawing )
	{
		for ( int s = 0; s < 3; s++ )
		{
			var stroke = drawing.BeginStroke( "#000000", 0.05f, false, 0.3f, -0.1f + s * 0.1f );
			for ( int i = 1; i <= 10; i++ ) drawing.Extend( stroke, 0.3f + i * 0.03f, -0.1f + s * 0.1f + MathF.Sin( i * 0.5f ) * 0.03f );
			drawing.EndStroke( stroke );
		}
	}

	static PicassoEyeDrawRaster Paint( PicassoEyeDrawing drawing, bool pupil )
	{
		var raster = new PicassoEyeDrawRaster( 256 );
		raster.Begin( drawing, pupil, false );
		while ( !raster.Work( 1000000 ) ) { }
		return raster;
	}

	static bool Colour( PicassoEyeDrawRaster raster, float x, float y, int r, int g, int b )
	{
		var px = (int)MathF.Round( raster.Centre + x * raster.Radius );
		var py = (int)MathF.Round( raster.Centre - y * raster.Radius );
		var o = (py * raster.Size + px) * 4;
		return raster.Rgba[o] == r && raster.Rgba[o + 1] == g && raster.Rgba[o + 2] == b;
	}

	// Point i of a mark as copy slot shows it
	static void Seen( List<string> failures, string what, PicassoEyeMark mark, int slot, int i, float x, float y )
	{
		mark.Prepare();
		var px = mark.CopyMirrored( slot ) ? -mark.WorldX( i ) : mark.WorldX( i );
		var py = mark.WorldY( i );
		var a = mark.CopyTurn( slot ) * MathF.PI / 180f;
		Near( failures, what + " x", MathF.Cos( a ) * px - MathF.Sin( a ) * py, x );
		Near( failures, what + " y", MathF.Sin( a ) * px + MathF.Cos( a ) * py, y );
	}

	static int Count( string text, string part )
	{
		var count = 0;
		var at = (text ?? "").IndexOf( part );
		while ( at >= 0 )
		{
			count++;
			at = text.IndexOf( part, at + part.Length );
		}
		return count;
	}

	static void Near( List<string> failures, string what, float value, float expected )
	{
		if ( MathF.Abs( value - expected ) > 0.002f ) failures.Add( $"{what}: {value}, expected {expected}" );
	}
}
