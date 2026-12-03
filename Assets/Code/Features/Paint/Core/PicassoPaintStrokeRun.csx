/// <summary>
/// One stroke being laid on a <see cref="PicassoPaintRaster"/>: each point (a texture coordinate and a dab radius in
/// texels) dabs there and along the way from the last dab, every <see cref="PicassoPaintTool.Spacing"/> radii; two
/// points further apart than a few radii lie on different islands of the texture, so no line joins them (a shape's
/// outline, <see cref="PicassoPaintTool.Outlines"/>, joins every point however far). A point too close to the last dab
/// to lay one is passed over (<see cref="Add"/> says so), and isn't recorded: played back from its recorded points with
/// the same seed, a stroke lays exactly the dabs it laid live. A solid shape (<see cref="PicassoPaintTool.Solid"/>)
/// lays nothing until its points close on the first one: then the polygon they make is filled.
/// </summary>
public sealed class PicassoPaintStrokeRun
{
	/// <summary>Points further apart than this many radii (plus a few texels) lie on different islands.</summary>
	public const float IslandJumpRadii = 4f;
	/// <summary>The most corners a solid shape keeps.</summary>
	public const int MostCorners = 256;

	PicassoPaintRaster _raster;
	PicassoPaintBrush _brush;
	int _part;
	System.Random _random;
	bool _started;
	float _lastU;
	float _lastV;
	// A solid shape's corners so far (texels)
	float[] _xs = new float[MostCorners];
	float[] _ys = new float[MostCorners];
	int _corners;

	/// <summary>Starts a stroke of <paramref name="brush"/> on <paramref name="part"/>, its spray dots from <paramref name="seed"/>.</summary>
	public void Begin( PicassoPaintRaster raster, PicassoPaintBrush brush, int part, int seed )
	{
		_raster = raster;
		_brush = brush;
		_part = part;
		_random = new System.Random( seed );
		_started = false;
		_corners = 0;
	}

	/// <summary>
	/// Carries the stroke to <paramref name="u"/>, <paramref name="v"/> (texture coordinates, 0 to 1) with dabs
	/// <paramref name="radius"/> texels wide; false when it was too close to the last dab to lay any.
	/// </summary>
	public bool Add( float u, float v, float radius )
	{
		if ( _raster is null ) return false;
		if ( _brush.Tool.Solid ) return Corner( u, v );
		if ( !_started )
		{
			Dab( u, v, radius );
			return true;
		}

		var size = _raster.Size;
		var step = MathF.Max( 0.5f, radius * _brush.Tool.Spacing );
		var du = (u - _lastU) * size;
		var dv = (v - _lastV) * size;
		var gap = MathF.Sqrt( du * du + dv * dv );
		if ( !_brush.Tool.Outlines && gap > radius * IslandJumpRadii + 8f )
		{
			Dab( u, v, radius );
			return true;
		}
		if ( gap < step ) return false;

		var fromU = _lastU;
		var fromV = _lastV;
		var count = (int)(gap / step);
		for ( int i = 1; i <= count; i++ )
		{
			var t = (float)i / count;
			Dab( fromU + (u - fromU) * t, fromV + (v - fromV) * t, radius );
		}
		_lastU = u;
		_lastV = v;
		return true;
	}

	/// <summary>
	/// Roughly how many texels the next <see cref="Add"/> to this point would touch (to spread play-back over frames), each
	/// dab counted as 16 more for the work done whatever its size.
	/// </summary>
	public float Cost( float u, float v, float radius )
	{
		if ( _raster is not null && _brush.Tool.Solid ) return Closes( u, v ) ? Area() : 4f;
		var area = radius * radius * 4f + 16f;
		if ( !_started || _raster is null ) return area;
		var du = (u - _lastU) * _raster.Size;
		var dv = (v - _lastV) * _raster.Size;
		var gap = MathF.Sqrt( du * du + dv * dv );
		var step = MathF.Max( 0.5f, radius * _brush.Tool.Spacing );
		return area * MathF.Max( 1f, MathF.Min( gap / step, 400f ) );
	}

	void Dab( float u, float v, float radius )
	{
		_raster.Stamp( _raster.Texel( u ), _raster.Texel( v ), radius, _brush, _part, _random );
		_started = true;
		_lastU = u;
		_lastV = v;
	}

	// A solid shape's corner: kept, and once it closes on the first the polygon is filled (a new one may follow)
	bool Corner( float u, float v )
	{
		if ( Closes( u, v ) )
		{
			_raster.FillPolygon( _xs, _ys, _corners, _brush.Colour(), _part );
			_corners = 0;
			return true;
		}
		if ( _corners >= MostCorners ) return true;
		_xs[_corners] = u * _raster.Size;
		_ys[_corners] = v * _raster.Size;
		_corners++;
		return true;
	}

	// Whether a corner at u, v closes the shape: three corners or more, and back on the first
	bool Closes( float u, float v ) => _corners >= 3 && u * _raster.Size == _xs[0] && v * _raster.Size == _ys[0];

	// The texels the shape's box covers (what filling it costs)
	float Area()
	{
		var minX = float.MaxValue;
		var minY = float.MaxValue;
		var maxX = float.MinValue;
		var maxY = float.MinValue;
		for ( int i = 0; i < _corners; i++ )
		{
			minX = MathF.Min( minX, _xs[i] );
			maxX = MathF.Max( maxX, _xs[i] );
			minY = MathF.Min( minY, _ys[i] );
			maxY = MathF.Max( maxY, _ys[i] );
		}
		return (maxX - minX + 1f) * (maxY - minY + 1f) * 4f + 4f;
	}
}
