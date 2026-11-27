/// <summary>
/// A gizmo operation under way, started from a key (G, R, S) or by dragging a handle: what it changes
/// (<see cref="PicassoTransformGizmo.Move"/>, <see cref="PicassoTransformGizmo.Rotate"/> or
/// <see cref="PicassoTransformGizmo.Scale"/>), along which axis (-1 for none), from where the mouse was, the pose it
/// started from, and any number typed.
/// </summary>
public sealed class PicassoGizmoOperation
{
	public int Kind { get; set; }
	public int Axis { get; set; } = -1;
	public bool Plane { get; set; }
	public bool FromHandle { get; set; }
	public Vector2 StartMouse { get; set; }
	public PicassoGizmoPose Start { get; set; }
	public string Typed { get; set; } = "";
}
