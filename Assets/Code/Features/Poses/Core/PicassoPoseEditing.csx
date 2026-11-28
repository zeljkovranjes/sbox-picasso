/// <summary>
/// The pose editor's model: one skeleton's pose being made (each bone's model-space turn from the bind pose, which bones
/// are set, the root's move), changed by turning a joint (its children follow), dragging a hand or foot with the
/// full-body IK (pinned hands and feet stay where they are), aiming the head at a point, mirroring and blending, and
/// read from or written to a <see cref="PicassoPoseFile"/>. Every change goes through <see cref="Snapshot"/> text for
/// undo. Engine-free.
/// </summary>
public sealed class PicassoPoseEditing
{
	/// <summary>The citizen bones the IK moves and pins: hands and feet.</summary>
	public const int EndCount = 4;

	/// <summary>The end at <paramref name="i"/>: hand_L, hand_R, ankle_L, ankle_R.</summary>
	public static string EndAt( int i )
	{
		switch ( i )
		{
			case 0: return "hand_L";
			case 1: return "hand_R";
			case 2: return "ankle_L";
			case 3: return "ankle_R";
		}
		return "";
	}
	/// <summary>How far the head turns to look at something, degrees (the neck takes part of it).</summary>
	public const float MostLook = 75f;
	const float NeckShare = 0.4f;

	PicassoPoseSkeleton _skeleton;
	PicassoIkRig _rig;
	string[] _endBones = new string[4];
	bool[] _pinned = new bool[4];
	Rotation[] _turns;
	bool[] _given;
	Rotation[] _used;
	Vector3[] _positions;
	Rotation[] _rotations;
	Vector3 _root;
	int _rootBone;
	int _head = -1;
	int _neck = -1;

	/// <summary>
	/// Edits poses of <paramref name="skeleton"/>; <paramref name="boneForRole"/> names this skeleton's bone for a citizen
	/// role ("" for none; null for a citizen skeleton).
	/// </summary>
	public PicassoPoseEditing( PicassoPoseSkeleton skeleton, System.Func<string, string> boneForRole )
	{
		_skeleton = skeleton;
		var count = skeleton.Count;
		_turns = new Rotation[count];
		_given = new bool[count];
		_used = new Rotation[count];
		_positions = new Vector3[count];
		_rotations = new Rotation[count];
		for ( int i = 0; i < count; i++ ) _turns[i] = Rotation.Identity;
		_rootBone = skeleton.RootBone( boneForRole );
		_head = Find( "head", boneForRole );
		_neck = Find( "neck_0", boneForRole );
		var effectors = new List<string>();
		for ( int i = 0; i < EndCount; i++ )
		{
			var at = Find( EndAt( i ), boneForRole );
			_endBones[i] = at < 0 ? "" : skeleton.Names[at];
			if ( at >= 0 ) effectors.Add( _endBones[i] );
		}
		// Feet start pinned: dragging a hand bends the body above planted feet
		_pinned[2] = true;
		_pinned[3] = true;
		if ( _rootBone >= 0 && effectors.Count > 0 )
			_rig = new PicassoIkRig( skeleton.Names, skeleton.Parents, skeleton.BindPositions, skeleton.BindRotations, skeleton.Names[_rootBone], effectors );
		Pose();
	}

	public PicassoPoseSkeleton Skeleton => _skeleton;

	/// <summary>Every bone's model-space turn from the bind pose (read only: change it through the methods).</summary>
	public Rotation[] Turns => _turns;
	public bool[] Given => _given;
	public Vector3 Root => _root;
	public int RootBone => _rootBone;

	/// <summary>Every bone's model-space position in the pose (after the last change).</summary>
	public Vector3[] Positions => _positions;
	public Rotation[] Rotations => _rotations;

	/// <summary>Whether hands and feet can be dragged (the skeleton has a root and IK ends).</summary>
	public bool HasIk => _rig is not null && _rig.IsReady;

	/// <summary>This skeleton's bone for IK end <paramref name="end"/> (0 left hand, 1 right hand, 2 left foot, 3 right foot), -1 for none.</summary>
	public int EndBone( int end ) => end < 0 || end >= 4 || _endBones[end] == "" ? -1 : _skeleton.IndexOf( _endBones[end] );

	public int Head => _head;

	public bool IsPinned( int end ) => end >= 0 && end < 4 && _pinned[end];

	public void SetPinned( int end, bool pinned )
	{
		if ( end >= 0 && end < 4 ) _pinned[end] = pinned;
	}

	/// <summary>Back to the bind pose.</summary>
	public void Clear()
	{
		for ( int i = 0; i < _turns.Length; i++ )
		{
			_turns[i] = Rotation.Identity;
			_given[i] = false;
		}
		_root = Vector3.Zero;
		Pose();
	}

