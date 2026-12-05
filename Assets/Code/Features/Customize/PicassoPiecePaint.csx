/// <summary>
/// One piece of the body painted on its own (the chest, the legs, the hands, the feet), though the whole body shares
/// one skin material. The piece's skin is drawn by one of:
/// - the body's own mesh for it (the citizen's Chest, Legs, Hands and Feet are body groups): it is handed over to a
///   copy of the body, bone-merged onto it, that shows only that piece, in the paint; the body's own piece steps
///   aside meanwhile, so the part is always there, only in its new colour;
/// - clothing that brings its own skin for it (the citizen's underpants bring the legs, and the Dresser hides the
///   body's legs): the paint goes over that clothing's skin;
/// - with no group of its own on this model, the whole body's skin.
/// Everything goes back the moment the paint does. Each body wearing a look has its own (yours, other players').
/// </summary>
public sealed class PicassoPiecePaint
{
	const string SkinTarget = "skin";
	const string ClothingTag = "clothing";

	string _key;
	List<string> _groupNames;
	List<string> _bones;
	PicassoBodyChoices _choices = new PicassoBodyChoices();
	PicassoPaintMaterial _material = new PicassoPaintMaterial();

	/// <summary>How the copy showing a piece on its own is named, before the piece's key ("Picasso paint: hands").</summary>
	public const string CopyPrefix = "Picasso paint: ";

	SkinnedModelRenderer _body;
	// The body's model when the piece was found: another model on the same body is found afresh
	Model _model;
	// The model's body group for the piece ("" for none) and its choice that shows nothing
	string _group = "";
	int _hidden = -1;
	// A bone inside the piece, to tell which clothing covers it
	string _bone = "";
	// The choice the body showed before the copy took over (-1 while the body shows its own), and the copy
	int _shown = -1;
	GameObject _copyObject;
	SkinnedModelRenderer _copy;
	SkinnedModelRenderer _clothing;
	bool _lookedForClothing;
	// When the clothing bringing the piece's skin was last looked for, and how often
	float _clothingAt = -100f;
	const float ClothingSeconds = 1f;
	bool _onBody;
	// A model with no skin material (most workshop and mounted characters): its colour covers the whole model (see
	// WearWhole); the material it set and whether it tinted the body, so letting go undoes only its own
	bool _whole;
	Material _wholeSet;
	bool _tinted;

	/// <param name="key">The piece: "chest", "legs", "hands" or "feet".</param>
	/// <param name="groupNames">Body-group names that are this piece, any case, most likely first.</param>
	/// <param name="bones">Bone names inside the piece, most specific first.</param>
	public PicassoPiecePaint( string key, List<string> groupNames, List<string> bones )
	{
		_key = key;
		_groupNames = groupNames;
		_bones = bones;
	}

	public string Key => _key;

	/// <summary>Keeps to <paramref name="body"/>: a new one (a respawn), or another model on it (a switch), starts afresh.</summary>
	public void Follow( SkinnedModelRenderer body )
	{
		if ( _body == body && _model == body.Model ) return;

		Release();
		_body = body;
		_model = body.Model;
		FindPiece( body );
	}

	/// <summary>
	/// Something else rewrote the body (a re-dress clears its material overrides and makes new clothing): the paint
	/// goes over the body, the copy and the clothing again, and the clothing bringing the piece is looked for again.
	/// </summary>
	public void Rewritten()
	{
		var made = _material.Made;
		if ( made is null ) return;
		if ( _copy is not null && _copy.IsValid() ) _copy.SetMaterialOverride( made, SkinTarget );
		if ( _clothing is not null && _clothing.IsValid() ) _clothing.SetMaterialOverride( made, SkinTarget );
		else
		{
			_clothing = null;
			_lookedForClothing = false;
		}
		_onBody = false;
	}

	/// <summary>Whether its material must be made again.</summary>
	public bool Stale( PicassoPaint paint, string skin ) => _material.Stale( paint, -1, skin );

	/// <summary>Makes its material over <paramref name="worn"/> (the body's skin now) and puts it where it is worn.</summary>
	public void Make( PicassoPaint paint, string skin, Material worn, PicassoFinishes finishes )
	{
		_material.Whole = _whole;
		_material.Make( paint, -1, skin, worn, finishes );
		var made = _material.Made;
		if ( made is null ) return;

		if ( _copy is not null && _copy.IsValid() ) _copy.SetMaterialOverride( made, SkinTarget );
		if ( _clothing is not null && _clothing.IsValid() ) _clothing.SetMaterialOverride( made, SkinTarget );
		if ( _onBody ) _body.SetMaterialOverride( made, SkinTarget );
		_lookedForClothing = false;
	}

