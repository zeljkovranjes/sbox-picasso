/// <summary>
/// The body's own skin round a joint (the head with the neck under it; the neck with the collar round it): the model's
/// shown meshes' vertices there (sampled), with their normals, filed in a grid of cells, in the model's space at its
/// bind pose. Answers how far a point is from the skin, signed (less than 0 inside): what auto-fit seats a cosmetic on
/// and keeps it out of (see <see cref="PicassoCosmeticRack"/>). Scripts can't read skinning, so the part is the
/// vertices inside its measured ellipsoid (see <see cref="PicassoBodyShape"/>), a little grown. Only the meshes the body
/// groups show count (one head of the seven a human citizen carries), and eyes and the mouth's inside aren't skin.
/// <c>Model.GetVertices</c> is the most detailed level's meshes one after another. Made once per model, joint and body
/// groups, a share a call (<see cref="Build"/>, one call a frame): the whole pass runs past a script's budget for one
/// frame, and on a dense mesh (the Rust tiger: 69,122 triangles, 41,575 vertices) a single pass over its triangles nears
/// it too, so the skin's indices are read at most <c>IndicesAStep</c> a call.
/// The normals are worked out from the skin's triangles: the human citizen's stored vertex normals point every which
/// way (about 60% outward on its head, against 94% on the citizen's), and the signed distance stands on them.
/// The lookup is the hot path (auto-fit asks it a few thousand times a fit): plain numbers in flat arrays, a grid of
/// lists indexed by arithmetic, no engine calls inside its loops.
/// </summary>
public sealed class PicassoBodySurface
{
	// The grid's cell, in inches: a point's skin is looked for in its own cell and those round it; the grid reaches this
	// many cells past the skin, its empty cells standing in a skin point near them
	const float Cell = 1f;
	const int Rings = 3;
	// The ellipsoid is grown this much to take the skin round its edges (the jaw, the back of the neck)
	const float Grown = 1.35f;
	// At most this many vertices are kept, evenly spread: one every two thirds of an inch or so
	const int MostPoints = 1500;
	// At most this many grid cells spread their stand-ins a frame
	const int MostSpread = 6000;
	// At most this many of the skin's indices (a third as many triangles) are read a call, finding the skin and its normals
	const int IndicesAStep = 30000;

	PicassoBodyVolume _part;
	float[] _x;
	float[] _y;
	float[] _z;
	float[] _nx;
	float[] _ny;
	float[] _nz;
	// The grid: its corner, its size in cells, each cell's points (null for none), and each cell's stand-in: a skin point
	// near it, for points with no skin round them
	float _left;
	float _back;
	float _bottom;
	int _wide;
	int _deep;
	int _tall;
	List<int>[] _cells;
	int[] _far;

	// While it is built: the model's data, the skin's draw calls, the part's skin vertices and their summed face normals
	// (by vertex), which stage is next, and the grid's spreading queue
	Model _model;
	ulong _groups;
	int _stage;
	Vertex[] _vertices;
	uint[] _indices;
	List<int> _callFirst;
	List<int> _callEnd;
	List<int> _inPart;
	bool[] _isPart;
	float[] _sumX;
	float[] _sumY;
	float[] _sumZ;
	int[] _queue;
	int _queued;
	int _spread;
	// Where the pass over the skin's draw calls is (the call and the index in it), and each vertex's test so far
	int _call;
	int _at;
	byte[] _tested;

	/// <summary>The skin's normal where <see cref="Distance"/> last measured: which way is out from the skin there.</summary>
	public Vector3 LastNormal { get; private set; } = Vector3.Up;

	/// <summary>How many points it keeps.</summary>
	public int Count => _x.Length;

	/// <summary>How far a point past the grid is taken to be (far out): the grid reaches this far past the skin.</summary>
	public float Reach => Rings * Cell;

	/// <summary>Whether it is built: until then it can't be asked anything.</summary>
	public bool Ready => _stage >= 4;

	/// <param name="groups">The body groups shown (the renderer's mask): meshes outside them aren't skin.</param>
	public PicassoBodySurface( Model model, PicassoBodyVolume part, ulong groups )
	{
		_model = model;
		_part = part;
		_groups = groups;
	}

	/// <summary>Runs the next share of building it (one call a frame) until <see cref="Ready"/>.</summary>
	public void Build()
	{
		if ( _stage == 0 )
		{
			if ( !FindSkin() ) return;
		}
		else if ( _stage == 1 )
		{
			if ( !FaceNormals() ) return;
		}
		else if ( _stage == 2 ) Keep();
		else if ( _stage == 3 && !Spread() ) return;
		_stage++;
	}

