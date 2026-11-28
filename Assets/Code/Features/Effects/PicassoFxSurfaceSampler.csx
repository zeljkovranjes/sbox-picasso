/// <summary>
/// One run's <see cref="PicassoFxSurfacePort"/>: picks points on its wearer's own body, the cosmetics bone-merged onto
/// it, and the weapon they hold, posed as they stand now (each point by its bone's transform this frame). Which
/// renderers those are is looked at again once a second (<see cref="PicassoFxCaps.SurfaceRefreshSeconds"/>); a model
/// not sampled yet is sampled when the run may (yours at once, another player's on the frame's heavy step).
/// Only ever the wearer's own renderers.
/// </summary>
public sealed class PicassoFxSurfaceSampler : PicassoFxSurfacePort
{
	const int MostCosmetics = 16;

	PicassoFxSurfaceSets _sets;
	SkinnedModelRenderer _body;
	PicassoFxSurfaceSet _bodySet;
	List<SkinnedModelRenderer> _cosmetics = new List<SkinnedModelRenderer>();
	List<PicassoFxSurfaceSet> _cosmeticSets = new List<PicassoFxSurfaceSet>();
	ModelRenderer _weapon;
	PicassoFxSurfaceSet _weaponSet;
	float _lookedAt = -1000f;

	public PicassoFxSurfaceSampler( PicassoFxSurfaceSets sets )
	{
		_sets = sets;
	}

	/// <summary>
	/// Points it at <paramref name="actor"/>'s body this frame; looks for its cosmetics and weapon again when a second
	/// has passed. <paramref name="mayBuild"/>: whether a model not sampled yet may be sampled now (a heavy step).
	/// </summary>
	public void Use( PicassoFxActor actor, SkinnedModelRenderer body, bool mayBuild )
	{
		var now = Time.Now;
		var stale = now - _lookedAt >= PicassoFxCaps.SurfaceRefreshSeconds || now < _lookedAt;
		if ( body != _body || stale )
		{
			_lookedAt = now;
			_body = body;
			_bodySet = null;
			_cosmetics.Clear();
			_cosmeticSets.Clear();
			_weapon = null;
			_weaponSet = null;
			if ( body.IsValid() )
			{
				foreach ( var r in body.GameObject.Components.GetAll<SkinnedModelRenderer>( FindMode.EnabledInSelfAndDescendants ) )
				{
					if ( r == body || r.BoneMergeTarget != body || r.Model is null || _cosmetics.Count >= MostCosmetics ) continue;
					_cosmetics.Add( r );
					_cosmeticSets.Add( null );
				}
			}
			var held = actor.Held;
			if ( held is not null && held.IsValid() && held.WeaponModel is not null && held.WeaponModel.IsValid() ) _weapon = held.WeaponModel.GameObject.Components.Get<ModelRenderer>( FindMode.EnabledInSelfAndDescendants );
		}

		// One model sampled a call at most
		_built = false;
		if ( _bodySet is null && _body.IsValid() ) _bodySet = Take( _body.Model, mayBuild, true );
		for ( int i = 0; i < _cosmetics.Count; i++ ) if ( _cosmeticSets[i] is null && _cosmetics[i].IsValid() ) _cosmeticSets[i] = Take( _cosmetics[i].Model, mayBuild, true );
		if ( _weaponSet is null && _weapon.IsValid() ) _weaponSet = Take( _weapon.Model, mayBuild, _weapon is SkinnedModelRenderer );
	}

	bool _built;

	PicassoFxSurfaceSet Take( Model model, bool mayBuild, bool boned )
	{
		if ( _sets.Has( model, boned ) ) return _sets.Of( model, false, boned );
		if ( !mayBuild || _built ) return null;
		_built = true;
		return _sets.Of( model, true, boned );
	}

	/// <summary>Whether a sampled model hasn't been sampled yet (the run asks for a heavy step).</summary>
	public bool Wants
	{
		get
		{
			if ( _bodySet is null && _body.IsValid() ) return true;
			for ( int i = 0; i < _cosmetics.Count; i++ ) if ( _cosmeticSets[i] is null ) return true;
			return _weaponSet is null && _weapon.IsValid();
		}
	}

	public override bool Pick( int which, float u, float v )
	{
		if ( which == Body ) return From( _body, _bodySet, v );
		if ( which == Weapon ) return From( _weapon, _weaponSet, v );
		if ( _cosmetics.Count == 0 ) return false;
		var i = Math.Clamp( (int)(u * _cosmetics.Count), 0, _cosmetics.Count - 1 );
		return From( _cosmetics[i], _cosmeticSets[i], v );
	}

	bool From( ModelRenderer r, PicassoFxSurfaceSet set, float v )
	{
		if ( set is null || set.Count == 0 || !r.IsValid() ) return false;
		var k = Math.Clamp( (int)(v * set.Count), 0, set.Count - 1 );
		var bone = set.Bone[k];
		var skinned = r as SkinnedModelRenderer;
		// A bone-merged cosmetic's own scene model is posed with the body's bones. Each branch keeps its own Transform
		// local, never reassigned: Breen keeps a reassigned Transform on the heap
		var model = skinned is null ? null : skinned.SceneModel;
		if ( bone >= 0 && model is not null )
		{
			var posed = model.GetBoneWorldTransform( bone );
			return Put( posed.Position + posed.Rotation * (set.Local[k] * posed.Scale), posed.Rotation * set.Out[k] );
		}
		var whole = r.WorldTransform;
		return Put( whole.PointToWorld( set.Local[k] ), whole.Rotation * set.Out[k] );
	}

	bool Put( Vector3 at, Vector3 normal )
	{
		if ( !PicassoFxCaps.Finite( at ) ) return false;
		X = at.x;
		Y = at.y;
		Z = at.z;
		NX = normal.x;
		NY = normal.y;
		NZ = normal.z;
		return true;
	}
}
