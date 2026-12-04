/// <summary>
/// Paints a <see cref="PicassoEyeDrawing"/> into a square RGBA picture, rows from the top, the iris disc
/// <see cref="Radius"/> pixels round <see cref="Centre"/> (on a 256 pad: 127.5, 127.5, 120, what
/// <see cref="PicassoEyeTracer.KnowCircle"/> takes), with the iris colour everywhere behind the marks, and which mark
/// and copy each pixel shows (<see cref="Ids"/>, for picking). A whole drawing is painted a little at a time
/// (<see cref="Begin"/>, then <see cref="Work"/> each frame); a stroke being drawn is added as it grows
/// (<see cref="Add"/>). Hard edges: one colour a pixel, as the tracer reads it. Engine-free.
/// </summary>
public sealed class PicassoEyeDrawRaster
{
	/// <summary>The iris radius over the picture's side.</summary>
	public const float Reach = 120f / 256f;

	public int Size { get; private set; }
	public float Centre { get; private set; }
	public float Radius { get; private set; }
	public byte[] Rgba { get; private set; }
	/// <summary>Per pixel: mark index × 32 + copy slot, -1 for none.</summary>
	public int[] Ids { get; private set; }
	/// <summary>Rectangles painted since the owner last took them: left, top, right, bottom (inclusive) per four.</summary>
	public List<int> Dirty { get; private set; } = new List<int>();
	/// <summary>Whether a whole drawing is still being painted.</summary>
	public bool Busy { get; private set; }
	/// <summary>The drawing's revision when the painting began.</summary>
	public int Revision { get; private set; } = -1;

	PicassoEyeDrawing _drawing;
	bool _pupil;
	bool _clear;
	int _row;
	int _mark;
	int _slot;
	byte _r;
	byte _g;
	byte _b;
	byte _a;
	int _id;
	byte _ir;
	byte _ig;
	byte _ib;
	byte _ia;
	float[] _px = new float[64];
	float[] _crossings = new float[64];
	int[] _stack;

	public PicassoEyeDrawRaster( int size )
	{
		Size = size;
		Centre = size * 0.5f - 0.5f;
		Radius = size * Reach;
		Rgba = new byte[size * size * 4];
		Ids = new int[size * size];
	}

	/// <summary>
	/// Starts painting <paramref name="drawing"/> afresh: with its pupil on top (<paramref name="pupil"/>, for the pad;
	/// the tracer reads it without), on a clear background instead of the iris (<paramref name="clear"/>, for tiles).
	/// </summary>
	public void Begin( PicassoEyeDrawing drawing, bool pupil, bool clear )
	{
		_drawing = drawing;
		_pupil = pupil;
		_clear = clear;
		_row = 0;
		_mark = 0;
		_slot = 0;
		Revision = drawing.Revision;
		Busy = true;
	}

	/// <summary>Paints about <paramref name="budget"/> pixels' worth (a copy of a mark is never split); true once done.</summary>
	public bool Work( int budget )
	{
		if ( !Busy ) return true;
		Background();
		while ( _row < Size && budget > 0 )
		{
			var o = _row * Size;
			for ( int x = 0; x < Size; x++ )
			{
				Rgba[(o + x) * 4] = _ir;
				Rgba[(o + x) * 4 + 1] = _ig;
				Rgba[(o + x) * 4 + 2] = _ib;
				Rgba[(o + x) * 4 + 3] = _ia;
				Ids[o + x] = -1;
			}
			_row++;
			budget -= Size;
		}
		var marks = _drawing.Marks;
		while ( _row >= Size && _mark < marks.Count && budget > 0 )
		{
			var mark = marks[_mark];
			budget -= Copy( mark, _mark, _slot, 0 );
			_slot++;
			if ( _slot < mark.Drawn ) continue;
			_slot = 0;
			_mark++;
		}
		if ( _row < Size || _mark < marks.Count ) return false;
		if ( _pupil ) Pupil( 0, 0, Size - 1, Size - 1 );
		Busy = false;
		Dirty.Clear();
		return true;
	}

