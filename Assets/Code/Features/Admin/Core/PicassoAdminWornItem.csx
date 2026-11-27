/// <summary>One thing a player wears now, as the admin page lists it to block: its kind, key and name.</summary>
public sealed class PicassoAdminWornItem
{
	/// <summary><see cref="PicassoAdminItemKind"/>: an effect (keyed by fingerprint) or a cosmetic (by clothing path).</summary>
	public string Kind { get; set; } = "";

	public string Key { get; set; } = "";

	public string Name { get; set; } = "";
}
