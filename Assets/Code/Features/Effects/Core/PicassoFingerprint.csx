/// <summary>
/// A stable fingerprint of a script, the same wherever it is worked out: FNV-1a 64 over the UTF-16 code units of the
/// script with every run of whitespace made one space and the ends trimmed (<see cref="Normalise"/>), as 16 lower-case
/// hex digits. Two scripts that differ only in spacing share it, so libraries and the workshop keep no duplicates.
/// Worked in 32-bit halves held in longs, so nothing overflows (Breen's arithmetic needn't wrap).
/// </summary>
public static class PicassoFingerprint
{
	/// <summary>The fingerprint of <paramref name="source"/> (null counts as "").</summary>
	public static string Of( string source )
	{
		var text = Normalise( source );
		// The offset basis 0xcbf29ce484222325 in halves
		long high = 0xcbf29ce4L;
		long low = 0x84222325L;
		for ( int i = 0; i < text.Length; i++ )
		{
			low ^= text[i];

			// Times the prime 2^40 + 0x1b3: (high, low) * 0x1b3 plus low shifted up 40 (into high by 8), mod 2^64
			var lowProduct = low * 0x1b3L;
			var carry = lowProduct >> 32;
			var highProduct = high * 0x1b3L + carry;
			high = (highProduct + ((low << 8) & 0xffffffffL)) & 0xffffffffL;
			low = lowProduct & 0xffffffffL;
		}

		return Hex( high ) + Hex( low );
	}

	/// <summary>
	/// <paramref name="source"/> with each run of whitespace (space, tab, line breaks, form feed, vertical tab) one
	/// space, trimmed. Split by the host, so it costs a few instructions a word, not a character.
	/// </summary>
	public static string Normalise( string source )
	{
		var words = (source ?? "").Split( new char[] { ' ', '\t', '\n', '\r', '\f', '\v' } );
		var result = new System.Text.StringBuilder();
		foreach ( var word in words )
		{
			if ( word.Length == 0 ) continue;
			if ( result.Length > 0 ) result.Append( ' ' );
			result.Append( word );
		}

		return result.ToString();
	}

	// Eight lower-case hex digits of a 32-bit value
	static string Hex( long value )
	{
		var digits = "0123456789abcdef";
		var result = new System.Text.StringBuilder();
		for ( int shift = 28; shift >= 0; shift -= 4 ) result.Append( digits[(int)((value >> shift) & 0xf)] );
		return result.ToString();
	}
}
