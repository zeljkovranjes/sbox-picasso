/// <summary>
/// A share as the moderation ops answer it: the listing's fields a moderator reads, with whether it was deleted
/// (a moderator's delete is soft for 30 days and can be restored). Plain data.
/// </summary>
public sealed class PicassoModerationShare
{
	public string Id { get; set; } = "";
	public string Kind { get; set; } = "";
	/// <summary>The character an outfit was made on, what a skin was made for, an effect's body part (trying it on needs them).</summary>
	public string Model { get; set; } = "";
	public string Target { get; set; } = "";
	public string Part { get; set; } = "";
	/// <summary>The automated review's state: "pending", "approved", "held", "denied".</summary>
	public string ReviewState { get; set; } = "";
	public string Name { get; set; } = "";
	public string Description { get; set; } = "";
	public string Author { get; set; } = "";
	public string AuthorName { get; set; } = "";
	public string AuthorRole { get; set; } = "";
	/// <summary>.NET UTC ticks.</summary>
	public long Created { get; set; }
	public string Words { get; set; } = "";
	public string Effects { get; set; } = "";
	public string Finishes { get; set; } = "";
	public string Items { get; set; } = "";
	public bool HasCode { get; set; }
	public bool Hidden { get; set; }
	public bool Held { get; set; }
	public bool Deleted { get; set; }
	public int Ups { get; set; }
	public int Downs { get; set; }
	public int Reported { get; set; }
	/// <summary>The automated review's scores, when it looked at this share.</summary>
	public PicassoModerationJev Jev { get; set; }
}