	/// <summary>
	/// Adds a growing stroke's new part: from point <paramref name="from"/> (0 draws its first dot) to its end, every
	/// copy, the pupil kept on top.
	/// </summary>
	public void Add( PicassoEyeDrawing drawing, int index, int from )
	{
		_drawing = drawing;
		var mark = drawing.Marks[index];
		var start = Dirty.Count;
		for ( int slot = 0; slot < mark.Drawn; slot++ ) Copy( mark, index, slot, Math.Max( from - 1, 0 ) );
		if ( !_pupil ) return;
		for ( int d = start; d + 3 < Dirty.Count; d += 4 ) Pupil( Dirty[d], Dirty[d + 1], Dirty[d + 2], Dirty[d + 3] );
	}

	/// <summary>The id at pad point (x, y) in iris radii, -1 for none.</summary>
	public int IdAt( float x, float y )
	{
		var px = (int)MathF.Round( Centre + x * Radius );
		var py = (int)MathF.Round( Centre - y * Radius );
		if ( px < 0 || py < 0 || px >= Size || py >= Size ) return -1;
		return Ids[py * Size + px];
	}

	void Background()
	{
		var rgb = PicassoEyes.Rgb( _drawing.Iris ) ?? new float[] { 0.35f, 0.23f, 0.13f };
		_ir = (byte)(rgb[0] * 255f + 0.5f);
		_ig = (byte)(rgb[1] * 255f + 0.5f);
		_ib = (byte)(rgb[2] * 255f + 0.5f);
		_ia = (byte)(_clear ? 0 : 255);
	}

	// Paints copy slot of a mark (a stroke from point from on), returns the pixels it touched
	int Copy( PicassoEyeMark mark, int index, int slot, int from )
	{
		Background();
		if ( mark.Erase )
		{
			_r = _ir;
			_g = _ig;
			_b = _ib;
			_a = _ia;
			_id = -1;
		}
		else
		{
			var rgb = PicassoEyes.Rgb( mark.Colour ) ?? new float[] { 0f, 0f, 0f };
			_r = (byte)(rgb[0] * 255f + 0.5f);
			_g = (byte)(rgb[1] * 255f + 0.5f);
			_b = (byte)(rgb[2] * 255f + 0.5f);
			_a = (byte)255;
			_id = index * 32 + slot;
		}
		// The copy's points in pixels
		var n = mark.PointCount;
		if ( _px.Length < n * 2 ) _px = new float[n * 2 + 64];
		mark.Prepare();
		var turn = mark.CopyTurn( slot ) * MathF.PI / 180f;
		var cos = MathF.Cos( turn );
		var sin = MathF.Sin( turn );
		var flip = mark.CopyMirrored( slot ) ? -1f : 1f;
		for ( int i = 0; i < n; i++ )
		{
			var x = mark.WorldX( i ) * flip;
			var y = mark.WorldY( i );
			_px[i * 2] = Centre + (cos * x - sin * y) * Radius;
			_px[i * 2 + 1] = Centre - (sin * x + cos * y) * Radius;
		}
		var half = MathF.Max( mark.Width * mark.Scale * Radius * 0.5f, 0.5f );
		var cost = 0;
		if ( mark.Kind == PicassoEyeMark.Fill ) return Flood( _px[0], _px[1] );
		if ( mark.Kind == PicassoEyeMark.Stroke )
		{
			if ( n == 1 ) return Capsule( _px[0], _px[1], _px[0], _px[1], half );
			for ( int i = Math.Max( from, 0 ); i + 1 < n; i++ ) cost += Capsule( _px[i * 2], _px[i * 2 + 1], _px[i * 2 + 2], _px[i * 2 + 3], half );
			return cost;
		}
		if ( mark.Width > 0f )
		{
			for ( int c = 0; c < mark.Starts.Count; c++ )
			{
				var a = mark.Starts[c];
				var b = mark.End( c );
				for ( int i = a; i < b; i++ )
				{
					var j = i + 1 < b ? i + 1 : a;
					cost += Capsule( _px[i * 2], _px[i * 2 + 1], _px[j * 2], _px[j * 2 + 1], half );
				}
			}
			return cost;
		}
		return Polygon( mark );
	}

