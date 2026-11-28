/// <summary>
/// The pose editor in the world, on your character (the Poses page's Edit pose): a small ring on every joint you can
/// turn and a diamond on each hand and foot (gold when pinned). A left click on a ring picks that joint and shows the
/// Dresser's turning gizmo on it (rings about the character's forward, left and up, and a white ring about the view;
/// R turns with the mouse, X/Y/Z keep it to an axis); dragging a hand or foot diamond moves it with the full-body IK
/// (pinned ends stay put); Look at mode aims the head at the point you click on the character's front. Ctrl snaps,
/// Shift is finer. Every change is one undo step (Ctrl+Z / Ctrl+Y) and shows at once on your character.
/// </summary>
public sealed class PicassoPoseEditor
{
	const float ClickPixels = 5f;
	const float JointPixels = 10f;
	// The joints offered as rings (citizen names; other rigs through their roles)
	string[] Joints = new string[]
	{
		"pelvis", "spine_0", "spine_1", "spine_2", "neck_0", "head",
		"clavicle_L", "arm_upper_L", "arm_lower_L", "hand_L", "clavicle_R", "arm_upper_R", "arm_lower_R", "hand_R",
		"leg_upper_L", "leg_lower_L", "ankle_L", "ball_L", "leg_upper_R", "leg_lower_R", "ankle_R", "ball_R",
	};

	Scene _scene;
	PicassoPoseSystem _poses;
	PicassoPoseEditing _editing;
	PicassoPoseBody _rig;
	SkinnedModelRenderer _body;
	PicassoTransformGizmo _gizmo = new PicassoTransformGizmo();
	PicassoGizmoFrame _frame = new PicassoGizmoFrame();
	PicassoLines _lines = new PicassoLines( "Picasso pose gizmo", PicassoLines.StudioTag );
	PicassoGizmoOperation _operation;
	PicassoUndoHistory _history = new PicassoUndoHistory();
	List<int> _jointBones = new List<int>();
	List<PicassoPoseMorph> _face = new List<PicassoPoseMorph>();
	int _hovered;
	// The joint under the mouse when nothing is grabbed, -1 for none; an IK end is -2 - end
	int _hoveredJoint = -1;
	int _dragEnd = -1;
	Vector3 _dragFrom;
	bool _picking;
	Vector2 _pressedAt;
	string _before = "";
	Color _ring = new Color( 0.97f, 0.92f, 0.83f, 0.85f );
	Color _gold = new Color( 0.98f, 0.69f, 0.01f );
	Color _blue = new Color( 0.16f, 0.37f, 0.77f );

	public PicassoPoseEditor( Scene scene, PicassoPoseSystem poses )
	{
		_scene = scene;
		_poses = poses;
	}

	/// <summary>Whether a pose is being edited (on a body that takes one).</summary>
	public bool IsOpen => _editing is not null;

	/// <summary>Why it can't open on your character now, "" when it can.</summary>
	public string WhyNot
	{
		get
		{
			var body = _poses.Body;
			if ( body is null || !body.IsValid() || body.Model is null ) return "Your character isn't here yet.";
			var rig = _poses.RigOf( body.Model );
			if ( rig is null || !rig.TakesPoses ) return "This model's bones can't be posed.";
			return "";
		}
	}

	/// <summary>The joint picked (a bone index), -1 for none.</summary>
	public int Picked { get; private set; } = -1;

	/// <summary>Clicking the character aims the head at the point (instead of picking joints).</summary>
	public bool LookMode { get; set; }

	/// <summary>What an operation under way is doing, "" otherwise.</summary>
	public string Status { get; private set; } = "";

	/// <summary>Whether an operation is under way (the page's right click is then cancel).</summary>
	public bool Busy => _operation is not null || _dragEnd >= 0;

	/// <summary>Bumped on every change (the panel redraws its labels).</summary>
	public int Version { get; private set; }

