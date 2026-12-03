/// <summary>
/// The Weapons window's gizmo (<see cref="PicassoTransformGizmo"/>, Blender's colours, white on hover) on the held
/// weapon in the 3D view, on what it places (a part's prop, <see cref="PicassoWeaponPropTarget"/>, or a skin's sticker,
/// <see cref="PicassoWeaponStickerTarget"/>):
/// arrows move it along the frame's axes, rings turn it, boxes size it; G, R or S moves, turns or sizes it with the
/// mouse, X, Y, Z keep it to an axis (Shift: off it), digits type an exact amount, a left click, Enter or Space
/// confirms, a right click or Escape cancels; Ctrl snaps and Shift slows the mouse; Alt+G, Alt+R, Alt+S put it back;
/// Ctrl+Z / Ctrl+Y undo and redo a placing. Every change goes into the look being edited and is told to the window,
/// which writes it into the skin's code, so it shows live and travels with the skin.
/// </summary>
public sealed class PicassoWeaponGizmo
{
	const int MostUndo = 64;

	Scene _scene;
	System.Action _changed;
	PicassoTransformGizmo _gizmo = new PicassoTransformGizmo();
	PicassoGizmoFrame _frame = new PicassoGizmoFrame();
	PicassoLines _lines = new PicassoLines( "Picasso weapon gizmo", PicassoLines.StudioTag );
	PicassoGizmoOperation _operation;
	int _hovered;
	List<float[]> _undo = new List<float[]>();
	List<float[]> _redo = new List<float[]>();
	float[] _before;

	/// <param name="changed">Told after its target is placed anew (the window writes the skin's code).</param>
	public PicassoWeaponGizmo( Scene scene, System.Action changed )
	{
		_scene = scene;
		_changed = changed;
	}

	object _target;

	/// <summary>
	/// What it places: a <see cref="PicassoWeaponPropTarget"/> or a <see cref="PicassoWeaponStickerTarget"/>; null for
	/// nothing. Its undo stays while the same thing (its Key) is placed again.
	/// </summary>
	public object Target
	{
		get => _target;
		set
		{
			if ( value == _target ) return;
			var same = value is not null && _target is not null && KeyOf( value ) == KeyOf( _target );
			if ( !same && _operation is not null ) Cancel();
			_target = value;
			// The same thing given anew (the window rebuilt): an operation under way carries on with the new one
			if ( same && _operation is not null ) Hold( true );
			if ( same ) return;
			// Another thing, or none: its lines go at once (the window may stop ticking the gizmo while it is hidden)
			_lines.Hide();
			_undo.Clear();
			_redo.Clear();
		}
	}

	/// <summary>Whether an operation is under way (a right click cancels it, not the 3D menu).</summary>
	public bool Busy => _operation is not null;

	/// <summary>Whether the mouse is over one of its handles (a click there drags, it picks nothing).</summary>
	public bool Hovering => _hovered != PicassoTransformGizmo.None;

	/// <summary>Whether it shows: its target is on the held weapon.</summary>
	public bool Shown { get; private set; }

	/// <summary>What an operation under way is doing ("Move along X: 1.5"); empty otherwise.</summary>
	public string Status { get; private set; } = "";

	/// <summary>Moves the operation under way with the mouse, finds the handle under it, and draws it. Every frame.</summary>
	public void Tick()
	{
		var camera = _scene.Camera;
		Shown = camera is not null && camera.IsValid() && Frame();
		if ( !Shown )
		{
			if ( _operation is not null ) Cancel();
			_hovered = PicassoTransformGizmo.None;
			_lines.Hide();
			return;
		}

		var mouse = Mouse.Position;
		if ( _operation is not null )
		{
			var pose = _gizmo.Apply( _operation, _frame, camera, mouse, Input.Keyboard.Down( "ctrl" ), Input.Keyboard.Down( "shift" ) );
			Write( pose );
			Status = _gizmo.Describe( _operation, pose );
		}
		else _hovered = _gizmo.HandleAt( _frame, camera, mouse );
		_gizmo.Draw( _lines, _frame, camera, _hovered, _operation );
	}

	/// <summary>Removes its lines (the window closed).</summary>
	public void Clear()
	{
		if ( _operation is not null ) Cancel();
		_lines.Destroy();
	}

	// Its target's place now on the held weapon; false when it shows none
	bool Frame()
	{
		if ( _target is PicassoWeaponPropTarget prop ) return prop.Frame( _frame );
		if ( _target is PicassoWeaponStickerTarget sticker ) return sticker.Frame( _frame );
		return false;
	}

	// ---- What it places, whichever it is

	static string KeyOf( object target )
	{
		if ( target is PicassoWeaponPropTarget prop ) return prop.Key();
		if ( target is PicassoWeaponStickerTarget sticker ) return sticker.Key();
		return "";
	}

	PicassoGizmoPose Pose()
	{
		if ( _target is PicassoWeaponPropTarget prop ) return prop.Pose();
		if ( _target is PicassoWeaponStickerTarget sticker ) return sticker.Pose();
		return new PicassoGizmoPose();
	}

	void Put( PicassoGizmoPose pose )
	{
		if ( _target is PicassoWeaponPropTarget prop ) prop.Write( pose );
		else if ( _target is PicassoWeaponStickerTarget sticker ) sticker.Write( pose );
	}

	void PutBack( string what )
	{
		if ( _target is PicassoWeaponPropTarget prop ) prop.Reset( what );
		else if ( _target is PicassoWeaponStickerTarget sticker ) sticker.Reset( what );
	}

