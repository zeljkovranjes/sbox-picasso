/// <summary>A staff thread with a player: who, the last line, when (ms), replies not yet read. Plain data.</summary>
public sealed class PicassoModerationThread
{
	public string Thread { get; set; } = "";
	public string With { get; set; } = "";
	public string WithName { get; set; } = "";
	public string Last { get; set; } = "";
	public long At { get; set; }
	public int Unread { get; set; }
}
