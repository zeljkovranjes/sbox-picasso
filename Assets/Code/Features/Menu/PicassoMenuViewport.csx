/// <summary>
/// The whole screen, holding the logo, the buttons and the open page. Turns mouse moves over the world into camera
/// moves, as in Blender's viewport: middle mouse turns, Shift + middle mouse slides, Ctrl + middle mouse or the
/// wheel zooms. Over the page the mouse is the page's: the wheel scrolls it. Left and right clicks over the world, and
/// keys, go to the open page first (see <see cref="World"/>); a right click that doesn't drag opens the 3D context
/// menu at the cursor (<see cref="WorldMenu"/>). Where free flight is allowed (<see cref="FlyAllowed"/>, Scenes),
/// holding the right button and moving the mouse flies the camera as in Hammer: the mouse looks, W A S D move, Q and E
/// go down and up, Shift is four times faster, the wheel changes the speed.
/// It keeps the keyboard while the menu is open: the engine then sends keys to it instead of the game, so your
/// character stands still. Keys the page doesn't use: the menu key (P unless changed, <see cref="PicassoMenuKeyBinding"/>)
/// closes the menu, 1–9 pick sections, Ctrl+F or / searches,
/// C opens appearance code, Home resets the camera; Ctrl+K opens the command palette whatever the page.
/// Escape is the menu root's (it reaches the root from popups too).
/// </summary>
public sealed class PicassoMenuViewport : Sandbox.UI.Panel
{
	// A right press that moves further than this (screen pixels) is a drag, not a click
	const float ClickSlop = 5f;
	// Free flight's speed (inches a second): the start, its limits, Shift's factor and one wheel notch's factor
	const float FlyStartSpeed = 300f;
	const float FlyLeastSpeed = 20f;
	const float FlyMostSpeed = 5000f;
	const float FlyFastFactor = 4f;
	const float FlyWheelFactor = 1.25f;

	PicassoMenuCamera _camera;
	PicassoMenuCameraSettings _settings;
	System.Action _close;
	PicassoMenuDrag _drag = PicassoMenuDrag.None;
	Vector2 _lastMouse;
	Vector2 _rightAt;
	bool _rightDown;
	// The right button is down over the world (for free flight)
	bool _rightHeld;
	float _flySpeed = FlyStartSpeed;

	/// <summary>The open page's panel; the mouse over it doesn't move the camera.</summary>
	public Sandbox.UI.Panel Page { get; set; }

	/// <summary>What the open page does with clicks over the world and with keys; null for nothing.</summary>
	public PicassoWorldInput World { get; set; }

	/// <summary>Opens the 3D context menu at the cursor (<c>Mouse.Position</c>).</summary>
	public System.Action WorldMenu { get; set; }

	/// <summary>Picks the section of a number key (1 …).</summary>
	public System.Action<int> Number { get; set; }

	/// <summary>Ctrl+F or /: puts the keyboard in the open page's search.</summary>
	public System.Action Search { get; set; }

	/// <summary>C: opens appearance code (at the picked section's part).</summary>
	public System.Action Code { get; set; }

	/// <summary>Ctrl+K: opens the command palette.</summary>
	public System.Action Palette { get; set; }

	/// <summary>Whether holding the right button over the world flies the camera (Scenes).</summary>
	public bool FlyAllowed { get; set; }

	/// <summary>Whether the camera is in free flight now (keys then don't reach the page).</summary>
	public bool Flying => _camera.IsFreeFlying;

	/// <param name="close">Closes the menu.</param>
	public PicassoMenuViewport( PicassoMenuCamera camera, PicassoMenuCameraSettings settings, System.Action close )
	{
		_camera = camera;
		_settings = settings;
		_close = close;
		AddClass( "viewport" );

		// A click anywhere in the menu, the buttons and the page included, finds this as the nearest panel that
		// takes focus
		AcceptsFocus = true;
	}

	// Every key typed goes to the open page first (Escape comes as its own event at the root)
	public override void OnButtonTyped( Sandbox.UI.ButtonEvent e )
	{
		base.OnButtonTyped( e );
		// In free flight the keys fly the camera
		if ( Flying ) return;
		var button = e.Button.ToLowerInvariant();
		if ( button == "escape" ) return;
		if ( button == "k" && e.HasCtrl && !e.HasAlt )
		{
			var palette = Palette;
			if ( palette is not null ) palette();
			return;
		}
		// A key typed into a text field (a search box, a name, the code) bubbles up here too: it is text, not a shortcut
		if ( Typing() ) return;
		if ( Offer( button, e.HasShift, e.HasCtrl, e.HasAlt ) ) return;

		// The menu key closes the menu, ahead of what the key does here otherwise (a key bound to C, 1–9 or Home); not
		// the press that just opened it (seen here too after a long frame)
		if ( button == PicassoMenuKeyBinding.Key() && !e.HasCtrl )
		{
			var shared = PicassoMenuSystem.Current();
			if ( shared is null || !shared.KeyGuarded ) Close();
		}
		else if ( button == "c" && !e.HasCtrl && !e.HasAlt )
		{
			var code = Code;
			if ( code is not null ) code();
		}
		else if ( button == "home" && !e.HasCtrl && !e.HasAlt ) _camera.ResetView( _settings );
		else if ( (button == "f" && e.HasCtrl) || button == "slash" || button == "/" )
		{
			var search = Search;
			if ( search is not null ) search();
		}
		else if ( !e.HasCtrl && !e.HasAlt && button.Length == 1 && button[0] >= '0' && button[0] <= '9' )
		{
			// 1 to 9, and 0 for the tenth section
			var number = Number;
			if ( number is not null ) number( button[0] == '0' ? 10 : button[0] - '0' );
		}
	}

