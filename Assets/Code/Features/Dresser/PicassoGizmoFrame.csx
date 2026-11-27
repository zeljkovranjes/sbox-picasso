/// <summary>Where a picked item's joint is and which way it faces (its axes), and how much the body is scaled there: the gizmo's frame.</summary>
public sealed class PicassoGizmoFrame
{
	public Vector3 Pivot { get; set; }
	public Rotation Axes { get; set; } = Rotation.Identity;
	public float Scale { get; set; } = 1f;
}
