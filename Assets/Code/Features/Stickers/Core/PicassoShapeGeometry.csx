/// <summary>
/// A primitive shape as closed outlines (polygons, flat x,y lists) in sticker units after a transform: circles and
/// ellipses as 64-sided polygons, rounded corners as quarter circles, paths cut into straight pieces, lines and text as
/// a strip of quads with a round cap at each point (all turned the same way, so where they overlap they stay filled).
/// Transforms are 2×3 matrices <c>[a b c d e f]</c>: x' = a x + c y + e, y' = b x + d y + f.
/// </summary>
public sealed class PicassoShapeGeometry
{
	public const int CircleSides = 64;
	public const int CapSides = 10;

	PicassoShapeFont _font = new PicassoShapeFont();
	PicassoShapePath _path = new PicassoShapePath();

	/// <summary>The last path's mistake ("" for none).</summary>
	public string PathError { get; private set; } = "";

	public static float[] Identity() => new float[] { 1f, 0f, 0f, 1f, 0f, 0f };

	/// <summary><paramref name="outer"/> after <paramref name="inner"/>.</summary>
	public static float[] Multiply( float[] outer, float[] inner )
	{
		return new float[]
		{
			outer[0] * inner[0] + outer[2] * inner[1],
			outer[1] * inner[0] + outer[3] * inner[1],
			outer[0] * inner[2] + outer[2] * inner[3],
			outer[1] * inner[2] + outer[3] * inner[3],
			outer[0] * inner[4] + outer[2] * inner[5] + outer[4],
			outer[1] * inner[4] + outer[3] * inner[5] + outer[5],
		};
	}

	/// <summary>A node's own transforms (in the order written) as one matrix.</summary>
	public static float[] OwnMatrix( PicassoShape shape )
	{
		var m = Identity();
		var t = shape.Transforms;
		for ( var i = 0; i + 2 < t.Count; i += 3 )
		{
			int op = (int)t[i];
			var a = t[i + 1];
			var b = t[i + 2];
			float[] step = Identity();
			if ( op == PicassoShape.OpMove ) step = new float[] { 1f, 0f, 0f, 1f, a, b };
			else if ( op == PicassoShape.OpTurn )
			{
				var r = a * (float)Math.PI / 180f;
				var cos = (float)Math.Cos( r );
				var sin = (float)Math.Sin( r );
				step = new float[] { cos, sin, -sin, cos, 0f, 0f };
			}
			else if ( op == PicassoShape.OpScale ) step = new float[] { a, 0f, 0f, b, 0f, 0f };
			else if ( op == PicassoShape.OpMirror ) step = new float[] { -1f, 0f, 0f, 1f, 0f, 0f };
			else if ( op == PicassoShape.OpFlip ) step = new float[] { 1f, 0f, 0f, -1f, 0f, 0f };
			m = Multiply( step, m );
		}

		return m;
	}

	/// <summary>How much a matrix scales lengths (the square root of its area scale).</summary>
	public static float LengthScale( float[] m ) => (float)Math.Sqrt( Math.Abs( m[0] * m[3] - m[1] * m[2] ) );

	/// <summary>A primitive's outlines after <paramref name="m"/>; empty for an operation or an empty shape.</summary>
	public List<float[]> Outlines( PicassoShape shape, float[] m )
	{
		PathError = "";
		var outlines = new List<float[]>();
		var n = shape.Numbers;
		int kind = shape.Kind;
		switch ( kind )
		{
			case 1:
				outlines.Add( Box( N( n, 0 ) * 0.5f, N( n, 1 ) * 0.5f, 0f, m ) );
				break;
			case 2:
				outlines.Add( Box( N( n, 0 ) * 0.5f, N( n, 1 ) * 0.5f, N( n, 2 ), m ) );
				break;
			case 3:
				outlines.Add( Oval( N( n, 0 ), N( n, 0 ), m ) );
				break;
			case 4:
				outlines.Add( Oval( N( n, 0 ), N( n, 1 ), m ) );
				break;
			case 5:
				outlines.Add( Regular( (int)Math.Clamp( N( n, 0 ), 3f, 32f ), N( n, 1 ), N( n, 1 ), m ) );
				break;
			case 6:
				outlines.Add( Regular( (int)Math.Clamp( N( n, 0 ), 3f, 32f ) * 2, N( n, 1 ), N( n, 2 ), m ) );
				break;
			case 7:
				Filled( shape.Text, m, outlines );
				break;
			case 8:
				Lined( shape.Text, N( n, 0 ), m, outlines );
				break;
			case 9:
				Lettered( shape.Text, shape.Font, m, outlines );
				break;
		}

		return outlines;
	}

	static float N( List<float> n, int i ) => i < n.Count ? n[i] : 0f;

	static float[] Apply( List<float> points, float[] m )
	{
		var result = new float[points.Count];
		for ( var i = 0; i + 1 < points.Count; i += 2 )
		{
			var x = points[i];
			var y = points[i + 1];
			result[i] = m[0] * x + m[2] * y + m[4];
			result[i + 1] = m[1] * x + m[3] * y + m[5];
		}

		return result;
	}