	public PicassoPoseEditing Editing => _editing;
	public List<PicassoPoseMorph> Face => _face;
	public PicassoUndoHistory History => _history;

	/// <summary>The morph names your model's face has ("" list without a body).</summary>
	public List<string> MorphNames
	{
		get
		{
			var names = new List<string>();
			if ( _body is not null && _body.IsValid() )
				foreach ( var name in _body.Morphs.Names ) names.Add( name );
			return names;
		}
	}

	/// <summary>
	/// Starts editing on your character from <paramref name="start"/> (null: what it shows now: a pose, an emote's
	/// frame, or standing). False when it can't (see <see cref="WhyNot"/>).
	/// </summary>
	public bool Open( PicassoPoseFile start )
	{
		if ( WhyNot != "" ) return false;
		_body = _poses.Body;
		_rig = _poses.RigOf( _body.Model );
		_editing = new PicassoPoseEditing( _rig.Skeleton, _rig.BoneForRole );
		_jointBones.Clear();
		foreach ( var joint in Joints )
		{
			var mapped = _rig.BoneForRole.Invoke( joint );
			var at = mapped == "" ? -1 : _rig.Skeleton.IndexOf( mapped );
			if ( at >= 0 && !_jointBones.Contains( at ) ) _jointBones.Add( at );
		}
		_face.Clear();
		if ( start is not null )
		{
			_editing.Read( start, _rig.BoneForRole );
			foreach ( var morph in start.Face )
			{
				var copy = new PicassoPoseMorph();
				copy.Name = morph.Name;
				copy.Weight = morph.Weight;
				_face.Add( copy );
			}
		}
		else CaptureShown();
		_history.Clear();
		// Hold it on the character: the editor's turns go straight in from here on
		var held = new PicassoPoseFile();
		held.Model = _body.Model.ResourcePath ?? "";
		Write( held );
		_poses.UsePose( held );
		Show();
		return true;
	}

	/// <summary>Stops editing: the gizmo goes; the pose stays held as it is until you leave or change it.</summary>
	public void Close()
	{
		if ( _operation is not null ) Cancel();
		_editing = null;
		_body = null;
		Picked = -1;
		LookMode = false;
		_lines.Hide();
	}

	public void Destroy()
	{
		Close();
		_lines.Destroy();
	}

	/// <summary>The pose as made: bones, pelvis, face (name, model, props and picture are the caller's).</summary>
	public void Write( PicassoPoseFile pose )
	{
		if ( _editing is null ) return;
		_editing.Write( pose, _rig.RoleOf );
		pose.Face.Clear();
		foreach ( var morph in _face )
		{
			if ( morph.Weight <= 0.001f ) continue;
			var copy = new PicassoPoseMorph();
			copy.Name = morph.Name;
			copy.Weight = MathF.Round( morph.Weight * 1000f ) / 1000f;
			pose.Face.Add( copy );
		}
		if ( _body is not null && _body.IsValid() && _body.Model is not null ) pose.Model = _body.Model.ResourcePath ?? "";
	}

	// ------------------------------------------------------------------ changes (each one undo step)

	/// <summary>Left and right swapped.</summary>
	public void Mirror() => Step( "Mirror", () => _editing.Mirror() );

	/// <summary>Back to standing (the bind pose), face cleared.</summary>
	public void Reset() => Step( "Reset pose", () =>
	{
		_editing.Clear();
		_face.Clear();
	} );

	/// <summary>Takes <paramref name="pose"/> whole (a preset or saved pose as the start).</summary>
	public void Take( PicassoPoseFile pose, string label ) => Step( label, () =>
	{
		_editing.Read( pose, _rig.BoneForRole );
		_face.Clear();
		foreach ( var morph in pose.Face )
		{
			var copy = new PicassoPoseMorph();
			copy.Name = morph.Name;
			copy.Weight = morph.Weight;
			_face.Add( copy );
		}
	} );

