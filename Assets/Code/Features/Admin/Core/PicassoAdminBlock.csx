/// <summary>
/// One thing the host forbids on this server: a share and every copy of it (by fingerprint), a cosmetic, a cosmetic
/// category or custom skins on one weapon (see <see cref="PicassoAdminItemKind"/>); for everyone or one player, until a
/// time or until unblocked. Blocks an author filter made carry that author in <see cref="Origin"/> and go with it.
/// </summary>
public sealed class PicassoAdminBlock
{
	/// <summary>What kind of thing it is (<see cref="PicassoAdminItemKind"/>).</summary>
	public string Kind { get; set; } = "";

	/// <summary>Which: a share's fingerprint, a clothing path, a category, a weapon key.</summary>
	public string Key { get; set; } = "";

	/// <summary>Its name, to list it by.</summary>
	public string Name { get; set; } = "";

	/// <summary>Who made it (a share's author's Steam id), "" when unknown.</summary>
	public string Author { get; set; } = "";

	/// <summary>The one player it applies to (Steam id), "" for everyone.</summary>
	public string Player { get; set; } = "";

	/// <summary>When it ends, in UTC ticks; 0 lasts until unblocked.</summary>
	public long Until { get; set; }

	/// <summary>When it was set, in UTC ticks.</summary>
	public long Since { get; set; }

	/// <summary>The author filter that made it (their Steam id), "" when the host blocked it by hand.</summary>
	public string Origin { get; set; } = "";

	/// <summary>Whether it applies at <paramref name="now"/> (UTC ticks).</summary>
	public bool IsActive( long now ) => Until == 0 || Until > now;
}
