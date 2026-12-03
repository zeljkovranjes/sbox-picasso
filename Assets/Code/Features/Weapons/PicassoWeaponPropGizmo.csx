/// <summary>
/// The Weapons window's gizmo on a part's prop (<see cref="PicassoTransformGizmo"/>, Blender's colours, white on hover),
/// on the held weapon in the 3D view: arrows move the prop along the weapon's own axes, rings turn it, boxes size it;
/// G, R or S moves, turns or sizes it with the mouse, X, Y, Z keep it to an axis (Shift: off it), digits type an exact
/// amount, a left click, Enter or Space confirms, a right click or Escape cancels; Ctrl snaps and Shift slows the
/// mouse; Alt+G, Alt+R, Alt+S put it back in the part's middle, unturned, fitted; Ctrl+Z / Ctrl+Y undo and redo a
/// placing. Every change goes into the part's paint (PropOffset, PropAngles, PropScale) and is told to the window,
/// which writes it into the skin's code, so it shows live and travels with the skin.
/// </summary>
public sealed class PicassoWeaponPropGizmo
{
	const int MostUndo = 64;

	PicassoWeaponSystem _system;
	Scene _scene;
	System.Action _changed;
	PicassoTransformGizmo _gizmo = new PicassoTransformGizmo();
	PicassoGizmoFrame _frame = new PicassoGizmoFrame();
	PicassoLines _lines = new PicassoLines( "Picasso prop gizmo", PicassoLines.StudioTag );
	PicassoGizmoOperation _operation;
	int _hovered;
	List<PicassoItemPaint> _undo = new List<PicassoItemPaint>();
	List<PicassoItemPaint> _redo = new List<PicassoItemPaint>();
	PicassoItemPaint _before;

	/// <param name="changed">Told after the prop is placed anew (the window writes the skin's code).</param>
	public PicassoWeaponPropGizmo( PicassoWeaponSystem system, Scene scene, System.Action changed )
	{
		_system = system;
		_scene = scene;
		_changed = changed;
	}

	PicassoItemPaint _paint;

	/// <summary>The part whose prop it places (its paint in the look being edited); null for none. Its undo stays while the part does.</summary>
	public PicassoItemPaint Paint
	{
		get => _paint;
		set
		{
			if ( value == _paint ) return;
			var samePart = value is not null && _paint is not null && value.Name == _paint.Name;
			if ( !samePart && _operation is not null ) Cancel();
			_paint = value;
			if ( samePart ) return;
			// Another part, or none: its lines go at once (the window may stop ticking the gizmo while it is hidden)
			_lines.Hide();
			_undo.Clear();
			_redo.Clear();
		}
	}

	/// <summary>Whether an operation is under way (a right click cancels it, not the 3D menu).</summary>
	public bool Busy => _operation is not null;

	/// <summary>Whether the mouse is over one of its handles (a click there drags, it picks nothing).</summary>
	public bool Hovering => _hovered != PicassoTransformGizmo.None;

	/// <summary>Whether it shows: the part has a prop on the held weapon.</summary>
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

