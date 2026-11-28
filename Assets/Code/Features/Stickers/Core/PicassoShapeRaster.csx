/// <summary>
/// Draws a <see cref="PicassoShape"/> into an anti-aliased <see cref="PicassoShapeMask"/>: a square canvas of
/// <c>size</c> pixels over the sticker units -<c>extent</c> to <c>extent</c> each way. Primitives are filled by signed
/// area accumulation (exact coverage of each pixel by the outlines, as font rasterisers do; outlines turned the same way
/// add up, opposite ones cut holes), operations work on the masks (union the most of the two, intersect the least,
/// subtract the first times what the second leaves), outlines and strokes from a signed distance field
/// (<see cref="PicassoShapeDistance"/>). Done in steps (<see cref="Step"/>, about that many pixels of work) so a game
/// frame never does too much; <see cref="Run"/> does it all.
/// </summary>
public sealed class PicassoShapeRaster
{
	const int TaskLeaf = 0;
	const int TaskCombine = 1;
	const int TaskAround = 2;

	public int Size { get; private set; }
	public float Extent { get; private set; }
	public PicassoShapeMask Mask { get; private set; }
	public bool Done { get; private set; }
	/// <summary>Mistakes met on the way (a path that doesn't read), in plain words.</summary>
	public List<string> Errors { get; private set; } = new List<string>();

	PicassoShapeGeometry _geometry = new PicassoShapeGeometry();
	PicassoShapeStock _stock = new PicassoShapeStock();
	List<PicassoShape> _taskShape = new List<PicassoShape>();
	List<int> _taskKind = new List<int>();
	List<float[]> _taskMatrix = new List<float[]>();
	List<PicassoShapeMask> _stack = new List<PicassoShapeMask>();
	int _task;
	int _row;
	bool _started;
	// The leaf being drawn: its accumulation buffer (a row is size + 2 wide)
	float[] _area;
	int _areaTop;
	int _areaBottom;
	PicassoShapeMask _leaf;
	// The operation being worked
	PicassoShapeMask _into;
	List<PicassoShapeMask> _operands = new List<PicassoShapeMask>();
	PicassoShapeDistance _distance;

	/// <summary>Starts drawing <paramref name="shape"/>.</summary>
	public void Begin( PicassoShape shape, int size, float extent )
	{
		Size = size;
		Extent = extent;
		Mask = null;
		Done = false;
		Errors = new List<string>();
		_taskShape.Clear();
		_taskKind.Clear();
		_taskMatrix.Clear();
		_stack.Clear();
		_task = 0;
		_row = 0;
		_started = false;
		// Sticker units to pixels: x right, y down
		var toPixels = new float[] { size / ( 2f * extent ), 0f, 0f, -size / ( 2f * extent ), size * 0.5f, size * 0.5f };
		Plan( shape ?? new PicassoShape(), toPixels, 0 );
	}

	/// <summary>Draws it all now.</summary>
	public PicassoShapeMask Run()
	{
		while ( !Step( 1 << 30 ) ) { }
		return Mask;
	}

	// Post order: children first, then the operation over their masks; a stock outline is planned as its own shape
	void Plan( PicassoShape shape, float[] parent, int depth )
	{
		var m = PicassoShapeGeometry.Multiply( parent, PicassoShapeGeometry.OwnMatrix( shape ) );
		if ( shape.Kind == PicassoShape.KindStock && depth < 4 )
		{
			Plan( _stock.ShapeOf( shape.Text ), m, depth + 1 );
			return;
		}

		if ( shape.IsOperation() )
		{
			foreach ( var child in shape.Children ) Plan( child, m, depth );
			_taskShape.Add( shape );
			_taskKind.Add( shape.Kind == PicassoShape.KindOutline || shape.Kind == PicassoShape.KindStroke ? TaskAround : TaskCombine );
			_taskMatrix.Add( m );
			return;
		}

		_taskShape.Add( shape );
		_taskKind.Add( TaskLeaf );
		_taskMatrix.Add( m );
	}

	/// <summary>Does about <paramref name="budget"/> pixels of work; true once the mask is ready.</summary>
	public bool Step( int budget )
	{
		var spent = 0;
		while ( !Done && spent < budget )
		{
			if ( _task >= _taskShape.Count )
			{
				Mask = _stack.Count > 0 ? _stack[_stack.Count - 1] : new PicassoShapeMask( Size );
				Done = true;
				break;
			}

			int kind = _taskKind[_task];
			if ( kind == TaskLeaf ) spent += LeafStep( budget - spent );
			else if ( kind == TaskCombine ) spent += CombineStep( budget - spent );
			else spent += AroundStep( budget - spent );
		}

		return Done;
	}

	void Next()
	{
		_task++;
		_row = 0;
		_started = false;
	}

	// ---- Primitives

