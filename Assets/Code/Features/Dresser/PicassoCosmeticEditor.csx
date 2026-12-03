/// <summary>
/// Works the Dresser's gizmo (see <see cref="PicassoTransformGizmo"/>) on your character, as the Player Model Selector's
/// editor viewport does:
/// - the cosmetic under the mouse is outlined faintly; a left click on one picks it (outlined), on nothing lets it go;
///   on a handle of the gizmo's mode (<see cref="Mode"/>: move, rotate or scale), drags it;
/// - G, R or S switches the gizmo to move, rotate or scale and moves, turns or sizes the picked item with the mouse;
///   X, Y, Z keep it to an axis (Shift+X: off it); digits type an exact amount; a left click, Enter or Space confirms,
///   a right click or Escape cancels;
/// - Ctrl snaps and Shift slows the mouse while dragging; Alt+G, Alt+R, Alt+S put it back; Shift+D wears a copy of it;
///   Delete takes it off; F switches free placement; Ctrl+Z / Ctrl+Y undo and redo.
/// Every change goes straight into the cosmetic: an auto-fitted one bounded by the part it sits on and kept out of the
/// body; one placed freely (or sitting on its bone as made, as wristwear does) within sane limits only.
/// </summary>
public sealed class PicassoCosmeticEditor
{
	// A press and release this close together, in pixels, is a click
	const float ClickPixels = 5f;
	const int MostUndo = 64;

	PicassoDresserSystem _dresser;
	Scene _scene;
	PicassoTransformGizmo _gizmo = new PicassoTransformGizmo();
	PicassoGizmoFrame _frame = new PicassoGizmoFrame();
	// Drawn with real lines the menu's studio camera sees (it doesn't draw the debug overlay)
	PicassoLines _lines = new PicassoLines( "Picasso gizmo", PicassoLines.StudioTag );
	PicassoGizmoOperation _operation;
	int _hovered;
	bool _picking;
	Vector2 _pressedAt;
	List<string> _undo = new List<string>();
	List<string> _redo = new List<string>();
	string _before = "";
	System.Action _changed;
	System.Action _pickChanged;

	/// <param name="changed">Told after the outfit changes (to save it).</param>
	/// <param name="pickChanged">Told after another cosmetic is picked, or one is put on or taken off.</param>
	public PicassoCosmeticEditor( PicassoDresserSystem dresser, Scene scene, System.Action changed, System.Action pickChanged )
	{
		_dresser = dresser;
		_scene = scene;
		_changed = changed;
		_pickChanged = pickChanged;
	}

	/// <summary>The picked cosmetic's place among those worn; -1 for none.</summary>
	public int Picked { get; private set; } = -1;

	/// <summary>What an operation under way is doing; empty otherwise.</summary>
	public string Status { get; private set; } = "";

	/// <summary>Whether an operation is under way.</summary>
	public bool Busy => _operation is not null;

	/// <summary>The gizmo's mode: <see cref="PicassoTransformGizmo.Move"/>, <see cref="PicassoTransformGizmo.Rotate"/> or <see cref="PicassoTransformGizmo.Scale"/>.</summary>
	public int Mode => _gizmo.Mode;

	/// <summary>Shows the gizmo's <paramref name="mode"/> (the bar's Move, Rotate, Scale); an operation under way is confirmed first.</summary>
	public void SetMode( int mode )
	{
		if ( _operation is not null ) Confirm();
		_gizmo.Mode = mode;
	}

	/// <summary>The colour panel: a click on the picked item picks its part there instead of another cosmetic.</summary>
	public PicassoCosmeticPainter Painter { get; set; }

	/// <summary>The cosmetic under the mouse this frame (-1 for none): what a click would pick.</summary>
	public int Hovered { get; private set; } = -1;

	/// <summary>Why the last pick was refused (someone else is editing it while you dress together), "" for none; the page shows it and clears it.</summary>
	public string Refused { get; set; } = "";

