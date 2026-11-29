/// <summary>
/// Engine-free checks of <see cref="PicassoDresserCacheTrim"/>: entries in use are never let go, those unused too long
/// always are, and of the rest only the most recent few are kept. <see cref="Run"/> returns the failures.
/// </summary>
public static class PicassoDresserCacheTrimTests
{
	public static List<string> Run()
	{
		var failures = new List<string>();

		// Two bodies in use (used just now) and nothing idle: nothing goes, however small the idle allowance
		var inUse = new List<float> { 100f, 99.5f };
		if ( PicassoDresserCacheTrim.Drop( inUse, 100f, 2f, 30f, 0 ).Count != 0 ) failures.Add( "An entry in use was let go" );

		// Unused past the forget time: let go even with room to spare
		var stale = new List<float> { 100f, 50f };
		var dropped = PicassoDresserCacheTrim.Drop( stale, 100f, 2f, 30f, 4 );
		if ( dropped.Count != 1 || dropped[0] != 1 ) failures.Add( "An entry unused past the forget time was kept" );

		// Idle ones beyond the allowance: the longest unused go first
		var idle = new List<float> { 90f, 80f, 95f, 85f, 100f };
		var trimmed = PicassoDresserCacheTrim.Drop( idle, 100f, 2f, 30f, 2 );
		trimmed.Sort();
		if ( trimmed.Count != 2 || trimmed[0] != 1 || trimmed[1] != 3 ) failures.Add( "The longest unused idle entries weren't the ones let go: " + string.Join( ",", trimmed ) );

		// Many in use: none goes even past the idle allowance
		var many = new List<float>();
		for ( int i = 0; i < 12; i++ ) many.Add( 100f );
		if ( PicassoDresserCacheTrim.Drop( many, 100.5f, 2f, 30f, 1 ).Count != 0 ) failures.Add( "Entries in use were let go to keep the cache small" );

		return failures;
	}
}
