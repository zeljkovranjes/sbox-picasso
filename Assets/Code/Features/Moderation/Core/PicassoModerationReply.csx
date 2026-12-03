/// <summary>
/// One answer of the moderation ops (<c>whoami</c>, <c>mod</c>), every op's fields in one shape. <see cref="Error"/>
/// is the server's refusal in words; <see cref="Wait"/> the seconds until a full window lets you again. Plain data.
/// </summary>
public sealed class PicassoModerationReply
{
	public bool Ok { get; set; }
	public string Error { get; set; } = "";
	public string Answer { get; set; } = "";
	public int Wait { get; set; }

	/// <summary>The cursor of the next page ("" at the end).</summary>
	public string Next { get; set; } = "";
	public bool More { get; set; }

	// whoami
	public string Role { get; set; } = "";
	/// <summary>whoami: device links waiting for this staff member's approval; count: things waiting for staff.</summary>
	public int Waiting { get; set; }
	/// <summary>count: things denied lately.</summary>
	public int Denied { get; set; }

	/// <summary>The workshop's automatic rules (<c>auto</c>).</summary>
	public PicassoModerationAuto Auto { get; set; }
	public List<PicassoModerationReporter> Reporters { get; set; } = new List<PicassoModerationReporter>();
	public List<PicassoModerationShare> Shares { get; set; } = new List<PicassoModerationShare>();
	public string Item { get; set; } = "";
	public PicassoModerationUser User { get; set; }
	public List<PicassoModerationUser> Users { get; set; } = new List<PicassoModerationUser>();
	public List<PicassoModerationDevice> Devices { get; set; } = new List<PicassoModerationDevice>();
	public List<PicassoModerationModerator> Moderators { get; set; } = new List<PicassoModerationModerator>();
	public List<PicassoModerationLink> Links { get; set; } = new List<PicassoModerationLink>();
	public List<PicassoModerationAudit> Audit { get; set; } = new List<PicassoModerationAudit>();
	public PicassoModerationStats Stats { get; set; }
	public List<PicassoModerationThread> Threads { get; set; } = new List<PicassoModerationThread>();
	public List<PicassoInboxItem> Items { get; set; } = new List<PicassoInboxItem>();
	public string Thread { get; set; } = "";
}
