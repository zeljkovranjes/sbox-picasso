/// <summary>
/// One sound an effect asked for this frame (<see cref="PicassoFxSoundCalls"/>): a bundled sound by id
/// (<see cref="PicassoFxSounds"/>) or a made one (a tone, noise or a sweep, <see cref="PicassoFxSynth"/>), how loud and
/// at what pitch, and where: on a layer (its index) or on the effect's joint (-1). Reused frame to frame. Engine-free.
/// </summary>
public sealed class PicassoFxSoundCall
{
	public const int KindBundled = 0;
	public const int KindTone = 1;
	public const int KindNoise = 2;
	public const int KindSweep = 3;

	public int Kind { get; set; }
	/// <summary>The bundled sound (<see cref="PicassoFxSounds"/>) for <see cref="KindBundled"/>.</summary>
	public int Sound { get; set; } = -1;
	/// <summary>A tone's pitch, or where a sweep starts and ends (hertz).</summary>
	public float Hz { get; set; }
	public float ToHz { get; set; }
	/// <summary>How long a made sound lasts, seconds.</summary>
	public float Seconds { get; set; }
	/// <summary>0 to 1.</summary>
	public float Volume { get; set; } = 1f;
	/// <summary>0.5 to 2 (a bundled sound's speed).</summary>
	public float Pitch { get; set; } = 1f;
	/// <summary>The layer it plays on (its index in the effect), -1 for the effect's joint.</summary>
	public int Layer { get; set; } = -1;

	public void Bundled( int sound, float volume, float pitch, int layer )
	{
		Kind = KindBundled;
		Sound = sound;
		Hz = 0f;
		ToHz = 0f;
		Seconds = PicassoFxSounds.SecondsOf( sound );
		Volume = volume;
		Pitch = pitch;
		Layer = layer;
	}

	public void Made( int kind, float hz, float toHz, float seconds, float volume )
	{
		Kind = kind;
		Sound = -1;
		Hz = hz;
		ToHz = toHz;
		Seconds = seconds;
		Volume = volume;
		Pitch = 1f;
		Layer = -1;
	}
}
