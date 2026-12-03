/// <summary>
/// Where a click on your character puts the picked layer (or the whole effect) in the Effects workspace
/// (<see cref="PicassoEffectsAnchors.PlacedAt"/>): the joint it hangs from and its offset from it (forward, left, up
/// inches, as the script writes it). A class, as scripts can only take one-argument actions.
/// </summary>
public sealed class PicassoEffectsPlace
{
	public int Joint { get; set; }
	public Vector3 Offset { get; set; }
}
