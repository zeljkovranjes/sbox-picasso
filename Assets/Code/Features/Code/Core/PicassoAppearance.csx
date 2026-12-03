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

	/// <summary>The painted skins (one per skin material painted on).</summary>
	public List<PicassoAppearancePicture> Pictures { get; set; } = new List<PicassoAppearancePicture>();

	/// <summary>
	/// Your paint's layers as the Layers list shows them, bottom first (<c>Paint.Layer( … )</c>); each stroke names its
	/// layer by id. Null for paint made before layers: every stroke on one layer.
	/// </summary>
	public List<PicassoPaintSheet> PaintSheets { get; set; }

	/// <summary>The layer you were painting on (kept with the paint JSON; the code doesn't write it).</summary>
	public int PaintActiveSheet { get; set; }

	/// <summary>The skins worn on weapons.</summary>
	public List<PicassoAppearanceWeapon> Weapons { get; set; } = new List<PicassoAppearanceWeapon>();

	/// <summary>
	/// Your first-person view model as view model code (<see cref="PicassoViewModelCode"/>, its <c>ViewModel.…</c> and
	/// <c>Weapon( … ).ViewModel.…</c> statements); "" for the game's own. Yours alone: outfits don't carry it.
	/// </summary>
	public string ViewModel { get; set; } = "";

	/// <summary>The stickers worn (body, cosmetics, weapons), each by its design's name: <c>Sticker( "…" ).On( … )…</c>.</summary>
	public List<PicassoStickerPlacement> Stickers { get; set; } = new List<PicassoStickerPlacement>();

	/// <summary>Your s&box avatar's own items taken off (clothing paths): <c>Avatar.TakeOff( item );</c>. Yours alone: outfits don't carry it.</summary>
	public List<string> AvatarRemoved { get; set; } = new List<string>();

	/// <summary>Whether it carries paint.</summary>
	public bool HasPaint() => PaintModel != "" || Pictures.Count > 0;
}
