/// <summary>
/// Eye code (<c>Look.Eye…</c> lines) from a <see cref="PicassoEyeDrawing"/>: the iris flat in its colour, no limbal ring,
/// the pad's pupil, and the marks as exact <c>Look.EyePath</c> lines where they can be (<see cref="Exact"/>): strokes
/// as outlines of a there-and-back contour (their width the outline's), shapes as their contours, consecutive marks of
/// one colour, symmetry and width sharing a path, each path turned so its copies' shares hold it whole. A drawing that
/// can't be exact (fills, the eraser, more than three paths, wide lines, overlapping filled shapes, a copy reaching
/// past its neighbours) is traced from its picture instead, and <see cref="Compose"/> puts the pad's pupil in. Engine-free.
/// </summary>
public static class PicassoEyeDrawCode
{
	/// <summary>How far thinned path points may stray (iris radii), doubled until a contour fits.</summary>
	public const float Tolerance = 0.002f;

	/// <summary>The iris, limbal and pupil lines.</summary>
	public static string Head( PicassoEyeDrawing drawing )
	{
		return "Look.EyeIris( \"" + drawing.Iris + "\", \"" + drawing.Iris + "\", 0, 1, 0 );\n"
			+ "Look.EyeLimbal( \"" + drawing.Iris + "\", 0 );\n" + PupilLine( drawing );
	}

	public static string PupilLine( PicassoEyeDrawing drawing )
	{
		return "Look.EyePupil( \"" + drawing.Pupil + "\", " + PicassoEyeTracer.Number( drawing.PupilSize ) + ", \"" + drawing.PupilColour + "\" );\n";
	}

	/// <summary>The whole drawing as exact code, or "" when it can't be exact (trace it).</summary>
	public static string Exact( PicassoEyeDrawing drawing )
	{
		var all = new List<int>();
		for ( int i = 0; i < drawing.Marks.Count; i++ ) all.Add( i );
		var paths = Paths( drawing, all, true );
		return paths is null ? "" : Head( drawing ) + paths;
	}

	/// <summary>
	/// The traced code (<see cref="PicassoEyeTracer.Code"/>) with the pad's pupil in place of the traced one (the pad's
	/// picture has none).
	/// </summary>
	public static string Compose( PicassoEyeDrawing drawing, string traced )
	{
		var code = new System.Text.StringBuilder();
		var placed = false;
		foreach ( var line in (traced ?? "").Split( '\n' ) )
		{
			if ( line.Trim() == "" ) continue;
			if ( line.TrimStart().StartsWith( "Look.EyePupil(" ) )
			{
				if ( !placed ) code.Append( PupilLine( drawing ) );
				placed = true;
				continue;
			}
			code.Append( line.TrimEnd() ).Append( '\n' );
		}
		if ( !placed ) code.Append( PupilLine( drawing ) );
		return code.ToString();
	}

	/// <summary>
	/// <c>Look.EyePath</c> lines for marks <paramref name="which"/> (indices, drawing order). Strict: null when they
	/// aren't exactly the drawing; else fills and erasers are left out, lines narrowed to the widest outline, and
	/// every path written however many there are (the selection's "Copy as code").
	/// </summary>
	public static string Paths( PicassoEyeDrawing drawing, List<int> which, bool strict )
	{
		var code = new System.Text.StringBuilder();
		var runs = 0;
		var key = "";
		var contours = new List<float[]>();
		var colour = "";
		var copies = 1;
		var thickness = 0f;
		foreach ( var index in which )
		{
			var mark = drawing.Marks[index];
			if ( mark.Kind == PicassoEyeMark.Fill || mark.Erase )
			{
				if ( strict ) return null;
				continue;
			}
			var filled = mark.Kind == PicassoEyeMark.Shape && mark.Width <= 0f;
			var width = filled ? 0f : mark.Width * mark.Scale;
			if ( width > PicassoEyePath.MostThickness )
			{
				if ( strict ) return null;
				width = PicassoEyePath.MostThickness;
			}
			var own = Outline( mark );
			if ( own is null )
			{
				if ( strict ) return null;
				continue;
			}
			var points = 0;
			foreach ( var contour in own ) points += contour.Length / 2;
			var total = 0;
			foreach ( var contour in contours ) total += contour.Length / 2;
			var markKey = mark.Colour + "|" + mark.Copies + "|" + PicassoEyeTracer.Number( width );
			var fits = markKey == key && contours.Count + own.Count <= PicassoEyePath.MostContours && total + points <= PicassoEyePath.MostTotal;
			if ( filled && strict && mark.Mirror )
			{
				// A filled shape and its mirror image share one path: they mustn't cross either
				var half = own.Count / 2;
				for ( int a = 0; a < half; a++ )
					for ( int b = half; b < own.Count; b++ )
						if ( Overlap( own[a], own[b] ) ) return null;
			}
			if ( fits && filled && strict )
			{
				// Even-odd inside one path: filled contours of different marks mustn't cross or nest (a new path then)
				for ( int a = 0; a < contours.Count && fits; a++ )
					foreach ( var contour in own )
						if ( Overlap( contours[a], contour ) ) fits = false;
			}
			if ( !fits )
			{
				if ( contours.Count > 0 )
				{
					if ( !Write( code, contours, colour, copies, thickness, strict ) ) return null;
					runs++;
				}
				contours.Clear();
				key = markKey;
				colour = mark.Colour;
				copies = mark.Copies;
				thickness = width;
			}
			if ( own.Count > PicassoEyePath.MostContours || points > PicassoEyePath.MostTotal )
			{
				if ( strict ) return null;
				continue;
			}
			foreach ( var contour in own ) contours.Add( contour );
		}
		if ( contours.Count > 0 )
		{
			if ( !Write( code, contours, colour, copies, thickness, strict ) ) return null;
			runs++;
		}
		if ( strict && runs > PicassoEyePath.MostPaths ) return null;
		return code.ToString();
	}

