/// <summary>
/// Made sounds for <c>Sound.Tone</c>, <c>Sound.Noise</c> and <c>Sound.Sweep</c>. Scripts can't fill a sound buffer (Breen
/// keeps every <c>Span</c> API out of reach, and <c>SoundFile.FromPcm</c> takes one), so they are played from two bundled
/// sustained sounds: a 440 Hz sine (<see cref="TonePath"/>) at a pitch of hz / 440, slid each frame for a sweep, and soft
/// noise (<see cref="NoisePath"/>); each is stopped after its seconds with a fade (<see cref="FadeOf"/>). Values are held
/// and rounded (<see cref="CleanHz"/>, <see cref="CleanSeconds"/>). Engine-free.
/// </summary>
public sealed class PicassoFxSynth
{
	public const string TonePath = "sounds/picasso/fx/tone.sound";
	public const string NoisePath = "sounds/picasso/fx/noise.sound";
	/// <summary>The bundled tone's pitch.</summary>
	public const float BaseHz = 440f;
	public const float LeastHz = 110f;
	public const float MostHz = 1760f;
	public const float LeastSeconds = 0.02f;
	public const float MostSeconds = 1.5f;
	// Pitches round to this many hertz
	const float HzStep = 5f;

	/// <summary>A pitch held to <see cref="LeastHz"/>..<see cref="MostHz"/> and rounded to 5 Hz; 440 when it isn't a number.</summary>
	public static float CleanHz( float hz ) => float.IsFinite( hz ) ? MathF.Round( Math.Clamp( hz, LeastHz, MostHz ) / HzStep ) * HzStep : BaseHz;

	/// <summary>A length held to <see cref="LeastSeconds"/>..<see cref="MostSeconds"/> and rounded to 0.01 s; 0.2 when it isn't a number.</summary>
	public static float CleanSeconds( float seconds ) => float.IsFinite( seconds ) ? MathF.Round( Math.Clamp( seconds, LeastSeconds, MostSeconds ) * 100f ) / 100f : 0.2f;

	/// <summary>The bundled sound a made sound plays from: the tone for a tone or sweep, the noise for noise.</summary>
	public static string PathOf( int kind ) => kind == PicassoFxSoundCall.KindNoise ? NoisePath : TonePath;

	/// <summary>
	/// The pitch to play the bundled sound at, <paramref name="elapsed"/> seconds into <paramref name="call"/>: hz / 440
	/// for a tone, gliding evenly in octaves from Hz to ToHz over its seconds for a sweep, 1 for noise.
	/// </summary>
	public static float PitchAt( PicassoFxSoundCall call, float elapsed )
	{
		if ( call.Kind == PicassoFxSoundCall.KindNoise ) return 1f;
		var hz = call.Hz;
		if ( call.Kind == PicassoFxSoundCall.KindSweep && call.Seconds > 0f )
		{
			var k = Math.Clamp( elapsed / call.Seconds, 0f, 1f );
			hz = call.Hz * MathF.Pow( call.ToHz / call.Hz, k );
		}
		return hz / BaseHz;
	}

	/// <summary>How long a made sound fades out at its end (a third of it, 0.25 s at most).</summary>
	public static float FadeOf( float seconds ) => Math.Min( 0.25f, seconds / 3f );

	/// <summary>When to start its fade, seconds after it started (so it ends at its seconds).</summary>
	public static float StopAt( float seconds ) => Math.Max( 0f, seconds - FadeOf( seconds ) );
}
