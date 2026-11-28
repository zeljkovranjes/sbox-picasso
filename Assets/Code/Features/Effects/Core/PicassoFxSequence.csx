/// <summary>
/// Steps run one after another (<c>var s = Sequence(); s.Then( 0.2, Flash ); s.Then( 0.5, Fade ); s.Start();</c>):
/// each step waits its seconds after the one before, then runs its function; <see cref="Loop"/> starts again after the
/// last. At most <see cref="PicassoFxCaps.SequenceMostSteps"/> steps; a running sequence is one of the run's timers.
/// </summary>
public sealed class PicassoFxSequence
{
	public float[] Delays { get; set; } = new float[PicassoFxCaps.SequenceMostSteps];
	public int[] Functions { get; set; } = new int[PicassoFxCaps.SequenceMostSteps];
	public int Count { get; private set; }
	/// <summary>The step to run next.</summary>
	public int Step { get; set; }
	public bool Loop { get; set; }
	/// <summary>Its timer while it runs.</summary>
	public PicassoFxTimer Timer { get; set; }

	/// <summary>Adds a step: wait <paramref name="seconds"/>, run <paramref name="function"/>. False when it is full.</summary>
	public bool Then( float seconds, int function )
	{
		if ( Count >= PicassoFxCaps.SequenceMostSteps ) return false;
		Delays[Count] = PicassoFxTimers.CleanDelay( seconds );
		Functions[Count] = function;
		Count++;
		return true;
	}
}