	/// <summary>
	/// Picks the cosmetic at <paramref name="index"/> of those edited (<see cref="PicassoDresserSystem.Editing"/>), or
	/// none with -1. One someone else is editing (dressing together) isn't picked: <see cref="Refused"/> says who has it.
	/// </summary>
	public void Pick( int index )
	{
		if ( _operation is not null ) Cancel();
		var held = index >= 0 && index != Picked ? _dresser.HeldWords( index ) : "";
		if ( held != "" )
		{
			Refused = held;
			return;
		}
		Picked = index >= 0 && index < _dresser.Editing.Count ? index : -1;
		_dresser.EditingOutline( Picked, Hovered );
		_pickChanged();
	}

	/// <summary>
	/// Moves the operation under way with the mouse, finds the handle (or else the cosmetic) under it while it is over
	/// the 3D view (<paramref name="inWorld"/>), and draws the gizmo. Every frame.
	/// </summary>
	public void Tick( bool inWorld )
	{
		if ( Picked >= _dresser.Editing.Count ) Pick( -1 );

		var camera = _scene.Camera;
		if ( camera is null || !camera.IsValid() )
		{
			if ( _operation is not null ) Cancel();
			_hovered = PicassoTransformGizmo.None;
			Hovered = -1;
			_dresser.EditingOutline( Picked, -1 );
			_lines.Hide();
			return;
		}

		var mouse = Mouse.Position;
		var framed = Frame();
		if ( !framed && _operation is not null ) Cancel();
		if ( _operation is not null )
		{
			// Ctrl snaps and Shift slows the mouse while they are held
			var pose = _gizmo.Apply( _operation, _frame, camera, mouse, Input.Keyboard.Down( "ctrl" ), Input.Keyboard.Down( "shift" ) );
			Write( pose );
			Status = _gizmo.Describe( _operation, pose );
		}
		else _hovered = framed && inWorld ? _gizmo.HandleAt( _frame, camera, mouse ) : PicassoTransformGizmo.None;

		// What a click would pick: the cosmetic under the mouse, while no handle and no operation is
		Hovered = inWorld && _operation is null && _hovered == PicassoTransformGizmo.None && !_picking ? _dresser.EditingCosmeticAt( camera.ScreenPixelToRay( mouse ) ) : -1;
		_dresser.EditingOutline( Picked, Hovered );

		if ( !framed )
		{
			_lines.Hide();
			return;
		}
		_gizmo.Draw( _lines, _frame, camera, _hovered, _operation );
	}

	/// <summary>Removes the gizmo's lines and the outlines (the Dresser closed).</summary>
	public void Clear()
	{
		_dresser.EditingOutline( -1, -1 );
		_lines.Destroy();
	}

	/// <summary>Whether the edited cosmetic at <paramref name="index"/> can be moved, turned and sized now: one riding a bone (not clothes bending with the body), placed.</summary>
	public bool Movable( int index )
	{
		var on = _dresser.EditingAt( index );
		return on is not null && on.Pinned && on.Placed && on.Object is not null && on.Object.IsValid();
	}

	/// <summary>Where the gizmo's middle is now (the picked item's joint), for the cursor others see; false when nothing movable is picked.</summary>
	public bool Framed => Frame();
	public Vector3 Pivot => _frame.Pivot;

	// The picked item's frame now (one riding a bone only: clothes bending with the body can't be moved); false for none
	bool Frame()
	{
		var body = _dresser.EditingBody;
		if ( !Movable( Picked ) || body is null || !body.IsValid() ) return false;

		var on = _dresser.EditingAt( Picked );
		_frame.Pivot = on.Pivot;
		_frame.Axes = on.Heading;
		_frame.Scale = on.Size;
		return true;
	}

