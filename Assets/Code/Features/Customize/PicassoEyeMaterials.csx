/// <summary>
/// The eye materials looks need, shared by every body that wears a look (one per <see cref="PicassoLookSystem"/>):
/// - which models have eyes Customize can change (a material on the citizen eye shader, as every citizen and human head
///   has), found once per model;
/// - the eye material a body shows now: the shown head's own (each human head has its own, fitted to its mesh), among
///   the shown skin's materials;
/// - Picasso's own eye material for it (<c>shaders/picasso/picasso_eye.shader</c>: the citizen eye plus the white's
///   colour, a glow and the iris pattern), made once per head's material with that head's iris colour, pattern, pupil
///   and mesh fit copied over, so it fits as the head's own does. Null where the shader isn't here.
/// </summary>
public sealed class PicassoEyeMaterials
{
	public const string Shader = "shaders/picasso/picasso_eye.shader";
	// The stock eye shader's file name, as a material names its shader
	const string StockShader = "citizen_eye";
	// What Picasso's eye copies from the head's own: identity and mesh fit
	string[] _copied = new string[] { "g_vIrisColor", "g_flDetailSeed", "g_flPupilSize", "g_flIrisRadius", "g_vIrisCenter" };

	Dictionary<string, bool> _hasEyes = new Dictionary<string, bool>();
	// Built-in designs as frames, read once each (what animations blend into)
	Dictionary<string, PicassoEyeFrame> _designs = new Dictionary<string, PicassoEyeFrame>();

	/// <summary>Writes eye frames to attributes (shared: its names are made once).</summary>
	public PicassoEyeWriter Writer { get; private set; } = new PicassoEyeWriter();

	public PicassoEyeMaterials()
	{
		Writer.Paths = Paths;
	}

	/// <summary>Traced paths' pictures (stepped by the look system; the writer hands them to the shader).</summary>
	public PicassoEyePathTextures Paths { get; private set; } = new PicassoEyePathTextures();

	/// <summary>The built-in design called <paramref name="name"/> as a frame, read once; null when there is none.</summary>
	public PicassoEyeFrame DesignFrame( string name )
	{
		var key = (name ?? "").Trim().ToLowerInvariant();
		if ( key == "" ) return null;
		if ( _designs.ContainsKey( key ) ) return _designs[key];
		var eyes = PicassoEyeDesigns.Read( name );
		PicassoEyeFrame frame = null;
		if ( eyes is not null )
		{
			frame = new PicassoEyeFrame();
			frame.Load( eyes );
		}
		_designs[key] = frame;
		return frame;
	}
	Dictionary<string, Material> _made = new Dictionary<string, Material>();
	// The eye material last found, for the model, skin and head choice it was found for
	string _sourceFor = null;
	Material _source;

	/// <summary>Whether <paramref name="model"/> has eyes Customize can change (any material on the citizen eye shader).</summary>
	public bool HasEyes( Model model )
	{
		if ( model is null ) return false;
		var path = model.ResourcePath ?? "";
		if ( _hasEyes.ContainsKey( path ) ) return _hasEyes[path];
		var has = false;
		foreach ( var material in model.Materials )
			if ( IsEye( material ) ) has = true;
		_hasEyes[path] = has;
		return has;
	}

	static bool IsEye( Material material ) => material is not null && (material.ShaderName ?? "").ToLowerInvariant().Contains( StockShader );

	/// <summary>
	/// The eye material <paramref name="model"/> shows in skin <paramref name="skin"/> with head choice
	/// <paramref name="headChoice"/> ("male_head_01"; "" for none): the one in that head's folder, else the first.
	/// </summary>
	public Material SourceOf( Model model, string skin, string headChoice )
	{
		var key = (model.ResourcePath ?? "") + "|" + skin + "|" + headChoice;
		if ( key == _sourceFor ) return _source;
		_sourceFor = key;
		_source = null;

		// "male_head_01" lives in ".../citizen_human_malehead01/eyes_dark.vmat"
		var folder = headChoice == "" ? "" : "_" + headChoice.Replace( "_", "" ).ToLowerInvariant() + "/";
		IEnumerable<Material> materials = model.Materials;
		if ( skin != "" && model.MaterialGroupCount > 0 ) materials = model.GetMaterials( skin );
		foreach ( var material in materials )
		{
			if ( !IsEye( material ) ) continue;
			if ( folder != "" && (material.Name ?? "").ToLowerInvariant().Contains( folder ) )
			{
				_source = material;
				return _source;
			}
			if ( _source is null ) _source = material;
		}
		return _source;
	}

	/// <summary>Picasso's eye material standing in for <paramref name="source"/>, made once; null where its shader isn't here.</summary>
	public Material For( Material source )
	{
		if ( source is null ) return null;
		var key = source.Name ?? "";
		if ( _made.ContainsKey( key ) ) return _made[key];

		var made = PicassoShipped.Create( "picasso_eye_" + _made.Count, Shader );
		if ( made is not null )
			foreach ( var name in _copied ) made.Set( name, source.GetVector4( name ) );
		_made[key] = made;
		return made;
	}

	Material _hidden;
	bool _hiddenMade;

	/// <summary>
	/// Picasso's eye material set to draw nothing at all (<c>g_flPicassoHidden</c>, every pass): Eyes only and eye stills
	/// put it on the head ("face"), eye shadow ("eyeao") and body ("skin") slots, so only the eyes draw. Opaque with a
	/// discard, never translucent: a clear (translucent) material on any slot left the whole body, eyes included, drawn
	/// as nothing (r19 probe 11). Made once; null where the shader isn't here.
	/// </summary>
	public Material Hidden
	{
		get
		{
			if ( _hiddenMade ) return _hidden;
			_hiddenMade = true;
			_hidden = PicassoShipped.Create( "picasso_eye_hidden", Shader );
			if ( _hidden is not null ) _hidden.Set( "g_flPicassoHidden", 1f );
			return _hidden;
		}
	}
}
