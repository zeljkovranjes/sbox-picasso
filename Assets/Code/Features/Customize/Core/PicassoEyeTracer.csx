/// <summary>
/// Traces an eye picture into eye code (<c>Look.Eye…</c> lines), so a drawn iris becomes a design like any other:
/// finds the iris circle (edges voting for a centre, the rim fitted by least squares), reads the disc into a
/// <see cref="Grid"/>² square in iris radii (lids and the white left out), sorts its colours into at most six
/// (k-means from a fixed start), and writes the biggest one as the iris (flat or a radial gradient), a dark round
/// centre as the pupil, a band at the rim as the limbal ring, whole bands as rings and the rest as traced
/// <c>Look.EyePath</c> shapes (marching squares, then Douglas-Peucker), one copy and a count when the shapes repeat
/// round the centre. Deterministic, engine-free and budgeted: <see cref="Step"/> does a bounded amount of work, so the
/// engine runs it over frames.
/// </summary>
public sealed class PicassoEyeTracer
{
	/// <summary>Pixels across the traced square (-1 to 1 iris radii both ways).</summary>
	public const int Grid = 192;
	/// <summary>The most colours a picture is sorted into.</summary>
	public const int MostColours = 6;
	const int Bins = 96;
	const int DetectSide = 160;
	const int AngleBins = 72;
	const int RimBins = 180;
	const int MostRings = 4;
	const float WedgeOverlap = 3f;
	const int GradientSteps = 10;
	const string HexDigits = "0123456789abcdef";
	const string NotFound = "No round iris found in the picture: crop closer to the eye, or turn on The iris fills the picture";
	const float SymmetryMatch = 0.65f;

	const int StageShrink = 0;
	const int StageGradient = 1;
	const int StageEdges = 2;
	const int StageVote = 3;
	const int StageCentre = 4;
	const int StageRim = 5;
	const int StageFit = 6;
	const int StageSample = 7;
	const int StageLids = 8;
	const int StageColours = 9;
	const int StageClasses = 10;
	const int StageStructure = 11;
	const int StageSymmetry = 12;
	const int StageField = 13;
	const int StageContour = 14;
	const int StageSimplify = 15;
	const int StageWrite = 16;
	const int StageDone = 17;
	const int StageRead = 18;

	// The picture
	byte[] _rgba;
	int _w;
	int _h;
	bool _hinted;
	int _stage;
	int _cursor;
	int _pass;

	// Detection picture (shrunk), its gradients and edges
	int _f;
	int _dw;
	int _dh;
	float[] _dr;
	float[] _dg;
	float[] _db;
	float[] _gx;
	float[] _gy;
	float[] _gm;
	float _gmax;
	List<int> _edges = new List<int>();
	float[] _acc;
	int _rmin;
	int _rmax;

	// The rim's edge points at full size
	List<float> _px = new List<float>();
	List<float> _py = new List<float>();
	List<float> _pm = new List<float>();
	float _pmax;

	// The traced square
	float[] _r;
	float[] _g;
	float[] _b;
	byte[] _known;
	int[] _label;
	int _discPixels;

	// Colours
	List<int> _samples = new List<int>();
	float[] _cr = new float[MostColours];
	float[] _cg = new float[MostColours];
	float[] _cb = new float[MostColours];
	int _k;
	float[] _sumR = new float[MostColours];
	float[] _sumG = new float[MostColours];
	float[] _sumB = new float[MostColours];
	int[] _count = new int[MostColours];

	// Structure
	int _base = -1;
	int _pupilClass = -1;
	float _pupilRadius;
	int _limbalClass = -1;
	float _limbalWidth;
	List<int> _ringClass = new List<int>();
	List<float> _ringInner = new List<float>();
	List<float> _ringOuter = new List<float>();
	List<float> _gradientStops = new List<float>();
	List<int> _gradientColour = new List<int>();
	byte[] _covered;

	// Paths: per traced colour class, its mask, copies, wedge and contours
	List<int> _pathClass = new List<int>();
	List<byte[]> _pathMask = new List<byte[]>();
	List<int> _pathCount = new List<int>();
	List<float> _pathWedge = new List<float>();
	List<string> _pathPoints = new List<string>();
	List<float> _pathArea = new List<float>();
	float[] _field;
	float[] _blur;
	int[] _nb1;
	int[] _nb2;
	List<int> _touched = new List<int>();
	List<float[]> _loops = new List<float[]>();

	float _sampleR;
	float _sampleG;
	float _sampleB;

	/// <summary>Starts tracing <paramref name="rgba"/> (rows from the top, 4 bytes a pixel: red, green, blue, alpha).</summary>
	public PicassoEyeTracer( byte[] rgba, int width, int height )
	{
		_rgba = rgba;
		_w = width;
		_h = height;
		Code = "";
		Mistake = "";
		Stage = "Finding the iris";
		_stage = StageRead;
		if ( rgba is null || width < 16 || height < 16 || rgba.Length < width * height * 4 )
		{
			Mistake = "The picture is too small to trace";
			_stage = StageDone;
			Done = true;
		}
	}

	/// <summary>The iris circle in picture pixels (y down), once found.</summary>
	public float CircleX { get; private set; }
	public float CircleY { get; private set; }
	public float CircleRadius { get; private set; }
	/// <summary>Whether the circle was found (or hinted).</summary>
	public bool Found { get; private set; }
	/// <summary>Stop once the circle is found (a first pass over a shrunk picture).</summary>
	public bool StopAfterCircle { get; set; }
	public bool Done { get; private set; }
	/// <summary>The eye code, "" until done or when nothing came of it.</summary>
	public string Code { get; private set; }
	/// <summary>Why nothing came of it, in the player's words ("" when it worked).</summary>
	public string Mistake { get; private set; }
	/// <summary>What it is doing, in the player's words.</summary>
	public string Stage { get; private set; }
	/// <summary>Colours the picture was sorted into.</summary>
	public int Colours => _k;
	/// <summary>Traced shapes (EyePath lines) and each one's copies round the centre.</summary>
	public int PathCount => _pathPoints.Count;
	public int CopiesOf( int path ) => path >= 0 && path < _pathCount.Count ? _pathCount[path] : 0;
	/// <summary>What it found, for checking (symmetry scores per traced colour).</summary>
	public string Report { get; private set; } = "";

	/// <summary>How far along it is, 0 to 1; never goes back (a second read round the pupil, a second fit of the rim).</summary>
	public float Progress
	{
		get
		{
			if ( Done ) return 1f;
			if ( _stage == StageRead ) return _shown;
			var into = _stage <= StageFit ? 0.04f * _stage : 0.25f + 0.045f * (_stage - StageSample);
			_shown = MathF.Max( _shown, Math.Clamp( into, 0f, 0.99f ) );
			return _shown;
		}
	}

	float _shown;

	/// <summary>
	/// The iris is exactly here (a drawing pad's disc): no search, no refit, no lids, no recentring on the pupil.
	/// </summary>
	public void KnowCircle( float x, float y, float radius )
	{
		if ( radius < 4f || Done ) return;
		_hinted = true;
		_circleKnown = true;
		_recentred = true;
		CircleX = x;
		CircleY = y;
		CircleRadius = radius;
		Found = true;
	}

	bool _circleKnown;

	/// <summary>Copies round the centre every traced colour is drawn with (a pad's symmetry), 0 to find them per colour.</summary>
	public int Copies { get; set; }

	/// <summary>The iris is here (picture pixels, y down): it is refined from the edges near it, not searched for.</summary>
	public void Hint( float x, float y, float radius )
	{
		if ( radius < 4f || Done ) return;
		_hinted = true;
		CircleX = x;
		CircleY = y;
		CircleRadius = radius;
		Found = true;
		if ( _stage != StageRead && _stage < StageRim ) Begin( StageRim );
	}

	/// <summary>Does about <paramref name="budget"/> units of work (a unit is about a pixel's worth); true once done.</summary>
	public bool Step( int budget )
	{
		while ( budget > 0 && !Done )
		{
			int used;
			switch ( _stage )
			{
				case StageRead: used = Read( budget ); break;
				case StageShrink: used = Shrink( budget ); break;
				case StageGradient: used = Gradients( budget ); break;
				case StageEdges: used = Edges( budget ); break;
				case StageVote: used = Vote( budget ); break;
				case StageCentre: used = Centre(); break;
				case StageRim: used = Rim( budget ); break;
				case StageFit: used = Fit(); break;
				case StageSample: used = SampleGrid( budget ); break;
				case StageLids: used = Lids(); break;
				case StageColours: used = KMeans( budget ); break;
				case StageClasses: used = Classes( budget ); break;
				case StageStructure: used = Structure(); break;
				case StageSymmetry: used = Symmetry( budget ); break;
				case StageField: used = Field( budget ); break;
				case StageContour: used = Contour( budget ); break;
				case StageSimplify: used = Simplify(); break;
				case StageWrite: used = Write(); break;
				default: used = budget; Done = true; break;
			}
			budget -= Math.Max( used, 1 );
		}
		return Done;
	}

	void Begin( int stage )
	{
		_stage = stage;
		_cursor = 0;
		_pass = 0;
		Stage = "Finding the iris";
		if ( stage >= StageColours && stage != StageRead ) Stage = "Reading the colours";
		if ( stage >= StageSymmetry && stage != StageRead ) Stage = "Finding the symmetry";
		if ( stage >= StageField && stage != StageRead ) Stage = "Tracing the shapes";
		if ( stage >= StageWrite && stage != StageRead ) Stage = "Writing the code";
	}

	void Fail( string why )
	{
		Mistake = why;
		Code = "";
		_stage = StageDone;
		Done = true;
	}

	// The picture over white, 0-1, three floats a pixel (read once: every later look is a plain array read)
	float[] _img;

	int Read( int budget )
	{
		if ( _img is null ) _img = new float[_w * _h * 3];
		var used = 0;
		while ( used < budget && _cursor < _h )
		{
			var row = _cursor * _w;
			for ( int x = 0; x < _w; x++ )
			{
				var i = (row + x) * 4;
				var a = _rgba[i + 3] * (1f / 255f);
				var white = 1f - a;
				var o = (row + x) * 3;
				_img[o] = _rgba[i] * (1f / 255f) * a + white;
				_img[o + 1] = _rgba[i + 1] * (1f / 255f) * a + white;
				_img[o + 2] = _rgba[i + 2] * (1f / 255f) * a + white;
			}
			used += _w / 2 + 1;
			_cursor++;
		}
		if ( _cursor >= _h ) Begin( _circleKnown ? StageSample : (_hinted ? StageRim : StageShrink) );
		return used;
	}

	float Pixel( int x, int y, int c ) => _img[(y * _w + x) * 3 + c];

	// Bilinear colour at picture point (x, y) into _sampleR/G/B; false outside the picture
	bool Sample( float x, float y )
	{
		if ( x < -0.5f || y < -0.5f || x > _w - 0.5f || y > _h - 0.5f ) return false;
		var x0 = (int)MathF.Floor( x );
		var y0 = (int)MathF.Floor( y );
		var fx = x - x0;
		var fy = y - y0;
		var xa = Math.Clamp( x0, 0, _w - 1 );
		var xb = Math.Clamp( x0 + 1, 0, _w - 1 );
		var ya = Math.Clamp( y0, 0, _h - 1 );
		var yb = Math.Clamp( y0 + 1, 0, _h - 1 );
		var p00 = (ya * _w + xa) * 3;
		var p10 = (ya * _w + xb) * 3;
		var p01 = (yb * _w + xa) * 3;
		var p11 = (yb * _w + xb) * 3;
		var w00 = (1f - fx) * (1f - fy);
		var w10 = fx * (1f - fy);
		var w01 = (1f - fx) * fy;
		var w11 = fx * fy;
		_sampleR = _img[p00] * w00 + _img[p10] * w10 + _img[p01] * w01 + _img[p11] * w11;
		_sampleG = _img[p00 + 1] * w00 + _img[p10 + 1] * w10 + _img[p01 + 1] * w01 + _img[p11 + 1] * w11;
		_sampleB = _img[p00 + 2] * w00 + _img[p10 + 2] * w10 + _img[p01 + 2] * w01 + _img[p11 + 2] * w11;
		return true;
	}

