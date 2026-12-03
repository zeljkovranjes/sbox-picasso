/// <summary>
/// An animated GIF made a little at a time (photo mode's orbit clips): the header, a fixed palette (6 reds, 7 greens,
/// 6 blues: 252 colours, the rest black) and a loop forever, then each frame as palette indices, LZW-packed by
/// <see cref="Step"/> in pieces of a few thousand pixels so no one frame of the game does it all, then
/// <see cref="Finish"/> for the file's bytes. <see cref="Quantize"/> turns pixels into indices with a 4 by 4 ordered
/// dither. Engine-free.
/// </summary>
public sealed class PicassoGifWriter
{
	public const int Reds = 6;
	public const int Greens = 7;
	public const int Blues = 6;
	const int ClearCode = 256;
	const int EndCode = 257;
	const int MostCodes = 4096;

	int _width;
	int _height;
	int _delay;
	List<byte> _out = new List<byte>();
	List<byte[]> _waiting = new List<byte[]>();
	// The frame being packed: its indices, how far it is, the LZW table and the bits waiting for a whole byte
	byte[] _frame;
	int _at;
	int _prefix;
	int _next;
	int _codeSize;
	Dictionary<int, int> _table = new Dictionary<int, int>();
	int _bits;
	int _bitCount;
	byte[] _block = new byte[255];
	int _blockLength;
	bool _finished;

	/// <param name="width">Pixels across (1 to 65535); with <paramref name="height"/>.</param>
	/// <param name="delayCentis">Each frame's time on screen, hundredths of a second.</param>
	public PicassoGifWriter( int width, int height, int delayCentis )
	{
		_width = Math.Clamp( width, 1, 65535 );
		_height = Math.Clamp( height, 1, 65535 );
		_delay = Math.Clamp( delayCentis, 2, 65535 );
		Ascii( "GIF89a" );
		Short( _width );
		Short( _height );
		// A global table of 256 colours (2^(7+1)), 8 bits per primary
		_out.Add( (byte)0xF7 );
		_out.Add( (byte)0 );
		_out.Add( (byte)0 );
		foreach ( var b in Palette() ) _out.Add( b );
		// Loop forever (the NETSCAPE2.0 application extension)
		_out.Add( (byte)0x21 );
		_out.Add( (byte)0xFF );
		_out.Add( (byte)11 );
		Ascii( "NETSCAPE2.0" );
		_out.Add( (byte)3 );
		_out.Add( (byte)1 );
		_out.Add( (byte)0 );
		_out.Add( (byte)0 );
		_out.Add( (byte)0 );
	}

	public int Width => _width;
	public int Height => _height;

	/// <summary>Frames added so far (packed or waiting).</summary>
	public int Frames { get; private set; }

	/// <summary>Whether frames are waiting to be packed.</summary>
	public bool Busy => _frame is not null || _waiting.Count > 0;

	/// <summary>The palette, 256 entries of red, green, blue.</summary>
	public static byte[] Palette()
	{
		var palette = new byte[768];
		for ( int r = 0; r < Reds; r++ )
			for ( int g = 0; g < Greens; g++ )
				for ( int b = 0; b < Blues; b++ )
				{
					var i = (r * Greens + g) * Blues + b;
					palette[i * 3] = (byte)(r * 255 / (Reds - 1));
					palette[i * 3 + 1] = (byte)(g * 255 / (Greens - 1));
					palette[i * 3 + 2] = (byte)(b * 255 / (Blues - 1));
				}
		return palette;
	}

	/// <summary>
	/// Palette indices of <paramref name="pixels"/> (rows from the top, <paramref name="width"/> by
	/// <paramref name="height"/>), dithered so smooth light doesn't band. Alpha is ignored.
	/// </summary>
	public static byte[] Quantize( Color32[] pixels, int width, int height )
	{
		var indices = new byte[Math.Max( 0, width * height )];
		QuantizeRows( pixels, width, 0, height, indices );
		return indices;
	}

	/// <summary>
	/// <see cref="Quantize"/> for <paramref name="rows"/> rows from <paramref name="fromRow"/> only, into
	/// <paramref name="into"/> (a frame's worth of indices): a big frame done over several game frames.
	/// </summary>
	public static void QuantizeRows( Color32[] pixels, int width, int fromRow, int rows, byte[] into )
	{
		if ( pixels is null || into is null || width <= 0 ) return;
		var start = Math.Max( 0, fromRow * width );
		var end = Math.Min( Math.Min( pixels.Length, into.Length ), (fromRow + rows) * width );
		for ( int i = start; i < end; i++ )
		{
			var x = i % width;
			var y = i / width;
			// A threshold from -0.47 to +0.47 of one palette step
			var t = Bayer( x, y );
			var p = pixels[i];
			var r = Level( p.r, Reds, t );
			var g = Level( p.g, Greens, t );
			var b = Level( p.b, Blues, t );
			into[i] = (byte)((r * Greens + g) * Blues + b);
		}
	}

