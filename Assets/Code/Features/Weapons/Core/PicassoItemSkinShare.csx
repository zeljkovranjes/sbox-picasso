/// <summary>
/// One skin as it travels (exported, published, imported): its name, the item it is for (named Weapon, as the
/// workshop's contract has it; a cosmetic's model path for a cosmetic), its code, and the effects its code attaches
/// (name and script each), so an imported skin brings them into the effects library. Payloads to other players leave
/// <see cref="Effects"/> empty: effects travel on the effects network path.
/// </summary>
public sealed class PicassoItemSkinShare
{
	public string Name { get; set; } = "";
	public string Weapon { get; set; } = "";
	public string Source { get; set; } = "";
	public List<PicassoItemSkinEffect> Effects { get; set; } = new List<PicassoItemSkinEffect>();
}
