/// <summary>
/// Finds the colours written in a script, for the code editor's swatches: hex texts (<c>"#ffcc00"</c>, as
/// <c>Color.Parse</c> takes), <c>Color( r, g, b[, a] )</c> and <c>new Color( ... )</c> with plain numbers, named
/// colours (<c>Color.Red</c>) and <c>Color.FromHsv( h, s, v[, a] )</c>; writes a picked colour back in the literal's own
/// form (a name or a hue becomes <c>Color.Parse( "#rrggbb" )</c>). Also the hex and HSV conversions the picker uses.
/// </summary>
public sealed class PicassoFxColourLiterals
{
	PicassoFxLibrary _library;

	public PicassoFxColourLiterals( PicassoFxLibrary library )
	{
		_library = library;
	}

	/// <summary>The colour literals among <paramref name="tokens"/> (a tolerant read of the script), in order.</summary>
	public List<PicassoFxColourLiteral> Find( List<PicassoFxToken> tokens )
	{
		var found = new List<PicassoFxColourLiteral>();
		for ( int i = 0; i < tokens.Count; i++ )
		{
			var token = tokens[i];
			if ( token.Kind == PicassoFxToken.Text )
			{
				var hex = ParseHex( token.Value );
				if ( hex is null ) continue;
				var literal = Literal( PicassoFxColourLiteral.FormHex, token.Offset, token.Length, hex[0], hex[1], hex[2], hex[3] );
				literal.HasAlpha = token.Value.Length == 5 || token.Value.Length == 9;
				found.Add( literal );
				continue;
			}

			if ( token.Kind != PicassoFxToken.Name || token.Value != "Color" ) continue;
			var start = i > 0 && tokens[i - 1].Is( "new" ) ? tokens[i - 1].Offset : token.Offset;
			if ( IsSymbol( tokens, i + 1, "(" ) )
			{
				var call = Numbers( tokens, i + 2 );
				if ( call is null || call.Count < 3 || call.Count > 4 ) continue;
				var close = tokens[i + 2 + call.Count * 2 - 1];
				var literal = Literal( PicassoFxColourLiteral.FormNumbers, start, close.Offset + close.Length - start, call[0], call[1], call[2], call.Count > 3 ? call[3] : 1 );
				literal.Prefix = start == token.Offset ? "Color" : "new Color";
				literal.HasAlpha = call.Count > 3;
				found.Add( literal );
				continue;
			}

			if ( !IsSymbol( tokens, i + 1, "." ) || i + 2 >= tokens.Count ) continue;
			var name = tokens[i + 2];
			var full = "Color." + name.Value;
			if ( _library.Colours.ContainsKey( full ) )
			{
				var c = _library.Colours[full];
				found.Add( Literal( PicassoFxColourLiteral.FormNamed, token.Offset, name.Offset + name.Length - token.Offset, c.r, c.g, c.b, c.a ) );
				continue;
			}

			if ( name.Value == "FromHsv" && IsSymbol( tokens, i + 3, "(" ) )
			{
				var hsv = Numbers( tokens, i + 4 );
				if ( hsv is null || hsv.Count < 3 || hsv.Count > 4 ) continue;
				var rgb = FromHsv( hsv[0], hsv[1], hsv[2] );
				var close = tokens[i + 4 + hsv.Count * 2 - 1];
				var literal = Literal( PicassoFxColourLiteral.FormHsv, token.Offset, close.Offset + close.Length - token.Offset, rgb[0], rgb[1], rgb[2], hsv.Count > 3 ? hsv[3] : 1 );
				literal.HasAlpha = hsv.Count > 3;
				found.Add( literal );
			}
		}

		return found;
	}

	static bool IsSymbol( List<PicassoFxToken> tokens, int i, string symbol ) =>
		i < tokens.Count && tokens[i].Kind == PicassoFxToken.Symbol && tokens[i].Value == symbol;

	// Plain numbers (a minus allowed) separated by commas from token 'at', up to the closing ')': null if anything else
	static List<double> Numbers( List<PicassoFxToken> tokens, int at )
	{
		var numbers = new List<double>();
		var i = at;
		while ( i < tokens.Count && numbers.Count < 5 )
		{
			if ( tokens[i].Kind != PicassoFxToken.Number ) return null;
			numbers.Add( tokens[i].Amount );
			if ( IsSymbol( tokens, i + 1, ")" ) ) return numbers;
			if ( !IsSymbol( tokens, i + 1, "," ) ) return null;
			i += 2;
		}

		return null;
	}

	static PicassoFxColourLiteral Literal( int form, int start, int length, double r, double g, double b, double a )
	{
		var literal = new PicassoFxColourLiteral();
		literal.Form = form;
		literal.Start = start;
		literal.Length = length;
		literal.R = Math.Clamp( r, 0.0, 1.0 );
		literal.G = Math.Clamp( g, 0.0, 1.0 );
		literal.B = Math.Clamp( b, 0.0, 1.0 );
		literal.A = Math.Clamp( a, 0.0, 1.0 );
		return literal;
	}