	/// <summary>
	/// Whether <paramref name="look"/> takes this piece off the character (its body group on None, the choice that
	/// shows nothing): there is nothing to paint, and the copy mustn't draw the piece again.
	/// </summary>
	public bool TakenOff( PicassoLook look ) => _group != "" && _hidden >= 0 && look.BodyGroup( _group ) == _hidden;

	/// <summary>Lets the piece go without giving the body its old choice back (the look has it on None now).</summary>
	public void Off()
	{
		_shown = -1;
		Release();
	}

	/// <summary>Sets its colour when the paint's colour changed.</summary>
	public void Colour( PicassoPaint paint, PicassoFinishes finishes, PicassoFaceColours colours ) => _material.Colour( paint, finishes, colours );

	/// <summary>
	/// Keeps the paint worn, every frame: hands the piece to the copy when the body shows its own, takes it back over if
	/// something showed the body's again (a re-dress), else paints the clothing that brings it, else the whole skin.
	/// </summary>
	public void Wear()
	{
		var made = _material.Made;
		if ( made is null || !_body.IsValid() ) return;

		if ( _whole )
		{
			WearWhole( made );
			return;
		}

		if ( _group == "" )
		{
			if ( !_onBody ) _body.SetMaterialOverride( made, SkinTarget );
			_onBody = true;
			return;
		}

		// Clothing that brings this piece's own skin (pants with legs) draws it where the body's would be: the paint goes
		// on the clothing's skin and the copy stays off, or two skins in one place fight (skin showing through the paint).
		// Looked for again now and then: cosmetics come and go. Only the legs and chest: hands and feet end at a joint
		// that clothing's box reaches round (pants reach the ankle), and no clothing brings their skin
		var wraps = _key == "legs" || _key == "chest";
		if ( wraps && RealTime.Now - _clothingAt > ClothingSeconds )
		{
			_clothingAt = RealTime.Now;
			var was = _clothing;
			_clothing = null;
			FindClothing( made );
			if ( was is not null && was.IsValid() && was != _clothing ) was.SetMaterialOverride( null, SkinTarget );
		}
		var covered = wraps && _clothing is not null && _clothing.IsValid() && _clothing.Enabled && _clothing.GameObject.Active;
		if ( _copy is not null && _copy.IsValid() && _copy.Enabled == covered ) _copy.Enabled = !covered;

		var current = _body.GetBodyGroup( _group );
		if ( _shown >= 0 )
		{
			if ( current != _hidden ) Hand( current );
			if ( _copy is not null && _copy.IsValid() && _copy.MaterialGroup != _body.MaterialGroup ) _copy.MaterialGroup = _body.MaterialGroup;
			return;
		}

		if ( current != _hidden )
		{
			Hand( current );
			return;
		}

		// The body shows nothing here: clothing brings this piece's skin
		if ( (_clothing is null || !_clothing.IsValid()) && !_lookedForClothing ) FindClothing( made );
	}

	// A model with no skin material ("skin" targets nothing on it): a finish covers all of it, in its colour (one
	// material over every one of the model's, without bumps that belong to only one of them); a plain colour tints the
	// whole model, keeping its own textures
	void WearWhole( Material made )
	{
		if ( _material.HasFinish )
		{
			if ( _tinted )
			{
				_body.Tint = Color.White;
				_tinted = false;
			}
			if ( _body.MaterialOverride != made ) _body.MaterialOverride = made;
			_wholeSet = made;
			return;
		}
		if ( _wholeSet is not null && _body.MaterialOverride == _wholeSet ) _body.MaterialOverride = null;
		_wholeSet = null;
		var tint = _material.Tint;
		if ( _body.Tint != tint ) _body.Tint = tint;
		_tinted = true;
	}

