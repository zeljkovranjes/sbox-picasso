/// <summary>
/// A token bucket: it holds up to <see cref="Burst"/> tokens and gains <see cref="Rate"/> a second; each
/// <see cref="Take"/> spends one, and none is left while it is empty. Starts full. Times are in seconds on any clock that
/// doesn't go backwards (after a step back nothing is gained until it passes the last count again).
/// </summary>
public sealed class PicassoTokenBucket
{
	public PicassoTokenBucket( string key, float rate, float burst, double now )
	{
		Key = key ?? "";
		Rate = rate;
		Burst = burst;
		Tokens = burst;
		At = now;
	}

	/// <summary>Whose bucket this is (a connection id), for <see cref="PicassoTokenBuckets"/>.</summary>
	public string Key { get; private set; }

	/// <summary>Tokens gained a second.</summary>
	public float Rate { get; private set; }

	/// <summary>The most tokens it holds: how many takes may come at once.</summary>
	public float Burst { get; private set; }

	/// <summary>The tokens held at <see cref="At"/>.</summary>
	public float Tokens { get; private set; }

	/// <summary>When <see cref="Tokens"/> was last counted.</summary>
	public double At { get; private set; }

	/// <summary>Spends a token at <paramref name="now"/>: false (nothing spent) while there is none.</summary>
	public bool Take( double now )
	{
		Refill( now );
		if ( Tokens < 1f ) return false;
		Tokens -= 1f;
		return true;
	}

	/// <summary>Whether a <see cref="Take"/> at <paramref name="now"/> would succeed, spending nothing.</summary>
	public bool Ready( double now )
	{
		Refill( now );
		return Tokens >= 1f;
	}

	/// <summary>Whether it is full again at <paramref name="now"/>: then it is no different from a new one.</summary>
	public bool IsFull( double now )
	{
		Refill( now );
		return Tokens >= Burst;
	}

	void Refill( double now )
	{
		// A clock that steps back gains nothing until it passes the last count again
		if ( now <= At ) return;
		Tokens = (float)Math.Min( (double)Burst, Tokens + (now - At) * Rate );
		At = now;
	}
}
