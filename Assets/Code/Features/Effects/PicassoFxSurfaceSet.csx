/// <summary>
/// Points on one model's surface for sprites to come from (<c>ComesFrom.Body</c>, <c>Cosmetics</c>, <c>Weapon</c>): at
/// most <see cref="PicassoFxCaps.SurfaceSamples"/>, picked on its triangles by area, each bound to the nearest bone of
/// the bind pose (as the paint's body mesh binds its vertices: scripts can't read bone weights) and kept in that bone's
/// space with the triangle's way out, so a posed body places them with one bone transform each. Made over a few frames
/// (<see cref="Start"/>, then <see cref="Step"/> once a frame until it is <see cref="Done"/>): a body's 100,000
/// triangles in one frame ran past the script instruction limit, so at most <see cref="MostTriangles"/> of them are
/// measured (every n-th, still picked by area), <see cref="TrianglesPerStep"/> and <see cref="PointsPerStep"/> a step.
/// Kept by <see cref="PicassoFxSurfaceSets"/>.
/// </summary>
public sealed class PicassoFxSurfaceSet
{
	const int Most = PicassoFxCaps.SurfaceSamples;
	/// <summary>Triangles measured at most; a bigger model is measured through every n-th one.</summary>
	public const int MostTriangles = 8192;
	/// <summary>Triangles measured a step, then points placed a step.</summary>
	public const int TrianglesPerStep = 1024;
	public const int PointsPerStep = 64;

	/// <summary>Each point's bone (-1: the model's own space) and its place and way out there.</summary>
	public int[] Bone { get; set; } = new int[Most];
	public Vector3[] Local { get; set; } = new Vector3[Most];
	public Vector3[] Out { get; set; } = new Vector3[Most];
	public int Count { get; private set; }

	/// <summary>Whether every point is placed (an empty set for a model without readable triangles is done at once).</summary>
	public bool Done { get; private set; }

	// While it is made: the model's triangles, its bones in the bind pose, every n-th triangle's running area
	Vertex[] _vertices;
	uint[] _indices;
	Transform[] _binds;
	List<int> _bones = new List<int>();
	float[] _running;
	int _stride;
	int _measured;
	int _placed;
	int _tri;
	float _total;

	/// <summary>Starts sampling <paramref name="model"/>'s triangles (bound to its bones when <paramref name="boned"/>).</summary>
	public void Start( Model model, bool boned )
	{
		Done = true;
		if ( model is null ) return;
		_vertices = model.GetVertices();
		_indices = model.GetIndices();
		if ( _vertices is null || _indices is null || _indices.Length < 3 )
		{
			Release();
			return;
		}

		// Bones that carry skin, in the bind pose
		_binds = new Transform[model.BoneCount];
		for ( int b = 0; boned && b < model.BoneCount; b++ )
		{
			_binds[b] = model.GetBoneTransform( b );
			var name = model.GetBoneName( b ).ToLowerInvariant();
			if ( !(name.Contains( "root" ) || name.Contains( "_ik" ) || name.StartsWith( "ik_" ) || name.Contains( "aim_" ) || name.StartsWith( "hold_" )) ) _bones.Add( b );
		}

		var triangles = _indices.Length / 3;
		_stride = (triangles + MostTriangles - 1) / MostTriangles;
		_running = new float[(triangles + _stride - 1) / _stride];
		Done = false;
	}

	/// <summary>One step of the work; true once it is <see cref="Done"/>.</summary>
	public bool Step()
	{
		if ( Done ) return true;
		if ( _measured < _running.Length ) Measure();
		else Place();
		return Done;
	}

	// Running area over every n-th triangle
	void Measure()
	{
		var end = Math.Min( _running.Length, _measured + TrianglesPerStep );
		for ( int c = _measured; c < end; c++ )
		{
			var t = c * _stride;
			var i0 = (int)_indices[t * 3];
			var i1 = (int)_indices[t * 3 + 1];
			var i2 = (int)_indices[t * 3 + 2];
			if ( i0 < _vertices.Length && i1 < _vertices.Length && i2 < _vertices.Length )
			{
				var a = _vertices[i0].Position;
				_total += Vector3.Cross( _vertices[i1].Position - a, _vertices[i2].Position - a ).Length * 0.5f;
			}
			_running[c] = _total;
		}
		_measured = end;
		if ( _measured >= _running.Length && !(_total > 0f) ) Release();
	}

	// Points spread over the area evenly (a fixed stride, so the same model samples alike)
	void Place()
	{
		var end = Math.Min( Most, _placed + PointsPerStep );
		var candidates = _running.Length;
		for ( int k = _placed; k < end; k++ )
		{
			var wanted = (k + 0.5f) / Most * _total;
			while ( _tri < candidates - 1 && _running[_tri] < wanted ) _tri++;
			var t = _tri * _stride;
			var i0 = (int)_indices[t * 3];
			var i1 = (int)_indices[t * 3 + 1];
			var i2 = (int)_indices[t * 3 + 2];
			if ( i0 >= _vertices.Length || i1 >= _vertices.Length || i2 >= _vertices.Length ) continue;
			var a = _vertices[i0].Position;
			var b = _vertices[i1].Position;
			var c = _vertices[i2].Position;
			// A spot inside the triangle, the same for the same model
			var u = PicassoFxRandom.Hash( k * 1.618 + 0.25 );
			var v = PicassoFxRandom.Hash( k * 2.718 + 0.75 );
			if ( u + v > 1f )
			{
				u = 1f - u;
				v = 1f - v;
			}
			var at = a + (b - a) * u + (c - a) * v;
			var normal = Vector3.Cross( b - a, c - a );
			normal = normal.LengthSquared > 0.000001f ? normal.Normal : Vector3.Up;
			Add( at, normal );
		}
		_placed = end;
		if ( _placed >= Most ) Release();
	}

	// Done: the model's arrays are let go
	void Release()
	{
		_vertices = null;
		_indices = null;
		_binds = null;
		_running = null;
		_bones.Clear();
		Done = true;
	}

	void Add( Vector3 at, Vector3 normal )
	{
		var i = Count++;
		var best = -1;
		var bestDistance = float.MaxValue;
		for ( int k = 0; k < _bones.Count; k++ )
		{
			var d = (_binds[_bones[k]].Position - at).LengthSquared;
			if ( d >= bestDistance ) continue;
			bestDistance = d;
			best = _bones[k];
		}
		Bone[i] = best;
		if ( best < 0 )
		{
			Local[i] = at;
			Out[i] = normal;
			return;
		}
		Local[i] = _binds[best].PointToLocal( at );
		Out[i] = _binds[best].Rotation.Inverse * normal;
	}
}
