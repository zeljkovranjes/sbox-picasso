/// <summary>
/// What a workshop list shows: the shares that pass every filter set here ("", false, 0 or an empty list for any), in
/// one of <see cref="PicassoShareRules"/>' orders. Text filters match anywhere in the value, ignoring case; the search
/// box's filters (<see cref="PicassoShareSearch"/>) and the page's tab, profile and quick filters fill it. Plain data.
/// </summary>
public sealed class PicassoShareQuery
{
	/// <summary>The kind shown (the tab); "" for every kind.</summary>
	public string Kind { get; set; } = "";

	/// <summary>The kind asked for in the search (<c>kind:</c>); "" for any.</summary>
	public string KindFilter { get; set; } = "";

	/// <summary>The author's Steam id, as text (a profile); "" for anyone.</summary>
	public string Author { get; set; } = "";

	/// <summary>Text in the author's name (<c>author:</c>).</summary>
	public string AuthorName { get; set; } = "";

	/// <summary>The player model outfits were made on, exactly ("this character").</summary>
	public string Model { get; set; } = "";

	/// <summary>Text in the outfit's model path (<c>character:</c>, spaces as underscores).</summary>
	public string Character { get; set; } = "";

	/// <summary>"For my model": the player's character model path; only outfits made on it (or on none) show.</summary>
	public string ForModel { get; set; } = "";

	/// <summary>"For my model": the shown arms model path; only view model shares made for it (or for any arms) show.</summary>
	public string ForArms { get; set; } = "";

	/// <summary>What skins and weapon effects are for, exactly ("the weapon I hold").</summary>
	public string Target { get; set; } = "";

	/// <summary>Any of these exactly ("what I'm wearing"): a cosmetic skin's cosmetic, or a cosmetic an outfit wears.</summary>
	public List<string> Targets { get; set; } = new List<string>();

	/// <summary>Text in a weapon skin's or weapon effect's weapon path (<c>weapon:</c>, spaces as underscores).</summary>
	public string Weapon { get; set; } = "";

	/// <summary>Text in a cosmetic skin's cosmetic or an outfit's cosmetics' paths (<c>cosmetic:</c>, spaces as underscores).</summary>
	public string Cosmetic { get; set; } = "";

	/// <summary>Text in the names of the effects it holds (<c>effect:</c>).</summary>
	public string Effect { get; set; } = "";

	/// <summary>The body part effects sit on, exactly (<c>part:</c>).</summary>
	public string Part { get; set; } = "";

	/// <summary>Text in the names of the finishes it uses (<c>finish:</c>).</summary>
	public string Finish { get; set; } = "";

	/// <summary>Only shares with code, or only without (<c>code:yes</c>, <c>code:no</c>).</summary>
	public bool HasCode { get; set; }
	public bool NoCode { get; set; }

	/// <summary>Only shares scoring at least <see cref="MinVotes"/> (<c>votes:</c>).</summary>
	public bool HasMinVotes { get; set; }
	public int MinVotes { get; set; }

	/// <summary>The time span asked for (<c>within:</c> day, week, month, all); the page turns it into <see cref="Since"/>.</summary>
	public string Within { get; set; } = "";

	/// <summary>Only shares published at or after this, in UTC ticks; 0 for any time.</summary>
	public long Since { get; set; }

	/// <summary>Free words, each to be found in the name, description, author's name or contents' words.</summary>
	public List<string> Words { get; set; } = new List<string>();

	/// <summary>The order: <see cref="PicassoShareRules.Newest"/>, <see cref="PicassoShareRules.Top"/> or <see cref="PicassoShareRules.Trending"/>.</summary>
	public string Order { get; set; } = "";

	/// <summary>Also unpublished and held shares (your own: the host sends nobody else theirs).</summary>
	public bool WithUnlisted { get; set; }
}