	// The skin's draw calls among the shown meshes, and the skin's vertices in the part. A mesh's eyes or mouth may be
	// draw calls of their own in it (the citizen's head). Draw calls follow one another in the indices (their StartIndex
	// isn't always set), and the indices name vertices of the whole list (as PicassoBodyMesh reads them for paint).
	// The first call finds the draw calls; each after it tests the next IndicesAStep indices; true once all are
	bool FindSkin()
	{
		if ( _vertices is null )
		{
			_vertices = _model.GetVertices();
			_indices = _model.GetIndices();
			_callFirst = new List<int>();
			_callEnd = new List<int>();
			var indexAt = 0;
			foreach ( var mesh in _model.MeshInfo.Meshes )
			{
				if ( (mesh.LodMask & 1) == 0 ) continue;
				var shown = (mesh.MeshGroupMask & _groups) != 0;
				foreach ( var call in mesh.DrawCalls )
				{
					if ( shown && IsSkin( call.Material ) )
					{
						_callFirst.Add( indexAt );
						_callEnd.Add( Math.Min( indexAt + call.Indices, _indices.Length ) );
					}
					indexAt += call.Indices;
				}
			}
			_tested = new byte[_vertices.Length];
			_inPart = new List<int>();
			StartPass();
			return false;
		}

		// Each vertex tested once (1 in, 2 out), against the part's ellipsoid, grown, in its own directions
		var toLocal = _part.Turn.Inverse;
		var centre = _part.Centre;
		var reachX = 1f / (_part.Half.x * Grown);
		var reachY = 1f / (_part.Half.y * Grown);
		var reachZ = 1f / (_part.Half.z * Grown);
		var tested = _tested;
		var left = IndicesAStep;
		while ( _call < _callFirst.Count && left > 0 )
		{
			var first = _at;
			var end = Math.Min( _callEnd[_call], first + left );
			for ( int i = first; i < end; i++ )
			{
				var v = (int)_indices[i];
				if ( v >= tested.Length || tested[v] != 0 ) continue;
				var local = toLocal * (_vertices[v].Position - centre);
				var x = local.x * reachX;
				var y = local.y * reachY;
				var z = local.z * reachZ;
				var isIn = x * x + y * y + z * z <= 1f;
				tested[v] = isIn ? (byte)1 : (byte)2;
				if ( isIn ) _inPart.Add( v );
			}
			Advance( end );
			left -= Math.Max( 1, end - first );
		}
		if ( _call < _callFirst.Count ) return false;

		_tested = null;
		_isPart = new bool[_vertices.Length];
		for ( int k = 0; k < _inPart.Count; k++ ) _isPart[_inPart[k]] = true;
		return true;
	}

	// Back to the first skin draw call's first index
	void StartPass()
	{
		_call = 0;
		_at = _callFirst.Count > 0 ? _callFirst[0] : 0;
	}

	// The pass has read up to index <paramref name="end"/>: at its draw call's end, on to the next one
	void Advance( int end )
	{
		_at = end;
		if ( _at < _callEnd[_call] ) return;
		_call++;
		if ( _call < _callFirst.Count ) _at = _callFirst[_call];
	}

	// The part's skin vertices' normals: the faces round each, weighted by size; IndicesAStep indices a call, true once
	// every skin triangle is in
	bool FaceNormals()
	{
		if ( _sumX is null )
		{
			_sumX = new float[_vertices.Length];
			_sumY = new float[_vertices.Length];
			_sumZ = new float[_vertices.Length];
			StartPass();
		}

		var inPart = _isPart;
		var length = _vertices.Length;
		var left = IndicesAStep;
		while ( _call < _callFirst.Count && left > 0 )
		{
			var first = _at;
			// Whole triangles only: a share ends on a triangle's last index (or the draw call's end)
			var end = Math.Min( _callEnd[_call], first + left );
			if ( end < _callEnd[_call] ) end = first + (end - first) / 3 * 3;
			if ( end == first )
			{
				// Less than a triangle of this call's share left: the next call goes on from here
				if ( first + 3 <= _callEnd[_call] ) break;
				end = _callEnd[_call];
			}
			for ( int i = first; i + 2 < end; i += 3 )
			{
				var a = (int)_indices[i];
				var b = (int)_indices[i + 1];
				var d = (int)_indices[i + 2];
				if ( a >= length || b >= length || d >= length ) continue;
				if ( !inPart[a] && !inPart[b] && !inPart[d] ) continue;

				var pa = _vertices[a].Position;
				var face = Vector3.Cross( _vertices[b].Position - pa, _vertices[d].Position - pa );
				_sumX[a] += face.x; _sumY[a] += face.y; _sumZ[a] += face.z;
				_sumX[b] += face.x; _sumY[b] += face.y; _sumZ[b] += face.z;
				_sumX[d] += face.x; _sumY[d] += face.y; _sumZ[d] += face.z;
			}
			Advance( end );
			left -= Math.Max( 1, end - first );
		}
		if ( _call < _callFirst.Count ) return false;

		_indices = null;
		_isPart = null;
		_callFirst = null;
		_callEnd = null;
		return true;
	}

