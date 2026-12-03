/// <summary>
/// The Effects workspace's spatial editing on your character in the 3D view:
/// - a small ring on every joint an effect can sit on (the picked layer's joint full white, the one under the mouse
///   white and larger, the rest faint); a click on a joint puts the picked layer (or the whole effect) there;
/// - the move gizmo (the Dresser's, Blender's colours, white on hover) where the picked layer sits: dragging an arrow
///   moves it along that axis, the centre circle moves it in the view's plane; G moves it with the mouse (X, Y, Z keep
///   it to an axis, a click or Enter confirms, a right click or Escape cancels); Ctrl snaps to inches, Shift is finer;
///   Alt+G puts it back on its joint.
/// Axes are the body's (forward, left, up) or, for a layer locked to its joint, the joint's own. Drawn with real lines
/// the menu's studio camera sees. Nothing here changes the script: the page is told (<see cref="JointPicked"/>,
/// <see cref="Moved"/>, <see cref="Done"/>) and writes it.
/// </summary>
public sealed class PicassoEffectsAnchors
{
	// A press and release this close together, in pixels, is a click; a joint this near the mouse is under it
	const float ClickPixels = 5f;
	const float JointPixels = 16f;
	// A joint ring's radius for its distance from the camera (about 5 px at 1080p), and its line's share of it
	const float RingForDistance = 0.006f;
	const float RingWidth = 0.22f;

	PicassoEffectsSystem _effects;
	Scene _scene;
	PicassoFxBody _body = new PicassoFxBody();
	PicassoLines _marks = new PicassoLines( "Picasso effect joints", PicassoLines.StudioTag );
	PicassoLines _gizmoLines = new PicassoLines( "Picasso effect gizmo", PicassoLines.StudioTag );
	PicassoTransformGizmo _gizmo = new PicassoTransformGizmo();
	PicassoGizmoFrame _frame = new PicassoGizmoFrame();
	PicassoGizmoOperation _operation;
	int _handle;
	bool _pressed;
	Vector2 _pressedAt;
	Color _faint = new Color( 1f, 1f, 1f, 0.35f );
	Color _white = new Color( 1f, 1f, 1f, 1f );
	// Each joint's place this frame and how far in front of the camera it is (0 or less: behind)
	Vector3[] _at = new Vector3[PicassoFxJoints.Ground + 1];
	float[] _away = new float[PicassoFxJoints.Ground + 1];

	public PicassoEffectsAnchors( PicassoEffectsSystem effects, Scene scene )
	{
		_effects = effects;
		_scene = scene;
	}

	/// <summary>Whether the joints and the gizmo show (an effect is open for editing and not in preview).</summary>
	public bool Shown { get; set; }

	/// <summary>The joint the picked layer sits on (<see cref="PicassoFxJoints"/>), drawn full.</summary>
	public int Joint { get; set; } = PicassoFxJoints.Chest;

	/// <summary>Added before the picked layer's own offset: the effect's offset when a layer is picked, none for the effect itself.</summary>
	public Vector3 BaseOffset { get; set; }

	/// <summary>The picked layer's (or effect's) offset: forward, left, up inches from its joint.</summary>
	public Vector3 Offset { get; set; }

	/// <summary>Whether the picked layer is locked to its joint (its axes turn with the joint).</summary>
	public bool Bolted { get; set; }

	/// <summary>Whether the picked thing can move (a ghost layer can't).</summary>
	public bool Movable { get; set; } = true;

	/// <summary>The joint under the mouse, -1 for none; and where it is on screen (pixels).</summary>
	public int HoveredJoint { get; private set; } = -1;
	public Vector2 HoveredAt { get; private set; }

	/// <summary>Whether the gizmo is being dragged or moved with G (the 3D view's right click cancels it then).</summary>
	public bool Busy => _operation is not null;

	/// <summary>What the move under way is doing ("" for none).</summary>
	public string Status { get; private set; } = "";

	/// <summary>A joint was clicked.</summary>
	public System.Action<int> JointPicked { get; set; }

	/// <summary>The offset moved (live, while dragging).</summary>
	public System.Action<Vector3> Moved { get; set; }

	/// <summary>A move ended: true when kept, false when cancelled (the start offset was sent back with <see cref="Moved"/>).</summary>
	public System.Action<bool> Done { get; set; }

