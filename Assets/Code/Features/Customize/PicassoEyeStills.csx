/// <summary>
/// Close-up stills of one eyeball wearing an eye design (preset tiles, Workshop eye tiles): the citizen human's left
/// eyeball alone (the head wears the eye material, which keeps only what lies inside the eyeball, eye_keep_l; the right
/// eye not drawn, eye_hide_r), seen straight on and framed round the left eye's bone, through a
/// <see cref="PicassoStillCache"/> kept on disk. A key gets the same picture; its eyes' JSON fingerprint is part of the
/// key on disk, so a changed design is drawn again. One per <see cref="PicassoLookSystem"/>, stepped every frame.
/// </summary>
public sealed class PicassoEyeStills
{
	const string Model = "models/citizen_human/human.vmdl";
	const string Tag = "picasso-eye-still";
	const string Folder = "picasso/eye-stills";
	const int Size = 160;
	// Frames a still is dressed before it is taken (the attributes and overrides settle)
	const int DressFrames = 3;
	// The radius framed round the eye bone, in inches (the citizen human's eyeball is about one inch across)
	const float EyeRadius = 0.62f;

	PicassoStillCache _cache;
	PicassoEyeMaterials _materials;
	PicassoEyeFrame _frame = new PicassoEyeFrame();
	PicassoBodyChoices _choices = new PicassoBodyChoices();
	// Per asked key: the key on disk (with the design's fingerprint) and its eyes
	Dictionary<string, string> _diskKeys = new Dictionary<string, string>();
	Dictionary<string, PicassoEyes> _eyes = new Dictionary<string, PicassoEyes>();
	int _dressed;
	string _dressing = "";
	Material _clear;

	public PicassoEyeStills( PicassoEyeMaterials materials )
	{
		_materials = materials;
	}

	/// <summary>The still of <paramref name="eyes"/> under <paramref name="key"/>, or null while it waits its turn.</summary>
	public Texture Still( string key, PicassoEyes eyes )
	{
		if ( string.IsNullOrEmpty( key ) || eyes is null ) return null;
		if ( _cache is null ) Make();
		if ( !_diskKeys.ContainsKey( key ) )
		{
			var print = Json.Serialize( eyes ).Md5();
			_diskKeys[key] = Clean( key ) + "-" + print.Substring( 0, Math.Min( 10, print.Length ) );
			var kept = new PicassoEyes();
			kept.CopyFrom( eyes );
			_eyes[_diskKeys[key]] = kept;
		}
		var disk = _diskKeys[key];
		return _cache.Still( disk, Model, disk );
	}

	/// <summary>Before a list of stills is built (with <see cref="Sweep"/> after it): unused pictures go.</summary>
	public void Hold()
	{
		if ( _cache is not null ) _cache.Hold();
	}

	public void Sweep()
	{
		if ( _cache is not null ) _cache.Sweep();
	}

	/// <summary>Every frame: the still being made goes one step on.</summary>
	public void Step()
	{
		if ( _cache is not null ) _cache.Step();
	}

	public void Destroy()
	{
		if ( _cache is not null ) _cache.Destroy();
		_cache = null;
	}

	void Make()
	{
		_cache = new PicassoStillCache( Tag, Folder, Size );
		_cache.Spot = new Vector3( -8000f, 9000f, -30000f );
		// Straight at the face (the model looks along +x)
		_cache.View = new Angles( 0f, 180f, 0f );
		System.Func<SkinnedModelRenderer, bool> dress = stand => Dress( stand );
		_cache.Dress = dress;
		System.Action<SkinnedModelRenderer> undress = stand => Undress( stand );
		_cache.Undress = undress;
		System.Func<SkinnedModelRenderer, Vector4> focus = stand => FocusOn( stand );
		_cache.Focus = focus;
	}

