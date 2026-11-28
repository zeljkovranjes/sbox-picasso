/// <summary>
/// One review of a share (cloud workshop): who wrote it, their stars (1-5), the text (up to 300 characters; empty for a
/// rating only), when (UTC ticks), whether it was edited, and its automated review state (others see approved ones
/// only; you see yours in any state). Plain data, as the server sends it.
/// </summary>
public sealed class PicassoShareReview
{
	public string Id { get; set; } = "";
	public string SteamId { get; set; } = "";
	public string Name { get; set; } = "";
	/// <summary>"admin", "moderator" or "".</summary>
	public string Role { get; set; } = "";
	public int Stars { get; set; }
	public string Text { get; set; } = "";
	/// <summary>UTC ticks (the server's milliseconds are converted when the page arrives).</summary>
	public long At { get; set; }
	public bool Edited { get; set; }
	public string ReviewState { get; set; } = "approved";
}