	static float[] Box( float hw, float hh, float radius, float[] m )
	{
		var p = new List<float>();
		hw = Math.Abs( hw );
		hh = Math.Abs( hh );
		var r = Math.Clamp( radius, 0f, Math.Min( hw, hh ) );
		if ( r <= 0.0001f )
		{
			p.Add( -hw ); p.Add( -hh ); p.Add( hw ); p.Add( -hh ); p.Add( hw ); p.Add( hh ); p.Add( -hw ); p.Add( hh );
			return Apply( p, m );
		}

		// Corners from the bottom right, anticlockwise
		Corner( p, hw - r, -hh + r, r, -90f );
		Corner( p, hw - r, hh - r, r, 0f );
		Corner( p, -hw + r, hh - r, r, 90f );
		Corner( p, -hw + r, -hh + r, r, 180f );
		return Apply( p, m );
	}

	static void Corner( List<float> p, float cx, float cy, float r, float from )
	{
		var steps = 8;
		for ( var s = 0; s <= steps; s++ )
		{
			var a = ( from + 90f * s / steps ) * (float)Math.PI / 180f;
			p.Add( cx + r * (float)Math.Cos( a ) );
			p.Add( cy + r * (float)Math.Sin( a ) );
		}
	}

	static float[] Oval( float rx, float ry, float[] m )
	{
		var p = new List<float>();
		for ( var s = 0; s < CircleSides; s++ )
		{
			var a = s * 2f * (float)Math.PI / CircleSides;
			p.Add( rx * (float)Math.Cos( a ) );
			p.Add( ry * (float)Math.Sin( a ) );
		}

		return Apply( p, m );
	}

	// Corners alternate between the two radii, the first straight up: a polygon (both the same) or a star
	static float[] Regular( int corners, float outer, float inner, float[] m )
	{
		var p = new List<float>();
		for ( var s = 0; s < corners; s++ )
		{
			var a = (float)Math.PI * 0.5f + s * 2f * (float)Math.PI / corners;
			var r = s % 2 == 0 ? outer : inner;
			p.Add( r * (float)Math.Cos( a ) );
			p.Add( r * (float)Math.Sin( a ) );
		}

		return Apply( p, m );
	}

	void Filled( string text, float[] m, List<float[]> outlines )
	{
		if ( !_path.Read( text ) ) PathError = _path.Error;
		foreach ( var line in _path.Lines )
		{
			var points = new List<float>( line );
			if ( points.Count >= 6 ) outlines.Add( Apply( points, m ) );
		}
	}

	void Lined( string text, float width, float[] m, List<float[]> outlines )
	{
		if ( !_path.Read( text ) ) PathError = _path.Error;
		for ( var i = 0; i < _path.Lines.Count; i++ )
		{
			var points = new List<float>( _path.Lines[i] );
			if ( _path.Closed[i] )
			{
				points.Add( points[0] );
				points.Add( points[1] );
			}

			Strip( Apply( points, m ), width * 0.5f * LengthScale( m ), outlines );
		}
	}

	void Lettered( string text, string font, float[] m, List<float[]> outlines )
	{
		var advance = new List<float>();
		var strokes = _font.Strokes( text, advance );
		if ( strokes.Count == 0 ) return;
		// Fitted 1.8 wide, capitals at most 0.7 tall (21 font units from -9 to 12), centred
		var width = Math.Max( advance[0], 1f );
		var unit = Math.Min( 1.8f / width, 0.7f / 21f );
		var fit = new float[] { unit, 0f, 0f, unit, -width * 0.5f * unit, -1.5f * unit };
		var total = Multiply( m, fit );
		var half = PicassoShapeFont.Weight( font ) * 21f * 0.5f * LengthScale( total );
		foreach ( var stroke in strokes ) Strip( Apply( new List<float>( stroke ), total ), half, outlines );
	}


	/// <summary>A polyline (already transformed) as quads and round caps, all anticlockwise.</summary>
	static void Strip( float[] points, float half, List<float[]> outlines )
	{
		if ( half <= 0f ) return;
		for ( var i = 0; i + 3 < points.Length; i += 2 )
		{
			var x0 = points[i];
			var y0 = points[i + 1];
			var x1 = points[i + 2];
			var y1 = points[i + 3];
			var dx = x1 - x0;
			var dy = y1 - y0;
			var length = (float)Math.Sqrt( dx * dx + dy * dy );
			if ( length < 0.000001f ) continue;
			var nx = -dy / length * half;
			var ny = dx / length * half;
			// Anticlockwise: right side forwards, left side back
			outlines.Add( new float[] { x0 - nx, y0 - ny, x1 - nx, y1 - ny, x1 + nx, y1 + ny, x0 + nx, y0 + ny } );
		}

		for ( var i = 0; i + 1 < points.Length; i += 2 ) outlines.Add( Cap( points[i], points[i + 1], half ) );
	}

	static float[] Cap( float x, float y, float r )
	{
		var p = new float[CapSides * 2];
		for ( var s = 0; s < CapSides; s++ )
		{
			var a = s * 2f * (float)Math.PI / CapSides;
			p[s * 2] = x + r * (float)Math.Cos( a );
			p[s * 2 + 1] = y + r * (float)Math.Sin( a );
		}

		return p;
	}
}