	// The drawn (left, +y in the model) eye's bone at its bind pose, in the world, and the radius round it
	static Vector4 FocusOn( SkinnedModelRenderer stand )
	{
		if ( stand is null || stand.Model is null ) return Vector4.Zero;
		var local = PicassoEyesFollow.EyeCentreOf( stand.Model, 0 );
		if ( local == Vector3.Zero ) return Vector4.Zero;
		var world = stand.WorldTransform.PointToWorld( local );
		return new Vector4( world.x, world.y, world.z, EyeRadius );
	}

	// A file name's worth of a key
	static string Clean( string key )
	{
		var text = new System.Text.StringBuilder();
		foreach ( var c in key.ToLowerInvariant() )
			text.Append( (c >= 'a' && c <= 'z') || (c >= '0' && c <= '9') ? c : '-' );
		return text.Length > 40 ? text.ToString().Substring( 0, 40 ) : text.ToString();
	}

	bool Dress( SkinnedModelRenderer stand )
	{
		var data = _cache.DressData;
		if ( data != _dressing )
		{
			_dressing = data;
			_dressed = 0;
		}
		if ( stand is null || stand.Model is null || !_eyes.ContainsKey( data ) ) return true;

		// Only the head (it carries the eyes): every other body group on its choice that shows nothing
		var head = "";
		foreach ( var group in stand.Model.BodyParts )
		{
			var index = 0;
			var hidden = -1;
			foreach ( var choice in group.Choices )
			{
				if ( hidden < 0 && !_choices.Shows( choice.Name ) ) hidden = index;
				index++;
			}
			if ( group.Name.ToLowerInvariant() == "head" )
			{
				var shown = 0;
				foreach ( var choice in group.Choices )
				{
					if ( shown == 0 ) head = choice.Name ?? "";
					shown++;
				}
				stand.SetBodyGroup( group.Name, 0 );
			}
			else if ( hidden >= 0 ) stand.SetBodyGroup( group.Name, hidden );
		}

		// Only the left eyeball drawn: the skin and face wear the eye material too (on the human model the eyes answer
		// to "skin", so a cleared skin hid them: r13 probe 23), and the eye shader keeps only what lies inside the eyeball
		// (eye_keep_l); the eye shadow is cleared
		if ( _clear is null ) _clear = PicassoEyesWear.ClearFor( stand.Model );
		var source = _materials.SourceOf( stand.Model, stand.MaterialGroup ?? "", head );
		var eye = _materials.For( source ) ?? source;
		stand.SetMaterialOverride( eye, "skin" );
		stand.SetMaterialOverride( eye, "face" );
		stand.SetMaterialOverride( _clear, "eyeao" );
		stand.SetMaterialOverride( eye, "eyes" );
		var centre = PicassoEyesFollow.EyeCentreOf( stand.Model, 0 );
		stand.Attributes.Set( "eye_keep_l", new Vector4( centre.x, centre.y, centre.z, centre == Vector3.Zero ? 0f : PicassoEyesWear.KeepRadius ) );
		stand.Attributes.Set( "eye_keep_r", Vector4.Zero );

		_frame.Load( _eyes[data] );
		_materials.Writer.Write( stand.Attributes, _frame, Vector4.Zero, 1f, 1f, true, 0f );
		stand.Attributes.Set( "eye_hide_r", new Vector4( 1f, 0f, 0f, 0f ) );
		_dressed++;
		// A traced path's picture is drawn over a few frames: the still waits for it (and is written again once it is)
		if ( !_materials.Paths.Ready( _frame ) ) return false;
		return _dressed >= DressFrames;
	}

	void Undress( SkinnedModelRenderer stand )
	{
		if ( stand is null || !stand.IsValid() ) return;
		stand.ClearMaterialOverrides();
		stand.Attributes.Set( "eye_hide_r", Vector4.Zero );
		stand.Attributes.Set( "eye_keep_l", Vector4.Zero );
		_frame.Load( null );
		_materials.Writer.Write( stand.Attributes, _frame, Vector4.Zero, 1f, 1f, false, 0f );
		_dressing = "";
	}
}
