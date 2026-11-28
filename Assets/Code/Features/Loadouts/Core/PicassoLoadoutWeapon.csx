/// <summary>
/// One weapon in a loadout's weapons section: its key (model path), and either <see cref="Original"/> (as made) or the
/// skin in use as its whole share JSON (name, code, attached effects), so it comes back even where it was deleted.
/// </summary>
public sealed class PicassoLoadoutWeapon
{
	public string Weapon { get; set; } = "";
	public bool Original { get; set; }
	public string Skin { get; set; } = "";
}
