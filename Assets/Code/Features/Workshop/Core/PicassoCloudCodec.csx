/// <summary>
/// The cloud workshop's wire format, engine-free (scripts have no <c>System.Text.Encoding</c>, <c>Convert</c> or
/// <c>Uri</c>):
/// - requests carry text as base64url of its UTF-8 (<see cref="Text64"/>), a publish cut into <see cref="Piece"/>
///   character pieces (<see cref="Pieces"/>);
/// - answers come as PNG images: 256 pixels a row, red, green and blue one byte each (alpha ignored), holding a
///   4-byte big-endian length and that many bytes of UTF-8 JSON (<see cref="Unframe"/>; <see cref="Frame"/> is the
///   server's side, for tests);
/// - a cloud URL is http(s), a host name (never an address), no query (<see cref="TidyUrl"/>).
/// </summary>
public sealed class PicassoCloudCodec
{
	/// <summary>Pixels in a row of an answer.</summary>
	public const int Width = 256;

	/// <summary>Characters of a publish piece (the server's PIECE).</summary>
	public const int Piece = 6000;

	/// <summary>
	/// The most bytes an answer may hold (audit PICA-004): the biggest real one is an outfit's item (96 KB, escaped
	/// inside JSON at most twice over) or a 100-share listing page, well under this.
	/// </summary>
	public const int MaxAnswerBytes = 512 * 1024;

	/// <summary>The most rows an answer image may have: <see cref="MaxAnswerBytes"/> and its 4-byte length, 3 bytes a pixel.</summary>
	public const int MaxRows = (MaxAnswerBytes + 4 + Width * 3 - 1) / (Width * 3);

	/// <summary>The framed length the first bytes give, or -1 when it is outside 0 to <see cref="MaxAnswerBytes"/>.</summary>
	public long FramedLength( int b0, int b1, int b2, int b3 )
	{
		long length = ((long)(b0 & 0xFF) << 24) | ((long)(b1 & 0xFF) << 16) | ((long)(b2 & 0xFF) << 8) | (long)(b3 & 0xFF);
		return length < 0 || length > MaxAnswerBytes ? -1 : length;
	}

	/// <summary>The longest cloud URL kept.</summary>
	public const int MostUrl = 200;

	const string Alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789-_";

	/// <summary>The UTF-8 bytes of <paramref name="text"/> (a lone surrogate becomes U+FFFD).</summary>
	public byte[] Utf8( string text )
	{
		text = text ?? "";
		var length = 0;
		for ( int i = 0; i < text.Length; i++ )
		{
			int c = text[i];
			if ( c < 0x80 ) length += 1;
			else if ( c < 0x800 ) length += 2;
			else if ( c >= 0xD800 && c <= 0xDBFF && i + 1 < text.Length && text[i + 1] >= 0xDC00 && text[i + 1] <= 0xDFFF )
			{
				length += 4;
				i++;
			}
			else length += 3;
		}

		var bytes = new byte[length];
		var at = 0;
		for ( int i = 0; i < text.Length; i++ )
		{
			int c = text[i];
			if ( c < 0x80 )
			{
				bytes[at++] = (byte)c;
				continue;
			}
			if ( c < 0x800 )
			{
				bytes[at++] = (byte)(0xC0 | (c >> 6));
				bytes[at++] = (byte)(0x80 | (c & 0x3F));
				continue;
			}
			if ( c >= 0xD800 && c <= 0xDBFF && i + 1 < text.Length && text[i + 1] >= 0xDC00 && text[i + 1] <= 0xDFFF )
			{
				int point = 0x10000 + ((c - 0xD800) << 10) + (text[i + 1] - 0xDC00);
				i++;
				bytes[at++] = (byte)(0xF0 | (point >> 18));
				bytes[at++] = (byte)(0x80 | ((point >> 12) & 0x3F));
				bytes[at++] = (byte)(0x80 | ((point >> 6) & 0x3F));
				bytes[at++] = (byte)(0x80 | (point & 0x3F));
				continue;
			}
			if ( c >= 0xD800 && c <= 0xDFFF ) c = 0xFFFD;
			bytes[at++] = (byte)(0xE0 | (c >> 12));
			bytes[at++] = (byte)(0x80 | ((c >> 6) & 0x3F));
			bytes[at++] = (byte)(0x80 | (c & 0x3F));
		}
		return bytes;
	}