	// The skin kept: facing out of the part, evenly thinned, filed in the grid
	void Keep()
	{
		// The model's winding decides which way the faces point: a part is round its middle, so most of the skin faces away
		// from it
		var centre = _part.Centre;
		var away = 0;
		var facing = 0;
		for ( int k = 0; k < _inPart.Count; k++ )
		{
			var v = _inPart[k];
			var fromMiddle = _vertices[v].Position - centre;
			var dot = fromMiddle.x * _sumX[v] + fromMiddle.y * _sumY[v] + fromMiddle.z * _sumZ[v];
			if ( dot > 0f ) away++;
			else if ( dot < 0f ) facing++;
		}
		var flip = facing > away ? -1f : 1f;

		// Only the skin facing out: one mesh may hold the mouth's inside, the nostrils and the ears' insides (the human
		// citizen's head), and a point in front of the lips would find the inner lip nearest and seem to be outside
		var outer = new List<int>();
		for ( int k = 0; k < _inPart.Count; k++ )
		{
			var v = _inPart[k];
			var fromMiddle = _vertices[v].Position - centre;
			if ( (fromMiddle.x * _sumX[v] + fromMiddle.y * _sumY[v] + fromMiddle.z * _sumZ[v]) * flip > 0f ) outer.Add( v );
		}

		var step = Math.Max( 1, (outer.Count + MostPoints - 1) / MostPoints );
		var points = new List<Vector3>();
		var normals = new List<Vector3>();
		for ( int k = 0; k < outer.Count; k += step )
		{
			var v = outer[k];
			var normal = new Vector3( _sumX[v], _sumY[v], _sumZ[v] ) * flip;
			if ( normal.LengthSquared < 0.0000001f ) continue;
			points.Add( _vertices[v].Position );
			normals.Add( normal.Normal );
		}
		_vertices = null;
		_inPart = null;
		_sumX = null;
		_sumY = null;
		_sumZ = null;
		File( points, normals );
	}

	// Whether a draw call's material is skin: not eyes or the mouth's inside
	static bool IsSkin( Material material )
	{
		var name = material is not null ? material.ResourceName.ToLowerInvariant() : "";
		return !(name.Contains( "eye" ) || name.Contains( "teeth" ) || name.Contains( "tongue" ) || name.Contains( "mouth" ));
	}

	// The points into flat arrays, and each into its grid cell; the cells with skin queued to spread their stand-ins
	void File( List<Vector3> points, List<Vector3> normals )
	{
		var count = points.Count;
		_x = new float[count];
		_y = new float[count];
		_z = new float[count];
		_nx = new float[count];
		_ny = new float[count];
		_nz = new float[count];

		var low = new Vector3( float.MaxValue, float.MaxValue, float.MaxValue );
		var high = new Vector3( float.MinValue, float.MinValue, float.MinValue );
		for ( int i = 0; i < count; i++ )
		{
			_x[i] = points[i].x;
			_y[i] = points[i].y;
			_z[i] = points[i].z;
			_nx[i] = normals[i].x;
			_ny[i] = normals[i].y;
			_nz[i] = normals[i].z;
			low = Vector3.Min( low, points[i] );
			high = Vector3.Max( high, points[i] );
		}
		if ( count == 0 )
		{
			low = Vector3.Zero;
			high = Vector3.Zero;
		}

		// The grid reaches Rings cells past the skin each way
		var pad = Rings * Cell;
		_left = low.x - pad;
		_back = low.y - pad;
		_bottom = low.z - pad;
		_wide = (int)MathF.Floor( (high.x - low.x + 2f * pad) / Cell ) + 1;
		_deep = (int)MathF.Floor( (high.y - low.y + 2f * pad) / Cell ) + 1;
		_tall = (int)MathF.Floor( (high.z - low.z + 2f * pad) / Cell ) + 1;
		var cells = _wide * _deep * _tall;
		_cells = new List<int>[cells];
		_far = new int[cells];
		for ( int c = 0; c < cells; c++ ) _far[c] = -1;

		_queue = new int[cells * 3];
		_queued = 0;
		for ( int i = 0; i < count; i++ )
		{
			var cell = Index( (int)MathF.Floor( (_x[i] - _left) / Cell ), (int)MathF.Floor( (_y[i] - _back) / Cell ), (int)MathF.Floor( (_z[i] - _bottom) / Cell ) );
			if ( _cells[cell] is null ) _cells[cell] = new List<int>();
			_cells[cell].Add( i );
			if ( _far[cell] >= 0 ) continue;
			_far[cell] = i;
			_queue[_queued] = cell;
			_queued++;
		}
	}

