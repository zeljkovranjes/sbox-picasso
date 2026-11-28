/// <summary>
/// One line of a player's inbox: a system notice (<see cref="Kind"/> "notice", with its <see cref="Type"/>), a staff
/// message or a reply in a thread. <see cref="Share"/>/<see cref="ShareName"/> name the share a notice is about;
/// <see cref="Stars"/> is a review's stars, or the upvotes counted today. <see cref="At"/> is ms since 1970 UTC.
/// Plain data.
/// </summary>
public sealed class PicassoInboxItem
{
	public string Id { get; set; } = "";
	public string Thread { get; set; } = "";
	public string Kind { get; set; } = "";
	public string Type { get; set; } = "";
	public string Share { get; set; } = "";
	public string ShareName { get; set; } = "";
	public int Stars { get; set; }
	public string From { get; set; } = "";
	public string FromName { get; set; } = "";
	public string FromRole { get; set; } = "";
	public string Text { get; set; } = "";
	public long At { get; set; }
	public bool Read { get; set; }
	public bool CanReply { get; set; }
}