	/// <summary>
	/// Blends from the pose at the start of this blend (<paramref name="from"/>, a snapshot) to <paramref name="other"/>
	/// by <paramref name="t"/>; live while a slider moves, so the caller records one step at the end with
	/// <see cref="Record"/>.
	/// </summary>
	public void BlendLive( string from, PicassoPoseFile other, float t )
	{
		if ( _editing is null || other is null ) return;
		var count = _editing.Skeleton.Count;
		var start = new PicassoPoseEditing( _editing.Skeleton, _rig.BoneForRole );
		if ( !start.Restore( from ) ) return;
		var target = new PicassoPoseEditing( _editing.Skeleton, _rig.BoneForRole );
		target.Read( other, _rig.BoneForRole );
		var fromTurns = (Rotation[])start.Turns.Clone();
		var fromGiven = (bool[])start.Given.Clone();
		_editing.Blend( fromTurns, fromGiven, start.Root, target.Turns, target.Given, target.Root, Math.Clamp( t, 0f, 1f ) );
		Show();
	}

	/// <summary>A face morph's weight (0 to 1), live; <see cref="Record"/> the step when the slider is let go.</summary>
	public void SetMorph( string name, float weight )
	{
		PicassoPoseMorph found = null;
		foreach ( var morph in _face )
			if ( morph.Name == name ) found = morph;
		if ( found is null )
		{
			if ( weight <= 0f || _face.Count >= PicassoPoseLimits.MostMorphs ) return;
			found = new PicassoPoseMorph();
			found.Name = name;
			_face.Add( found );
		}
		found.Weight = Math.Clamp( weight, 0f, 1f );
		_poses.Mine.Face( _face );
		Version++;
	}

	public float MorphOf( string name )
	{
		foreach ( var morph in _face )
			if ( morph.Name == name ) return morph.Weight;
		return 0f;
	}

	/// <summary>The whole edit (pose and face) as text: what undo keeps.</summary>
	public string Snapshot()
	{
		if ( _editing is null ) return "";
		var text = _editing.Snapshot() + "\n";
		foreach ( var morph in _face ) text += morph.Name + "=" + (int)MathF.Round( morph.Weight * 1000f ) + ",";
		return text;
	}

	/// <summary>Records one undo step from <paramref name="before"/> (a <see cref="Snapshot"/>) to now.</summary>
	public void Record( string label, string before )
	{
		var after = Snapshot();
		if ( before != after ) _history.Record( label, before, after );
		Version++;
	}

	public bool Undo() => Restore( _history.Undo() );
	public bool Redo() => Restore( _history.Redo() );

	public void SetPinned( int end, bool pinned )
	{
		if ( _editing is null ) return;
		_editing.SetPinned( end, pinned );
		Version++;
	}

	// ------------------------------------------------------------------ the world

	/// <summary>Draws the joints and the gizmo, and moves a drag on. Every frame while open.</summary>
	public void Tick()
	{
		if ( _editing is null ) return;
		var camera = _scene.Camera;
		if ( _body is null || !_body.IsValid() || _body != _poses.Body || camera is null || !camera.IsValid() )
		{
			// Your body changed under the editor (a model switch): it can't go on
			Close();
			return;
		}
		var mouse = Mouse.Position;
		if ( _operation is not null )
		{
			var pose = _gizmo.Apply( _operation, _frame, camera, mouse, Input.Keyboard.Down( "ctrl" ), Input.Keyboard.Down( "shift" ) );
			ApplyTurn( pose );
			Status = _gizmo.Describe( _operation, pose );
		}
		else if ( _dragEnd >= 0 ) DragEnd( camera, mouse );
		else
		{
			_hovered = Picked >= 0 && FramePicked() ? _gizmo.HandleAt( _frame, camera, mouse ) : PicassoTransformGizmo.None;
			_hoveredJoint = _hovered == PicassoTransformGizmo.None ? JointAt( camera, mouse ) : -1;
		}
		Draw( camera );
	}

