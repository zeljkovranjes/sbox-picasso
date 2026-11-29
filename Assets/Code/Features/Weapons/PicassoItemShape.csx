/// <summary>
/// An item model's parts, worked out from its most detailed level (<c>GetVertices</c>/<c>GetIndices</c>: those meshes one
/// after another, indices counting from the first vertex of all of them, each mesh's draw calls following one another):
/// - a model of several meshes or materials: a part per mesh (per material where a mesh has several), named after it
///   ("Magazine", "Carryhandle"), the main mesh "Body"; pieces with the same name are one part;
/// - a model of one piece (the physgun, the crowbar): its islands (triangles joined through shared corners, corners
///   welded by position), the largest ones (each at least 3% of the triangles, 10 at most) as parts and every smaller
///   island added to the part it lies nearest; named by where they sit ("Body", "Front top", "Grip").
/// Then a model of each part alone (its own materials) for drawing it on its own and outlining it. Worked out a stage at
/// a time (<see cref="Step"/>, a few thousand vertices or triangles each), so no frame runs out of instructions. Once
/// ready it keeps only what drawing and picking use (the parts, and each triangle's part, corners, bounding sphere and
/// texture coordinates): the model's vertex and index copies and everything worked out on the way are let go.
/// </summary>
public sealed class PicassoItemShape
{
	// A few thousand vertices or triangles a step keep a frame well inside the instruction budget
	const int VerticesPerStep = 1500;
	const int TrianglesPerStep = 1500;
	const int MaxParts = 10;
	const float SeedShare = 0.03f;
	// Corners closer than a hundredth of an inch are one
	const float WeldUnits = 100f;
	const long WeldOffset = 1048576L;
	// A part's model sits this far (inches) out along its normals: the item draws a coarser level of detail from a
	// distance, which would otherwise hide patches of the paint drawn over it (proved on a beanie: 0.4 toward the camera
	// showed the whole stroke)
	const float PartLift = 0.2f;

	const int StageRead = 0;
	const int StageWeld = 1;
	const int StageJoin = 2;
	const int StageIslands = 3;
	const int StageGroup = 4;
	const int StageLists = 5;
	const int StageBuild = 6;
	const int StageReady = 7;

	PicassoItemPartNames _names = new PicassoItemPartNames();
	Model _model;
	int _stage = StageRead;
	int _cursor;

	Vertex[] _vertices;
	uint[] _indices;
	int _triangleCount;
	int[] _trianglePart;
	int[] _triangleMaterial;
	List<Material> _materials = new List<Material>();

	// Islands of a one-piece model
	Dictionary<long, int> _weldIds;
	int[] _weld;
	int[] _parent;
	int[] _rootIsland;
	int[] _triangleIsland;
	List<int> _islandCount = new List<int>();
	List<Vector3> _islandMin = new List<Vector3>();
	List<Vector3> _islandMax = new List<Vector3>();
	ulong _pieceMask;

	// Building part models: the vertex each model vertex came from, stamped per part
	int[] _map;
	int[] _mapStamp;
	List<Vertex> _buildCorners;
	List<List<int>> _buildLists;
	int _buildAt;

	// Per triangle, for picking: its corners (9 numbers) and bounding sphere (middle and radius squared), and its corners'
	// texture coordinates (6 numbers)
	float[] _corners;
	float[] _spheres;
	float[] _uvs;

	public PicassoItemShape( Model model )
	{
		UsedAt = RealTime.Now;
		_model = model;
		Path = model is null ? "" : model.ResourcePath ?? "";
	}

	/// <summary>The model's path: the item's key.</summary>
	public string Path { get; private set; }

	public List<PicassoItemShapePart> Parts { get; private set; } = new List<PicassoItemShapePart>();

	/// <summary>Whether every part and its model is ready.</summary>
	public bool Ready => _stage == StageReady;

	/// <summary>Whether the model couldn't be read (no vertex data): it has no parts.</summary>
	public bool Failed { get; private set; }

	/// <summary>When it was last asked for or shown (<see cref="RealTime.Now"/>): shapes nobody uses go from <see cref="PicassoItemShapes"/>.</summary>
	public float UsedAt { get; private set; }