	/// <summary>Takes a whole pose (turns and given per bone of this skeleton, and the root move).</summary>
	public void Set( Rotation[] turns, bool[] given, Vector3 root )
	{
		for ( int i = 0; i < _turns.Length && i < turns.Length; i++ )
		{
			_turns[i] = given[i] ? turns[i] : Rotation.Identity;
			_given[i] = given[i];
		}
		_root = root;
		Pose();
	}

	/// <summary>Reads <paramref name="pose"/> (by bone name, else role); the bones it lacks go back to the bind pose.</summary>
	public int Read( PicassoPoseFile pose, System.Func<string, string> boneForRole )
	{
		Clear();
		var found = _skeleton.Read( pose, boneForRole, _turns, _given );
		_root = pose.RootMove();
		Pose();
		return found;
	}

	/// <summary>Writes the pose into <paramref name="pose"/>'s bones and root.</summary>
	public void Write( PicassoPoseFile pose, System.Func<string, string> roleOf )
	{
		pose.Bones.Clear();
		_skeleton.Write( pose, _turns, _given, roleOf );
		pose.SetRootMove( _root );
	}

	/// <summary>Turns bone <paramref name="bone"/> by <paramref name="turn"/> (model space); its children turn with it.</summary>
	public void TurnBone( int bone, Rotation turn )
	{
		if ( bone < 0 || bone >= _turns.Length ) return;
		var now = _used[bone];
		SetTurn( bone, PicassoIkMath.Normalize( turn * now ) );
		// Children set on their own keep their place on this bone
		for ( int i = 0; i < _turns.Length; i++ )
			if ( i != bone && _given[i] && IsBelow( i, bone ) ) _turns[i] = PicassoIkMath.Normalize( turn * _turns[i] );
		Pose();
	}

	/// <summary>Moves the root bone by <paramref name="move"/> (model space, inches).</summary>
	public void MoveRoot( Vector3 move )
	{
		_root += move;
		Pose();
	}

	/// <summary>
	/// Drags IK end <paramref name="end"/> to <paramref name="target"/> (model space): the body bends to reach it,
	/// pinned ends stay where they are, the others follow. Returns false without IK.
	/// </summary>
	public bool Reach( int end, Vector3 target )
	{
		if ( !HasIk || EndBone( end ) < 0 ) return false;
		var effector = 0;
		for ( int i = 0; i < 4; i++ )
		{
			var bone = EndBone( i );
			if ( bone < 0 ) continue;
			var settings = _rig.EffectorSettings( effector );
			var goal = i == end ? target : _positions[bone];
			settings.StrengthAlpha = i == end || _pinned[i] ? 1f : 0f;
			settings.PositionAlpha = settings.StrengthAlpha;
			settings.RotationAlpha = i == end ? 0f : settings.StrengthAlpha;
			_rig.SetGoal( effector, goal, _rotations[bone] );
			effector++;
		}
		_rig.Solve( _positions, _rotations );
		for ( int i = 0; i < _turns.Length; i++ )
		{
			if ( !Moved( i ) ) continue;
			SetTurn( i, _skeleton.TurnOf( i, _rotations[i] ) );
		}
		if ( _rootBone >= 0 ) _root = _positions[_rootBone] - _skeleton.BindPositions[_rootBone];
		Pose();
		return true;
	}

	/// <summary>Aims the head at <paramref name="target"/> (model space), at most <see cref="MostLook"/> degrees from the body's front; the neck takes part.</summary>
	public bool LookAt( Vector3 target )
	{
		if ( _head < 0 ) return false;
		var from = _positions[_head];
		var wanted = PicassoIkMath.SafeNormal( target - from );
		if ( wanted.Length < 0.5f ) return false;
		// The body's front: the chest's facing (the bind pose faces +X)
		var chest = _neck >= 0 && _skeleton.Parents[_neck] >= 0 ? _used[_skeleton.Parents[_neck]] : Rotation.Identity;
		var front = chest * new Vector3( 1f, 0f, 0f );
		var angle = PicassoIkMath.Degrees( PicassoIkMath.Acos( Vector3.Dot( front, wanted ) ) );
		if ( angle > MostLook )
		{
			var axis = PicassoIkMath.SafeNormal( Vector3.Cross( front, wanted ) );
			if ( axis.Length < 0.5f ) return false;
			wanted = PicassoIkMath.AxisAngle( axis, PicassoIkMath.Radians( MostLook ) ) * front;
		}
		// The head's turn from the chest's facing to the wanted one
		var full = PicassoIkMath.BetweenVectors( front, wanted ) * chest;
		if ( _neck >= 0 )
		{
			SetTurn( _neck, PicassoIkMath.Slerp( chest, full, NeckShare ) );
			Pose();
		}
		SetTurn( _head, full );
		Pose();
		return true;
	}

