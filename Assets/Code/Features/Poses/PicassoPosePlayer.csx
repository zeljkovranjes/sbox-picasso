/// <summary>
/// Plays emotes and holds poses on one body (yours, another player's, a stand-in): the animation graph steps aside and
/// either the body's own sequence plays (looping, once, or held on a frame), or Picasso drives every bone itself from a
/// recording or a pose (model-space bone overrides, by bone name or through the armature's citizen roles). The face's
/// morphs of a pose too. A sequence leaves the eyes to the graph (the citizen's raw sequences put them inches off the
/// head), so while one plays each eye bone is kept where it sits on the head in the bind pose. <see cref="Release"/>
/// gives the body back to its graph exactly as it was.
/// </summary>
public sealed class PicassoPosePlayer
{
	const int None = 0;
	const int Sequence = 1;
	const int Track = 2;
	const int Still = 3;
	// A partial pose over the animgraph (a held weapon's arms): only its bones and theirs below, on the animated parents
	const int Over = 4;

	SkinnedModelRenderer _body;
	PicassoPoseBody _rig;
	int _mode;
	PicassoEmote _emote;
	PicassoEmoteTrack _track;
	PicassoPoseFile _pose;
	float _time;
	bool _frozen;
	bool _done;
	bool _graphWas = true;
	List<string> _morphs = new List<string>();

	// Bone arrays, sized for the rig
	Rotation[] _turns = new Rotation[0];
	bool[] _given = new bool[0];
	Rotation[] _used = new Rotation[0];
	Vector3[] _positions = new Vector3[0];
	Rotation[] _rotations = new Rotation[0];
	Vector3 _root;
	int _rootBone = -1;
	int[] _trackBones = new int[0];
	// Over: each bone's highest posed ancestor (itself included), -1 for a bone the animgraph keeps
	int[] _overTop = new int[0];
	Rotation[] _trackTurns = new Rotation[0];
	// The eye bones (named "eye", children of the head) and each one's bind place on the head, for sequences
	int _head = -1;
	List<int> _eyes = new List<int>();
	List<Transform> _eyesOnHead = new List<Transform>();
	Model _eyesOf;

	public SkinnedModelRenderer Body => _body;
	public PicassoPoseBody Rig => _rig;
	public bool Active => _mode != None;
	/// <summary>A one-shot emote has played to its end.</summary>
	public bool Done => _done;
	public bool Frozen => _frozen;
	/// <summary>The emote playing or held (null for a custom pose or nothing).</summary>
	public PicassoEmote Emote => _mode == Sequence || _mode == Track ? _emote : null;
	/// <summary>The custom pose held, or null.</summary>
	public PicassoPoseFile Pose => _mode == Still ? _pose : null;

	/// <summary>Seconds the emote lasts (0 for a still pose).</summary>
	public float Seconds
	{
		get
		{
			if ( _mode == Track && _track is not null ) return _track.Seconds;
			if ( _mode == Sequence && _body.IsValid() ) return _body.Sequence.Duration;
			return 0f;
		}
	}

	/// <summary>Where it is, 0 to 1 of its length.</summary>
	public float Frame
	{
		get
		{
			if ( _mode == Sequence && _body.IsValid() ) return _body.Sequence.TimeNormalized;
			var seconds = Seconds;
			return seconds <= 0f ? 0f : Math.Clamp( _time / seconds, 0f, 1f );
		}
	}

	/// <summary>
	/// Plays <paramref name="emote"/> on <paramref name="body"/> (its recording <paramref name="track"/> when it has
	/// one); held at <paramref name="frame"/> (0 to 1) when that is 0 or more, or a pose. False when this body can't:
	/// no such sequence, or a recording its bones don't take.
	/// </summary>
	public bool PlayEmote( SkinnedModelRenderer body, PicassoPoseBody rig, PicassoEmote emote, PicassoEmoteTrack track, float frame )
	{
		if ( !body.IsValid() || emote is null ) return false;
		var held = frame >= 0f || emote.IsPose;
		var at = frame >= 0f ? frame : emote.Frame;
		if ( emote.Track != "" )
		{
			if ( track is null || !track.IsValid || rig is null || !rig.TakesPoses ) return false;
			Take( body, rig );
			_mode = Track;
			_emote = emote;
			_track = track;
			MapTrack();
			_frozen = held;
			_time = held ? at * track.Seconds : 0f;
			StepTrack( 0f );
			return true;
		}

		if ( !Has( body, emote.Sequence ) ) return false;
		Take( body, rig );
		_mode = Sequence;
		_emote = emote;
		_frozen = held;
		_body.Sequence.Name = emote.Sequence;
		_body.Sequence.Looping = emote.Kind == PicassoEmoteKind.Loop || held;
		_body.Sequence.PlaybackRate = held ? 0f : emote.Speed;
		_body.Sequence.TimeNormalized = held ? at : 0f;
		if ( emote.ArmsLevel ) LevelArms();
		FindEyes();
		KeepEyes();
		return true;
	}