	/// <summary>Marks it in use now (whoever keeps it and shows it calls this every frame).</summary>
	public void MarkUsed()
	{
		UsedAt = RealTime.Now;
	}

	/// <summary>The stage it is at (0 read … 7 ready), and where in it: for checks.</summary>
	public int Stage => _stage;
	public int Cursor => _cursor;

	/// <summary>The index of the part called <paramref name="name"/>, or -1.</summary>
	public int IndexOf( string name )
	{
		for ( int i = 0; i < Parts.Count; i++ )
			if ( Parts[i].Name == name ) return i;
		return -1;
	}

	/// <summary>Works one stage on; true once ready (or failed).</summary>
	public bool Step()
	{
		if ( Ready || Failed ) return true;

		if ( _stage == StageRead ) Read();
		else if ( _stage == StageWeld ) Weld();
		else if ( _stage == StageJoin ) Join();
		else if ( _stage == StageIslands ) Islands();
		else if ( _stage == StageGroup ) Group();
		else if ( _stage == StageLists ) Lists();
		else if ( _stage == StageBuild ) Build();
		if ( Failed ) Release();
		return Ready || Failed;
	}

	// ---- Pieces

	void Read()
	{
		if ( _model is null || _model.IsError )
		{
			Failed = true;
			return;
		}

		_vertices = _model.GetVertices();
		_indices = _model.GetIndices();
		if ( _vertices is null || _indices is null || _vertices.Length == 0 )
		{
			Failed = true;
			return;
		}

		var file = Path;
		var pieceStart = new List<int>();
		var pieceCount = new List<int>();
		var piecePart = new List<int>();
		var pieceMaterial = new List<int>();
		var taken = new List<string>();
		var triangle = 0;
		var pieces = 0;
		foreach ( var mesh in _model.MeshInfo.Meshes )
		{
			if ( (mesh.LodMask & 1) == 0 ) continue;

			var calls = 0;
			foreach ( var call in mesh.DrawCalls ) calls++;
			var meshName = _names.FromAsset( mesh.Name, file );
			var start = triangle;
			foreach ( var call in mesh.DrawCalls )
			{
				var materialName = call.Material is null ? "" : _names.FromAsset( call.Material.ResourceName, file );
				var name = calls == 1 ? (meshName != "" ? meshName : materialName) : (materialName != "" ? materialName : meshName);
				if ( name == "" ) name = PicassoItemPartNames.Body;

				var part = taken.IndexOf( name );
				if ( part < 0 )
				{
					part = taken.Count;
					taken.Add( name );
					var made = new PicassoItemShapePart();
					made.Name = name;
					made.Material = call.Material;
					Parts.Add( made );
				}
				Parts[part].Mask |= mesh.MeshGroupMask;
				_pieceMask |= mesh.MeshGroupMask;

				pieceStart.Add( start );
				pieceCount.Add( call.Indices / 3 );
				piecePart.Add( part );
				pieceMaterial.Add( MaterialIndex( call.Material ) );
				start += call.Indices / 3;
				pieces++;
			}
			triangle += mesh.Triangles;
		}

		_triangleCount = Math.Min( triangle, _indices.Length / 3 );
		_trianglePart = new int[_triangleCount];
		_triangleMaterial = new int[_triangleCount];
		// A draw call without a material draws with the first one there is
		if ( _materials.Count == 0 ) _materials.Add( Material.Load( "materials/default.vmat" ) );
		for ( int p = 0; p < pieceStart.Count; p++ )
		{
			var end = Math.Min( pieceStart[p] + pieceCount[p], _triangleCount );
			var material = Math.Max( 0, pieceMaterial[p] );
			for ( int t = pieceStart[p]; t < end; t++ )
			{
				_trianglePart[t] = piecePart[p];
				_triangleMaterial[t] = material;
			}
		}

		if ( Parts.Count == 0 || _triangleCount == 0 )
		{
			Failed = true;
			return;
		}

		// One piece: split it into its islands
		_stage = pieces == 1 ? StageWeld : StageLists;
		_cursor = 0;
		if ( _stage == StageWeld )
		{
			_weldIds = new Dictionary<long, int>();
			_weld = new int[_vertices.Length];
		}
	}