	// ---- Finding the iris -------------------------------------------------------------------------------------------

	int Shrink( int budget )
	{
		if ( _cursor == 0 && _dr is null )
		{
			_f = Math.Max( 1, (Math.Max( _w, _h ) + DetectSide - 1) / DetectSide );
			_dw = Math.Max( 1, _w / _f );
			_dh = Math.Max( 1, _h / _f );
			_dr = new float[_dw * _dh];
			_dg = new float[_dw * _dh];
			_db = new float[_dw * _dh];
		}
		var used = 0;
		while ( used < budget && _cursor < _dh )
		{
			var j = _cursor;
			for ( int i = 0; i < _dw; i++ )
			{
				var r = 0f;
				var g = 0f;
				var b = 0f;
				for ( int y = j * _f; y < (j + 1) * _f; y++ )
					for ( int x = i * _f; x < (i + 1) * _f; x++ )
					{
						r += Pixel( x, y, 0 );
						g += Pixel( x, y, 1 );
						b += Pixel( x, y, 2 );
					}
				var n = 1f / (_f * _f);
				_dr[j * _dw + i] = r * n;
				_dg[j * _dw + i] = g * n;
				_db[j * _dw + i] = b * n;
			}
			used += _dw * _f * _f / 2 + 1;
			_cursor++;
		}
		if ( _cursor >= _dh ) Begin( StageGradient );
		return used;
	}

	int Gradients( int budget )
	{
		if ( _gm is null )
		{
			_gx = new float[_dw * _dh];
			_gy = new float[_dw * _dh];
			_gm = new float[_dw * _dh];
			_gmax = 0f;
			_cursor = 1;
		}
		var used = 0;
		while ( used < budget && _cursor < _dh - 1 )
		{
			var j = _cursor;
			for ( int i = 1; i < _dw - 1; i++ )
			{
				var p = j * _dw + i;
				var best = 0f;
				var bx = 0f;
				var by = 0f;
				for ( int c = 0; c < 3; c++ )
				{
					var a = c == 0 ? _dr : (c == 1 ? _dg : _db);
					var gx = (a[p - _dw + 1] + 2f * a[p + 1] + a[p + _dw + 1] - a[p - _dw - 1] - 2f * a[p - 1] - a[p + _dw - 1]) * 0.25f;
					var gy = (a[p + _dw - 1] + 2f * a[p + _dw] + a[p + _dw + 1] - a[p - _dw - 1] - 2f * a[p - _dw] - a[p - _dw + 1]) * 0.25f;
					var m = gx * gx + gy * gy;
					if ( m > best )
					{
						best = m;
						bx = gx;
						by = gy;
					}
				}
				var mag = MathF.Sqrt( best );
				_gx[p] = bx;
				_gy[p] = by;
				_gm[p] = mag;
				if ( mag > _gmax ) _gmax = mag;
			}
			used += _dw * 3;
			_cursor++;
		}
		if ( _cursor >= _dh - 1 ) Begin( StageEdges );
		return used;
	}

	int Edges( int budget )
	{
		var threshold = MathF.Max( 0.08f, 0.2f * _gmax );
		var used = 0;
		if ( _cursor == 0 ) _cursor = 1;
		while ( used < budget && _cursor < _dh - 1 )
		{
			var j = _cursor;
			for ( int i = 1; i < _dw - 1; i++ )
			{
				var p = j * _dw + i;
				var m = _gm[p];
				if ( m < threshold ) continue;
				var ux = _gx[p] / m;
				var uy = _gy[p] / m;
				var ox = ux > 0.38f ? 1 : (ux < -0.38f ? -1 : 0);
				var oy = uy > 0.38f ? 1 : (uy < -0.38f ? -1 : 0);
				var o = oy * _dw + ox;
				if ( m >= _gm[p + o] && m > _gm[p - o] ) _edges.Add( p );
			}
			used += _dw;
			_cursor++;
		}
		if ( _cursor >= _dh - 1 )
		{
			if ( _edges.Count < 12 )
			{
				Fail( NotFound );
				return used;
			}
			_rmin = Math.Max( 3, (int)(0.05f * Math.Min( _dw, _dh )) );
			_rmax = Math.Max( _rmin + 2, (int)(0.6f * Math.Max( _dw, _dh )) );
			_acc = new float[_dw * _dh];
			Begin( StageVote );
		}
		return used;
	}

	// Each edge votes for centres along its gradient, both ways, at every radius
	int Vote( int budget )
	{
		var used = 0;
		var cost = (_rmax - _rmin) / 2 + 1;
		while ( used < budget && _cursor < _edges.Count )
		{
			var p = _edges[_cursor];
			var ex = p % _dw;
			var ey = p / _dw;
			var m = _gm[p];
			var ux = _gx[p] / m;
			var uy = _gy[p] / m;
			for ( int s = _rmin; s <= _rmax; s++ )
			{
				var ax = (int)(ex + ux * s + 0.5f);
				var ay = (int)(ey + uy * s + 0.5f);
				if ( ax >= 0 && ay >= 0 && ax < _dw && ay < _dh ) _acc[ay * _dw + ax] += 1f;
				var bx = (int)(ex - ux * s + 0.5f);
				var by = (int)(ey - uy * s + 0.5f);
				if ( bx >= 0 && by >= 0 && bx < _dw && by < _dh ) _acc[by * _dw + bx] += 1f;
			}
			used += cost;
			_cursor++;
		}
		if ( _cursor >= _edges.Count ) Begin( StageCentre );
		return used;
	}

	// Centre candidates: the best few vote peaks. Round each, a small search (two pixels apart, then one) for the centre
	// whose rim is best; the best of all wins
	List<float> _candX = new List<float>();
	List<float> _candY = new List<float>();
	float[] _support;
	byte[] _cover;
	int _probe;
	int _round;
	float _aroundX;
	float _aroundY;
	float _roundBest;
	float _roundX;
	float _roundY;
	float _bestScore;
	float _bestX;
	float _bestY;
	int _bestR;
	int _rimAt;

	int Centre()
	{
		if ( _support is null )
		{
			Peaks();
			_support = new float[_rmax + 2];
			_cover = new byte[(_rmax + 2) * AngleBins];
			_cursor = 0;
			_probe = 0;
			_round = 0;
			_bestScore = 0f;
			if ( _candX.Count > 0 ) StartRound( _candX[0], _candY[0], 0 );
			return _dw * _dh * 4;
		}
		if ( _cursor < _candX.Count )
		{
			var step = _round == 0 ? 2f : 1f;
			var x = _aroundX + (_probe % 3 - 1) * step;
			var y = _aroundY + (_probe / 3 - 1) * step;
			var score = RimAt( x, y );
			if ( score > _roundBest )
			{
				_roundBest = score;
				_roundX = x;
				_roundY = y;
			}
			if ( score > _bestScore )
			{
				_bestScore = score;
				_bestX = x;
				_bestY = y;
				_bestR = _rimAt;
			}
			_probe++;
			if ( _probe >= 9 )
			{
				if ( _round == 0 ) StartRound( _roundX, _roundY, 1 );
				else
				{
					_cursor++;
					if ( _cursor < _candX.Count ) StartRound( _candX[_cursor], _candY[_cursor], 0 );
				}
			}
			return _edges.Count * 3 + 2000;
		}
		if ( _bestScore < 0.1f )
		{
			Fail( NotFound );
			return 1;
		}
		CircleX = (_bestX + 0.5f) * _f - 0.5f;
		CircleY = (_bestY + 0.5f) * _f - 0.5f;
		CircleRadius = _bestR * _f;
		Found = true;
		Begin( StageRim );
		return 1;
	}

	void StartRound( float x, float y, int round )
	{
		_aroundX = x;
		_aroundY = y;
		_round = round;
		_probe = 0;
		_roundBest = -1f;
		_roundX = x;
		_roundY = y;
	}

	// The five best vote peaks (blurred), each a weighted middle, the votes round it cleared before the next
	void Peaks()
	{
		Surround();
		var blurred = new float[_dw * _dh];
		for ( int j = 1; j < _dh - 1; j++ )
			for ( int i = 1; i < _dw - 1; i++ )
			{
				var p = j * _dw + i;
				blurred[p] = _acc[p - _dw - 1] + _acc[p - _dw] + _acc[p - _dw + 1] + _acc[p - 1] + _acc[p] + _acc[p + 1] + _acc[p + _dw - 1] + _acc[p + _dw] + _acc[p + _dw + 1];
			}
		var work = new float[_dw * _dh];
		for ( int i = 0; i < work.Length; i++ ) work[i] = blurred[i];
		var first = 0f;
		for ( int candidate = 0; candidate < 5; candidate++ )
		{
			var top = -1;
			var topValue = 0f;
			for ( int i = 0; i < work.Length; i++ )
				if ( work[i] > topValue )
				{
					topValue = work[i];
					top = i;
				}
			if ( top < 0 ) break;
			// Peaks far below the best aren't worth a search
			if ( candidate == 0 ) first = topValue;
			else if ( topValue < 0.3f * first ) break;
			var tx = top % _dw;
			var ty = top / _dw;
			var sx = 0f;
			var sy = 0f;
			var sw = 0f;
			for ( int dy = -2; dy <= 2; dy++ )
				for ( int dx = -2; dx <= 2; dx++ )
				{
					var x = tx + dx;
					var y = ty + dy;
					if ( x < 0 || y < 0 || x >= _dw || y >= _dh ) continue;
					var v = blurred[y * _dw + x] - 0.5f * topValue;
					if ( v <= 0f ) continue;
					sx += x * v;
					sy += y * v;
					sw += v;
				}
			_candX.Add( sw > 0f ? sx / sw : tx );
			_candY.Add( sw > 0f ? sy / sw : ty );
			var gap = Math.Max( 3, _rmin );
			for ( int y = Math.Max( 0, ty - gap ); y <= Math.Min( _dh - 1, ty + gap ); y++ )
				for ( int x = Math.Max( 0, tx - gap ); x <= Math.Min( _dw - 1, tx + gap ); x++ )
					work[y * _dw + x] = 0f;
		}
	}

	// The rim round centre (cx, cy) in detection pixels, into _rimAt, and how good it is (0 none): the outermost circle
	// the edges go well round whose inside isn't the picture's surroundings (a lid line arcs round the iris further out,
	// with the white inside it) and whose colour changes across it all round (a thin ring drawn inside the iris has the
	// same colour either side); else, at half the worth, the outermost strong one
	float RimAt( float cx, float cy )
	{
		_rimAt = 0;
		for ( int i = 0; i < _cover.Length; i++ ) _cover[i] = 0;
		foreach ( var p in _edges )
		{
			var dx = p % _dw - cx;
			var dy = p / _dw - cy;
			var d = MathF.Sqrt( dx * dx + dy * dy );
			if ( d < _rmin || d > _rmax ) continue;
			var radial = MathF.Abs( _gx[p] * dx + _gy[p] * dy ) / (_gm[p] * d);
			if ( radial < 0.9f ) continue;
			var a = (int)((MathF.Atan2( dy, dx ) / (2f * MathF.PI) + 1f) * AngleBins) % AngleBins;
			_cover[(int)(d + 0.5f) * AngleBins + a] = 1;
		}
		var most = 0f;
		for ( int r = _rmin; r <= _rmax; r++ )
		{
			var n = 0;
			for ( int a = 0; a < AngleBins; a++ )
				if ( _cover[(r - 1) * AngleBins + a] != 0 || _cover[r * AngleBins + a] != 0 || _cover[(r + 1) * AngleBins + a] != 0 ) n++;
			_support[r] = n / (float)AngleBins;
			if ( _support[r] > most ) most = _support[r];
		}
		if ( most < 0.3f ) return 0f;
		var floor = MathF.Max( 0.22f, 0.3f * most );
		var strong = 0;
		for ( int r = _rmax; r >= _rmin; r-- )
		{
			if ( _support[r] < floor || _support[r] < _support[r - 1] || _support[r] < _support[r + 1] ) continue;
			if ( strong == 0 && _support[r] >= 0.5f * most ) strong = r;
			var contrast = Contrast( cx, cy, r );
			if ( Surroundings( cx, cy, r ) <= 0.3f && contrast >= 0.55f )
			{
				_rimAt = r;
				return _support[r] * contrast;
			}
		}
		_rimAt = strong;
		return strong > 0 ? 0.5f * _support[strong] * Contrast( cx, cy, strong ) : 0f;
	}

