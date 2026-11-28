/// <summary>
/// Engine-free checks of the token buckets the host meters players' RPCs with: a burst, then the sustained rate, no
/// gain from a clock step back, separate keys, pruning of full buckets.
/// </summary>
public static class PicassoTokenBucketTests
{
	public static List<string> Run()
	{
		var failures = new List<string>();

		// A burst of 10, then 2 a second
		var bucket = new PicassoTokenBucket( "a", 2f, 10f, 100.0 );
		var taken = 0;
		for ( int i = 0; i < 50; i++ ) if ( bucket.Take( 100.0 ) ) taken++;
		if ( taken != 10 ) failures.Add( $"A burst of 10 took {taken}" );
		if ( bucket.Take( 100.4 ) ) failures.Add( "A token came back before half a second" );
		if ( !bucket.Take( 100.5 ) ) failures.Add( "No token after half a second at 2 a second" );

		// A spammer over 10 seconds gets the burst plus 2 a second, no more
		var spam = new PicassoTokenBucket( "s", 2f, 10f, 0.0 );
		taken = 0;
		for ( int frame = 0; frame <= 600; frame++ )
			for ( int i = 0; i < 20; i++ )
				if ( spam.Take( frame / 60.0 ) ) taken++;
		if ( taken < 29 || taken > 31 ) failures.Add( $"10 s of spam took {taken}, not about 30" );

		// It never holds more than the burst, and a clock step back adds nothing
		var idle = new PicassoTokenBucket( "i", 2f, 10f, 0.0 );
		if ( !idle.IsFull( 1000.0 ) || idle.Tokens > 10f ) failures.Add( "An idle bucket went past its burst" );
		for ( int i = 0; i < 10; i++ ) idle.Take( 1000.0 );
		if ( idle.Ready( 999.0 ) || idle.Ready( 1000.0 ) ) failures.Add( "A step back in time gave a token" );

		// Ready spends nothing
		var ready = new PicassoTokenBucket( "r", 1f, 1f, 0.0 );
		if ( !ready.Ready( 0.0 ) || !ready.Ready( 0.0 ) || !ready.Take( 0.0 ) || ready.Take( 0.0 ) ) failures.Add( "Ready spent a token" );

		// Keys are separate; no key is refused; full buckets are pruned, busy ones kept
		var buckets = new PicassoTokenBuckets( 2f, 3f );
		for ( int i = 0; i < 3; i++ ) buckets.Take( "x", 0.0 );
		if ( buckets.Take( "x", 0.0 ) ) failures.Add( "Key x took past its burst" );
		if ( !buckets.Take( "y", 0.0 ) ) failures.Add( "Key y paid for key x" );
		if ( buckets.Take( "", 0.0 ) || buckets.Take( null, 0.0 ) ) failures.Add( "A take without a key went through" );
		if ( buckets.Refused != 3 ) failures.Add( $"Refused counted {buckets.Refused}, not 3" );
		// At 0.5 s x has 1 of 3 (kept), y is full again (dropped)
		buckets.Prune( 0.5 );
		if ( buckets.Count != 1 ) failures.Add( $"Pruning at 0.5 s left {buckets.Count}, not just the refilling one" );
		buckets.Prune( 10.0 );
		if ( buckets.Count != 0 ) failures.Add( $"Full buckets weren't pruned ({buckets.Count} left)" );
		if ( !buckets.Take( "x", 10.0 ) ) failures.Add( "A pruned key didn't start full" );

		return failures;
	}
}
