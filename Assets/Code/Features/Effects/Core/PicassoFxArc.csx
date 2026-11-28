/// <summary>
/// One lightning arc (<c>Lightning( from, to, branches )</c>): its ends (a joint or anchor of the wearer, or a world
/// place), its look (<c>Width</c>, <c>Color</c>, <c>Jitter</c>, <c>Segments</c>, <c>Branches</c>, <c>Every</c>,
/// <c>Seed</c>, <c>Off</c>) and its shape. The shape is made again every <see cref="Every"/> seconds of the shared clock
/// from the synced random numbers (the wearer, the effect, the arc's place, its seed and the clock's beat), so every
/// screen draws the same bolt at the same moment. It is kept along the line between the ends (a share of the way, and
/// two sideways offsets in jitter units), so the bolt follows its ends every frame and takes a new shape only on its
/// beat; its brightness never changes with the shape (no flashing). Held to <see cref="PicassoFxCaps"/>; the arrays are
/// made once, so nothing is allocated per frame. Engine-free.
/// </summary>
public sealed class PicassoFxArc
{
	public const int MostPoints = PicassoFxCaps.ArcMostSegments + 1;
	public const int MostBranchPoints = PicassoFxCaps.ArcBranchMostSegments + 1;

	PicassoFxSyncedRandom _random = new PicassoFxSyncedRandom();
	int _madeBeat = -1;
	int _madeSegments = -1;
	int _madeBranches = -1;
	int _madeSeed = -1;
	bool _made;

	// The line this frame (Frame): its start, way (length 1), length, and two sideways ways
	Vector3 _start;
	Vector3 _way;
	Vector3 _side;
	Vector3 _up;
	float _length;
	float _jitter;

	/// <summary>The arc's place in the effect (0 to 3): part of its seed.</summary>
	public int Index { get; set; }

	/// <summary>Its first end: a joint or anchor (0 and up), or a world place when <see cref="FromJoint"/> is -1.</summary>
	public int FromJoint { get; set; } = PicassoFxJoints.LeftHand;
	public Vector3 FromPlace { get; set; }

	/// <summary>Its far end, the same way.</summary>
	public int ToJoint { get; set; } = PicassoFxJoints.RightHand;
	public Vector3 ToPlace { get; set; }

	/// <summary>Segments of its bolt (2 to <see cref="PicassoFxCaps.ArcMostSegments"/>; 12 unless set).</summary>
	public int Segments { get; private set; } = 12;

	/// <summary>Branches off its bolt (0 to <see cref="PicassoFxCaps.ArcMostBranches"/>).</summary>
	public int Branches { get; private set; }

	/// <summary>Its width (inches, scaled with the body; at most <see cref="PicassoFxCaps.ArcMostWidth"/>).</summary>
	public float Width { get; private set; } = 1f;

	/// <summary>How far it wanders from the straight line (inches, scaled with the body; at most <see cref="PicassoFxCaps.ArcMostJitter"/>).</summary>
	public float Jitter { get; private set; } = 4f;

	/// <summary>Seconds it keeps one shape (<see cref="PicassoFxCaps.ArcLeastSeconds"/> to <see cref="PicassoFxCaps.ArcMostSeconds"/>).</summary>
	public float Every { get; private set; } = 0.08f;

	/// <summary>The script's own number for its shapes (0 to 9,999): another seed, another family of bolts.</summary>
	public int Seed { get; private set; }

	/// <summary>Its colour (the bright core is white).</summary>
	public Color Colour { get; set; } = new Color( 0.55f, 0.75f, 1f, 1f );

	/// <summary>Whether it is hidden.</summary>
	public bool Off { get; set; }

	/// <summary>The bolt's points: share of the way (0 to 1) and sideways offsets (jitter units), <see cref="PointCount"/> of them.</summary>
	public float[] T { get; set; } = new float[MostPoints];
	public float[] U { get; set; } = new float[MostPoints];
	public float[] V { get; set; } = new float[MostPoints];
	public int PointCount { get; private set; }

	/// <summary>The branches' points, <see cref="MostBranchPoints"/> a branch (branch b's point k at b × MostBranchPoints + k), and how many each has.</summary>
	public float[] BT { get; set; } = new float[PicassoFxCaps.ArcMostBranches * MostBranchPoints];
	public float[] BU { get; set; } = new float[PicassoFxCaps.ArcMostBranches * MostBranchPoints];
	public float[] BV { get; set; } = new float[PicassoFxCaps.ArcMostBranches * MostBranchPoints];
	public int[] BranchPoints { get; set; } = new int[PicassoFxCaps.ArcMostBranches];
	public int BranchCount { get; private set; }

	public void SetSegments( float n ) => Segments = Math.Clamp( (int)MathF.Round( Clean( n ) ), 2, PicassoFxCaps.ArcMostSegments );
	public void SetBranches( float n ) => Branches = Math.Clamp( (int)MathF.Round( Clean( n ) ), 0, PicassoFxCaps.ArcMostBranches );
	public void SetWidth( float n ) => Width = Math.Clamp( Clean( n ), 0.05f, PicassoFxCaps.ArcMostWidth );
	public void SetJitter( float n ) => Jitter = Math.Clamp( Clean( n ), 0f, PicassoFxCaps.ArcMostJitter );
	public void SetEvery( float n ) => Every = Math.Clamp( Clean( n ), PicassoFxCaps.ArcLeastSeconds, PicassoFxCaps.ArcMostSeconds );
	public void SetSeed( float n ) => Seed = Math.Clamp( (int)MathF.Floor( Clean( n ) ), 0, 9999 );