	/// <summary>Finds what is under the mouse, moves the move under way, and draws. Every frame; <paramref name="mouseInWorld"/>: the mouse is over the 3D view, not a panel.</summary>
	public void Tick( bool mouseInWorld )
	{
		var camera = _scene.Camera;
		var player = _effects.Player;
		var renderer = player is null ? null : player.Renderer;
		if ( !Shown || camera is null || !camera.IsValid() || !_body.Use( renderer ) )
		{
			if ( _operation is not null ) Cancel();
			HoveredJoint = -1;
			_marks.Hide();
			_gizmoLines.Hide();
			return;
		}

		var mouse = Mouse.Position;
		Place();
		if ( _operation is not null )
		{
			var pose = _gizmo.Apply( _operation, _frame, camera, mouse, Input.Keyboard.Down( "ctrl" ), Input.Keyboard.Down( "shift" ) );
			var held = Hold( pose.Offset );
			Status = _gizmo.Describe( _operation, pose );
			if ( held != Offset )
			{
				Offset = held;
				Place();
				if ( Moved is not null ) Moved( held );
			}
		}
		else _handle = mouseInWorld && Movable ? _gizmo.HandleAt( _frame, camera, mouse ) : PicassoTransformGizmo.None;

		// The joints: nearest to the mouse within reach, unless a gizmo handle is under it
		HoveredJoint = -1;
		var nearest = JointPixels;
		var forward = camera.WorldRotation.Forward;
		for ( int joint = 0; joint <= PicassoFxJoints.Ground; joint++ )
		{
			var at = _body.Place( joint );
			var away = Vector3.Dot( at - camera.WorldPosition, forward );
			_at[joint] = at;
			_away[joint] = away;
			if ( away <= 1f ) continue;
			var screen = camera.PointToScreenPixels( at );
			var distance = (screen - mouse).Length;
			if ( mouseInWorld && _operation is null && _handle == PicassoTransformGizmo.None && distance < nearest )
			{
				nearest = distance;
				HoveredJoint = joint;
				HoveredAt = screen;
			}
		}

		_marks.Begin();
		for ( int joint = 0; joint <= PicassoFxJoints.Ground; joint++ )
		{
			var away = _away[joint];
			if ( away <= 1f ) continue;
			var picked = joint == Joint;
			var hovered = joint == HoveredJoint;
			var radius = away * RingForDistance * (hovered ? 1.6f : picked ? 1.3f : 1f);
			_marks.Ring( _at[joint], forward, radius, picked || hovered ? _white : _faint, radius * RingWidth * (picked ? 2f : 1f), 16 );
		}
		_marks.End();

		if ( Movable ) _gizmo.Draw( _gizmoLines, _frame, camera, _handle, _operation );
		else _gizmoLines.Hide();
	}

	// The gizmo's frame: where the picked thing sits now, the body's (or its joint's) axes, the body's size
	void Place()
	{
		_body.Locate( Joint );
		var axes = Bolted ? _body.Turn : _body.Facing;
		_frame.Axes = axes;
		_frame.Pivot = (Bolted ? _body.BoltedAt : _body.At) + axes * _body.Fit( Joint, BaseOffset + Offset );
		_frame.Scale = _body.Scale;
	}

	// An offset held to the language's reach each way, to tenths
	static Vector3 Hold( Vector3 offset )
	{
		var most = PicassoFxLayer.MaxOffset;
		return new Vector3( Tenth( Math.Clamp( offset.x, -most, most ) ), Tenth( Math.Clamp( offset.y, -most, most ) ), Tenth( Math.Clamp( offset.z, -most, most ) ) );
	}

	static float Tenth( float v ) => MathF.Round( v * 10f ) / 10f;

	/// <summary>A mouse button went down over the 3D view; true when used.</summary>
	public bool Pressed( string button )
	{
		if ( !Shown ) return false;
		if ( _operation is not null )
		{
			if ( button == "left" ) Confirm();
			else Cancel();
			return true;
		}
		if ( button != "left" ) return false;
		if ( _handle != PicassoTransformGizmo.None && Movable )
		{
			var start = new PicassoGizmoPose();
			start.Offset = Offset;
			_operation = _gizmo.Grab( _handle, Mouse.Position, start );
			return true;
		}
		_pressed = HoveredJoint >= 0;
		_pressedAt = Mouse.Position;
		return _pressed;
	}

	/// <summary>A mouse button came up; true when used.</summary>
	public bool Released( string button )
	{
		if ( button != "left" ) return false;
		if ( _operation is not null && _operation.FromHandle )
		{
			Confirm();
			return true;
		}
		if ( !_pressed ) return false;
		_pressed = false;
		if ( HoveredJoint < 0 || (Mouse.Position - _pressedAt).Length > ClickPixels ) return true;
		if ( JointPicked is not null ) JointPicked( HoveredJoint );
		return true;
	}

	/// <summary>A key over the 3D view; true when used (G, X / Y / Z, Enter, Escape, Alt+G, digits while moving).</summary>
	public bool Key( PicassoKey key )
	{
		if ( !Shown || !Movable ) return false;
		var name = key.Button;
		if ( _operation is not null )
		{
			if ( name == "x" || name == "y" || name == "z" )
			{
				var axis = name == "x" ? 0 : name == "y" ? 1 : 2;
				var plane = key.Shift;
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

		if ( name != "g" || key.Ctrl ) return false;
		if ( key.Alt )
		{
			Offset = Vector3.Zero;
			if ( Moved is not null ) Moved( Vector3.Zero );
			if ( Done is not null ) Done( true );
			return true;
		}
		var operation = new PicassoGizmoOperation();
		operation.Kind = PicassoTransformGizmo.Move;
		operation.StartMouse = Mouse.Position;
		var start = new PicassoGizmoPose();
		start.Offset = Offset;
		operation.Start = start;
		_operation = operation;
		return true;
	}

	/// <summary>Ends a move under way where it is (leaving the workspace, opening another effect).</summary>
	public void Confirm()
	{
		if ( _operation is null ) return;
		_operation = null;
		Status = "";
		if ( Done is not null ) Done( true );
	}

	/// <summary>Takes a move under way back to where it began.</summary>
	public void Cancel()
	{
		if ( _operation is null ) return;
		var start = _operation.Start.Offset;
		_operation = null;
		Status = "";
		Offset = start;
		if ( Moved is not null ) Moved( start );
		if ( Done is not null ) Done( false );
	}

	/// <summary>Removes the rings and the gizmo for good (the workspace closed).</summary>
	public void Clear()
	{
		_operation = null;
		_marks.Destroy();
		_gizmoLines.Destroy();
	}
}
