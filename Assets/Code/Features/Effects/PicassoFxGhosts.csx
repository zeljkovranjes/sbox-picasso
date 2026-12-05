/// <summary>
/// Draws a ghost layer (<c>Ghost()</c> / <c>Afterimage()</c>): every <c>Every</c> seconds (only while moving when
/// <c>OnlyWhenMoving</c>) a still copy of the wearer's own body is left where it was, posed as it was, with its worn
/// cosmetics and (<c>WithWeapon</c>) the weapon held, and fades over the layer's <c>Lifetime</c>. The copies are drawn
/// with the shipped overlay shader (<c>materials/fx/picasso_fx_overlay.vmat</c>; the layer's <c>Shader</c> picks its
/// look: Default and Rim a rim glow, Dissolve, Glitter, Fire) in the layer's colour by its colour mode. A pool of at most
/// <c>Copies</c> (<see cref="PicassoFxCaps.GhostCopiesPerEffect"/>), made once each (another player's: in the
/// network's one heavy step of a frame), never networked or saved; the oldest is reused. Copies out are held to the
/// player's and everyone's totals, and the shader level of detail drops them (half at reduced, one at the lowest).
/// </summary>
public sealed class PicassoFxGhosts
{
	const string MaterialPath = "materials/fx/picasso_fx_overlay.vmat";
	// How bright a copy glows
	const float Glow = 2f;

	GameObject _root;
	Material _material;
	bool _shipped = true;
	List<GameObject> _objects = new List<GameObject>();
	List<SkinnedModelRenderer> _bodies = new List<SkinnedModelRenderer>();
	List<ModelRenderer> _weapons = new List<ModelRenderer>();
	// Each copy's cosmetics, PicassoFxCaps.OverlayCosmetics a copy, in one list
	List<SkinnedModelRenderer> _worn = new List<SkinnedModelRenderer>();
	float[] _born = new float[PicassoFxCaps.GhostCopiesPerEffect];
	// Where each copy was left (for Drift)
	Vector3[] _bornAt = new Vector3[PicassoFxCaps.GhostCopiesPerEffect];
	bool[] _out = new bool[PicassoFxCaps.GhostCopiesPerEffect];
	float _madeAt = -100f;

	public PicassoFxGhosts( GameObject root )
	{
		_root = root;
	}

	/// <summary>
	/// How fast the wearer moves when it only pretends to (a preview's stand-in, see <c>PicassoEffectRun.PreviewAll</c>),
	/// inches a second along the world; zero for a real body. Each copy then trails back from where it was left by this
	/// times its age, where a running body would have left it behind.
	/// </summary>
	public Vector3 Drift { get; set; }

	/// <summary>
	/// Moves the copies on at <paramref name="t"/> (the effect's clock) for <paramref name="layer"/> on
	/// <paramref name="body"/>: leaves a new one when it is time and <paramref name="shown"/>, at most
	/// <paramref name="most"/> showing. <paramref name="heavy"/> (another player's) gives the heavy step a new copy is
	/// made in, null for your own. Returns how many show.
	/// </summary>
	public int Draw( PicassoFxLayer layer, PicassoFxEffect effect, PicassoFxBody body, PicassoFxActor actor, bool shown, int most, PicassoAppearanceSystem heavy )
	{
		var t = effect.T;
		var life = layer.Lifetime;
		var renderer = body.Renderer;
		if ( !_shipped || renderer is null || !renderer.IsValid() || renderer.Model is null ) most = 0;

		// A new copy when it is time
		var wants = shown && most > 0 && layer.Shown > 0f && (!layer.OnlyWhenMoving || effect.Moving) && t - _madeAt >= layer.Every && !body.Holding;
		if ( wants )
		{
			var slot = Slot( Math.Min( layer.Copies, most ) );
			if ( slot >= _objects.Count && (heavy is null || heavy.TakeHeavy()) ) Make();
			if ( slot < _objects.Count && Snap( slot, renderer, actor, layer.WithWeapon ) )
			{
				_born[slot] = t;
				_bornAt[slot] = renderer.GameObject.WorldPosition;
				_out[slot] = true;
				_madeAt = t;
			}
		}

		// Each copy fades over its life; past the most allowed (the newest kept), it hides
		var colour = PicassoFxLook.Whole( layer, t );
		var look = layer.ShaderId == PicassoFxShaders.Default ? PicassoFxOverlay.Rim : Math.Max( 0, PicassoFxOverlay.LookOfShader( layer.ShaderId ) );
		var showing = 0;
		for ( int i = 0; i < _objects.Count; i++ )
		{
			var age = t - _born[i];
			var alive = _out[i] && age < life && age >= 0f;
			if ( !alive ) _out[i] = false;
			var visible = alive && Newer( i, most ) && layer.Shown > 0f && !layer.Off;
			var o = _objects[i];
			if ( o.Enabled != visible ) o.Enabled = visible;
			if ( !visible ) continue;
			showing++;
			if ( Drift != Vector3.Zero ) o.WorldPosition = _bornAt[i] - Drift * age;
			var fade = (1f - age / life) * colour.a * layer.LookBright;
			Look( _bodies[i], look, colour, fade );
			Look( _weapons[i], look, colour, fade );
			for ( int k = 0; k < PicassoFxCaps.OverlayCosmetics; k++ ) Look( _worn[i * PicassoFxCaps.OverlayCosmetics + k], look, colour, fade );
		}

		return showing;
	}

