/// <summary>
/// What is worked out from a <see cref="PicassoFxShape"/> to use it: its outline as segments with their running length
/// (to put sprites evenly or at random along it), and its filled strokes as rows of hatch segments (to draw a fill with
/// lines, and to put sprites inside it). Rebuilt only when the shape's <see cref="PicassoFxShape.Version"/> changes; the
/// lookups allocate nothing.
/// </summary>
public sealed class PicassoFxShapeGeometry
{
	public const int HatchRows = 24;
	public const int MaxHatch = 96;

	PicassoFxShape _shape;
	int _version = -1;
	int _id = -1;

	List<int> _from = new List<int>();
	List<int> _to = new List<int>();
	List<float> _running = new List<float>();
	float[] _crossings = new float[64];

	/// <summary>The whole outline's length.</summary>
	public float Length { get; private set; }

	/// <summary>The hatch segments filling the filled strokes: y, and x from and to, in shape units.</summary>
	public List<float> HatchY { get; set; } = new List<float>();
	public List<float> HatchFrom { get; set; } = new List<float>();
	public List<float> HatchTo { get; set; } = new List<float>();

	/// <summary>The distance between hatch rows, in shape units (0 without a fill): a row as wide as this tiles the fill.</summary>
	public float HatchStep { get; private set; }

	/// <summary>The point last asked for, by <see cref="Along"/> or <see cref="Inside"/>.</summary>
	public float X { get; private set; }
	public float Y { get; private set; }
	public float Z { get; private set; }

	/// <summary>Works out <paramref name="shape"/> unless it is what was worked out last. True when there is anything to use.</summary>
	public bool Use( PicassoFxShape shape )
	{
		if ( shape is null ) return false;
		if ( _shape is not null && _id == shape.Id && _version == shape.Version ) return _running.Count > 0;
		_id = shape.Id;

		_shape = shape;
		shape.Settle();
		_version = shape.Version;
		BuildOutline();
		BuildHatch();
		return _running.Count > 0;
	}

	void BuildOutline()
	{
		_from.Clear();
		_to.Clear();
		_running.Clear();
		Length = 0f;
		for ( int s = 0; s < _shape.StrokeCount; s++ )
		{
			var start = _shape.StrokeStarts[s];
			var end = _shape.StrokeEnd( s );
			for ( int i = start; i + 1 < end; i++ ) Segment( i, i + 1 );
			if ( _shape.StrokeKinds[s] != PicassoFxShape.Open ) Segment( end - 1, start );
		}
	}

	void Segment( int a, int b )
	{
		var dx = _shape.Xs[b] - _shape.Xs[a];
		var dy = _shape.Ys[b] - _shape.Ys[a];
		var dz = _shape.Zs[b] - _shape.Zs[a];
		Length += MathF.Sqrt( dx * dx + dy * dy + dz * dz );
		_from.Add( a );
		_to.Add( b );
		_running.Add( Length );
	}

	/// <summary>Sets <see cref="X"/>, <see cref="Y"/>, <see cref="Z"/> to the point <paramref name="share"/> (0 to 1) of the way along the outline.</summary>
	public void Along( float share )
	{
		if ( _running.Count == 0 )
		{
			X = 0f;
			Y = 0f;
			Z = 0f;
			return;
		}

		var wanted = Math.Clamp( share, 0f, 1f ) * Length;
		var low = 0;
		var high = _running.Count - 1;
		while ( low < high )
		{
			var middle = (low + high) / 2;
			if ( _running[middle] < wanted ) low = middle + 1;
			else high = middle;
		}

		var before = low == 0 ? 0f : _running[low - 1];
		var span = _running[low] - before;
		var f = span > 0f ? (wanted - before) / span : 0f;
		var a = _from[low];
		var b = _to[low];
		X = _shape.Xs[a] + (_shape.Xs[b] - _shape.Xs[a]) * f;
		Y = _shape.Ys[a] + (_shape.Ys[b] - _shape.Ys[a]) * f;
		Z = _shape.Zs[a] + (_shape.Zs[b] - _shape.Zs[a]) * f;
	}

	/// <summary>Sets the point to one inside the filled strokes picked by <paramref name="u"/> and <paramref name="v"/> (0 to 1); on the outline when nothing is filled.</summary>
	public void Inside( float u, float v )
	{
		if ( HatchY.Count == 0 )
		{
			Along( u );
			return;
		}

		var row = Math.Clamp( (int)(u * HatchY.Count), 0, HatchY.Count - 1 );
		X = HatchFrom[row] + (HatchTo[row] - HatchFrom[row]) * v;
		Y = HatchY[row];
		Z = 0f;
	}

	// Rows across the filled strokes' bounds; each row's crossings with their edges, paired, are the inside spans
	void BuildHatch()
	{
		HatchY.Clear();
		HatchStep = 0f;
		HatchFrom.Clear();
		HatchTo.Clear();

		var low = float.MaxValue;
		var high = float.MinValue;
		for ( int s = 0; s < _shape.StrokeCount; s++ )
		{
			if ( _shape.StrokeKinds[s] != PicassoFxShape.Filled ) continue;
			for ( int i = _shape.StrokeStarts[s]; i < _shape.StrokeEnd( s ); i++ )
			{
				low = MathF.Min( low, _shape.Ys[i] );
				high = MathF.Max( high, _shape.Ys[i] );
			}
		}

		if ( high <= low ) return;

		var step = (high - low) / HatchRows;
		HatchStep = step;
		for ( int row = 0; row < HatchRows; row++ )
		{
			var y = low + step * (row + 0.5f);
			var count = Crossings( y );
			for ( int c = 0; c + 1 < count && HatchY.Count < MaxHatch; c += 2 )
			{
				HatchY.Add( y );
				HatchFrom.Add( _crossings[c] );
				HatchTo.Add( _crossings[c + 1] );
			}
		}
	}

	// Where the line at y crosses the filled strokes' edges, sorted; returns how many
	int Crossings( float y )
	{
		var count = 0;
		for ( int s = 0; s < _shape.StrokeCount; s++ )
		{
			if ( _shape.StrokeKinds[s] != PicassoFxShape.Filled ) continue;
			var start = _shape.StrokeStarts[s];
			var end = _shape.StrokeEnd( s );
			for ( int i = start; i < end && count < _crossings.Length; i++ )
			{
				var j = i + 1 < end ? i + 1 : start;
				var ay = _shape.Ys[i];
				var by = _shape.Ys[j];
				if ( (ay > y) == (by > y) ) continue;
				var ax = _shape.Xs[i];
				_crossings[count++] = ax + (y - ay) / (by - ay) * (_shape.Xs[j] - ax);
			}
		}

		for ( int i = 1; i < count; i++ )
		{
			var value = _crossings[i];
			var k = i - 1;
			while ( k >= 0 && _crossings[k] > value )
			{
				_crossings[k + 1] = _crossings[k];
				k--;
			}

			_crossings[k + 1] = value;
		}

		return count;
	}
}
