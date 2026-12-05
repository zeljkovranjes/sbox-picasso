/// <summary>
/// One row of the Layers list: show or hide (eye), the layer's name, how opaque it is when it isn't fully, and at the end
/// lock (shown while hovered or locked). A click paints on it, a drag up or down moves it in the list (the list draws
/// where it would land), a double-click renames it, a right-click opens its menu. The list
/// (<see cref="PicassoPaintLayersPanel"/>) does what the row reports.
/// </summary>
public sealed class PicassoPaintLayerRow : Sandbox.UI.Panel
{
	// A press moved this far (pixels) is a drag
	const float DragPixels = 4f;

	bool _pressed;
	bool _dragging;
	Vector2 _pressedAt;
	PicassoIconButton _eye;
	PicassoIconButton _lock;

	/// <summary>The layer's id.</summary>
	public int Sheet { get; private set; }

	/// <summary>Told a click (paint on it), a drag's move (the mouse's screen position) and its end, and a double-click.</summary>
	public System.Action<PicassoPaintLayerRow> Clicked { get; set; }
	public System.Action<PicassoPaintLayerRow> Dragged { get; set; }

	/// <summary>Where the mouse is while the row is dragged (screen pixels), for <see cref="Dragged"/>.</summary>
	public Vector2 DragAt { get; private set; }
	public System.Action<PicassoPaintLayerRow> Dropped { get; set; }
	public System.Action<PicassoPaintLayerRow> Renaming { get; set; }
	/// <summary>Told a right-click (the layer's menu).</summary>
	public System.Action<PicassoPaintLayerRow> Menu { get; set; }

	/// <summary>Where the name is (the rename field takes its place).</summary>
	public Sandbox.UI.Panel NameHolder { get; private set; }

	public PicassoPaintLayerRow( PicassoPaintSheet sheet, bool active, System.Action<int> toggleVisible, System.Action<int> toggleLock )
	{
		Sheet = sheet.Id;
		AddClass( "layer-row" );
		SetClass( "active", active );
		SetClass( "hidden", !sheet.Visible );
		int id = sheet.Id;
		System.Action eye = () => toggleVisible( id );
		_eye = AddChild( new PicassoIconButton( sheet.Visible ? "preview" : "preview-off", sheet.Visible ? "Hide layer" : "Show layer", "", eye ) );
		_eye.AddClass( "layer-eye" );
		NameHolder = AddChild<Sandbox.UI.Panel>( "layer-name-holder" );
		var name = NameHolder.AddChild( new Sandbox.UI.Label( sheet.Name ) );
		name.AddClass( "layer-name" );
		PicassoText.Clip( name );
		var percent = (int)MathF.Round( sheet.Opacity * 100f );
		if ( percent < 100 ) AddChild( new Sandbox.UI.Label( percent + "%" ) ).AddClass( "layer-opacity" );
		System.Action locker = () => toggleLock( id );
		_lock = AddChild( new PicassoIconButton( sheet.Locked ? "lock" : "unlock", sheet.Locked ? "Unlock layer" : "Lock layer: no painting or stroke changes on it", "", locker ) );
		_lock.AddClass( "layer-lock" );
		_lock.Active = sheet.Locked;
		System.Action menu = () =>
		{
			var act = Menu;
			if ( act is not null ) act( this );
		};
		AddEventListener( "onrightclick", menu );
	}

	protected override void OnMouseDown( Sandbox.UI.MousePanelEvent e )
	{
		base.OnMouseDown( e );
		if ( e.MouseButton != MouseButtons.Left || _eye.HasHovered || _lock.HasHovered ) return;
		_pressed = true;
		_dragging = false;
		_pressedAt = Mouse.Position;
	}

	protected override void OnMouseMove( Sandbox.UI.MousePanelEvent e )
	{
		base.OnMouseMove( e );
		if ( !_pressed ) return;
		if ( !_dragging && (Mouse.Position - _pressedAt).Length < DragPixels ) return;
		_dragging = true;
		DragAt = Mouse.Position;
		var dragged = Dragged;
		if ( dragged is not null ) dragged( this );
	}

	protected override void OnMouseUp( Sandbox.UI.MousePanelEvent e )
	{
		base.OnMouseUp( e );
		if ( !_pressed ) return;
		_pressed = false;
		if ( _dragging )
		{
			_dragging = false;
			var dropped = Dropped;
			if ( dropped is not null ) dropped( this );
			return;
		}
		var clicked = Clicked;
		if ( clicked is not null ) clicked( this );
	}

	protected override void OnDoubleClick( Sandbox.UI.MousePanelEvent e )
	{
		base.OnDoubleClick( e );
		if ( _eye.HasHovered || _lock.HasHovered ) return;
		var renaming = Renaming;
		if ( renaming is not null ) renaming( this );
	}
}
