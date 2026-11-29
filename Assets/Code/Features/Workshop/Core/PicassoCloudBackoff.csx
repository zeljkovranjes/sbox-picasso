/// <summary>
/// When a cloud link may start its next request, from how its requests turned out. Every request that gets nothing
/// (the server or the player's network down, a request refused before it left) makes the engine print a
/// "HttpRequestException" line, so failures slow the link down instead of each queued request failing in turn:
/// - after a failure only one request is on its way at a time;
/// - and none starts until a pause has passed: <see cref="FirstSeconds"/> after the first failure, doubling with each
///   one after it, at most <see cref="MostSeconds"/>;
/// - the first answer ends it all at once.
/// A server that stays unreachable costs a handful of lines in the first minutes and then one every 5 minutes.
/// </summary>
public sealed class PicassoCloudBackoff
{
	public const double FirstSeconds = 2.0;
	public const double MostSeconds = 300.0;

	/// <summary>Failures since the last answer.</summary>
	public int Fails { get; private set; }

	/// <summary>No request starts before this time (seconds, the link's clock).</summary>
	public double HoldUntil { get; private set; }

	/// <summary>Whether a request may start now, with <paramref name="flying"/> on their way.</summary>
	public bool MayStart( double now, int flying ) => now >= HoldUntil && (Fails == 0 || flying == 0);

	/// <summary>A request was answered: back to full speed.</summary>
	public void Answered()
	{
		Fails = 0;
		HoldUntil = 0.0;
	}

	/// <summary>A request got nothing at <paramref name="now"/>.</summary>
	public void Missed( double now )
	{
		Fails++;
		var pause = Math.Min( MostSeconds, FirstSeconds * Math.Pow( 2.0, Math.Min( Fails - 1, 16 ) ) );
		HoldUntil = Math.Max( HoldUntil, now + pause );
	}
}
