/// <summary>
/// The parts of an animated one-piece model (a first-person view model: one mesh, no body groups to tell its pieces
/// apart) named after another model of the same item whose parts are known (its boneless world model,
/// <see cref="PicassoItemShape"/>): each triangle goes to the world part whose bounds lie nearest its middle, both
/// models measured in their own bounds (0 to 1 along each axis; inside several, the smallest), so a skin's
/// <c>Part( "Front" )</c> paints the same piece in first person. Then a model of each part alone, in the model's bind
/// pose, drawn riding the model's weapon bone (<see cref="Pivot"/>: <c>weapon_root_children</c>, else
/// <c>weapon_root</c>, else the first). Worked out a stage at a time, like <see cref="PicassoItemShape"/>.
/// </summary>
public sealed class PicassoItemMappedShape
{
	const int VerticesPerStep = 4000;
	const int TrianglesPerStep = 1500;

	const int StageRead = 0;
	const int StageBounds = 1;
	const int StageAssign = 2;
	const int StageBuild = 3;
	const int StageReady = 4;

	Model _model;
	PicassoItemShape _world;
	int _stage = StageRead;
	int _cursor;

	Vertex[] _vertices;
	uint[] _indices;
	int _triangleCount;
	int[] _triangleMaterial;
	List<Material> _materials = new List<Material>();
	Vector3 _min = new Vector3( float.MaxValue, float.MaxValue, float.MaxValue );
	Vector3 _max = new Vector3( float.MinValue, float.MinValue, float.MinValue );

	// The world parts' bounds, each as a share of the world model's (min x, y, z, max x, y, z) and their volumes
	float[] _boxes;
	float[] _volumes;
	List<PicassoItemShapePart> _assigned;

	int[] _map;
	int[] _mapStamp;
	List<Vertex> _buildCorners;
	List<List<int>> _buildLists;
	int _buildAt;

	public PicassoItemMappedShape( Model model, PicassoItemShape world )
	{
		UsedAt = RealTime.Now;
		_model = model;
		_world = world;
		Path = model is null ? "" : model.ResourcePath ?? "";
		Pivot = -1;
	}

	public string Path { get; private set; }

	/// <summary>The world model's shape the parts are named after.</summary>
	public PicassoItemShape World => _world;

	/// <summary>The parts, named as the world model's; a part with no triangles here is left out.</summary>
	public List<PicassoItemShapePart> Parts { get; private set; } = new List<PicassoItemShapePart>();

	public bool Ready => _stage == StageReady;
	public bool Failed { get; private set; }

	/// <summary>When it was last asked for or shown: mapped shapes nobody uses go from <see cref="PicassoItemShapes"/>.</summary>
	public float UsedAt { get; private set; }

	/// <summary>Marks it in use now (whoever keeps it and shows it calls this every frame).</summary>
	public void MarkUsed()
	{
		UsedAt = RealTime.Now;
	}

	/// <summary>The bone the parts ride, and its bind pose in the model's space.</summary>
	public int Pivot { get; private set; }
	public Transform PivotBind { get; private set; }

	public int Stage => _stage;
	public int Cursor => _cursor;

	/// <summary>Works one stage on; true once ready (or failed).</summary>
	public bool Step()
	{
		if ( Ready || Failed ) return true;
		if ( !_world.Ready )
		{
			if ( _world.Failed ) Failed = true;
			if ( Failed ) Release();
			return Failed;
		}

		if ( _stage == StageRead ) Read();
		else if ( _stage == StageBounds ) Bounds();
		else if ( _stage == StageAssign ) Assign();
		else if ( _stage == StageBuild ) Build();
		if ( Ready || Failed ) Release();
		return Ready || Failed;
	}

