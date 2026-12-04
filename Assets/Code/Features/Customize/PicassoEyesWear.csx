/// <summary>
/// Puts a look's eyes (<see cref="PicassoEyes"/>) on one body, owned by its <see cref="PicassoLookWearer"/>:
/// - the eyes become a <see cref="PicassoEyeFrame"/> each frame: the look's eyes, its own animation's blend into a
///   built-in design (<see cref="PicassoEyes.Anim"/>), then what an animation drives this frame (<see cref="Drive"/>);
/// - the frame goes to the body's attributes (<see cref="PicassoEyeWriter"/>) when it changes, every frame while
///   something moves it on the CPU (a blend, a drive, a hue cycle), after a rewrite and once a second besides (the
///   game's Dresser writes eye_color again when it dresses). Spin and pulse run in the shader;
/// - the iris colour and sizes are the stock eye shader's own attributes; everything else needs Picasso's eye shader:
///   the body's "eyes" material slot wears Picasso's copy of the shown head's eye material (see
///   <see cref="PicassoEyeMaterials"/>);
/// - "Eyes only" (<see cref="PicassoEyesView"/>): the body's skin, face and eye shadow slots wear a clear material, so
///   of the body only its eyes draw. On the human model the eye materials answer to "skin" too, so the eyes' own
///   override is put again after the clears, last, and wins (QA 2026-12-03).
/// What the avatar had (its eye colour and sizes) is kept and put back when the look lets the eyes go.
/// </summary>
public sealed class PicassoEyesWear
{
	const string EyesTarget = "eyes";
	const string SkinTarget = "skin";
	const string FaceTarget = "face";
	const string ShadowTarget = "eyeao";
	const float RewriteSeconds = 1f;
	const float ClearSeconds = 0.25f;
	// A drive not renewed for this long lets go (an animation drives every frame and releases when it stops)
	const float DriveSeconds = 1f;

	/// <summary>
	/// The radius round each eye bone (inches, the model's own space) inside which the eye material keeps what it draws
	/// while the skin wears it too (Eyes only, eye stills): the eyeball and its cornea, not the lids round it.
	/// </summary>
	public const float KeepRadius = 0.62f;

	SkinnedModelRenderer _body;
	Model _model;
	// The avatar's own values, read before the first change; a value the avatar never set is the shader's neutral
	bool _captured;
	Vector4 _avatarColour;
	float _avatarSize = 1f;
	float _avatarPupil = 1f;
	// The frame shown now, and the one last written
	PicassoEyeFrame _frame = new PicassoEyeFrame();
	PicassoEyeFrame _written = new PicassoEyeFrame();
	bool _wrote;
	float _writtenAt = -100f;
	// The look's own animation: the target it plays and when it started
	string _animTarget = "";
	float _animStart;
	// Picasso's eye material on the "eyes" slot, or null; the slot's own material (for Eyes only)
	Material _eyeMaterial;
	Material _source;
	// Eyes only: the clear material on the skin, face and eye shadow slots, and when it was last put there
	bool _cleared;
	float _clearedAt = -100f;
	Material _clear;
	// An animation's drive for this body, and when it was last renewed
	PicassoEyeDrive _drive;
	float _driveAt = -100f;

	/// <summary>Lays <paramref name="drive"/> over the eyes from now (renew it every frame; null lets go).</summary>
	public void Drive( PicassoEyeDrive drive )
	{
		_drive = drive;
		_driveAt = drive is null ? -100f : RealTime.Now;
	}

