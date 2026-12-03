/// <summary>
/// The answer of <c>mod do=queue</c>: a page of <see cref="Items"/>, the next page's cursor, and how many things wait
/// for a person and were denied lately. Plain data; read like <see cref="PicassoModerationReply"/>.
/// </summary>
public sealed class PicassoModerationQueueReply
{
	public bool Ok { get; set; }
	public string Error { get; set; } = "";
	public int Wait { get; set; }
	public List<PicassoModerationEntry> Items { get; set; } = new List<PicassoModerationEntry>();
	public bool More { get; set; }
	public string Next { get; set; } = "";
	public int Waiting { get; set; }
	public int Denied { get; set; }
}