	// Whether a text field inside the menu has the keyboard
	bool Typing()
	{
		foreach ( var panel in Descendants )
			if ( panel is Sandbox.UI.TextEntry entry && entry.HasFocus ) return true;
		return false;
	}

	/// <summary>Offers a key to the open page; true when it used it.</summary>
	public bool Offer( string button, bool shift, bool ctrl, bool alt )
	{
		if ( World is null || World.Key is null ) return false;

		var key = new PicassoKey();
		key.Button = button.ToLowerInvariant();
		key.Shift = shift;
		key.Ctrl = ctrl;
		key.Alt = alt;
		// A delegate held by another object is called from a local: Breen reads World.Key( … ) as a method
		var offer = World.Key;
		offer( key );
		return key.Used;
	}

	void Close()
	{
		StopDrag();
		_close();
	}

	/// <summary>Drops a camera drag and free flight (Escape, closing).</summary>
	public void StopDrag()
	{
		_drag = PicassoMenuDrag.None;
		_rightDown = false;
		_rightHeld = false;
		_camera.FlyEnd();
	}

	bool OverPage => Page is not null && Page.IsValid() && Page.HasHovered;

	bool PageBusy
	{
		get
		{
			var busy = World is not null ? World.Busy : null;
			return busy is not null && busy.Invoke();
		}
	}

	protected override void OnMouseDown( Sandbox.UI.MousePanelEvent e )
	{
		base.OnMouseDown( e );
		if ( OverPage ) return;

		if ( e.MouseButton == MouseButtons.Left || e.MouseButton == MouseButtons.Right )
		{
			if ( e.MouseButton == MouseButtons.Right )
			{
				_rightDown = !PageBusy;
				_rightHeld = _rightDown;
				_rightAt = Mouse.Position;
			}
			var pressed = World is not null ? World.Pressed : null;
			if ( pressed is not null ) pressed( e.MouseButton == MouseButtons.Left ? "left" : "right" );
			return;
		}
		if ( e.MouseButton != MouseButtons.Middle ) return;

		// Blender decides the move by the keys held when the button goes down
		_drag = e.HasShift ? PicassoMenuDrag.Slide : e.HasCtrl ? PicassoMenuDrag.Zoom : PicassoMenuDrag.Turn;
		_lastMouse = Mouse.Position;
	}

	protected override void OnMouseUp( Sandbox.UI.MousePanelEvent e )
	{
		base.OnMouseUp( e );
		if ( e.MouseButton == MouseButtons.Middle )
		{
			_drag = PicassoMenuDrag.None;
			return;
		}
		var released = World is not null ? World.Released : null;
		if ( released is not null && (e.MouseButton == MouseButtons.Left || e.MouseButton == MouseButtons.Right) )
			released( e.MouseButton == MouseButtons.Left ? "left" : "right" );

		if ( e.MouseButton != MouseButtons.Right ) return;
		_rightHeld = false;
		// A flight ends where it is: the camera orbits from just ahead of it
		if ( Flying )
		{
			_camera.FlyEnd();
			_rightDown = false;
			return;
		}
		// A right click that didn't drag, while the page isn't using the right button: the 3D context menu
		if ( _rightDown )
		{
			_rightDown = false;
			var menu = WorldMenu;
			if ( menu is not null && (Mouse.Position - _rightAt).Length <= ClickSlop && !PageBusy ) menu();
		}
	}

	public override void OnMouseWheel( Vector2 value )
	{
		base.OnMouseWheel( value );
		// In free flight the wheel sets the speed (up is faster)
		if ( Flying )
		{
			var factor = value.y < 0f ? FlyWheelFactor : 1f / FlyWheelFactor;
			_flySpeed = Math.Clamp( _flySpeed * factor, FlyLeastSpeed, FlyMostSpeed );
			return;
		}
		if ( OverPage ) return;
		var wheel = World is not null ? World.Wheel : null;
		if ( wheel is not null && wheel( value.y ) ) return;
		_camera.Zoom( value.y, _settings );
	}

	public override void Tick()
	{
		base.Tick();
		Fly();
		if ( _drag == PicassoMenuDrag.None ) return;

		var mouse = Mouse.Position;
		_camera.Drag( _drag, mouse - _lastMouse, _settings );
		_lastMouse = mouse;
	}

	// The right button held and moved over the world where flight is allowed: free flight until it is let go
	void Fly()
	{
		if ( !FlyAllowed )
		{
			if ( Flying ) _camera.FlyEnd();
			return;
		}
		if ( !Flying )
		{
			if ( !_rightHeld || (Mouse.Position - _rightAt).Length <= ClickSlop ) return;
			_camera.FlyStart();
			_rightDown = false;
			_lastMouse = Mouse.Position;
		}
		var mouse = Mouse.Position;
		var forward = (Input.Keyboard.Down( "w" ) ? 1f : 0f) - (Input.Keyboard.Down( "s" ) ? 1f : 0f);
		var left = (Input.Keyboard.Down( "a" ) ? 1f : 0f) - (Input.Keyboard.Down( "d" ) ? 1f : 0f);
		var up = (Input.Keyboard.Down( "e" ) ? 1f : 0f) - (Input.Keyboard.Down( "q" ) ? 1f : 0f);
		var speed = Input.Keyboard.Down( "shift" ) ? _flySpeed * FlyFastFactor : _flySpeed;
		_camera.FlyMove( mouse - _lastMouse, new Vector3( forward, left, up ), speed );
		_lastMouse = mouse;
	}
}