	// The picture's surroundings: the commonest colour along its edges (the white, the skin), when one is common
	bool _surrounded;
	float _surroundR;
	float _surroundG;
	float _surroundB;

	void Surround()
	{
		var counts = new int[216];
		var sums = new float[216 * 3];
		var total = 0;
		for ( int p = 0; p < _dw * _dh; p++ )
		{
			var i = p % _dw;
			var j = p / _dw;
			if ( i > 1 && j > 1 && i < _dw - 2 && j < _dh - 2 ) continue;
			var k = Level( _dr[p] ) * 36 + Level( _dg[p] ) * 6 + Level( _db[p] );
			counts[k]++;
			sums[k * 3] += _dr[p];
			sums[k * 3 + 1] += _dg[p];
			sums[k * 3 + 2] += _db[p];
			total++;
		}
		var top = 0;
		for ( int k = 1; k < 216; k++ ) if ( counts[k] > counts[top] ) top = k;
		_surrounded = counts[top] >= 0.3f * total;
		if ( !_surrounded ) return;
		_surroundR = sums[top * 3] / counts[top];
		_surroundG = sums[top * 3 + 1] / counts[top];
		_surroundB = sums[top * 3 + 2] / counts[top];
	}

	// How much of the band just inside a circle (detection pixels) is the surroundings' colour, 0-1 (seen points only)
	float Surroundings( float cx, float cy, int r )
	{
		if ( !_surrounded ) return 0f;
		var seen = 0;
		var like = 0;
		for ( int ring = 0; ring < 2; ring++ )
		{
			var rho = r * (0.86f + 0.06f * ring);
			for ( int a = 0; a < AngleBins; a++ )
			{
				var t = a * 2f * MathF.PI / AngleBins;
				var x = (int)(cx + MathF.Cos( t ) * rho + 0.5f);
				var y = (int)(cy + MathF.Sin( t ) * rho + 0.5f);
				if ( x < 0 || y < 0 || x >= _dw || y >= _dh ) continue;
				var p = y * _dw + x;
				seen++;
				if ( Distance( _dr[p], _dg[p], _db[p], _surroundR, _surroundG, _surroundB ) < 0.15f ) like++;
			}
		}
		return seen > 0 ? like / (float)seen : 1f;
	}

	// How much of the way round a circle (detection pixels) the colour changes across it: just inside against just
	// outside, 0-1 of the seen directions. A rim changes all round but under the lids; a circle through the white doesn't
	float Contrast( float cx, float cy, int r )
	{
		var seen = 0;
		var changed = 0;
		for ( int a = 0; a < AngleBins; a++ )
		{
			var t = a * 2f * MathF.PI / AngleBins;
			var ix = (int)(cx + MathF.Cos( t ) * r * 0.88f + 0.5f);
			var iy = (int)(cy + MathF.Sin( t ) * r * 0.88f + 0.5f);
			var ox = (int)(cx + MathF.Cos( t ) * r * 1.12f + 0.5f);
			var oy = (int)(cy + MathF.Sin( t ) * r * 1.12f + 0.5f);
			if ( ix < 0 || iy < 0 || ix >= _dw || iy >= _dh || ox < 0 || oy < 0 || ox >= _dw || oy >= _dh ) continue;
			var p = iy * _dw + ix;
			var q = oy * _dw + ox;
			seen++;
			if ( Distance( _dr[p], _dg[p], _db[p], _dr[q], _dg[q], _db[q] ) > 0.2f ) changed++;
		}
		return seen >= 8 ? changed / (float)seen : 1f;
	}

	// Strong edges across the rim, at full size, near the circle found so far
	int Rim( int budget )
	{
		var r0 = CircleRadius;
		var inner = r0 * (_hinted ? 0.8f : 0.85f);
		var outer = r0 * (_hinted ? 1.2f : 1.15f);
		var top = Math.Max( 1, (int)(CircleY - outer) );
		var bottom = Math.Min( _h - 2, (int)(CircleY + outer) + 1 );
		var left = Math.Max( 1, (int)(CircleX - outer) );
		var right = Math.Min( _w - 2, (int)(CircleX + outer) + 1 );
		if ( _cursor == 0 )
		{
			_cursor = top;
			_px.Clear();
			_py.Clear();
			_pm.Clear();
			_pmax = 0f;
		}
		var used = 0;
		while ( used < budget && _cursor <= bottom )
		{
			var y = _cursor;
			var dy = y - CircleY;
			for ( int x = left; x <= right; x++ )
			{
				var dx = x - CircleX;
				var d = MathF.Sqrt( dx * dx + dy * dy );
				if ( d < inner || d > outer || d < 1f ) continue;
				var best = 0f;
				var bx = 0f;
				var by = 0f;
				for ( int c = 0; c < 3; c++ )
				{
					var gx = (Pixel( x + 1, y - 1, c ) + 2f * Pixel( x + 1, y, c ) + Pixel( x + 1, y + 1, c ) - Pixel( x - 1, y - 1, c ) - 2f * Pixel( x - 1, y, c ) - Pixel( x - 1, y + 1, c )) * 0.25f;
					var gy = (Pixel( x - 1, y + 1, c ) + 2f * Pixel( x, y + 1, c ) + Pixel( x + 1, y + 1, c ) - Pixel( x - 1, y - 1, c ) - 2f * Pixel( x, y - 1, c ) - Pixel( x + 1, y - 1, c )) * 0.25f;
					var m = gx * gx + gy * gy;
					if ( m > best )
					{
						best = m;
						bx = gx;
						by = gy;
					}
				}
				var mag = MathF.Sqrt( best );
				if ( mag < 0.05f ) continue;
				if ( MathF.Abs( bx * dx + by * dy ) / (mag * d) < 0.85f ) continue;
				_px.Add( x );
				_py.Add( y );
				_pm.Add( mag );
				if ( mag > _pmax ) _pmax = mag;
			}
			used += (right - left + 1) * 2;
			_cursor++;
		}
		if ( _cursor > bottom ) Begin( StageFit );
		return used;
	}

	// Per direction, the outermost strong edge; a circle through them (least squares, outliers dropped)
	int Fit()
	{
		var strong = 0.3f * _pmax;
		var far = new float[RimBins];
		for ( int i = 0; i < RimBins; i++ ) far[i] = -1f;
		var count = _px.Count;
		var bin = new int[count];
		var dist = new float[count];
		for ( int i = 0; i < count; i++ )
		{
			var dx = _px[i] - CircleX;
			var dy = _py[i] - CircleY;
			dist[i] = MathF.Sqrt( dx * dx + dy * dy );
			bin[i] = (int)((MathF.Atan2( dy, dx ) / (2f * MathF.PI) + 1f) * RimBins) % RimBins;
			if ( _pm[i] >= strong && dist[i] > far[bin[i]] ) far[bin[i]] = dist[i];
		}
		var bx = new float[RimBins];
		var by = new float[RimBins];
		var bw = new float[RimBins];
		for ( int i = 0; i < count; i++ )
		{
			var k = bin[i];
			if ( _pm[i] < strong || dist[i] < far[k] - 1.5f ) continue;
			bx[k] += _px[i] * _pm[i];
			by[k] += _py[i] * _pm[i];
			bw[k] += _pm[i];
		}
		var xs = new List<float>();
		var ys = new List<float>();
		for ( int k = 0; k < RimBins; k++ )
			if ( bw[k] > 0f )
			{
				xs.Add( bx[k] / bw[k] );
				ys.Add( by[k] / bw[k] );
			}
		var keep = new bool[xs.Count];
		// First only the points near the circle found so far, so lines over the rim don't pull the first fit
		for ( int i = 0; i < keep.Length; i++ )
		{
			var dx = xs[i] - CircleX;
			var dy = ys[i] - CircleY;
			keep[i] = MathF.Abs( MathF.Sqrt( dx * dx + dy * dy ) - CircleRadius ) <= (_hinted ? 0.2f : 0.1f) * CircleRadius + 1f;
		}
		var cx = CircleX;
		var cy = CircleY;
		var cr = CircleRadius;
		var fitted = false;
		for ( int round = 0; round < 4; round++ )
		{
			var kept = 0;
			for ( int i = 0; i < keep.Length; i++ ) if ( keep[i] ) kept++;
			if ( kept < RimBins / 4 ) break;
			if ( !Kasa( xs, ys, keep, cx, cy, cr ) ) break;
			cx = _fitX;
			cy = _fitY;
			cr = _fitR;
			fitted = true;
			// Drop the points far off it (lids, lines over the rim)
			var residual = new float[keep.Length];
			var sorted = new List<float>();
			for ( int i = 0; i < keep.Length; i++ )
			{
				var dx = xs[i] - cx;
				var dy = ys[i] - cy;
				residual[i] = MathF.Abs( MathF.Sqrt( dx * dx + dy * dy ) - cr );
				if ( keep[i] ) sorted.Add( residual[i] );
			}
			sorted.Sort();
			var limit = MathF.Max( 1f, 3f * sorted[sorted.Count / 2] );
			for ( int i = 0; i < keep.Length; i++ ) keep[i] = residual[i] <= limit;
		}
		var moved = 0f;
		if ( fitted && cr > 4f && MathF.Abs( cr - CircleRadius ) < 0.2f * CircleRadius )
		{
			moved = MathF.Sqrt( (cx - CircleX) * (cx - CircleX) + (cy - CircleY) * (cy - CircleY) ) + MathF.Abs( cr - CircleRadius );
			CircleX = cx;
			CircleY = cy;
			CircleRadius = cr;
		}
		else if ( !_hinted && !fitted && CircleRadius < 8f )
		{
			Fail( "The iris is too small in the picture: crop closer to it" );
			return count;
		}
		// Once more round the fitted circle when it moved: the band of edges read is then centred on the rim
		if ( moved > 1f && _refits < 2 )
		{
			_refits++;
			Begin( StageRim );
			return count * 3 + 1000;
		}
		if ( StopAfterCircle )
		{
			_stage = StageDone;
			Done = true;
			return count;
		}
		Begin( StageSample );
		return count * 3 + 1000;
	}

	int _refits;
	float _fitX;
	float _fitY;
	float _fitR;

