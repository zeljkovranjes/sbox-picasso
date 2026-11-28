/// <summary>
/// One weapon's skin in appearance code: the weapon (its key, the world model's path), and the skin by its saved name,
/// its code (<see cref="PicassoItemSkinSource"/>), or both (a named skin brought along); or the weapon as made
/// (<see cref="Original"/>: <c>Weapon( "…" ).Original();</c>, no skin in use, your skins kept), or a named skin put back
/// to the plain look (<see cref="Plain"/>: <c>Weapon( "…" ).Skin( "X" ).Original();</c>).
/// </summary>
public sealed class PicassoAppearanceWeapon
{
	public string Weapon { get; set; } = "";
	public string Skin { get; set; } = "";
	public string Source { get; set; } = "";
	public bool Original { get; set; }
	public bool Plain { get; set; }
}