	// A material's index in the list of the model's materials (listed once each); -1 for none
	int MaterialIndex( Material material )
	{
		if ( material is null ) return -1;
		var path = material.ResourcePath ?? material.Name;
		for ( int i = 0; i < _materials.Count; i++ )
			if ( (_materials[i].ResourcePath ?? _materials[i].Name) == path ) return i;
		_materials.Add( material );
		return _materials.Count - 1;
	}

	// ---- Islands of a one-piece model

	void Weld()
	{
		var end = Math.Min( _cursor + VerticesPerStep, _vertices.Length );
		for ( int v = _cursor; v < end; v++ )
		{
			var p = _vertices[v].Position;
			var key = ((long)MathF.Round( p.x * WeldUnits ) + WeldOffset)
				| (((long)MathF.Round( p.y * WeldUnits ) + WeldOffset) << 21)
				| (((long)MathF.Round( p.z * WeldUnits ) + WeldOffset) << 42);
			if ( _weldIds.ContainsKey( key ) )
			{
				_weld[v] = _weldIds[key];
				continue;
			}
			var id = _weldIds.Count;
			_weldIds[key] = id;
			_weld[v] = id;
		}
		_cursor = end;
		if ( _cursor < _vertices.Length ) return;

		_parent = new int[_weldIds.Count];
		for ( int i = 0; i < _parent.Length; i++ ) _parent[i] = i;
		_weldIds = null;
		_stage = StageJoin;
		_cursor = 0;
	}

	void Join()
	{
		var end = Math.Min( _cursor + TrianglesPerStep, _triangleCount );
		for ( int t = _cursor; t < end; t++ )
		{
			var a = Corner( t, 0 );
			var b = Corner( t, 1 );
			var c = Corner( t, 2 );
			if ( a < 0 || b < 0 || c < 0 ) continue;
			Union( _weld[a], _weld[b] );
			Union( _weld[a], _weld[c] );
		}
		_cursor = end;
		if ( _cursor < _triangleCount ) return;

		_rootIsland = new int[_parent.Length];
		for ( int i = 0; i < _rootIsland.Length; i++ ) _rootIsland[i] = -1;
		_triangleIsland = new int[_triangleCount];
		_stage = StageIslands;
		_cursor = 0;
	}

	void Islands()
	{
		var end = Math.Min( _cursor + TrianglesPerStep, _triangleCount );
		for ( int t = _cursor; t < end; t++ )
		{
			var a = Corner( t, 0 );
			if ( a < 0 )
			{
				_triangleIsland[t] = 0;
				continue;
			}
			var root = Find( _weld[a] );
			var island = _rootIsland[root];
			if ( island < 0 )
			{
				island = _islandCount.Count;
				_rootIsland[root] = island;
				_islandCount.Add( 0 );
				_islandMin.Add( new Vector3( float.MaxValue, float.MaxValue, float.MaxValue ) );
				_islandMax.Add( new Vector3( float.MinValue, float.MinValue, float.MinValue ) );
			}
			_triangleIsland[t] = island;
			_islandCount[island] = _islandCount[island] + 1;
			var min = _islandMin[island];
			var max = _islandMax[island];
			for ( int k = 0; k < 3; k++ )
			{
				var corner = Corner( t, k );
				if ( corner < 0 ) continue;
				var p = _vertices[corner].Position;
				min = new Vector3( MathF.Min( min.x, p.x ), MathF.Min( min.y, p.y ), MathF.Min( min.z, p.z ) );
				max = new Vector3( MathF.Max( max.x, p.x ), MathF.Max( max.y, p.y ), MathF.Max( max.z, p.z ) );
			}
			_islandMin[island] = min;
			_islandMax[island] = max;
		}
		_cursor = end;
		if ( _cursor < _triangleCount ) return;

		_weld = null;
		_parent = null;
		_rootIsland = null;
		_stage = StageGroup;
	}