	/// <summary>A mouse button went down over the world.</summary>
	public void Pressed( string button )
	{
		if ( _editing is null ) return;
		if ( _operation is not null )
		{
			if ( button == "left" ) Confirm();
			else Cancel();
			return;
		}
		if ( button != "left" ) return;
		if ( _hovered != PicassoTransformGizmo.None && FramePicked() )
		{
			Begin( _gizmo.Grab( _hovered, Mouse.Position, new PicassoGizmoPose() ) );
			return;
		}
		if ( _hoveredJoint <= -2 && _editing.HasIk )
		{
			_dragEnd = -2 - _hoveredJoint;
			_dragFrom = _editing.Positions[_editing.EndBone( _dragEnd )];
			_before = Snapshot();
			_pressedAt = Mouse.Position;
			return;
		}
		_picking = true;
		_pressedAt = Mouse.Position;
	}

	/// <summary>A mouse button came up.</summary>
	public void Released( string button )
	{
		if ( _editing is null || button != "left" ) return;
		if ( _operation is not null && _operation.FromHandle ) Confirm();
		if ( _dragEnd >= 0 )
		{
			var end = _dragEnd;
			_dragEnd = -1;
			Status = "";
			// A click on a diamond without a drag pins or unpins it
			if ( (Mouse.Position - _pressedAt).Length <= ClickPixels )
			{
				_editing.Restore( _before.Substring( 0, _before.IndexOf( '\n' ) ) );
				SetPinned( end, !_editing.IsPinned( end ) );
				Show();
				return;
			}
			Record( "Move " + EndName( end ), _before );
			return;
		}
		if ( !_picking ) return;
		_picking = false;
		if ( (Mouse.Position - _pressedAt).Length > ClickPixels ) return;
		if ( LookMode )
		{
			LookAtMouse();
			return;
		}
		Picked = _hoveredJoint >= 0 ? _hoveredJoint : -1;
		Version++;
	}

	/// <summary>A key over the menu; true when used (R turns the picked joint, X/Y/Z an axis, Escape cancels).</summary>
	public bool Key( PicassoKey key )
	{
		if ( _editing is null ) return false;
		var name = key.Button;
		if ( key.Ctrl && name == "z" ) return Undo() || true;
		if ( key.Ctrl && name == "y" ) return Redo() || true;
		if ( _operation is not null )
		{
			if ( name == "escape" )
			{
				Cancel();
				return true;
			}
			if ( name == "enter" || name == "space" )
			{
				Confirm();
				return true;
			}
			if ( name == "x" || name == "y" || name == "z" )
			{
				var axis = name == "x" ? 0 : name == "y" ? 1 : 2;
				_operation.Axis = _operation.Axis == axis ? -1 : axis;
				return true;
			}
			return _gizmo.Type( _operation, name );
		}
		if ( name == "r" && Picked >= 0 && FramePicked() )
		{
			var operation = new PicassoGizmoOperation();
			operation.Kind = PicassoTransformGizmo.Rotate;
			operation.StartMouse = Mouse.Position;
			operation.Start = new PicassoGizmoPose();
			Begin( operation );
			return true;
		}
		if ( name == "m" && !key.Ctrl )
		{
			Mirror();
			return true;
		}
		if ( name == "escape" && Picked >= 0 )
		{
			Picked = -1;
			Version++;
			return true;
		}
		return false;
	}

	// ------------------------------------------------------------------ inside

	void Step( string label, System.Action change )
	{
		if ( _editing is null ) return;
		var before = Snapshot();
		change();
		Show();
		Record( label, before );
	}

