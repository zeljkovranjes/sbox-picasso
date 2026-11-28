/// <summary>One line of the moderation log: when (ms), who, as what role, did what to what, why. Plain data.</summary>
public sealed class PicassoModerationAudit
{
	public long At { get; set; }
	public string Actor { get; set; } = "";
	public string ActorName { get; set; } = "";
	public string Role { get; set; } = "";
	public string Action { get; set; } = "";
	public string Target { get; set; } = "";
	public string Reason { get; set; } = "";
	public string IpHash { get; set; } = "";
}