	// The largest islands become the parts; each smaller island joins the part whose bounds lie nearest its middle
	void Group()
	{
		var order = new List<int>();
		for ( int i = 0; i < _islandCount.Count; i++ ) order.Add( i );
		var counts = _islandCount;
		order.Sort( ( a, b ) => counts[b].CompareTo( counts[a] ) );

		var seeds = new List<int>();
		var least = _triangleCount * SeedShare;
		for ( int i = 0; i < order.Count && seeds.Count < MaxParts; i++ )
			if ( seeds.Count == 0 || counts[order[i]] >= least ) seeds.Add( order[i] );

		var islandPart = new int[_islandCount.Count];
		var partMin = new List<Vector3>();
		var partMax = new List<Vector3>();
		foreach ( var seed in seeds )
		{
			partMin.Add( _islandMin[seed] );
			partMax.Add( _islandMax[seed] );
		}
		for ( int island = 0; island < _islandCount.Count; island++ )
		{
			var seedAt = seeds.IndexOf( island );
			if ( seedAt >= 0 )
			{
				islandPart[island] = seedAt;
				continue;
			}

			var middle = (_islandMin[island] + _islandMax[island]) * 0.5f;
			var best = 0;
			var bestDistance = float.MaxValue;
			var bestVolume = float.MaxValue;
			for ( int s = 0; s < seeds.Count; s++ )
			{
				var lo = _islandMin[seeds[s]];
				var hi = _islandMax[seeds[s]];
				var dx = MathF.Max( 0f, MathF.Max( lo.x - middle.x, middle.x - hi.x ) );
				var dy = MathF.Max( 0f, MathF.Max( lo.y - middle.y, middle.y - hi.y ) );
				var dz = MathF.Max( 0f, MathF.Max( lo.z - middle.z, middle.z - hi.z ) );
				var distance = dx * dx + dy * dy + dz * dz;
				var size = hi - lo;
				var volume = size.x * size.y * size.z;
				if ( distance > bestDistance || (distance == bestDistance && volume >= bestVolume) ) continue;
				best = s;
				bestDistance = distance;
				bestVolume = volume;
			}
			islandPart[island] = best;
			partMin[best] = Lower( partMin[best], _islandMin[island] );
			partMax[best] = Upper( partMax[best], _islandMax[island] );
		}

		// Named by where they sit in the whole item's bounds: x runs back to front, z bottom to top
		var bounds = _model.Bounds;
		var span = bounds.Maxs - bounds.Mins;
		var material = Parts[0].Material;
		Parts.Clear();
		var taken = new List<string>();
		for ( int s = 0; s < seeds.Count; s++ )
		{
			var middle = (partMin[s] + partMax[s]) * 0.5f;
			var along = span.x > 0f ? (middle.x - bounds.Mins.x) / span.x : 0.5f;
			var up = span.z > 0f ? (middle.z - bounds.Mins.z) / span.z : 0.5f;
			var name = s == 0 ? PicassoItemPartNames.Body : _names.ByPlace( along, up );
			name = _names.Unique( name, taken );
			taken.Add( name );

			var part = new PicassoItemShapePart();
			part.Name = name;
			part.Material = material;
			part.Mask = _pieceMask;
			Parts.Add( part );
		}

		for ( int t = 0; t < _triangleCount; t++ ) _trianglePart[t] = islandPart[_triangleIsland[t]];
		_triangleIsland = null;
		_stage = StageLists;
		_cursor = 0;
	}

	// ---- Parts