	// Algebraic least-squares circle (Kasa) through the kept points, round a start circle for scale
	bool Kasa( List<float> xs, List<float> ys, bool[] keep, float ox, float oy, float scale )
	{
		double suu = 0;
		double suv = 0;
		double svv = 0;
		double su = 0;
		double sv = 0;
		double n = 0;
		double suz = 0;
		double svz = 0;
		double sz = 0;
		for ( int i = 0; i < keep.Length; i++ )
		{
			if ( !keep[i] ) continue;
			double u = (xs[i] - ox) / scale;
			double v = (ys[i] - oy) / scale;
			double z = u * u + v * v;
			suu += u * u;
			suv += u * v;
			svv += v * v;
			su += u;
			sv += v;
			n += 1;
			suz += u * z;
			svz += v * z;
			sz += z;
		}
		// [suu suv su; suv svv sv; su sv n] [D E F] = -[suz svz sz]
		double det = suu * (svv * n - sv * sv) - suv * (suv * n - sv * su) + su * (suv * sv - svv * su);
		if ( Math.Abs( det ) < 1e-12 ) return false;
		double bu = -suz;
		double bv = -svz;
		double bz = -sz;
		double d = (bu * (svv * n - sv * sv) - suv * (bv * n - sv * bz) + su * (bv * sv - svv * bz)) / det;
		double e = (suu * (bv * n - sv * bz) - bu * (suv * n - sv * su) + su * (suv * bz - bv * su)) / det;
		double f = (suu * (svv * bz - bv * sv) - suv * (suv * bz - bv * su) + bu * (suv * sv - svv * su)) / det;
		double cu = -d / 2;
		double cv = -e / 2;
		double rr = cu * cu + cv * cv - f;
		if ( rr <= 0 ) return false;
		_fitX = ox + (float)(cu * scale);
		_fitY = oy + (float)(cv * scale);
		_fitR = (float)(Math.Sqrt( rr ) * scale);
		return true;
	}

	// ---- Reading the iris -------------------------------------------------------------------------------------------

	static float CellX( int i ) => -1f + (i + 0.5f) * 2f / Grid;
	static float CellY( int j ) => 1f - (j + 0.5f) * 2f / Grid;

	int SampleGrid( int budget )
	{
		var n = Grid * Grid;
		if ( _r is null )
		{
			_r = new float[n];
			_g = new float[n];
			_b = new float[n];
			_known = new byte[n];
			_label = new int[n];
			_rho = new float[n];
			for ( int p = 0; p < n; p++ )
			{
				var x = CellX( p % Grid );
				var y = CellY( p / Grid );
				_rho[p] = MathF.Sqrt( x * x + y * y );
			}
		}
		var ss = Math.Clamp( (int)MathF.Ceiling( CircleRadius / (Grid * 0.5f) ), 1, 4 );
		var used = 0;
		while ( used < budget && _cursor < Grid )
		{
			var j = _cursor;
			for ( int i = 0; i < Grid; i++ )
			{
				var p = j * Grid + i;
				var r = 0f;
				var g = 0f;
				var b = 0f;
				var ok = true;
				for ( int sj = 0; sj < ss && ok; sj++ )
					for ( int si = 0; si < ss && ok; si++ )
					{
						var x = -1f + (i + (si + 0.5f) / ss) * 2f / Grid;
						var y = 1f - (j + (sj + 0.5f) / ss) * 2f / Grid;
						// Centred on the drawing's own centre (its pupil), the rim kept where it is
						var rho = MathF.Sqrt( x * x + y * y );
						if ( rho < 1f )
						{
							x += _offX * (1f - rho);
							y += _offY * (1f - rho);
						}
						if ( !Sample( CircleX + x * CircleRadius, CircleY - y * CircleRadius ) )
						{
							ok = false;
							break;
						}
						r += _sampleR;
						g += _sampleG;
						b += _sampleB;
					}
				var w = 1f / (ss * ss);
				_r[p] = r * w;
				_g[p] = g * w;
				_b[p] = b * w;
				_known[p] = ok ? (byte)1 : (byte)0;
			}
			used += Grid * ss * ss;
			_cursor++;
		}
		if ( _cursor >= Grid ) Begin( StageLids );
		return used;
	}

	// The white and skin over the iris (lids): the colour just outside the rim, where it reaches in from the rim. A call
	// finds it, then each call grows it a pixel (its soft edge, then the lid's dark line along it), then it is left out
	byte[] _lid;

	int Lids()
	{
		var n = Grid * Grid;
		if ( _pass == 0 )
		{
			_pass = !_circleKnown && FindLids() ? 1 : 10;
			return n * 3;
		}
		if ( _pass <= 8 )
		{
			var next = new byte[n];
			for ( int p = 0; p < n; p++ )
			{
				if ( _lid[p] != 0 )
				{
					next[p] = 1;
					continue;
				}
				var i = p % Grid;
				var j = p / Grid;
				if ( _pass > 2 && _r[p] + _g[p] + _b[p] > 0.9f ) continue;
				if ( (i > 0 && _lid[p - 1] != 0) || (i < Grid - 1 && _lid[p + 1] != 0) || (j > 0 && _lid[p - Grid] != 0) || (j < Grid - 1 && _lid[p + Grid] != 0) ) next[p] = 1;
			}
			_lid = next;
			_pass++;
			return n;
		}
		if ( _pass == 9 )
			for ( int p = 0; p < n; p++ ) if ( _lid[p] != 0 ) _known[p] = 0;
		_lid = null;
		Begin( StageColours );
		return n;
	}

	// The lids as _lid; false when there are none (no surroundings, or the white found is the iris's own colour)
	bool FindLids()
	{
		var n = Grid * Grid;
		// The colour round the iris: the commonest of a coarse histogram of three rings outside it
		var counts = new int[216];
		var sums = new float[216 * 3];
		var total = 0;
		for ( int ring = 0; ring < 3; ring++ )
		{
			var rho = 1.1f + 0.08f * ring;
			for ( int a = 0; a < 120; a++ )
			{
				var t = a * 2f * MathF.PI / 120f;
				if ( !Sample( CircleX + MathF.Cos( t ) * rho * CircleRadius, CircleY - MathF.Sin( t ) * rho * CircleRadius ) ) continue;
				var k = Level( _sampleR ) * 36 + Level( _sampleG ) * 6 + Level( _sampleB );
				counts[k]++;
				sums[k * 3] += _sampleR;
				sums[k * 3 + 1] += _sampleG;
				sums[k * 3 + 2] += _sampleB;
				total++;
			}
		}
		_discPixels = 0;
		for ( int p = 0; p < n; p++ )
			if ( _rho[p] <= 1f ) _discPixels++;
		if ( total < 30 ) return false;
		var top = 0;
		for ( int k = 1; k < 216; k++ ) if ( counts[k] > counts[top] ) top = k;
		var or = sums[top * 3] / counts[top];
		var og = sums[top * 3 + 1] / counts[top];
		var ob = sums[top * 3 + 2] / counts[top];

		// Flood in from the rim through pixels of that colour
		var lid = new byte[n];
		var stack = new int[n];
		var size = 0;
		for ( int p = 0; p < n; p++ )
			if ( _rho[p] >= 0.93f && Lidlike( p, or, og, ob ) )
			{
				lid[p] = 1;
				stack[size++] = p;
			}
		var lidCount = size;
		while ( size > 0 )
		{
			var p = stack[--size];
			var i = p % Grid;
			var j = p / Grid;
			for ( int s = 0; s < 4; s++ )
			{
				var x = i + (s == 0 ? 1 : (s == 1 ? -1 : 0));
				var y = j + (s == 2 ? 1 : (s == 3 ? -1 : 0));
				if ( x < 0 || y < 0 || x >= Grid || y >= Grid ) continue;
				var q = y * Grid + x;
				if ( lid[q] != 0 || !Lidlike( q, or, og, ob ) ) continue;
				lid[q] = 1;
				lidCount++;
				stack[size++] = q;
			}
		}
		// Where it reaches well in (a lid); a thin ring of white all round is a rim a little too big, not lids
		var reached = new bool[AngleBins];
		for ( int p = 0; p < n; p++ )
			if ( lid[p] != 0 && _rho[p] >= 0.8f && _rho[p] <= 0.9f ) reached[AngleOf( p ) * AngleBins / 360 % AngleBins] = true;
		var around = 0;
		for ( int a = 0; a < AngleBins; a++ ) if ( reached[a] ) around++;
		// A band all round the rim, or most of the disc, is the iris's own colour, not a lid
		if ( lidCount == 0 || lidCount >= 0.4f * _discPixels || around >= 0.8f * AngleBins ) return false;
		_lid = lid;
		return true;
	}

	bool Lidlike( int p, float r, float g, float b )
	{
		return _known[p] != 0 && _rho[p] <= 1f && Distance( _r[p], _g[p], _b[p], r, g, b ) < 0.14f;
	}

	static int Level( float v ) => Math.Clamp( (int)(v * 6f), 0, 5 );

	static float Distance( float r1, float g1, float b1, float r2, float g2, float b2 )
	{
		var dr = r1 - r2;
		var dg = g1 - g2;
		var db = b1 - b2;
		return MathF.Sqrt( dr * dr + dg * dg + db * db );
	}

	float Rho( int p ) => _rho[p];

	// Each cell's distance from the centre, iris radii
	float[] _rho;

	// Degrees 0-360, counter-clockwise from +x (y up)
	static int AngleOf( int p )
	{
		var a = MathF.Atan2( CellY( p / Grid ), CellX( p % Grid ) ) * 180f / MathF.PI;
		if ( a < 0f ) a += 360f;
		return Math.Clamp( (int)a, 0, 359 );
	}

	// k-means from a fixed start: the commonest flat colour, then the commonest far from those so far
	int KMeans( int budget )
	{
		var n = Grid * Grid;
		if ( _pass == 0 )
		{
			_samples.Clear();
			for ( int j = 1; j < Grid - 1; j += 2 )
				for ( int i = 1; i < Grid - 1; i += 2 )
				{
					var p = j * Grid + i;
					if ( _known[p] == 0 || Rho( p ) > 0.97f ) continue;
					if ( !Flat( p, p - 1 ) || !Flat( p, p + 1 ) || !Flat( p, p - Grid ) || !Flat( p, p + Grid ) ) continue;
					_samples.Add( p );
				}
			if ( _samples.Count < 50 )
			{
				_samples.Clear();
				for ( int p = 0; p < n; p += 2 )
					if ( _known[p] != 0 && Rho( p ) <= 0.97f ) _samples.Add( p );
			}
			if ( _samples.Count < 20 )
			{
				Fail( "The iris is hidden in the picture: pick one where it shows" );
				return 1;
			}
			Seed();
			_pass = 1;
			_cursor = 0;
			ClearSums();
			return Grid * Grid;
		}
		// Lloyd passes over the samples
		var used = 0;
		while ( used < budget && _cursor < _samples.Count )
		{
			var p = _samples[_cursor];
			var k = Nearest( _r[p], _g[p], _b[p] );
			_sumR[k] += _r[p];
			_sumG[k] += _g[p];
			_sumB[k] += _b[p];
			_count[k]++;
			used += _k;
			_cursor++;
		}
		if ( _cursor < _samples.Count ) return used;
		for ( int k = 0; k < _k; k++ )
			if ( _count[k] > 0 )
			{
				_cr[k] = _sumR[k] / _count[k];
				_cg[k] = _sumG[k] / _count[k];
				_cb[k] = _sumB[k] / _count[k];
			}
		_pass++;
		_cursor = 0;
		if ( _pass <= 12 )
		{
			ClearSums();
			return used + 1;
		}
		Merge();
		Begin( StageClasses );
		return used + 1;
	}

	bool Flat( int p, int q )
	{
		return MathF.Abs( _r[p] - _r[q] ) < 0.06f && MathF.Abs( _g[p] - _g[q] ) < 0.06f && MathF.Abs( _b[p] - _b[q] ) < 0.06f && _known[q] != 0;
	}

	void ClearSums()
	{
		for ( int k = 0; k < MostColours; k++ )
		{
			_sumR[k] = 0f;
			_sumG[k] = 0f;
			_sumB[k] = 0f;
			_count[k] = 0;
		}
	}

