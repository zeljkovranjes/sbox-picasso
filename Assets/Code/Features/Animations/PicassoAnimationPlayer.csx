/// <summary>
/// Plays a custom animation on one body (yours, another player's, a scene's NPC): the animation graph steps aside
/// and every bone is set from the clip (model-space bone overrides: the 22 humanoid bones by role, lined up with the
/// body's own rest, the rest riding them; the pelvis's move scaled to the body's height). It blends in from the pose
/// the body had over <see cref="BlendSeconds"/>, and a clip that doesn't loop blends back to that pose at its end
/// (<see cref="Done"/> then). Pause, seek (scrubbing holds the frame) and <see cref="Release"/> (the graph back as it
/// was). Its face tracks show on the face drawn (a custom model's own over the citizen it follows;
/// <see cref="PicassoAnimationFaceDriver"/>: morphs by any common naming; on a body without blink morphs, blinks close
/// the eyelid bones), blended the same way; its eye tracks too (<see cref="PicassoAnimationEyeDriver"/>: the eye
/// drawing's fields and designs, the look). <see cref="Jump"/> starts it partway (characters in sync). Nothing is
/// allocated per frame.
/// </summary>
public sealed class PicassoAnimationPlayer
{
	public const float BlendSeconds = 0.25f;

	SkinnedModelRenderer _body;
	PicassoAnimationRig _rig;
	PicassoAnimationClip _clip;
	float _time;
	float _weight;
	bool _leaving;
	bool _paused;
	bool _done;
	bool _graphWas = true;
	Rotation[] _sample = new Rotation[PicassoAnimationBones.Count];
	Rotation[] _turns = new Rotation[0];
	bool[] _given = new bool[0];
	Rotation[] _used = new Rotation[0];
	Vector3[] _positions = new Vector3[0];
	Rotation[] _rotations = new Rotation[0];
	Vector3[] _fromPositions = new Vector3[0];
	Rotation[] _fromRotations = new Rotation[0];
	// The face: each shape's amount this frame, the morphs, and the eyelid bones (upper and lower, left and right; -1
	// where the body has none) with the axis each closes about
	float[] _faces = new float[PicassoAnimationFaces.Count];
	PicassoAnimationFaceDriver _face = new PicassoAnimationFaceDriver();
	PicassoAnimationEyeDriver _eyes = new PicassoAnimationEyeDriver();
	int[] _lids = new int[] { -1, -1, -1, -1 };
	Vector3[] _lidAxes = new Vector3[4];
	// Degrees an eyelid turns closed at 1 (upper down, lower up)
	const float UpperLid = 32f;
	const float LowerLid = -8f;

	/// <summary>Give the graph back on at <see cref="Release"/> whatever it was at the start (players' bodies: emotes may have had it off).</summary>
	public bool GraphOnAfter { get; set; }

	public SkinnedModelRenderer Body => _body;
	public PicassoAnimationClip Clip => _clip;
	public bool Active => _body is not null && _clip is not null;
	/// <summary>A clip that doesn't loop played to its end and blended out.</summary>
	public bool Done => _done;
	public bool Paused => _paused;
	/// <summary>Seconds into the clip (its own time, before speed).</summary>
	public float Time => _clip is null ? 0f : _clip.TimeAt( _time );
	public float Seconds => _clip is null ? 0f : _clip.Seconds;

	/// <summary>Plays <paramref name="code"/> on <paramref name="body"/>: "" when it started, else why not (mistakes in the code, a body without a human skeleton).</summary>
	public string Play( SkinnedModelRenderer body, string code )
	{
		if ( !body.IsValid() ) return "There is no body to play it on";
		var system = body.Scene.GetSystem<PicassoAnimationSystem>();
		var clip = system.ClipOf( code );
		if ( !clip.IsGood ) return PicassoAnimationCode.Why( clip );
		return PlayClip( body, system.RigOf( body.Model ), clip );
	}

