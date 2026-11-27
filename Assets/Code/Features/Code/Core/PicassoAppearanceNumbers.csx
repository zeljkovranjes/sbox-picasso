/// <summary>
/// Numbers in appearance code, culture-free: a float is written as the shortest text that the code's own number reader
/// (<see cref="PicassoFxLexer"/>) reads back to exactly the same float, so reading code back never moves a value.
/// </summary>
public sealed class PicassoAppearanceNumbers
{
	PicassoFxLexer _lexer = new PicassoFxLexer();

	/// <summary><paramref name="value"/> as code: "0.4", "-12", "1.5e-9"; "0" for a value that isn't a number.</summary>
	public string Write( float value )
	{
		if ( float.IsNaN( value ) || float.IsInfinity( value ) || value == 0f ) return "0";

		var negative = value < 0f;
		double size = negative ? -(double)value : (double)value;
		float wanted = negative ? -value : value;
		var exponent = (int)Math.Floor( Math.Log10( size ) );
		for ( int digits = 1; digits <= 17; digits++ )
		{
			// Decimal places for this many significant digits; the rounded digits as one whole number
			var places = digits - 1 - exponent;
			double whole = places >= 0 ? Math.Round( size * Math.Pow( 10, places ) ) : Math.Round( size / Math.Pow( 10, -places ) );
			if ( whole <= 0 || whole >= 1e17 ) continue;
			var number = (long)whole;

			var text = places >= 0 && places <= 20 ? Plain( number, places ) : Scientific( number, places );
			if ( Reads( text ) == wanted ) return negative ? "-" + text : text;

			if ( places >= 0 && places <= 20 )
			{
				text = Scientific( number, places );
				if ( Reads( text ) == wanted ) return negative ? "-" + text : text;
			}
		}

		return negative ? "-" + Scientific( (long)Math.Round( size * 1e8 ), 8 ) : Scientific( (long)Math.Round( size * 1e8 ), 8 );
	}

	// number / 10^places written out: 1234, 2 → "12.34"; 5, 3 → "0.005"; 1200, 0 → "1200"
	static string Plain( long number, int places )
	{
		var digits = number.ToString();
		if ( places == 0 ) return digits;
		while ( digits.Length <= places ) digits = "0" + digits;
		var cut = digits.Length - places;
		var fraction = digits.Substring( cut ).TrimEnd( '0' );
		return fraction == "" ? digits.Substring( 0, cut ) : digits.Substring( 0, cut ) + "." + fraction;
	}

	// number × 10^-places as "12e-5" (the reader multiplies by the power, as it does)
	static string Scientific( long number, int places )
	{
		if ( places == 0 ) return number.ToString();
		return places > 0 ? number + "e-" + places : number + "e" + (-places);
	}

	// What the code's reader makes of a (positive) number's text, as a float
	float Reads( string text )
	{
		if ( !_lexer.Read( text ) || _lexer.Tokens.Count != 2 || _lexer.Tokens[0].Kind != PicassoFxToken.Number ) return float.NaN;
		return (float)_lexer.Tokens[0].Amount;
	}
}