	// The prop's place now on the held weapon: its pivot, the weapon model's axes and scale; false when it shows none
	bool Frame()
	{
		if ( _paint is null || _paint.Prop == "" ) return false;
		var dresser = _system.HeldDresser;
		if ( dresser is null ) return false;
		var frame = dresser.Props.FrameOf( _paint.Name );
		var place = dresser.Props.PlaceOf( _paint.Name );
		if ( frame is null || place is null || !frame.Active ) return false;
		_frame.Pivot = place.WorldPosition;
		_frame.Axes = frame.WorldRotation;
		_frame.Scale = MathF.Max( frame.WorldScale.x, 0.01f );
		return true;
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

	/// <summary>Starts moving (<see cref="PicassoTransformGizmo.Move"/>), turning or sizing the prop with the mouse, as G, R or S do.</summary>
	public void Start( int kind )
	{
		if ( _operation is not null || !Frame() ) return;
		var operation = new PicassoGizmoOperation();
		operation.Kind = kind;
		operation.StartMouse = Mouse.Position;
		operation.Start = Pose();
		Begin( operation );
	}

	/// <summary>Puts the prop back: "g" in the part's middle, "r" unturned, "s" fitted, "" all three (one undo step).</summary>
	public void Reset( string what )
	{
		if ( _paint is null ) return;
		Remember( Snapshot() );
		if ( what == "g" || what == "" )
		{
			_paint.PropX = 0f;
			_paint.PropY = 0f;
			_paint.PropZ = 0f;
		}
		if ( what == "r" || what == "" )
		{
			_paint.PropPitch = 0f;
			_paint.PropYaw = 0f;
			_paint.PropRoll = 0f;
		}
		if ( what == "s" || what == "" ) _paint.PropScale = 0f;
		_changed();
	}

	// The prop's placing as the gizmo edits it
	PicassoGizmoPose Pose()
	{
		var pose = new PicassoGizmoPose();
		pose.Offset = new Vector3( _paint.PropX, _paint.PropY, _paint.PropZ );
		pose.Turn = Rotation.From( _paint.PropPitch, _paint.PropYaw, _paint.PropRoll );
		pose.Size = _paint.PropScale > 0f ? _paint.PropScale : 1f;
		return pose;
	}

	// Writes a pose into the part's paint, held to the skin language's ranges
	void Write( PicassoGizmoPose pose )
	{
		if ( _paint is null ) return;
		var most = PicassoItemSkinSource.MaxPropOffset;
		_paint.PropX = Math.Clamp( Round( pose.Offset.x ), -most, most );
		_paint.PropY = Math.Clamp( Round( pose.Offset.y ), -most, most );
		_paint.PropZ = Math.Clamp( Round( pose.Offset.z ), -most, most );
		var angles = pose.Turn.Angles();
		_paint.PropPitch = Round( PicassoItemSkinSource.Degrees( angles.pitch ) );
		_paint.PropYaw = Round( PicassoItemSkinSource.Degrees( angles.yaw ) );
		_paint.PropRoll = Round( PicassoItemSkinSource.Degrees( angles.roll ) );
		var size = Math.Clamp( pose.Size, PicassoItemSkinSource.MinPropScale, PicassoItemSkinSource.MaxPropScale );
		_paint.PropScale = MathF.Abs( size - 1f ) < 0.001f ? 0f : Round( size );
		_changed();
	}

	// To the thousandth the code keeps, so a value read back is the one written
	static float Round( float value ) => MathF.Round( value * 1000f ) / 1000f;

	void Begin( PicassoGizmoOperation operation )
	{
		_operation = operation;
		_before = Snapshot();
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
		Remember( _before );
		Status = "";
	}

	void Cancel()
	{
		if ( _operation is null ) return;
		var start = _operation.Start;
		_operation = null;
		Write( start );
		Status = "";
	}

	// ---- Undo: copies of the paint (their prop placing is what is put back)

	PicassoItemPaint Snapshot()
	{
		if ( _paint is null ) return null;
		var copy = new PicassoItemPaint();
		copy.CopyLook( _paint );
		return copy;
	}

	static bool Same( PicassoItemPaint a, PicassoItemPaint b ) => a.PropX == b.PropX && a.PropY == b.PropY && a.PropZ == b.PropZ
		&& a.PropPitch == b.PropPitch && a.PropYaw == b.PropYaw && a.PropRoll == b.PropRoll && a.PropScale == b.PropScale;

	void Remember( PicassoItemPaint before )
	{
		if ( before is null || _paint is null || Same( before, _paint ) ) return;
		_undo.Add( before );
		if ( _undo.Count > MostUndo ) _undo.RemoveAt( 0 );
		_redo.Clear();
	}

	void Undo()
	{
		if ( _undo.Count == 0 || _paint is null ) return;
		_redo.Add( Snapshot() );
		Restore( _undo[_undo.Count - 1] );
		_undo.RemoveAt( _undo.Count - 1 );
	}

	void Redo()
	{
		if ( _redo.Count == 0 || _paint is null ) return;
		_undo.Add( Snapshot() );
		Restore( _redo[_redo.Count - 1] );
		_redo.RemoveAt( _redo.Count - 1 );
	}

	void Restore( PicassoItemPaint snapshot )
	{
		_paint.PropX = snapshot.PropX;
		_paint.PropY = snapshot.PropY;
		_paint.PropZ = snapshot.PropZ;
		_paint.PropPitch = snapshot.PropPitch;
		_paint.PropYaw = snapshot.PropYaw;
		_paint.PropRoll = snapshot.PropRoll;
		_paint.PropScale = snapshot.PropScale;
		_changed();
	}
}
