/// <summary>
/// Base64 (standard or URL-safe, padded or not) read in pieces: <see cref="Read"/> decodes only the bytes asked for,
/// straight from where they sit in the text, so a glTF's animation data is read without decoding its whole buffer
/// (meshes, textures). Engine-free.
/// </summary>
public static class PicassoAnimationBase64
{
	/// <summary>
	/// Bytes <paramref name="offset"/> to <paramref name="offset"/> + <paramref name="count"/> of the data whose base64
	/// starts at <paramref name="start"/> in <paramref name="text"/>; null when the text runs out or holds a character
	/// that isn't base64.
	/// </summary>
	public static byte[] Read( string text, int start, int offset, int count )
	{
		if ( text is null || start < 0 || offset < 0 || count < 0 ) return null;
		var bytes = new byte[count];
		if ( count == 0 ) return bytes;
		var group = offset / 3;
		var skip = offset - group * 3;
		var at = start + group * 4;
		var written = 0;
		while ( written < count )
		{
			if ( at + 1 >= text.Length ) return null;
			var a = Value( text[at] );
			var b = Value( text[at + 1] );
			var c = at + 2 < text.Length ? Value( text[at + 2] ) : -2;
			var d = at + 3 < text.Length ? Value( text[at + 3] ) : -2;
			if ( a < 0 || b < 0 ) return null;
			var three = (a << 18) | (b << 12) | ((c < 0 ? 0 : c) << 6) | (d < 0 ? 0 : d);
			for ( int k = skip; k < 3 && written < count; k++ )
			{
				if ( (k == 1 && c < 0) || (k == 2 && d < 0) ) return null;
				bytes[written] = (byte)((three >> (16 - 8 * k)) & 0xFF);
				written++;
			}
			skip = 0;
			at += 4;
		}
		return bytes;
	}

	// A character's six bits; -1 for padding, -3 for anything else
	static int Value( char c )
	{
		if ( c >= 'A' && c <= 'Z' ) return c - 'A';
		if ( c >= 'a' && c <= 'z' ) return c - 'a' + 26;
		if ( c >= '0' && c <= '9' ) return c - '0' + 52;
		if ( c == '+' || c == '-' ) return 62;
		if ( c == '/' || c == '_' ) return 63;
		if ( c == '=' ) return -1;
		return -3;
	}

	/// <summary>The little-endian 32-bit float at <paramref name="at"/> in <paramref name="bytes"/>.</summary>
	public static float Float( byte[] bytes, int at )
	{
		long bits = bytes[at] | ((long)bytes[at + 1] << 8) | ((long)bytes[at + 2] << 16) | ((long)bytes[at + 3] << 24);
		var negative = (bits & 0x80000000L) != 0;
		var exponent = (int)((bits >> 23) & 0xFF);
		var mantissa = bits & 0x7FFFFF;
		double value;
		if ( exponent == 0 ) value = mantissa * Math.Pow( 2.0, -149 );
		else if ( exponent == 255 ) return float.NaN;
		else value = (1.0 + mantissa / 8388608.0) * Math.Pow( 2.0, exponent - 127 );
		return (float)(negative ? -value : value);
	}

	/// <summary>
	/// Component <paramref name="at"/> of glTF type <paramref name="componentType"/> (5126 float, 5120/5121 byte,
	/// 5122/5123 short), as a float; normalized integers scaled to -1..1 or 0..1.
	/// </summary>
	public static float Component( byte[] bytes, int at, int componentType, bool normalized )
	{
		if ( componentType == 5126 ) return Float( bytes, at );
		float v;
		float most;
		if ( componentType == 5121 )
		{
			v = bytes[at];
			most = 255f;
		}
		else if ( componentType == 5120 )
		{
			int raw = bytes[at];
			v = raw > 127 ? raw - 256 : raw;
			most = 127f;
		}
		else if ( componentType == 5123 )
		{
			v = bytes[at] | (bytes[at + 1] << 8);
			most = 65535f;
		}
		else if ( componentType == 5122 )
		{
			int raw = bytes[at] | (bytes[at + 1] << 8);
			v = raw > 32767 ? raw - 65536 : raw;
			most = 32767f;
		}
		else return float.NaN;
		return normalized ? MathF.Max( v / most, -1f ) : v;
	}

	/// <summary>Bytes per component of glTF type <paramref name="componentType"/> (0 for one not read).</summary>
	public static int Size( int componentType )
	{
		switch ( componentType )
		{
			case 5126: return 4;
			case 5120:
			case 5121: return 1;
			case 5122:
			case 5123: return 2;
		}
		return 0;
	}
}
