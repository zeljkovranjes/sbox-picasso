/// <summary>
/// One piece of a workshop search: a filter (<c>key:value</c>, the value maybe in quotes) or a free word (no key), and
/// where it sits in the search text. Plain data.
/// </summary>
public sealed class PicassoShareToken
{
	/// <summary>The filter's key, lower case ("author", "kind" …); "" for a free word.</summary>
	public string Key { get; set; } = "";

	/// <summary>The filter's value, or the free word, without quotes.</summary>
	public string Value { get; set; } = "";

	/// <summary>Where it starts in the search text, and how long it is there.</summary>
	public int Start { get; set; }
	public int Length { get; set; }
}