	/// <summary>Holds the custom <paramref name="pose"/> (bones, pelvis, face). False when the body's bones don't take it.</summary>
	public bool HoldPose( SkinnedModelRenderer body, PicassoPoseBody rig, PicassoPoseFile pose )
	{
		if ( !body.IsValid() || rig is null || pose is null || !rig.Skeleton.IsValid ) return false;
		Take( body, rig );
		_mode = Still;
		_pose = pose;
		_frozen = true;
		_body.Sequence.Name = "bindPose";
		_body.Sequence.PlaybackRate = 0f;
		rig.Skeleton.Read( pose, rig.BoneForRole, _turns, _given );
		_root = pose.RootMove();
		Apply();
		Face( pose.Face );
		return true;
	}

	/// <summary>
	/// Holds <paramref name="pose"/>'s bones (and everything below them) on <paramref name="body"/> while its animgraph
	/// goes on for the rest: the posed bones ride their animated parents (an aim's arms follow the torso). Re-applied
	/// in <see cref="Update"/>, so call that every frame. False when the body or pose can't be held.
	/// </summary>
	public bool HoldOver( SkinnedModelRenderer body, PicassoPoseBody rig, PicassoPoseFile pose )
	{
		if ( !body.IsValid() || rig is null || pose is null || !rig.Skeleton.IsValid ) return false;
		Take( body, rig );
		body.UseAnimGraph = _graphWas;
		_mode = Over;
		_pose = pose;
		_frozen = false;
		for ( int i = 0; i < _turns.Length; i++ )
		{
			_turns[i] = Rotation.Identity;
			_given[i] = false;
		}
		rig.Skeleton.Read( pose, rig.BoneForRole, _turns, _given );
		_root = Vector3.Zero;
		var parents = rig.Skeleton.Parents;
		_overTop = new int[_turns.Length];
		for ( int i = 0; i < _overTop.Length; i++ )
		{
			_overTop[i] = -1;
			for ( var at = i; at >= 0; at = parents[at] )
				if ( _given[at] ) _overTop[i] = at;
		}
		ApplyOver();
		return true;
	}

	/// <summary>Holds <paramref name="turns"/> where <paramref name="given"/> (the pose editor, live while you drag).</summary>
	public void HoldTurns( Rotation[] turns, bool[] given, Vector3 root )
	{
		if ( _mode != Still || !_body.IsValid() ) return;
		for ( int i = 0; i < _turns.Length && i < turns.Length; i++ )
		{
			_turns[i] = turns[i];
			_given[i] = given[i];
		}
		_root = root;
		Apply();
	}

	/// <summary>Sets the face's morphs (a pose's expression); the ones set before and not in it go back.</summary>
	public void Face( List<PicassoPoseMorph> face )
	{
		if ( !_body.IsValid() ) return;
		var names = _body.Morphs.Names;
		foreach ( var name in _morphs )
		{
			var kept = false;
			if ( face is not null )
				foreach ( var morph in face )
					if ( morph.Name == name ) kept = true;
			if ( !kept ) _body.Morphs.Clear( name );
		}
		_morphs.Clear();
		if ( face is null ) return;
		foreach ( var morph in face )
		{
			if ( !names.Contains( morph.Name ) ) continue;
			_body.Morphs.Set( morph.Name, Math.Clamp( morph.Weight, 0f, 1f ) );
			_morphs.Add( morph.Name );
		}
	}

	/// <summary>Holds it at <paramref name="frame"/> (0 to 1): scrubbing an emote, or picking the frame a pose is taken from.</summary>
	public void SetFrame( float frame )
	{
		frame = Math.Clamp( frame, 0f, 1f );
		_frozen = true;
		if ( _mode == Sequence && _body.IsValid() )
		{
			_body.Sequence.PlaybackRate = 0f;
			_body.Sequence.TimeNormalized = frame;
		}
		else if ( _mode == Track )
		{
			_time = frame * Seconds;
			StepTrack( 0f );
		}
	}