	/// <summary>
	/// Puts <paramref name="eyes"/> on <paramref name="body"/> for this frame (null: the avatar's own).
	/// <paramref name="headChoice"/> is the shown head's choice name ("" for none); <paramref name="eyesOnly"/> draws the
	/// eyes alone. Returns true when Eyes only just ended, so the wearer puts its face and piece paints back.
	/// </summary>
	public bool Wear( SkinnedModelRenderer body, PicassoEyes eyes, string headChoice, bool eyesOnly, bool rewritten, PicassoEyeMaterials materials )
	{
		var ended = false;
		if ( body != _body || body.Model != _model )
		{
			ended = Release( materials );
			_body = body;
			_model = body.Model;
		}
		if ( !materials.HasEyes( body.Model ) ) return ended;

		var now = RealTime.Now;
		var driven = _drive is not null && now - _driveAt < DriveSeconds;
		var set = (eyes is not null && eyes.IsSet()) || driven;
		if ( set && !_captured ) Capture( body );

		// The look's eyes, its own animation, then the drive
		_frame.Load( eyes );
		var moving = driven;
		if ( eyes is not null && eyes.Animated() )
		{
			if ( eyes.Anim.Target != _animTarget )
			{
				_animTarget = eyes.Anim.Target;
				_animStart = now;
			}
			var target = materials.DesignFrame( eyes.Anim.Target );
			if ( target is not null )
			{
				_frame.Mix( target, eyes.Anim.AmountAt( now - _animStart ) );
				moving = true;
			}
		}
		if ( driven )
		{
			for ( int i = 0; i < _drive.Designs.Count && i < _drive.DesignAmounts.Length; i++ )
			{
				var design = materials.DesignFrame( _drive.Designs[i] );
				if ( design is not null ) _frame.Mix( design, _drive.DesignAmounts[i] );
			}
			_drive.ApplyFields( _frame );
		}

		// Picasso's shader on the eyes slot, while the look needs what only it has
		_source = materials.SourceOf( body.Model, body.MaterialGroup ?? "", headChoice );
		var wanted = set && (driven || eyes.NeedsShader()) ? materials.For( _source ) : null;
		if ( wanted != _eyeMaterial )
		{
			_eyeMaterial = wanted;
			body.SetMaterialOverride( wanted, EyesTarget );
		}

		if ( set || _wrote ) Write( body, set, rewritten, moving || _frame.Cycles(), materials, now );

		if ( eyesOnly ) Clear( body, materials );
		else if ( _cleared )
		{
			Unclear( body );
			ended = true;
		}
		return ended;
	}

	// The avatar's eye colour, as the game's Dresser left it
	void Capture( SkinnedModelRenderer body )
	{
		_captured = true;
		_avatarColour = body.Attributes.GetVector4( "eye_color", Vector4.Zero );
		_avatarSize = body.Attributes.GetFloat( "eye_size", 1f );
		_avatarPupil = body.Attributes.GetFloat( "eye_pupil_size", 1f );
	}

	void Write( SkinnedModelRenderer body, bool set, bool rewritten, bool moving, PicassoEyeMaterials materials, float now )
	{
		var due = rewritten || moving || now - _writtenAt > RewriteSeconds;
		if ( !due && _wrote == set && _written.Same( _frame ) ) return;
		materials.Writer.Write( body.Attributes, _frame, _avatarColour, _avatarSize, _avatarPupil, set, now );
		_written.CopyFrom( _frame );
		_writtenAt = now;
		// Back at the avatar's own: nothing more to write until the look sets the eyes again
		_wrote = set;
	}

