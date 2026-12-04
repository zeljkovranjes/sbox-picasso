/// <summary>
/// Puts a look's eyes (<see cref="PicassoEyes"/>) on one body, owned by its <see cref="PicassoLookWearer"/>:
/// - the eyes become a <see cref="PicassoEyeFrame"/> each frame: the look's eyes, its own animation's blend into a
///   built-in design (<see cref="PicassoEyes.Anim"/>), then what an animation drives this frame (<see cref="Drive"/>);
/// - the frame goes to the body's attributes (<see cref="PicassoEyeWriter"/>) when it changes, every frame while
///   something moves it on the CPU (a blend, a drive, a hue cycle), after a rewrite and once a second besides (the
///   game's Dresser writes eye_color again when it dresses). Spin and pulse run in the shader;
/// - the iris colour and sizes are the stock eye shader's own attributes; everything else needs Picasso's eye shader:
///   the body's "eyes" material slot wears Picasso's copy of the shown head's eye material (see
///   <see cref="PicassoEyeMaterials"/>), put on again after a rewrite and once a second besides (the game's Dresser
///   clears every override when it dresses, and a script can't read a slot's override back);
/// - "Eyes only" (<see cref="PicassoEyesView"/>): the body ("skin"), the head ("face") and the eye shadow wear
///   <see cref="PicassoEyeMaterials.Hidden"/> (draws nothing), the eyes keep their own slot, and every body group but
///   the head shows its empty choice (for pieces on materials no slot reaches).
/// What the avatar had (its eye colour and sizes) is kept and put back when the look lets the eyes go.
/// </summary>
public sealed class PicassoEyesWear
{
	const string EyesTarget = "eyes";
	const string FaceTarget = "face";
	const string ShadowTarget = "eyeao";
	const string SkinTarget = "skin";
	const float RewriteSeconds = 1f;
	const float ClearSeconds = 0.25f;
	// A drive not renewed for this long lets go (an animation drives every frame and releases when it stops)
	const float DriveSeconds = 1f;

	/// <summary>
	/// The radius round each eye bone (inches at the bone's own scale) the shader's keep test (eye_keep_l/_r) keeps when
	/// a material over the whole head should draw only the eyeballs. Nothing uses it in play (Eyes only and stills hide
	/// the other slots with <see cref="PicassoEyeMaterials.Hidden"/>); it stays for the eye probes' fallback check.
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
	// Picasso's eye material on the "eyes" slot, or null, and when it was last put there; the slot's own material (for
	// Eyes only)
	Material _eyeMaterial;
	float _eyePutAt = -100f;
	Material _source;
	// Eyes only: the hidden material on the skin, face and eye shadow slots, and when it was last put there
	bool _cleared;
	float _clearedAt = -100f;
	// Eyes only: the body groups put on their empty choice, and what each showed before
	PicassoBodyChoices _choices = new PicassoBodyChoices();
	List<string> _hiddenGroups = new List<string>();
	List<int> _hiddenWere = new List<int>();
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

		// Picasso's shader on the eyes slot, while the look needs what only it has. Put again after a rewrite and once a
		// second: the game's Dresser clears every override whenever it dresses (Dresser.ApplyBodyReplacement and
		// ResetClothing call ClearMaterialOverrides), as it does again once an avatar's Workshop clothing has
		// downloaded, and left alone the eyes fall back to the stock shader (the iris colour only)
		_source = materials.SourceOf( body.Model, body.MaterialGroup ?? "", headChoice );
		var wanted = set && (driven || eyes.NeedsShader()) ? materials.For( _source ) : null;
		if ( wanted != _eyeMaterial || (wanted is not null && (rewritten || now - _eyePutAt > RewriteSeconds)) )
		{
			_eyeMaterial = wanted;
			_eyePutAt = now;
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

	/// <summary>Whether Eyes only is on now (its body groups are this wearer's until it ends).</summary>
	public bool Cleared => _cleared;

	// Eyes only: the body, the head and the eye shadow wear the hidden material and the eyes their own slot's (Picasso's
	// or the head's), put again now and then (a face or piece paint made meanwhile takes its slot). Only the eyes answer
	// to "eyes" (r19 probe 11: skin and face overrides left the eyes as they were). Never a clear (translucent) material:
	// on any slot it left the whole body drawn as nothing, eyes included (r19 probe 11). Pieces on materials no slot
	// reaches go by their body groups. Without Picasso's eye shader there is no hidden material, and the body shows.
	void Clear( SkinnedModelRenderer body, PicassoEyeMaterials materials )
	{
		if ( _cleared && RealTime.Now - _clearedAt < ClearSeconds ) return;
		var hidden = materials.Hidden;
		if ( hidden is null ) return;
		body.SetMaterialOverride( hidden, SkinTarget );
		body.SetMaterialOverride( hidden, FaceTarget );
		body.SetMaterialOverride( hidden, ShadowTarget );
		body.SetMaterialOverride( _eyeMaterial ?? _source, EyesTarget );
		HideGroups( body );
		_cleared = true;
		_clearedAt = RealTime.Now;
	}

	// Every body group but the head on its first choice that shows nothing (as eye stills dress), remembering what it was
	void HideGroups( SkinnedModelRenderer body )
	{
		foreach ( var group in body.Model.BodyParts )
		{
			if ( (group.Name ?? "").ToLowerInvariant() == "head" ) continue;
			var index = 0;
			var hidden = -1;
			foreach ( var choice in group.Choices )
			{
				if ( hidden < 0 && !_choices.Shows( choice.Name ) ) hidden = index;
				index++;
			}
			var shown = body.GetBodyGroup( group.Name );
			if ( hidden < 0 || shown == hidden ) continue;
			if ( !_hiddenGroups.Contains( group.Name ) )
			{
				_hiddenGroups.Add( group.Name );
				_hiddenWere.Add( shown );
			}
			body.SetBodyGroup( group.Name, hidden );
		}
	}

	/// <summary>
	/// The keep sphere round eye bone <paramref name="bone"/> of <paramref name="body"/> as drawn now (world centre,
	/// radius <see cref="KeepRadius"/> at the bone's scale), for eye_keep_l/_r; zero for no bone.
	/// </summary>
	public static Vector4 KeepAt( SkinnedModelRenderer body, int bone )
	{
		var eye = PicassoEyesFollow.EyeWorldOf( body, bone );
		return eye.w <= 0f ? Vector4.Zero : new Vector4( eye.x, eye.y, eye.z, KeepRadius * eye.w );
	}

	void Unclear( SkinnedModelRenderer body )
	{
		_cleared = false;
		if ( body is not null && body.IsValid() )
		{
			body.SetMaterialOverride( null, SkinTarget );
			body.SetMaterialOverride( null, FaceTarget );
			body.SetMaterialOverride( null, ShadowTarget );
			// The eyes' slot as the look has it (the head's own when the look needs no Picasso material)
			body.SetMaterialOverride( null, EyesTarget );
			if ( _eyeMaterial is not null ) body.SetMaterialOverride( _eyeMaterial, EyesTarget );
			for ( int i = 0; i < _hiddenGroups.Count; i++ ) body.SetBodyGroup( _hiddenGroups[i], _hiddenWere[i] );
		}
		_hiddenGroups.Clear();
		_hiddenWere.Clear();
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
