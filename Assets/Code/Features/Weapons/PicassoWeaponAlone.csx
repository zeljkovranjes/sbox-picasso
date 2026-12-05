/// <summary>
/// The weapon alone while you work on it (the Weapons window, owner's request 2026-12-05): of everything under your
/// player only the held weapon's world model draws, with its skin parts, paint, props and stickers (all hang under it);
/// your body, the hands holding it, clothing, the rest and your effects (but the weapon's own) stop drawing on this
/// machine. It turns only their scene objects' drawing off (<c>SceneObject.RenderingEnabled</c>; sprites, particles
/// and the like: <c>RenderOptions.Game</c>), never tags, render options of models or anything networked, and gives back
/// exactly what it hid. The world model
/// stays the one the window picks parts on, places props and stickers on and paints. Call <see cref="Show"/> every
/// frame while it applies (it looks for new renderers twice a second, and starts over on another weapon), and
/// <see cref="Restore"/> when the window closes.
/// </summary>
public sealed class PicassoWeaponAlone
{
	const float RescanSeconds = 0.5f;
	const string EffectPrefix = "Picasso effect";

	GameObject _root;
	GameObject _weapon;
	float _scannedAt = -100f;
	// What it stopped drawing, to draw again
	List<ModelRenderer> _models = new List<ModelRenderer>();
	List<Renderer> _others = new List<Renderer>();

	/// <summary>The held weapon's renderer shown alone now, or null (nothing hidden).</summary>
	public ModelRenderer Weapon { get; private set; }

	/// <summary>
	/// Shows only <paramref name="weapon"/> (the held world model object, drawn by <paramref name="renderer"/>) of
	/// everything under <paramref name="player"/>; any of them null: everything as normal (as <see cref="Restore"/>).
	/// </summary>
	public void Show( PlayerController player, GameObject weapon, ModelRenderer renderer )
	{
		var root = player is null || !player.IsValid() ? null : player.GameObject;
		if ( root is null || weapon is null || !weapon.IsValid() || renderer is null || !renderer.IsValid() || !weapon.IsAncestor( root ) )
		{
			Restore();
			return;
		}
		if ( root != _root || weapon != _weapon ) Restore();
		_root = root;
		_weapon = weapon;
		Weapon = renderer;

		var now = RealTime.Now;
		if ( now - _scannedAt >= RescanSeconds || now < _scannedAt ) Scan();
		// A scene object made again (a model change on a garment) draws again: off once more
		for ( int i = 0; i < _models.Count; i++ )
		{
			var model = _models[i];
			if ( model.IsValid() && model.SceneObject is not null && model.SceneObject.RenderingEnabled ) model.SceneObject.RenderingEnabled = false;
		}
	}

	// Stops drawing what is new under the player (the weapon and what hangs under it aside) and in your effects (the
	// weapon's own aside)
	void Scan()
	{
		_scannedAt = RealTime.Now;
		Hide( _root );
		var scene = _root.Scene;
		var effects = scene is null ? null : scene.GetSystem<PicassoEffectsSystem>();
		if ( scene is null ) return;
		foreach ( var child in scene.Children )
			if ( child is not null && child.IsValid() && child.Name.StartsWith( EffectPrefix ) && (effects is null || !effects.IsWeaponEffect( child )) ) Hide( child );
	}

	void Hide( GameObject top )
	{
		foreach ( var renderer in top.GetComponentsInChildren<Renderer>( false, true ) )
		{
			if ( !renderer.IsValid() || renderer.GameObject.IsAncestor( _weapon ) ) continue;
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

	/// <summary>Everything draws again. Safe to call twice.</summary>
	public void Restore()
	{
		for ( int i = 0; i < _models.Count; i++ )
		{
			var model = _models[i];
			if ( model.IsValid() && model.SceneObject is not null ) model.SceneObject.RenderingEnabled = true;
		}
		for ( int i = 0; i < _others.Count; i++ )
			if ( _others[i].IsValid() ) _others[i].RenderOptions.Game = true;
		_models.Clear();
		_others.Clear();
		_root = null;
		_weapon = null;
		Weapon = null;
		_scannedAt = -100f;
	}
}
