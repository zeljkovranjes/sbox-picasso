/// <summary>
/// What the automated review (Jev) made of a submission: the risk and its confidence (0–100), the model version,
/// each noul's percent, and its verdict (<see cref="State"/> "pending", "approved", "held" or "denied"). Plain data.
/// </summary>
public sealed class PicassoModerationJev
{
	public int Risk { get; set; }
	public int Confidence { get; set; }
	public string Model { get; set; } = "";
	public List<PicassoModerationNoul> Nouls { get; set; } = new List<PicassoModerationNoul>();
	public string State { get; set; } = "";
	/// <summary>Who decided: "jev", "regex-fallback" (the automated review was unreachable or out of budget; the server's word list alone decided), "staff", or "" (still waiting).</summary>
	public string ReviewedBy { get; set; } = "";
	/// <summary>When the queued review runs (ms since 1970).</summary>
	public long ReviewAfter { get; set; }
}
