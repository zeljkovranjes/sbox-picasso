/// <summary>
/// What other players need to dress your items as you see them (<see cref="PicassoWeaponSystem.ExportAll"/>): the skin
/// in use on each item (name left out) and your own finishes those skins use.
/// </summary>
public sealed class PicassoItemSkinPayload
{
	public List<PicassoItemSkinShare> Items { get; set; } = new List<PicassoItemSkinShare>();
	public List<PicassoItemFinishShare> Finishes { get; set; } = new List<PicassoItemFinishShare>();
}
