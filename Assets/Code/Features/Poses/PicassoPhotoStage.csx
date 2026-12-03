/// <summary>
/// Photo mode's 3D view under its docks: the mouse here moves the camera. Left-drag orbits round the pivot, right- or
/// middle-drag pans, the wheel dollies (Ctrl + wheel changes the field of view); Shift is four times finer. A press is
/// offered to <see cref="Pressed"/> first (a gizmo handle, a joint of a pose being made): taken, it is the owner's
/// until the button comes up (<see cref="Released"/>) and the camera stays put. A left click that doesn't drag goes
/// to <see cref="Clicked"/> (picking what is in the shot, or the focus). The owner reads the moves through the
/// delegates; a drag goes on outside the stage until its button comes up.
/// </summary>
public sealed class PicassoPhotoStage : Sandbox.UI.Panel
{
	// A press that moves further than this (screen pixels) is a drag, not a click
	const float ClickSlop = 5f;

	// 0 none, 1 orbit (left), 2 pan (right or middle), 3 the owner's (taken by Pressed)
	int _drag;
	Vector2 _last;
	Vector2 _pressedAt;
	bool _moved;
	// Filled and passed on each move (one object: nothing allocated per frame)
	PicassoPhotoGesture _gesture = new PicassoPhotoGesture();

	/// <summary>Told each frame of a drag: <see cref="PicassoPhotoGesture.Orbit"/> or pan, its Delta (screen pixels), Shift.</summary>
	public System.Action<PicassoPhotoGesture> Dragged { get; set; }

	/// <summary>Told a wheel turn: its Amount (up is positive), Shift, Ctrl.</summary>
	public System.Action<PicassoPhotoGesture> Wheeled { get; set; }

	/// <summary>A left click that didn't drag, at <c>Mouse.Position</c>; returns true when it used it.</summary>
	public System.Func<bool> Clicked { get; set; }

	/// <summary>Offered a press first ("left", "right" or "middle"); true when the owner takes it (no camera move then).</summary>
	public System.Func<string, bool> Pressed { get; set; }

	/// <summary>Told when a press the owner took comes up ("left", "right" or "middle").</summary>
	public System.Action<string> Released { get; set; }

	/// <summary>Whether a drag is going on (the camera's or the owner's).</summary>
	public bool Dragging => _drag != 0;

	public PicassoPhotoStage()
	{
		AddClass( "photo-stage" );
	}

	static string NameOf( MouseButtons button ) => button == MouseButtons.Left ? "left" : button == MouseButtons.Right ? "right" : "middle";

	protected override void OnMouseDown( Sandbox.UI.MousePanelEvent e )
	{
		base.OnMouseDown( e );
		if ( e.MouseButton != MouseButtons.Left && e.MouseButton != MouseButtons.Right && e.MouseButton != MouseButtons.Middle ) return;
		e.StopPropagation();
		var pressed = Pressed;
		if ( pressed is not null && pressed( NameOf( e.MouseButton ) ) )
		{
			_drag = 3;
			return;
		}
		_drag = e.MouseButton == MouseButtons.Left ? 1 : 2;
		_last = Mouse.Position;
		_pressedAt = _last;
		_moved = false;
	}

	protected override void OnMouseUp( Sandbox.UI.MousePanelEvent e )
	{
		base.OnMouseUp( e );
		var was = _drag;
		var moved = _moved;
		_drag = 0;
		if ( was == 3 )
		{
			var released = Released;
			if ( released is not null ) released( NameOf( e.MouseButton ) );
			return;
		}
		if ( e.MouseButton != MouseButtons.Left || was != 1 || moved ) return;
		var clicked = Clicked;
		if ( clicked is not null ) clicked();
	}

	public override void OnMouseWheel( Vector2 value )
	{
		base.OnMouseWheel( value );
		var wheeled = Wheeled;
		if ( wheeled is null || value.y == 0f ) return;
		_gesture.Amount = -value.y;
		_gesture.Shift = Input.Keyboard.Down( "shift" );
		_gesture.Ctrl = Input.Keyboard.Down( "ctrl" );
		wheeled( _gesture );
	}

	/// <summary>Drops a drag (Escape, a photo being taken).</summary>
	public void Stop()
	{
		_drag = 0;
	}

	public override void Tick()
	{
		base.Tick();
		if ( _drag == 0 || _drag == 3 ) return;
		var mouse = Mouse.Position;
		var delta = mouse - _last;
		_last = mouse;
		if ( !_moved && (mouse - _pressedAt).Length <= ClickSlop ) return;
		_moved = true;
		if ( delta.x == 0f && delta.y == 0f ) return;
		var dragged = Dragged;
		if ( dragged is null ) return;
		_gesture.Orbit = _drag == 1;
		_gesture.Delta = delta;
		_gesture.Shift = Input.Keyboard.Down( "shift" );
		_gesture.Ctrl = Input.Keyboard.Down( "ctrl" );
		dragged( _gesture );
	}
}
