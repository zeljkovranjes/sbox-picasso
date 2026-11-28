/// <summary>
/// The whole screen, holding the logo, the buttons and the open page. Turns mouse moves over the world into camera
/// moves, as in Blender's viewport: middle mouse turns, Shift + middle mouse slides, Ctrl + middle mouse or the
/// wheel zooms. Over the page the mouse is the page's: the wheel scrolls it. Left and right clicks over the world, and
/// keys, go to the open page first (see <see cref="World"/>); a right click that doesn't drag opens the 3D context
/// menu at the cursor (<see cref="WorldMenu"/>).
/// It keeps the keyboard while the menu is open: the engine then sends keys to it instead of the game, so your
/// character stands still. Keys the page doesn't use: the menu key (P unless changed, <see cref="PicassoMenuKeyBinding"/>)
/// closes the menu, 1–9 pick sections, Ctrl+F or / searches,
/// C opens appearance code, Home resets the camera; Ctrl+K opens the command palette whatever the page.
/// Escape is the menu root's (it reaches the root from popups too).
/// </summary>
public sealed class PicassoMenuViewport : Sandbox.UI.Panel
{
	// A right press that moves further than this (screen pixels) is a drag, not a click
	const float ClickSlop = 6f;

	PicassoMenuCamera _camera;
	PicassoMenuCameraSettings _settings;
	System.Action _close;
	PicassoMenuDrag _drag = PicassoMenuDrag.None;
	Vector2 _lastMouse;
	Vector2 _rightAt;
	bool _rightDown;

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

		// The menu key closes the menu, ahead of what the key does here otherwise (a key bound to C, 1–9 or Home)
		if ( button == PicassoMenuKeyBinding.Key() && !e.HasCtrl ) Close();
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
		_drag = PicassoMenuDrag.None;
		_close();
	}

	/// <summary>Drops a camera drag (Escape, closing).</summary>
	public void StopDrag()
	{
		_drag = PicassoMenuDrag.None;
		_rightDown = false;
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

		// A right click that didn't drag, while the page isn't using the right button: the 3D context menu
		if ( e.MouseButton == MouseButtons.Right && _rightDown )
		{
			_rightDown = false;
			var menu = WorldMenu;
			if ( menu is not null && (Mouse.Position - _rightAt).Length <= ClickSlop && !PageBusy ) menu();
		}
	}

	public override void OnMouseWheel( Vector2 value )
	{
		base.OnMouseWheel( value );
		if ( OverPage ) return;
		_camera.Zoom( value.y, _settings );
	}

	public override void Tick()
	{
		base.Tick();
		if ( _drag == PicassoMenuDrag.None ) return;

		var mouse = Mouse.Position;
		_camera.Drag( _drag, mouse - _lastMouse, _settings );
		_lastMouse = mouse;
	}
}
