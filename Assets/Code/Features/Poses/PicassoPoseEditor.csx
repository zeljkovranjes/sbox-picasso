/// <summary>
/// The pose editor in the world, on your character (the Poses page's Edit pose): a dot on every joint you can bend, and
/// a larger dot on each hand and foot (gold when pinned). Drag a joint's dot and the bone above it turns about its own
/// joint so the dot follows the mouse (the elbow's dot swings the upper arm from the shoulder; the dot over the head
/// nods the head; the pelvis's moves the whole body); a faint line shows which bone moves. Drag a hand or foot and the
/// body bends to reach it (full-body IK; pinned ends stay put); click one to pin it. Look at mode aims the head at the
/// point you click. Every change is one undo step (Ctrl+Z / Ctrl+Y), Escape gives up a drag, and it shows at once on
/// your character (on the body a worn model follows, see <see cref="PicassoPoseSystem.Driven"/>).
/// </summary>
public sealed class PicassoPoseEditor
{
	const float ClickPixels = 5f;
	const float JointPixels = 12f;
	// The joints with a dot (citizen names; other rigs through their roles). Hips and the lowest spine bone have none:
	// what turns them (the pelvis) would swing the whole body. Hands and feet are IK ends where the rig has IK.
	string[] Joints = new string[]
	{
		"pelvis", "spine_1", "spine_2", "neck_0", "head",
		"arm_upper_L", "arm_lower_L", "hand_L", "arm_upper_R", "arm_lower_R", "hand_R",
		"leg_lower_L", "ankle_L", "ball_L", "leg_lower_R", "ankle_R", "ball_R",
	};
	// The dot over the head (it nods the head itself), told apart from bone indices
	const int HeadTip = 100000;
	// How far over the head bone its dot sits, along the neck (inches)
	const float HeadTipReach = 7f;