	/// <summary>Stops or restarts time on it (photo mode's freeze).</summary>
	public void SetFrozen( bool frozen )
	{
		if ( _mode == None || frozen == _frozen ) return;
		if ( _mode == Still || _mode == Over ) return;
		_frozen = frozen;
		if ( _mode == Sequence && _body.IsValid() ) _body.Sequence.PlaybackRate = frozen ? 0f : _emote.Speed;
	}

	/// <summary>Moves a recording on and notices a one-shot ending. Call every frame while <see cref="Active"/>.</summary>
	public void Update( float delta )
	{
		if ( _mode == None ) return;
		if ( !_body.IsValid() )
		{
			_mode = None;
			return;
		}
		if ( _mode == Track )
		{
			if ( !_frozen ) StepTrack( delta * _emote.Speed );
			return;
		}
		if ( _mode == Over )
		{
			ApplyOver();
			return;
		}
		if ( _mode == Sequence ) KeepEyes();
		if ( _mode == Sequence && !_frozen && _emote.Kind == PicassoEmoteKind.Once && (_body.Sequence.IsFinished || _body.Sequence.TimeNormalized >= 0.999f) ) _done = true;
	}

	/// <summary>Model-space bones as shown now (the editor starts from them): every bone's position and rotation.</summary>
	public void Capture( Vector3[] positions, Rotation[] rotations )
	{
		if ( !_body.IsValid() || _body.SceneModel is null ) return;
		var world = _body.WorldTransform;
		for ( int i = 0; i < positions.Length && i < _body.Model.BoneCount; i++ )
		{
			var bone = world.ToLocal( _body.SceneModel.GetBoneWorldTransform( i ) );
			positions[i] = bone.Position;
			rotations[i] = bone.Rotation;
		}
	}

	/// <summary>Lets go: the graph, the bones and the face as they were.</summary>
	public void Release()
	{
		if ( _mode == None && _body is null ) return;
		if ( _body.IsValid() )
		{
			if ( _body.SceneModel is not null ) _body.SceneModel.ClearBoneOverrides();
			Face( null );
			_body.Sequence.PlaybackRate = 1f;
			_body.UseAnimGraph = _graphWas;
		}
		_mode = None;
		_body = null;
		_emote = null;
		_track = null;
		_pose = null;
		_done = false;
		_morphs.Clear();
	}

	// Takes the body from its graph (another body first lets the last go)
	void Take( SkinnedModelRenderer body, PicassoPoseBody rig )
	{
		if ( _body is not null && (!_body.IsValid() || _body.GameObject.Id != body.GameObject.Id) ) Release();
		if ( _mode == None ) _graphWas = body.UseAnimGraph;
		if ( body.SceneModel is not null ) body.SceneModel.ClearBoneOverrides();
		_body = body;
		_rig = rig;
		_rootBone = rig is null ? -1 : rig.Skeleton.RootBone( rig.BoneForRole );
		_done = false;
		_time = 0f;
		body.UseAnimGraph = false;
		var count = rig is null ? 0 : rig.Skeleton.Count;
		if ( _turns.Length != count )
		{
			_turns = new Rotation[count];
			_given = new bool[count];
			_used = new Rotation[count];
			_positions = new Vector3[count];
			_rotations = new Rotation[count];
		}
	}

	static bool Has( SkinnedModelRenderer body, string sequence )
	{
		foreach ( var name in body.Sequence.SequenceNames )
			if ( name == sequence ) return true;
		return false;
	}

	// The recording's bones on this body (by name, else by role), -1 for none
	void MapTrack()
	{
		var bones = _track.Bones;
		if ( _trackBones.Length != bones.Count )
		{
			_trackBones = new int[bones.Count];
			_trackTurns = new Rotation[bones.Count];
		}
		var skeleton = _rig.Skeleton;
		for ( int i = 0; i < bones.Count; i++ )
		{
			var mapped = _rig.BoneForRole.Invoke( bones[i] );
			_trackBones[i] = mapped == "" ? -1 : skeleton.IndexOf( mapped );
		}
		_body.Sequence.Name = "bindPose";
		_body.Sequence.PlaybackRate = 0f;
	}

