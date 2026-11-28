/// <summary>The workshop's numbers for the Stats tab. Plain data.</summary>
public sealed class PicassoModerationStats
{
	public int Shares { get; set; }
	public int Open { get; set; }
	public int Held { get; set; }
	public int Deleted { get; set; }
	public int Bans { get; set; }
	public int Moderators { get; set; }
	public int Requests { get; set; }
	/// <summary>Automated review calls and tokens today (UTC), the daily call budget, submissions waiting for it.</summary>
	public int JevCalls { get; set; }
	public long JevTokens { get; set; }
	public int JevBudget { get; set; }
	public int Pending { get; set; }
	/// <summary>Submissions the server's word list decided alone today (the automated review unreachable or out of budget).</summary>
	public int JevFallbacks { get; set; }
}