	float[] Save()
	{
		if ( _target is PicassoWeaponPropTarget prop ) return prop.Save();
		if ( _target is PicassoWeaponStickerTarget sticker ) return sticker.Save();
		return null;
	}

	void Load( float[] saved )
	{
		if ( _target is PicassoWeaponPropTarget prop ) prop.Load( saved );
		else if ( _target is PicassoWeaponStickerTarget sticker ) sticker.Load( saved );
	}

	void Hold( bool held )
	{
		if ( _target is PicassoWeaponStickerTarget sticker ) sticker.Hold( held );
	}

	/// <summary>A mouse button went down over the world; true when the gizmo used it (a handle grabbed, an operation ended).</summary>
	public bool Pressed( string button )
	{
		if ( _operation is not null )
		{
			if ( button == "left" ) Confirm();
			else Cancel();
			return true;
		}
		if ( button != "left" || _hovered == PicassoTransformGizmo.None || !Frame() ) return false;
		Begin( _gizmo.Grab( _hovered, Mouse.Position, Pose() ) );
		return true;
	}

	/// <summary>A mouse button came up: a handle's drag ends.</summary>
	public void Released( string button )
	{
		if ( button == "left" && _operation is not null && _operation.FromHandle ) Confirm();
	}

	/// <summary>A key over the menu; true when it was used.</summary>
	public bool Key( PicassoKey key )
	{
		if ( !Shown ) return false;
		return _operation is not null ? KeyDuringOperation( key ) : KeyAtRest( key );
	}

	bool KeyDuringOperation( PicassoKey key )
	{
		var name = key.Button;
		if ( name == "x" || name == "y" || name == "z" )
		{
			var axis = name == "x" ? 0 : name == "y" ? 1 : 2;
			var plane = key.Shift && _operation.Kind == PicassoTransformGizmo.Move;
			var same = _operation.Axis == axis && _operation.Plane == plane;
			_operation.Axis = same ? -1 : axis;
			_operation.Plane = !same && plane;
			return true;
		}
		if ( name == "enter" || name == "pad_enter" || name == "kp_enter" || name == "space" )
		{
			Confirm();
			return true;
		}
		if ( name == "escape" )
		{
			Cancel();
			return true;
		}
		return _gizmo.Type( _operation, name );
	}

	bool KeyAtRest( PicassoKey key )
	{
		var name = key.Button;
		if ( key.Ctrl && name == "z" )
		{
			if ( key.Shift ) Redo();
			else Undo();
			return true;
		}
		if ( key.Ctrl && name == "y" )
		{
			Redo();
			return true;
		}
		if ( (name == "g" || name == "r" || name == "s") && !key.Ctrl )
		{
			if ( key.Alt ) Reset( name );
			else Start( name == "g" ? PicassoTransformGizmo.Move : name == "r" ? PicassoTransformGizmo.Rotate : PicassoTransformGizmo.Scale );
			return true;
		}
		return false;
	}

	/// <summary>Starts moving (<see cref="PicassoTransformGizmo.Move"/>), turning or sizing its target with the mouse, as G, R or S do.</summary>
	public void Start( int kind )
	{
		if ( _operation is not null || !Frame() ) return;
		var operation = new PicassoGizmoOperation();
		operation.Kind = kind;
		operation.StartMouse = Mouse.Position;
		operation.Start = Pose();
		Begin( operation );
	}

	/// <summary>Puts its target back: "g" its place, "r" unturned, "s" its size, "" all three (one undo step).</summary>
	public void Reset( string what )
	{
		if ( _target is null ) return;
		var before = Save();
		PutBack( what );
		Remember( before );
		_changed();
	}

	void Write( PicassoGizmoPose pose )
	{
		if ( _target is null ) return;
		Put( pose );
		_changed();
	}

	void Begin( PicassoGizmoOperation operation )
	{
		_operation = operation;
		_before = Save();
		Hold( true );
		_hovered = PicassoTransformGizmo.None;
	}

	// Ends the operation where it is now (a number typed counts at once)
	void Confirm()
	{
		if ( _operation is null ) return;
		var camera = _scene.Camera;
		if ( camera is not null && camera.IsValid() && Frame() )
			Write( _gizmo.Apply( _operation, _frame, camera, Mouse.Position, Input.Keyboard.Down( "ctrl" ), Input.Keyboard.Down( "shift" ) ) );
		_operation = null;
		Hold( false );
		Remember( _before );
		Status = "";
	}

	void Cancel()
	{
		if ( _operation is null ) return;
		var start = _operation.Start;
		_operation = null;
		Write( start );
		Hold( false );
		Status = "";
	}

	// ---- Undo: its target's placings as numbers

	void Remember( float[] before )
	{
		if ( before is null || _target is null || PicassoWeaponGizmoNumbers.Same( before, Save() ) ) return;
		_undo.Add( before );
		if ( _undo.Count > MostUndo ) _undo.RemoveAt( 0 );
		_redo.Clear();
	}

	void Undo()
	{
		if ( _undo.Count == 0 || _target is null ) return;
		_redo.Add( Save() );
		Load( _undo[_undo.Count - 1] );
		_undo.RemoveAt( _undo.Count - 1 );
		_changed();
	}

	void Redo()
	{
		if ( _redo.Count == 0 || _target is null ) return;
		_undo.Add( Save() );
		Load( _redo[_redo.Count - 1] );
		_redo.RemoveAt( _redo.Count - 1 );
		_changed();
	}
}