	bool Restore( string snapshot )
	{
		if ( _editing is null || snapshot is null ) return false;
		var cut = snapshot.IndexOf( '\n' );
		if ( cut < 0 || !_editing.Restore( snapshot.Substring( 0, cut ) ) ) return false;
		_face.Clear();
		foreach ( var pair in snapshot.Substring( cut + 1 ).Split( ',', System.StringSplitOptions.RemoveEmptyEntries ) )
		{
			var equals = pair.IndexOf( '=' );
			if ( equals <= 0 ) continue;
			var morph = new PicassoPoseMorph();
			morph.Name = pair.Substring( 0, equals );
			morph.Weight = pair.Substring( equals + 1 ).ToInt( 0 ) / 1000f;
			_face.Add( morph );
		}
		Show();
		Version++;
		return true;
	}

	// The editor's pose onto your character
	void Show()
	{
		if ( _editing is null ) return;
		_poses.Mine.HoldTurns( _editing.Turns, _editing.Given, _editing.Root );
		_poses.Mine.Face( _face );
		Version++;
	}

	// The pose shown now (a pose, an emote's frame, or standing) as the editor's start
	void CaptureShown()
	{
		var count = _rig.Skeleton.Count;
		var positions = new Vector3[count];
		var rotations = new Rotation[count];
		if ( !_poses.Mine.Active ) return;
		_poses.Mine.Capture( positions, rotations );
		var turns = new Rotation[count];
		var given = new bool[count];
		for ( int i = 0; i < count; i++ )
		{
			turns[i] = _rig.Skeleton.TurnOf( i, rotations[i] );
			given[i] = true;
		}
		var root = _editing.RootBone;
		var move = root >= 0 ? positions[root] - _rig.Skeleton.BindPositions[root] : Vector3.Zero;
		_editing.Set( turns, given, move );
	}

	void Begin( PicassoGizmoOperation operation )
	{
		_operation = operation;
		_before = Snapshot();
		_hovered = PicassoTransformGizmo.None;
	}

	void Confirm()
	{
		var camera = _scene.Camera;
		if ( camera is not null && FramePicked() ) ApplyTurn( _gizmo.Apply( _operation, _frame, camera, Mouse.Position, Input.Keyboard.Down( "ctrl" ), Input.Keyboard.Down( "shift" ) ) );
		_operation = null;
		Status = "";
		Record( "Turn " + BoneName( Picked ), _before );
	}

	void Cancel()
	{
		_operation = null;
		Status = "";
		Restore( _before );
	}

	// The gizmo's turn, from the operation's start, onto the picked joint (axes are the character's)
	void ApplyTurn( PicassoGizmoPose pose )
	{
		var cut = _before.IndexOf( '\n' );
		_editing.Restore( _before.Substring( 0, cut ) );
		_editing.TurnBone( Picked, pose.Turn );
		_poses.Mine.HoldTurns( _editing.Turns, _editing.Given, _editing.Root );
	}

	bool FramePicked()
	{
		if ( Picked < 0 || _body is null ) return false;
		var world = _body.WorldTransform;
		_frame.Pivot = world.PointToWorld( _editing.Positions[Picked] );
		_frame.Axes = world.Rotation;
		_frame.Scale = _body.WorldScale.x;
		return true;
	}

	// An IK end follows the mouse in the plane facing the camera through where it started
	void DragEnd( CameraComponent camera, Vector2 mouse )
	{
		var world = _body.WorldTransform;
		var from = world.PointToWorld( _dragFrom );
		var ray = camera.ScreenPixelToRay( mouse );
		var normal = camera.WorldRotation.Forward;
		var denominator = Vector3.Dot( ray.Forward, normal );
		if ( MathF.Abs( denominator ) < 0.0001f ) return;
		var distance = Vector3.Dot( from - ray.Position, normal ) / denominator;
		if ( distance <= 0f ) return;
		var target = world.PointToLocal( ray.Position + ray.Forward * distance );
		var cut = _before.IndexOf( '\n' );
		_editing.Restore( _before.Substring( 0, cut ) );
		// A few rounds settle the solve from the same start each frame
		for ( int i = 0; i < 3; i++ ) _editing.Reach( _dragEnd, target );
		_poses.Mine.HoldTurns( _editing.Turns, _editing.Given, _editing.Root );
		Status = "Move " + EndName( _dragEnd ) + ": click to pin, drag to move";
	}