	/// <summary>Plays <paramref name="clip"/> on <paramref name="body"/> through <paramref name="rig"/>: "" or why not.</summary>
	public string PlayClip( SkinnedModelRenderer body, PicassoAnimationRig rig, PicassoAnimationClip clip )
	{
		if ( !body.IsValid() || clip is null ) return "There is no body to play it on";
		if ( rig is null || rig.Why != "" ) return rig is null ? "This character has no human skeleton to play it on" : rig.Why;
		var same = _body is not null && _body.IsValid() && _body.GameObject.Id == body.GameObject.Id && _body.Model == body.Model;
		if ( !same ) Release();
		if ( _body is null ) _graphWas = body.UseAnimGraph;
		_body = body;
		_rig = rig;
		_clip = clip;
		_time = 0f;
		_leaving = false;
		_done = false;
		_paused = false;
		Size( rig.Body.Skeleton.Count );
		// Blend in from what shows now (another animation, the graph's pose)
		Capture();
		_weight = 0f;
		body.UseAnimGraph = false;
		body.Sequence.Name = "bindPose";
		body.Sequence.PlaybackRate = 0f;
		LearnFace();
		Apply();
		return "";
	}

	/// <summary>
	/// Moves the clip to <paramref name="seconds"/> after it started and plays on from there (several characters
	/// started together stay in step): a loop goes round, a one-shot past its end blends out (<see cref="Done"/>).
	/// </summary>
	public void Jump( float seconds )
	{
		if ( !Active ) return;
		var into = MathF.Max( 0f, seconds );
		_time = into * _clip.Speed;
		_paused = false;
		_done = false;
		_leaving = !_clip.Loop && _time >= _clip.Seconds;
		if ( _leaving ) _weight = Math.Clamp( 1f - (_time - _clip.Seconds) / _clip.Speed / BlendSeconds, 0f, 1f );
		else if ( into >= BlendSeconds ) _weight = 1f;
		if ( _leaving && _weight <= 0f ) _done = true;
		Apply();
	}

	// The face's morphs and eyelid bones for this body and clip
	void LearnFace()
	{
		// The face drawn: a custom model's own (shown in place of the citizen it follows), else the body's
		var shown = PicassoCharacterWatch.ShownBodyOf( _body );
		_face.Learn( shown is null ? _body : shown, _clip );
		_eyes.Learn( _body, _clip );
		// The look turns eye bones after the frame's animation: the system calls LookEyes then
		if ( _eyes.Looks ) _body.Scene.GetSystem<PicassoAnimationSystem>().WatchEyes( this );
		var skeleton = _rig.Body.Skeleton;
		var any = !_face.MorphBlinks && (_clip.Faces[PicassoAnimationFaces.Blink] is not null || _clip.Faces[PicassoAnimationFaces.BlinkL] is not null || _clip.Faces[PicassoAnimationFaces.BlinkR] is not null);
		for ( int i = 0; i < 4; i++ )
		{
			var name = (i < 2 ? "face_lid_upper_" : "face_lid_lower_") + (i % 2 == 0 ? "L" : "R");
			_lids[i] = any ? skeleton.IndexOf( name ) : -1;
			// The model's left (+Y) in the lid's own axes: it closes about it
			if ( _lids[i] >= 0 ) _lidAxes[i] = skeleton.BindRotations[_lids[i]].Inverse * new Vector3( 0f, 1f, 0f );
		}
	}

	/// <summary>Moves on by <paramref name="delta"/> seconds (at the clip's speed) and sets the bones. Call every frame while <see cref="Active"/>.</summary>
	public void Update( float delta )
	{
		if ( !Active ) return;
		if ( !_body.IsValid() )
		{
			_body = null;
			_clip = null;
			return;
		}
		if ( _done ) return;
		// Something else gave it its graph back (an emote let go): it is ours while we play
		if ( _body.UseAnimGraph ) _body.UseAnimGraph = false;
		if ( !_paused ) _time += delta * _clip.Speed;
		if ( !_clip.Loop && !_leaving && _time >= _clip.Seconds && !_paused ) _leaving = true;
		var blend = BlendSeconds > 0f ? delta / BlendSeconds : 1f;
		_weight = _leaving ? MathF.Max( 0f, _weight - blend ) : MathF.Min( 1f, _weight + blend );
		if ( _leaving && _weight <= 0f ) _done = true;
		Apply();
	}

	/// <summary>Turns the eyes to the clip's look after the frame's animation; false once there is nothing to turn.</summary>
	public bool LookEyes() => Active && _eyes.LookNow();

	/// <summary>Stops time (the frame holds) or lets it run again.</summary>
	public void SetPaused( bool paused ) => _paused = paused;

	/// <summary>Holds at <paramref name="seconds"/> into the clip (scrubbing), paused.</summary>
	public void Seek( float seconds )
	{
		if ( !Active ) return;
		_paused = true;
		_leaving = false;
		_done = false;
		_time = Math.Clamp( seconds, 0f, _clip.Seconds );
		_weight = 1f;
		Apply();
	}