	/// <summary>
	/// A mark's contours placed (the first copy, and its mirror image when mirrored), thinned to a path's limits: a
	/// stroke as one there-and-back contour, a shape as its own. Null when it can't fit.
	/// </summary>
	public static List<float[]> Outline( PicassoEyeMark mark )
	{
		mark.Prepare();
		var placed = new List<float>();
		for ( int i = 0; i < mark.PointCount; i++ )
		{
			placed.Add( mark.WorldX( i ) );
			placed.Add( mark.WorldY( i ) );
		}
		var own = new List<float[]>();
		if ( mark.Kind == PicassoEyeMark.Stroke )
		{
			var line = Fit( placed, 0, mark.PointCount, false, (PicassoEyePath.MostPoints + 2) / 2 );
			if ( line is null ) return null;
			var n = line.Count / 2;
			var contour = new List<float>( line );
			if ( n == 1 )
			{
				contour.AddRange( line );
				contour.AddRange( line );
			}
			else if ( n == 2 ) contour.AddRange( new float[] { line[0], line[1] } );
			else
				for ( int i = n - 2; i >= 1; i-- )
				{
					contour.Add( line[i * 2] );
					contour.Add( line[i * 2 + 1] );
				}
			own.Add( contour.ToArray() );
		}
		else
		{
			for ( int c = 0; c < mark.Starts.Count; c++ )
			{
				var loop = Fit( placed, mark.Starts[c], mark.End( c ) - mark.Starts[c], true, PicassoEyePath.MostPoints );
				if ( loop is null ) return null;
				own.Add( loop.ToArray() );
			}
		}
		if ( !mark.Mirror ) return own;
		var count = own.Count;
		for ( int c = 0; c < count; c++ )
		{
			var mirrored = new float[own[c].Length];
			for ( int i = 0; i < mirrored.Length; i++ ) mirrored[i] = i % 2 == 0 ? -own[c][i] : own[c][i];
			own.Add( mirrored );
		}
		return own;
	}

	// Points from..from+count thinned until at most most are left (a closed loop drops its repeated first point)
	static List<float> Fit( List<float> xy, int from, int count, bool closed, int most )
	{
		var line = xy.GetRange( from * 2, count * 2 );
		if ( closed )
		{
			line.Add( line[0] );
			line.Add( line[1] );
		}
		var tolerance = Tolerance;
		for ( int tries = 0; tries < 12; tries++ )
		{
			var kept = PicassoEyeDrawing.Thin( line, 0, line.Count / 2, tolerance );
			if ( closed ) kept.RemoveRange( kept.Count - 2, 2 );
			var n = kept.Count / 2;
			if ( closed && n < PicassoEyePath.LeastPoints ) return null;
			if ( n <= most ) return kept;
			tolerance *= 2f;
		}
		return null;
	}

