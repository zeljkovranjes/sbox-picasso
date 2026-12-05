/// <summary>
/// Puts a look on one body, every frame: its body groups, skin, face shapes and each piece's paint. Remembers what the
/// body showed before the look changed it, so a part the look hands back goes back to the avatar's. Your own body has
/// one (in <see cref="PicassoLookSystem"/>), and so has every other player's body showing their look (<see cref="Id"/>
/// is their connection; <see cref="Body"/> and <see cref="Look"/> theirs).
/// </summary>
public sealed class PicassoLookWearer
{
	// Each piece's paint: the head's (see PicassoPaintMaterial) over the body's "face" materials; the chest's, legs',
	// hands' and feet's each on its own piece (see PicassoPiecePaint), though they share one skin material. Scripts
	// can't read a material's flags, so a piece's own material is found by name, among the shown skin's materials.
	const string FaceTarget = "face";

	// What the body showed before the look first changed it, so handing a part back to your avatar restores it.
	// Kept per body and model: a respawn brings a fresh body, a model switch fresh parts, each dressed by your avatar
	// again.
	SkinnedModelRenderer _capturedBody;
	Model _capturedModel;
	Dictionary<string, int> _avatarBodyGroups = new Dictionary<string, int>();
	string _avatarSkin = null;
	// Another system rewrote the body (see Rewritten): the next Wear takes its new baseline and puts the paints back
	bool _rewritten;

	PicassoFinishes _finishes = new PicassoFinishes();
	PicassoFaceColours _colours = new PicassoFaceColours();
	PicassoPaintMaterial _facePaint = new PicassoPaintMaterial();
	SkinnedModelRenderer _facePaintedOn;
	List<PicassoPiecePaint> _pieces = new List<PicassoPiecePaint>();
	string _headGroup = "";
	string _headGroupFor = null;
	// A model with no head or face material of its own (the Garry's Mod skeleton: one material for all of it): the
	// head's paint goes on as a piece instead (see PicassoPiecePaint), so a finish covers the model rather than
	// nothing. Whether the model has one, kept for the model, skin and head choice it was found for
	PicassoPiecePaint _headPiece;
	string _faceFor = null;
	string _faceForSkin = "";
	int _faceForChoice = -2;
	bool _faceMissing;

	/// <summary>Whose look this is: another player's connection id; "" for your own.</summary>
	public string Id { get; set; } = "";

	/// <summary>The body it is worn on (another player's; your own is looked up by the system).</summary>
	public SkinnedModelRenderer Body { get; set; }

	/// <summary>The look worn (another player's; yours is the system's).</summary>
	public PicassoLook Look { get; set; } = new PicassoLook();

	/// <summary>How much of another player is worked on (see <see cref="PicassoAppearanceSight"/>); null for your own.</summary>
	public PicassoAppearanceSight Sight { get; set; }

	// Poses the body's bones to the look's proportions, after the animation (see Shape)
	PicassoBodyMorpher _morpher = new PicassoBodyMorpher( new PicassoBodyDials() );

	// The look's eyes on the body (see PicassoEyesWear), and the shown head choice's name they are fitted to
	PicassoEyesWear _eyes = new PicassoEyesWear();
	string _headChoiceFor = null;
	string _headChoiceName = "";

	/// <summary>The eye materials shared by every wearer (the system's).</summary>
	public PicassoEyeMaterials EyeMaterials { get; set; } = new PicassoEyeMaterials();

	/// <summary>Whether only the eyes of the body are drawn (Customize's and Paint's Eyes only view; your own body only).</summary>
	public bool EyesOnly { get; set; }

	/// <summary>Lays an animation's <paramref name="drive"/> over this body's eyes (renew every frame; null lets go).</summary>
	public void DriveEyes( PicassoEyeDrive drive ) => _eyes.Drive( drive );

	public PicassoLookWearer()
	{
		Pieces();
	}

	/// <summary>
	/// Poses <paramref name="body"/> to <paramref name="look"/>'s proportions for this frame, right after its animation
	/// (<paramref name="rig"/>: its skeleton, see <see cref="PicassoLookSystem.RigOf"/>).
	/// </summary>
	public void Shape( SkinnedModelRenderer body, PicassoLook look, PicassoBodyRig rig ) => _morpher.Apply( body, look, rig );

	/// <summary>How much taller the look's proportions make the body (1 as made; see <see cref="PicassoBodyMorpher.Growth"/>).</summary>
	public float Growth => _morpher.Active ? _morpher.Growth : 1f;