	void LookAtMouse()
	{
		var camera = _scene.Camera;
		if ( camera is null ) return;
		var world = _body.WorldTransform;
		var head = _editing.Head;
		if ( head < 0 ) return;
		var ray = camera.ScreenPixelToRay( Mouse.Position );
		// The point on the ray as far from the camera as the head is
		var headAt = world.PointToWorld( _editing.Positions[head] );
		var along = MathF.Max( 8f, Vector3.Dot( headAt - ray.Position, ray.Forward ) );
		var target = world.PointToLocal( ray.Position + ray.Forward * along );
		Step( "Look at", () => _editing.LookAt( target ) );
	}

	// The joint ring or IK diamond nearest the mouse within reach: a bone index, -2 - end for a diamond, -1 for none
	int JointAt( CameraComponent camera, Vector2 mouse )
	{
		var world = _body.WorldTransform;
		var best = -1;
		var bestPixels = JointPixels;
		if ( _editing.HasIk )
			for ( int end = 0; end < 4; end++ )
			{
				var bone = _editing.EndBone( end );
				if ( bone < 0 ) continue;
				var at = world.PointToWorld( _editing.Positions[bone] );
				if ( Vector3.Dot( camera.WorldRotation.Forward, at - camera.WorldPosition ) <= 0f ) continue;
				var pixels = (camera.PointToScreenPixels( at ) - mouse).Length - 4f;
				if ( pixels < bestPixels )
				{
					bestPixels = pixels;
					best = -2 - end;
				}
			}
		foreach ( var bone in _jointBones )
		{
			var at = world.PointToWorld( _editing.Positions[bone] );
			if ( Vector3.Dot( camera.WorldRotation.Forward, at - camera.WorldPosition ) <= 0f ) continue;
			var pixels = (camera.PointToScreenPixels( at ) - mouse).Length;
			if ( pixels < bestPixels )
			{
				bestPixels = pixels;
				best = bone;
			}
		}
		return best;
	}

	void Draw( CameraComponent camera )
	{
		var world = _body.WorldTransform;
		_lines.Begin();
		var facing = camera.WorldRotation.Forward;
		foreach ( var bone in _jointBones )
		{
			var at = world.PointToWorld( _editing.Positions[bone] );
			var size = (at - camera.WorldPosition).Length * 0.012f;
			var colour = bone == Picked ? _gold : bone == _hoveredJoint ? new Color( 1f, 1f, 1f ) : _ring;
			_lines.Ring( at, facing, size, colour, size * 0.25f, 16 );
		}
		if ( _editing.HasIk )
			for ( int end = 0; end < 4; end++ )
			{
				var bone = _editing.EndBone( end );
				if ( bone < 0 ) continue;
				var at = world.PointToWorld( _editing.Positions[bone] );
				var size = (at - camera.WorldPosition).Length * 0.02f;
				var colour = _editing.IsPinned( end ) ? _gold : _hoveredJoint == -2 - end || _dragEnd == end ? new Color( 1f, 1f, 1f ) : _blue;
				// A diamond: a four-segment ring
				_lines.Ring( at, facing, size, colour, size * 0.22f, 4 );
			}
		if ( Picked >= 0 && FramePicked() ) _gizmo.Draw( _lines, _frame, camera, _hovered, _operation );
		_lines.End();
	}

	string BoneName( int bone ) => bone < 0 ? "" : PicassoPoseNames.Joint( _rig.RoleOf.Invoke( _editing.Skeleton.Names[bone] ), _editing.Skeleton.Names[bone] );

	static string EndName( int end ) => end == 0 ? "left hand" : end == 1 ? "right hand" : end == 2 ? "left foot" : "right foot";
}