	/// <summary>The shape's beat at <paramref name="clock"/> (the shared clock, seconds): a new beat every <see cref="Every"/> seconds.</summary>
	public int BeatAt( float clock )
	{
		if ( !float.IsFinite( clock ) || clock < 0f ) return 0;
		var beat = Math.Floor( clock / Every );
		return beat > 2000000000.0 ? (int)(beat % 2000000000.0) : (int)beat;
	}

	/// <summary>
	/// Makes the shape of beat <paramref name="beat"/> for the wearer and effect hashes given (see
	/// <see cref="PicassoFxSyncedRandom"/>), unless it is made already; true when it took a new shape. The same
	/// numbers give the same shape on every machine.
	/// </summary>
	public bool Shape( uint wearer, uint effect, int beat )
	{
		if ( _made && beat == _madeBeat && Segments == _madeSegments && Branches == _madeBranches && Seed == _madeSeed ) return false;
		_made = true;
		_madeBeat = beat;
		_madeSegments = Segments;
		_madeBranches = Branches;
		_madeSeed = Seed;
		var r = _random;
		r.Wearer = wearer;
		r.Effect = effect;
		r.ForCall( 1000 + Index * 10007 + Seed, beat );

		// The bolt: a jagged walk sideways, pulled back to the line, widest half way and at nothing at its ends
		var n = Segments;
		PointCount = n + 1;
		var u = 0f;
		var v = 0f;
		T[0] = 0f;
		U[0] = 0f;
		V[0] = 0f;
		for ( int i = 1; i < n; i++ )
		{
			var t = (float)i / n;
			u = u * 0.5f + (r.Next() * 2f - 1f);
			v = v * 0.5f + (r.Next() * 2f - 1f);
			var envelope = MathF.Sin( MathF.PI * t );
			T[i] = t + (r.Next() - 0.5f) * 0.4f / n;
			U[i] = u * envelope;
			V[i] = v * envelope;
		}
		T[n] = 1f;
		U[n] = 0f;
		V[n] = 0f;

		// The branches: each leaves the bolt at one of its inner points and forks away, a fifth to a half of its length
		BranchCount = Branches;
		var steps = Math.Clamp( n / 3, 2, PicassoFxCaps.ArcBranchMostSegments );
		for ( int b = 0; b < Branches; b++ )
		{
			var from = 1 + (int)(r.Next() * (n - 1));
			if ( from > n - 1 ) from = n - 1;
			var reach = 0.2f + 0.3f * r.Next();
			var du = r.Next() * 2f - 1f;
			var dv = r.Next() * 2f - 1f;
			var at = b * MostBranchPoints;
			BT[at] = T[from];
			BU[at] = U[from];
			BV[at] = V[from];
			for ( int k = 1; k <= steps; k++ )
			{
				BT[at + k] = BT[at + k - 1] + reach / steps;
				BU[at + k] = BU[at + k - 1] + du + (r.Next() * 2f - 1f) * 0.8f;
				BV[at + k] = BV[at + k - 1] + dv + (r.Next() * 2f - 1f) * 0.8f;
			}
			BranchPoints[b] = steps + 1;
		}
		return true;
	}

	/// <summary>
	/// Puts the arc between <paramref name="from"/> and <paramref name="to"/> for this frame, held to the reach caps:
	/// its first end within <see cref="PicassoFxCaps.MostFromBody"/> of <paramref name="body"/>, its far end within
	/// <see cref="PicassoFxCaps.ArcMostLength"/> of the first (each pulled along its line when farther). Jitter is scaled
	/// by <paramref name="scale"/> (the body's size). False when an end isn't a finite place or the ends meet.
	/// </summary>
	public bool Frame( Vector3 from, Vector3 to, Vector3 body, float scale )
	{
		if ( !PicassoFxCaps.Finite( from ) || !PicassoFxCaps.Finite( to ) || !PicassoFxCaps.Finite( body ) ) return false;
		var start = Within( body, from, PicassoFxCaps.MostFromBody );
		var end = Within( start, to, PicassoFxCaps.ArcMostLength );
		var line = end - start;
		var length = line.Length;
		if ( length < 0.01f ) return false;
		_start = start;
		_way = line / length;
		_length = length;
		_jitter = Jitter * PicassoFxCaps.CleanScale( scale );
		// Two ways across the line: level first, then the one up from it (any line but a straight up one has a level way)
		var side = new Vector3( -_way.y, _way.x, 0f );
		var sideLength = side.Length;
		_side = sideLength > 0.001f ? side / sideLength : new Vector3( 0f, 1f, 0f );
		_up = Vector3.Cross( _way, _side );
		return true;
	}

	/// <summary>The length of the arc set by <see cref="Frame"/> (inches).</summary>
	public float Length => _length;

	/// <summary>Point <paramref name="i"/> of the bolt, placed by the last <see cref="Frame"/>.</summary>
	public Vector3 Point( int i ) => Place( T[i], U[i], V[i] );

	/// <summary>Point <paramref name="k"/> of branch <paramref name="b"/>, placed by the last <see cref="Frame"/>.</summary>
	public Vector3 BranchPoint( int b, int k )
	{
		var at = b * MostBranchPoints + k;
		return Place( BT[at], BU[at], BV[at] );
	}

	Vector3 Place( float t, float u, float v ) => _start + _way * (t * _length) + _side * (u * _jitter) + _up * (v * _jitter);

	// to, or the place most inches from origin along the way to it
	static Vector3 Within( Vector3 origin, Vector3 to, float most )
	{
		var way = to - origin;
		var length = way.Length;
		if ( length <= most ) return to;
		return origin + way * (most / length);
	}

	static float Clean( float v ) => float.IsFinite( v ) ? v : 0f;
}