	void Read()
	{
		if ( _model is null || _model.IsError || _world.Parts.Count == 0 )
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

		var pieceStart = new List<int>();
		var pieceCount = new List<int>();
		var pieceMaterial = new List<int>();
		var triangle = 0;
		foreach ( var mesh in _model.MeshInfo.Meshes )
		{
			if ( (mesh.LodMask & 1) == 0 ) continue;
			var start = triangle;
			foreach ( var call in mesh.DrawCalls )
			{
				pieceStart.Add( start );
				pieceCount.Add( call.Indices / 3 );
				pieceMaterial.Add( MaterialIndex( call.Material ) );
				start += call.Indices / 3;
			}
			triangle += mesh.Triangles;
		}
		_triangleCount = Math.Min( triangle, _indices.Length / 3 );
		_triangleMaterial = new int[_triangleCount];
		if ( _materials.Count == 0 ) _materials.Add( Material.Load( "materials/default.vmat" ) );
		for ( int p = 0; p < pieceStart.Count; p++ )
		{
			var end = Math.Min( pieceStart[p] + pieceCount[p], _triangleCount );
			var material = Math.Max( 0, pieceMaterial[p] );
			for ( int t = pieceStart[p]; t < end; t++ ) _triangleMaterial[t] = material;
		}

		// The world parts' boxes as shares of the world model's whole box
		var parts = _world.Parts;
		var lo = new Vector3( float.MaxValue, float.MaxValue, float.MaxValue );
		var hi = new Vector3( float.MinValue, float.MinValue, float.MinValue );
		foreach ( var part in parts )
		{
			lo = new Vector3( MathF.Min( lo.x, part.Min.x ), MathF.Min( lo.y, part.Min.y ), MathF.Min( lo.z, part.Min.z ) );
			hi = new Vector3( MathF.Max( hi.x, part.Max.x ), MathF.Max( hi.y, part.Max.y ), MathF.Max( hi.z, part.Max.z ) );
		}
		var span = hi - lo;
		_boxes = new float[parts.Count * 6];
		_volumes = new float[parts.Count];
		for ( int i = 0; i < parts.Count; i++ )
		{
			var a = Share( parts[i].Min, lo, span );
			var b = Share( parts[i].Max, lo, span );
			_boxes[i * 6] = a.x;
			_boxes[i * 6 + 1] = a.y;
			_boxes[i * 6 + 2] = a.z;
			_boxes[i * 6 + 3] = b.x;
			_boxes[i * 6 + 4] = b.y;
			_boxes[i * 6 + 5] = b.z;
			_volumes[i] = (b.x - a.x) * (b.y - a.y) * (b.z - a.z);
		}

		var bones = _model.Bones;
		var pivot = bones.HasBone( "weapon_root_children" ) ? bones.GetBone( "weapon_root_children" ) : bones.HasBone( "weapon_root" ) ? bones.GetBone( "weapon_root" ) : null;
		Pivot = pivot is not null ? pivot.Index : 0;
		PivotBind = _model.BoneCount > 0 ? _model.GetBoneTransform( Pivot ) : new Transform( Vector3.Zero );

		_assigned = new List<PicassoItemShapePart>();
		foreach ( var world in parts )
		{
			var made = new PicassoItemShapePart();
			made.Name = world.Name;
			made.Mask = ulong.MaxValue;
			_assigned.Add( made );
		}

		_stage = StageBounds;
		_cursor = 0;
	}

	int MaterialIndex( Material material )
	{
		if ( material is null ) return -1;
		var path = material.ResourcePath ?? material.Name;
		for ( int i = 0; i < _materials.Count; i++ )
			if ( (_materials[i].ResourcePath ?? _materials[i].Name) == path ) return i;
		_materials.Add( material );
		return _materials.Count - 1;
	}

	// The bounds of the vertices the triangles use
	void Bounds()
	{
		var end = Math.Min( _cursor + VerticesPerStep, _vertices.Length );
		var x0 = _min.x;
		var y0 = _min.y;
		var z0 = _min.z;
		var x1 = _max.x;
		var y1 = _max.y;
		var z1 = _max.z;
		for ( int v = _cursor; v < end; v++ )
		{
			var p = _vertices[v].Position;
			x0 = MathF.Min( x0, p.x );
			y0 = MathF.Min( y0, p.y );
			z0 = MathF.Min( z0, p.z );
			x1 = MathF.Max( x1, p.x );
			y1 = MathF.Max( y1, p.y );
			z1 = MathF.Max( z1, p.z );
		}
		_min = new Vector3( x0, y0, z0 );
		_max = new Vector3( x1, y1, z1 );
		_cursor = end;
		if ( _cursor < _vertices.Length ) return;
		_stage = StageAssign;
		_cursor = 0;
	}

