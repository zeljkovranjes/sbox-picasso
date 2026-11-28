/// <summary>
/// What a sticker is printed on, as CS:GO's are, by number (what the shader switches on) and name (what code writes):
/// Paper (matte, a little fibre), Glossy (a clear coat), Holo (a rainbow that sweeps as it turns, in a holographic
/// pattern), Glitter (flakes that sparkle one by one), Glitter holo (rainbow flakes), Foil (brushed and hammered metal),
/// Gold (gold foil), Lenticular (two images, one from each side). Also the colour helpers sticker code shares.
/// </summary>
public sealed class PicassoStickerMaterials
{
	public const int Paper = 0;
	public const int Glossy = 1;
	public const int Holo = 2;
	public const int Glitter = 3;
	public const int GlitterHolo = 4;
	public const int Foil = 5;
	public const int Gold = 6;
	public const int Lenticular = 7;
	public const int Count = 8;

	/// <summary>The names as code writes them (<c>Material.GlitterHolo</c>), in number order.</summary>
	public const string Names = "Paper Glossy Holo Glitter GlitterHolo Foil Gold Lenticular";

	/// <summary>A material's code name ("Paper" for one out of range).</summary>
	public static string NameOf( int material )
	{
		var names = Names.Split( ' ' );
		return material >= 0 && material < names.Length ? names[material] : "Paper";
	}

	/// <summary>A material's name for people ("Glitter holo", "Gold foil").</summary>
	public static string TitleOf( int material )
	{
		if ( material == GlitterHolo ) return "Glitter holo";
		if ( material == Gold ) return "Gold foil";
		return NameOf( material );
	}

	/// <summary>The number of a material named in code or for people; -1 for none.</summary>
	public static int Find( string name )
	{
		var key = ( name ?? "" ).Replace( " ", "" ).ToLowerInvariant();
		if ( key == "goldfoil" ) return Gold;
		var names = Names.Split( ' ' );
		for ( var i = 0; i < names.Length; i++ )
		{
			if ( names[i].ToLowerInvariant() == key ) return i;
		}

		return -1;
	}

	/// <summary>Whether <paramref name="text"/> is a colour as <c>#rrggbb</c>.</summary>
	public static bool IsColour( string text )
	{
		if ( text is null || text.Length != 7 || text[0] != '#' ) return false;
		for ( var i = 1; i < 7; i++ )
		{
			if ( Hex( text[i] ) < 0 ) return false;
		}

		return true;
	}

	/// <summary>One channel (0 red, 1 green, 2 blue) of a <c>#rrggbb</c> colour, 0 to 1 (white when it isn't one).</summary>
	public static float Channel( string colour, int channel )
	{
		if ( !IsColour( colour ) ) return 1f;
		var at = 1 + channel * 2;
		return ( Hex( colour[at] ) * 16 + Hex( colour[at + 1] ) ) / 255f;
	}

	/// <summary>A colour from channels 0 to 1, as <c>#rrggbb</c>.</summary>
	public static string ColourOf( float red, float green, float blue )
	{
		return "#" + Two( red ) + Two( green ) + Two( blue );
	}

	const string Digits = "0123456789abcdef";

	static string Two( float value )
	{
		var n = (int)Math.Round( Math.Clamp( value, 0f, 1f ) * 255f );
		return Digits[n / 16].ToString() + Digits[n % 16].ToString();
	}

	static int Hex( char c )
	{
		if ( c >= '0' && c <= '9' ) return c - '0';
		if ( c >= 'a' && c <= 'f' ) return c - 'a' + 10;
		if ( c >= 'A' && c <= 'F' ) return c - 'A' + 10;
		return -1;
	}
}