	void Seed()
	{
		var bins = 512;
		var counts = new int[bins];
		var sums = new float[bins * 3];
		foreach ( var p in _samples )
		{
			var k = Math.Clamp( (int)(_r[p] * 8f), 0, 7 ) * 64 + Math.Clamp( (int)(_g[p] * 8f), 0, 7 ) * 8 + Math.Clamp( (int)(_b[p] * 8f), 0, 7 );
			counts[k]++;
			sums[k * 3] += _r[p];
			sums[k * 3 + 1] += _g[p];
			sums[k * 3 + 2] += _b[p];
		}
		var least = Math.Max( 3, (int)(0.002f * _samples.Count) );
		_k = 0;
		while ( _k < MostColours )
		{
			var best = -1;
			var bestScore = 0f;
			for ( int b = 0; b < bins; b++ )
			{
				if ( counts[b] < least ) continue;
				var r = sums[b * 3] / counts[b];
				var g = sums[b * 3 + 1] / counts[b];
				var bl = sums[b * 3 + 2] / counts[b];
				var near = 10f;
				for ( int k = 0; k < _k; k++ ) near = MathF.Min( near, Distance( r, g, bl, _cr[k], _cg[k], _cb[k] ) );
				if ( _k > 0 && near < 0.12f ) continue;
				var score = _k == 0 ? counts[b] : counts[b] * near * near;
				if ( score > bestScore )
				{
					bestScore = score;
					best = b;
				}
			}
			if ( best < 0 ) break;
			_cr[_k] = sums[best * 3] / counts[best];
			_cg[_k] = sums[best * 3 + 1] / counts[best];
			_cb[_k] = sums[best * 3 + 2] / counts[best];
			_k++;
		}
		if ( _k == 0 )
		{
			var p = _samples[0];
			_cr[0] = _r[p];
			_cg[0] = _g[p];
			_cb[0] = _b[p];
			_k = 1;
		}
	}

	int Nearest( float r, float g, float b )
	{
		var best = 0;
		var bestD = 1e9f;
		for ( int k = 0; k < _k; k++ )
		{
			var dr = r - _cr[k];
			var dg = g - _cg[k];
			var db = b - _cb[k];
			var d = dr * dr + dg * dg + db * db;
			if ( d < bestD )
			{
				bestD = d;
				best = k;
			}
		}
		return best;
	}

	// Colours closer than a shade become one; colours with almost no pixels go
	void Merge()
	{
		while ( _k > 1 )
		{
			var a = -1;
			var b = -1;
			var closest = 0.09f;
			for ( int i = 0; i < _k; i++ )
				for ( int j = i + 1; j < _k; j++ )
				{
					var d = Apart( i, j );
					if ( d < closest )
					{
						closest = d;
						a = i;
						b = j;
					}
				}
			if ( a < 0 ) break;
			var wa = Math.Max( _count[a], 1 );
			var wb = Math.Max( _count[b], 1 );
			_cr[a] = (_cr[a] * wa + _cr[b] * wb) / (wa + wb);
			_cg[a] = (_cg[a] * wa + _cg[b] * wb) / (wa + wb);
			_cb[a] = (_cb[a] * wa + _cb[b] * wb) / (wa + wb);
			_count[a] = wa + wb;
			RemoveColour( b );
		}
		var least = Math.Max( 4, (int)(0.0025f * _samples.Count) );
		for ( int k = _k - 1; k >= 0 && _k > 1; k-- )
			if ( _count[k] < least ) RemoveColour( k );
	}

	// How far apart two colours are for merging: shades of one hue (within 25 degrees, the darker at least 0.6 of the
	// lighter's brightness, neither black nor grey) count as close, so shading, tints and pencil texture stay one colour
	// while black on red, dark lines on a light iris of the same hue, or a white spot don't
	float Apart( int i, int j )
	{
		var d = Distance( _cr[i], _cg[i], _cb[i], _cr[j], _cg[j], _cb[j] );
		if ( d < 0.09f ) return d;
		var vi = MathF.Max( _cr[i], MathF.Max( _cg[i], _cb[i] ) );
		var vj = MathF.Max( _cr[j], MathF.Max( _cg[j], _cb[j] ) );
		if ( vi < 0.25f || vj < 0.25f ) return d;
		var si = 1f - MathF.Min( _cr[i], MathF.Min( _cg[i], _cb[i] ) ) / vi;
		var sj = 1f - MathF.Min( _cr[j], MathF.Min( _cg[j], _cb[j] ) ) / vj;
		if ( si < 0.15f || sj < 0.15f ) return d;
		if ( MathF.Min( vi, vj ) / MathF.Max( vi, vj ) < 0.6f ) return d;
		var turn = MathF.Abs( Hue( _cr[i], _cg[i], _cb[i] ) - Hue( _cr[j], _cg[j], _cb[j] ) );
		if ( turn > 180f ) turn = 360f - turn;
		return turn < 25f ? 0.085f : d;
	}

	static float Hue( float r, float g, float b )
	{
		var max = MathF.Max( r, MathF.Max( g, b ) );
		var min = MathF.Min( r, MathF.Min( g, b ) );
		var c = max - min;
		if ( c <= 1e-5f ) return 0f;
		float h;
		if ( max == r ) h = (g - b) / c;
		else if ( max == g ) h = (b - r) / c + 2f;
		else h = (r - g) / c + 4f;
		h *= 60f;
		return h < 0f ? h + 360f : h;
	}

	void RemoveColour( int k )
	{
		for ( int i = k; i < _k - 1; i++ )
		{
			_cr[i] = _cr[i + 1];
			_cg[i] = _cg[i + 1];
			_cb[i] = _cb[i + 1];
			_count[i] = _count[i + 1];
		}
		_k--;
	}

	// Every pixel to its nearest colour, then specks (a pixel unlike most of its neighbours) to theirs
	int Classes( int budget )
	{
		var n = Grid * Grid;
		var reach = 1f + 3f / Grid;
		var used = 0;
		if ( _pass == 0 )
		{
			while ( used < budget && _cursor < n )
			{
				var p = _cursor;
				_label[p] = _known[p] != 0 && Rho( p ) <= reach ? Nearest( _r[p], _g[p], _b[p] ) : -1;
				used += _k;
				_cursor++;
			}
			if ( _cursor < n ) return used;
			_pass = 1;
			_cursor = 0;
			_cleaned = new int[n];
			return used;
		}
		if ( _pass == 1 )
		{
			var votes = new int[MostColours];
			while ( used < budget && _cursor < Grid )
			{
				var j = _cursor;
				for ( int i = 0; i < Grid; i++ )
				{
					var p = j * Grid + i;
					_cleaned[p] = _label[p];
					if ( _label[p] < 0 || i == 0 || j == 0 || i == Grid - 1 || j == Grid - 1 ) continue;
					for ( int k = 0; k < _k; k++ ) votes[k] = 0;
					for ( int dy = -1; dy <= 1; dy++ )
						for ( int dx = -1; dx <= 1; dx++ )
						{
							if ( dx == 0 && dy == 0 ) continue;
							var l = _label[p + dy * Grid + dx];
							if ( l >= 0 ) votes[l]++;
						}
					for ( int k = 0; k < _k; k++ )
						if ( k != _label[p] && votes[k] >= 6 ) _cleaned[p] = k;
				}
				used += Grid * 2;
				_cursor++;
			}
			if ( _cursor < Grid ) return used;
			var swap = _label;
			_label = _cleaned;
			_cleaned = swap;
			_pass = 2;
			return used;
		}
		// A hand drawing's pupil often sits off the rim's centre: read it again centred on the pupil, once. A call finds
		// the centre blob and its size, then a call each for four rounds of its middle, then the decision
		if ( !_recentred && _pass == 2 )
		{
			_pass = PupilBlob() ? 3 : 8;
			return n * 3;
		}
		if ( !_recentred && _pass >= 3 && _pass <= 6 )
		{
			_pass = CentreRound() ? _pass + 1 : 8;
			return n;
		}
		if ( !_recentred && _pass == 7 )
		{
			var length = MathF.Sqrt( _blobX * _blobX + _blobY * _blobY );
			if ( length >= 1f / Grid && length <= 0.2f )
			{
				_offX = _blobX;
				_offY = _blobY;
				_recentred = true;
				Begin( StageSample );
				return 1;
			}
		}
		Begin( StageStructure );
		return 1;
	}

	int[] _cleaned;

	bool _recentred;
	float _offX;
	float _offY;
	int _blobClass;
	float _blobSize;
	float _blobX;
	float _blobY;

	// The colour at the centre, and how far out it holds most of each ring (a round centre blob: the pupil)
	bool PupilBlob()
	{
		var n = Grid * Grid;
		var votes = new int[MostColours];
		var inBin = new int[Bins * MostColours];
		var knownBin = new int[Bins];
		for ( int p = 0; p < n; p++ )
		{
			var l = _label[p];
			if ( l < 0 ) continue;
			var rho = _rho[p];
			if ( rho > 0.6f ) continue;
			if ( rho < 0.06f ) votes[l]++;
			var b = BinOf( rho );
			knownBin[b]++;
			inBin[b * MostColours + l]++;
		}
		var c = 0;
		for ( int k = 1; k < _k; k++ ) if ( votes[k] > votes[c] ) c = k;
		if ( votes[c] == 0 ) return false;
		var size = 0f;
		for ( int b = 0; b < Bins && b * 1f / Bins < 0.6f; b++ )
		{
			if ( knownBin[b] == 0 ) continue;
			if ( inBin[b * MostColours + c] < 0.5f * knownBin[b] ) break;
			size = (b + 1f) / Bins;
		}
		if ( size < 0.04f || size > 0.5f ) return false;
		_blobClass = c;
		_blobSize = size;
		_blobX = 0f;
		_blobY = 0f;
		return true;
	}

	// One round: the blob's pixels near its middle so far, their mean the new middle (only the box round it is read)
	bool CentreRound()
	{
		var reach = 1.25f * _blobSize;
		var left = Math.Max( 0, (int)((_blobX - reach + 1f) * Grid * 0.5f) - 1 );
		var right = Math.Min( Grid - 1, (int)((_blobX + reach + 1f) * Grid * 0.5f) + 1 );
		var top = Math.Max( 0, (int)((1f - _blobY - reach) * Grid * 0.5f) - 1 );
		var bottom = Math.Min( Grid - 1, (int)((1f - _blobY + reach) * Grid * 0.5f) + 1 );
		var sx = 0f;
		var sy = 0f;
		var count = 0;
		for ( int j = top; j <= bottom; j++ )
			for ( int i = left; i <= right; i++ )
			{
				if ( _label[j * Grid + i] != _blobClass ) continue;
				var dx = CellX( i ) - _blobX;
				var dy = CellY( j ) - _blobY;
				if ( dx * dx + dy * dy > reach * reach ) continue;
				sx += dx;
				sy += dy;
				count++;
			}
		if ( count < 8 ) return false;
		_blobX += sx / count;
		_blobY += sy / count;
		return true;
	}

	// ---- What the picture is made of --------------------------------------------------------------------------------

	static int BinOf( float rho ) => Math.Clamp( (int)(rho * Bins), 0, Bins - 1 );