	/// <summary>Text from <paramref name="count"/> UTF-8 bytes of <paramref name="bytes"/> from <paramref name="start"/>; null when they aren't UTF-8.</summary>
	public string FromUtf8( byte[] bytes, int start, int count )
	{
		var text = new System.Text.StringBuilder();
		var end = start + count;
		var i = start;
		while ( i < end )
		{
			int b = bytes[i];
			if ( b < 0x80 )
			{
				text.Append( (char)b );
				i++;
				continue;
			}
			int need = b >= 0xF0 ? 3 : b >= 0xE0 ? 2 : b >= 0xC0 ? 1 : -1;
			if ( need < 0 || b >= 0xF8 || i + need >= end ) return null;
			int point = b & (0x3F >> need);
			for ( int k = 1; k <= need; k++ )
			{
				int next = bytes[i + k];
				if ( (next & 0xC0) != 0x80 ) return null;
				point = (point << 6) | (next & 0x3F);
			}
			i += need + 1;
			if ( point >= 0x10000 )
			{
				point -= 0x10000;
				text.Append( (char)(0xD800 + (point >> 10)) );
				text.Append( (char)(0xDC00 + (point & 0x3FF)) );
			}
			else text.Append( (char)point );
		}
		return text.ToString();
	}

	/// <summary><paramref name="bytes"/> as base64url without padding.</summary>
	public string Base64Url( byte[] bytes )
	{
		var text = new System.Text.StringBuilder();
		var i = 0;
		for ( ; i + 2 < bytes.Length; i += 3 )
		{
			int n = (bytes[i] << 16) | (bytes[i + 1] << 8) | bytes[i + 2];
			text.Append( Alphabet[n >> 18] );
			text.Append( Alphabet[(n >> 12) & 63] );
			text.Append( Alphabet[(n >> 6) & 63] );
			text.Append( Alphabet[n & 63] );
		}
		if ( i < bytes.Length )
		{
			int n = bytes[i] << 16;
			if ( i + 1 < bytes.Length ) n |= bytes[i + 1] << 8;
			text.Append( Alphabet[n >> 18] );
			text.Append( Alphabet[(n >> 12) & 63] );
			if ( i + 1 < bytes.Length ) text.Append( Alphabet[(n >> 6) & 63] );
		}
		return text.ToString();
	}

	/// <summary>Bytes from base64url <paramref name="text"/> (padding optional); null when it isn't base64url.</summary>
	public byte[] FromBase64Url( string text )
	{
		text = (text ?? "").TrimEnd( '=' );
		if ( text.Length % 4 == 1 ) return null;
		var bytes = new byte[text.Length * 3 / 4];
		var at = 0;
		var bits = 0;
		var held = 0;
		for ( int i = 0; i < text.Length; i++ )
		{
			var value = Alphabet.IndexOf( text[i] );
			if ( value < 0 ) return null;
			held = (held << 6) | value;
			bits += 6;
			if ( bits < 8 ) continue;
			bits -= 8;
			bytes[at++] = (byte)((held >> bits) & 0xFF);
		}
		return bytes;
	}

	/// <summary>Base64url of <paramref name="text"/>'s UTF-8: how text travels in a request.</summary>
	public string Text64( string text ) => Base64Url( Utf8( text ) );

	/// <summary><paramref name="text"/> cut into pieces of <paramref name="size"/> characters (the last may be shorter).</summary>
	public List<string> Pieces( string text, int size )
	{
		var pieces = new List<string>();
		for ( int at = 0; at < text.Length; at += size ) pieces.Add( text.Substring( at, Math.Min( size, text.Length - at ) ) );
		return pieces;
	}