	// Each empty cell takes a stand-in from its neighbours, spreading out from the skin a ring at a time; a cell already
	// given one takes a neighbour's instead when that skin point is nearer its middle (and passes it on), so a stand-in
	// is close to the nearest skin, not merely the first to arrive. At most MostSpread cells a call; true once done
	bool Spread()
	{
		var queue = _queue;
		var layer = _deep * _tall;
		var tall = _tall;
		var left = MostSpread;
		while ( _spread < _queued && left > 0 )
		{
			var cell = queue[_spread];
			_spread++;
			left--;
			var stand = _far[cell];
			var x = cell / layer;
			var y = cell / tall % _deep;
			var z = cell % tall;
			if ( x > 0 ) _queued = Offer( cell - layer, x - 1, y, z, stand, _queued );
			if ( x < _wide - 1 ) _queued = Offer( cell + layer, x + 1, y, z, stand, _queued );
			if ( y > 0 ) _queued = Offer( cell - tall, x, y - 1, z, stand, _queued );
			if ( y < _deep - 1 ) _queued = Offer( cell + tall, x, y + 1, z, stand, _queued );
			if ( z > 0 ) _queued = Offer( cell - 1, x, y, z - 1, stand, _queued );
			if ( z < tall - 1 ) _queued = Offer( cell + 1, x, y, z + 1, stand, _queued );
		}
		if ( _spread < _queued ) return false;
		_queue = null;
		return true;
	}

	// Gives cell (<paramref name="x"/>, <paramref name="y"/>, <paramref name="z"/>) the skin point
	// <paramref name="stand"/> when it has none or a further one, queued to pass it on (while the queue has room)
	int Offer( int cell, int x, int y, int z, int stand, int tail )
	{
		var had = _far[cell];
		if ( had == stand ) return tail;
		if ( had >= 0 )
		{
			var mx = _left + (x + 0.5f) * Cell;
			var my = _back + (y + 0.5f) * Cell;
			var mz = _bottom + (z + 0.5f) * Cell;
			var hx = _x[had] - mx;
			var hy = _y[had] - my;
			var hz = _z[had] - mz;
			var sx = _x[stand] - mx;
			var sy = _y[stand] - my;
			var sz = _z[stand] - mz;
			if ( sx * sx + sy * sy + sz * sz >= hx * hx + hy * hy + hz * hz ) return tail;
		}
		_far[cell] = stand;
		if ( tail >= _queue.Length ) return tail;
		_queue[tail] = cell;
		return tail + 1;
	}

	/// <summary>Skin point <paramref name="index"/> (of <see cref="Count"/>), in the model's space.</summary>
	public Vector3 PointAt( int index ) => new Vector3( _x[index], _y[index], _z[index] );

	int Index( int x, int y, int z ) => (x * _deep + y) * _tall + z;

	/// <summary>Whether <see cref="Distance"/> last found skin within reach (else it answered with the far value).</summary>
	public bool LastFound { get; private set; }

	/// <summary>
	/// What the last <see cref="Distance"/> cost, in skin points compared (its cells counted as <c>LookupCost</c> more): a
	/// lookup on a dense skin (a skeleton's neck packs hundreds of points round a cell) costs many times a human's, so
	/// auto-fit budgets its frame by this instead of by lookups.
	/// </summary>
	public int LastCost { get; private set; }

	// A lookup's own work (its 27 cells), in skin points compared: measured ~1.8k instructions against ~73 a point
	const int LookupCost = 25;

