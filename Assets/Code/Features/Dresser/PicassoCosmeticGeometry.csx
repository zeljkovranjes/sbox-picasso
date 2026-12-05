/// <summary>
/// An item model's most detailed level split by part, for showing a pinned item of several materials with each part's
/// own material (see <see cref="Make"/>): each mesh's vertices, and each draw call's triangles with its material.
/// GetVertices and GetIndices are that level's meshes one after another, a mesh's draw calls follow one another in the
/// indices (their StartIndex isn't always set), and indices count from the mesh's first vertex. Read once per model for
/// every rack (see <see cref="PicassoCosmeticShapes"/>), a share a call (<see cref="Build"/>): a dense item has more
/// vertices and indices than a frame's script budget copies. Before, every paint change copied the whole level again.
/// </summary>
public sealed class PicassoCosmeticGeometry
{
	// At most this many vertices and indices are copied a call
	const int AStep = 60000;

	Model _model;
	// Each mesh's vertices
	List<List<Vertex>> _corners = new List<List<Vertex>>();
	// Each piece (a draw call with triangles, of a mesh with vertices): its mesh, its material's name and the material,
	// and its triangles
	List<int> _pieceMesh = new List<int>();
	List<string> _pieceName = new List<string>();
	List<Material> _pieceMaterial = new List<Material>();
	List<List<int>> _pieceTriangles = new List<List<int>>();
	// While it is read: the model's data, what is left to copy (each mesh's vertex range, then each piece's index
	// range), and where the copy is
	Vertex[] _vertices;
	uint[] _indices;
	List<int> _meshFrom = new List<int>();
	List<int> _meshTo = new List<int>();
	List<int> _pieceFrom = new List<int>();
	List<int> _pieceTo = new List<int>();
	int _stage;
	int _job;
	int _at;

	public PicassoCosmeticGeometry( Model model )
	{
		_model = model;
	}

	/// <summary>Whether it is all read.</summary>
	public bool Ready => _stage >= 3;

	/// <summary>When it was last used, in seconds (the shapes let go of models not painted for a while).</summary>
	public float Used { get; set; }

	/// <summary>Reads the next share (one call a frame) until <see cref="Ready"/>.</summary>
	public void Build()
	{
		var left = AStep;
		while ( _stage < 3 && left > 0 )
		{
			if ( _stage == 0 )
			{
				Plan();
				left -= 1000;
				continue;
			}

			var vertices = _stage == 1;
			var count = vertices ? _meshFrom.Count : _pieceFrom.Count;
			if ( _job >= count )
			{
				_stage++;
				_job = 0;
				_at = -1;
				continue;
			}

			var from = vertices ? _meshFrom[_job] : _pieceFrom[_job];
			var to = vertices ? _meshTo[_job] : _pieceTo[_job];
			if ( _at < from ) _at = from;
			var end = Math.Min( to, _at + left );
			if ( vertices )
			{
				var corners = _corners[_job];
				for ( int v = _at; v < end; v++ ) corners.Add( _vertices[v] );
			}
			else
			{
				var triangles = _pieceTriangles[_job];
				for ( int i = _at; i < end; i++ ) triangles.Add( (int)_indices[i] );
			}
			left -= Math.Max( 1, end - _at );
			_at = end;
			if ( _at < to ) continue;
			_job++;
			_at = -1;
		}
		if ( _stage < 3 ) return;
		_vertices = null;
		_indices = null;
		_meshFrom = null;
		_meshTo = null;
		_pieceFrom = null;
		_pieceTo = null;
	}

	// What to copy: each shown mesh's vertices and each of its draw calls' indices; a draw call without triangles, or of a
	// mesh without vertices, makes no piece
	void Plan()
	{
		_vertices = _model.GetVertices();
		_indices = _model.GetIndices();
		var vertexStart = 0;
		var indexStart = 0;
		foreach ( var mesh in _model.MeshInfo.Meshes )
		{
			if ( (mesh.LodMask & 1) == 0 ) continue;

			var end = Math.Min( vertexStart + mesh.Vertices, _vertices.Length );
			var meshIndex = _corners.Count;
			_corners.Add( new List<Vertex>( Math.Max( 0, end - vertexStart ) ) );
			_meshFrom.Add( vertexStart );
			_meshTo.Add( Math.Max( vertexStart, end ) );

			var first = indexStart;
			foreach ( var call in mesh.DrawCalls )
			{
				var last = Math.Min( first + call.Indices, _indices.Length );
				if ( end > vertexStart && last > first )
				{
					_pieceMesh.Add( meshIndex );
					_pieceName.Add( call.Material is not null ? call.Material.ResourceName : "" );
					_pieceMaterial.Add( call.Material );
					_pieceTriangles.Add( new List<int>( last - first ) );
					_pieceFrom.Add( first );
					_pieceTo.Add( last );
				}
				first += call.Indices;
			}
			vertexStart += mesh.Vertices;
			indexStart += mesh.Triangles * 3;
		}
		_job = 0;
		_at = -1;
		_stage = 1;
	}

	/// <summary>
	/// A copy of the model, its most detailed level only, each part (draw call) a mesh with the material
	/// <paramref name="shown"/> has for it by <paramref name="materials"/> (its name there), else its own; a part
	/// <paramref name="hidden"/> marks is left out. Once <see cref="Ready"/>.
	/// </summary>
	public Model Make( List<string> materials, List<Material> shown, List<bool> hidden, BBox bounds )
	{
		var builder = new ModelBuilder();
		for ( int p = 0; p < _pieceMesh.Count; p++ )
		{
			var part = materials.IndexOf( _pieceName[p] );
			if ( part >= 0 && part < hidden.Count && hidden[part] ) continue;
			var material = part >= 0 ? shown[part] : _pieceMaterial[p];
			var corners = _corners[_pieceMesh[p]];
			var triangles = _pieceTriangles[p];

			var piece = new Mesh( material );
			piece.CreateVertexBuffer<Vertex>( corners.Count, Vertex.Layout, corners );
			piece.CreateIndexBuffer( triangles.Count, triangles );
			piece.Bounds = bounds;
			builder.AddMesh( piece );
		}
		return builder.Create();
	}
}