	int LeafStep( int budget )
	{
		var spent = 0;
		if ( !_started )
		{
			_started = true;
			_leaf = new PicassoShapeMask( Size );
			var outlines = _geometry.Outlines( _taskShape[_task], _taskMatrix[_task] );
			if ( _geometry.PathError != "" ) Errors.Add( _geometry.PathError );
			_areaTop = Size;
			_areaBottom = -1;
			foreach ( var outline in outlines )
			{
				for ( var i = 1; i < outline.Length; i += 2 )
				{
					var y = outline[i];
					if ( y < _areaTop ) _areaTop = (int)Math.Max( 0f, (float)Math.Floor( y ) );
					if ( y > _areaBottom ) _areaBottom = (int)Math.Min( Size - 1f, (float)Math.Ceiling( y ) );
				}
			}

			if ( _areaBottom < _areaTop )
			{
				_stack.Add( _leaf );
				Next();
				return 1;
			}

			_area = new float[( Size + 2 ) * Size];
			foreach ( var outline in outlines )
			{
				var n = outline.Length;
				for ( var i = 0; i + 1 < n; i += 2 )
				{
					var j = i + 2 < n ? i + 2 : 0;
					spent += Edge( outline[i], outline[i + 1], outline[j], outline[j + 1] );
				}
			}

			_row = _areaTop;
		}

		// Sum each row's deposits into coverage
		var width = Size + 2;
		while ( _row <= _areaBottom && spent < budget )
		{
			var start = _row * width;
			var sum = 0f;
			var first = -1;
			var last = -1;
			var data = _leaf.Data;
			var rowStart = _row * Size;
			for ( var x = 0; x < Size; x++ )
			{
				sum += _area[start + x];
				var a = sum < 0f ? -sum : sum;
				if ( a > 0.002f )
				{
					if ( a > 1f ) a = 1f;
					data[rowStart + x] = a;
					if ( first < 0 ) first = x;
					last = x;
				}
			}

			if ( first >= 0 ) _leaf.Include( first, last, _row );
			spent += Size;
			_row++;
		}

		if ( _row > _areaBottom )
		{
			_area = null;
			_stack.Add( _leaf );
			_leaf = null;
			Next();
		}

		return Math.Max( spent, 1 );
	}

	// Deposits one edge's signed area (font-rs's accumulation rasteriser); returns the work done
	int Edge( float x0, float y0, float x1, float y1 )
	{
		if ( Math.Abs( y0 - y1 ) < 0.000001f ) return 1;
		var dir = 1f;
		if ( y0 > y1 )
		{
			dir = -1f;
			var tx = x0; x0 = x1; x1 = tx;
			var ty = y0; y0 = y1; y1 = ty;
		}

		var dxdy = ( x1 - x0 ) / ( y1 - y0 );
		var x = x0;
		var startY = y0;
		if ( startY < 0f )
		{
			x -= startY * dxdy;
			startY = 0f;
		}

		var top = (int)Math.Floor( startY );
		var bottom = Math.Min( Size, (int)Math.Ceiling( y1 ) );
		var width = Size + 2;
		var limit = Size + 0.999f;
		var work = 0;
		for ( var y = top; y < bottom; y++ )
		{
			var line = y * width;
			var dy = Math.Min( y + 1f, y1 ) - Math.Max( (float)y, startY );
			var xnext = x + dxdy * dy;
			var d = dy * dir;
			var ax = Math.Clamp( x, 0f, limit );
			var bx = Math.Clamp( xnext, 0f, limit );
			var lo = ax < bx ? ax : bx;
			var hi = ax < bx ? bx : ax;
			var loFloor = (float)Math.Floor( lo );
			var loI = (int)loFloor;
			var hiCeil = (float)Math.Ceiling( hi );
			var hiI = (int)hiCeil;
			if ( hiI <= loI + 1 )
			{
				var xmf = 0.5f * ( ax + bx ) - loFloor;
				_area[line + loI] += d - d * xmf;
				_area[line + loI + 1] += d * xmf;
			}
			else
			{
				var s = 1f / ( hi - lo );
				var x0f = lo - loFloor;
				var a0 = 0.5f * s * ( 1f - x0f ) * ( 1f - x0f );
				var x1f = hi - hiCeil + 1f;
				var am = 0.5f * s * x1f * x1f;
				_area[line + loI] += d * a0;
				if ( hiI == loI + 2 )
				{
					_area[line + loI + 1] += d * ( 1f - a0 - am );
				}
				else
				{
					var a1 = s * ( 1.5f - x0f );
					_area[line + loI + 1] += d * ( a1 - a0 );
					for ( var xi = loI + 2; xi < hiI - 1; xi++ ) _area[line + xi] += d * s;
					var a2 = a1 + ( hiI - loI - 3 ) * s;
					_area[line + hiI - 1] += d * ( 1f - a2 - am );
				}

				_area[line + hiI] += d * am;
				work += hiI - loI;
			}

			x = xnext;
			work++;
		}

		return work;
	}

	// ---- Union, group, intersect, subtract

