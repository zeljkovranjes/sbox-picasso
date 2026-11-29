/// <summary>
/// The points of an item model auto-fit tests (see <see cref="PicassoCosmeticRack"/>): the vertices its triangles use
/// (most detailed level only; a model may carry stray vertices no triangle uses: the human beanie has one inside the
/// skull, which read as the beanie sunk 3" in), at most <c>MostPoints</c> of them, evenly spread, in its own space.
/// Read once per model for every rack (see <see cref="PicassoCosmeticShapes"/>), a share a call (<see cref="Build"/>,
/// one call a frame): a dense item (a chain of thousands of links) has more indices than a frame's script budget reads.
/// </summary>
public sealed class PicassoCosmeticPoints
{
	// The most of an item's vertices auto-fit tests: plenty to keep a hat's band off a head, few enough to test each frame
	const int MostPoints = 160;
	// At most this many indices or vertices are read a call
	const int AStep = 30000;

	Model _model;
	// While it is read: the model's data, which vertices the triangles use and how many, where the pass is, and every
	// how many used vertices one is kept
	Vertex[] _vertices;
	uint[] _indices;
	bool[] _used;
	int _count;
	int _at;
	int _stage;
	int _seen;
	int _step;

	public PicassoCosmeticPoints( Model model )
	{
		_model = model;
	}

	/// <summary>The points, once <see cref="Ready"/>; shared, never changed.</summary>
	public List<Vector3> Points { get; private set; } = new List<Vector3>();

	/// <summary>Whether they are all read.</summary>
	public bool Ready => _stage >= 3;

	/// <summary>When a rack last asked for them, in seconds (the shapes let go of items no one fits any more).</summary>
	public float Used { get; set; }

	/// <summary>Reads the next share (one call a frame) until <see cref="Ready"/>.</summary>
	public void Build()
	{
		var left = AStep;
		while ( _stage < 3 && left > 0 )
		{
			if ( _stage == 0 )
			{
				_vertices = _model.GetVertices();
				_indices = _model.GetIndices();
				_used = new bool[_vertices.Length];
				_at = 0;
				_stage = 1;
				continue;
			}

			if ( _stage == 1 )
			{
				// Which vertices the triangles use
				var end = Math.Min( _indices.Length, _at + left );
				var used = _used;
				for ( int i = _at; i < end; i++ )
				{
					var v = (int)_indices[i];
					if ( v >= used.Length || used[v] ) continue;
					used[v] = true;
					_count++;
				}
				left -= Math.Max( 1, end - _at );
				_at = end;
				if ( _at < _indices.Length ) continue;
				_indices = null;
				_step = Math.Max( 1, _count / MostPoints );
				_at = 0;
				_stage = 2;
				continue;
			}

			// Every step-th used vertex kept
			var last = Math.Min( _vertices.Length, _at + left );
			for ( int v = _at; v < last; v++ )
			{
				if ( !_used[v] ) continue;
				if ( _seen++ % _step == 0 ) Points.Add( _vertices[v].Position );
			}
			left -= Math.Max( 1, last - _at );
			_at = last;
			if ( _at < _vertices.Length ) continue;
			_vertices = null;
			_used = null;
			_stage = 3;
		}
	}
}