	Scene _scene;
	PicassoPoseSystem _poses;
	PicassoPoseEditing _editing;
	PicassoPoseBody _rig;
	SkinnedModelRenderer _body;
	// The player holding the pose made (your own, or a stand-in's) and whether the body is yours
	PicassoPosePlayer _player;
	bool _mine;
	PicassoLines _lines = new PicassoLines( "Picasso pose gizmo", PicassoLines.StudioTag );
	PicassoUndoHistory _history = new PicassoUndoHistory();
	List<int> _jointBones = new List<int>();
	List<PicassoPoseMorph> _face = new List<PicassoPoseMorph>();
	// The dot under the mouse when nothing is dragged: a bone index (or HeadTip), -2 - end for a hand or foot, -1 none
	int _hoveredJoint = -1;
	int _dragEnd = -1;
	Vector3 _dragFrom;
	// A joint's dot being dragged (a bone index or HeadTip; -1 none), the bone it turns (-1: the pelvis, moved), and
	// where the dot started (model space)
	int _dragJoint = -1;
	int _dragPivot = -1;
	Vector3 _dotFrom;
	bool _picking;
	Vector2 _pressedAt;
	string _before = "";
	Color _dot = new Color( 0.97f, 0.95f, 0.9f, 0.9f );
	Color _edge = new Color( 0f, 0f, 0f, 0.55f );
	Color _gold = new Color( 0.98f, 0.69f, 0.01f );
	Color _blue = new Color( 0.2f, 0.45f, 0.95f );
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
			var body = PicassoPoseSystem.Driven( _poses.Body );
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
	public bool Busy => _dragJoint >= 0 || _dragEnd >= 0;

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
		Begin( PicassoPoseSystem.Driven( _poses.Body ), _poses.Mine, true, start );
		return true;
	}

	/// <summary>
	/// Starts editing on another body (photo mode's stand-ins) through its own <paramref name="player"/>, from
	/// <paramref name="start"/> (null: what the player shows now). Never sent anywhere: the caller keeps the pose
	/// (<see cref="Write"/>). False when that body's bones can't be posed.
	/// </summary>
	public bool OpenOn( SkinnedModelRenderer body, PicassoPosePlayer player, PicassoPoseFile start )
	{
		var driven = PicassoPoseSystem.Driven( body );
		if ( driven is null || !driven.IsValid() || driven.Model is null || player is null ) return false;
		var rig = _poses.RigOf( driven.Model );
		if ( rig is null || !rig.TakesPoses ) return false;
		Begin( driven, player, false, start );
		return true;
	}

	/// <summary>Whether a dot is under the mouse now (a press there is the editor's, not the camera's).</summary>
	public bool Hovering => _editing is not null && _hoveredJoint != -1;

	/// <summary>Whether it edits your own character (else a stand-in).</summary>
	public bool OnYou => _editing is not null && _mine;

	void Begin( SkinnedModelRenderer body, PicassoPosePlayer player, bool mine, PicassoPoseFile start )
	{
		_body = body;
		_player = player;
		_mine = mine;
		_rig = _poses.RigOf( _body.Model );
		_editing = new PicassoPoseEditing( _rig.Skeleton, _rig.BoneForRole );
		_jointBones.Clear();
		foreach ( var joint in Joints )
		{
			var mapped = _rig.BoneForRole.Invoke( joint );
			var at = mapped == "" ? -1 : _rig.Skeleton.IndexOf( mapped );
			if ( at < 0 || _jointBones.Contains( at ) || IsEnd( at ) ) continue;
			_jointBones.Add( at );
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
		// Hold it on the body: the editor's turns go straight in from here on
		var held = new PicassoPoseFile();
		held.Model = _body.Model.ResourcePath ?? "";
		Write( held );
		if ( _mine ) _poses.UsePose( held );
		else _player.HoldPose( _body, _rig, held );
		Show();
	}

	/// <summary>Stops editing: the gizmo goes; the pose stays held as it is until you leave or change it.</summary>
	public void Close()
	{
		_dragJoint = -1;
		_dragEnd = -1;
		_editing = null;
		_body = null;
		_player = null;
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
		_player.Face( _face );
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
		if ( _body is null || !_body.IsValid() || (_mine && _body != PicassoPoseSystem.Driven( _poses.Body )) || _player is null || camera is null || !camera.IsValid() )
		{
			// Your body changed under the editor (a model switch): it can't go on
			Close();
			return;
		}
		var mouse = Mouse.Position;
		if ( _dragJoint >= 0 ) DragJoint( camera, mouse );
		else if ( _dragEnd >= 0 ) DragEnd( camera, mouse );
		else _hoveredJoint = JointAt( camera, mouse );
		Draw( camera );
	}

	/// <summary>A mouse button went down over the world.</summary>
	public void Pressed( string button )
	{
		if ( _editing is null ) return;
		// Another button during a drag gives it up
		if ( _dragJoint >= 0 || _dragEnd >= 0 )
		{
			if ( button != "left" ) CancelDrag();
			return;
		}
		if ( button != "left" ) return;
		if ( _hoveredJoint <= -2 && _editing.HasIk )
		{
			_dragEnd = -2 - _hoveredJoint;
			_dragFrom = _editing.Positions[_editing.EndBone( _dragEnd )];
			_before = Snapshot();
			_pressedAt = Mouse.Position;
			return;
		}
		if ( _hoveredJoint >= 0 && !LookMode )
		{
			_dragJoint = _hoveredJoint;
			_dragPivot = PivotOf( _dragJoint );
			_dotFrom = DotAt( _dragJoint );
			_before = Snapshot();
			_pressedAt = Mouse.Position;
			Picked = _dragJoint == HeadTip ? _editing.Head : _dragJoint;
			Version++;
			return;
		}
		_picking = true;
		_pressedAt = Mouse.Position;
	}

	/// <summary>A mouse button came up.</summary>
	public void Released( string button )
	{
		if ( _editing is null || button != "left" ) return;
		if ( _dragJoint >= 0 )
		{
			var joint = _dragJoint;
			_dragJoint = -1;
			Status = "";
			// A click without a drag changes nothing
			if ( (Mouse.Position - _pressedAt).Length <= ClickPixels )
			{
				Restore( _before );
				return;
			}
			Record( "Bend " + DotName( joint ), _before );
			return;
		}
		if ( _dragEnd >= 0 )
		{
			var end = _dragEnd;
			_dragEnd = -1;
			Status = "";
			// A click on a hand or foot without a drag pins or unpins it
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
		Picked = -1;
		Version++;
	}

	/// <summary>A key over the menu; true when used (Ctrl+Z / Ctrl+Y, M mirrors, Escape gives up a drag or the pick).</summary>
	public bool Key( PicassoKey key )
	{
		if ( _editing is null ) return false;
		var name = key.Button;
		if ( key.Ctrl && name == "z" ) return Undo() || true;
		if ( key.Ctrl && name == "y" ) return Redo() || true;
		if ( name == "escape" && (_dragJoint >= 0 || _dragEnd >= 0) )
		{
			CancelDrag();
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
		_player.HoldTurns( _editing.Turns, _editing.Given, _editing.Root );
		_player.Face( _face );
		Version++;
	}

	// The pose shown now (a pose, an emote's frame, or standing) as the editor's start
	void CaptureShown()
	{
		var count = _rig.Skeleton.Count;
		var positions = new Vector3[count];
		var rotations = new Rotation[count];
		if ( _player.Active ) _player.Capture( positions, rotations );
		else if ( _body.SceneModel is not null )
		{
			// Nothing plays on it (standing in its own idle): its bones as they are drawn now
			var world = _body.WorldTransform;
			for ( int i = 0; i < count && i < _body.Model.BoneCount; i++ )
			{
				var bone = world.ToLocal( _body.SceneModel.GetBoneWorldTransform( i ) );
				positions[i] = bone.Position;
				rotations[i] = bone.Rotation;
			}
		}
		else return;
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

	// A drag given up: the pose as it was before it
	void CancelDrag()
	{
		_dragJoint = -1;
		_dragEnd = -1;
		Status = "";
		Restore( _before );
	}

	// Whether bone is a hand's or foot's IK end (it has its own dot)
	bool IsEnd( int bone )
	{
		if ( !_editing.HasIk ) return false;
		for ( int end = 0; end < PicassoPoseEditing.EndCount; end++ )
			if ( _editing.EndBone( end ) == bone ) return true;
		return false;
	}

	// Where a joint's dot is (model space): the bone's joint, or over the head along the neck for HeadTip
	Vector3 DotAt( int dot )
	{
		if ( dot != HeadTip ) return _editing.Positions[dot];
		var head = _editing.Head;
		var neck = _editing.Skeleton.Parents[head];
		var up = neck >= 0 ? (_editing.Positions[head] - _editing.Positions[neck]).Normal : Vector3.Up;
		return _editing.Positions[head] + up * HeadTipReach;
	}

	// The bone a dot's drag turns: the bone above its joint (the head itself for HeadTip); -1 for the root, moved
	int PivotOf( int dot )
	{
		if ( dot == HeadTip ) return _editing.Head;
		return dot == _editing.RootBone ? -1 : _editing.Skeleton.Parents[dot];
	}

	string DotName( int dot ) => dot == HeadTip ? "head" : BoneName( dot );

	// A joint's dot follows the mouse in the plane facing the camera through where it started: the bone above it turns
	// about its own joint towards the mouse, the pelvis moves the body
	void DragJoint( CameraComponent camera, Vector2 mouse )
	{
		var world = _body.WorldTransform;
		var from = world.PointToWorld( _dotFrom );
		var ray = camera.ScreenPixelToRay( mouse );
		var normal = camera.WorldRotation.Forward;
		var denominator = Vector3.Dot( ray.Forward, normal );
		if ( MathF.Abs( denominator ) < 0.0001f ) return;
		var distance = Vector3.Dot( from - ray.Position, normal ) / denominator;
		if ( distance <= 0f ) return;
		var target = world.PointToLocal( ray.Position + ray.Forward * distance );
		var cut = _before.IndexOf( '\n' );
		_editing.Restore( _before.Substring( 0, cut ) );
		if ( _dragPivot < 0 ) _editing.MoveRoot( target - _dotFrom );
		else
		{
			var pivot = _editing.Positions[_dragPivot];
			var was = _dotFrom - pivot;
			var now = target - pivot;
			var axis = Vector3.Cross( was, now );
			if ( was.Length > 0.01f && now.Length > 0.01f && axis.Length > 0.0001f )
			{
				var degrees = MathF.Acos( Math.Clamp( Vector3.Dot( was.Normal, now.Normal ), -1f, 1f ) ) * 180f / MathF.PI;
				_editing.TurnBone( _dragPivot, Rotation.FromAxis( axis.Normal, degrees ) );
			}
		}
		_player.HoldTurns( _editing.Turns, _editing.Given, _editing.Root );
		Status = (_dragPivot < 0 ? "Move the body" : "Bend " + DotName( _dragJoint )) + ": let go to keep it, Escape to give up";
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
		_player.HoldTurns( _editing.Turns, _editing.Given, _editing.Root );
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

	// The dot nearest the mouse within reach: a bone index (or HeadTip), -2 - end for a hand or foot, -1 for none
	int JointAt( CameraComponent camera, Vector2 mouse )
	{
		var world = _body.WorldTransform;
		var best = -1;
		var bestPixels = JointPixels;
		if ( _editing.HasIk )
			for ( int end = 0; end < PicassoPoseEditing.EndCount; end++ )
			{
				var bone = _editing.EndBone( end );
				if ( bone < 0 ) continue;
				var pixels = Pixels( camera, world.PointToWorld( _editing.Positions[bone] ), mouse ) - 4f;
				if ( pixels < bestPixels )
				{
					bestPixels = pixels;
					best = -2 - end;
				}
			}
		foreach ( var bone in _jointBones )
		{
			var pixels = Pixels( camera, world.PointToWorld( _editing.Positions[bone] ), mouse );
			if ( pixels < bestPixels )
			{
				bestPixels = pixels;
				best = bone;
			}
		}
		if ( _editing.Head >= 0 )
		{
			var pixels = Pixels( camera, world.PointToWorld( DotAt( HeadTip ) ), mouse );
			if ( pixels < bestPixels ) best = HeadTip;
		}
		return best;
	}

	// How far a point is from the mouse on screen (pixels); far away when it is behind the camera
	static float Pixels( CameraComponent camera, Vector3 at, Vector2 mouse )
	{
		if ( Vector3.Dot( camera.WorldRotation.Forward, at - camera.WorldPosition ) <= 0f ) return 100000f;
		return (camera.PointToScreenPixels( at ) - mouse).Length;
	}

	void Draw( CameraComponent camera )
	{
		var world = _body.WorldTransform;
		_lines.Begin();
		var facing = camera.WorldRotation.Forward;
		// The bone the hovered or dragged dot turns: a faint line from its joint to the dot
		var shown = _dragJoint >= 0 ? _dragJoint : _hoveredJoint;
		if ( shown >= 0 )
		{
			var pivot = PivotOf( shown );
			if ( pivot >= 0 )
			{
				var a = world.PointToWorld( _editing.Positions[pivot] );
				var b = world.PointToWorld( DotAt( shown ) );
				_lines.Line( a, b, new Color( 1f, 1f, 1f, 0.5f ), (b - camera.WorldPosition).Length * 0.0015f );
			}
		}
		foreach ( var bone in _jointBones )
		{
			var colour = bone == _dragJoint || bone == Picked ? _gold : bone == _hoveredJoint ? new Color( 1f, 1f, 1f ) : _dot;
			Dot( camera, world.PointToWorld( _editing.Positions[bone] ), facing, 0.006f, colour );
		}
		if ( _editing.Head >= 0 )
		{
			var colour = _dragJoint == HeadTip ? _gold : _hoveredJoint == HeadTip ? new Color( 1f, 1f, 1f ) : _dot;
			Dot( camera, world.PointToWorld( DotAt( HeadTip ) ), facing, 0.006f, colour );
		}
		if ( _editing.HasIk )
			for ( int end = 0; end < PicassoPoseEditing.EndCount; end++ )
			{
				var bone = _editing.EndBone( end );
				if ( bone < 0 ) continue;
				var colour = _editing.IsPinned( end ) ? _gold : _hoveredJoint == -2 - end || _dragEnd == end ? new Color( 1f, 1f, 1f ) : _blue;
				Dot( camera, world.PointToWorld( _editing.Positions[bone] ), facing, 0.009f, colour );
			}
		_lines.End();
	}

	// A filled dot facing the camera, its size a share of its distance (so it looks the same at any zoom), on a dark
	// edge so it shows over light clothing
	void Dot( CameraComponent camera, Vector3 at, Vector3 facing, float share, Color colour )
	{
		var size = (at - camera.WorldPosition).Length * share;
		_lines.Ring( at, facing, size * 1.1f, _edge, size * 0.35f, 16 );
		_lines.Ring( at, facing, size * 0.5f, colour, size, 16 );
	}

	string BoneName( int bone ) => bone < 0 ? "" : PicassoPoseNames.Joint( _rig.RoleOf.Invoke( _editing.Skeleton.Names[bone] ), _editing.Skeleton.Names[bone] );

	static string EndName( int end ) => end == 0 ? "left hand" : end == 1 ? "right hand" : end == 2 ? "left foot" : "right foot";
}
