/// <summary>
/// One <see cref="PicassoTokenBucket"/> per key (a connection id), all with the same rate and burst, made on a key's
/// first <see cref="Take"/>. <see cref="Prune"/> drops the full ones (a full bucket is the same as a new one), so the
/// list holds only keys heard from lately. A linear search: meant for at most a few dozen keys.
/// </summary>
public sealed class PicassoTokenBuckets
{
	List<PicassoTokenBucket> _buckets = new List<PicassoTokenBucket>();

	public PicassoTokenBuckets( float rate, float burst )
	{
		Rate = rate;
		Burst = burst;
	}

	public float Rate { get; private set; }
	public float Burst { get; private set; }

	/// <summary>How many keys have a bucket now.</summary>
	public int Count => _buckets.Count;

	/// <summary>How many takes were refused, for checks.</summary>
	public int Refused { get; private set; }

	/// <summary>Spends one of <paramref name="key"/>'s tokens at <paramref name="now"/>; false while it has none (or no key).</summary>
	public bool Take( string key, double now )
	{
		if ( string.IsNullOrEmpty( key ) )
		{
			Refused++;
			return false;
		}
		PicassoTokenBucket bucket = null;
		for ( int i = 0; i < _buckets.Count; i++ )
		{
			if ( _buckets[i].Key != key ) continue;
			bucket = _buckets[i];
			break;
		}
		if ( bucket is null )
		{
			bucket = new PicassoTokenBucket( key, Rate, Burst, now );
			_buckets.Add( bucket );
		}
		if ( bucket.Take( now ) ) return true;
		Refused++;
		return false;
	}

	/// <summary>Drops every bucket that is full again at <paramref name="now"/>.</summary>
	public void Prune( double now )
	{
		for ( int i = _buckets.Count - 1; i >= 0; i-- )
			if ( _buckets[i].IsFull( now ) ) _buckets.RemoveAt( i );
	}
}
