/// <summary>
/// One handle on the body for a body dial (see <see cref="PicassoBodyHandles"/>): a small white ring to drag. The
/// engine keeps sending the pressed handle the mouse's moves wherever the mouse goes; Shift is ten times finer; a
/// double-click puts the dial back to the model's own.
/// </summary>
public sealed class PicassoBodyHandle : Sandbox.UI.Panel
{
	PicassoBodyHandles _handles;
	int _index;
	bool _dragging;
	Vector2 _last;

	public PicassoBodyHandle( PicassoBodyHandles handles, int index, string label )
	{
		_handles = handles;
		_index = index;
		AddClass( "body-handle" );
		Tooltip = label + "\nDrag to change, Shift for finer, double-click to reset";
		TooltipClass = "picasso-tooltip";
	}

	/// <summary>Whether it is being dragged.</summary>
	public bool Dragging => _dragging;

	protected override void OnMouseDown( Sandbox.UI.MousePanelEvent e )
	{
		base.OnMouseDown( e );
		if ( e.MouseButton != MouseButtons.Left ) return;

		_dragging = true;
		AddClass( "dragging" );
		// Panel.ScreenMousePosition is unavailable to scripts at run time: the drag measures with Mouse.Position
		_last = Mouse.Position;
		e.StopPropagation();
	}

	protected override void OnMouseMove( Sandbox.UI.MousePanelEvent e )
	{
		base.OnMouseMove( e );
		if ( !_dragging ) return;

		var mouse = Mouse.Position;
		_handles.Drag( _index, (mouse - _last) * ScaleFromScreen, e.HasShift );
		_last = mouse;
	}

	protected override void OnMouseUp( Sandbox.UI.MousePanelEvent e )
	{
		base.OnMouseUp( e );
		if ( e.MouseButton != MouseButtons.Left || !_dragging ) return;

		_dragging = false;
		RemoveClass( "dragging" );
		_handles.Dropped();
	}

	protected override void OnDoubleClick( Sandbox.UI.MousePanelEvent e )
	{
		base.OnDoubleClick( e );
		if ( e.MouseButton == MouseButtons.Left ) _handles.Rest( _index );
	}
}
