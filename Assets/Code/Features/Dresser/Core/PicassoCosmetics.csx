/// <summary>
/// The cosmetics a character wears, in the order they were put on, and which of your s&box avatar's own items you took
/// off (see <see cref="PicassoAvatarClothes"/>). Plain data, saved as JSON.
/// </summary>
public sealed class PicassoCosmetics
{
	public List<PicassoCosmetic> Worn { get; set; } = new List<PicassoCosmetic>();

	/// <summary>Your avatar's items taken off (their clothing paths, in order): the game's dressing is hidden for them.</summary>
	public List<string> Removed { get; set; } = new List<string>();

	/// <summary>The avatar (an md5 of the game's avatar text) the avatar items were last matched to; "" before the first.</summary>
	public string AvatarFrom { get; set; } = "";
}
