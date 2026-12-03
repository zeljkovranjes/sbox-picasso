/// <summary>
/// One thing in the moderation queue (<c>mod do=queue</c>): a share, a review, a display name or an inbox reply
/// (<see cref="Kind"/>) by its id (<see cref="Ref"/>: a name's is its owner's Steam id), why it is here
/// (<see cref="State"/>: waiting for the automatic check or for staff, held, reported, or denied), whose it is, its text,
/// when it was written and when the automatic check runs (<see cref="Due"/>, 0 when it waits for staff), who decided,
/// the word the filter matched, and for shares and reviews their details, reports and the automated review's scores.
/// Plain data.
/// </summary>
public sealed class PicassoModerationEntry
{
	public const string ShareKind = "share";
	public const string ReviewKind = "review";
	public const string NameKind = "name";
	public const string ReplyKind = "reply";

	public const string PendingState = "pending";
	public const string HeldState = "held";
	public const string ReportedState = "reported";
	public const string DeniedState = "denied";

	public string Kind { get; set; } = ShareKind;
	public string Ref { get; set; } = "";
	public string State { get; set; } = PendingState;
	public string Owner { get; set; } = "";
	public string OwnerName { get; set; } = "";
	/// <summary>The name, the review's or reply's text, or the share's name.</summary>
	public string Text { get; set; } = "";
	/// <summary>When it was written (or, denied, decided), ms since 1970.</summary>
	public long At { get; set; }
	/// <summary>When the automatic check runs, ms since 1970; 0 when it waits for staff.</summary>
	public long Due { get; set; }
	/// <summary>Who decided: "", "jev", "regex-fallback", "regex-recheck", "words" (the word filter) or "staff".</summary>
	public string ReviewedBy { get; set; } = "";
	/// <summary>The word the filter matched; "" for none.</summary>
	public string Word { get; set; } = "";
	public PicassoModerationShare Share { get; set; }
	public PicassoModerationReview Review { get; set; }
	public string Reasons { get; set; } = "";
	public int Reporters { get; set; }
	public PicassoModerationJev Jev { get; set; }

	/// <summary>The id decisions take (<c>ref=</c>).</summary>
	public string TargetId => Ref ?? "";

	public bool IsReview => Kind == ReviewKind;

	public bool IsShare => Kind == ShareKind;

	public bool Held => State == HeldState;

	public bool Denied => State == DeniedState;

	public bool Deleted => Share is not null && Share.Deleted;

	/// <summary>Held by the automated review rather than by reports.</summary>
	public bool IsAuto => State == HeldState && Reporters <= 0 && Jev is not null;
}