	// Each part's triangles and bounds, and each triangle's corners and bounding sphere as plain numbers (for picking)
	void Lists()
	{
		if ( _cursor == 0 )
		{
			foreach ( var part in Parts )
			{
				part.Triangles.Clear();
				part.Min = new Vector3( float.MaxValue, float.MaxValue, float.MaxValue );
				part.Max = new Vector3( float.MinValue, float.MinValue, float.MinValue );
			}
			_corners = new float[_triangleCount * 9];
			_spheres = new float[_triangleCount * 4];
			_uvs = new float[_triangleCount * 6];
		}

		var end = Math.Min( _cursor + TrianglesPerStep, _triangleCount );
		for ( int t = _cursor; t < end; t++ )
		{
			var part = Parts[_trianglePart[t]];
			part.Triangles.Add( t );
			var a = Corner( t, 0 );
			var b = Corner( t, 1 );
			var c = Corner( t, 2 );
			KeepUv( t, 0, a );
			KeepUv( t, 1, b );
			KeepUv( t, 2, c );
			if ( a < 0 || b < 0 || c < 0 ) continue;
			var pa = _vertices[a].Position;
			var pb = _vertices[b].Position;
			var pc = _vertices[c].Position;
			var at = t * 9;
			_corners[at] = pa.x;
			_corners[at + 1] = pa.y;
			_corners[at + 2] = pa.z;
			_corners[at + 3] = pb.x;
			_corners[at + 4] = pb.y;
			_corners[at + 5] = pb.z;
			_corners[at + 6] = pc.x;
			_corners[at + 7] = pc.y;
			_corners[at + 8] = pc.z;

			var middle = (pa + pb + pc) / 3f;
			var radius = MathF.Max( (pa - middle).LengthSquared, MathF.Max( (pb - middle).LengthSquared, (pc - middle).LengthSquared ) );
			_spheres[t * 4] = middle.x;
			_spheres[t * 4 + 1] = middle.y;
			_spheres[t * 4 + 2] = middle.z;
			_spheres[t * 4 + 3] = radius;

			part.Min = Lower( part.Min, Lower( pa, Lower( pb, pc ) ) );
			part.Max = Upper( part.Max, Upper( pa, Upper( pb, pc ) ) );
		}
		_cursor = end;
		if ( _cursor < _triangleCount ) return;

		// Parts no triangle uses go; each triangle's part number follows the parts that stay
		var remap = new int[Parts.Count];
		var kept = 0;
		for ( int i = 0; i < Parts.Count; i++ ) remap[i] = Parts[i].Triangles.Count == 0 ? -1 : kept++;
		if ( kept < Parts.Count )
		{
			for ( int i = Parts.Count - 1; i >= 0; i-- )
				if ( Parts[i].Triangles.Count == 0 ) Parts.RemoveAt( i );
			for ( int t = 0; t < _triangleCount; t++ ) _trianglePart[t] = remap[_trianglePart[t]];
		}
		_map = new int[_vertices.Length];
		_mapStamp = new int[_vertices.Length];
		_stage = StageBuild;
		_cursor = 0;
		_buildAt = 0;
	}

	// One part's model over a few steps: its triangles with their own materials, only the corners it uses; the model is
	// made once all its triangles are in
	void Build()
	{
		var part = Parts[_cursor];
		var stamp = _cursor + 1;
		if ( _buildAt == 0 )
		{
			_buildCorners = new List<Vertex>();
			_buildLists = new List<List<int>>();
			for ( int m = 0; m < _materials.Count; m++ ) _buildLists.Add( null );
		}

		var end = Math.Min( _buildAt + TrianglesPerStep, part.Triangles.Count );
		for ( int i = _buildAt; i < end; i++ )
		{
			var t = part.Triangles[i];
			Chunk( part, i, t );
			var a = Corner( t, 0 );
			var b = Corner( t, 1 );
			var c = Corner( t, 2 );
			if ( a < 0 || b < 0 || c < 0 ) continue;

			var m = _triangleMaterial[t];
			if ( _buildLists[m] is null ) _buildLists[m] = new List<int>();
			var list = _buildLists[m];
			list.Add( Mapped( a, stamp, _buildCorners ) );
			list.Add( Mapped( b, stamp, _buildCorners ) );
			list.Add( Mapped( c, stamp, _buildCorners ) );
		}
		_buildAt = end;
		if ( _buildAt < part.Triangles.Count ) return;

		var builder = new ModelBuilder();
		var bounds = new BBox( part.Min, part.Max );
		var meshes = 0;
		for ( int m = 0; m < _buildLists.Count; m++ )
		{
			var list = _buildLists[m];
			if ( list is null || _buildCorners.Count == 0 ) continue;
			var mesh = new Mesh( _materials[m] );
			mesh.CreateVertexBuffer<Vertex>( _buildCorners.Count, Vertex.Layout, _buildCorners );
			mesh.CreateIndexBuffer( list.Count, list );
			mesh.Bounds = bounds;
			builder.AddMesh( mesh );
			meshes++;
		}
		if ( meshes > 0 ) part.Model = builder.Create();
		_buildCorners = null;
		_buildLists = null;
		_buildAt = 0;
		// Grown a triangle at a time: kept at their size from now on
		part.Triangles = new List<int>( part.Triangles );
		part.Chunks = new List<float>( part.Chunks );

		_cursor++;
		if ( _cursor < Parts.Count ) return;

		_stage = StageReady;
		Release();
	}

