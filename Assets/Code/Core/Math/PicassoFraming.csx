/// <summary>
/// How far a camera stands back so a box fills a view: engine-free, so it is tested. The box is given as its corners'
/// offsets from the point the camera looks at, in the camera's own axes (right, up, forward), three floats per corner.
/// A corner is in view when |right| &lt;= (d + forward) · tan(half the width) · fill and the same for up with the
/// height, where d is the camera's distance from the point: so d is the largest of |right| / (tan · fill) − forward
/// and |up| / (tan · fill) − forward over the corners.
/// </summary>
public static class PicassoFraming
{
	/// <summary>Never nearer than this (inches): a box of nothing still gets a camera in front of it.</summary>
	public const float LeastDistance = 8f;

	/// <summary>
	/// The distance at which every corner in <paramref name="offsets"/> lies inside <paramref name="fill"/> (0.1 to 1)
	/// of a view whose half-width and half-height have tangents <paramref name="tanWide"/> and <paramref name="tanTall"/>.
	/// </summary>
	public static float Distance( float[] offsets, float tanWide, float tanTall, float fill )
	{
		var k = Math.Clamp( fill, 0.1f, 1f );
		var wide = MathF.Max( tanWide, 0.01f ) * k;
		var tall = MathF.Max( tanTall, 0.01f ) * k;
		var distance = LeastDistance;
		if ( offsets is null ) return distance;
		for ( int i = 0; i + 2 < offsets.Length; i += 3 )
		{
			var right = MathF.Abs( offsets[i] );
			var up = MathF.Abs( offsets[i + 1] );
			var forward = offsets[i + 2];
			distance = MathF.Max( distance, right / wide - forward );
			distance = MathF.Max( distance, up / tall - forward );
		}
		return distance;
	}

	/// <summary>
	/// The tangents of half a cut's width and height (<c>[wide, tall]</c>): a camera whose field of view is
	/// <paramref name="fovDegrees"/> across its width (<paramref name="acrossWidth"/>) or its height, on a screen of
	/// <paramref name="screenWidth"/> by <paramref name="screenHeight"/>, cut to <paramref name="cutWidth"/> by
	/// <paramref name="cutHeight"/> pixels round its middle.
	/// </summary>
	public static float[] HalfTangents( float fovDegrees, bool acrossWidth, float screenWidth, float screenHeight, float cutWidth, float cutHeight )
	{
		var w = MathF.Max( screenWidth, 1f );
		var h = MathF.Max( screenHeight, 1f );
		var tan = MathF.Tan( Math.Clamp( fovDegrees, 1f, 179f ) * 0.5f * MathF.PI / 180f );
		var tanWide = acrossWidth ? tan : tan * w / h;
		var tanTall = acrossWidth ? tan * h / w : tan;
		return new float[] { tanWide * Math.Clamp( cutWidth / w, 0f, 1f ), tanTall * Math.Clamp( cutHeight / h, 0f, 1f ) };
	}
}
