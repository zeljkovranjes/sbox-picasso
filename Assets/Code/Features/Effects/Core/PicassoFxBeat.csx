/// <summary>
/// An effect's beat (<c>Beat.Tempo</c>, <c>Beat.Phase()</c>, <c>Beat.Count()</c>, <c>OnBeat</c>): counted on the
/// scene's clock, which every machine in a game shares with the host, so every screen pulses on the same beat. The
/// tempo is held to <see cref="PicassoFxCaps.LeastTempo"/>..<see cref="PicassoFxCaps.MostTempo"/> beats a minute.
/// </summary>
public sealed class PicassoFxBeat
{
	/// <summary>Beats a minute (120 unless set).</summary>
	public float Tempo { get; private set; } = 120f;

	// The beat last seen by Due, and whether it has seen one yet (the first frame only remembers)
	long _last;
	bool _seen;

	/// <summary>Sets the tempo (a number that isn't finite keeps the old one).</summary>
	public void SetTempo( float bpm )
	{
		if ( !float.IsFinite( bpm ) ) return;
		Tempo = Math.Clamp( bpm, PicassoFxCaps.LeastTempo, PicassoFxCaps.MostTempo );
	}

	/// <summary>Whole beats on the shared <paramref name="clock"/> (seconds).</summary>
	public long Count( double clock ) => double.IsFinite( clock ) && clock > 0.0 ? (long)Math.Floor( clock * Tempo / 60.0 ) : 0;

	/// <summary>How far through the current beat <paramref name="clock"/> is, 0 to 1.</summary>
	public float Phase( double clock )
	{
		if ( !double.IsFinite( clock ) || clock <= 0.0 ) return 0f;
		double beats = clock * Tempo / 60.0;
		return (float)(beats - Math.Floor( beats ));
	}

	/// <summary>True once when a new beat has started since the last call (never twice a frame, never catching up).</summary>
	public bool Due( double clock )
	{
		long now = Count( clock );
		if ( !_seen )
		{
			_seen = true;
			_last = now;
			return false;
		}
		if ( now == _last ) return false;
		_last = now;
		return true;
	}

	/// <summary>The beat <see cref="Due"/> saw last.</summary>
	public long Last => _last;
}
