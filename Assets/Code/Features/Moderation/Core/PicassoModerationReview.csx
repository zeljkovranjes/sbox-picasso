/// <summary>A review someone reported, as the queue answers it. <see cref="At"/> is ms since 1970 UTC. Plain data.</summary>
public sealed class PicassoModerationReview
{
	public string Id { get; set; } = "";
	public string Share { get; set; } = "";
	public string ShareName { get; set; } = "";
	public string Author { get; set; } = "";
	public string AuthorName { get; set; } = "";
	public int Stars { get; set; }
	public string Text { get; set; } = "";
	public long At { get; set; }
}