	/// <summary>Where a point of the body's animated pose (an attachment) is on the body as its proportions draw it (see <see cref="PicassoBodyMorpher.PosedPoint"/>).</summary>
	public Vector3 Posed( SkinnedModelRenderer body, Vector3 animated ) => _morpher.PosedPoint( body, animated );

	/// <summary>How much the proportions grow the bone carrying a point of the animated pose (1 as made).</summary>
	public float GrowthAt( SkinnedModelRenderer body, Vector3 animated ) => _morpher.GrowthAt( body, animated );

	/// <summary>
	/// Something else rewrote the body (re-dressed it, put its skin, body groups or materials back): the next
	/// <see cref="Wear"/> takes what it shows where the look changes nothing as the avatar's, and puts the paints on
	/// again. Once per rewrite (<see cref="PicassoCharacterWatch"/> says when), never every frame.
	/// </summary>
	public void Rewritten() => _rewritten = true;

	/// <summary>Puts <paramref name="look"/> on <paramref name="body"/> for this frame.</summary>
	public void Wear( SkinnedModelRenderer body, PicassoLook look )
	{
		if ( _capturedBody != body || _capturedModel != body.Model )
		{
			// Another model on the same body: its paints and what was captured were for the last model; nothing of it
			// is put back on this one
			if ( _capturedBody == body ) DropPaints( body );
			_capturedBody = body;
			_capturedModel = body.Model;
			_avatarBodyGroups.Clear();
			_avatarSkin = null;
			_rewritten = false;
		}
		var rewritten = _rewritten;
		if ( rewritten )
		{
			_rewritten = false;
			Rebase( body, look );
		}

		// While Eyes only shows (and the frame it ends in), the body groups are the eyes' (PicassoEyesWear hides every
		// part but the head and puts them back): taking them now would record a hidden part as the avatar's
		var groupsFree = !EyesOnly && !_eyes.Cleared;
		for ( int i = 0; groupsFree && i < look.BodyGroups.Count; i++ )
		{
			var choice = look.BodyGroups[i];
			var shown = body.GetBodyGroup( choice.Group );
			if ( shown == choice.Choice ) continue;

			if ( !_avatarBodyGroups.ContainsKey( choice.Group ) ) _avatarBodyGroups[choice.Group] = shown;
			body.SetBodyGroup( choice.Group, choice.Choice );
		}

		// A body group the look no longer changes goes back to what the avatar had
		if ( groupsFree && _avatarBodyGroups.Count > look.BodyGroups.Count ) RestoreBodyGroups( body, look );

		if ( look.Skin != "" && body.MaterialGroup != look.Skin )
		{
			if ( _avatarSkin is null ) _avatarSkin = body.MaterialGroup;
			body.MaterialGroup = look.Skin;
		}
		else if ( look.Skin == "" && _avatarSkin is not null )
		{
			body.MaterialGroup = _avatarSkin;
			_avatarSkin = null;
		}

		for ( int i = 0; i < look.Morphs.Count; i++ )
		{
			var morph = look.Morphs[i];
			body.Morphs.Set( morph.Morph, morph.Weight );
		}

		ApplyPaint( body, look );

		// The eyes, fitted to the head shown; Eyes only ending gives the face and pieces their paints back
		if ( _eyes.Wear( body, look.Eyes, HeadChoiceName( body ), EyesOnly, rewritten, EyeMaterials ) ) Repaint( body );
	}

	// The shown head choice's name ("male_head_01"), or "" without a head group; found again only when it changes
	string HeadChoiceName( SkinnedModelRenderer body )
	{
		var choice = _headGroup != "" ? body.GetBodyGroup( _headGroup ) : -1;
		var key = (body.Model.ResourcePath ?? "") + ":" + choice;
		if ( key == _headChoiceFor ) return _headChoiceName;
		_headChoiceFor = key;
		_headChoiceName = "";
		if ( choice < 0 ) return "";
		foreach ( var group in body.Model.BodyParts )
		{
			if ( group.Name != _headGroup ) continue;
			var index = 0;
			foreach ( var option in group.Choices )
			{
				if ( index == choice ) _headChoiceName = option.Name ?? "";
				index++;
			}
		}
		return _headChoiceName;
	}

	// The face's and the pieces' paints go over the body again (after Eyes only cleared their slots)
	void Repaint( SkinnedModelRenderer body )
	{
		if ( _facePaint.Made is not null && _facePaintedOn.IsValid() ) _facePaintedOn.SetMaterialOverride( _facePaint.Made, FaceTarget );
		for ( int i = 0; i < _pieces.Count; i++ ) _pieces[i].Rewritten();
		_headPiece.Rewritten();
	}

