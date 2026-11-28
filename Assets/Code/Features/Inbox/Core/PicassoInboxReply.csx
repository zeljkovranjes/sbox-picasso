/// <summary>One answer of the <c>inbox</c> op, every action's fields in one shape. Plain data.</summary>
public sealed class PicassoInboxReply
{
	public bool Ok { get; set; }
	public string Error { get; set; } = "";
	public string Answer { get; set; } = "";
	public int Wait { get; set; }
	public string Next { get; set; } = "";
	public bool More { get; set; }
	public int Unread { get; set; }
	public List<PicassoInboxItem> Items { get; set; } = new List<PicassoInboxItem>();
	public bool MuteUpvotes { get; set; }
	public bool MuteReviews { get; set; }
	/// <summary>The most characters a reply may have.</summary>
	public int ReplyChars { get; set; }
	/// <summary>Replies you can still send today.</summary>
	public int RepliesLeft { get; set; }
}