	// A call each: what the bands are (pupil, limbal ring, rings, the iris's gradient); what is covered by them and which
	// colours are traced; then per traced colour its mask and three growths
	int Structure()
	{
		var n = Grid * Grid;
		if ( _pass == 1 )
		{
			Cover();
			_pass = 2;
			return n * 3;
		}
		if ( _pass >= 2 )
		{
			var m = (_pass - 2) / 4;
			if ( m >= _pathClass.Count )
			{
				Begin( StageSymmetry );
				return 1;
			}
			Masks( m, (_pass - 2) % 4 );
			_pass++;
			return n;
		}
		var counts = new int[Bins * MostColours];
		var known = new int[Bins];
		var area = new int[MostColours];
		for ( int p = 0; p < n; p++ )
		{
			var l = _label[p];
			if ( l < 0 ) continue;
			var rho = Rho( p );
			if ( rho > 1f ) continue;
			var b = BinOf( rho );
			counts[b * MostColours + l]++;
			known[b]++;
			area[l]++;
		}
		_base = 0;
		for ( int k = 1; k < _k; k++ ) if ( area[k] > area[_base] ) _base = k;

		// A round centre of one colour: the pupil
		_pupilClass = -1;
		if ( known[0] > 0 )
		{
			var c = Dominant( counts, known, 0 );
			if ( c >= 0 && c != _base && Share( counts, known, 0, c ) >= 0.8f )
			{
				var edge = Crossing( counts, known, c, 0, 1 );
				if ( edge >= 0.06f && edge <= 0.85f )
				{
					_pupilClass = c;
					_pupilRadius = edge;
				}
			}
		}
		// A band of one colour at the rim: the limbal ring
		_limbalClass = -1;
		var rimBin = BinOf( 0.97f );
		if ( known[rimBin] > 0 )
		{
			var c = Dominant( counts, known, rimBin );
			if ( c >= 0 && c != _base && Share( counts, known, rimBin, c ) >= 0.75f )
			{
				var edge = Crossing( counts, known, c, rimBin, -1 );
				var width = 1f - edge;
				if ( width >= 0.015f && width <= 0.5f && edge > _pupilRadius + 0.05f )
				{
					_limbalClass = c;
					_limbalWidth = width;
				}
			}
		}
		// Whole bands between: rings
		_ringClass.Clear();
		_ringInner.Clear();
		_ringOuter.Clear();
		var from = _pupilClass >= 0 ? BinOf( _pupilRadius ) + 2 : 1;
		var to = _limbalClass >= 0 ? BinOf( 1f - _limbalWidth ) - 2 : BinOf( 0.97f ) - 1;
		var bin = from;
		while ( bin <= to && _ringClass.Count < MostRings )
		{
			var c = known[bin] > 0 ? Dominant( counts, known, bin ) : -1;
			if ( c < 0 || c == _base || Share( counts, known, bin, c ) < 0.85f )
			{
				bin++;
				continue;
			}
			var end = bin;
			while ( end + 1 <= to && known[end + 1] > 0 && Share( counts, known, end + 1, c ) >= 0.85f ) end++;
			var inner = Crossing( counts, known, c, bin, -1 );
			var outer = Crossing( counts, known, c, end, 1 );
			if ( outer - inner >= 0.012f && outer - inner <= 0.5f )
			{
				_ringClass.Add( c );
				_ringInner.Add( inner );
				_ringOuter.Add( outer );
			}
			bin = end + 1;
		}

		// The iris colour: flat, or a radial gradient of the base colour's own pixels
		BaseGradient();
		_pass = 1;
		return n * 2;
	}

	// Pixels drawn by the pupil, limbal ring and rings leave the traced shapes, a few pixels kept under their edges; the
	// colours left to trace are the biggest three, the smaller ones joined to their nearest
	void Cover()
	{
		var n = Grid * Grid;
		_covered = new byte[n];
		var margin = 1.5f * 2f / Grid;
		for ( int p = 0; p < n; p++ )
		{
			var l = _label[p];
			if ( l < 0 ) continue;
			var rho = _rho[p];
			if ( l == _pupilClass && rho < _pupilRadius + margin ) _covered[p] = 1;
			if ( l == _limbalClass && rho > 1f - _limbalWidth - margin ) _covered[p] = 1;
			for ( int r = 0; r < _ringClass.Count; r++ )
				if ( l == _ringClass[r] && rho > _ringInner[r] - margin && rho < _ringOuter[r] + margin ) _covered[p] = 1;
		}

		var left = new int[MostColours];
		for ( int p = 0; p < n; p++ )
			if ( _label[p] >= 0 && _covered[p] == 0 && _label[p] != _base && _rho[p] <= 1f ) left[_label[p]]++;
		_pathClass.Clear();
		var least = Math.Max( 12, (int)(0.0015f * _discPixels) );
		for ( int round = 0; round < PicassoEyePath.MostPaths; round++ )
		{
			var best = -1;
			for ( int k = 0; k < _k; k++ )
				if ( left[k] >= least && !_pathClass.Contains( k ) && (best < 0 || left[k] > left[best]) ) best = k;
			if ( best < 0 ) break;
			_pathClass.Add( best );
		}
		var into = new int[MostColours];
		for ( int l = 0; l < _k; l++ )
		{
			into[l] = l;
			if ( l == _base || _pathClass.Contains( l ) ) continue;
			into[l] = _base;
			var near = Distance( _cr[l], _cg[l], _cb[l], _cr[_base], _cg[_base], _cb[_base] );
			foreach ( var k in _pathClass )
			{
				var d = Distance( _cr[l], _cg[l], _cb[l], _cr[k], _cg[k], _cb[k] );
				if ( d < near )
				{
					near = d;
					into[l] = k;
				}
			}
		}
		for ( int p = 0; p < n; p++ )
		{
			var l = _label[p];
			if ( l >= 0 && _covered[p] == 0 ) _label[p] = into[l];
		}
		_pathMask.Clear();
		_pathCount.Clear();
		_pathWedge.Clear();
	}

	// Traced colour m's mask (step 0), then grown a pixel (steps 1-3) into its own covered pixels, so it meets the ring
	// or pupil it touches
	void Masks( int m, int step )
	{
		var n = Grid * Grid;
		var c = _pathClass[m];
		if ( step == 0 )
		{
			var mask = new byte[n];
			for ( int p = 0; p < n; p++ )
				if ( _label[p] == c && _covered[p] == 0 ) mask[p] = 1;
			_pathMask.Add( mask );
			_pathCount.Add( 1 );
			_pathWedge.Add( 0f );
			return;
		}
		var was = _pathMask[m];
		var next = new byte[n];
		for ( int p = 0; p < n; p++ )
		{
			next[p] = was[p];
			if ( was[p] != 0 || _label[p] != c ) continue;
			var i = p % Grid;
			var j = p / Grid;
			if ( (i > 0 && was[p - 1] != 0) || (i < Grid - 1 && was[p + 1] != 0) || (j > 0 && was[p - Grid] != 0) || (j < Grid - 1 && was[p + Grid] != 0) ) next[p] = 1;
		}
		_pathMask[m] = next;
	}

	static int Dominant( int[] counts, int[] known, int bin )
	{
		var best = -1;
		for ( int k = 0; k < MostColours; k++ )
			if ( counts[bin * MostColours + k] > 0 && (best < 0 || counts[bin * MostColours + k] > counts[bin * MostColours + best]) ) best = k;
		return best;
	}

	static float Share( int[] counts, int[] known, int bin, int c ) => known[bin] > 0 ? counts[bin * MostColours + c] / (float)known[bin] : 0f;

	// Where colour c's share falls through a half, walking from bin `from` in `step` (1 outward, -1 inward), in iris radii
	static float Crossing( int[] counts, int[] known, int c, int from, int step )
	{
		var last = Share( counts, known, from, c );
		var bin = from;
		while ( bin + step >= 0 && bin + step < Bins )
		{
			var next = bin + step;
			if ( known[next] == 0 )
			{
				bin = next;
				continue;
			}
			var share = Share( counts, known, next, c );
			if ( share < 0.5f )
			{
				var t = last - share > 1e-4f ? (last - 0.5f) / (last - share) : 0.5f;
				var a = (bin + 0.5f) / Bins;
				var b = (next + 0.5f) / Bins;
				return a + (b - a) * t;
			}
			last = share;
			bin = next;
		}
		return step > 0 ? 1f : 0f;
	}

	void BaseGradient()
	{
		_gradientStops.Clear();
		_gradientColour.Clear();
		var n = Grid * Grid;
		var Steps = GradientSteps;
		var sr = new float[Steps];
		var sg = new float[Steps];
		var sb = new float[Steps];
		var sn = new int[Steps];
		for ( int p = 0; p < n; p++ )
		{
			if ( _label[p] != _base ) continue;
			var rho = Rho( p );
			if ( rho > 0.97f ) continue;
			var s = Math.Clamp( (int)(rho * Steps), 0, Steps - 1 );
			sr[s] += _r[p];
			sg[s] += _g[p];
			sb[s] += _b[p];
			sn[s]++;
		}
		var valid = new List<int>();
		for ( int s = 0; s < Steps; s++ )
			if ( sn[s] >= 20 )
			{
				sr[s] /= sn[s];
				sg[s] /= sn[s];
				sb[s] /= sn[s];
				valid.Add( s );
			}
		if ( valid.Count < 2 ) return;
		var spread = 0f;
		foreach ( var s in valid )
			spread = MathF.Max( spread, Distance( sr[s], sg[s], sb[s], _cr[_base], _cg[_base], _cb[_base] ) );
		if ( spread < 0.07f ) return;
		// Stops: the ends, then the step furthest off the line through the stops so far, until close or six
		var stops = new List<int>();
		stops.Add( valid[0] );
		stops.Add( valid[valid.Count - 1] );
		while ( stops.Count < 6 )
		{
			var worst = -1;
			var worstD = 0.035f;
			foreach ( var s in valid )
			{
				var a = -1;
				var b = -1;
				foreach ( var t in stops )
				{
					if ( t <= s && (a < 0 || t > a) ) a = t;
					if ( t >= s && (b < 0 || t < b) ) b = t;
				}
				if ( a < 0 || b < 0 || a == b ) continue;
				var f = (s - a) / (float)(b - a);
				var d = Distance( sr[s], sg[s], sb[s], sr[a] + (sr[b] - sr[a]) * f, sg[a] + (sg[b] - sg[a]) * f, sb[a] + (sb[b] - sb[a]) * f );
				if ( d > worstD )
				{
					worstD = d;
					worst = s;
				}
			}
			if ( worst < 0 ) break;
			stops.Add( worst );
			stops.Sort();
		}
		foreach ( var s in stops )
		{
			_gradientStops.Add( (s + 0.5f) / Steps );
			_gradientColour.Add( s );
		}
		_gradR = sr;
		_gradG = sg;
		_gradB = sb;
	}

	float[] _gradR;
	float[] _gradG;
	float[] _gradB;

	// ---- Symmetry ---------------------------------------------------------------------------------------------------

	// Per traced colour: the most copies (12 down to 2) its pixels match when turned by one copy's angle. A call gathers
	// its points, a call tries each count, a call places its copy's wedge
	List<int> _points = new List<int>();
	byte[] _near;
	int _copies;

	int Symmetry( int budget )
	{
		if ( _cursor >= _pathClass.Count )
		{
			Begin( StageField );
			return 1;
		}
		var k = _cursor;
		var n = Grid * Grid;
		if ( _pass == 0 )
		{
			_copies = Math.Clamp( Copies, 1, 12 );
			if ( Copies > 0 )
			{
				_pass = 12;
				return 1;
			}
			Gather( _pathMask[k] );
			_pass = 20;
			return n * 3;
		}
		// The mask grown a pixel a call, twice: a turned point matches within two pixels
		if ( _pass >= 20 )
		{
			var was = _near;
			var next = new byte[n];
			for ( int p = 0; p < n; p++ )
			{
				var i = p % Grid;
				var j = p / Grid;
				if ( was[p] != 0 || (i > 0 && was[p - 1] != 0) || (i < Grid - 1 && was[p + 1] != 0) || (j > 0 && was[p - Grid] != 0) || (j < Grid - 1 && was[p + Grid] != 0) ) next[p] = 1;
			}
			_near = next;
			_pass = _pass == 20 ? 21 : (_points.Count >= 30 ? 1 : 12);
			return n * 3;
		}
		if ( _pass <= 11 )
		{
			// A turn by one copy's angle must match much better than a turn by half of it (a big blob, or a shape long
			// round the centre, overlaps itself turned a little); the most copies that do
			var count = 13 - _pass;
			var angle = 360f / count;
			var on = Turned( _points, _near, angle );
			var off = Turned( _points, _near, angle * 0.5f );
			_pass++;
			if ( on >= SymmetryMatch && on - off >= 0.15f && on >= 1.25f * off )
			{
				_copies = count;
				_pass = 12;
			}
			return _points.Count * 4 + 1;
		}
		_pathCount[k] = _copies;
		_pathWedge[k] = _copies > 1 ? Wedge( _pathMask[k], 360f / _copies ) : 0f;
		var c = _pathClass[k];
		Report += Hex( _cr[c], _cg[c], _cb[c] ) + ": " + _copies + (_copies == 1 ? " copy\n" : " copies\n");
		_points.Clear();
		_near = null;
		_cursor++;
		_pass = 0;
		return Grid * 60;
	}

