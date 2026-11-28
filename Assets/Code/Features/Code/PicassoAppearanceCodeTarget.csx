/// <summary>
/// Another player's appearance opened as code (the server admin's "Customise"): their name, the model their body
/// shows and that body (for what the code may name), and their look, cosmetics, paint and effects sections as the
/// network carries them. Save hands the edited sections back through <see cref="Saved"/> (the host then writes them
/// in place of the player's own); nothing is tried on you and nothing of yours changes.
/// </summary>
public sealed class PicassoAppearanceCodeTarget
{
	/// <summary>The player's name, for the window's title.</summary>
	public string Name { get; set; } = "";

	/// <summary>The model their body shows (the look and cosmetics are made for it).</summary>
	public string Model { get; set; } = "";

	/// <summary>Their body here (its skins, body groups and morphs are what the code may name); null when not seen.</summary>
	public SkinnedModelRenderer Body { get; set; }

	/// <summary>The sections (<c>PicassoAppearanceLook</c>, <c>PicassoAppearanceCosmetics</c>, paint, <c>PicassoAppearanceEffects</c> JSON; "" for none).</summary>
	public string Look { get; set; } = "";
	public string Cosmetics { get; set; } = "";
	public string Paint { get; set; } = "";
	public string Effects { get; set; } = "";

	/// <summary>Told the target with the sections as saved.</summary>
	public System.Action<PicassoAppearanceCodeTarget> Saved { get; set; }
}
