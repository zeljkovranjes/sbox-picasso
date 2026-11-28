/// <summary>
/// One thing in the reports queue: a reported share, a reported review, or a submission the automated review held
/// (<see cref="Kind"/> "share", "review" or "auto"; an "auto" one is a review when <see cref="Review"/> is set), why
/// ("3 spam, 1 broken"), how many reported it, whether it is held or deleted, and the automated review's scores. Plain data.
/// </summary>
public sealed class PicassoModerationEntry
{
	public const string ShareKind = "share";
	public const string ReviewKind = "review";
	public const string AutoKind = "auto";

	public string Kind { get; set; } = ShareKind;
	public PicassoModerationShare Share { get; set; }
	public PicassoModerationReview Review { get; set; }
	public string Reasons { get; set; } = "";
	public int Reporters { get; set; }
	public bool Held { get; set; }
	public bool Deleted { get; set; }
	public PicassoModerationJev Jev { get; set; }

	/// <summary>A review (reported, or held by the automated review); its actions take rv=.</summary>
	public bool IsReview => Kind == ReviewKind || (Kind == AutoKind && Review is not null);

	public bool IsAuto => Kind == AutoKind;

	/// <summary>The id the actions take: the review's (rv) or the share's (id).</summary>
	public string TargetId => IsReview ? (Review is null ? "" : Review.Id) : (Share is null ? "" : Share.Id);

	/// <summary>Whose it is: the review's writer or the share's author.</summary>
	public string Owner => IsReview ? (Review is null ? "" : Review.Author) : (Share is null ? "" : Share.Author);

	public string OwnerName => IsReview ? (Review is null ? "" : Review.AuthorName) : (Share is null ? "" : Share.AuthorName);
}