	/// <summary>Left and right swapped and reflected.</summary>
	public void Mirror()
	{
		_skeleton.Mirror( _turns, _given );
		_root = PicassoPoseSkeleton.MirrorMove( _root );
		Pose();
	}

	/// <summary>From this pose (0) to <paramref name="other"/>'s (1) by <paramref name="t"/>.</summary>
	public void Blend( Rotation[] fromTurns, bool[] fromGiven, Vector3 fromRoot, Rotation[] otherTurns, bool[] otherGiven, Vector3 otherRoot, float t )
	{
		PicassoPoseSkeleton.Blend( fromTurns, fromGiven, otherTurns, otherGiven, t, _turns, _given );
		_root = fromRoot + (otherRoot - fromRoot) * t;
		Pose();
	}

	/// <summary>The pose as text, for undo: the root, then each set bone's index and turn.</summary>
	public string Snapshot()
	{
		var text = new System.Text.StringBuilder();
		text.Append( F( _root.x ) ).Append( ' ' ).Append( F( _root.y ) ).Append( ' ' ).Append( F( _root.z ) );
		for ( int i = 0; i < _turns.Length; i++ )
		{
			if ( !_given[i] ) continue;
			var q = _turns[i];
			text.Append( ';' ).Append( F( i ) ).Append( ' ' ).Append( F( q.x ) ).Append( ' ' ).Append( F( q.y ) ).Append( ' ' ).Append( F( q.z ) ).Append( ' ' ).Append( F( q.w ) );
		}
		return text.ToString();
	}

	/// <summary>Takes back a <see cref="Snapshot"/>; false when it doesn't fit this skeleton.</summary>
	public bool Restore( string snapshot )
	{
		if ( string.IsNullOrEmpty( snapshot ) ) return false;
		var parts = snapshot.Split( ';' );
		var root = Numbers( parts[0] );
		if ( root is null || root.Length != 3 ) return false;
		var turns = new Rotation[_turns.Length];
		var given = new bool[_turns.Length];
		for ( int p = 1; p < parts.Length; p++ )
		{
			var values = Numbers( parts[p] );
			if ( values is null || values.Length != 5 ) return false;
			var bone = (int)MathF.Round( values[0] );
			if ( bone < 0 || bone >= turns.Length ) return false;
			turns[bone] = new Rotation( values[1], values[2], values[3], values[4] );
			given[bone] = true;
		}
		Set( turns, given, new Vector3( root[0], root[1], root[2] ) );
		return true;
	}

	// ------------------------------------------------------------------ inside

	void SetTurn( int bone, Rotation turn )
	{
		_turns[bone] = turn;
		_given[bone] = true;
	}

	void Pose()
	{
		_skeleton.Pose( _turns, _given, _root, _rootBone, _positions, _rotations, _used );
	}

	// Whether the IK moved bone i (it is at or below the root): the rig leaves bones above it alone
	bool Moved( int bone ) => _rootBone >= 0 && (bone == _rootBone || IsBelow( bone, _rootBone ));

	bool IsBelow( int bone, int ancestor )
	{
		var at = _skeleton.Parents[bone];
		var steps = 0;
		while ( at >= 0 && steps++ < 512 )
		{
			if ( at == ancestor ) return true;
			at = _skeleton.Parents[at];
		}
		return false;
	}

	int Find( string role, System.Func<string, string> boneForRole )
	{
		var at = _skeleton.IndexOf( role );
		if ( at >= 0 || boneForRole is null ) return at;
		var mapped = boneForRole.Invoke( role );
		return mapped == "" ? -1 : _skeleton.IndexOf( mapped );
	}

	// Numbers in the snapshot are whole ten-thousandths (no culture: Breen has no CultureInfo)
	static string F( float value ) => ((long)MathF.Round( value * 10000f )).ToString();

	static float[] Numbers( string text )
	{
		var words = text.Split( ' ', System.StringSplitOptions.RemoveEmptyEntries );
		var values = new float[words.Length];
		for ( int i = 0; i < words.Length; i++ )
		{
			var word = words[i];
			var negative = word.StartsWith( "-" );
			var start = negative ? 1 : 0;
			if ( word.Length == start || word.Length - start > 12 ) return null;
			long whole = 0;
			for ( int c = start; c < word.Length; c++ )
			{
				if ( word[c] < '0' || word[c] > '9' ) return null;
				whole = whole * 10 + (word[c] - '0');
			}
			values[i] = (negative ? -whole : whole) / 10000f;
		}
		return values;
	}
}
