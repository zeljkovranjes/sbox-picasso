/// <summary>An invite this player got: who asks (Steam id and name), to which section, and when it arrived (seconds).</summary>
public sealed class PicassoCoEditInvite
{
	public string Owner { get; set; } = "";
	public string OwnerName { get; set; } = "";
	public string Feature { get; set; } = "";
	public float HeardAt { get; set; }

	/// <summary>What the invite says ("Ann invites you to paint their character with them.").</summary>
	public string Words => (OwnerName == "" ? "A player" : OwnerName) + " invites you to " + PicassoCoEditRules.Verb( Feature ) + " their character with them.";
}
