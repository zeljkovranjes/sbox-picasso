/// <summary>
/// Draws traced eye paths into a signed-distance picture, a little at a time (scripts run a bounded number of
/// instructions a frame): <see cref="Begin"/> a path into one channel of a <see cref="Size"/>² RGBA byte picture
/// spanning -1 to 1 in both axes (row 0 at y = 1), then <see cref="Work"/> each frame until it says done. A channel's
/// byte is 255 × (0.5 - distance / (2 × <see cref="Band"/>)): above 128 inside (even-odd over all contours), 0 far
/// outside. The shader reads it back as a distance, so edges stay sharp at any zoom and outlines, unions and morphs work
/// as for the drawn shapes. Engine-free.
/// </summary>
public sealed class PicassoEyePathRaster
{
	public const int Size = 256;
	/// <summary>How far (iris radii) distances are kept either side of an edge.</summary>
	public const float Band = 0.08f;

	byte[] _rgba;
	int _channel;
	List<float[]> _contours;
	float[] _distance = new float[Size * Size];
	byte[] _inside = new byte[Size * Size];
	int[] _flips = new int[Size + 1];
	// Progress: the scan of rows (inside), then the edges (distance) contour by contour, then the channel written
	int _row;
	int _contour;
	int _edge;
	int _edges;

	/// <summary>Whether a path is being drawn.</summary>
	public bool Busy { get; private set; }

	/// <summary>Starts drawing <paramref name="points"/> into channel <paramref name="channel"/> (0 red, 1 green, 2 blue) of <paramref name="rgba"/>.</summary>
	public void Begin( string points, byte[] rgba, int channel )
	{
		_rgba = rgba;
		_channel = channel;
		_contours = PicassoEyePath.Contours( points ) ?? new List<float[]>();
		_edges = 0;
		foreach ( var contour in _contours ) _edges += contour.Length / 2;
		for ( int i = 0; i < _distance.Length; i++ )
		{
			_distance[i] = Band;
			_inside[i] = 0;
		}
		_row = 0;
		_contour = 0;
		_edge = 0;
		Busy = true;
	}

	/// <summary>
	/// Does about <paramref name="budget"/> pixels' worth of work (a row costs its pixels and 4 a crossing test, an
	/// edge the pixels round it, the channel's writing a call of its own), at least one piece a call; true when the
	/// channel is written. A long edge costs up to the whole picture, so pieces are never split but the budget stops
	/// before one that doesn't fit (a script's instructions a frame are bounded).
	/// </summary>
	public bool Work( int budget )
	{
		if ( !Busy ) return true;
		var started = false;
		var rowCost = Size + 4 * _edges;
		while ( _row < Size && (!started || budget >= rowCost) )
		{
			ScanRow( _row );
			_row++;
			budget -= rowCost;
			started = true;
		}
		while ( _contour < _contours.Count )
		{
			var contour = _contours[_contour];
			var count = contour.Length / 2;
			var next = (_edge + 1) % count;
			var cost = EdgeCost( contour[_edge * 2], contour[_edge * 2 + 1], contour[next * 2], contour[next * 2 + 1] );
			if ( started && cost > budget ) return false;
			Edge( contour[_edge * 2], contour[_edge * 2 + 1], contour[next * 2], contour[next * 2 + 1] );
			_edge++;
			if ( _edge >= count )
			{
				_edge = 0;
				_contour++;
			}
			budget -= cost;
			started = true;
		}
		if ( started ) return false;
		for ( int i = 0; i < _distance.Length; i++ )
		{
			var signed = _inside[i] != 0 ? -_distance[i] : _distance[i];
			var value = 0.5f - signed / (2f * Band);
			_rgba[i * 4 + _channel] = (byte)Math.Clamp( (int)MathF.Round( value * 255f ), 0, 255 );
		}
		Busy = false;
		return true;
	}

	// The pixels an edge's neighbourhood covers (see Edge)
	static int EdgeCost( float ax, float ay, float bx, float by )
	{
		var reach = Band * Size / 2f;
		var width = (MathF.Abs( bx - ax ) * Size / 2f) + 2f * reach + 2f;
		var height = (MathF.Abs( by - ay ) * Size / 2f) + 2f * reach + 2f;
		return (int)(MathF.Min( width, Size ) * MathF.Min( height, Size ));
	}

	/// <summary>A pixel's centre (iris radii).</summary>
	public static float X( int column ) => -1f + (column + 0.5f) * 2f / Size;
	public static float Y( int row ) => 1f - (row + 0.5f) * 2f / Size;

	// Even-odd inside for one row: each edge crossing the row's centre flips everything right of it
	void ScanRow( int row )
	{
		var y = Y( row );
		for ( int i = 0; i <= Size; i++ ) _flips[i] = 0;
		foreach ( var contour in _contours )
		{
			var count = contour.Length / 2;
			for ( int e = 0; e < count; e++ )
			{
				var n = (e + 1) % count;
				var y1 = contour[e * 2 + 1];
				var y2 = contour[n * 2 + 1];
				if ( (y1 > y) == (y2 > y) ) continue;
				var x1 = contour[e * 2];
				var x2 = contour[n * 2];
				var x = x1 + (y - y1) * (x2 - x1) / (y2 - y1);
				// The first pixel whose centre lies right of the crossing
				var column = (int)MathF.Ceiling( (x + 1f) * Size / 2f - 0.5f );
				_flips[Math.Clamp( column, 0, Size )] ^= 1;
			}
		}
		var parity = 0;
		for ( int i = 0; i < Size; i++ )
		{
			parity ^= _flips[i];
			_inside[row * Size + i] = (byte)parity;
		}
	}

	// The distance to one edge, for the pixels within the band of it
	void Edge( float ax, float ay, float bx, float by )
	{
		var reach = Band * Size / 2f;
		var left = (int)MathF.Floor( (MathF.Min( ax, bx ) + 1f) * Size / 2f - reach );
		var right = (int)MathF.Ceiling( (MathF.Max( ax, bx ) + 1f) * Size / 2f + reach );
		var top = (int)MathF.Floor( (1f - MathF.Max( ay, by )) * Size / 2f - reach );
		var bottom = (int)MathF.Ceiling( (1f - MathF.Min( ay, by )) * Size / 2f + reach );
		left = Math.Max( left, 0 );
		top = Math.Max( top, 0 );
		right = Math.Min( right, Size - 1 );
		bottom = Math.Min( bottom, Size - 1 );
		var dx = bx - ax;
		var dy = by - ay;
		var length = dx * dx + dy * dy;
		for ( int row = top; row <= bottom; row++ )
		{
			var py = Y( row );
			for ( int column = left; column <= right; column++ )
			{
				var px = X( column );
				var t = length > 0f ? Math.Clamp( ((px - ax) * dx + (py - ay) * dy) / length, 0f, 1f ) : 0f;
				var ex = px - (ax + dx * t);
				var ey = py - (ay + dy * t);
				var d = MathF.Sqrt( ex * ex + ey * ey );
				var at = row * Size + column;
				if ( d < _distance[at] ) _distance[at] = d;
			}
		}
	}
}
