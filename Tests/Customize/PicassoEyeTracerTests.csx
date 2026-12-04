/// <summary>
/// Engine-free checks of the eye tracer: drawn pictures (a red iris with a pupil and three black tomoe, a purple one
/// with a black ring, an orange one with a black spiral) traced back find the iris within 1% of its radius, the copies
/// the drawing repeats, code that reads, and dark shapes whose overlap with the drawn ones (intersection over union) is
/// at least 0.95; a hint is refined; a blank or tiny picture says why; the same picture traces the same.
/// </summary>
public static class PicassoEyeTracerTests
{
	const int Side = 256;
	const float CentreX = 131.3f;
	const float CentreY = 124.6f;
	const float Radius = 84f;
	const int Check = 160;

	public static List<string> Run()
	{
		var failures = new List<string>();
		var tomoe = Picture( "tomoe" );
		Traced( failures, "tomoe", 3, tomoe );
		Traced( failures, "ring", 0, Picture( "ring" ) );
		Traced( failures, "spiral", 1, Picture( "spiral" ) );
		Hinted( failures, tomoe );
		Refused( failures );
		Same( failures, tomoe );
		return failures;
	}

	// A drawing traced back: circle, copies, code, overlap
	static void Traced( List<string> failures, string kind, int copies, byte[] picture )
	{
		var tracer = Trace( picture, Side, Side );
		if ( tracer.Mistake != "" )
		{
			failures.Add( $"{kind}: {tracer.Mistake}" );
			return;
		}
		var off = MathF.Sqrt( (tracer.CircleX - CentreX) * (tracer.CircleX - CentreX) + (tracer.CircleY - CentreY) * (tracer.CircleY - CentreY) );
		if ( off > 0.01f * Radius ) failures.Add( $"{kind}: the iris centre is {off} pixels off" );
		if ( MathF.Abs( tracer.CircleRadius - Radius ) > 0.01f * Radius ) failures.Add( $"{kind}: the iris radius is {tracer.CircleRadius}, not {Radius}" );
		var mistake = PicassoEyeDesigns.Mistake( tracer.Code );
		if ( mistake != "" ) failures.Add( $"{kind}: the code doesn't read: {mistake}" );
		if ( copies == 0 && (tracer.PathCount != 0 || !tracer.Code.Contains( "Look.EyeLayer( \"ring\"" )) ) failures.Add( $"{kind}: a ring should be a ring layer, not a path" );
		if ( copies > 0 && (tracer.PathCount != 1 || tracer.CopiesOf( 0 ) != copies) ) failures.Add( $"{kind}: {tracer.PathCount} paths, the first with {tracer.CopiesOf( 0 )} copies, not one with {copies}" );
		var overlap = Overlap( kind, tracer.Code );
		if ( overlap < 0.95f ) failures.Add( $"{kind}: the traced shapes overlap the drawn ones by {overlap} (intersection over union)" );
	}

	// A circle given a little off is refined to the drawn one
	static void Hinted( List<string> failures, byte[] picture )
	{
		var tracer = new PicassoEyeTracer( picture, Side, Side );
		tracer.Hint( CentreX + 4f, CentreY - 3f, Radius * 1.08f );
		Finish( tracer );
		var off = MathF.Sqrt( (tracer.CircleX - CentreX) * (tracer.CircleX - CentreX) + (tracer.CircleY - CentreY) * (tracer.CircleY - CentreY) );
		if ( tracer.Mistake != "" || off > 0.01f * Radius || MathF.Abs( tracer.CircleRadius - Radius ) > 0.01f * Radius )
			failures.Add( $"A hinted circle isn't refined: {tracer.CircleX}, {tracer.CircleY}, {tracer.CircleRadius} ({tracer.Mistake})" );
	}

	// Nothing round, or too small: a reason and no code
	static void Refused( List<string> failures )
	{
		var blank = new byte[Side * Side * 4];
		for ( int i = 0; i < blank.Length; i++ ) blank[i] = (byte)(i % 4 == 3 ? 255 : 200);
		var tracer = Trace( blank, Side, Side );
		if ( tracer.Mistake == "" || tracer.Code != "" ) failures.Add( "A blank picture traced to something" );
		var tiny = Trace( new byte[8 * 8 * 4], 8, 8 );
		if ( tiny.Mistake == "" || !tiny.Done ) failures.Add( "A tiny picture wasn't refused" );
	}

	// The same picture, the same code; work goes a little at a time
	static void Same( List<string> failures, byte[] picture )
	{
		var a = Trace( picture, Side, Side );
		var b = new PicassoEyeTracer( picture, Side, Side );
		var steps = 0;
		var last = -1f;
		while ( !b.Step( 500 ) && steps < 100000 )
		{
			steps++;
			if ( b.Progress < last ) failures.Add( "Progress went back" );
			last = b.Progress;
		}
		if ( a.Code != b.Code ) failures.Add( "The same picture traced to different code" );
		if ( steps < 50 ) failures.Add( $"The work came in {steps} steps of 500: not a little at a time" );
	}

