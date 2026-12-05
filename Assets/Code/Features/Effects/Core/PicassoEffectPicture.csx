/// <summary>
/// An effect's picture, read from its script without running it: the line-art icon of the body part it is on
/// (<see cref="PicassoEffectParts"/>; the effects badge when it is on several) tinted with its first bright colour
/// written in the script (<c>"#hex"</c> or a named <c>Color.X</c>), so a list of effects reads at a glance.
/// </summary>
public sealed class PicassoEffectPicture
{
	// The darkest colour a picture takes (its brightest channel, 0 to 1): darker ones vanish on the dark stage
	const double LeastBright = 0.25;

	PicassoEffectParts _parts = new PicassoEffectParts();

	/// <summary>The body part <paramref name="source"/> is on ("head" … "feet"; "" for several).</summary>
	public string PartOf( string source ) => _parts.Of( source );

	/// <summary>The picture's icon path for a part (lower case, as <see cref="PartOf"/> gives it).</summary>
	public static string Icon( string part )
	{
		switch ( part )
		{
			case "head":
			case "face":
			case "torso":
			case "arms":
			case "hands":
			case "legs":
			case "feet":
				return "/ui/callouts/part-" + part + ".svg";
			default:
				return "/ui/badges/effects.svg";
		}
	}

	/// <summary>The first colour in <paramref name="source"/> bright enough to see, as "#rrggbb" (lower case); "" for none.</summary>
	public static string Colour( string source )
	{
		if ( string.IsNullOrEmpty( source ) ) return "";
		var at = 0;
		while ( at < source.Length )
		{
			var hash = source.IndexOf( "\"#", at );
			var named = source.IndexOf( "Color.", at );
			if ( hash < 0 && named < 0 ) return "";
			if ( hash >= 0 && (named < 0 || hash < named) )
			{
				var hex = HexAt( source, hash + 2 );
				at = hash + 2;
				if ( Bright( hex ) ) return hex;
			}
			else
			{
				var hex = NamedAt( source, named + 6 );
				at = named + 6;
				if ( Bright( hex ) ) return hex;
			}
		}
		return "";
	}

	// The "#rgb", "#rgba", "#rrggbb" or "#rrggbbaa" text starting at index (after the '#') up to its closing quote,
	// as "#rrggbb"; "" when it is none of those
	static string HexAt( string source, int index )
	{
		var end = source.IndexOf( '"', index );
		if ( end < 0 ) return "";
		var digits = source.Substring( index, end - index ).ToLowerInvariant();
		foreach ( var c in digits )
			if ( !((c >= '0' && c <= '9') || (c >= 'a' && c <= 'f')) ) return "";
		if ( digits.Length == 3 || digits.Length == 4 )
			return "#" + digits[0] + digits[0] + digits[1] + digits[1] + digits[2] + digits[2];
		if ( digits.Length == 6 || digits.Length == 8 ) return "#" + digits.Substring( 0, 6 );
		return "";
	}

	// A named colour (Color.Red …) starting at index, as "#rrggbb"; "" for any other member (Color.Parse, Color.Lerp)
	static string NamedAt( string source, int index )
	{
		var end = index;
		while ( end < source.Length && char.IsLetter( source[end] ) ) end++;
		switch ( source.Substring( index, end - index ) )
		{
			case "White": return "#ffffff";
			case "Red": return "#ff0000";
			case "Green": return "#00ff00";
			case "Blue": return "#0000ff";
			case "Yellow": return "#ffff00";
			case "Cyan": return "#00ffff";
			case "Magenta": return "#ff00ff";
			case "Orange": return "#ffa500";
			case "Gray": return "#808080";
			default: return "";
		}
	}

	static bool Bright( string hex )
	{
		if ( hex.Length != 7 ) return false;
		var most = 0;
		for ( int i = 1; i < 7; i += 2 )
		{
			var value = Digit( hex[i] ) * 16 + Digit( hex[i + 1] );
			if ( value > most ) most = value;
		}
		return most / 255.0 >= LeastBright;
	}

	static int Digit( char c ) => c >= 'a' ? c - 'a' + 10 : c - '0';
}