	/// <summary>A mouse button went down over the world.</summary>
	public void Pressed( string button )
	{
		if ( _operation is not null )
		{
			if ( button == "left" ) Confirm();
			else Cancel();
			return;
		}
		if ( button != "left" ) return;

		if ( _hovered != PicassoTransformGizmo.None && Frame() )
		{
			Begin( _gizmo.Grab( _hovered, Mouse.Position, Pose() ) );
			return;
		}

		_picking = true;
		_pressedAt = Mouse.Position;
	}

	/// <summary>A mouse button came up.</summary>
	public void Released( string button )
	{
		if ( button != "left" ) return;
		if ( _operation is not null && _operation.FromHandle ) Confirm();
		if ( !_picking ) return;

		_picking = false;
		var camera = _scene.Camera;
		if ( camera is null || (Mouse.Position - _pressedAt).Length > ClickPixels ) return;
		if ( Painter is not null && Painter.TakeClick() ) return;
		Pick( _dresser.EditingCosmeticAt( camera.ScreenPixelToRay( Mouse.Position ) ) );
	}

	/// <summary>A key over the menu; true when it was used.</summary>
	public bool Key( PicassoKey key )
	{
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
		// Undo is the owner's while you dress someone else (their Dresser notes your edits)
		if ( key.Ctrl && name == "z" && !_dresser.Guest )
		{
			if ( key.Shift ) Redo();
			else Undo();
			return true;
		}
		if ( key.Ctrl && name == "y" && !_dresser.Guest )
		{
			Redo();
			return true;
		}
		if ( (name == "g" || name == "r" || name == "s") && !key.Ctrl && !key.Shift )
		{
			var kind = name == "g" ? PicassoTransformGizmo.Move : name == "r" ? PicassoTransformGizmo.Rotate : PicassoTransformGizmo.Scale;
			// The gizmo shows that mode from now on (nothing picked: only that); with an item picked, the move starts too
			if ( !key.Alt ) _gizmo.Mode = kind;
			if ( Picked < 0 ) return !key.Alt;
			if ( key.Alt ) Reset( name );
			else Start( kind );
			return true;
		}
		if ( Picked < 0 ) return false;

		if ( name == "f" && !key.Ctrl && !key.Alt && !key.Shift )
		{
			SetFree( !_dresser.Editing[Picked].Free );
			return true;
		}
		if ( key.Shift && name == "d" )
		{
			Duplicate();
			return true;
		}
		if ( name == "delete" || name == "del" )
		{
			TakeOff();
			return true;
		}
		if ( key.Alt && name == "a" )
		{
			Pick( -1 );
			return true;
		}
		return false;
	}

	// The picked cosmetic's pose as the gizmo edits it
	PicassoGizmoPose Pose()
	{
		var c = _dresser.Editing[Picked];
		var pose = new PicassoGizmoPose();
		pose.Offset = new Vector3( c.Forward, c.Left, c.Up );
		pose.Turn = Rotation.From( c.Pitch, c.Yaw, c.Roll );
		pose.Size = c.Scale;
		return pose;
	}

	void Write( PicassoGizmoPose pose )
	{
		if ( Picked < 0 ) return;

		var c = _dresser.Editing[Picked];
		c.Forward = pose.Offset.x;
		c.Left = pose.Offset.y;
		c.Up = pose.Offset.z;
		var angles = pose.Turn.Angles();
		c.Pitch = angles.pitch;
		c.Yaw = angles.yaw;
		c.Roll = angles.roll;
		c.Scale = pose.Size;
		_changed();
	}

	void Start( int kind )
	{
		if ( !Frame() ) return;

		var operation = new PicassoGizmoOperation();
		operation.Kind = kind;
		operation.StartMouse = Mouse.Position;
		operation.Start = Pose();
		Begin( operation );
	}

	void Begin( PicassoGizmoOperation operation )
	{
		_operation = operation;
		_before = Snapshot();
		_hovered = PicassoTransformGizmo.None;
	}