	// A round-ended line from a to b, half wide (pixels)
	int Capsule( float ax, float ay, float bx, float by, float half )
	{
		var left = Math.Max( (int)MathF.Floor( MathF.Min( ax, bx ) - half ), 0 );
		var right = Math.Min( (int)MathF.Ceiling( MathF.Max( ax, bx ) + half ), Size - 1 );
		var top = Math.Max( (int)MathF.Floor( MathF.Min( ay, by ) - half ), 0 );
		var bottom = Math.Min( (int)MathF.Ceiling( MathF.Max( ay, by ) + half ), Size - 1 );
		if ( left > right || top > bottom ) return 1;
		var dx = bx - ax;
		var dy = by - ay;
		var length = dx * dx + dy * dy;
		var reach = half * half;
		for ( int y = top; y <= bottom; y++ )
			for ( int x = left; x <= right; x++ )
			{
				var px = x - ax;
				var py = y - ay;
				var t = length > 0f ? Math.Clamp( (px * dx + py * dy) / length, 0f, 1f ) : 0f;
				var ex = px - t * dx;
				var ey = py - t * dy;
				if ( ex * ex + ey * ey <= reach ) Paint( y * Size + x );
			}
		Mark( left, top, right, bottom );
		return (right - left + 1) * (bottom - top + 1);
	}

	// A shape's contours filled even-odd, scanned row by row at pixel centres
	int Polygon( PicassoEyeMark mark )
	{
		var n = mark.PointCount;
		var top = float.MaxValue;
		var bottom = float.MinValue;
		for ( int i = 0; i < n; i++ )
		{
			top = MathF.Min( top, _px[i * 2 + 1] );
			bottom = MathF.Max( bottom, _px[i * 2 + 1] );
		}
		var from = Math.Max( (int)MathF.Floor( top ), 0 );
		var to = Math.Min( (int)MathF.Ceiling( bottom ), Size - 1 );
		if ( _crossings.Length < n ) _crossings = new float[n + 16];
		var left = Size;
		var right = -1;
		var cost = 0;
		for ( int y = from; y <= to; y++ )
		{
			var count = 0;
			for ( int c = 0; c < mark.Starts.Count; c++ )
			{
				var a = mark.Starts[c];
				var b = mark.End( c );
				for ( int i = a; i < b; i++ )
				{
					var j = i + 1 < b ? i + 1 : a;
					var yi = _px[i * 2 + 1];
					var yj = _px[j * 2 + 1];
					if ( (yi > y) == (yj > y) ) continue;
					var x = _px[i * 2] + (y - yi) / (yj - yi) * (_px[j * 2] - _px[i * 2]);
					// Insertion in order
					var k = count++;
					while ( k > 0 && _crossings[k - 1] > x )
					{
						_crossings[k] = _crossings[k - 1];
						k--;
					}
					_crossings[k] = x;
				}
			}
			cost += n;
			for ( int k = 0; k + 1 < count; k += 2 )
			{
				var x0 = Math.Max( (int)MathF.Ceiling( _crossings[k] ), 0 );
				var x1 = Math.Min( (int)MathF.Ceiling( _crossings[k + 1] ) - 1, Size - 1 );
				for ( int x = x0; x <= x1; x++ ) Paint( y * Size + x );
				if ( x0 <= x1 )
				{
					left = Math.Min( left, x0 );
					right = Math.Max( right, x1 );
				}
				cost += Math.Max( x1 - x0 + 1, 0 );
			}
		}
		if ( right >= left ) Mark( left, from, right, to );
		return Math.Max( cost, 1 );
	}

	// Floods the colour under pixel (x, y) with the pen's, row runs at a time
	int Flood( float fx, float fy )
	{
		var sx = (int)MathF.Round( fx );
		var sy = (int)MathF.Round( fy );
		if ( sx < 0 || sy < 0 || sx >= Size || sy >= Size ) return 1;
		var seed = (sy * Size + sx) * 4;
		var r = Rgba[seed];
		var g = Rgba[seed + 1];
		var b = Rgba[seed + 2];
		var a = Rgba[seed + 3];
		if ( r == _r && g == _g && b == _b && a == _a ) return 1;
		if ( _stack is null ) _stack = new int[Size * Size];
		var top = 0;
		_stack[top++] = sy * Size + sx;
		var painted = 0;
		var left = sx;
		var right = sx;
		var high = sy;
		var low = sy;
		while ( top > 0 )
		{
			var at = _stack[--top];
			var y = at / Size;
			var x0 = at % Size;
			if ( !Same( at, r, g, b, a ) ) continue;
			while ( x0 > 0 && Same( at - 1, r, g, b, a ) )
			{
				x0--;
				at--;
			}
			var x = x0;
			var upOpen = false;
			var downOpen = false;
			while ( x < Size && Same( y * Size + x, r, g, b, a ) )
			{
				Paint( y * Size + x );
				painted++;
				if ( y > 0 )
				{
					var up = Same( (y - 1) * Size + x, r, g, b, a );
					if ( up && !upOpen && top < _stack.Length ) _stack[top++] = (y - 1) * Size + x;
					upOpen = up;
				}
				if ( y < Size - 1 )
				{
					var down = Same( (y + 1) * Size + x, r, g, b, a );
					if ( down && !downOpen && top < _stack.Length ) _stack[top++] = (y + 1) * Size + x;
					downOpen = down;
				}
				x++;
			}
			left = Math.Min( left, x0 );
			right = Math.Max( right, x - 1 );
			high = Math.Min( high, y );
			low = Math.Max( low, y );
		}
		Mark( left, high, right, low );
		return Math.Max( painted * 3, 1 );
	}

