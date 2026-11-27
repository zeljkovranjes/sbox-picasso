/// <summary>
/// One player's report of a share, a row of the host's report table: which share, who (Steam id, as text), why (one of
/// <see cref="PicassoShareRules.ReportReasons"/>), when (UTC ticks, host clock). Plain data.
/// </summary>
public sealed class PicassoShareReport
{
	public string Share { get; set; } = "";
	public string Reporter { get; set; } = "";
	public string Reason { get; set; } = "";
	public long At { get; set; }
}
