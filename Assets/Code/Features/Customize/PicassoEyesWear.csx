/// <summary>
/// Puts a look's eyes (<see cref="PicassoEyes"/>) on one body, owned by its <see cref="PicassoLookWearer"/>:
/// - the iris colour and the iris and pupil sizes through the eye shader's own per-renderer attributes (eye_color,
///   eye_size, eye_pupil_size, as the game's Dresser sets your avatar's), so nothing is copied for them;
/// - the white's colour, the glow and the pattern need Picasso's eye shader: the body's "eyes" material slot wears
///   Picasso's copy of the shown head's eye material (see <see cref="PicassoEyeMaterials"/>), driven by eye_sclera,
///   eye_glow and eye_seed;
/// - "Eyes only" (<see cref="PicassoEyesView"/>): the body's skin, face and eye shadow slots wear a clear material, so
///   of the body only its eyes draw.
/// What the avatar had (its eye colour and sizes) is kept and put back when the look lets the eyes go. Attributes are
/// written when they change, after a rewrite, and once a second besides (the game's Dresser writes eye_color again
/// when it dresses).
/// </summary>
public sealed class PicassoEyesWear
{
	const string EyesTarget = "eyes";
	const string SkinTarget = "skin";
	const string FaceTarget = "face";
	const string ShadowTarget = "eyeao";
	const float RewriteSeconds = 1f;
	const float ClearSeconds = 0.25f;
	// How bright a full glow strength is in the shader's own scale (its alpha, 0 to 1)
	const float GlowAlpha = 1f;

