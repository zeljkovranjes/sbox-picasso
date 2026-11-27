/// <summary>
/// A shape an effect script builds: strokes of points (open lines, closed loops and filled outlines) and solids (boxes,
/// balls and tubes), in shape units (a stock shape spans -1 to 1; a layer's <c>Scale</c> says how many inches one is).
/// x runs to the body's right, y up, z out of the shape's plane. Points go in with <see cref="Point"/> and are finished
/// into a stroke with <see cref="EndLine"/>, <see cref="EndLoop"/> or <see cref="EndFill"/>; the helpers (circle,
/// polygon, star, arc, rect, line, add) finish their own. Each change bumps <see cref="Version"/>, so what draws it can
/// tell when to rebuild. Over a cap, the change is refused and <see cref="Refusal"/> says why.
/// </summary>
public sealed class PicassoFxShape
{
	public const int MaxPoints = 500;
	public const int MaxSolids = 32;
	public const int MaxSegments = 96;

	public const int Open = 0;
	public const int Loop = 1;
	public const int Filled = 2;

	public const int SolidBox = 0;
	public const int SolidBall = 1;
	public const int SolidTube = 2;

	public List<float> Xs { get; set; } = new List<float>();
	public List<float> Ys { get; set; } = new List<float>();
	public List<float> Zs { get; set; } = new List<float>();

	/// <summary>Where each finished stroke starts in the points, and what it is (<see cref="Open"/>, <see cref="Loop"/>, <see cref="Filled"/>).</summary>
	public List<int> StrokeStarts { get; set; } = new List<int>();
	public List<int> StrokeKinds { get; set; } = new List<int>();

	/// <summary>Each solid's kind, and seven numbers for it: a point (centre, or a tube's start), a size or a tube's end, and a radius.</summary>
	public List<int> SolidKinds { get; set; } = new List<int>();
	public List<float> Solids { get; set; } = new List<float>();

	/// <summary>Bumped by every change.</summary>
	public int Version { get; private set; }

	/// <summary>Tells shapes apart (scripts can't compare script objects): set by whoever makes it, unique within an effect.</summary>
	public int Id { get; set; }

	/// <summary>Why the last change was refused, or null.</summary>
	public string Refusal { get; private set; }

	// Where the points not yet finished into a stroke start
	int _pending;

	public int PointCount => Xs.Count;

	/// <summary>Finished strokes (points still waiting for an End are left out).</summary>
	public int StrokeCount => StrokeStarts.Count;

	/// <summary>Where stroke <paramref name="stroke"/> ends (one past its last point).</summary>
	public int StrokeEnd( int stroke ) => stroke + 1 < StrokeStarts.Count ? StrokeStarts[stroke + 1] : _pending;

	public bool Point( float x, float y, float z )
	{
		if ( Xs.Count >= MaxPoints ) return Refuse( $"A shape has at most {MaxPoints} points" );
		Xs.Add( Finite( x ) );
		Ys.Add( Finite( y ) );
		Zs.Add( Finite( z ) );
		Version++;
		return true;
	}

	public bool EndLine() => End( Open, 2 );
	public bool EndLoop() => End( Loop, 3 );
	public bool EndFill() => End( Filled, 3 );

	// The points since the last stroke become one of kind; too few to draw are dropped
	bool End( int kind, int fewest )
	{
		if ( Xs.Count - _pending < fewest )
		{
			Truncate( _pending );
			return true;
		}

		StrokeStarts.Add( _pending );
		StrokeKinds.Add( kind );
		_pending = Xs.Count;
		Version++;
		return true;
	}

	/// <summary>Finishes any points left waiting as an open line, so everything drawn shows.</summary>
	public void Settle()
	{
		if ( _pending < Xs.Count ) EndLine();
	}

	public bool Line( Vector3 a, Vector3 b ) => Point( a.x, a.y, a.z ) && Point( b.x, b.y, b.z ) && EndLine();

	public bool Circle( float radius, int segments )
	{
		segments = Math.Clamp( segments, 3, MaxSegments );
		for ( int k = 0; k < segments; k++ )
		{
			var angle = k * MathF.PI * 2f / segments;
			if ( !Point( radius * MathF.Cos( angle ), radius * MathF.Sin( angle ), 0f ) ) return false;
		}

		return EndLoop();
	}

	/// <summary>A regular polygon with a corner at the top.</summary>
	public bool Polygon( int sides, float radius )
	{
		sides = Math.Clamp( sides, 3, MaxSegments );
		for ( int k = 0; k < sides; k++ )
		{
			var angle = MathF.PI * 0.5f + k * MathF.PI * 2f / sides;
			if ( !Point( radius * MathF.Cos( angle ), radius * MathF.Sin( angle ), 0f ) ) return false;
		}

		return EndLoop();
	}

	/// <summary>A star of <paramref name="tips"/> points, a tip at the top.</summary>
	public bool Star( int tips, float outer, float inner )
	{
		tips = Math.Clamp( tips, 2, MaxSegments / 2 );
		for ( int k = 0; k < tips * 2; k++ )
		{
			var angle = MathF.PI * 0.5f + k * MathF.PI / tips;
			var r = k % 2 == 0 ? outer : inner;
			if ( !Point( r * MathF.Cos( angle ), r * MathF.Sin( angle ), 0f ) ) return false;
		}

		return EndLoop();
	}

