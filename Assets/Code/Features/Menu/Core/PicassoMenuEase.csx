/// <summary>
/// The timing behind the studio's atmosphere, engine-free: the ease of a change of mood, the lights' slow breath and
/// the dust's wrap-round drift.
/// </summary>
public static class PicassoMenuEase
{
	/// <summary>Cubic ease in and out of <paramref name="t"/> (clamped to 0–1): sets off and arrives gently.</summary>
	public static float InOut( float t )
	{
		if ( t <= 0f ) return 0f;
		if ( t >= 1f ) return 1f;
		if ( t < 0.5f ) return 4f * t * t * t;
		var u = -2f * t + 2f;
		return 1f - u * u * u * 0.5f;
	}

	/// <summary>How far (0–1) a change that started <paramref name="since"/> seconds ago is through <paramref name="seconds"/>; 1 at once for no time.</summary>
	public static float Progress( float since, float seconds )
	{
		if ( seconds <= 0f ) return 1f;
		return Math.Clamp( since / seconds, 0f, 1f );
	}

	/// <summary>
	/// A slow breath: 1 ± <paramref name="amount"/>, a sine with a period of <paramref name="period"/> seconds at
	/// <paramref name="time"/>, started <paramref name="phase"/> (a share of a period) along.
	/// </summary>
	public static float Breath( float time, float period, float amount, float phase )
	{
		if ( period <= 0f ) return 1f;
		var turns = time / period + phase;
		turns -= MathF.Floor( turns );
		return 1f + amount * MathF.Sin( turns * 2f * MathF.PI );
	}

	/// <summary><paramref name="value"/> wrapped into [<paramref name="min"/>, <paramref name="max"/>): drift leaving one side comes back at the other.</summary>
	public static float Wrap( float value, float min, float max )
	{
		var span = max - min;
		if ( span <= 0f ) return min;
		var t = (value - min) / span;
		return min + (t - MathF.Floor( t )) * span;
	}
}