	/// <summary>Swaps the clip in place (the editor as you type): time, pause and blend carry on.</summary>
	public void Swap( PicassoAnimationClip clip )
	{
		if ( !Active || clip is null ) return;
		_clip = clip;
		_done = false;
		_leaving = false;
		if ( !_clip.Loop && _time > _clip.Seconds ) _time = _clip.Seconds;
		LearnFace();
		Apply();
	}

	/// <summary>Blends out to the pose it started from; <see cref="Done"/> once it has.</summary>
	public void Leave()
	{
		if ( Active ) _leaving = true;
	}

	/// <summary>Lets go now: the graph and the bones as they were.</summary>
	public void Release()
	{
		_face.Restore();
		_eyes.Release();
		if ( _body is not null && _body.IsValid() )
		{
			if ( _body.SceneModel is not null ) _body.SceneModel.ClearBoneOverrides();
			_body.Sequence.PlaybackRate = 1f;
			_body.UseAnimGraph = GraphOnAfter || _graphWas;
		}
		_body = null;
		_rig = null;
		_clip = null;
		_done = false;
		_leaving = false;
		_paused = false;
	}

	void Size( int count )
	{
		if ( _turns.Length == count ) return;
		_turns = new Rotation[count];
		_given = new bool[count];
		_used = new Rotation[count];
		_positions = new Vector3[count];
		_rotations = new Rotation[count];
		_fromPositions = new Vector3[count];
		_fromRotations = new Rotation[count];
	}

	// The body's model-space bones as they show now
	void Capture()
	{
		var model = _body.SceneModel;
		var skeleton = _rig.Body.Skeleton;
		var world = _body.WorldTransform;
		for ( int i = 0; i < _fromPositions.Length; i++ )
		{
			if ( model is null )
			{
				_fromPositions[i] = skeleton.BindPositions[i];
				_fromRotations[i] = skeleton.BindRotations[i];
				continue;
			}
			var bone = world.ToLocal( model.GetBoneWorldTransform( i ) );
			_fromPositions[i] = bone.Position;
			_fromRotations[i] = bone.Rotation;
		}
	}

	void Apply()
	{
		var model = _body.SceneModel;
		if ( model is null ) return;
		var skeleton = _rig.Body.Skeleton;
		_clip.Sample( _time, _sample );
		for ( int i = 0; i < _given.Length; i++ ) _given[i] = false;
		for ( int b = 0; b < PicassoAnimationBones.Count; b++ )
		{
			var at = _rig.Bones[b];
			if ( at < 0 || _given[at] ) continue;
			_given[at] = true;
			_turns[at] = _sample[b] * _rig.Align[b];
		}
		skeleton.Pose( _turns, _given, _clip.Root * _rig.HeightScale, _rig.RootBone, _positions, _rotations, _used );
		var w = _weight;
		if ( _clip.FaceCount > 0 )
		{
			_clip.SampleFaces( _time, _faces );
			Lids();
			_face.Apply( _faces, w );
		}
		if ( _clip.Eyes.Count > 0 ) _eyes.Apply( _time, w );
		for ( int i = 0; i < _positions.Length; i++ )
		{
			if ( w >= 1f ) model.SetBoneOverride( i, new Transform( _positions[i], _rotations[i] ) );
			else model.SetBoneOverride( i, new Transform( _fromPositions[i] + (_positions[i] - _fromPositions[i]) * w, PicassoIkMath.Slerp( _fromRotations[i], _rotations[i], w ) ) );
		}
	}

	// The blinks: each eyelid turned closed about the model's left, in the head's frame
	void Lids()
	{
		var left = MathF.Min( 1f, _faces[PicassoAnimationFaces.Blink] + _faces[PicassoAnimationFaces.BlinkL] );
		var right = MathF.Min( 1f, _faces[PicassoAnimationFaces.Blink] + _faces[PicassoAnimationFaces.BlinkR] );
		for ( int i = 0; i < 4; i++ )
		{
			var lid = _lids[i];
			if ( lid < 0 || lid >= _rotations.Length ) continue;
			var amount = i % 2 == 0 ? left : right;
			if ( amount <= 0f ) continue;
			var degrees = (i < 2 ? UpperLid : LowerLid) * amount;
			_rotations[lid] = _rotations[lid] * PicassoIkMath.AxisAngle( _lidAxes[i], PicassoIkMath.Radians( degrees ) );
		}
	}
}
