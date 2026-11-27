/// <summary>What a gizmo operation edits: an item's offset from its joint (inches, along the joint's axes), its turn and its size.</summary>
public sealed class PicassoGizmoPose
{
	public Vector3 Offset { get; set; }
	public Rotation Turn { get; set; } = Rotation.Identity;
	public float Size { get; set; } = 1f;

	public PicassoGizmoPose Copy()
	{
		var copy = new PicassoGizmoPose();
		copy.Offset = Offset;
		copy.Turn = Turn;
		copy.Size = Size;
		return copy;
	}
}
