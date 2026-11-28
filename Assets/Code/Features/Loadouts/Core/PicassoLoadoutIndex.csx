/// <summary>
/// <c>picasso/loadouts/index.json</c>: the order loadouts are listed in (number keys 1 to 9 follow it). The files are
/// the truth: a loadout whose file arrived from another PC (Steam Cloud) and isn't listed goes at the end, a listed one
/// whose file is gone is dropped (see <see cref="PicassoLoadoutBook.Rebuild"/>).
/// </summary>
public sealed class PicassoLoadoutIndex
{
	public int Version { get; set; } = PicassoLoadout.CurrentVersion;
	public List<string> Order { get; set; } = new List<string>();
}