	// Ends the operation where it is now: a number typed (or the mouse) applied once more, so Enter right after typing
	// counts even before the next frame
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
		if ( Picked >= 0 ) Write( start );
		Status = "";
	}

	// Alt+G, Alt+R, Alt+S: back to where it fits, unturned, at the size it fits at
	void Reset( string key )
	{
		Remember( Snapshot() );
		var c = _dresser.Editing[Picked];
		if ( key == "g" )
		{
			c.Forward = 0f;
			c.Left = 0f;
			c.Up = 0f;
		}
		else if ( key == "r" )
		{
			c.Pitch = 0f;
			c.Yaw = 0f;
			c.Roll = 0f;
		}
		else c.Scale = 1f;
		_changed();
	}

	void Duplicate()
	{
		// Someone else's outfit gets new items from the catalog only
		if ( !_dresser.CanWear || _dresser.Guest ) return;

		Remember( Snapshot() );
		var copy = Json.Deserialize<PicassoCosmetic>( Json.Serialize( _dresser.Cosmetics.Worn[Picked] ) );
		// A copy of an avatar item is yours: it counts against the cap and taking it off leaves the avatar's alone
		copy.Avatar = false;
		_dresser.Cosmetics.Worn.Add( copy );
		_changed();
		Pick( _dresser.Cosmetics.Worn.Count - 1 );
	}

	/// <summary>Takes the picked cosmetic off (dressing someone else: asks them to).</summary>
	public void TakeOff()
	{
		if ( Picked < 0 ) return;
		if ( _dresser.Guest )
		{
			_dresser.SendTakeOff( Picked );
			Pick( -1 );
			return;
		}

		Remember( Snapshot() );
		_dresser.TakeOff( Picked );
		_changed();
		Pick( -1 );
	}

	/// <summary>
	/// Places the picked cosmetic freely, or by auto-fit again, where it shows now (one undo step; dressing someone else,
	/// it asks them to); false when nothing that can be is picked (an item not known here). Clothes placed freely ride a
	/// bone and stop bending with the body.
	/// </summary>
	public bool SetFree( bool free )
	{
		if ( Picked < 0 || _operation is not null || !_dresser.CanPlaceFreely( Picked ) ) return false;
		if ( _dresser.Editing[Picked].Free == free ) return true;
		if ( _dresser.Guest ) return _dresser.SendFree( Picked, free );
		Remember( Snapshot() );
		_dresser.SetFree( Picked, free );
		_changed();
		return true;
	}

	/// <summary>Notes the outfit before a change made elsewhere (put on from the shelf), so it can be undone.</summary>
	public void BeforeChange() => Remember( Snapshot() );

	string Snapshot() => Json.Serialize( _dresser.Cosmetics );

	void Remember( string snapshot )
	{
		// Dressing someone else: their Dresser keeps the undo
		if ( _dresser.Guest ) return;
		_undo.Add( snapshot );
		if ( _undo.Count > MostUndo ) _undo.RemoveAt( 0 );
		_redo.Clear();
	}

	void Undo()
	{
		if ( _undo.Count == 0 ) return;
		_redo.Add( Snapshot() );
		Restore( _undo[_undo.Count - 1] );
		_undo.RemoveAt( _undo.Count - 1 );
	}

	void Redo()
	{
		if ( _redo.Count == 0 ) return;
		_undo.Add( Snapshot() );
		Restore( _redo[_redo.Count - 1] );
		_redo.RemoveAt( _redo.Count - 1 );
	}

	void Restore( string snapshot )
	{
		var saved = Json.Deserialize<PicassoCosmetics>( snapshot );
		if ( saved is null ) return;

		_dresser.Cosmetics.Worn.Clear();
		_dresser.Cosmetics.Worn.AddRange( saved.Worn );
		// Avatar items taken off go with it: an undone take-off puts the avatar's item back, a redo takes it off again
		_dresser.Cosmetics.Removed = saved.Removed ?? new List<string>();
		_changed();
		Pick( Picked < _dresser.Cosmetics.Worn.Count ? Picked : -1 );
	}
}
