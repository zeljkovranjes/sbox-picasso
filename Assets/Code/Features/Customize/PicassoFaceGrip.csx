/// <summary>
/// One piece of the drawn head (a brow, an eye, the lower lip, …), to take hold of: dragging it with the left mouse
/// moves its feature on the drawing and on your character alike (see <see cref="PicassoFaceSculpt.DragOnSketch"/>);
/// Ctrl moves only this side; a double-click puts it back at rest. A feature this model can't move is drawn faded
/// and inert.
/// </summary>
public sealed class PicassoFaceGrip : Sandbox.UI.Panel
{
	PicassoFaceSculpt _sculpt;
	int _index;
	float _inch;
	bool _dragging;
	Vector2 _last;

	/// <param name="inch">How many of the drawing's pixels an inch of the face is.</param>
	public PicassoFaceGrip( PicassoFaceSculpt sculpt, int index, PicassoFaceHandle handle, float inch )
	{
		_sculpt = sculpt;
		_index = index;
		_inch = inch;
		AddClass( "piece" );
		AddClass( "art-" + handle.Art );
		if ( handle.Side == "R" ) AddClass( "side-r" );
		Tooltip = handle.Moves ? handle.Name : handle.Name + ": this model can't move it";
		SetClass( "inert", !handle.Moves );
		AddChild<Sandbox.UI.Panel>( "art" );
	}

	protected override void OnMouseDown( Sandbox.UI.MousePanelEvent e )
	{
		base.OnMouseDown( e );
		if ( e.MouseButton != MouseButtons.Left ) return;

		_dragging = true;
		AddClass( "dragging" );
		// Panel.ScreenMousePosition is unavailable to scripts at run time: the drag measures with Mouse.Position
		_last = Mouse.Position;
	}

	// The engine keeps sending the pressed panel the mouse's moves, wherever the mouse goes
	protected override void OnMouseMove( Sandbox.UI.MousePanelEvent e )
	{
		base.OnMouseMove( e );
		if ( !_dragging ) return;

		var mouse = Mouse.Position;
		_sculpt.DragOnSketch( _index, (mouse - _last) * ScaleFromScreen, e.HasCtrl, _inch );
		_last = mouse;
	}

	protected override void OnMouseUp( Sandbox.UI.MousePanelEvent e )
	{
		base.OnMouseUp( e );
		if ( e.MouseButton != MouseButtons.Left ) return;

		_dragging = false;
		RemoveClass( "dragging" );
	}

	protected override void OnDoubleClick( Sandbox.UI.MousePanelEvent e )
	{
		base.OnDoubleClick( e );
		if ( e.MouseButton == MouseButtons.Left ) _sculpt.Rest( _index, e.HasCtrl );
	}
}