	/// <summary>
	/// How far <paramref name="point"/> is from the skin, signed: more than 0 outside, less inside. Near the skin (a
	/// skin point in the cells round it) it is measured to the plane of the nearest skin point. Further off, straight to
	/// its cell's stand-in (a skin point near it, worked out when filed), and inside only when that point's normal and
	/// the line from the part's middle through it both say so: a stand-in isn't always the nearest point (by the nape it
	/// can be on the shoulder), and either test alone read a beanie's edges as inches inside. An item sunk into the skin
	/// always has points within an inch of it, which are measured exactly.
	/// <see cref="LastNormal"/> is the way out from the skin there (how the distance grows with a move): the skin point's
	/// normal near it, the line to it further off. Past the grid, the point is taken to be far out (+<see cref="Reach"/>).
	/// </summary>
	public float Distance( Vector3 point )
	{
		_px = point.x;
		_py = point.y;
		_pz = point.z;
		_cx = (int)MathF.Floor( (_px - _left) / Cell );
		_cy = (int)MathF.Floor( (_py - _back) / Cell );
		_cz = (int)MathF.Floor( (_pz - _bottom) / Cell );

		var inGrid = _cx >= 0 && _cx < _wide && _cy >= 0 && _cy < _deep && _cz >= 0 && _cz < _tall;
		_visited = 0;
		var nearest = inGrid ? Nearest() : -1;
		LastCost = LookupCost + _visited;
		var near = nearest >= 0;
		if ( !near && inGrid ) nearest = _far[Index( _cx, _cy, _cz )];
		LastFound = nearest >= 0;
		if ( nearest < 0 )
		{
			var outward = point - _part.Centre;
			LastNormal = outward.LengthSquared > 0.0001f ? outward.Normal : Vector3.Up;
			return Reach;
		}

		var nx = _nx[nearest];
		var ny = _ny[nearest];
		var nz = _nz[nearest];
		LastNormal = new Vector3( nx, ny, nz );
		var dx = _px - _x[nearest];
		var dy = _py - _y[nearest];
		var dz = _pz - _z[nearest];
		var across = dx * nx + dy * ny + dz * nz;
		if ( near ) return across;
		var straight = MathF.Sqrt( dx * dx + dy * dy + dz * dz );
		if ( straight < 0.0001f ) return 0f;
		var middle = _part.Centre;
		var beyond = across >= 0f || (_x[nearest] - middle.x) * dx + (_y[nearest] - middle.y) * dy + (_z[nearest] - middle.z) * dz >= 0f;
		var side = beyond ? 1f / straight : -1f / straight;
		LastNormal = new Vector3( dx * side, dy * side, dz * side );
		return beyond ? straight : -straight;
	}

	// The point being measured, and its cell
	float _px;
	float _py;
	float _pz;
	int _cx;
	int _cy;
	int _cz;
	// The skin points the lookup compared
	int _visited;

	// The nearest skin point within a cell's width of the point being measured, looked for in its cell and those round
	// it, or -1
	int Nearest()
	{
		var best = Cell * Cell;
		var nearest = -1;
		var x0 = Math.Max( _cx - 1, 0 );
		var x1 = Math.Min( _cx + 1, _wide - 1 );
		var y0 = Math.Max( _cy - 1, 0 );
		var y1 = Math.Min( _cy + 1, _deep - 1 );
		var z0 = Math.Max( _cz - 1, 0 );
		var z1 = Math.Min( _cz + 1, _tall - 1 );
		for ( int x = x0; x <= x1; x++ )
		{
			for ( int y = y0; y <= y1; y++ )
			{
				for ( int z = z0; z <= z1; z++ )
				{
					var cell = _cells[Index( x, y, z )];
					if ( cell is null ) continue;
					_visited += cell.Count;

					for ( int k = 0; k < cell.Count; k++ )
					{
						var i = cell[k];
						var dx = _px - _x[i];
						var dy = _py - _y[i];
						var dz = _pz - _z[i];
						var distance = dx * dx + dy * dy + dz * dz;
						if ( distance >= best ) continue;
						best = distance;
						nearest = i;
					}
				}
			}
		}
		return nearest;
	}

	/// <summary>How deep the deepest of <paramref name="points"/>, shifted by <paramref name="shift"/>, sinks under the skin (0 or less: clear).</summary>
	public float Deepest( List<Vector3> points, Vector3 shift )
	{
		var deepest = float.MinValue;
		for ( int i = 0; i < points.Count; i++ )
		{
			var depth = -Distance( points[i] + shift );
			if ( depth > deepest ) deepest = depth;
		}
		return deepest;
	}
}