	// Lets go of everything but the parts and the per-triangle numbers picking and painting read (once ready or failed)
	void Release()
	{
		_model = null;
		_names = null;
		_vertices = null;
		_indices = null;
		_triangleMaterial = null;
		_materials = null;
		_weldIds = null;
		_weld = null;
		_parent = null;
		_rootIsland = null;
		_triangleIsland = null;
		_islandCount = null;
		_islandMin = null;
		_islandMax = null;
		_map = null;
		_mapStamp = null;
		_buildCorners = null;
		_buildLists = null;
	}

	// Keeps corner k's texture coordinate of triangle t (vertex, -1 past the vertices: none)
	void KeepUv( int t, int k, int vertex )
	{
		var at = t * 6 + k * 2;
		if ( vertex < 0 )
		{
			_uvs[at] = 0f;
			_uvs[at + 1] = 0f;
			return;
		}
		var uv = _vertices[vertex].TexCoord0;
		_uvs[at] = uv.x;
		_uvs[at + 1] = uv.y;
	}

	int Mapped( int vertex, int stamp, List<Vertex> corners )
	{
		if ( _mapStamp[vertex] != stamp )
		{
			_mapStamp[vertex] = stamp;
			_map[vertex] = corners.Count;
			var corner = _vertices[vertex];
			corner.Position = corner.Position + corner.Normal * PartLift;
			corners.Add( corner );
		}
		return _map[vertex];
	}

	// Grows the bounds of the run of triangles holding the i-th triangle of part (t), starting a run every ChunkSize
	void Chunk( PicassoItemShapePart part, int i, int t )
	{
		var chunks = part.Chunks;
		if ( i % ChunkSize == 0 )
		{
			chunks.Add( float.MaxValue );
			chunks.Add( float.MaxValue );
			chunks.Add( float.MaxValue );
			chunks.Add( float.MinValue );
			chunks.Add( float.MinValue );
			chunks.Add( float.MinValue );
		}
		var at = (i / ChunkSize) * 6;
		var c = t * 9;
		for ( int k = 0; k < 9; k += 3 )
		{
			for ( int axis = 0; axis < 3; axis++ )
			{
				var value = _corners[c + k + axis];
				if ( value < chunks[at + axis] ) chunks[at + axis] = value;
				if ( value > chunks[at + 3 + axis] ) chunks[at + 3 + axis] = value;
			}
		}
	}

	// ---- Picking

	/// <summary>Triangles per run whose bounds a ray tests before their triangles.</summary>
	public const int ChunkSize = 32;

	/// <summary>
	/// The index of the part that the ray from <paramref name="from"/> along <paramref name="along"/> (both in the
	/// model's own space) meets first among those <paramref name="bodyGroups"/> shows, or -1 when it misses them.
	/// </summary>
	public int PartAt( Vector3 from, Vector3 along, ulong bodyGroups )
	{
		var hit = HitAt( from, along, bodyGroups );
		return hit is null ? -1 : hit.Part;
	}