	// One EyePath line: the contours turned so their middle direction is the first copy's angle, checked to stay
	// within the copy's share and its neighbours' when strict
	static bool Write( System.Text.StringBuilder code, List<float[]> contours, string colour, int copies, float thickness, bool strict )
	{
		var sx = 0f;
		var sy = 0f;
		foreach ( var contour in contours )
			for ( int i = 0; i < contour.Length; i += 2 )
			{
				var r = MathF.Sqrt( contour[i] * contour[i] + contour[i + 1] * contour[i + 1] );
				if ( r < 0.02f ) continue;
				sx += contour[i] / r;
				sy += contour[i + 1] / r;
			}
		var angle = copies > 1 && sx * sx + sy * sy > 1e-6f ? MathF.Atan2( sy, sx ) : 0f;
		var cos = MathF.Cos( -angle );
		var sin = MathF.Sin( -angle );
		var reach = copies > 1 ? 1.5f * MathF.PI * 2f / copies - 0.035f : 10f;
		var points = new System.Text.StringBuilder();
		foreach ( var contour in contours )
		{
			if ( points.Length > 0 ) points.Append( " | " );
			var last = 0f;
			var n = contour.Length / 2;
			for ( int i = 0; i < n; i++ )
			{
				var x = cos * contour[i * 2] - sin * contour[i * 2 + 1];
				var y = sin * contour[i * 2] + cos * contour[i * 2 + 1];
				if ( strict && copies > 1 )
				{
					var a = MathF.Atan2( y, x );
					var far = x * x + y * y > 0.0004f;
					if ( far && MathF.Abs( a ) > reach ) return false;
					if ( i > 0 && reach < MathF.PI && MathF.Abs( a - last ) > 2.96f ) return false;
					last = a;
				}
				if ( i > 0 ) points.Append( ' ' );
				points.Append( PicassoEyeTracer.Number( Math.Clamp( x, -1f, 1f ) ) ).Append( ',' ).Append( PicassoEyeTracer.Number( Math.Clamp( y, -1f, 1f ) ) );
			}
		}
		var text = points.ToString();
		if ( PicassoEyePath.Mistake( text ) != "" ) return false;
		code.Append( "Look.EyePath( \"" ).Append( colour ).Append( "\", " ).Append( copies ).Append( ", " )
			.Append( PicassoEyeTracer.Number( angle * 180f / MathF.PI ) ).Append( ", " ).Append( PicassoEyeTracer.Number( thickness ) )
			.Append( ", \"" ).Append( text ).Append( "\" );\n" );
		return true;
	}

	/// <summary>Whether two closed contours cross or one holds the other.</summary>
	public static bool Overlap( float[] a, float[] b )
	{
		if ( Box( a, 0 ) > Box( b, 2 ) || Box( b, 0 ) > Box( a, 2 ) || Box( a, 1 ) > Box( b, 3 ) || Box( b, 1 ) > Box( a, 3 ) ) return false;
		var na = a.Length / 2;
		var nb = b.Length / 2;
		for ( int i = 0; i < na; i++ )
		{
			var i2 = (i + 1) % na;
			for ( int j = 0; j < nb; j++ )
			{
				var j2 = (j + 1) % nb;
				if ( Cross( a[i * 2], a[i * 2 + 1], a[i2 * 2], a[i2 * 2 + 1], b[j * 2], b[j * 2 + 1], b[j2 * 2], b[j2 * 2 + 1] ) ) return true;
			}
		}
		return In( b, a[0], a[1] ) || In( a, b[0], b[1] );
	}

	// left, bottom, right, top of a contour (side 0 to 3)
	static float Box( float[] c, int side )
	{
		var value = side < 2 ? float.MaxValue : float.MinValue;
		var axis = side % 2;
		for ( int i = axis; i < c.Length; i += 2 ) value = side < 2 ? MathF.Min( value, c[i] ) : MathF.Max( value, c[i] );
		return value;
	}

	static bool Cross( float ax, float ay, float bx, float by, float cx, float cy, float dx, float dy )
	{
		var d1 = Side( cx, cy, dx, dy, ax, ay );
		var d2 = Side( cx, cy, dx, dy, bx, by );
		var d3 = Side( ax, ay, bx, by, cx, cy );
		var d4 = Side( ax, ay, bx, by, dx, dy );
		return ((d1 > 0f && d2 < 0f) || (d1 < 0f && d2 > 0f)) && ((d3 > 0f && d4 < 0f) || (d3 < 0f && d4 > 0f));
	}

	static float Side( float ax, float ay, float bx, float by, float px, float py ) => (bx - ax) * (py - ay) - (by - ay) * (px - ax);

	static bool In( float[] c, float x, float y )
	{
		var inside = false;
		var n = c.Length / 2;
		for ( int i = 0; i < n; i++ )
		{
			var j = i == 0 ? n - 1 : i - 1;
			if ( (c[i * 2 + 1] > y) == (c[j * 2 + 1] > y) ) continue;
			var cross = c[i * 2] + (y - c[i * 2 + 1]) / (c[j * 2 + 1] - c[i * 2 + 1]) * (c[j * 2] - c[i * 2]);
			if ( x < cross ) inside = !inside;
		}
		return inside;
	}
}
