/// <summary>
/// A stroke's points packed as text for item code: six characters a point (URL-safe base64 digits, so they need no
/// escaping in a string literal), two each for the texture coordinates u and v (in 4,096ths, wrapped into 0 to 1) and
/// the dab's radius (in 64ths of a texel of the <see cref="Size"/>-texel canvas). Points are kept as these whole
/// numbers from the moment they are painted, so a stroke played back lands where it landed live.
/// </summary>
public static class PicassoItemPaintPoints
{
	/// <summary>An item part's canvas, texels square.</summary>
	public const int Size = 256;

	/// <summary>Characters a point takes.</summary>
	public const int Width = 6;

	/// <summary>Steps of a texture coordinate, and of a texel in a radius.</summary>
	public const int CoordinateSteps = 4096;
	public const int RadiusSteps = 64;

	/// <summary>The widest dab kept, in texels.</summary>
	public const float MostRadius = 63f;

	const string Digits = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789-_";

	/// <summary>A texture coordinate as a whole number of steps, wrapped into 0 to 1 as the texture wraps.</summary>
	public static int Coordinate( float value )
	{
		var wrapped = value - MathF.Floor( value );
		return Math.Clamp( (int)(wrapped * CoordinateSteps), 0, CoordinateSteps - 1 );
	}

	/// <summary>A radius in texels as a whole number of steps (at least one).</summary>
	public static int Radius( float texels ) => Math.Clamp( (int)MathF.Round( texels * RadiusSteps ), 1, CoordinateSteps - 1 );

	/// <summary>The texture coordinate a whole number of steps stands for (the middle of its step).</summary>
	public static float CoordinateOf( int steps ) => (steps + 0.5f) / CoordinateSteps;

	/// <summary>The radius in texels a whole number of steps stands for.</summary>
	public static float RadiusOf( int steps ) => (float)steps / RadiusSteps;

	/// <summary>Adds a point (as whole numbers of steps) to <paramref name="packed"/>.</summary>
	public static void Add( System.Text.StringBuilder packed, int u, int v, int radius )
	{
		Two( packed, u );
		Two( packed, v );
		Two( packed, radius );
	}

	/// <summary>How many whole points <paramref name="packed"/> holds.</summary>
	public static int Count( string packed ) => string.IsNullOrEmpty( packed ) ? 0 : packed.Length / Width;

	/// <summary>
	/// One value of point <paramref name="index"/>: <paramref name="field"/> 0 is u, 1 is v, 2 the radius (whole
	/// numbers of steps); -1 when the text there isn't a packed number.
	/// </summary>
	public static int Read( string packed, int index, int field )
	{
		var at = index * Width + field * 2;
		if ( packed is null || at + 1 >= packed.Length ) return -1;
		var high = Digit( packed[at] );
		var low = Digit( packed[at + 1] );
		return high < 0 || low < 0 ? -1 : high * 64 + low;
	}

	/// <summary>Whether <paramref name="packed"/> is whole points of valid digits.</summary>
	public static bool Valid( string packed )
	{
		if ( packed is null || packed.Length % Width != 0 ) return false;
		foreach ( var c in packed )
			if ( Digit( c ) < 0 ) return false;
		return true;
	}

	static void Two( System.Text.StringBuilder packed, int value )
	{
		var clamped = Math.Clamp( value, 0, CoordinateSteps - 1 );
		packed.Append( Digits[clamped / 64] );
		packed.Append( Digits[clamped % 64] );
	}

	static int Digit( char c )
	{
		if ( c >= 'A' && c <= 'Z' ) return c - 'A';
		if ( c >= 'a' && c <= 'z' ) return c - 'a' + 26;
		if ( c >= '0' && c <= '9' ) return c - '0' + 52;
		if ( c == '-' ) return 62;
		if ( c == '_' ) return 63;
		return -1;
	}
}
