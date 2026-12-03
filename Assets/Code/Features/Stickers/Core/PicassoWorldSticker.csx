/// <summary>
/// One sticker a player stuck on the world while playing (see <see cref="PicassoWorldStickerBook"/>): its number, who
/// placed it (Steam id and the name shown for them) and the placement, in world space: the point on the surface, its
/// outward normal, the turn round it (degrees), the width (inches) and the tint ("" the design's own). The design is a
/// stock sticker by name, or the placer's own (a Workshop sticker they took included) packed inline.
/// </summary>
public sealed class PicassoWorldSticker
{
	public int Id { get; set; }
	public string Owner { get; set; } = "";
	public string OwnerName { get; set; } = "";
	public PicassoStickerPlacement Placement { get; set; } = new PicassoStickerPlacement();
}
