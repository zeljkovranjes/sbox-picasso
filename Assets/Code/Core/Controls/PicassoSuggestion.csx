/// <summary>
/// One row offered by <see cref="PicassoSuggestField"/>: what it stands for (<see cref="Key"/>, with <see cref="Kind"/>
/// for its owner), its name, a second line, and its picture: an image path, <c>avatar:&lt;steamid&gt;</c>, a
/// <c>thumb:</c> model path, or "" for the line icon <see cref="Icon"/>. Plain data.
/// </summary>
public sealed class PicassoSuggestion
{
	public string Key { get; set; } = "";
	public string Kind { get; set; } = "";
	public string Name { get; set; } = "";
	public string Sub { get; set; } = "";
	public string Picture { get; set; } = "";
	public string Icon { get; set; } = "";

	/// <summary>A round picture (a player's avatar); square otherwise (models, cosmetics, games).</summary>
	public bool Round { get; set; }
}