	// Each triangle to the world part nearest its middle, both as shares of their model's bounds
	void Assign()
	{
		var span = _max - _min;
		var count = _volumes.Length;
		var end = Math.Min( _cursor + TrianglesPerStep, _triangleCount );
		for ( int t = _cursor; t < end; t++ )
		{
			var a = Corner( t, 0 );
			var b = Corner( t, 1 );
			var c = Corner( t, 2 );
			if ( a < 0 || b < 0 || c < 0 ) continue;
			var middle = Share( (_vertices[a].Position + _vertices[b].Position + _vertices[c].Position) / 3f, _min, span );
			var best = 0;
			var bestDistance = float.MaxValue;
			var bestVolume = float.MaxValue;
			for ( int p = 0; p < count; p++ )
			{
				var o = p * 6;
				var dx = MathF.Max( 0f, MathF.Max( _boxes[o] - middle.x, middle.x - _boxes[o + 3] ) );
				var dy = MathF.Max( 0f, MathF.Max( _boxes[o + 1] - middle.y, middle.y - _boxes[o + 4] ) );
				var dz = MathF.Max( 0f, MathF.Max( _boxes[o + 2] - middle.z, middle.z - _boxes[o + 5] ) );
				var distance = dx * dx + dy * dy + dz * dz;
				if ( distance > bestDistance || (distance == bestDistance && _volumes[p] >= bestVolume) ) continue;
				best = p;
				bestDistance = distance;
				bestVolume = _volumes[p];
			}
			_assigned[best].Triangles.Add( t );
		}
		_cursor = end;
		if ( _cursor < _triangleCount ) return;

		foreach ( var part in _assigned )
		{
			if ( part.Triangles.Count == 0 ) continue;
			part.Min = _min;
			part.Max = _max;
			Parts.Add( part );
		}
		_assigned = null;

		_map = new int[_vertices.Length];
		_mapStamp = new int[_vertices.Length];
		_stage = Parts.Count > 0 ? StageBuild : StageReady;
		_cursor = 0;
		_buildAt = 0;
	}

	// One part's model over a few steps: its triangles with their own materials, only the corners it uses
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
			var a = Corner( t, 0 );
			var b = Corner( t, 1 );
			var c = Corner( t, 2 );
			if ( a < 0 || b < 0 || c < 0 ) continue;
			var m = _triangleMaterial[t];
			if ( _buildLists[m] is null ) _buildLists[m] = new List<int>();
			var list = _buildLists[m];
			list.Add( Mapped( a, stamp ) );
			list.Add( Mapped( b, stamp ) );
			list.Add( Mapped( c, stamp ) );
		}
		_buildAt = end;
		if ( _buildAt < part.Triangles.Count ) return;

		var builder = new ModelBuilder();
		var bounds = new BBox( _min, _max );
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
			if ( part.Material is null ) part.Material = _materials[m];
			meshes++;
		}
		if ( meshes > 0 ) part.Model = builder.Create();
		_buildCorners = null;
		_buildLists = null;
		_buildAt = 0;

		_cursor++;
		if ( _cursor < Parts.Count ) return;
		_stage = StageReady;
	}

	// Lets go of the model's vertex and index copies and everything worked out on the way, once ready or failed: only the
	// parts' names, models and the pivot are read after
	void Release()
	{
		_model = null;
		_vertices = null;
		_indices = null;
		_triangleMaterial = null;
		_materials = null;
		_boxes = null;
		_volumes = null;
		_assigned = null;
		_map = null;
		_mapStamp = null;
		_buildCorners = null;
		_buildLists = null;
		foreach ( var part in Parts ) part.Triangles = new List<int>();
	}

	int Mapped( int vertex, int stamp )
	{
		if ( _mapStamp[vertex] != stamp )
		{
			_mapStamp[vertex] = stamp;
			_map[vertex] = _buildCorners.Count;
			_buildCorners.Add( _vertices[vertex] );
		}
		return _map[vertex];
	}

	int Corner( int t, int k )
	{
		var vertex = (int)_indices[t * 3 + k];
		return vertex < _vertices.Length ? vertex : -1;
	}

	static Vector3 Share( Vector3 p, Vector3 min, Vector3 span ) => new Vector3(
		span.x > 0f ? (p.x - min.x) / span.x : 0.5f,
		span.y > 0f ? (p.y - min.y) / span.y : 0.5f,
		span.z > 0f ? (p.z - min.z) / span.z : 0.5f );
}
