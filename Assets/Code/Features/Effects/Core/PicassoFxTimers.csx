/// <summary>
/// A run's pending timers (<c>After( seconds, F )</c>, <c>Every( seconds, F )</c>, a <c>Sequence()</c>'s steps):
/// at most <see cref="PicassoFxCaps.TimersPerRun"/>, waits of at most <see cref="PicassoFxCaps.TimerMostDelay"/>
/// seconds, repeats no faster than <see cref="PicassoFxCaps.TimerLeastInterval"/>. Each frame <see cref="Due"/> lists
/// the functions to run now (each timer at most once a frame: a late frame never runs one twice to catch up); the run
/// runs them inside its instruction budget. Times are the run's clock (<c>t</c>). Nothing allocates per frame.
/// </summary>
public sealed class PicassoFxTimers
{
	public const int KindAfter = 0;
	public const int KindEvery = 1;
	public const int KindSequence = 2;
	const int Most = PicassoFxCaps.TimersPerRun;

	bool[] _alive = new bool[Most];
	int[] _kind = new int[Most];
	int[] _function = new int[Most];
	float[] _due = new float[Most];
	float[] _interval = new float[Most];
	int[] _serial = new int[Most];
	PicassoFxSequence[] _sequences = new PicassoFxSequence[Most];
	int _nextSerial = 1;

	/// <summary>The functions <see cref="Due"/> found, in order.</summary>
	public int[] Fired { get; set; } = new int[Most];
	public int FiredCount { get; private set; }

	/// <summary>How many are pending.</summary>
	public int Pending
	{
		get
		{
			int n = 0;
			for ( int i = 0; i < Most; i++ ) if ( _alive[i] ) n++;
			return n;
		}
	}

	/// <summary>A wait held to its range (0 to the most; not a number: 0).</summary>
	public static float CleanDelay( float seconds ) => float.IsFinite( seconds ) ? Math.Clamp( seconds, 0f, PicassoFxCaps.TimerMostDelay ) : 0f;

	/// <summary>A repeat held to its range (the least to the most; not a number: the least).</summary>
	public static float CleanInterval( float seconds ) => float.IsFinite( seconds ) ? Math.Clamp( seconds, PicassoFxCaps.TimerLeastInterval, PicassoFxCaps.TimerMostDelay ) : PicassoFxCaps.TimerLeastInterval;

	/// <summary>Starts a timer of <paramref name="kind"/> running <paramref name="function"/> after <paramref name="seconds"/> (Every: then every that many); null when <see cref="PicassoFxCaps.TimersPerRun"/> are pending.</summary>
	public PicassoFxTimer Start( int kind, float now, float seconds, int function )
	{
		int slot = Free();
		if ( slot < 0 ) return null;
		float interval = kind == KindEvery ? CleanInterval( seconds ) : CleanDelay( seconds );
		_alive[slot] = true;
		_kind[slot] = kind;
		_function[slot] = function;
		_interval[slot] = interval;
		_due[slot] = now + interval;
		_sequences[slot] = null;
		return Handle( slot );
	}

	/// <summary>Starts <paramref name="sequence"/> from its first step (again, if it ran); false when it has no steps or no slot is free.</summary>
	public bool StartSequence( PicassoFxSequence sequence, float now )
	{
		if ( sequence.Count == 0 ) return false;
		Cancel( sequence.Timer );
		int slot = Free();
		if ( slot < 0 ) return false;
		_alive[slot] = true;
		_kind[slot] = KindSequence;
		_function[slot] = -1;
		_sequences[slot] = sequence;
		sequence.Step = 0;
		_due[slot] = now + sequence.Delays[0];
		sequence.Timer = Handle( slot );
		return true;
	}

	/// <summary>Stops <paramref name="timer"/> (nothing when it already ended or isn't one of these).</summary>
	public void Cancel( PicassoFxTimer timer )
	{
		if ( timer is null || timer.Owner != this || !IsRunning( timer ) ) return;
		_alive[timer.Slot] = false;
		_sequences[timer.Slot] = null;
	}

	/// <summary>Whether <paramref name="timer"/> is still pending.</summary>
	public bool IsRunning( PicassoFxTimer timer ) => timer is not null && timer.Owner == this && timer.Slot >= 0 && timer.Slot < Most
		&& _alive[timer.Slot] && _serial[timer.Slot] == timer.Serial;

	/// <summary>Stops every timer (the effect was taken off).</summary>
	public void Clear()
	{
		for ( int i = 0; i < Most; i++ )
		{
			_alive[i] = false;
			_sequences[i] = null;
		}
		FiredCount = 0;
	}

	/// <summary>Lists in <see cref="Fired"/> the functions due at <paramref name="now"/>: each timer once at most, an After ending, an Every next due a whole interval from now, a sequence on to its next step.</summary>
	public int Due( float now )
	{
		FiredCount = 0;
		for ( int i = 0; i < Most; i++ )
		{
			if ( !_alive[i] || now < _due[i] ) continue;
			if ( _kind[i] == KindSequence )
			{
				PicassoFxSequence s = _sequences[i];
				if ( s is null || s.Step >= s.Count )
				{
					_alive[i] = false;
					continue;
				}
				Fired[FiredCount++] = s.Functions[s.Step];
				s.Step++;
				if ( s.Step >= s.Count && s.Loop ) s.Step = 0;
				if ( s.Step >= s.Count )
				{
					_alive[i] = false;
					_sequences[i] = null;
					continue;
				}
				// A loop of steps that all wait 0 would fire each frame at most, never in a burst
				_due[i] = now + s.Delays[s.Step];
				continue;
			}

			Fired[FiredCount++] = _function[i];
			if ( _kind[i] == KindEvery ) _due[i] = now + _interval[i];
			else _alive[i] = false;
		}
		return FiredCount;
	}

	int Free()
	{
		for ( int i = 0; i < Most; i++ ) if ( !_alive[i] ) return i;
		return -1;
	}

	PicassoFxTimer Handle( int slot )
	{
		_serial[slot] = _nextSerial++;
		PicassoFxTimer t = new PicassoFxTimer();
		t.Owner = this;
		t.Slot = slot;
		t.Serial = _serial[slot];
		return t;
	}
}
