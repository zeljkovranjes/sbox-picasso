/// <summary>
/// One weapon's skin in appearance code: the weapon (its key, the world model's path), and the skin by its saved name,
/// its code (<see cref="PicassoItemSkinSource"/>), or both (a named skin brought along).
/// </summary>
public sealed class PicassoAppearanceWeapon
{
	public string Weapon { get; set; } = "";
	public string Skin { get; set; } = "";
	public string Source { get; set; } = "";
}
