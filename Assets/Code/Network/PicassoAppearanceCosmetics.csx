/// <summary>The cosmetics section sent to other players: the character (model path) they are for, and what it wears.</summary>
public sealed class PicassoAppearanceCosmetics
{
	public string Character { get; set; } = "";
	public List<PicassoCosmetic> Worn { get; set; } = new List<PicassoCosmetic>();
}
