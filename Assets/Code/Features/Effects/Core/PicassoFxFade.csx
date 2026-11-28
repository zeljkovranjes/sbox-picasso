/// <summary>
/// The fades of batch 4, engine-free: by distance from the camera (<c>layer.FadeNear</c>, <c>layer.FadeFar</c>) and
/// behind walls (<c>layer.Occlude</c>). Distance fades are smooth curves (no step); occlusion is looked at a few
/// times a second and eased, so nothing pops.
/// </summary>
public static class PicassoFxFade
{
	/// <summary>How much shows at <paramref name="distance"/> with FadeNear <paramref name="near"/> (0: none): nothing up to half of it, all from it on.</summary>
	public static float Near( float distance, float near )
	{
		if ( !(near > 0f) ) return 1f;
		return Smooth( near * 0.5f, near, distance );
	}

	/// <summary>How much shows at <paramref name="distance"/> with FadeFar <paramref name="far"/> (0: none): all up to it, nothing past a quarter more.</summary>
	public static float Far( float distance, float far )
	{
		if ( !(far > 0f) ) return 1f;
		return 1f - Smooth( far, far * 1.25f, distance );
	}

	/// <summary>Both distance fades together.</summary>
	public static float ByDistance( float distance, float near, float far ) => Near( distance, near ) * Far( distance, far );

	/// <summary><paramref name="current"/> eased towards <paramref name="target"/> over about <paramref name="seconds"/>.</summary>
	public static float Ease( float current, float target, float dt, float seconds )
	{
		if ( !float.IsFinite( current ) ) current = target;
		if ( !(dt > 0f) ) return current;
		return current + (target - current) * (1f - MathF.Exp( -dt / MathF.Max( seconds, 0.001f ) ));
	}

	static float Smooth( float from, float to, float x )
	{
		if ( !float.IsFinite( x ) ) return 1f;
		if ( to <= from ) return x >= to ? 1f : 0f;
		var t = Math.Clamp( (x - from) / (to - from), 0f, 1f );
		return t * t * (3f - 2f * t);
	}
}
