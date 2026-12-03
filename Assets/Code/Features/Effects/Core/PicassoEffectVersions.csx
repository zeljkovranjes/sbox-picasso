/// <summary>
/// One effect's saved versions, oldest first, and what was being changed and not saved when the workspace closed (its
/// draft), as <see cref="PicassoEffectHistory"/> keeps them.
/// </summary>
public sealed class PicassoEffectVersions
{
	/// <summary>The library effect's id (<see cref="PicassoEffect.Id"/>).</summary>
	public string Id { get; set; } = "";
	public List<PicassoEffectVersion> Versions { get; set; } = new List<PicassoEffectVersion>();
	/// <summary>The unsaved draft's name and script ("" for none).</summary>
	public string DraftName { get; set; } = "";
	public string DraftSource { get; set; } = "";
}