	/// <summary>
	/// Hands <paramref name="body"/> back to its avatar: body groups and skin as they were, face shapes the look set
	/// back to rest, every paint taken off.
	/// </summary>
	public void Release( SkinnedModelRenderer body, PicassoLook look )
	{
		if ( body is not null && body.IsValid() && _capturedBody == body && _capturedModel == body.Model )
		{
			foreach ( var group in _avatarBodyGroups.Keys ) body.SetBodyGroup( group, _avatarBodyGroups[group] );
			if ( _avatarSkin is not null ) body.MaterialGroup = _avatarSkin;
			if ( look is not null )
				for ( int i = 0; i < look.Morphs.Count; i++ ) body.Morphs.Set( look.Morphs[i].Morph, 0f );
		}

		if ( _facePaint.Made is not null && _facePaintedOn.IsValid() ) _facePaintedOn.SetMaterialOverride( null, FaceTarget );
		_facePaint.Forget();
		for ( int i = 0; i < _pieces.Count; i++ ) _pieces[i].Release();
		_headPiece.Release();
		_avatarBodyGroups.Clear();
		_avatarSkin = null;
		_capturedBody = null;
		_capturedModel = null;
		_rewritten = false;
		_morpher.Forget();
		_eyes.Release( EyeMaterials );
	}

	// The model on the body changed: the paints made for the last one come off (its copies, its overrides)
	void DropPaints( SkinnedModelRenderer body )
	{
		if ( _facePaint.Made is not null && _facePaintedOn.IsValid() ) _facePaintedOn.SetMaterialOverride( null, FaceTarget );
		_facePaint.Forget();
		for ( int i = 0; i < _pieces.Count; i++ ) _pieces[i].Release();
		_headPiece.Release();
	}

	// After another system's rewrite: where the body now shows something else than the look asks, that is the avatar's
	// new choice (put back when the look lets the part go); the paints' materials go over the body again
	void Rebase( SkinnedModelRenderer body, PicassoLook look )
	{
		for ( int i = 0; i < look.BodyGroups.Count; i++ )
		{
			var choice = look.BodyGroups[i];
			if ( !_avatarBodyGroups.ContainsKey( choice.Group ) ) continue;
			var shown = body.GetBodyGroup( choice.Group );
			if ( shown != choice.Choice ) _avatarBodyGroups[choice.Group] = shown;
		}
		if ( _avatarSkin is not null && look.Skin != "" && body.MaterialGroup != look.Skin ) _avatarSkin = body.MaterialGroup;

		if ( _facePaint.Made is not null && _facePaintedOn.IsValid() ) _facePaintedOn.SetMaterialOverride( _facePaint.Made, FaceTarget );
		for ( int i = 0; i < _pieces.Count; i++ ) _pieces[i].Rewritten();
		_headPiece.Rewritten();
	}

	// Re-makes a paint only when what is under it changed: the head choice, the skin, the finish
	void ApplyPaint( SkinnedModelRenderer body, PicassoLook look )
	{
		var model = body.Model;
		var path = model.ResourcePath ?? "";
		if ( _headGroupFor != path )
		{
			_headGroupFor = path;
			_headGroup = HeadGroup( model );
		}

		var group = body.MaterialGroup ?? "";
		var choice = _headGroup != "" ? body.GetBodyGroup( _headGroup ) : -1;

		var face = look.FindPaint( FaceTarget );
		var faceSet = face is not null && face.IsSet();
		if ( faceSet && (_faceFor != path || _faceForSkin != group || _faceForChoice != choice) )
		{
			_faceFor = path;
			_faceForSkin = group;
			_faceForChoice = choice;
			_faceMissing = FaceMaterial( model, group, choice ) is null;
		}

		if ( !faceSet || _faceMissing )
		{
			if ( _facePaint.Made is not null && _facePaintedOn.IsValid() ) _facePaintedOn.SetMaterialOverride( null, FaceTarget );
			_facePaint.Forget();
		}
		else
		{
			if ( _facePaintedOn != body ) _facePaint.Forget();
			if ( _facePaint.Stale( face, choice, group ) )
			{
				_facePaint.Make( face, choice, group, FaceMaterial( model, group, choice ), _finishes );
				body.SetMaterialOverride( _facePaint.Made, FaceTarget );
				_facePaintedOn = body;
			}
			_facePaint.Colour( face, _finishes, _colours );
		}

		if ( !faceSet || !_faceMissing ) _headPiece.Release();
		else
		{
			_headPiece.Follow( body );
			if ( _headPiece.TakenOff( look ) ) _headPiece.Off();
			else
			{
				if ( _headPiece.Stale( face, group ) ) _headPiece.Make( face, group, SkinMaterial( model, group ), _finishes );
				_headPiece.Wear();
				_headPiece.Colour( face, _finishes, _colours );
			}
		}

		for ( int i = 0; i < _pieces.Count; i++ )
		{
			var piece = _pieces[i];
			var paint = look.FindPaint( piece.Key );
			if ( paint is null || !paint.IsSet() )
			{
				piece.Release();
				continue;
			}

			piece.Follow( body );
			// Its body group on None: the piece is off the character, nothing to paint
			if ( piece.TakenOff( look ) )
			{
				piece.Off();
				continue;
			}
			if ( piece.Stale( paint, group ) ) piece.Make( paint, group, SkinMaterial( model, group ), _finishes );
			piece.Wear();
			piece.Colour( paint, _finishes, _colours );
		}
	}

