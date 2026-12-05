/// <summary>
/// Draws an effect's body overlay (<c>Body.Overlay = "hologram";</c>, <see cref="PicassoFxOverlay"/>) over its wearer:
/// a bone-merged copy of the body, and of up to <see cref="PicassoFxCaps.OverlayCosmetics"/> of its cosmetics when the
/// overlay covers them, drawn with the shipped stock shader <c>materials/fx/picasso_fx_overlay.vmat</c> (no framebuffer
/// copy) a little outside the skin. Local only, never networked or saved, under the body so the first-person camera
/// leaves it out with the body. The copies are made once (another player's: in the network's one heavy step of a
/// frame) and kept while the effect runs; each frame only their attributes change. One a player (the run that asked
/// first), every other player's held to <see cref="PicassoFxCaps.RemoteOverlays"/> together.
/// </summary>
public sealed class PicassoFxBodyOverlay
{
	const string MaterialPath = "materials/fx/picasso_fx_overlay.vmat";

	GameObject _root;
	SkinnedModelRenderer _body;
	List<SkinnedModelRenderer> _copies = new List<SkinnedModelRenderer>();
	Material _material;
	bool _shipped = true;
	bool _cosmetics;
	int _lod = -1;

	/// <summary>
	/// Draws <paramref name="overlay"/> on <paramref name="body"/> this frame (<paramref name="drawn"/> false hides it);
	/// <paramref name="heavy"/> (another player's) gives the heavy step its copies are made in, null for your own.
	/// </summary>
	public void Draw( SkinnedModelRenderer body, PicassoFxOverlay overlay, bool drawn, PicassoAppearanceSystem heavy )
	{
		if ( !drawn || !_shipped || !HasMaterial( body.Scene ) )
		{
			Hide();
			return;
		}

		if ( body != _body || !_root.IsValid() || _cosmetics != overlay.Cosmetics )
		{
			if ( heavy is not null && !heavy.TakeHeavy() )
			{
				Hide();
				return;
			}
			Make( body, overlay.Cosmetics );
		}

		if ( !_root.Enabled ) _root.Enabled = true;
		var lods = body.Scene.GetSystem<PicassoShaderLodSystem>();
		var c = overlay.Colour;
		var inflate = Math.Clamp( PicassoFxOverlay.Inflate, 0f, PicassoFxCaps.OverlayMostInflate );
		for ( int i = 0; i < _copies.Count; i++ )
		{
			var copy = _copies[i];
			if ( !copy.IsValid() ) continue;
			var a = copy.Attributes;
			a.Set( "FxLook", overlay.Look );
			a.Set( "FxColour", new Vector3( c.r, c.g, c.b ) );
			a.Set( "FxAmount", overlay.Shown );
			a.Set( "FxGlow", Math.Clamp( PicassoFxOverlay.Glow, 0f, PicassoFxCaps.MostGlow ) );
			a.Set( "FxInflate", inflate );
			if ( lods is not null ) _lod = lods.Keep( copy, i == 0 ? _lod : -1 );
		}
	}

	// The copies: the body, then its bone-merged cosmetics
	void Make( SkinnedModelRenderer body, bool cosmetics )
	{
		Remove();
		_body = body;
		_cosmetics = cosmetics;
		_root = new GameObject( body.GameObject, true, "Picasso body overlay" );
		_root.NetworkMode = NetworkMode.Never;
		_root.Flags = _root.Flags | GameObjectFlags.NotSaved;
		Copy( body );
		if ( !cosmetics ) return;
		foreach ( var worn in body.GameObject.Components.GetAll<SkinnedModelRenderer>( FindMode.EnabledInSelfAndDescendants ) )
		{
			if ( _copies.Count > PicassoFxCaps.OverlayCosmetics ) break;
			if ( worn == body || worn.BoneMergeTarget != body || worn.Model is null ) continue;
			Copy( worn );
		}
	}

	void Copy( SkinnedModelRenderer from )
	{
		var copy = _root.Components.Create<SkinnedModelRenderer>();
		copy.Model = from.Model;
		copy.BoneMergeTarget = _body;
		copy.MaterialOverride = _material;
		copy.RenderType = ModelRenderer.ShadowRenderType.Off;
		_copies.Add( copy );
	}

	// The material's copy, made once the effects system has loaded it (PicassoFxResources); false while it loads, and
	// for good when this game hasn't got it
	bool HasMaterial( Scene scene )
	{
		if ( _material is not null ) return true;
		var effects = scene.GetSystem<PicassoEffectsSystem>();
		if ( effects is null ) return false;
		var loaded = effects.Files.MaterialAt( MaterialPath );
		if ( !effects.Files.Loaded( MaterialPath ) ) return false;
		_material = PicassoShipped.CopyOf( loaded );
		_shipped = _material is not null;
		return _shipped;
	}

	/// <summary>Hides the copies (kept for when it shows again).</summary>
	public void Hide()
	{
		if ( _root.IsValid() && _root.Enabled ) _root.Enabled = false;
	}

	/// <summary>Removes the copies.</summary>
	public void Remove()
	{
		if ( _root.IsValid() ) _root.Destroy();
		_root = null;
		_copies.Clear();
		_lod = -1;
	}
}