	/// <summary>Puts everything back: the body's own piece, its clothing's skin, no copy.</summary>
	public void Release()
	{
		if ( _body is not null && _body.IsValid() )
		{
			if ( _wholeSet is not null && _body.MaterialOverride == _wholeSet ) _body.MaterialOverride = null;
			if ( _tinted ) _body.Tint = Color.White;
		}
		_wholeSet = null;
		_tinted = false;
		// The piece's own choice goes back only on the model it was taken from (a switched model has other groups)
		if ( _body is not null && _body.IsValid() && _body.Model == _model )
		{
			if ( _shown >= 0 ) _body.SetBodyGroup( _group, _shown );
			if ( _onBody ) _body.SetMaterialOverride( null, SkinTarget );
		}
		else if ( _body is not null && _body.IsValid() && _onBody ) _body.SetMaterialOverride( null, SkinTarget );
		if ( _clothing is not null && _clothing.IsValid() ) _clothing.SetMaterialOverride( null, SkinTarget );
		if ( _copyObject is not null && _copyObject.IsValid() ) _copyObject.Destroy();

		_copyObject = null;
		_copy = null;
		_clothing = null;
		_shown = -1;
		_onBody = false;
		_lookedForClothing = false;
		_clothingAt = -100f;
		_material.Forget();
	}

	// Hands the piece the body shows as <paramref name="choice"/> to the copy, made on first need
	void Hand( int choice )
	{
		_shown = choice;
		_body.SetBodyGroup( _group, _hidden );

		if ( _copy is null || !_copy.IsValid() )
		{
			_copyObject = new GameObject( _body.GameObject, true, CopyPrefix + _key );
			_copyObject.NetworkMode = NetworkMode.Never;
			_copy = _copyObject.Components.Create<SkinnedModelRenderer>();
			_copy.Model = _body.Model;
			_copy.BoneMergeTarget = _body;
			_copy.MaterialGroup = _body.MaterialGroup;
			_copy.SetMaterialOverride( _material.Made, SkinTarget );
			_clothingAt = -100f;
		}

		// Only this piece: every other group on its choice that shows nothing
		foreach ( var bodyPart in _body.Model.BodyParts )
			_copy.SetBodyGroup( bodyPart.Name, bodyPart.Name == _group ? choice : Hidden( bodyPart.Name ) );
	}

	// Which body group is this piece, and whether every other group can show nothing (or the copy would draw them
	// again); a model where it can't paints the whole skin instead
	void FindPiece( SkinnedModelRenderer body )
	{
		_group = "";
		_hidden = -1;
		_bone = "";
		var model = body.Model;

		foreach ( var name in _groupNames )
		{
			foreach ( var bodyPart in model.BodyParts )
				if ( _group == "" && bodyPart.Name.ToLowerInvariant() == name.ToLowerInvariant() ) _group = bodyPart.Name;
		}

		if ( _group != "" )
		{
			foreach ( var bodyPart in model.BodyParts )
				if ( Hidden( bodyPart.Name ) < 0 ) _group = "";
		}
		if ( _group != "" ) _hidden = Hidden( _group );
		_whole = !HasSkin( model );
		if ( _whole ) _group = "";

		var bones = new HashSet<string>();
		for ( int b = 0; b < model.BoneCount; b++ ) bones.Add( model.GetBoneName( b ) );
		foreach ( var bone in _bones )
			if ( _bone == "" && bones.Contains( bone ) ) _bone = bone;
	}

	// A group's choice that shows nothing, or -1
	int Hidden( string group )
	{
		foreach ( var bodyPart in _body.Model.BodyParts )
		{
			if ( bodyPart.Name != group ) continue;

			var index = 0;
			foreach ( var choice in bodyPart.Choices )
			{
				if ( !_choices.Shows( choice.Name ) ) return index;
				index++;
			}
		}
		return -1;
	}

	// The clothing that brings this piece's skin: worn on the body, with a body-skin material, around the piece's bone
	void FindClothing( Material made )
	{
		_lookedForClothing = true;
		if ( _bone == "" ) return;

		var inside = _body.SceneModel.GetBoneWorldTransform( _bone ).Position;
		foreach ( var renderer in _body.GameObject.GetComponentsInChildren<SkinnedModelRenderer>( false ) )
		{
			if ( !renderer.GameObject.Tags.Has( ClothingTag ) || !HasSkin( renderer.Model ) ) continue;
			// Paint's copies over clothing (they carry its tag) aren't the clothing
			if ( renderer.GameObject.Name.StartsWith( "Picasso paint" ) ) continue;
			if ( !renderer.Bounds.Contains( inside ) ) continue;

			_clothing = renderer;
			_clothing.SetMaterialOverride( made, SkinTarget );
			return;
		}
	}

	// Whether a model brings body skin: one of its materials is a body's
	static bool HasSkin( Model model )
	{
		foreach ( var material in model.Materials )
		{
			var name = material.Name.ToLowerInvariant();
			if ( name.Contains( "/bodies/" ) || name.Contains( "skin" ) ) return true;
		}
		return false;
	}
}