	void StepTrack( float delta )
	{
		_time += delta;
		var loop = _emote.Kind == PicassoEmoteKind.Loop;
		if ( !loop && !_frozen && _time >= _track.Seconds ) _done = true;
		_track.Sample( _time, loop, _trackTurns );
		for ( int i = 0; i < _given.Length; i++ ) _given[i] = false;
		for ( int i = 0; i < _trackBones.Length; i++ )
		{
			var at = _trackBones[i];
			if ( at < 0 || _given[at] ) continue;
			_given[at] = true;
			_turns[at] = _trackTurns[i];
		}
		_root = _track.Root;
		Apply();
	}

	// Every bone's override from the turns (unposed bones ride their parent)
	void Apply()
	{
		var model = _body.SceneModel;
		if ( model is null ) return;
		_rig.Skeleton.Pose( _turns, _given, _root, _rootBone, _positions, _rotations, _used );
		for ( int i = 0; i < _positions.Length; i++ ) model.SetBoneOverride( i, new Transform( _positions[i], _rotations[i] ) );
	}

	// The posed bones on their animated parents: each posed chain as the pose has it, moved and turned so its top's
	// parent sits where the animgraph has that parent now (model-space overrides; the other bones are left alone)
	void ApplyOver()
	{
		var model = _body.SceneModel;
		if ( model is null ) return;
		_rig.Skeleton.Pose( _turns, _given, Vector3.Zero, _rootBone, _positions, _rotations, _used );
		var world = _body.WorldTransform;
		var parents = _rig.Skeleton.Parents;
		for ( int i = 0; i < _overTop.Length && i < _positions.Length; i++ )
		{
			var top = _overTop[i];
			if ( top < 0 ) continue;
			var parent = parents[top];
			var bone = new Transform( _positions[i], _rotations[i] );
			if ( parent >= 0 )
			{
				// From the posed parent's frame to the animated parent's
				var posedParent = new Transform( _positions[parent], _rotations[parent] );
				var animatedParent = world.ToLocal( model.GetBoneWorldTransform( parent ) );
				bone = animatedParent.ToWorld( posedParent.ToLocal( bone ) );
			}
			model.SetBoneOverride( i, bone );
		}
	}

	// The model's eye bones and their bind places on the head (read once per model)
	void FindEyes()
	{
		var model = _body.Model;
		if ( _eyesOf == model ) return;
		_eyesOf = model;
		_head = -1;
		_eyes.Clear();
		_eyesOnHead.Clear();
		if ( model is null ) return;
		foreach ( var bone in model.Bones.AllBones )
		{
			var parent = bone.Parent;
			if ( parent is null || parent.Name.ToLowerInvariant() != "head" || !bone.Name.ToLowerInvariant().Contains( "eye" ) ) continue;
			_head = parent.Index;
			_eyes.Add( bone.Index );
			_eyesOnHead.Add( model.GetBoneTransform( parent.Index ).ToLocal( model.GetBoneTransform( bone.Index ) ) );
		}
	}

	// Each eye bone where it sits on the head as the sequence has the head now (model-space overrides)
	void KeepEyes()
	{
		var model = _body.SceneModel;
		if ( model is null || _head < 0 ) return;
		var world = _body.WorldTransform;
		var head = model.GetBoneWorldTransform( _head );
		for ( int i = 0; i < _eyes.Count; i++ ) model.SetBoneOverride( _eyes[i], world.ToLocal( head.ToWorld( _eyesOnHead[i] ) ) );
	}

	// The T-pose: the upper arms turned from the bind pose's A to level, the rest of each arm following
	void LevelArms()
	{
		var model = _body.Model;
		Level( model, "arm_upper_L", "arm_lower_L" );
		Level( model, "arm_upper_R", "arm_lower_R" );
	}

	void Level( Model model, string upperName, string lowerName )
	{
		var upper = model.Bones.GetBone( upperName );
		var lower = model.Bones.GetBone( lowerName );
		if ( upper is null || lower is null ) return;
		var from = upper.LocalTransform;
		var along = (lower.LocalTransform.Position - from.Position).Normal;
		var level = new Vector3( 0f, along.y >= 0f ? 1f : -1f, 0f );
		var axis = Vector3.Cross( along, level );
		if ( axis.Length < 0.0001f ) return;
		var degrees = MathF.Acos( Math.Clamp( Vector3.Dot( along, level ), -1f, 1f ) ) * 180f / MathF.PI;
		_body.SceneModel.SetBoneOverride( upper.Index, new Transform( from.Position, Rotation.FromAxis( axis.Normal, degrees ) * from.Rotation ) );
	}
}
