/// <summary>
/// One thing a player published to the server's workshop: an outfit (for the character it was made on), an effect
/// (tagged with the body part it sits on), a weapon skin or cosmetic skin (for the weapon or cosmetic it was made on), a
/// weapon effect, or a finish; its name and description, who published it and when, its votes and reports, and the
/// thing itself as its own JSON (<see cref="Item"/>). The host keeps everything; a listing (<see cref="Listing"/>)
/// carries no item, no fingerprint and nobody's votes or reports, only the counts the host made. Plain data.
/// </summary>
public sealed class PicassoShare
{
	public string Id { get; set; } = "";

	/// <summary>One of <see cref="PicassoShareRules"/>' kinds: "outfit", "effect", "skin", "cosmetic-skin", "weapon-effect", "finish".</summary>
	public string Kind { get; set; } = "";

	/// <summary>The player model an outfit was made on; empty for every other kind.</summary>
	public string Model { get; set; } = "";

	/// <summary>
	/// What a skin was made on, or a weapon effect was published from: a weapon's key (its world model path) or a
	/// cosmetic's clothing path; empty for other kinds (and a weapon effect published with no weapon held).
	/// </summary>
	public string Target { get; set; } = "";

	/// <summary>The body part an effect sits on ("head", "torso" …); empty for other kinds or an effect on no one part.</summary>
	public string Part { get; set; } = "";

	public string Name { get; set; } = "";
	public string Description { get; set; } = "";

	/// <summary>Who published it: their Steam id, as text, and their name then.</summary>
	public string Author { get; set; } = "";
	public string AuthorName { get; set; } = "";

	/// <summary>The author's workshop role, from the cloud workshop's server: "admin", "moderator" or "" (green names for moderators).</summary>
	public string AuthorRole { get; set; } = "";

	/// <summary>Its average review stars (0 for none) and how many reviews it has (cloud workshop).</summary>
	public float Rating { get; set; }
	public int Ratings { get; set; }

	/// <summary>
	/// The automated review: "approved" (live), "pending" (in review), "held" (waiting for staff) or "denied". Others
	/// only ever see approved shares; the author sees theirs as in review until then. Host-kept shares are approved.
	/// </summary>
	public string ReviewState { get; set; } = "approved";

	/// <summary>When it was published, in UTC ticks (host clock).</summary>
	public long Created { get; set; }

	/// <summary>Words from what it holds (cosmetics, effect names, words in its code), for search; the host's.</summary>
	public string Words { get; set; } = "";

	/// <summary>The effects it holds, by name, '|' between (an outfit's, or an effect's own); the host's.</summary>
	public string Effects { get; set; } = "";

	/// <summary>The finishes it uses, by name, '|' between (an outfit's paints and cosmetics, a finish's own); the host's.</summary>
	public string Finishes { get; set; } = "";

	/// <summary>The cosmetics (clothing paths) an outfit wears, '|' between; the host's.</summary>
	public string Items { get; set; } = "";

	/// <summary>Whether it holds code (a script, or an outfit's effects).</summary>
	public bool HasCode { get; set; }

	/// <summary>Unpublished by its author: kept on the host and shown only to them, to publish again or delete.</summary>
	public bool Hidden { get; set; }

	/// <summary>Hidden after reports (see <see cref="PicassoShareTally.ShouldHold"/>): shown only to its author and the host.</summary>
	public bool Held { get; set; }

	/// <summary>How long it has been held, in seconds the host ran; deleted after the server policy's hours.</summary>
	public double HeldSeconds { get; set; }

	/// <summary>Whether its author's edit has cleared its reports already (that happens once).</summary>
	public bool ReportsCleared { get; set; }

	/// <summary>The fingerprint of what it holds (<see cref="PicassoFingerprint.Of"/>): the host's duplicate check; empty in a listing.</summary>
	public string Fingerprint { get; set; } = "";

	/// <summary>
	/// How many voted it up and down, its trend (recent votes, newer counting more) and how many reported it: the host's
	/// counts, kept here as a summary; who voted and reported lives in the host's own tables (<see cref="PicassoShareTally"/>),
	/// never in the share, so a popular share's record can't grow.
	/// </summary>
	public int Ups { get; set; }
	public int Downs { get; set; }
	public float Trend { get; set; }
	public int Reported { get; set; }

	/// <summary>How many players used it (Wear, Use, Keep a copy), each once: the Steam Workshop's subscribers.</summary>
	public int Uses { get; set; }
	/// <summary>How many players hearted it (the cloud workshop's count; 0 where it isn't kept).</summary>
	public int Favourites { get; set; }

	/// <summary>The outfit, effect, skin or finish, as its own JSON; empty in a listing.</summary>
	public string Item { get; set; } = "";

	/// <summary>Ups less downs.</summary>
	public int Score() => Ups - Downs;

	/// <summary>Whether everyone sees it: neither unpublished nor held after reports.</summary>
	public bool IsListed() => !Hidden && !Held;

	/// <summary>
	/// A copy without the item: what a listing carries (the fingerprint stays, 16 characters, so a client can tell a
	/// workshop item when it sees one, for the server's "effects from the workshop" rule); <paramref name="withReports"/>
	/// keeps the report count (for its author and the host's moderation).
	/// </summary>
	public PicassoShare Listing( bool withReports )
	{
		var copy = new PicassoShare();
		copy.Id = Id;
		copy.Kind = Kind;
		copy.Model = Model;
		copy.Target = Target;
		copy.Part = Part;
		copy.Name = Name;
		copy.Description = Description;
		copy.Author = Author;
		copy.AuthorName = AuthorName;
		copy.Created = Created;
		copy.Words = Words;
		copy.Fingerprint = Fingerprint;
		copy.Effects = Effects;
		copy.Finishes = Finishes;
		copy.Items = Items;
		copy.HasCode = HasCode;
		copy.Hidden = Hidden;
		copy.Held = Held;
		copy.Ups = Ups;
		copy.Downs = Downs;
		copy.Uses = Uses;
		copy.Favourites = Favourites;
		copy.Trend = Trend;
		copy.AuthorRole = AuthorRole;
		copy.Rating = Rating;
		copy.Ratings = Ratings;
		copy.ReviewState = ReviewState;
		copy.Reported = withReports ? Reported : 0;
		return copy;
	}
}
