/// <summary>
/// One skin as it travels (exported, published, imported): its name, the item it is for (named Weapon, as the
/// workshop's contract has it; a cosmetic's model path for a cosmetic), its code (look and script), the effects its
/// code attaches (name and script each), so an imported skin brings them into the effects library, and the sticker
/// designs of yours its stickers name (<see cref="PicassoItemStickerDesign"/>). Payloads to other players leave
/// <see cref="Effects"/> and <see cref="Designs"/> empty: effects travel on the effects network path, designs once in
/// the payload's own list.
/// </summary>
public sealed class PicassoItemSkinShare
{
	public string Name { get; set; } = "";
	public string Weapon { get; set; } = "";
	public string Source { get; set; } = "";
	public List<PicassoItemSkinEffect> Effects { get; set; } = new List<PicassoItemSkinEffect>();
	public List<PicassoItemStickerDesign> Designs { get; set; } = new List<PicassoItemStickerDesign>();
}
