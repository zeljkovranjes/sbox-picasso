/// <summary>
/// What an open page does with the mouse and keys over the world (your character, not a panel): the viewport passes
/// them on (see <see cref="PicassoMenuViewport.World"/>). Middle mouse stays the camera's. Any of these may be null.
/// - <see cref="Pressed"/> / <see cref="Released"/>: a left or right button over the world ("left" or "right"); the
///   mouse is at <c>Mouse.Position</c>.
/// - <see cref="Key"/>: a key pressed while the menu has the keyboard; the page sets <see cref="PicassoKey.Used"/>
///   when it used it (Escape then doesn't fold the page, P doesn't close the menu).
/// - <see cref="Busy"/>: true while the page uses the right button itself (a gizmo move it cancels): the 3D context
///   menu doesn't open then.
/// - <see cref="Menu"/>: adds the page's own actions to the 3D context menu (after the target's).
/// - <see cref="Wheel"/>: the wheel over the world (its y; negative is wheel up); true when the page used it, else the
///   camera zooms.
/// </summary>
public sealed class PicassoWorldInput
{
	public System.Action<string> Pressed { get; set; }
	public System.Action<string> Released { get; set; }
	public System.Action<PicassoKey> Key { get; set; }
	public System.Func<bool> Busy { get; set; }
	public System.Action<PicassoContextMenu> Menu { get; set; }
	public System.Func<float, bool> Wheel { get; set; }
}
