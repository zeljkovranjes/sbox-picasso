/// <summary>
/// The host's line to the server's rules (the admin feature): asked before the host accepts a player's section, so
/// rules (a section turned off, a smaller cap, a player muted) hold for everyone. Allows everything until the admin
/// feature wires it.
/// </summary>
public sealed class PicassoAppearanceAdmin
{
	/// <summary>
	/// Whether the host takes <paramref name="text"/> as section <paramref name="section"/> (see
	/// <see cref="PicassoAppearanceSystem.Sections"/>) of the player whose connection id is <paramref name="owner"/>.
	/// "" (taking a section off) should always be allowed.
	/// </summary>
	public bool Allows( Scene scene, string owner, int section, string text ) => true;
}