	SkinnedModelRenderer _body;
	Model _model;
	// The avatar's own values, read before the first change; a value the avatar never set is the shader's neutral
	bool _captured;
	Vector4 _avatarColour;
	float _avatarSize = 1f;
	float _avatarPupil = 1f;
	// What was written last, so an unchanged frame writes nothing
	bool _wrote;
	Vector4 _colourShown;
	float _sizeShown = 1f;
	float _pupilShown = 1f;
	Vector4 _scleraShown;
	Vector4 _glowShown;
	Vector4 _rightShown;
	float _seedShown = -1f;
	float _writtenAt = -100f;
	// Picasso's eye material on the "eyes" slot, or null
	Material _eyeMaterial;
	// Eyes only: the clear material on the skin, face and eye shadow slots, and when it was last put there
	bool _cleared;
	float _clearedAt = -100f;
	Material _clear;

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
			ended = Release();
			_body = body;
			_model = body.Model;
		}
		if ( !materials.HasEyes( body.Model ) ) return ended;

		var set = eyes is not null && eyes.IsSet();
		if ( set && !_captured ) Capture( body );

		// Picasso's shader on the eyes slot, while the look needs what only it has
		var wanted = set && eyes.NeedsShader() ? materials.For( materials.SourceOf( body.Model, body.MaterialGroup ?? "", headChoice ) ) : null;
		if ( wanted != _eyeMaterial )
		{
			_eyeMaterial = wanted;
			body.SetMaterialOverride( wanted, EyesTarget );
		}

		if ( set || _wrote ) Write( body, eyes, set, rewritten );

		if ( eyesOnly ) Clear( body );
		else if ( _cleared )
		{
			Unclear( body );
			ended = true;
		}
		return ended;
	}

	// The avatar's eye colour and sizes, as the game's Dresser left them
	void Capture( SkinnedModelRenderer body )
	{
		_captured = true;
		_avatarColour = body.Attributes.GetVector4( "eye_color", Vector4.Zero );
		_avatarSize = body.Attributes.GetFloat( "eye_size", 1f );
		_avatarPupil = body.Attributes.GetFloat( "eye_pupil_size", 1f );
	}

	void Write( SkinnedModelRenderer body, PicassoEyes eyes, bool set, bool rewritten )
	{
		var colour = _avatarColour;
		var size = _avatarSize;
		var pupil = _avatarPupil;
		var sclera = Vector4.Zero;
		var glow = Vector4.Zero;
		var seed = -1f;
		var right = Vector4.Zero;
		if ( set )
		{
			var rgb = eyes.ColourRgb();
			if ( rgb is not null ) colour = new Vector4( rgb[0], rgb[1], rgb[2], 1f );
			size = eyes.Iris();
			pupil = eyes.Pupil();
			var white = eyes.ScleraRgb();
			if ( white is not null ) sclera = new Vector4( white[0], white[1], white[2], 1f );
			var light = eyes.GlowRgb();
			if ( light is not null && eyes.GlowOn() ) glow = new Vector4( light[0], light[1], light[2], eyes.Strength() * GlowAlpha );
			seed = eyes.PatternSeed();
			var other = eyes.RightRgb();
			if ( other is not null ) right = new Vector4( other[0], other[1], other[2], 1f );
		}

		var due = rewritten || RealTime.Now - _writtenAt > RewriteSeconds;
		var changed = colour != _colourShown || size != _sizeShown || pupil != _pupilShown || sclera != _scleraShown || glow != _glowShown || seed != _seedShown || right != _rightShown;
		if ( !changed && !due ) return;

		var attributes = body.Attributes;
		attributes.Set( "eye_color", colour );
		attributes.Set( "eye_size", size );
		attributes.Set( "eye_pupil_size", pupil );
		attributes.Set( "eye_sclera", sclera );
		attributes.Set( "eye_glow", glow );
		attributes.Set( "eye_seed", seed );
		attributes.Set( "eye_color_right", right );
		_rightShown = right;
		_colourShown = colour;
		_sizeShown = size;
		_pupilShown = pupil;
		_scleraShown = sclera;
		_glowShown = glow;
		_seedShown = seed;
		_writtenAt = RealTime.Now;
		// Back at the avatar's own: nothing more to write until the look sets the eyes again
		_wrote = set;
	}

	// Eyes only: the body's skin, face and eye shadow wear the clear material (put again now and then: a face paint made
	// meanwhile takes the face slot)
	void Clear( SkinnedModelRenderer body )
	{
		if ( _cleared && RealTime.Now - _clearedAt < ClearSeconds ) return;
		if ( _clear is null ) _clear = ClearFor( body.Model );
		body.SetMaterialOverride( _clear, SkinTarget );
		body.SetMaterialOverride( _clear, FaceTarget );
		body.SetMaterialOverride( _clear, ShadowTarget );
		_cleared = true;
		_clearedAt = RealTime.Now;
	}

	// The citizen's eye shadow: a translucent complex material drawn in front of the eyes without hiding them
	const string EyeShadowMaterial = "models/citizen/skin/citizen_eyeao.vmat";

	// See-through for the cleared slots: an eye shadow material at no opacity (the model's own, else the citizen's), so
	// it keeps that material's translucent pass, which never hides the eyes behind it. The hair-cap clear
	// (PicassoPaintLayer.Translucent) hid them: with the face and skin on it, Eyes only drew nothing, the model's own eye
	// material included (QA 2026-12-03, the human heads, which have no eye shadow material of their own)
	static Material ClearFor( Model model )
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
	}

	/// <summary>
	/// Hands the body's eyes back to the avatar: its own colour and sizes, its own eye material, everything drawn. Returns
	/// true when Eyes only was on (the wearer puts its paints back).
	/// </summary>
	public bool Release()
	{
		var body = _body;
		var ended = _cleared;
		if ( body is not null && body.IsValid() && body.Model == _model )
		{
			if ( _eyeMaterial is not null ) body.SetMaterialOverride( null, EyesTarget );
			if ( _wrote || _captured )
			{
				var attributes = body.Attributes;
				attributes.Set( "eye_color", _avatarColour );
				attributes.Set( "eye_size", _avatarSize );
				attributes.Set( "eye_pupil_size", _avatarPupil );
				attributes.Set( "eye_sclera", Vector4.Zero );
				attributes.Set( "eye_glow", Vector4.Zero );
				attributes.Set( "eye_seed", -1f );
				attributes.Set( "eye_color_right", Vector4.Zero );
			}
			if ( _cleared ) Unclear( body );
		}
		_cleared = false;
		// Made from the model's own eye shadow: made again for the next model
		_clear = null;
		_eyeMaterial = null;
		_captured = false;
		_wrote = false;
		_body = null;
		_model = null;
		return ended;
	}
}
