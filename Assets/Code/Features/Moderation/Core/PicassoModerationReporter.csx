/// <summary>Someone who reported a share: how often they report and whether a moderator marked them abusive. Plain data.</summary>
public sealed class PicassoModerationReporter
{
	public string SteamId { get; set; } = "";
	public string Name { get; set; } = "";
	public string Reason { get; set; } = "";
	public long At { get; set; }
	public int Filed { get; set; }
	public bool Abusive { get; set; }
}
