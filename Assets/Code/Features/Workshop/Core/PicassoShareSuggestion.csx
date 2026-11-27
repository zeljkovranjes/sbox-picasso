/// <summary>
/// One autocomplete suggestion for the workshop's search: what it shows, the part of that matching what was typed (to
/// highlight), and the text it puts in place of what was typed. Plain data.
/// </summary>
public sealed class PicassoShareSuggestion
{
	public string Label { get; set; } = "";
	public int MatchStart { get; set; }
	public int MatchLength { get; set; }

	/// <summary>The token it completes to ("author:", or <c>effect:"Ember hands" </c>).</summary>
	public string Completion { get; set; } = "";
}