	static PicassoEyeTracer Trace( byte[] rgba, int width, int height )
	{
		var tracer = new PicassoEyeTracer( rgba, width, height );
		Finish( tracer );
		return tracer;
	}

	static void Finish( PicassoEyeTracer tracer )
	{
		var steps = 0;
		while ( !tracer.Step( 8000 ) && steps < 20000 ) steps++;
	}

	// ---- The drawings -----------------------------------------------------------------------------------------------

	// Dark at iris point (x, y), y up
	static bool Dark( string kind, float x, float y )
	{
		var rho = MathF.Sqrt( x * x + y * y );
		if ( rho > 1f ) return false;
		if ( kind == "tomoe" ) return rho <= 0.2f || Tomoe( x, y, rho );
		if ( kind == "ring" ) return rho <= 0.2f || (rho >= 0.45f && rho <= 0.55f);
		return Spiral( x, y, rho );
	}

	// Three tomoe at 0.6: a head of 0.1 and a tail tapering behind it along the ring over 50 degrees
	static bool Tomoe( float x, float y, float rho )
	{
		var theta = MathF.Atan2( y, x ) * 180f / MathF.PI;
		for ( int k = 0; k < 3; k++ )
		{
			var phi = 90f + k * 120f;
			var hx = 0.6f * MathF.Cos( phi * MathF.PI / 180f );
			var hy = 0.6f * MathF.Sin( phi * MathF.PI / 180f );
			if ( (x - hx) * (x - hx) + (y - hy) * (y - hy) <= 0.01f ) return true;
			var behind = phi - theta;
			while ( behind < 0f ) behind += 360f;
			while ( behind >= 360f ) behind -= 360f;
			var t = behind / 50f;
			if ( t <= 1f && MathF.Abs( rho - 0.6f ) <= 0.1f * (1f - t) ) return true;
		}
		return false;
	}

	// One and a half turns out from 0.12, 0.5 apart a turn, 0.14 wide
	static bool Spiral( float x, float y, float rho )
	{
		var theta = MathF.Atan2( y, x );
		if ( theta < 0f ) theta += 2f * MathF.PI;
		var b = 0.5f / (2f * MathF.PI);
		for ( int k = 0; k < 4; k++ )
		{
			var at = theta + 2f * MathF.PI * k;
			if ( at <= 2f * MathF.PI * 1.6f && MathF.Abs( rho - (0.12f + b * at) ) <= 0.07f ) return true;
		}
		return false;
	}

	// The picture: grey round a disc of the iris colour with the dark shapes, 2x2 samples a pixel
	static byte[] Picture( string kind )
	{
		var ir = kind == "tomoe" ? 0.85f : (kind == "ring" ? 0.45f : 0.95f);
		var ig = kind == "tomoe" ? 0.1f : (kind == "ring" ? 0.2f : 0.55f);
		var ib = kind == "tomoe" ? 0.1f : (kind == "ring" ? 0.7f : 0.1f);
		var rgba = new byte[Side * Side * 4];
		for ( int py = 0; py < Side; py++ )
			for ( int px = 0; px < Side; px++ )
			{
				var r = 0f;
				var g = 0f;
				var b = 0f;
				for ( int s = 0; s < 4; s++ )
				{
					var x = (px - 0.25f + 0.5f * (s % 2) - CentreX) / Radius;
					var y = -(py - 0.25f + 0.5f * (s / 2) - CentreY) / Radius;
					if ( x * x + y * y > 1f )
					{
						r += 0.86f;
						g += 0.87f;
						b += 0.88f;
					}
					else if ( Dark( kind, x, y ) )
					{
						r += 0.03f;
						g += 0.02f;
						b += 0.02f;
					}
					else
					{
						r += ir;
						g += ig;
						b += ib;
					}
				}
				var i = (py * Side + px) * 4;
				rgba[i] = (byte)(r * 255f / 4f + 0.5f);
				rgba[i + 1] = (byte)(g * 255f / 4f + 0.5f);
				rgba[i + 2] = (byte)(b * 255f / 4f + 0.5f);
				rgba[i + 3] = 255;
			}
		return rgba;
	}

	// ---- The traced shapes ------------------------------------------------------------------------------------------

