/// <summary>
/// A look's own eye animation (<see cref="PicassoEyes.Anim"/>): the eyes' design shows for <see cref="Hold"/> seconds,
/// then blends into <see cref="Target"/> (a built-in design's name, see <see cref="PicassoEyePresets"/>) over
/// <see cref="Blend"/> seconds and stays; with <see cref="Loop"/> it holds there as long and blends back, for ever.
/// Engine-free.
/// </summary>
public sealed class PicassoEyeAnim
{
	public const float MostSeconds = 60f;

	public string Target { get; set; } = "";
	public float Hold { get; set; } = 2f;
	public float Blend { get; set; } = 1f;
	public bool Loop { get; set; }

	public float HoldNow() => Within( Hold, 0f, MostSeconds, 2f );
	public float BlendNow() => Within( Blend, 0f, MostSeconds, 1f );

	/// <summary>How far into <see cref="Target"/> the eyes are <paramref name="seconds"/> after it started, 0 to 1.</summary>
	public float AmountAt( float seconds )
	{
		var hold = HoldNow();
		var blend = BlendNow();
		var t = seconds < 0f || seconds != seconds ? 0f : seconds;
		if ( Loop )
		{
			var cycle = 2f * (hold + blend);
			if ( cycle <= 0f ) return 0f;
			t = t - MathF.Floor( t / cycle ) * cycle;
			if ( t >= hold + blend ) return 1f - Ramp( t - hold - blend - hold, blend );
		}
		return Ramp( t - hold, blend );
	}

	// 0 before the blend, 1 after it, smoothly between
	static float Ramp( float t, float blend )
	{
		if ( t <= 0f ) return 0f;
		if ( blend <= 0f || t >= blend ) return 1f;
		var x = t / blend;
		return x * x * (3f - 2f * x);
	}

	public void CopyFrom( PicassoEyeAnim other )
	{
		Target = other.Target ?? "";
		Hold = other.Hold;
		Blend = other.Blend;
		Loop = other.Loop;
	}

	static float Within( float value, float least, float most, float otherwise )
	{
		if ( value != value ) return otherwise;
		return Math.Clamp( value, least, most );
	}
}