	// Whether copy i is among the newest `most` out
	bool Newer( int i, int most )
	{
		var newer = 0;
		for ( int k = 0; k < _objects.Count; k++ )
			if ( k != i && _out[k] && _born[k] > _born[i] ) newer++;
		return newer < most;
	}

	// The slot for a new copy: one not out, else the oldest of the first `most`
	int Slot( int most )
	{
		var count = Math.Min( _objects.Count, most );
		var oldest = -1;
		for ( int i = 0; i < count; i++ )
		{
			if ( !_out[i] ) return i;
			if ( oldest < 0 || _born[i] < _born[oldest] ) oldest = i;
		}
		return count < most ? _objects.Count : Math.Max( 0, oldest );
	}

	static void Look( ModelRenderer r, int look, Color colour, float amount )
	{
		if ( r is null || !r.IsValid() || !r.Enabled ) return;
		var a = r.Attributes;
		a.Set( "FxLook", look );
		a.Set( "FxColour", new Vector3( colour.r, colour.g, colour.b ) );
		a.Set( "FxAmount", Math.Clamp( amount, 0f, 1f ) );
		a.Set( "FxGlow", Glow );
		a.Set( "FxInflate", 0f );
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

	// One more copy in the pool: the body, its weapon, its cosmetics' places
	void Make()
	{
		if ( !HasMaterial( _root.Scene ) ) return;

		var o = new GameObject( _root, false, "Picasso afterimage" );
		o.NetworkMode = NetworkMode.Never;
		o.Flags = o.Flags | GameObjectFlags.NotSaved;
		var copy = o.Components.Create<SkinnedModelRenderer>();
		copy.UseAnimGraph = false;
		copy.MaterialOverride = _material;
		copy.RenderType = ModelRenderer.ShadowRenderType.Off;
		var weaponObject = new GameObject( o, true, "Picasso afterimage weapon" );
		var weapon = weaponObject.Components.Create<ModelRenderer>();
		weapon.MaterialOverride = _material;
		weapon.RenderType = ModelRenderer.ShadowRenderType.Off;
		weapon.Enabled = false;
		for ( int k = 0; k < PicassoFxCaps.OverlayCosmetics; k++ )
		{
			var worn = o.Components.Create<SkinnedModelRenderer>();
			worn.BoneMergeTarget = copy;
			worn.MaterialOverride = _material;
			worn.RenderType = ModelRenderer.ShadowRenderType.Off;
			worn.Enabled = false;
			_worn.Add( worn );
		}

		_objects.Add( o );
		_bodies.Add( copy );
		_weapons.Add( weapon );
	}

	// Poses copy `slot` as the body is now, where it is; false when it can't yet (its scene model isn't made)
	bool Snap( int slot, SkinnedModelRenderer body, PicassoFxActor actor, bool withWeapon )
	{
		var o = _objects[slot];
		var copy = _bodies[slot];
		if ( copy.Model != body.Model ) copy.Model = body.Model;
		o.WorldTransform = body.GameObject.WorldTransform;
		if ( !o.Enabled ) o.Enabled = true;
		var from = body.SceneModel;
		var to = copy.SceneModel;
		if ( from is null || to is null ) return false;
		var world = body.GameObject.WorldTransform;
		var bones = body.Model.BoneCount;
		for ( int i = 0; i < bones; i++ ) to.SetBoneOverride( i, world.ToLocal( from.GetBoneWorldTransform( i ) ) );

		// The cosmetics worn now
		var k = 0;
		foreach ( var worn in body.GameObject.Components.GetAll<SkinnedModelRenderer>( FindMode.EnabledInSelfAndDescendants ) )
		{
			if ( k >= PicassoFxCaps.OverlayCosmetics ) break;
			if ( worn == body || worn.BoneMergeTarget != body || worn.Model is null ) continue;
			var mine = _worn[slot * PicassoFxCaps.OverlayCosmetics + k];
			if ( mine.Model != worn.Model ) mine.Model = worn.Model;
			if ( !mine.Enabled ) mine.Enabled = true;
			k++;
		}
		for ( ; k < PicassoFxCaps.OverlayCosmetics; k++ )
		{
			var mine = _worn[slot * PicassoFxCaps.OverlayCosmetics + k];
			if ( mine.Enabled ) mine.Enabled = false;
		}

		// The weapon held, where it is
		var weapon = _weapons[slot];
		var held = withWeapon && actor.Held is not null && actor.Held.IsValid() && actor.Held.WeaponModel is not null ? actor.Held.WeaponModel.GameObject.Components.Get<ModelRenderer>() : null;
		if ( held is null || !held.IsValid() || held.Model is null )
		{
			if ( weapon.Enabled ) weapon.Enabled = false;
			return true;
		}

		if ( weapon.Model != held.Model ) weapon.Model = held.Model;
		weapon.GameObject.WorldTransform = held.GameObject.WorldTransform;
		if ( !weapon.Enabled ) weapon.Enabled = true;
		return true;
	}
}