	// One piece paint for each body piece the parts paint ("chest", "legs", "hands", "feet"), named by its key and the
	// part's body groups, found by the part's bones; and the head's, used only on a model without a head material
	void Pieces()
	{
		var keys = new List<string>();
		foreach ( var part in new PicassoCalloutParts().All )
		{
			if ( part.Paint == "" || keys.Contains( part.Paint ) ) continue;
			keys.Add( part.Paint );

			var groups = new List<string>();
			groups.Add( part.Paint );
			groups.AddRange( part.BodyGroups );
			var bones = new List<string>();
			bones.AddRange( part.Points );
			bones.AddRange( part.MirrorPoints );
			var piece = new PicassoPiecePaint( part.Paint, groups, bones );
			if ( part.Paint == FaceTarget ) _headPiece = piece;
			else _pieces.Add( piece );
		}
	}

	// The body group that swaps heads: the one named "head", any case
	static string HeadGroup( Model model )
	{
		foreach ( var group in model.BodyParts )
			if ( group.Name.ToLowerInvariant() == "head" ) return group.Name;
		return "";
	}

	// The shown head's own material, among the shown skin's: a head or face material whose file name ends in the head's
	// number (the citizen's head_07 wears citizen_human_malehead07.vmat), else the first such material
	static Material FaceMaterial( Model model, string skin, int choice )
	{
		var number = "";
		foreach ( var group in model.BodyParts )
		{
			if ( group.Name.ToLowerInvariant() != "head" ) continue;
			var index = 0;
			foreach ( var option in group.Choices )
			{
				if ( index == choice ) number = Digits( option.Name );
				index++;
			}
		}

		Material first = null;
		foreach ( var material in Shown( model, skin ) )
		{
			var name = material.Name.ToLowerInvariant();
			if ( (!name.Contains( "head" ) && !name.Contains( "face" )) || IsFeature( name ) ) continue;

			// The file's own name, without its folder or extension
			var file = name.Substring( name.LastIndexOf( '/' ) + 1 );
			if ( file.EndsWith( ".vmat" ) ) file = file.Substring( 0, file.Length - 5 );
			if ( number != "" && file.EndsWith( number ) ) return material;
			if ( first is null ) first = material;
		}
		return first;
	}

	// The body's own material, among the shown skin's: one named for the body or skin, else the first that isn't the
	// head's or one of its features
	static Material SkinMaterial( Model model, string skin )
	{
		Material first = null;
		foreach ( var material in Shown( model, skin ) )
		{
			var name = material.Name.ToLowerInvariant();
			if ( name.Contains( "head" ) || name.Contains( "face" ) || IsFeature( name ) ) continue;
			if ( name.Contains( "body" ) || name.Contains( "skin" ) ) return material;
			if ( first is null ) first = material;
		}
		return first;
	}

	// The shown skin's materials, or all of the model's when it has no skins
	static IEnumerable<Material> Shown( Model model, string skin )
	{
		if ( skin != "" && model.MaterialGroupCount > 0 ) return model.GetMaterials( skin );
		return model.Materials;
	}

	static bool IsFeature( string name ) => name.Contains( "eye" ) || name.Contains( "mouth" ) || name.Contains( "teeth" ) || name.Contains( "tongue" );

	static string Digits( string text )
	{
		var digits = "";
		foreach ( var c in text )
			if ( c >= '0' && c <= '9' ) digits += c;
		return digits;
	}

	void RestoreBodyGroups( SkinnedModelRenderer body, PicassoLook look )
	{
		var released = new List<string>();
		foreach ( var group in _avatarBodyGroups.Keys )
			if ( look.BodyGroup( group ) < 0 ) released.Add( group );

		foreach ( var group in released )
		{
			body.SetBodyGroup( group, _avatarBodyGroups[group] );
			_avatarBodyGroups.Remove( group );
		}
	}
}
