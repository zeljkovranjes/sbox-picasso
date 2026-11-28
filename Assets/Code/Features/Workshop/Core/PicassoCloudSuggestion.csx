/// <summary>
/// One player the staff autocomplete found (<c>mod do=suggest</c>): Steam id, display name, Steam avatar URL ("" while
/// the server has none) and workshop role ("", "moderator", "admin"). Plain data.
/// </summary>
public sealed class PicassoCloudSuggestion
{
	public string SteamId { get; set; } = "";
	public string Name { get; set; } = "";
	public string Avatar { get; set; } = "";
	public string Role { get; set; } = "";
}
