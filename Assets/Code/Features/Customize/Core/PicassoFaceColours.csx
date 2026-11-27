/// <summary>
/// The head's colour, worked out the same way wherever it is shown (on the head, on the colour strips): the finish's
/// own colour (white for your skin, which then keeps its own tone) blended toward a hue by a tint, 0 to 1.
/// </summary>
public sealed class PicassoFaceColours
{
	/// <summary>The colour the head is tinted.</summary>
	public Color Of( PicassoFinish finish, float hue, float tint )
	{
		var own = Own( finish );
		var toward = Hue( hue );
		return new Color( own.r + (toward.r - own.r) * tint, own.g + (toward.g - own.g) * tint, own.b + (toward.b - own.b) * tint );
	}

	/// <summary>The finish's own colour, before any tint; white for none (your skin).</summary>
	public Color Own( PicassoFinish finish ) => finish is null ? Color.White : new Color( finish.Red, finish.Green, finish.Blue );

	/// <summary>A fully saturated colour from a hue, 0 to 1 round the wheel (red, yellow, green, cyan, blue, magenta).</summary>
	public Color Hue( float hue )
	{
		var h = (hue - MathF.Floor( hue )) * 6f;
		var x = 1f - MathF.Abs( h % 2f - 1f );
		if ( h < 1f ) return new Color( 1f, x, 0f );
		if ( h < 2f ) return new Color( x, 1f, 0f );
		if ( h < 3f ) return new Color( 0f, 1f, x );
		if ( h < 4f ) return new Color( 0f, x, 1f );
		if ( h < 5f ) return new Color( x, 0f, 1f );
		return new Color( 1f, 0f, x );
	}

	/// <summary>
	/// The hue ([0]) and tint ([1]) whose blend from the finish's own colour comes nearest the colour
	/// <paramref name="r"/>, <paramref name="g"/>, <paramref name="b"/> (0 to 1): how a colour picked in the colour
	/// picker becomes a paint. Colours darker or greyer than the blend can reach come out as near as it gets.
	/// </summary>
	public float[] Nearest( PicassoFinish finish, float r, float g, float b )
	{
		var own = Own( finish );
		var hue = HueOf( r, g, b );
		var toward = Hue( hue );
		var dr = toward.r - own.r;
		var dg = toward.g - own.g;
		var db = toward.b - own.b;
		var length = dr * dr + dg * dg + db * db;
		var tint = length > 0.0001f ? ((r - own.r) * dr + (g - own.g) * dg + (b - own.b) * db) / length : 0f;
		return new float[] { hue, Math.Clamp( tint, 0f, 1f ) };
	}

	// A colour's place round the wheel, 0 to 1 (red 0, green 1/3, blue 2/3); 0 for a grey
	static float HueOf( float r, float g, float b )
	{
		var max = MathF.Max( r, MathF.Max( g, b ) );
		var min = MathF.Min( r, MathF.Min( g, b ) );
		var span = max - min;
		if ( span <= 0.0001f ) return 0f;

		float h;
		if ( max == r ) h = (g - b) / span;
		else if ( max == g ) h = 2f + (b - r) / span;
		else h = 4f + (r - g) / span;
		h /= 6f;
		return h < 0f ? h + 1f : h;
	}
}
