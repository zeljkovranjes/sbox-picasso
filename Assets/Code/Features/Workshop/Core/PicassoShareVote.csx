/// <summary>
/// One player's vote on a share, a row of the host's vote table: which share, who (Steam id, as text), up (1) or down
/// (-1), when (UTC ticks, host clock). Plain data.
/// </summary>
public sealed class PicassoShareVote
{
	public string Share { get; set; } = "";
	public string Voter { get; set; } = "";
	public int Value { get; set; }
	public long At { get; set; }
}