	bool Same( int pixel, byte r, byte g, byte b, byte a )
	{
		var o = pixel * 4;
		return Rgba[o] == r && Rgba[o + 1] == g && Rgba[o + 2] == b && Rgba[o + 3] == a;
	}

	void Paint( int pixel )
	{
		var o = pixel * 4;
		Rgba[o] = _r;
		Rgba[o + 1] = _g;
		Rgba[o + 2] = _b;
		Rgba[o + 3] = _a;
		Ids[pixel] = _id;
	}

	void Mark( int left, int top, int right, int bottom )
	{
		Dirty.Add( left );
		Dirty.Add( top );
		Dirty.Add( right );
		Dirty.Add( bottom );
	}

	// The pupil over pixels left..right, top..bottom (EyePupil's shapes, as the eye's shader draws them)
	void Pupil( int left, int top, int right, int bottom )
	{
		var shape = PicassoEyeShapes.PupilIndexOf( _drawing.Pupil );
		if ( shape < 0 || shape == 6 ) return;
		var size = 0.3f * _drawing.PupilSize;
		var reach = (int)MathF.Ceiling( size * 1.7f * Radius ) + 1;
		var from = Math.Max( top, (int)Centre - reach );
		var to = Math.Min( bottom, (int)Centre + reach + 1 );
		var x0 = Math.Max( left, (int)Centre - reach );
		var x1 = Math.Min( right, (int)Centre + reach + 1 );
		var rgb = PicassoEyes.Rgb( _drawing.PupilColour ) ?? new float[] { 0f, 0f, 0f };
		var r = (byte)(rgb[0] * 255f + 0.5f);
		var g = (byte)(rgb[1] * 255f + 0.5f);
		var b = (byte)(rgb[2] * 255f + 0.5f);
		for ( int y = from; y <= to; y++ )
			for ( int x = x0; x <= x1; x++ )
			{
				if ( !PupilCovers( shape, size, (x - Centre) / Radius, (Centre - y) / Radius ) ) continue;
				var o = (y * Size + x) * 4;
				Rgba[o] = r;
				Rgba[o + 1] = g;
				Rgba[o + 2] = b;
				Rgba[o + 3] = (byte)255;
			}
	}

	/// <summary>Whether pupil shape <paramref name="shape"/> (EyePupil's index) of <paramref name="size"/> (0.3 × its size) covers (x, y).</summary>
	public static bool PupilCovers( int shape, float size, float x, float y )
	{
		var r = MathF.Sqrt( x * x + y * y );
		if ( shape == 0 ) return r < size;
		if ( shape == 1 ) return Squared( x / (size * 0.3f) ) + Squared( y / (size * 1.6f) ) < 1f;
		if ( shape == 2 ) return Squared( x / (size * 1.6f) ) + Squared( y / (size * 0.35f) ) < 1f;
		if ( shape == 3 ) return (MathF.Abs( x ) < size * 1.3f && MathF.Abs( y ) < size * 0.3f) || (MathF.Abs( x ) < size * 0.3f && MathF.Abs( y ) < size * 1.3f);
		if ( shape == 5 ) return MathF.Abs( r - size * 0.8f ) < size * 0.18f;
		if ( shape != 4 ) return false;
		// Five points, one upward: between a point (1.3 size out) and the dent beside it (half as far)
		var sector = MathF.PI * 2f / 5f;
		var into = MathF.Abs( (MathF.Atan2( x, y ) % sector + sector) % sector - sector * 0.5f ) / (sector * 0.5f);
		return r < size * (0.65f + 0.65f * into);
	}

	static float Squared( float v ) => v * v;
}
