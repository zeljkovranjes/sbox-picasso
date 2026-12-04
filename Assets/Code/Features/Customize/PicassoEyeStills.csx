/// <summary>
/// Close-up stills of one eyeball wearing an eye design (preset tiles, Workshop eye tiles): the citizen human's left
/// eyeball alone (its head, eye shadow and skin wear <see cref="PicassoEyeMaterials.Hidden"/>, the eyes Picasso's eye
/// material; the rest of the body shows nothing in its body groups and the right eye is out of the frame), seen straight
/// on and framed round the left eye's bone, through a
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
	// Part of every key on disk: a still drawn another way (another round's dressing) is drawn again
	const string Drawing = "r20";

	PicassoStillCache _cache;
	PicassoEyeMaterials _materials;
	PicassoEyeFrame _frame = new PicassoEyeFrame();
	PicassoBodyChoices _choices = new PicassoBodyChoices();
	// Per asked key: the key on disk (with the design's fingerprint) and its eyes
	Dictionary<string, string> _diskKeys = new Dictionary<string, string>();
	Dictionary<string, PicassoEyes> _eyes = new Dictionary<string, PicassoEyes>();
	int _dressed;
	string _dressing = "";

	public PicassoEyeStills( PicassoEyeMaterials materials )
	{
		_materials = materials;
	}

	/// <summary>The still of <paramref name="eyes"/> under <paramref name="key"/>, or null while it waits its turn (or can't be made, see <see cref="Failed"/>).</summary>
	public Texture Still( string key, PicassoEyes eyes )
	{
		if ( string.IsNullOrEmpty( key ) || eyes is null ) return null;
		// Without Picasso's eye shader nothing hides the head: no still at all
		if ( _materials.Hidden is null ) return null;
		if ( _cache is null ) Make();
		if ( !_diskKeys.ContainsKey( key ) )
		{
			var print = (Json.Serialize( eyes ) + Drawing).Md5();
			_diskKeys[key] = Clean( key ) + "-" + print.Substring( 0, Math.Min( 10, print.Length ) );
			var kept = new PicassoEyes();
			kept.CopyFrom( eyes );
			_eyes[_diskKeys[key]] = kept;
		}
		var disk = _diskKeys[key];
		return _cache.Still( disk, Model, disk );
	}

	/// <summary>Whether the still asked for under <paramref name="key"/> couldn't be made (a tile keeps its own art then).</summary>
	public bool Failed( string key )
	{
		if ( string.IsNullOrEmpty( key ) ) return false;
		if ( _materials.Hidden is null ) return true;
		if ( _cache is null || !_diskKeys.ContainsKey( key ) ) return false;
		return _cache.Failed( _diskKeys[key] );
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

	// The drawn (left, +y in the model) eye's bone as the stand is drawn, in the world, and the radius round it
	static Vector4 FocusOn( SkinnedModelRenderer stand )
	{
		if ( stand is null || stand.Model is null ) return Vector4.Zero;
		var eye = PicassoEyesFollow.EyeWorldOf( stand, PicassoEyesFollow.EyeBoneOf( stand.Model, 0 ) );
		if ( eye.w <= 0f ) return Vector4.Zero;
		return new Vector4( eye.x, eye.y, eye.z, EyeRadius * eye.w );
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

		// Only the eyeball drawn: the body ("skin"), the head ("face") and the eye shadow wear the hidden material, the
		// eyes Picasso's eye material, and the right eye isn't drawn. Only the eyes slot answers to "eyes" and none of the
		// others (r19 probe 11: skin=E and face=E left the eyes as they were); a clear (translucent) material on any slot
		// drew nothing at all, eyes included (r19 probe 11, steps 3, 12 to 14), so none is used
		var nothing = _materials.Hidden;
		var source = _materials.SourceOf( stand.Model, stand.MaterialGroup ?? "", head );
		var eye = _materials.For( source ) ?? source;
		stand.SetMaterialOverride( nothing, "skin" );
		stand.SetMaterialOverride( nothing, "face" );
		stand.SetMaterialOverride( nothing, "eyeao" );
		stand.SetMaterialOverride( eye, "eyes" );
		stand.Attributes.Set( "eye_hide_r", new Vector4( 1f, 0f, 0f, 0f ) );

		_frame.Load( _eyes[data] );
		_materials.Writer.Write( stand.Attributes, _frame, Vector4.Zero, 1f, 1f, true, 0f );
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
		_frame.Load( null );
		_materials.Writer.Write( stand.Attributes, _frame, Vector4.Zero, 1f, 1f, false, 0f );
		_dressing = "";
	}
}
