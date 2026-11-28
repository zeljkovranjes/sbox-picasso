/// <summary>A player offered by <see cref="PicassoUserPicker"/>: Steam id, display name, avatar URL ("" for none) and role ("admin", "moderator", ""). Plain data.</summary>
public sealed class PicassoUserSuggestion
{
	public string SteamId { get; set; } = "";
	public string Name { get; set; } = "";
	public string Avatar { get; set; } = "";
	public string Role { get; set; } = "";
}