	/// <summary>Lower-case hex of <paramref name="bytes"/>.</summary>
	public string Hex( byte[] bytes )
	{
		var digits = "0123456789abcdef";
		var text = new System.Text.StringBuilder();
		for ( int i = 0; i < bytes.Length; i++ )
		{
			text.Append( digits[bytes[i] >> 4] );
			text.Append( digits[bytes[i] & 15] );
		}
		return text.ToString();
	}

	/// <summary>Bytes from hex <paramref name="text"/>; null when it isn't an even run of hex digits.</summary>
	public byte[] FromHex( string text )
	{
		if ( text is null || text.Length % 2 != 0 ) return null;
		var bytes = new byte[text.Length / 2];
		for ( int i = 0; i < bytes.Length; i++ )
		{
			var high = "0123456789abcdef".IndexOf( char.ToLowerInvariant( text[i * 2] ) );
			var low = "0123456789abcdef".IndexOf( char.ToLowerInvariant( text[i * 2 + 1] ) );
			if ( high < 0 || low < 0 ) return null;
			bytes[i] = (byte)((high << 4) | low);
		}
		return bytes;
	}

	/// <summary>The text an answer's data bytes (red, green, blue of each pixel, row after row) hold; null when they hold none.</summary>
	public string Unframe( byte[] data )
	{
		if ( data is null || data.Length < 4 ) return null;
		var length = FramedLength( data[0], data[1], data[2], data[3] );
		if ( length < 0 || length > data.Length - 4 ) return null;
		return FromUtf8( data, 4, (int)length );
	}

	/// <summary>The data bytes holding <paramref name="text"/>, whole rows of <see cref="Width"/> pixels (the server's side).</summary>
	public byte[] Frame( string text )
	{
		var body = Utf8( text );
		var row = Width * 3;
		var rows = Math.Max( 1, (4 + body.Length + row - 1) / row );
		var data = new byte[rows * row];
		data[0] = (byte)((body.Length >> 24) & 0xFF);
		data[1] = (byte)((body.Length >> 16) & 0xFF);
		data[2] = (byte)((body.Length >> 8) & 0xFF);
		data[3] = (byte)(body.Length & 0xFF);
		for ( int i = 0; i < body.Length; i++ ) data[4 + i] = body[i];
		return data;
	}

	/// <summary>
	/// <paramref name="url"/> as a cloud workshop's base: trimmed, http or https, a host name (no address: the engine
	/// refuses those), no query or fragment, no trailing slash, at most <see cref="MostUrl"/> characters; "" when it
	/// isn't one.
	/// </summary>
	public string TidyUrl( string url )
	{
		var text = (url ?? "").Trim();
		if ( text == "" || text.Length > MostUrl ) return "";
		var lower = text.ToLowerInvariant();
		var start = lower.StartsWith( "https://" ) ? 8 : lower.StartsWith( "http://" ) ? 7 : -1;
		if ( start < 0 ) return "";
		if ( text.IndexOf( '?' ) >= 0 || text.IndexOf( '#' ) >= 0 || text.IndexOf( ' ' ) >= 0 || text.IndexOf( '@' ) >= 0 ) return "";
		while ( text.EndsWith( "/" ) ) text = text.Substring( 0, text.Length - 1 );
		var slash = text.IndexOf( '/', start );
		var host = slash < 0 ? text.Substring( start ) : text.Substring( start, slash - start );
		var colon = host.LastIndexOf( ':' );
		var name = colon < 0 ? host : host.Substring( 0, colon );
		if ( name == "" || name.StartsWith( "[" ) || name.IndexOf( '.' ) < 0 && name != "localhost" ) return "";
		// An address (digits and dots only) can't be reached by the engine
		var digits = true;
		foreach ( var c in name )
			if ( !char.IsDigit( c ) && c != '.' ) digits = false;
		if ( digits ) return "";
		foreach ( var c in name )
			if ( !char.IsLetterOrDigit( c ) && c != '.' && c != '-' ) return "";
		if ( colon >= 0 )
		{
			var port = host.Substring( colon + 1 );
			if ( port == "" || port.Length > 5 ) return "";
			foreach ( var c in port )
				if ( !char.IsDigit( c ) ) return "";
			if ( int.Parse( port ) > 65535 ) return "";
		}
		return text;
	}
}