	int CombineStep( int budget )
	{
		var shape = _taskShape[_task];
		var count = shape.Children.Count;
		if ( !_started )
		{
			_started = true;
			_operands.Clear();
			for ( var i = _stack.Count - count; i < _stack.Count; i++ ) _operands.Add( _stack[i] );
			_stack.RemoveRange( _stack.Count - count, count );
			_into = new PicassoShapeMask( Size );
			// The rows any operand touches (an intersect or subtract can't reach past the first's)
			int kind = shape.Kind;
			var top = Size;
			var bottom = -1;
			if ( kind == PicassoShape.KindUnion || kind == PicassoShape.KindGroup )
			{
				foreach ( var m in _operands )
				{
					if ( m.IsEmpty() ) continue;
					top = Math.Min( top, m.MinY );
					bottom = Math.Max( bottom, m.MaxY );
				}
			}
			else if ( _operands.Count > 0 && !_operands[0].IsEmpty() )
			{
				top = _operands[0].MinY;
				bottom = _operands[0].MaxY;
			}

			_row = top;
			_areaBottom = bottom;
		}

		var spent = 0;
		int op = shape.Kind;
		while ( _row <= _areaBottom && spent < budget )
		{
			var first = -1;
			var last = -1;
			var start = _row * Size;
			var data = _into.Data;
			var x0 = Size;
			var x1 = -1;
			if ( op == PicassoShape.KindUnion || op == PicassoShape.KindGroup )
			{
				foreach ( var m in _operands )
				{
					if ( m.IsEmpty() || _row < m.MinY || _row > m.MaxY ) continue;
					x0 = Math.Min( x0, m.MinX );
					x1 = Math.Max( x1, m.MaxX );
				}
			}
			else
			{
				x0 = _operands[0].MinX;
				x1 = _operands[0].MaxX;
			}

			for ( var x = x0; x <= x1; x++ )
			{
				float v;
				if ( op == PicassoShape.KindUnion || op == PicassoShape.KindGroup )
				{
					v = 0f;
					foreach ( var m in _operands )
					{
						var a = m.At( x, _row );
						if ( a > v ) v = a;
					}
				}
				else if ( op == PicassoShape.KindIntersect )
				{
					v = 1f;
					foreach ( var m in _operands )
					{
						var a = m.At( x, _row );
						if ( a < v ) v = a;
					}
				}
				else
				{
					v = _operands[0].At( x, _row );
					for ( var i = 1; i < _operands.Count && v > 0f; i++ ) v *= 1f - _operands[i].At( x, _row );
				}

				if ( v > 0.002f )
				{
					data[start + x] = v;
					if ( first < 0 ) first = x;
					last = x;
				}
			}

			if ( first >= 0 ) _into.Include( first, last, _row );
			spent += Math.Max( 1, ( x1 - x0 + 1 ) * _operands.Count );
			_row++;
		}

		if ( _row > _areaBottom )
		{
			_stack.Add( _into );
			_into = null;
			_operands.Clear();
			Next();
		}

		return Math.Max( spent, 1 );
	}

	// ---- Outline (grow or shrink) and stroke (a band along the edge)

	int AroundStep( int budget )
	{
		var shape = _taskShape[_task];
		var amount = shape.Numbers.Count > 0 ? shape.Numbers[0] : 0f;
		// The amount in pixels, through the transform above it
		var pixels = amount * PicassoShapeGeometry.LengthScale( _taskMatrix[_task] );
		var stroke = shape.Kind == PicassoShape.KindStroke;
		if ( !_started )
		{
			_started = true;
			_leaf = _stack[_stack.Count - 1];
			_stack.RemoveAt( _stack.Count - 1 );
			_distance = new PicassoShapeDistance();
			var reach = (int)Math.Ceiling( stroke ? Math.Abs( pixels ) * 0.5f + 2f : Math.Max( pixels, 0f ) + 2f );
			_distance.Begin( _leaf, reach );
			_row = -1;
		}

		var spent = 0;
		if ( !_distance.Done )
		{
			_distance.Step( budget );
			return budget;
		}

		if ( _row < 0 )
		{
			_into = new PicassoShapeMask( Size );
			_row = 0;
		}

		var d = _distance;
		var half = Math.Abs( pixels ) * 0.5f;
		while ( _row < d.RegionHeight && spent < budget )
		{
			var y = d.RegionY + _row;
			var first = -1;
			var last = -1;
			var rowStart = _row * d.RegionWidth;
			for ( var c = 0; c < d.RegionWidth; c++ )
			{
				var s = d.Signed[rowStart + c];
				// Coverage of a pixel whose centre is s from the new edge: half at the edge, over one pixel
				var edge = stroke ? Math.Abs( s ) - half : s - pixels;
				var v = Math.Clamp( 0.5f - edge, 0f, 1f );
				if ( v > 0.002f )
				{
					var x = d.RegionX + c;
					_into.Data[y * Size + x] = v;
					if ( first < 0 ) first = x;
					last = x;
				}
			}

			if ( first >= 0 ) _into.Include( first, last, y );
			spent += d.RegionWidth;
			_row++;
		}

		if ( _row >= d.RegionHeight )
		{
			_stack.Add( _into );
			_into = null;
			_leaf = null;
			_distance = null;
			Next();
		}

		return Math.Max( spent, 1 );
	}
}
