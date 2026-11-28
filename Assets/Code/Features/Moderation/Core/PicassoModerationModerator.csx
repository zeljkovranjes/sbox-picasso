/// <summary>A moderator: who, since when (ms), granted by whom. Plain data.</summary>
public sealed class PicassoModerationModerator
{
	public string SteamId { get; set; } = "";
	public string Name { get; set; } = "";
	public long At { get; set; }
	public string By { get; set; } = "";
}