	// The colour's points to turn (every other pixel, not in whole bands of the colour, which say nothing about turning)
	// and its mask grown twice (a turned point matches within two pixels)
	void Gather( byte[] mask )
	{
		var n = Grid * Grid;
		var inBin = new int[Bins];
		var knownBin = new int[Bins];
		for ( int p = 0; p < n; p++ )
		{
			if ( _known[p] == 0 || _rho[p] > 1f ) continue;
			var b = BinOf( _rho[p] );
			knownBin[b]++;
			if ( mask[p] != 0 ) inBin[b]++;
		}
		_points.Clear();
		for ( int j = 0; j < Grid; j += 2 )
			for ( int i = 0; i < Grid; i += 2 )
			{
				var p = j * Grid + i;
				if ( mask[p] == 0 || _known[p] == 0 ) continue;
				var rho = _rho[p];
				if ( rho > 0.98f || rho < 0.04f ) continue;
				var b = BinOf( rho );
				if ( inBin[b] >= 0.9f * knownBin[b] ) continue;
				_points.Add( p );
			}
		_near = mask;
	}

	// Where the copy's wedge starts: the ray (every 2 degrees) crossing the fewest of the colour's pixels, so few shapes are cut
	static float Wedge( byte[] mask, float sector )
	{
		var wedge = 0f;
		var fewest = int.MaxValue;
		for ( float a = 0f; a < sector; a += 2f )
		{
			var t = a * MathF.PI / 180f;
			var on = 0;
			for ( int s = 4; s < Grid / 2; s++ )
			{
				var rho = s * 2f / Grid;
				var i = (int)MathF.Round( (MathF.Cos( t ) * rho + 1f) * Grid * 0.5f - 0.5f );
				var j = (int)MathF.Round( (1f - MathF.Sin( t ) * rho) * Grid * 0.5f - 0.5f );
				if ( i < 0 || j < 0 || i >= Grid || j >= Grid ) continue;
				if ( mask[j * Grid + i] != 0 ) on++;
			}
			if ( on < fewest )
			{
				fewest = on;
				wedge = a;
			}
		}
		return wedge;
	}

	// The share of the points that land on the (grown) mask when turned by degrees, seen points only
	float Turned( List<int> points, byte[] near, float degrees )
	{
		var turn = degrees * MathF.PI / 180f;
		var cos = MathF.Cos( turn );
		var sin = MathF.Sin( turn );
		var matched = 0;
		var seen = 0;
		foreach ( var p in points )
		{
			var x = CellX( p % Grid );
			var y = CellY( p / Grid );
			var ti = (int)MathF.Round( (x * cos - y * sin + 1f) * Grid * 0.5f - 0.5f );
			var tj = (int)MathF.Round( (1f - (x * sin + y * cos)) * Grid * 0.5f - 0.5f );
			if ( ti < 0 || tj < 0 || ti >= Grid || tj >= Grid ) continue;
			var q = tj * Grid + ti;
			if ( _known[q] == 0 ) continue;
			seen++;
			if ( near[q] != 0 ) matched++;
		}
		return seen >= 20 ? matched / (float)seen : 0f;
	}

	// ---- Tracing ----------------------------------------------------------------------------------------------------

	// The traced colour's coverage (0-1) in its copy's wedge: the mean over its copies of the mask at the same place in
	// each (bilinear, seen pixels only), so a symmetric drawing is averaged and parts under a lid come from the others
	int Field( int budget )
	{
		var n = Grid * Grid;
		if ( _field is null )
		{
			_field = new float[n];
			_blur = new float[n];
		}
		if ( _pass >= _pathClass.Count )
		{
			Begin( StageSimplify );
			return 1;
		}
		var k = _pass;
		var mask = _pathMask[k];
		var copies = _pathCount[k];
		var sector = 360f / copies;
		var wedge = _pathWedge[k];
		var used = 0;
		while ( used < budget && _cursor < n )
		{
			var p = _cursor;
			_cursor++;
			used += copies * 2;
			var x = CellX( p % Grid );
			var y = CellY( p / Grid );
			var rho = MathF.Sqrt( x * x + y * y );
			var theta = MathF.Atan2( y, x ) * 180f / MathF.PI;
			if ( copies > 1 )
			{
				var d = theta - wedge;
				while ( d < 0f ) d += 360f;
				while ( d >= 360f ) d -= 360f;
				if ( d > sector + WedgeOverlap && d < 360f - WedgeOverlap )
				{
					_field[p] = 0f;
					continue;
				}
			}
			var rs = MathF.Min( rho, 0.995f );
			var hit = 0f;
			var seen = 0f;
			for ( int c = 0; c < copies; c++ )
			{
				var t = (theta + c * sector) * MathF.PI / 180f;
				var sx = (MathF.Cos( t ) * rs + 1f) * Grid * 0.5f - 0.5f;
				var sy = (1f - MathF.Sin( t ) * rs) * Grid * 0.5f - 0.5f;
				var i0 = (int)MathF.Floor( sx );
				var j0 = (int)MathF.Floor( sy );
				var fx = sx - i0;
				var fy = sy - j0;
				for ( int corner = 0; corner < 4; corner++ )
				{
					var i = i0 + (corner & 1);
					var j = j0 + (corner >> 1);
					if ( i < 0 || j < 0 || i >= Grid || j >= Grid ) continue;
					var q = j * Grid + i;
					if ( _known[q] == 0 || _label[q] < 0 ) continue;
					var w = ((corner & 1) != 0 ? fx : 1f - fx) * ((corner >> 1) != 0 ? fy : 1f - fy);
					seen += w;
					if ( mask[q] != 0 ) hit += w;
				}
			}
			_field[p] = seen > 0.05f ? hit / seen : 0f;
		}
		if ( _cursor < n ) return used;
		// A light blur (1 2 1 each way): edges between pixels, not on them
		for ( int j = 0; j < Grid; j++ )
			for ( int i = 0; i < Grid; i++ )
			{
				var p = j * Grid + i;
				var l = i > 0 ? _field[p - 1] : 0f;
				var r = i < Grid - 1 ? _field[p + 1] : 0f;
				_blur[p] = (l + 2f * _field[p] + r) * 0.25f;
			}
		for ( int j = 0; j < Grid; j++ )
			for ( int i = 0; i < Grid; i++ )
			{
				var p = j * Grid + i;
				var u = j > 0 ? _blur[p - Grid] : 0f;
				var d = j < Grid - 1 ? _blur[p + Grid] : 0f;
				_field[p] = (u + 2f * _blur[p] + d) * 0.25f;
			}
		_stage = StageContour;
		_cursor = 0;
		return used + n * 2;
	}

	// The lattice round the field: one more point each side, zero there, so every contour closes
	const int Lattice = Grid + 2;

	float LatticeValue( int i, int j )
	{
		if ( i <= 0 || j <= 0 || i >= Lattice - 1 || j >= Lattice - 1 ) return 0f;
		return _field[(j - 1) * Grid + (i - 1)];
	}

	// Marching squares at a half: each crossing is an edge point; neighbours link them into loops
	int Contour( int budget )
	{
		var edges = Lattice * Lattice * 2;
		if ( _nb1 is null )
		{
			_nb1 = new int[edges];
			_nb2 = new int[edges];
			for ( int e = 0; e < edges; e++ )
			{
				_nb1[e] = -1;
				_nb2[e] = -1;
			}
		}
		if ( _cursor == 0 )
		{
			foreach ( var e in _touched )
			{
				_nb1[e] = -1;
				_nb2[e] = -1;
			}
			_touched.Clear();
		}
		var used = 0;
		var cells = (Lattice - 1) * (Lattice - 1);
		while ( used < budget && _cursor < cells )
		{
			var i = _cursor % (Lattice - 1);
			var j = _cursor / (Lattice - 1);
			_cursor++;
			used++;
			var a = LatticeValue( i, j );
			var b = LatticeValue( i + 1, j );
			var c = LatticeValue( i + 1, j + 1 );
			var d = LatticeValue( i, j + 1 );
			var kind = (a >= 0.5f ? 1 : 0) | (b >= 0.5f ? 2 : 0) | (c >= 0.5f ? 4 : 0) | (d >= 0.5f ? 8 : 0);
			if ( kind == 0 || kind == 15 ) continue;
			var top = (j * Lattice + i) * 2;
			var bottom = ((j + 1) * Lattice + i) * 2;
			var left = (j * Lattice + i) * 2 + 1;
			var right = (j * Lattice + i + 1) * 2 + 1;
			var centre = (a + b + c + d) * 0.25f >= 0.5f;
			switch ( kind )
			{
				case 1: Link( left, top ); break;
				case 2: Link( top, right ); break;
				case 3: Link( left, right ); break;
				case 4: Link( right, bottom ); break;
				case 5:
					if ( centre ) { Link( top, right ); Link( bottom, left ); }
					else { Link( left, top ); Link( right, bottom ); }
					break;
				case 6: Link( top, bottom ); break;
				case 7: Link( left, bottom ); break;
				case 8: Link( bottom, left ); break;
				case 9: Link( top, bottom ); break;
				case 10:
					if ( centre ) { Link( left, top ); Link( right, bottom ); }
					else { Link( top, right ); Link( bottom, left ); }
					break;
				case 11: Link( right, bottom ); break;
				case 12: Link( left, right ); break;
				case 13: Link( top, right ); break;
				case 14: Link( left, top ); break;
			}
		}
		if ( _cursor < cells ) return used;
		Loops();
		_pass++;
		_cursor = 0;
		_stage = StageField;
		return used + _touched.Count * 2;
	}

	void Link( int e1, int e2 )
	{
		Attach( e1, e2 );
		Attach( e2, e1 );
	}

	void Attach( int e, int other )
	{
		if ( _nb1[e] < 0 )
		{
			_nb1[e] = other;
			_touched.Add( e );
		}
		else _nb2[e] = other;
	}

	// The edge point's place in iris radii into _sampleR (x) and _sampleG (y)
	void EdgePoint( int e )
	{
		var cell = e >> 1;
		var i = cell % Lattice;
		var j = cell / Lattice;
		float x = i;
		float y = j;
		if ( (e & 1) == 0 )
		{
			var va = LatticeValue( i, j );
			var vb = LatticeValue( i + 1, j );
			x += vb != va ? Math.Clamp( (0.5f - va) / (vb - va), 0f, 1f ) : 0.5f;
		}
		else
		{
			var va = LatticeValue( i, j );
			var vb = LatticeValue( i, j + 1 );
			y += vb != va ? Math.Clamp( (0.5f - va) / (vb - va), 0f, 1f ) : 0.5f;
		}
		_sampleR = -1f + (x - 1f + 0.5f) * 2f / Grid;
		_sampleG = 1f - (y - 1f + 0.5f) * 2f / Grid;
	}

	// The traced colour's loops (largest first, at most eight), kept for simplifying
	void Loops()
	{
		var k = _pass;
		var visited = new byte[Lattice * Lattice * 2];
		var loops = new List<float[]>();
		var areas = new List<float>();
		foreach ( var start in _touched )
		{
			if ( visited[start] != 0 || _nb1[start] < 0 ) continue;
			var xs = new List<float>();
			var prev = -1;
			var cur = start;
			var guard = 0;
			while ( guard++ < 200000 )
			{
				visited[cur] = 1;
				EdgePoint( cur );
				xs.Add( _sampleR );
				xs.Add( _sampleG );
				var next = _nb1[cur] == prev || _nb1[cur] < 0 ? _nb2[cur] : _nb1[cur];
				if ( next < 0 || next == start ) break;
				if ( visited[next] != 0 ) break;
				prev = cur;
				cur = next;
			}
			if ( xs.Count < 6 ) continue;
			var loop = xs.ToArray();
			var area = Area( loop );
			if ( MathF.Abs( area ) < 0.0008f ) continue;
			loops.Add( loop );
			areas.Add( MathF.Abs( area ) );
		}
		// Largest eight
		var order = new List<int>();
		for ( int i = 0; i < loops.Count; i++ ) order.Add( i );
		for ( int a = 0; a < order.Count; a++ )
			for ( int b = a + 1; b < order.Count; b++ )
				if ( areas[order[b]] > areas[order[a]] )
				{
					var t = order[a];
					order[a] = order[b];
					order[b] = t;
				}
		var kept = new List<float[]>();
		var total = 0f;
		for ( int i = 0; i < order.Count && i < PicassoEyePath.MostContours; i++ )
		{
			kept.Add( loops[order[i]] );
			total += areas[order[i]];
		}
		_traced.Add( kept );
		_pathArea.Add( total );
	}

