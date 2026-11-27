/// <summary>
/// An item's skins: the item (its model path, the key every feature uses: a weapon's world model, a cosmetic's
/// model), its display name as last seen, the skins, and which one is used (-1: none, the item as made).
/// </summary>
public sealed class PicassoItemSkinSet
{
	public string Item { get; set; } = "";
	public string Name { get; set; } = "";
	public int Active { get; set; } = -1;
	public List<PicassoItemSkin> Skins { get; set; } = new List<PicassoItemSkin>();
}