	// The 4 by 4 Bayer matrix at (x, y), 0 to 15: four of the 2 by 2 one ([0 2] over [3 1]) tiled over its own steps
	static int Bayer( int x, int y )
	{
		var big = (((x ^ y) & 1) << 1) | (y & 1);
		var small = ((((x >> 1) ^ (y >> 1)) & 1) << 1) | ((y >> 1) & 1);
		return big * 4 + small;
	}

	// The palette level of a channel value with a dither threshold (0 to 15)
	static int Level( int value, int levels, int threshold )
	{
		var steps = levels - 1;
		// value * steps / 255, plus the threshold's share of a step, rounded
		var scaled = value * steps * 32 + (threshold * 2 - 15) * 255;
		var level = (scaled + 255 * 16) / (255 * 32);
		return Math.Clamp( level, 0, steps );
	}

	/// <summary>Adds a frame of <see cref="Width"/> by <see cref="Height"/> palette indices (it is packed by <see cref="Step"/>).</summary>
	public void AddFrame( byte[] indices )
	{
		if ( _finished || indices is null ) return;
		var frame = new byte[_width * _height];
		var length = Math.Min( frame.Length, indices.Length );
		for ( int i = 0; i < length; i++ ) frame[i] = indices[i];
		_waiting.Add( frame );
		Frames++;
	}

	/// <summary>Packs up to <paramref name="most"/> pixels; true while frames are still waiting.</summary>
	public bool Step( int most )
	{
		var budget = Math.Max( 1, most );
		while ( budget > 0 )
		{
			if ( _frame is null )
			{
				if ( _waiting.Count == 0 ) return false;
				StartFrame( _waiting[0] );
				_waiting.RemoveAt( 0 );
			}
			var end = Math.Min( _frame.Length, _at + budget );
			budget -= end - _at;
			for ( ; _at < end; _at++ ) Pack( _frame[_at] );
			if ( _at >= _frame.Length ) EndFrame();
		}
		return Busy;
	}

	/// <summary>Packs whatever waits and returns the whole file.</summary>
	public byte[] Finish()
	{
		while ( Step( 100000 ) ) { }
		if ( !_finished )
		{
			_out.Add( (byte)0x3B );
			_finished = true;
		}
		return _out.ToArray();
	}

	void StartFrame( byte[] frame )
	{
		// The graphic control extension: no transparency, the frame's delay
		_out.Add( (byte)0x21 );
		_out.Add( (byte)0xF9 );
		_out.Add( (byte)4 );
		_out.Add( (byte)0 );
		Short( _delay );
		_out.Add( (byte)0 );
		_out.Add( (byte)0 );
		// The image descriptor: the whole screen, no local table
		_out.Add( (byte)0x2C );
		Short( 0 );
		Short( 0 );
		Short( _width );
		Short( _height );
		_out.Add( (byte)0 );
		// LZW: 8-bit pixels, a clear code first
		_out.Add( (byte)8 );
		_frame = frame;
		_at = 0;
		_bits = 0;
		_bitCount = 0;
		_blockLength = 0;
		Reset();
		Emit( ClearCode );
		_prefix = -1;
	}

	void Reset()
	{
		_table.Clear();
		_next = EndCode + 1;
		_codeSize = 9;
	}

	void Pack( byte value )
	{
		if ( _prefix < 0 )
		{
			_prefix = value;
			return;
		}
		var key = (_prefix << 8) | value;
		if ( _table.ContainsKey( key ) )
		{
			_prefix = _table[key];
			return;
		}
		Emit( _prefix );
		_prefix = value;
		_table[key] = _next;
		_next++;
		// The reader grows its codes one entry behind the writer
		if ( _next - 1 == (1 << _codeSize) && _codeSize < 12 ) _codeSize++;
		if ( _next >= MostCodes )
		{
			Emit( ClearCode );
			Reset();
		}
	}

	void EndFrame()
	{
		if ( _prefix >= 0 )
		{
			Emit( _prefix );
			if ( _next == (1 << _codeSize) && _codeSize < 12 ) _codeSize++;
		}
		Emit( EndCode );
		if ( _bitCount > 0 ) Byte( (byte)(_bits & 0xFF) );
		_bits = 0;
		_bitCount = 0;
		FlushBlock();
		_out.Add( (byte)0 );
		_frame = null;
	}

	// A code, least significant bit first
	void Emit( int code )
	{
		_bits |= code << _bitCount;
		_bitCount += _codeSize;
		while ( _bitCount >= 8 )
		{
			Byte( (byte)(_bits & 0xFF) );
			_bits >>= 8;
			_bitCount -= 8;
		}
	}

	void Byte( byte value )
	{
		_block[_blockLength++] = value;
		if ( _blockLength == 255 ) FlushBlock();
	}

	void FlushBlock()
	{
		if ( _blockLength == 0 ) return;
		_out.Add( (byte)_blockLength );
		for ( int i = 0; i < _blockLength; i++ ) _out.Add( _block[i] );
		_blockLength = 0;
	}

	void Short( int value )
	{
		_out.Add( (byte)(value & 0xFF) );
		_out.Add( (byte)((value >> 8) & 0xFF) );
	}

	void Ascii( string text )
	{
		foreach ( var c in text ) _out.Add( (byte)c );
	}
}