	// Eyes only: the body's skin and face wear Picasso's eye material too, which keeps only what lies inside each eyeball
	// (eye_keep_l/_r round the eye bones): a cleared skin also hid the eyes, which answer to "skin" on the human model
	// (r13 probe 23). The eye shadow wears the clear material. Put again now and then (a face paint made meanwhile takes
	// the face slot). A model without eye bones, or without Picasso's shader, gets the clear material as before.
	void Clear( SkinnedModelRenderer body, PicassoEyeMaterials materials )
	{
		if ( _cleared && RealTime.Now - _clearedAt < ClearSeconds ) return;
		if ( _clear is null ) _clear = ClearFor( body.Model );
		var left = PicassoEyesFollow.EyeCentreOf( body.Model, 0 );
		var right = PicassoEyesFollow.EyeCentreOf( body.Model, 1 );
		var keep = left == Vector3.Zero && right == Vector3.Zero ? null : _eyeMaterial ?? materials.For( _source );
		body.SetMaterialOverride( keep ?? _clear, SkinTarget );
		body.SetMaterialOverride( keep ?? _clear, FaceTarget );
		body.SetMaterialOverride( _clear, ShadowTarget );
		body.SetMaterialOverride( null, EyesTarget );
		body.SetMaterialOverride( keep ?? _eyeMaterial ?? _source, EyesTarget );
		body.Attributes.Set( "eye_keep_l", keep is null || left == Vector3.Zero ? Vector4.Zero : new Vector4( left.x, left.y, left.z, KeepRadius ) );
		body.Attributes.Set( "eye_keep_r", keep is null || right == Vector3.Zero ? Vector4.Zero : new Vector4( right.x, right.y, right.z, KeepRadius ) );
		_cleared = true;
		_clearedAt = RealTime.Now;
	}

	// The citizen's eye shadow: a translucent complex material drawn in front of the eyes without hiding them
	const string EyeShadowMaterial = "models/citizen/skin/citizen_eyeao.vmat";

	/// <summary>
	/// See-through for cleared slots: an eye shadow material at no opacity (the model's own, else the citizen's), so it
	/// keeps that material's translucent pass, which never hides the eyes behind it.
	/// </summary>
	public static Material ClearFor( Model model )
	{
		Material shadow = null;
		foreach ( var material in model.Materials )
			if ( shadow is null && material is not null && (material.Name ?? "").ToLowerInvariant().Contains( "eyeao" ) ) shadow = material;
		if ( shadow is null ) shadow = Material.Load( EyeShadowMaterial );
		var copy = shadow is null ? null : shadow.CreateCopy();
		if ( copy is null ) return PicassoPaintLayer.Translucent( Texture.Transparent );
		copy.Set( "g_flOpacityScale", 0f );
		return copy;
	}

	void Unclear( SkinnedModelRenderer body )
	{
		_cleared = false;
		if ( body is null || !body.IsValid() ) return;
		body.SetMaterialOverride( null, SkinTarget );
		body.SetMaterialOverride( null, FaceTarget );
		body.SetMaterialOverride( null, ShadowTarget );
		body.Attributes.Set( "eye_keep_l", Vector4.Zero );
		body.Attributes.Set( "eye_keep_r", Vector4.Zero );
		// The eyes' slot as the look has it (the head's own when the look needs no Picasso material)
		body.SetMaterialOverride( null, EyesTarget );
		if ( _eyeMaterial is not null ) body.SetMaterialOverride( _eyeMaterial, EyesTarget );
	}

	/// <summary>
	/// Hands the body's eyes back to the avatar: its own colour and sizes, its own eye material, everything drawn. Returns
	/// true when Eyes only was on (the wearer puts its paints back).
	/// </summary>
	public bool Release( PicassoEyeMaterials materials )
	{
		var body = _body;
		var ended = _cleared;
		if ( body is not null && body.IsValid() && body.Model == _model )
		{
			if ( _cleared ) Unclear( body );
			if ( _eyeMaterial is not null ) body.SetMaterialOverride( null, EyesTarget );
			if ( (_wrote || _captured) && materials is not null )
			{
				_frame.Load( null );
				materials.Writer.Write( body.Attributes, _frame, _avatarColour, _avatarSize, _avatarPupil, false, RealTime.Now );
			}
		}
		_cleared = false;
		// Made from the model's own eye shadow: made again for the next model
		_clear = null;
		_eyeMaterial = null;
		_source = null;
		_captured = false;
		_wrote = false;
		_animTarget = "";
		_body = null;
		_model = null;
		return ended;
	}
}
