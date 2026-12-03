/// <summary>
/// Plays an animation's eye tracks (<see cref="PicassoAnimationClip.Eyes"/>) on the eyes drawn (a custom model's own
/// over the citizen it follows):
/// - the eye drawing's fields and blends towards designs (<see cref="PicassoEyeFields"/>) go to Customize each frame
///   (<see cref="PicassoLookSystem.DriveEyes"/>, one reused <see cref="PicassoEyeDrive"/>), and back to the look's own
///   eyes at <see cref="Release"/>. Bodies without citizen eyes take none of it;
/// - the look (left and up, degrees) turns the eye bones of any model (bones under the head named for an eye, MMD's
///   左目 and 右目), after the frame's animation (<see cref="LookNow"/>), and the look morphs of models that have them
///   (ARKit's eyeLook*, VRM's lookLeft...), given back as they were.
/// Nothing is allocated per frame.
/// </summary>
public sealed class PicassoAnimationEyeDriver
{
	SkinnedModelRenderer _shown;
	PicassoAnimationClip _clip;
	PicassoEyeDrive _drive = new PicassoEyeDrive();
	// Eye tracks: which go to the drive's fields (and from where in its values), which are blends, which is the look
	List<int> _fieldTracks = new List<int>();
	List<int> _fieldAt = new List<int>();
	List<int> _blendTracks = new List<int>();
	int _lookTrack = -1;
	bool _driving;
	float[] _look = new float[2];
	float _left;
	float _up;
	float _weight;
	// The shown model's head and eye bones, each eye's look in its own space, the head's look and up in its own
	Model _model;
	int _head = -1;
	List<int> _eyes = new List<int>();
	List<Vector3> _eyeLook = new List<Vector3>();
	Vector3 _headLook;
	Vector3 _headUp;
	// Look morphs: name, which way it looks (0 left, 1 right, 2 up, 3 down), and the weight someone else gave it
	List<string> _morphs = new List<string>();
	List<int> _morphWay = new List<int>();
	List<bool> _morphHad = new List<bool>();
	List<float> _morphOwn = new List<float>();

	/// <summary>Whether the clip it learned has a look track (its player asks the system to call <see cref="LookNow"/>).</summary>
	public bool Looks => _lookTrack >= 0;

	/// <summary>Works out what <paramref name="clip"/>'s eye tracks drive on the body drawn for <paramref name="body"/> (the old ones given back first).</summary>
	public void Learn( SkinnedModelRenderer body, PicassoAnimationClip clip )
	{
		Release();
		_clip = clip;
		_fieldTracks.Clear();
		_fieldAt.Clear();
		_blendTracks.Clear();
		_lookTrack = -1;
		if ( body is null || !body.IsValid() || clip is null || clip.Eyes.Count == 0 ) return;
		var shown = PicassoCharacterWatch.ShownBodyOf( body );
		_shown = shown is null ? body : shown;
		_drive.Clear();
		var values = 0;
		for ( int e = 0; e < clip.Eyes.Count; e++ )
		{
			var track = clip.Eyes[e];
			if ( track.Count == 0 ) continue;
			if ( track.Look ) _lookTrack = e;
			else if ( track.Design != "" )
			{
				_blendTracks.Add( e );
				_drive.Designs.Add( track.Design );
			}
			else
			{
				_fieldTracks.Add( e );
				_fieldAt.Add( values );
				_drive.Fields.Add( track.Eye );
				values += track.Arity;
			}
		}
		_drive.Values = new float[values];
		_drive.DesignAmounts = new float[_drive.Designs.Count];
		LearnMorphs();
	}

	/// <summary>The eye tracks <paramref name="seconds"/> into the clip, shown at <paramref name="weight"/> (the blend in and out).</summary>
	public void Apply( float seconds, float weight )
	{
		if ( _clip is null || _shown is null || !_shown.IsValid() ) return;
		_weight = weight;
		if ( _fieldTracks.Count > 0 || _blendTracks.Count > 0 )
		{
			var look = _shown.Scene.GetSystem<PicassoLookSystem>();
			if ( look is not null && weight > 0f )
			{
				for ( int i = 0; i < _fieldTracks.Count; i++ ) _clip.SampleEye( _fieldTracks[i], seconds, _drive.Values, _fieldAt[i] );
				for ( int i = 0; i < _blendTracks.Count; i++ )
				{
					_clip.SampleEye( _blendTracks[i], seconds, _look, 0 );
					_drive.DesignAmounts[i] = Math.Clamp( _look[0], 0f, 1f ) * weight;
				}
				look.DriveEyes( _shown, _drive );
				_driving = true;
			}
			else if ( _driving && look is not null )
			{
				look.ReleaseEyes( _shown );
				_driving = false;
			}
		}
		if ( _lookTrack < 0 ) return;
		_clip.SampleEye( _lookTrack, seconds, _look, 0 );
		_left = _look[0] * weight;
		_up = _look[1] * weight;
		for ( int m = 0; m < _morphs.Count; m++ )
		{
			var way = _morphWay[m];
			var amount = way == 0 ? _left : way == 1 ? -_left : way == 2 ? _up : -_up;
			var value = _morphOwn[m] + Math.Clamp( amount / PicassoAnimationLimits.MostLook, 0f, 1f );
			_shown.Morphs.Set( _morphs[m], Math.Clamp( value, 0f, 1f ) );
		}
	}