	/// <summary>
	/// Where the ray from <paramref name="from"/> along <paramref name="along"/> (both in the model's own space) first
	/// meets a part <paramref name="bodyGroups"/> shows: the part, the triangle, the point and its texture coordinate;
	/// null when it misses them. Tests part bounds, then each run of <see cref="ChunkSize"/> triangles' bounds, then
	/// only those runs' triangles (each first by its bounding sphere): a few tens of thousands of instructions on the
	/// physgun's 27,000 triangles.
	/// </summary>
	public PicassoItemShapeHit HitAt( Vector3 from, Vector3 along, ulong bodyGroups )
	{
		if ( !Ready || _spheres is null ) return null;
		var d = along.Normal;
		var ox = from.x;
		var oy = from.y;
		var oz = from.z;
		var ix = MathF.Abs( d.x ) < 0.000001f ? float.MaxValue : 1f / d.x;
		var iy = MathF.Abs( d.y ) < 0.000001f ? float.MaxValue : 1f / d.y;
		var iz = MathF.Abs( d.z ) < 0.000001f ? float.MaxValue : 1f / d.z;

		var found = -1;
		var foundTriangle = -1;
		var nearest = float.MaxValue;
		for ( int p = 0; p < Parts.Count; p++ )
		{
			var part = Parts[p];
			if ( !part.ShowsWith( bodyGroups ) ) continue;
			var enters = Enters( from, d, part.Min, part.Max );
			if ( enters < 0f || enters >= nearest ) continue;

			var triangles = part.Triangles;
			var chunks = part.Chunks;
			for ( int chunk = 0; chunk * 6 < chunks.Count; chunk++ )
			{
				var b = chunk * 6;
				var t1 = (chunks[b] - ox) * ix;
				var t2 = (chunks[b + 3] - ox) * ix;
				var near = MathF.Min( t1, t2 );
				var far = MathF.Max( t1, t2 );
				t1 = (chunks[b + 1] - oy) * iy;
				t2 = (chunks[b + 4] - oy) * iy;
				near = MathF.Max( near, MathF.Min( t1, t2 ) );
				far = MathF.Min( far, MathF.Max( t1, t2 ) );
				t1 = (chunks[b + 2] - oz) * iz;
				t2 = (chunks[b + 5] - oz) * iz;
				near = MathF.Max( near, MathF.Min( t1, t2 ) );
				far = MathF.Min( far, MathF.Max( t1, t2 ) );
				if ( far < 0f || near > far || near >= nearest ) continue;

				var end = Math.Min( (chunk + 1) * ChunkSize, triangles.Count );
				for ( int i = chunk * ChunkSize; i < end; i++ )
				{
					// Most triangles are rejected by their bounding sphere, a few multiplications each
					var s = triangles[i] * 4;
					var cx = _spheres[s] - ox;
					var cy = _spheres[s + 1] - oy;
					var cz = _spheres[s + 2] - oz;
					var along2 = cx * d.x + cy * d.y + cz * d.z;
					var off = cx * cx + cy * cy + cz * cz - along2 * along2;
					if ( off > _spheres[s + 3] ) continue;

					var distance = Meets( from, d, triangles[i] );
					if ( distance <= 0f || distance >= nearest ) continue;
					nearest = distance;
					found = p;
					foundTriangle = triangles[i];
				}
			}
		}
		if ( found < 0 ) return null;

		var hit = new PicassoItemShapeHit();
		hit.Part = found;
		hit.Triangle = foundTriangle;
		hit.Distance = nearest;
		hit.Point = from + d * nearest;
		hit.Uv = UvAt( foundTriangle, hit.Point );
		return hit;
	}

	/// <summary>Corner <paramref name="corner"/> (0 to 2) of triangle <paramref name="triangle"/>, in the model's space.</summary>
	public Vector3 CornerAt( int triangle, int corner )
	{
		var at = triangle * 9 + corner * 3;
		return new Vector3( _corners[at], _corners[at + 1], _corners[at + 2] );
	}

	/// <summary>The texture coordinate of corner <paramref name="corner"/> of triangle <paramref name="triangle"/> (its first set, as made: it may run past 0 to 1).</summary>
	public Vector2 CornerUv( int triangle, int corner )
	{
		if ( _uvs is null ) return Vector2.Zero;
		var at = triangle * 6 + corner * 2;
		return new Vector2( _uvs[at], _uvs[at + 1] );
	}

