/// <summary>
/// What <see cref="PicassoPostFxSystem"/> keeps in <c>picasso/postfx.json</c> (FileSystem.Data, this player only):
/// whether the look is on (off until the player turns it on), the look itself and the preset it came from, and whether
/// effects draw with their high-quality shaders (<see cref="HighQualityEffects"/>). Engine-free.
/// </summary>
public sealed class PicassoPostFxPrefs
{
	/// <summary>Whether the look shows on the player's camera.</summary>
	public bool Enabled { get; set; }

	/// <summary>The preset the look matches ("" for a custom look).</summary>
	public string Preset { get; set; } = "";

	public PicassoPostFxLook Look { get; set; } = new PicassoPostFxLook();

	/// <summary>
	/// Whether effects use the high-quality shaders where a layer's shader has one (Lit smoke as Billow, Fire as Blaze,
	/// Ribbon as Aurora; see the Effects runtime). Off by default: they cost more on a slow machine.
	/// </summary>
	public bool HighQualityEffects { get; set; }

	/// <summary>Repairs a loaded file: a missing look, values out of range, a preset name that no longer exists.</summary>
	public void Repair()
	{
		if ( Look is null ) Look = new PicassoPostFxLook();
		Look.Clamp();
		Preset = PicassoPostFxPresets.NameOf( Look );
	}
}
