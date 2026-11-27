/// <summary>
/// The face itself, to take hold of: a zone over the face on screen. Pressing anywhere on it takes the nearest
/// feature (see <see cref="PicassoFaceSculpt.Nearest"/>) and dragging moves it; Ctrl moves only that side; a
/// double-click puts it back at rest. Hovering shows which feature a press would take. The middle mouse passes on to
/// the camera.
/// </summary>
public sealed class PicassoFaceZone : Sandbox.UI.Panel
{
	PicassoFaceSculpt _sculpt;
	int _held = -1;
	Vector2 _last;

	public PicassoFaceZone( PicassoFaceSculpt sculpt )
	{
		_sculpt = sculpt;
		AddClass( "face-zone" );
	}

	// Panel.ScreenMousePosition is unavailable to scripts at run time: the zone measures with Mouse.Position, in the
	// same units the features are placed in
	Vector2 MouseHere => Mouse.Position * ScaleFromScreen;

	protected override void OnMouseDown( Sandbox.UI.MousePanelEvent e )
	{
		base.OnMouseDown( e );
		if ( e.MouseButton != MouseButtons.Left ) return;

		_held = _sculpt.Nearest( MouseHere );
		_sculpt.Hold( _held );
		_last = Mouse.Position;
	}

	// The engine keeps sending the pressed panel the mouse's moves, wherever the mouse goes
	protected override void OnMouseMove( Sandbox.UI.MousePanelEvent e )
	{
		base.OnMouseMove( e );
		if ( _held < 0 )
		{
			_sculpt.Hover( _sculpt.Nearest( MouseHere ) );
			return;
		}

		var mouse = Mouse.Position;
		_sculpt.DragOnFace( _held, (mouse - _last) * ScaleFromScreen, e.HasCtrl );
		_last = mouse;
	}

	protected override void OnMouseUp( Sandbox.UI.MousePanelEvent e )
	{
		base.OnMouseUp( e );
		if ( e.MouseButton != MouseButtons.Left ) return;

		_held = -1;
		_sculpt.Hold( -1 );
	}

	protected override void OnMouseOut( Sandbox.UI.MousePanelEvent e )
	{
		base.OnMouseOut( e );
		if ( _held < 0 ) _sculpt.Hover( -1 );
	}

	protected override void OnDoubleClick( Sandbox.UI.MousePanelEvent e )
	{
		base.OnDoubleClick( e );
		if ( e.MouseButton == MouseButtons.Left ) _sculpt.Rest( _sculpt.Nearest( MouseHere ), e.HasCtrl );
	}
}
