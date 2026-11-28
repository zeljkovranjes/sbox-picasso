/// <summary>A device waiting to be linked to a staff Steam id: its key's first hex and the code it shows. Plain data.</summary>
public sealed class PicassoModerationLink
{
	public string SteamId { get; set; } = "";
	public string Name { get; set; } = "";
	public string Key { get; set; } = "";
	public string Code { get; set; } = "";
	public long At { get; set; }
}
