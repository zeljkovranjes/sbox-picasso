/// <summary>
/// A signed distance field of a mask, in pixels (negative inside, positive outside, 0 on its edge), worked out in a box
/// round the mask grown by <c>reach</c> pixels (beyond it everything is "far outside"). Exact Euclidean distances
/// between pixel centres (Felzenszwalb and Huttenlocher's two-pass transform), refined to a fraction of a pixel along the
/// edge from the mask's anti-aliased coverage. Done in steps: <see cref="Step"/> does about that many pixels of work.
/// </summary>
public sealed class PicassoShapeDistance
{
	const float Far = 1e12f;

	public int RegionX { get; private set; }
	public int RegionY { get; private set; }
	public int RegionWidth { get; private set; }
	public int RegionHeight { get; private set; }
	/// <summary>Distances in the region, rows from its top.</summary>
	public float[] Signed { get; private set; }
	public bool Done { get; private set; }

	PicassoShapeMask _mask;
	float[] _outside;
	float[] _inside;
	int _pass;
	int _line;
	float[] _f;
	float[] _d;
	int[] _v;
	float[] _z;

	/// <summary>Starts the field of <paramref name="mask"/> out to <paramref name="reach"/> pixels beyond it.</summary>
	public void Begin( PicassoShapeMask mask, int reach )
	{
		_mask = mask;
		Done = false;
		_pass = 0;
		_line = 0;
		if ( mask.IsEmpty() )
		{
			RegionX = 0;
			RegionY = 0;
			RegionWidth = 0;
			RegionHeight = 0;
			Signed = new float[0];
			Done = true;
			return;
		}

		RegionX = Math.Max( 0, mask.MinX - reach );
		RegionY = Math.Max( 0, mask.MinY - reach );
		var right = Math.Min( mask.Size - 1, mask.MaxX + reach );
		var bottom = Math.Min( mask.Size - 1, mask.MaxY + reach );
		RegionWidth = right - RegionX + 1;
		RegionHeight = bottom - RegionY + 1;
		var count = RegionWidth * RegionHeight;
		_outside = new float[count];
		_inside = new float[count];
		Signed = new float[count];
		var longest = Math.Max( RegionWidth, RegionHeight );
		_f = new float[longest];
		_d = new float[longest];
		_v = new int[longest];
		_z = new float[longest + 1];
	}

	/// <summary>The distance at a canvas pixel (far outside beyond the region).</summary>
	public float At( int x, int y )
	{
		var rx = x - RegionX;
		var ry = y - RegionY;
		if ( rx < 0 || ry < 0 || rx >= RegionWidth || ry >= RegionHeight ) return 1000000f;
		return Signed[ry * RegionWidth + rx];
	}

	/// <summary>Does at least <paramref name="budget"/> pixels of work (whole lines); true once finished.</summary>
	public bool Step( int budget )
	{
		var spent = 0;
		while ( !Done && spent < budget )
		{
			if ( _pass == 0 )
			{
				Columns( _line );
				spent += RegionHeight * 2;
				_line++;
				if ( _line >= RegionWidth ) { _pass = 1; _line = 0; }
			}
			else
			{
				Row( _line );
				spent += RegionWidth * 2;
				_line++;
				if ( _line >= RegionHeight ) Done = true;
			}
		}

		return Done;
	}

	/// <summary>All of it at once.</summary>
	public void Run()
	{
		while ( !Step( 1 << 30 ) ) { }
	}

	void Columns( int column )
	{
		var size = _mask.Size;
		var w = RegionWidth;
		var h = RegionHeight;
		var x = RegionX + column;
		for ( var r = 0; r < h; r++ ) _f[r] = _mask.At( x, RegionY + r ) >= 0.5f ? 0f : Far;
		Transform( h );
		for ( var r = 0; r < h; r++ ) _outside[r * w + column] = _d[r];
		for ( var r = 0; r < h; r++ ) _f[r] = _mask.At( x, RegionY + r ) >= 0.5f ? Far : 0f;
		Transform( h );
		for ( var r = 0; r < h; r++ ) _inside[r * w + column] = _d[r];
	}

	void Row( int row )
	{
		var w = RegionWidth;
		var start = row * w;
		for ( var c = 0; c < w; c++ ) _f[c] = _outside[start + c];
		Transform( w );
		for ( var c = 0; c < w; c++ ) _outside[start + c] = _d[c];
		for ( var c = 0; c < w; c++ ) _f[c] = _inside[start + c];
		Transform( w );
		var y = RegionY + row;
		for ( var c = 0; c < w; c++ )
		{
			var alpha = _mask.At( RegionX + c, y );
			float d;
			if ( alpha > 0f && alpha < 1f && Math.Abs( alpha - 0.5f ) < 0.5f )
			{
				// On the edge: the coverage says where, within the pixel
				d = 0.5f - alpha;
			}
			else if ( alpha >= 0.5f ) d = -( (float)Math.Sqrt( _d[c] ) - 0.5f );
			else d = (float)Math.Sqrt( _outside[start + c] ) - 0.5f;
			Signed[start + c] = d;
		}
	}

	// One line of the squared distance transform: _f in, _d out
	void Transform( int n )
	{
		var k = 0;
		_v[0] = 0;
		_z[0] = -Far;
		_z[1] = Far;
		for ( var q = 1; q < n; q++ )
		{
			var fq = _f[q] + q * q;
			var s = ( fq - ( _f[_v[k]] + _v[k] * _v[k] ) ) / ( 2f * ( q - _v[k] ) );
			while ( s <= _z[k] && k > 0 )
			{
				k--;
				s = ( fq - ( _f[_v[k]] + _v[k] * _v[k] ) ) / ( 2f * ( q - _v[k] ) );
			}

			if ( s <= _z[k] && k == 0 )
			{
				_v[0] = q;
				_z[0] = -Far;
				_z[1] = Far;
				continue;
			}

			k++;
			_v[k] = q;
			_z[k] = s;
			_z[k + 1] = Far;
		}

		k = 0;
		for ( var q = 0; q < n; q++ )
		{
			while ( _z[k + 1] < q ) k++;
			var dq = q - _v[k];
			_d[q] = dq * dq + _f[_v[k]];
		}
	}
}
