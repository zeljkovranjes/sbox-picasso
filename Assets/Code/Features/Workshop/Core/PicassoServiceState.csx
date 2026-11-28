/// <summary>
/// One service the cloud workshop depends on, as the server's <c>status</c> op tells it: its name ("Steam",
/// "Automated review", "Cloudflare", "Workshop"), its state ("ok", "degraded" or "down"), the words a player reads
/// when it isn't ok, and since when (milliseconds since 1970, 0 when unknown). Plain data.
/// </summary>
public sealed class PicassoServiceState
{
	public string Name { get; set; } = "";
	public string State { get; set; } = "ok";
	public string Message { get; set; } = "";
	public long Since { get; set; }
}