	/// <summary>The texture coordinate at <paramref name="point"/> (model space) on triangle <paramref name="triangle"/>.</summary>
	public Vector2 UvAt( int triangle, Vector3 point )
	{
		var weights = PicassoItemTriangles.Weights( point, CornerAt( triangle, 0 ), CornerAt( triangle, 1 ), CornerAt( triangle, 2 ) );
		return PicassoItemTriangles.Uv( weights, CornerUv( triangle, 0 ), CornerUv( triangle, 1 ), CornerUv( triangle, 2 ) );
	}

	/// <summary>The part triangle <paramref name="triangle"/> belongs to (an index into <see cref="Parts"/>), or -1.</summary>
	public int PartOf( int triangle ) => !Ready || triangle < 0 || triangle >= _triangleCount ? -1 : _trianglePart[triangle];

	/// <summary>How many triangles the model has (its most detailed level).</summary>
	public int TriangleCount => _triangleCount;

	/// <summary>How far along the ray it enters the box <paramref name="min"/>–<paramref name="max"/> (0 from inside), or -1 when it misses.</summary>
	public static float Enters( Vector3 from, Vector3 along, Vector3 min, Vector3 max )
	{
		var near = 0f;
		var far = float.MaxValue;
		for ( int axis = 0; axis < 3; axis++ )
		{
			var o = axis == 0 ? from.x : axis == 1 ? from.y : from.z;
			var d = axis == 0 ? along.x : axis == 1 ? along.y : along.z;
			var lo = axis == 0 ? min.x : axis == 1 ? min.y : min.z;
			var hi = axis == 0 ? max.x : axis == 1 ? max.y : max.z;
			if ( MathF.Abs( d ) < 0.000001f )
			{
				if ( o < lo || o > hi ) return -1f;
				continue;
			}
			var t1 = (lo - o) / d;
			var t2 = (hi - o) / d;
			if ( t1 > t2 )
			{
				var swap = t1;
				t1 = t2;
				t2 = swap;
			}
			near = MathF.Max( near, t1 );
			far = MathF.Min( far, t2 );
			if ( near > far ) return -1f;
		}
		return near;
	}

	// How far along the ray it meets triangle t, or -1 when it misses (Möller–Trumbore, both faces)
	float Meets( Vector3 from, Vector3 along, int t )
	{
		var at = t * 9;
		var a = new Vector3( _corners[at], _corners[at + 1], _corners[at + 2] );
		var b = new Vector3( _corners[at + 3], _corners[at + 4], _corners[at + 5] );
		var c = new Vector3( _corners[at + 6], _corners[at + 7], _corners[at + 8] );
		var ab = b - a;
		var ac = c - a;
		var p = Vector3.Cross( along, ac );
		var determinant = Vector3.Dot( ab, p );
		if ( MathF.Abs( determinant ) < 0.0000001f ) return -1f;

		var inverse = 1f / determinant;
		var s = from - a;
		var u = Vector3.Dot( s, p ) * inverse;
		if ( u < 0f || u > 1f ) return -1f;

		var q = Vector3.Cross( s, ab );
		var v = Vector3.Dot( along, q ) * inverse;
		if ( v < 0f || u + v > 1f ) return -1f;

		return Vector3.Dot( ac, q ) * inverse;
	}

	// ---- Helpers

	static Vector3 Lower( Vector3 a, Vector3 b ) => new Vector3( MathF.Min( a.x, b.x ), MathF.Min( a.y, b.y ), MathF.Min( a.z, b.z ) );

	static Vector3 Upper( Vector3 a, Vector3 b ) => new Vector3( MathF.Max( a.x, b.x ), MathF.Max( a.y, b.y ), MathF.Max( a.z, b.z ) );

	// The vertex at corner k of triangle t, or -1 when the index runs past the vertices
	int Corner( int t, int k )
	{
		var vertex = (int)_indices[t * 3 + k];
		return vertex < _vertices.Length ? vertex : -1;
	}

	int Find( int x )
	{
		while ( _parent[x] != x )
		{
			_parent[x] = _parent[_parent[x]];
			x = _parent[x];
		}
		return x;
	}

	void Union( int a, int b )
	{
		var ra = Find( a );
		var rb = Find( b );
		if ( ra != rb ) _parent[rb] = ra;
	}
}
