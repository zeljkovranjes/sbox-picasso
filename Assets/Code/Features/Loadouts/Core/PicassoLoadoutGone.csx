/// <summary>A deleted loadout and its place, for Undo (<c>PicassoLoadoutSystem.Restore</c>).</summary>
public sealed class PicassoLoadoutGone
{
	public PicassoLoadout Loadout { get; set; }
	public int Index { get; set; }
}
