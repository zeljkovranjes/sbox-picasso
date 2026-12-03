/// <summary>
/// Your eyes in a look (Customize's Eyes part): the iris colour, the white's (sclera) colour, a glow, the iris and pupil
/// sizes and the iris pattern. Anything unset keeps your avatar's own eyes. Plain data, saved as JSON with the look; read
/// back through the getters, which keep anyone's values (over the network, from code) within limits.
/// </summary>
public sealed class PicassoEyes
{
	public const float LeastIris = 0.6f;
	public const float MostIris = 1.6f;
	public const float LeastPupil = 0.5f;
	public const float MostPupil = 2f;
	public const float MostPattern = 100f;

	/// <summary>The iris colour, "#rrggbb"; "" for your avatar's.</summary>
	public string Colour { get; set; } = "";

	/// <summary>The right eye's iris colour when the eyes differ, "#rrggbb"; "" for the same as <see cref="Colour"/>.</summary>
	public string RightColour { get; set; } = "";


	/// <summary>The white's colour, "#rrggbb"; "" for the eye's own.</summary>
	public string Sclera { get; set; } = "";

	/// <summary>The glow's colour, "#rrggbb"; "" for none.</summary>
	public string Glow { get; set; } = "";

	/// <summary>How strongly it glows, 0 to 1.</summary>
	public float GlowStrength { get; set; } = 0.5f;

	/// <summary>The iris's size against the eye's own, 0.6 to 1.6 (1 as made).</summary>
	public float IrisSize { get; set; } = 1f;

	/// <summary>The pupil's size against the eye's own, 0.5 to 2 (1 as made).</summary>
	public float PupilSize { get; set; } = 1f;

	/// <summary>The iris pattern, 0 to 100; below 0 the eye's own.</summary>
	public float Pattern { get; set; } = -1f;

	/// <summary>Whether anything differs from your avatar's eyes. A method, so it isn't saved.</summary>
	public bool IsSet() => ColourRgb() is not null || RightRgb() is not null || ScleraRgb() is not null || GlowOn() || Iris() != 1f || Pupil() != 1f || PatternSeed() >= 0f;

	/// <summary>Whether its colours, glow or pattern need Picasso's own eye shader (the stock one has iris colour and sizes only).</summary>
	public bool NeedsShader() => RightRgb() is not null || ScleraRgb() is not null || GlowOn() || PatternSeed() >= 0f;

	/// <summary>The iris colour as red, green, blue (0 to 1), or null for your avatar's.</summary>
	public float[] ColourRgb() => Rgb( Colour );

	/// <summary>The right eye's own iris colour, or null when both eyes share <see cref="Colour"/>.</summary>
	public float[] RightRgb() => Rgb( RightColour );


	/// <summary>The white's colour, or null for the eye's own.</summary>
	public float[] ScleraRgb() => Rgb( Sclera );

	/// <summary>The glow's colour, or null for none.</summary>
	public float[] GlowRgb() => Rgb( Glow );

	/// <summary>Whether it glows: a colour, and some strength.</summary>
	public bool GlowOn() => GlowRgb() is not null && Strength() > 0f;

	/// <summary>The glow's strength, kept within 0 to 1.</summary>
	public float Strength() => Within( GlowStrength, 0f, 1f, 0f );

	/// <summary>The iris size, kept within its limits (not a number reads as 1).</summary>
	public float Iris() => Within( IrisSize, LeastIris, MostIris, 1f );

	/// <summary>The pupil size, kept within its limits.</summary>
	public float Pupil() => Within( PupilSize, LeastPupil, MostPupil, 1f );

	/// <summary>The pattern, 0 to 100, or -1 for the eye's own.</summary>
	public float PatternSeed()
	{
		var pattern = Pattern;
		if ( pattern != pattern || pattern < 0f ) return -1f;
		return Math.Min( pattern, MostPattern );
	}

	/// <summary>Back to your avatar's eyes.</summary>
	public void Clear()
	{
		Colour = "";
		RightColour = "";
		Sclera = "";
		Glow = "";
		GlowStrength = 0.5f;
		IrisSize = 1f;
		PupilSize = 1f;
		Pattern = -1f;
	}

	/// <summary>Takes another's settings.</summary>
	public void CopyFrom( PicassoEyes other )
	{
		Colour = other.Colour ?? "";
		RightColour = other.RightColour ?? "";
		Sclera = other.Sclera ?? "";
		Glow = other.Glow ?? "";
		GlowStrength = other.GlowStrength;
		IrisSize = other.IrisSize;
		PupilSize = other.PupilSize;
		Pattern = other.Pattern;
	}

	static float Within( float value, float least, float most, float otherwise )
	{
		if ( value != value ) return otherwise;
		return Math.Clamp( value, least, most );
	}

	/// <summary>"#rrggbb" (any case, the # optional) as red, green, blue from 0 to 1; null for anything else.</summary>
	public static float[] Rgb( string hex )
	{
		if ( string.IsNullOrEmpty( hex ) ) return null;
		var text = hex.StartsWith( "#" ) ? hex.Substring( 1 ) : hex;
		if ( text.Length != 6 ) return null;
		var rgb = new float[3];
		for ( int i = 0; i < 3; i++ )
		{
			var high = Digit( text[i * 2] );
			var low = Digit( text[i * 2 + 1] );
			if ( high < 0 || low < 0 ) return null;
			rgb[i] = (high * 16 + low) / 255f;
		}
		return rgb;
	}

	static int Digit( char c )
	{
		if ( c >= '0' && c <= '9' ) return c - '0';
		if ( c >= 'a' && c <= 'f' ) return c - 'a' + 10;
		if ( c >= 'A' && c <= 'F' ) return c - 'A' + 10;
		return -1;
	}
}