	// Intersection over union of the drawn dark shapes and the traced ones (pupil, rings, dark paths with their copies)
	static float Overlap( string kind, string code )
	{
		var pupil = 0f;
		var ringMid = new List<float>();
		var ringWidth = new List<float>();
		var paths = new List<List<float[]>>();
		foreach ( var raw in code.Split( '\n' ) )
		{
			var line = raw.Trim();
			var args = Arguments( line );
			if ( line.StartsWith( "Look.EyePupil( \"round\"" ) ) pupil = Value( args[1] ) * 0.3f;
			if ( line.StartsWith( "Look.EyeLayer( \"ring\"" ) && Lightness( args[4] ) < 0.3f )
			{
				ringMid.Add( Value( args[3] ) );
				ringWidth.Add( Value( args[5] ) );
			}
			if ( line.StartsWith( "Look.EyePath(" ) && Lightness( args[0] ) < 0.3f )
			{
				var contours = PicassoEyePath.Contours( args[4].Trim( '"' ) );
				var count = (int)Value( args[1] );
				var angle = Value( args[2] );
				for ( int c = 0; c < count; c++ )
				{
					var turn = (angle + c * 360f / count) * MathF.PI / 180f;
					var copy = new List<float[]>();
					foreach ( var contour in contours )
					{
						var turned = new float[contour.Length];
						for ( int i = 0; i < contour.Length; i += 2 )
						{
							turned[i] = contour[i] * MathF.Cos( turn ) - contour[i + 1] * MathF.Sin( turn );
							turned[i + 1] = contour[i] * MathF.Sin( turn ) + contour[i + 1] * MathF.Cos( turn );
						}
						copy.Add( turned );
					}
					paths.Add( copy );
				}
			}
		}
		var both = 0;
		var either = 0;
		var crossings = new List<float>();
		for ( int j = 0; j < Check; j++ )
		{
			var y = 1f - (j + 0.5f) * 2f / Check;
			for ( int i = 0; i < Check; i++ )
			{
				var x = -1f + (i + 0.5f) * 2f / Check;
				var rho = MathF.Sqrt( x * x + y * y );
				if ( rho > 1f ) continue;
				var mine = rho <= pupil;
				for ( int r = 0; r < ringMid.Count && !mine; r++ ) mine = MathF.Abs( rho - ringMid[r] ) <= ringWidth[r] * 0.5f;
				for ( int p = 0; p < paths.Count && !mine; p++ ) mine = Inside( paths[p], x, y );
				var drawn = Dark( kind, x, y );
				if ( mine && drawn ) both++;
				if ( mine || drawn ) either++;
			}
		}
		return either > 0 ? both / (float)either : 0f;
	}

	// Even-odd over all the contours of a path
	static bool Inside( List<float[]> contours, float x, float y )
	{
		var inside = false;
		foreach ( var c in contours )
		{
			var n = c.Length / 2;
			for ( int i = 0; i < n; i++ )
			{
				var k = (i + 1) % n;
				var y1 = c[i * 2 + 1];
				var y2 = c[k * 2 + 1];
				if ( (y1 > y) == (y2 > y) ) continue;
				var cross = c[i * 2] + (y - y1) * (c[k * 2] - c[i * 2]) / (y2 - y1);
				if ( x < cross ) inside = !inside;
			}
		}
		return inside;
	}

	// The arguments of a code line, split at commas outside quotes
	static List<string> Arguments( string line )
	{
		var args = new List<string>();
		var open = line.IndexOf( '(' );
		var close = line.LastIndexOf( ')' );
		if ( open < 0 || close <= open ) return args;
		var quoted = false;
		var piece = new System.Text.StringBuilder();
		for ( int i = open + 1; i < close; i++ )
		{
			var c = line[i];
			if ( c == '"' ) quoted = !quoted;
			if ( c == ',' && !quoted )
			{
				args.Add( piece.ToString().Trim() );
				piece.Clear();
				continue;
			}
			piece.Append( c );
		}
		args.Add( piece.ToString().Trim() );
		return args;
	}

	// A plain decimal number ('.' only), 0 when it doesn't read
	static float Value( string text )
	{
		var negative = text.StartsWith( "-" );
		var value = 0f;
		var scale = 0f;
		foreach ( var c in negative ? text.Substring( 1 ) : text )
		{
			if ( c == '.' )
			{
				scale = 1f;
				continue;
			}
			if ( c < '0' || c > '9' ) return 0f;
			if ( scale == 0f ) value = value * 10f + (c - '0');
			else
			{
				scale *= 0.1f;
				value += (c - '0') * scale;
			}
		}
		return negative ? -value : value;
	}

	// Mean of a "#rrggbb" colour's channels, 0-1
	static float Lightness( string quoted )
	{
		var hex = quoted.Trim( '"' );
		if ( hex.Length < 7 ) return 1f;
		var digits = "0123456789abcdef";
		var sum = 0f;
		for ( int i = 1; i < 7; i += 2 )
			sum += digits.IndexOf( char.ToLowerInvariant( hex[i] ) ) * 16 + digits.IndexOf( char.ToLowerInvariant( hex[i + 1] ) );
		return sum / (3f * 255f);
	}
}
