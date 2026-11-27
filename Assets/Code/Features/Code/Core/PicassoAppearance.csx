/// <summary>
/// One appearance as the appearance code describes it: an outfit (look, cosmetics; its name and character), the effects
/// it wears (each a name and its script), the paint painted on (the model it was painted on, and each layer's picture
/// as base64 PNG) and the skins worn on weapons. Engine-free: <see cref="PicassoAppearanceCodeSystem"/> turns the
/// outfit's effects and paint JSON into these lists and back, so <see cref="PicassoOutfit.Effects"/> and
/// <see cref="PicassoOutfit.Paint"/> stay empty here.
/// </summary>
public sealed class PicassoAppearance
{
	public PicassoOutfit Outfit { get; set; } = new PicassoOutfit();

	/// <summary>The effects worn, in the order put on.</summary>
	public List<PicassoEffectShare> Effects { get; set; } = new List<PicassoEffectShare>();

	/// <summary>The body model the paint was painted on; "" with <see cref="Pictures"/> empty for no paint.</summary>
	public string PaintModel { get; set; } = "";

	/// <summary>The painted layers.</summary>
	public List<PicassoAppearancePicture> Pictures { get; set; } = new List<PicassoAppearancePicture>();

	/// <summary>The skins worn on weapons.</summary>
	public List<PicassoAppearanceWeapon> Weapons { get; set; } = new List<PicassoAppearanceWeapon>();

	/// <summary>Whether it carries paint.</summary>
	public bool HasPaint() => PaintModel != "" || Pictures.Count > 0;
}
