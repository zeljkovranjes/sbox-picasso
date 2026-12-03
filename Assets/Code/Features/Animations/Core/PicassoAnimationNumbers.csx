/// <summary>
/// Numbers in animation code and in pasted mocap, read and written the same in every language setting (a point for
/// decimals, an optional exponent: "1.5e-05"), without the engine's culture. Engine-free.
/// </summary>
public static class PicassoAnimationNumbers
{
	/// <summary>The number in <paramref name="text"/> from <paramref name="start"/> up to <paramref name="end"/> (exclusive); NaN when it isn't one.</summary>
	public static float Parse( string text, int start, int end )
	{
		if ( text is null || start < 0 || end > text.Length || start >= end ) return float.NaN;
		var i = start;
		var negative = false;
		if ( text[i] == '-' || text[i] == '+' )
		{
			negative = text[i] == '-';
			i++;
		}
		var whole = 0.0;
		var fraction = 0.0;
		var place = 0.1;
		var digits = 0;
		while ( i < end && text[i] >= '0' && text[i] <= '9' )
		{
			whole = whole * 10.0 + (text[i] - '0');
			digits++;
			i++;
		}
		if ( i < end && text[i] == '.' )
		{
			i++;
			while ( i < end && text[i] >= '0' && text[i] <= '9' )
			{
				fraction += (text[i] - '0') * place;
				place *= 0.1;
				digits++;
				i++;
			}
		}
		if ( digits == 0 ) return float.NaN;
		var value = whole + fraction;
		if ( i < end && (text[i] == 'e' || text[i] == 'E') )
		{
			i++;
			var down = false;
			if ( i < end && (text[i] == '-' || text[i] == '+') )
			{
				down = text[i] == '-';
				i++;
			}
			var power = 0;
			var powerDigits = 0;
			while ( i < end && text[i] >= '0' && text[i] <= '9' && power < 400 )
			{
				power = power * 10 + (text[i] - '0');
				powerDigits++;
				i++;
			}
			if ( powerDigits == 0 ) return float.NaN;
			value *= Math.Pow( 10.0, down ? -power : power );
		}
		if ( i != end ) return float.NaN;
		var result = (float)(negative ? -value : value);
		return float.IsFinite( result ) ? result : float.NaN;
	}

	/// <summary>The number in the whole of <paramref name="text"/>; NaN when it isn't one.</summary>
	public static float ParseAll( string text )
	{
		if ( string.IsNullOrEmpty( text ) ) return float.NaN;
		return QuickWorks() ? Quick( text ) : Parse( text, 0, text.Length );
	}

	/// <summary>
	/// Whether <see cref="Quick"/> may be used: the engine's parse reads a point as a decimal point (always in the game;
	/// a language setting with decimal commas makes it read "0.5" as 5, and the character loop is used instead).
	/// </summary>
	public static bool QuickWorks() => float.Parse( "0.5" ) == 0.5f;

	/// <summary>
	/// The number in <paramref name="text"/> by the engine's parse (a fraction of <see cref="Parse"/>'s cost in a
	/// script), held to the same shape: digits, a sign, a point, an exponent; no commas, spaces or words. NaN when it
	/// isn't one. Only while <see cref="QuickWorks"/>.
	/// </summary>
	public static float Quick( string text )
	{
		if ( string.IsNullOrEmpty( text ) ) return float.NaN;
		var c = text[0];
		if ( !((c >= '0' && c <= '9') || c == '-' || c == '+' || c == '.') || text.IndexOf( ',' ) >= 0 || text.IndexOf( ' ' ) >= 0 ) return float.NaN;
		try
		{
			var value = float.Parse( text );
			return float.IsFinite( value ) ? value : float.NaN;
		}
		catch ( System.Exception )
		{
			return float.NaN;
		}
	}

	/// <summary><paramref name="value"/> with at most <paramref name="decimals"/> (0 to 3) decimals, trailing zeros dropped: "12", "-0.5", "1.25".</summary>
	public static string Write( float value, int decimals )
	{
		if ( !float.IsFinite( value ) ) return "0";
		long scale = decimals <= 0 ? 1 : decimals == 1 ? 10 : decimals == 2 ? 100 : 1000;
		var places = decimals <= 0 ? 0 : decimals > 3 ? 3 : decimals;
		var scaled = (long)Math.Round( (double)value * scale );
		if ( scaled == 0 ) return "0";
		var negative = scaled < 0;
		if ( negative ) scaled = -scaled;
		var text = (scaled / scale).ToString();
		var part = scaled % scale;
		if ( part != 0 ) text += "." + part.ToString().PadLeft( places, '0' ).TrimEnd( '0' );
		return negative ? "-" + text : text;
	}
}
