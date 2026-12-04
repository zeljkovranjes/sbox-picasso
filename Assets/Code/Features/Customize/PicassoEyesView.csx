/// <summary>
/// "Eyes only" or "Eyes and body" while you work on your eyes (Customize's Eyes part, Paint's eye painting): Eyes only
/// draws your body's eyes and nothing else, for this machine's view only.
/// - Your body: its skin, face and eye shadow slots wear a material that draws nothing (your look's wearer does it, see
///   <see cref="PicassoEyesWear"/> and <see cref="PicassoEyeMaterials.Hidden"/>), so only the eyes of it draw. A human
///   head's mouth and a female head's lashes have materials no slot reaches: they still draw.
/// - Everything else under your player (clothing, cosmetics, paint copies, the weapon) and every effect: their scene
///   objects stop drawing (models: <c>SceneObject.RenderingEnabled</c>; sprites, particles and the like:
///   <c>RenderOptions.Game</c>), never their body's own RenderOptions, tags or anything networked. Objects named
///   "Picasso eye…" (Paint's eye paint) and what is under them keep drawing.
/// Make one, call <see cref="Show"/> every frame while the view applies (it looks for new renderers twice a second,
/// and lets everything go by itself on another body or model), and <see cref="Restore"/> when you leave, close or
/// are deleted. Your look's system lets it go too when it stops being kept up for a second.
/// </summary>
public sealed class PicassoEyesView
{
	const string KeptPrefix = "Picasso eye";
	const string EffectPrefix = "Picasso effect";
	const float RescanSeconds = 0.5f;

	SkinnedModelRenderer _body;
	Model _model;
	float _scannedAt = -100f;
	// What this view stopped drawing, to draw again
	List<ModelRenderer> _models = new List<ModelRenderer>();
	List<Renderer> _others = new List<Renderer>();

	/// <summary>Whether the view last shown is Eyes only.</summary>
	public bool EyesOnly { get; private set; }

	/// <summary>The body it keeps to its eyes, or null.</summary>
	public SkinnedModelRenderer Body => _body;

	/// <summary>Whether <paramref name="body"/>'s model has eyes the view (and Customize) can work on.</summary>
	public static bool Supports( SkinnedModelRenderer body )
	{
		if ( body is null || !body.IsValid() || body.Model is null ) return false;
		var looks = Game.ActiveScene?.GetSystem<PicassoLookSystem>();
		return looks is not null && looks.HasEyes( body.Model );
	}

	/// <summary>
	/// Shows <paramref name="body"/> as asked this frame: <paramref name="eyesOnly"/> its eyes alone, else everything
	/// as normal (as <see cref="Restore"/>). Call every frame while the view applies.
	/// </summary>
	public void Show( SkinnedModelRenderer body, bool eyesOnly )
	{
		if ( body != _body || (body is not null && body.Model != _model) ) Restore();
		if ( !eyesOnly || !Supports( body ) )
		{
			Restore();
			return;
		}

		_body = body;
		_model = body.Model;
		EyesOnly = true;
		var looks = Game.ActiveScene.GetSystem<PicassoLookSystem>();
		looks.KeepEyesView( this );

		if ( RealTime.Now - _scannedAt > RescanSeconds ) Scan( body );
		// A scene object made again (a model change on a garment) draws again: off once more
		for ( int i = 0; i < _models.Count; i++ )
		{
			var renderer = _models[i];
			if ( renderer.IsValid() && renderer.SceneObject is not null && renderer.SceneObject.RenderingEnabled ) renderer.SceneObject.RenderingEnabled = false;
		}
	}

	// Stops drawing what is new under the player and in the effects
	void Scan( SkinnedModelRenderer body )
	{
		_scannedAt = RealTime.Now;
		var root = body.GameObject.Root;
		if ( root is null || !root.IsValid() ) root = body.GameObject;
		Hide( root, body );

		foreach ( var child in body.Scene.Children )
			if ( child is not null && child.IsValid() && child.Name.StartsWith( EffectPrefix ) ) Hide( child, body );
	}

	void Hide( GameObject root, SkinnedModelRenderer body )
	{
		foreach ( var renderer in root.GetComponentsInChildren<Renderer>( false, true ) )
		{
			if ( renderer == body || Kept( renderer.GameObject, root ) ) continue;
			var model = renderer as ModelRenderer;
			if ( model is not null )
			{
				var scene = model.SceneObject;
				if ( scene is null || !scene.RenderingEnabled || _models.Contains( model ) ) continue;
				scene.RenderingEnabled = false;
				_models.Add( model );
				continue;
			}
			if ( !renderer.RenderOptions.Game || _others.Contains( renderer ) ) continue;
			renderer.RenderOptions.Game = false;
			_others.Add( renderer );
		}
	}

	// Whether an object (or one above it, up to the root searched) is one Paint keeps drawing: its eye paint
	static bool Kept( GameObject at, GameObject root )
	{
		for ( var o = at; o is not null && o.IsValid(); o = o.Parent )
		{
			if ( o.Name.StartsWith( KeptPrefix ) ) return true;
			if ( o == root ) break;
		}
		return false;
	}

	/// <summary>Everything draws again, and the body wears its whole look. Safe to call twice.</summary>
	public void Restore()
	{
		for ( int i = 0; i < _models.Count; i++ )
		{
			var renderer = _models[i];
			if ( renderer.IsValid() && renderer.SceneObject is not null ) renderer.SceneObject.RenderingEnabled = true;
		}
		for ( int i = 0; i < _others.Count; i++ )
			if ( _others[i].IsValid() ) _others[i].RenderOptions.Game = true;
		_models.Clear();
		_others.Clear();

		var looks = Game.ActiveScene?.GetSystem<PicassoLookSystem>();
		if ( looks is not null && looks.EyesView == this ) looks.KeepEyesView( null );
		EyesOnly = false;
		_body = null;
		_model = null;
		_scannedAt = -100f;
	}
}