	/// <summary>Part of a circle, from <paramref name="from"/> to <paramref name="to"/> degrees (0 is to the right, 90 up).</summary>
	public bool Arc( float radius, float from, float to, int segments )
	{
		segments = Math.Clamp( segments, 1, MaxSegments );
		for ( int k = 0; k <= segments; k++ )
		{
			var angle = (from + (to - from) * k / segments) * MathF.PI / 180f;
			if ( !Point( radius * MathF.Cos( angle ), radius * MathF.Sin( angle ), 0f ) ) return false;
		}

		return EndLine();
	}

	public bool Rect( float width, float height )
	{
		var x = width * 0.5f;
		var y = height * 0.5f;
		return Point( -x, -y, 0f ) && Point( x, -y, 0f ) && Point( x, y, 0f ) && Point( -x, y, 0f ) && EndLoop();
	}

	/// <summary>Copies <paramref name="other"/> in, scaled, turned (degrees, in the shape's plane) and moved to (x, y).</summary>
	public bool Add( PicassoFxShape other, float x, float y, float scale, float turn )
	{
		other.Settle();
		var cos = MathF.Cos( turn * MathF.PI / 180f ) * scale;
		var sin = MathF.Sin( turn * MathF.PI / 180f ) * scale;
		var strokes = other.StrokeCount;
		for ( int s = 0; s < strokes; s++ )
		{
			var end = other.StrokeEnd( s );
			for ( int i = other.StrokeStarts[s]; i < end; i++ )
			{
				var px = other.Xs[i];
				var py = other.Ys[i];
				if ( !Point( x + px * cos - py * sin, y + px * sin + py * cos, other.Zs[i] * scale ) ) return false;
			}

			End( other.StrokeKinds[s], 1 );
		}

		for ( int k = 0; k < other.SolidKinds.Count; k++ )
		{
			var at = k * 7;
			var s = other.Solids;
			var ax = s[at];
			var ay = s[at + 1];
			var bx = s[at + 3];
			var by = s[at + 4];
			var tube = other.SolidKinds[k] == SolidTube;
			var a = new Vector3( x + ax * cos - ay * sin, y + ax * sin + ay * cos, s[at + 2] * scale );
			var b = tube ? new Vector3( x + bx * cos - by * sin, y + bx * sin + by * cos, s[at + 5] * scale ) : new Vector3( bx, by, s[at + 5] ) * scale;
			if ( !Solid( other.SolidKinds[k], a, b, s[at + 6] * scale ) ) return false;
		}

		return true;
	}

	/// <summary>Adds a mirror image of every stroke and solid across the shape's middle (x to -x): draw one side, mirror it.</summary>
	public bool Mirror()
	{
		Settle();
		var strokes = StrokeCount;
		for ( int s = 0; s < strokes; s++ )
		{
			var end = StrokeEnd( s );
			for ( int i = StrokeStarts[s]; i < end; i++ )
			{
				if ( !Point( -Xs[i], Ys[i], Zs[i] ) ) return false;
			}

			End( StrokeKinds[s], 1 );
		}

		var solids = SolidKinds.Count;
		for ( int k = 0; k < solids; k++ )
		{
			var at = k * 7;
			var tube = SolidKinds[k] == SolidTube;
			var a = new Vector3( -Solids[at], Solids[at + 1], Solids[at + 2] );
			var b = new Vector3( tube ? -Solids[at + 3] : Solids[at + 3], Solids[at + 4], Solids[at + 5] );
			if ( !Solid( SolidKinds[k], a, b, Solids[at + 6] ) ) return false;
		}

		return true;
	}

	public bool Box( Vector3 centre, Vector3 size ) => Solid( SolidBox, centre, size, 0f );
	public bool Ball( Vector3 centre, float radius ) => Solid( SolidBall, centre, Vector3.Zero, radius );
	public bool Tube( Vector3 from, Vector3 to, float radius ) => Solid( SolidTube, from, to, radius );

	bool Solid( int kind, Vector3 a, Vector3 b, float radius )
	{
		if ( SolidKinds.Count >= MaxSolids ) return Refuse( $"A shape has at most {MaxSolids} solids" );
		SolidKinds.Add( kind );
		Solids.Add( Finite( a.x ) );
		Solids.Add( Finite( a.y ) );
		Solids.Add( Finite( a.z ) );
		Solids.Add( Finite( b.x ) );
		Solids.Add( Finite( b.y ) );
		Solids.Add( Finite( b.z ) );
		Solids.Add( MathF.Max( Finite( radius ), 0f ) );
		Version++;
		return true;
	}

	public void Clear()
	{
		Truncate( 0 );
		StrokeStarts.Clear();
		StrokeKinds.Clear();
		SolidKinds.Clear();
		Solids.Clear();
		Version++;
	}

	void Truncate( int count )
	{
		while ( Xs.Count > count )
		{
			Xs.RemoveAt( Xs.Count - 1 );
			Ys.RemoveAt( Ys.Count - 1 );
			Zs.RemoveAt( Zs.Count - 1 );
		}

		_pending = Math.Min( _pending, count );
	}

	bool Refuse( string why )
	{
		Refusal = why;
		return false;
	}

	// Shapes never hold NaN or infinities, whatever the script did
	static float Finite( float value ) => value != value ? 0f : Math.Clamp( value, -1000f, 1000f );
}