	List<List<float[]>> _traced = new List<List<float[]>>();

	static float Area( float[] loop )
	{
		var count = loop.Length / 2;
		var sum = 0f;
		for ( int i = 0; i < count; i++ )
		{
			var n = (i + 1) % count;
			sum += loop[i * 2] * loop[n * 2 + 1] - loop[n * 2] * loop[i * 2 + 1];
		}
		return sum * 0.5f;
	}

	// Each colour's loops to at most 96 points each and 256 in all: Douglas-Peucker with a tolerance raised until they
	// fit, a try per call
	float[] _tolerance;

	int Simplify()
	{
		if ( _cursor >= _traced.Count )
		{
			Begin( StageWrite );
			return 1;
		}
		var loops = _traced[_cursor];
		if ( _pass == 0 )
		{
			_tolerance = new float[loops.Count];
			for ( int i = 0; i < loops.Count; i++ ) _tolerance[i] = 0.0025f;
		}
		var used = 1;
		var simple = new List<float[]>();
		var total = 0;
		var over = false;
		for ( int i = 0; i < loops.Count; i++ )
		{
			var s = Douglas( loops[i], _tolerance[i] );
			used += loops[i].Length * 4;
			if ( s.Length / 2 > PicassoEyePath.MostPoints )
			{
				_tolerance[i] *= 1.25f;
				over = true;
			}
			if ( s.Length >= 6 ) simple.Add( s );
			total += s.Length / 2;
		}
		_pass++;
		if ( (over || total > PicassoEyePath.MostTotal) && _pass < 60 )
		{
			if ( !over )
				for ( int i = 0; i < loops.Count; i++ ) _tolerance[i] *= 1.2f;
			return used;
		}
		var text = new System.Text.StringBuilder();
		foreach ( var s in simple )
		{
			if ( text.Length > 0 ) text.Append( " | " );
			for ( int i = 0; i < s.Length; i += 2 )
			{
				if ( i > 0 ) text.Append( ' ' );
				text.Append( Number( Math.Clamp( s[i], -1f, 1f ) ) ).Append( ',' ).Append( Number( Math.Clamp( s[i + 1], -1f, 1f ) ) );
			}
		}
		// Still over after every try (it can't be, short of a broken loop): nothing rather than a path the reader refuses
		_pathPoints.Add( over || total > PicassoEyePath.MostTotal ? "" : text.ToString() );
		_cursor++;
		_pass = 0;
		return used;
	}

	// Douglas-Peucker on a closed loop, from its first point and the point furthest from it
	static float[] Douglas( float[] loop, float tolerance )
	{
		var count = loop.Length / 2;
		var keep = new bool[count + 1];
		var far = 0;
		var farD = -1f;
		for ( int i = 1; i < count; i++ )
		{
			var dx = loop[i * 2] - loop[0];
			var dy = loop[i * 2 + 1] - loop[1];
			var d = dx * dx + dy * dy;
			if ( d > farD )
			{
				farD = d;
				far = i;
			}
		}
		keep[0] = true;
		keep[far] = true;
		keep[count] = true;
		var stack = new List<int>();
		stack.Add( 0 );
		stack.Add( far );
		stack.Add( far );
		stack.Add( count );
		while ( stack.Count > 0 )
		{
			var hi = stack[stack.Count - 1];
			var lo = stack[stack.Count - 2];
			stack.RemoveAt( stack.Count - 1 );
			stack.RemoveAt( stack.Count - 1 );
			if ( hi - lo < 2 ) continue;
			var ax = loop[lo % count * 2];
			var ay = loop[lo % count * 2 + 1];
			var bx = loop[hi % count * 2];
			var by = loop[hi % count * 2 + 1];
			var dx = bx - ax;
			var dy = by - ay;
			var length = MathF.Sqrt( dx * dx + dy * dy );
			var worst = -1;
			var worstD = tolerance;
			for ( int i = lo + 1; i < hi; i++ )
			{
				var px = loop[i * 2] - ax;
				var py = loop[i * 2 + 1] - ay;
				var d = length > 1e-6f ? MathF.Abs( px * dy - py * dx ) / length : MathF.Sqrt( px * px + py * py );
				if ( d > worstD )
				{
					worstD = d;
					worst = i;
				}
			}
			if ( worst < 0 ) continue;
			keep[worst] = true;
			stack.Add( lo );
			stack.Add( worst );
			stack.Add( worst );
			stack.Add( hi );
		}
		var kept = new List<int>();
		for ( int i = 0; i < count; i++ ) if ( keep[i] ) kept.Add( i );
		var m = kept.Count;
		var result = new float[m * 2];
		if ( m < 3 ) return result;
		// Each edge moved off its chord by the mean distance of the curve it stands for (the area between them over its
		// length), so a curve's chords don't cut inside it; each point moves by the mean of its two edges' moves
		var mx = new float[m];
		var my = new float[m];
		for ( int e = 0; e < m; e++ )
		{
			var a = kept[e];
			var b = e + 1 < m ? kept[e + 1] : kept[0] + count;
			var ax = loop[a * 2];
			var ay = loop[a * 2 + 1];
			var dx = loop[b % count * 2] - ax;
			var dy = loop[b % count * 2 + 1] - ay;
			var length = MathF.Sqrt( dx * dx + dy * dy );
			if ( length < 1e-6f || b - a < 2 ) continue;
			var area = 0f;
			for ( int i = a; i < b; i++ )
			{
				var px = loop[i % count * 2] - ax;
				var py = loop[i % count * 2 + 1] - ay;
				var qx = loop[(i + 1) % count * 2] - ax;
				var qy = loop[(i + 1) % count * 2 + 1] - ay;
				area += px * qy - qx * py;
			}
			var h = -0.5f * area / length;
			var nx = -dy / length * h;
			var ny = dx / length * h;
			mx[e] += nx * 0.5f;
			my[e] += ny * 0.5f;
			var next = (e + 1) % m;
			mx[next] += nx * 0.5f;
			my[next] += ny * 0.5f;
		}
		for ( int e = 0; e < m; e++ )
		{
			result[e * 2] = loop[kept[e] * 2] + mx[e];
			result[e * 2 + 1] = loop[kept[e] * 2 + 1] + my[e];
		}
		return result;
	}

	// ---- Writing ----------------------------------------------------------------------------------------------------

	int Write()
	{
		var code = new System.Text.StringBuilder();
		var baseHex = Hex( _cr[_base], _cg[_base], _cb[_base] );
		code.Append( "Look.EyeIris( \"" ).Append( baseHex ).Append( "\", \"" ).Append( baseHex ).Append( "\", 0, 1, 0 );\n" );
		if ( _gradientStops.Count >= 2 )
		{
			code.Append( "Look.EyeGradient( \"radial\", 0" );
			for ( int s = 0; s < _gradientStops.Count; s++ )
			{
				var b = _gradientColour[s];
				code.Append( ", \"" ).Append( Hex( _gradR[b], _gradG[b], _gradB[b] ) ).Append( "\", " ).Append( Number( _gradientStops[s] ) );
			}
			code.Append( " );\n" );
		}
		if ( _limbalClass >= 0 )
			code.Append( "Look.EyeLimbal( \"" ).Append( Hex( _cr[_limbalClass], _cg[_limbalClass], _cb[_limbalClass] ) ).Append( "\", " ).Append( Number( _limbalWidth ) ).Append( ", 0 );\n" );
		else code.Append( "Look.EyeLimbal( \"" ).Append( baseHex ).Append( "\", 0 );\n" );
		if ( _pupilClass >= 0 )
			code.Append( "Look.EyePupil( \"round\", " ).Append( Number( Math.Clamp( _pupilRadius / 0.3f, 0.2f, 3f ) ) ).Append( ", \"" ).Append( Hex( _cr[_pupilClass], _cg[_pupilClass], _cb[_pupilClass] ) ).Append( "\" );\n" );
		else code.Append( "Look.EyePupil( \"none\" );\n" );
		var layers = 0;
		var paths = 0;
		for ( int k = 0; k < _pathPoints.Count; k++ ) if ( _pathPoints[k] != "" ) paths++;
		for ( int r = 0; r < _ringClass.Count && layers < 10 - paths; r++ )
		{
			var c = _ringClass[r];
			var mid = (_ringInner[r] + _ringOuter[r]) * 0.5f;
			var width = _ringOuter[r] - _ringInner[r];
			code.Append( "Look.EyeLayer( \"ring\", 1, 0, " ).Append( Number( Math.Max( mid, 0.02f ) ) ).Append( ", \"" ).Append( Hex( _cr[c], _cg[c], _cb[c] ) ).Append( "\", " ).Append( Number( Math.Clamp( width, 0.001f, 0.5f ) ) ).Append( " );\n" );
			layers++;
		}
		// Larger shapes first
		var order = new List<int>();
		for ( int k = 0; k < _pathPoints.Count; k++ ) if ( _pathPoints[k] != "" ) order.Add( k );
		for ( int a = 0; a < order.Count; a++ )
			for ( int b = a + 1; b < order.Count; b++ )
				if ( _pathArea[order[b]] * _pathCount[order[b]] > _pathArea[order[a]] * _pathCount[order[a]] )
				{
					var t = order[a];
					order[a] = order[b];
					order[b] = t;
				}
		var points = new List<string>();
		var counts = new List<int>();
		var areas = new List<float>();
		foreach ( var k in order )
		{
			var c = _pathClass[k];
			code.Append( "Look.EyePath( \"" ).Append( Hex( _cr[c], _cg[c], _cb[c] ) ).Append( "\", " ).Append( _pathCount[k] ).Append( ", 0, 0, \"" ).Append( _pathPoints[k] ).Append( "\" );\n" );
			points.Add( _pathPoints[k] );
			counts.Add( _pathCount[k] );
			areas.Add( _pathArea[k] );
		}
		_pathPoints = points;
		_pathCount = counts;
		_pathArea = areas;
		Code = code.ToString();
		Stage = "Done";
		_stage = StageDone;
		Done = true;
		return 1;
	}

	/// <summary>A number in code: up to 3 decimals, '.' always.</summary>
	public static string Number( float value )
	{
		var rounded = MathF.Round( value * 1000f ) / 1000f;
		if ( rounded == 0f ) return "0";
		var negative = rounded < 0f;
		var thousandths = (int)MathF.Round( MathF.Abs( rounded ) * 1000f );
		var text = (thousandths / 1000).ToString();
		var rest = thousandths % 1000;
		if ( rest != 0 ) text += "." + rest.ToString().PadLeft( 3, '0' ).TrimEnd( '0' );
		return negative ? "-" + text : text;
	}

	/// <summary>"#rrggbb" of a colour 0-1.</summary>
	public static string Hex( float r, float g, float b )
	{
		return "#" + Byte( r ) + Byte( g ) + Byte( b );
	}

	static string Byte( float v )
	{
		var Digits = HexDigits;
		var n = Math.Clamp( (int)MathF.Round( v * 255f ), 0, 255 );
		return Digits[n / 16].ToString() + Digits[n % 16].ToString();
	}
}