	/// <summary><paramref name="source"/> with <paramref name="literal"/> rewritten as the colour r, g, b (0 to 1; its alpha kept).</summary>
	public static string Rewrite( string source, PicassoFxColourLiteral literal, double r, double g, double b )
	{
		string written;
		int form = literal.Form;
		switch ( form )
		{
			case PicassoFxColourLiteral.FormHex:
				written = "\"" + Hex( r, g, b ) + (literal.HasAlpha ? HexByte( literal.A ) : "") + "\"";
				break;
			case PicassoFxColourLiteral.FormNumbers:
				written = literal.Prefix + "( " + Brief( r ) + ", " + Brief( g ) + ", " + Brief( b ) + (literal.HasAlpha ? ", " + Brief( literal.A ) : "") + " )";
				break;
			default:
				written = "Color.Parse( \"" + Hex( r, g, b ) + (literal.A < 1 ? HexByte( literal.A ) : "") + "\" )";
				break;
		}

		if ( literal.Start < 0 || literal.Start + literal.Length > source.Length ) return source;
		return source.Substring( 0, literal.Start ) + written + source.Substring( literal.Start + literal.Length );
	}

	/// <summary>"#rrggbb", lower case.</summary>
	public static string Hex( double r, double g, double b ) => "#" + HexByte( r ) + HexByte( g ) + HexByte( b );

	static string HexByte( double value )
	{
		var n = (int)Math.Round( Math.Clamp( value, 0.0, 1.0 ) * 255.0 );
		var digits = "0123456789abcdef";
		return digits[n / 16].ToString() + digits[n % 16].ToString();
	}

	// Two decimals at most, culture-free
	static string Brief( double value )
	{
		var hundredths = (int)Math.Round( Math.Clamp( value, 0.0, 1.0 ) * 100.0 );
		if ( hundredths == 100 ) return "1";
		if ( hundredths == 0 ) return "0";
		var text = hundredths < 10 ? "0.0" + hundredths : "0." + hundredths;
		return text.TrimEnd( '0' );
	}

	/// <summary>"#rgb", "#rgba", "#rrggbb" or "#rrggbbaa" as r, g, b, a (0 to 1); null when it isn't one.</summary>
	public static double[] ParseHex( string text )
	{
		if ( text is null || text.Length < 4 || text[0] != '#' ) return null;
		var digits = text.Length - 1;
		if ( digits != 3 && digits != 4 && digits != 6 && digits != 8 ) return null;
		var values = new double[] { 0, 0, 0, 1 };
		var single = digits <= 4;
		var count = single ? digits : digits / 2;
		for ( int i = 0; i < count; i++ )
		{
			var high = Digit( text[1 + (single ? i : i * 2)] );
			var low = single ? high : Digit( text[2 + i * 2] );
			if ( high < 0 || low < 0 ) return null;
			values[i] = (high * 16 + low) / 255.0;
		}

		return values;
	}

	static int Digit( char c )
	{
		if ( c >= '0' && c <= '9' ) return c - '0';
		if ( c >= 'a' && c <= 'f' ) return c - 'a' + 10;
		if ( c >= 'A' && c <= 'F' ) return c - 'A' + 10;
		return -1;
	}

	/// <summary>Hue (degrees), saturation and value (0 to 1) as r, g, b (0 to 1).</summary>
	public static double[] FromHsv( double hue, double saturation, double value )
	{
		var h = ((hue % 360.0) + 360.0) % 360.0 / 60.0;
		var s = Math.Clamp( saturation, 0.0, 1.0 );
		var v = Math.Clamp( value, 0.0, 1.0 );
		var c = v * s;
		var x = c * (1 - Math.Abs( h % 2 - 1 ));
		var m = v - c;
		int sector = (int)Math.Floor( h );
		double r = 0;
		double g = 0;
		double b = 0;
		switch ( sector )
		{
			case 0: r = c; g = x; break;
			case 1: r = x; g = c; break;
			case 2: g = c; b = x; break;
			case 3: g = x; b = c; break;
			case 4: r = x; b = c; break;
			default: r = c; b = x; break;
		}

		return new double[] { r + m, g + m, b + m };
	}

	/// <summary>r, g, b (0 to 1) as hue (degrees), saturation and value (0 to 1).</summary>
	public static double[] ToHsv( double r, double g, double b )
	{
		var most = Math.Max( r, Math.Max( g, b ) );
		var least = Math.Min( r, Math.Min( g, b ) );
		var range = most - least;
		double hue = 0;
		if ( range > 0 )
		{
			if ( most == r ) hue = 60 * (((g - b) / range) % 6);
			else if ( most == g ) hue = 60 * ((b - r) / range + 2);
			else hue = 60 * ((r - g) / range + 4);
		}

		if ( hue < 0 ) hue += 360;
		return new double[] { hue, most > 0 ? range / most : 0, most };
	}
}
