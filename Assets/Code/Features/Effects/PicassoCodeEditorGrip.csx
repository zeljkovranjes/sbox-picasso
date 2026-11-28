/// <summary>
/// Something to take the code editor's window by: its title bar (moves it; a double-click maximises or restores it) or
/// one of its edges or corners (sizes it). The engine keeps sending the pressed panel the mouse's moves wherever the
/// mouse goes, so a drag measures from where it started with <c>Mouse.Position</c> (screen pixels) and hands the
/// editor the distance in the UI's units.
/// </summary>
public sealed class PicassoCodeEditorGrip : Sandbox.UI.Panel
{
	PicassoCodeEditor _editor;
	Vector2 _grabbedAt;
	bool _dragging;

	/// <summary>The edge it sizes: -1 left, 1 right, 0 neither (with <see cref="Upwards"/> 0 too: it moves the window).</summary>
	public int Sideways { get; private set; }

	/// <summary>The edge it sizes: -1 top, 1 bottom, 0 neither.</summary>
	public int Upwards { get; private set; }

	public PicassoCodeEditorGrip( PicassoCodeEditor editor, int sideways, int upwards )
	{
		_editor = editor;
		Sideways = sideways;
		Upwards = upwards;
		AddClass( "window-grip" );
		// title-grip; edge-left, edge-top, …; corner-top-left, …
		var vertical = upwards < 0 ? "top" : upwards > 0 ? "bottom" : "";
		var horizontal = sideways < 0 ? "left" : sideways > 0 ? "right" : "";
		if ( vertical == "" && horizontal == "" ) AddClass( "title-grip" );
		else if ( vertical == "" || horizontal == "" ) AddClass( "edge-" + vertical + horizontal );
		else AddClass( "corner-" + vertical + "-" + horizontal );
	}

	/// <summary>Whether a drag is under way.</summary>
	public bool Dragging => _dragging;

	protected override void OnMouseDown( Sandbox.UI.MousePanelEvent e )
	{
		base.OnMouseDown( e );
		if ( e.MouseButton != MouseButtons.Left ) return;
		_dragging = true;
		_grabbedAt = Mouse.Position;
		_editor.GripStarted();
	}

	protected override void OnMouseMove( Sandbox.UI.MousePanelEvent e )
	{
		base.OnMouseMove( e );
		if ( !_dragging ) return;
		var moved = (Mouse.Position - _grabbedAt) * ScaleFromScreen;
		_editor.GripMoved( this, moved.x, moved.y );
	}

	protected override void OnMouseUp( Sandbox.UI.MousePanelEvent e )
	{
		base.OnMouseUp( e );
		if ( e.MouseButton != MouseButtons.Left || !_dragging ) return;
		_dragging = false;
		var moved = (Mouse.Position - _grabbedAt) * ScaleFromScreen;
		_editor.GripMoved( this, moved.x, moved.y );
		_editor.GripEnded();
	}

	protected override void OnDoubleClick( Sandbox.UI.MousePanelEvent e )
	{
		base.OnDoubleClick( e );
		if ( e.MouseButton == MouseButtons.Left && Sideways == 0 && Upwards == 0 ) _editor.ToggleMaximised();
	}
}
