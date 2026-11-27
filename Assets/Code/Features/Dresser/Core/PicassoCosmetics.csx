/// <summary>The cosmetics a character wears, in the order they were put on. Plain data, saved as JSON.</summary>
public sealed class PicassoCosmetics
{
	public List<PicassoCosmetic> Worn { get; set; } = new List<PicassoCosmetic>();
}
