/// <summary>
/// One effect sound playing (<see cref="PicassoFxSoundPlayer"/>): its handle, a copy of what was asked (a made sound is
/// slid and stopped from it, <see cref="PicassoFxSynth"/>), when it started and whether its fade began.
/// </summary>
public sealed class PicassoFxSoundVoice
{
	public SoundHandle Handle { get; set; }
	public PicassoFxSoundCall Call { get; private set; } = new PicassoFxSoundCall();
	public float StartedAt { get; set; }
	public bool Stopping { get; set; }

	/// <summary>Takes <paramref name="call"/>'s values (the call itself is reused next frame).</summary>
	public void Copy( PicassoFxSoundCall call )
	{
		var c = Call;
		c.Kind = call.Kind;
		c.Sound = call.Sound;
		c.Hz = call.Hz;
		c.ToHz = call.ToHz;
		c.Seconds = call.Seconds;
		c.Volume = call.Volume;
		c.Pitch = call.Pitch;
		c.Layer = call.Layer;
	}
}