	/// <summary>
	/// Turns the eye bones to the look, after the frame's animation (the system calls it at bone update while this plays).
	/// False when there is nothing left to turn.
	/// </summary>
	public bool LookNow()
	{
		if ( _lookTrack < 0 || _clip is null || _shown is null || !_shown.IsValid() ) return false;
		var model = _shown.Model;
		var scene = _shown.SceneModel;
		if ( model is null || scene is null ) return true;
		if ( model != _model ) Read( model );
		if ( _head < 0 || _eyes.Count == 0 || _weight <= 0f ) return true;
		var head = scene.GetBoneWorldTransform( _head );
		var forward = (head.Rotation * _headLook).Normal;
		var up = (head.Rotation * _headUp).Normal;
		var left = Vector3.Cross( up, forward ).Normal;
		var wanted = PicassoIkMath.AxisAngle( up, PicassoIkMath.Radians( _left ) ) * (PicassoIkMath.AxisAngle( left, PicassoIkMath.Radians( -_up ) ) * forward);
		for ( int i = 0; i < _eyes.Count; i++ )
		{
			var eye = scene.GetBoneWorldTransform( _eyes[i] );
			var now = (eye.Rotation * _eyeLook[i]).Normal;
			var turned = Turn( now, wanted.Normal ) * eye.Rotation;
			scene.SetBoneWorldTransform( _eyes[i], new Transform( eye.Position, turned, eye.Scale ) );
		}
		return true;
	}

	/// <summary>The eyes back as they were: the look's own drawing, the look morphs' own weights.</summary>
	public void Release()
	{
		if ( _driving && _shown is not null && _shown.IsValid() )
		{
			var look = _shown.Scene.GetSystem<PicassoLookSystem>();
			if ( look is not null ) look.ReleaseEyes( _shown );
		}
		_driving = false;
		if ( _shown is not null && _shown.IsValid() )
			for ( int m = 0; m < _morphs.Count; m++ )
			{
				if ( _morphHad[m] ) _shown.Morphs.Set( _morphs[m], _morphOwn[m] );
				else _shown.Morphs.Clear( _morphs[m] );
			}
		_morphs.Clear();
		_morphWay.Clear();
		_morphHad.Clear();
		_morphOwn.Clear();
		_weight = 0f;
		_shown = null;
		_clip = null;
		_lookTrack = -1;
	}

	// The look morphs the shown body has, matched as the face's are (PicassoAnimationFaces.Key)
	void LearnMorphs()
	{
		if ( _lookTrack < 0 ) return;
		foreach ( var name in _shown.Morphs.Names )
		{
			var way = WayOf( PicassoAnimationFaces.Key( name ) );
			if ( way < 0 ) continue;
			_morphs.Add( name );
			_morphWay.Add( way );
			var had = _shown.Morphs.ContainsOverride( name );
			_morphHad.Add( had );
			_morphOwn.Add( had ? _shown.Morphs.Get( name ) : 0f );
		}
	}

	// Which way a look morph looks (0 left, 1 right, 2 up, 3 down; the character's own left), or -1: ARKit's
	// eyeLookOut_L looks left, eyeLookIn_L right, eyeLookOut_R right, eyeLookIn_R left; VRM's lookLeft...
	static int WayOf( string key )
	{
		switch ( key )
		{
			case "eyelookoutl":
			case "eyelookinr":
			case "lookleft":
				return 0;
			case "eyelookinl":
			case "eyelookoutr":
			case "lookright":
				return 1;
			case "eyelookupl":
			case "eyelookupr":
			case "lookup":
				return 2;
			case "eyelookdownl":
			case "eyelookdownr":
			case "lookdown":
				return 3;
		}
		return -1;
	}

	// The head (a bone named head, or ending in head: J_Bip_C_Head, mixamorig:Head; MMD's 頭) and the eyes under it
	// (named for an eye, not a lid, brow or lash; MMD's 左目 and 右目), each eye's look in its own space
	void Read( Model model )
	{
		_model = model;
		_head = -1;
		_eyes.Clear();
		_eyeLook.Clear();
		for ( int b = 0; b < model.BoneCount && _head < 0; b++ )
		{
			var name = model.GetBoneName( b ).ToLowerInvariant();
			if ( name == "head" || name == "頭" || (name.EndsWith( "head" ) && !name.Contains( "fore" )) ) _head = b;
		}
		if ( _head < 0 ) return;
		var bind = model.GetBoneTransform( _head ).Rotation.Inverse;
		_headLook = bind * new Vector3( 1f, 0f, 0f );
		_headUp = bind * new Vector3( 0f, 0f, 1f );
		for ( int b = 0; b < model.BoneCount; b++ )
		{
			if ( !Under( model, b, _head ) ) continue;
			var name = model.GetBoneName( b ).ToLowerInvariant();
			var eye = name == "左目" || name == "右目" || (name.Contains( "eye" ) && !name.Contains( "lid" ) && !name.Contains( "brow" ) && !name.Contains( "lash" ) && !name.Contains( "target" ) && !name.Contains( "end" ));
			if ( !eye ) continue;
			_eyes.Add( b );
			_eyeLook.Add( model.GetBoneTransform( b ).Rotation.Inverse * new Vector3( 1f, 0f, 0f ) );
		}
	}

	// Whether bone b hangs under bone head (within three bones)
	static bool Under( Model model, int b, int head )
	{
		var at = model.GetBoneParent( b );
		for ( int i = 0; i < 3 && at >= 0; i++ )
		{
			if ( at == head ) return true;
			at = model.GetBoneParent( at );
		}
		return false;
	}

	// The shortest turn taking direction a onto b (both unit length)
	static Rotation Turn( Vector3 a, Vector3 b )
	{
		var axis = Vector3.Cross( a, b );
		var dot = Math.Clamp( Vector3.Dot( a, b ), -1f, 1f );
		if ( axis.Length < 0.0001f ) return Rotation.Identity;
		return Rotation.FromAxis( axis.Normal, MathF.Acos( dot ) * 180f / MathF.PI );
	}
}
