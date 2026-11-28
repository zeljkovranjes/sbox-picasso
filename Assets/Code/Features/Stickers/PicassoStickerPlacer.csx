/// <summary>
/// Between the world and a model's own space, for stickers: where a ray lands (through Paint's hit testing of the body,
/// cosmetics and the held weapon) as a point and normal in that model's space, and back. A rigid model is its
/// transform; a bending one (body, clothes) goes through the bone nearest the point, posed and in the bind pose, as
/// Paint binds vertices (near bent joints this lands a little off).
/// </summary>
public sealed class PicassoStickerPlacer
{
	/// <summary>Where <paramref name="ray"/> first meets your body, a cosmetic or the held weapon; null for nothing.</summary>
	public PicassoStickerHit Hit( Scene scene, Ray ray )
	{
		var paint = scene.GetSystem<PicassoBodyPaintSystem>();
		var hit = paint is null ? null : paint.HitRay( ray );
		if ( hit is null ) return null;
		var watch = scene.GetSystem<PicassoCharacterWatch>();
		var result = new PicassoStickerHit();
		result.Position = hit.Position;
		result.Normal = hit.Normal.Normal;
		result.Distance = hit.Distance;
		result.Title = hit.Title;
		ModelRenderer renderer = null;
		if ( hit.Kind == PicassoPaintTarget.Weapon )
		{
			renderer = PicassoStickerSystem.WorldModelOf( watch.Weapon );
			result.Target = PicassoStickerPlacement.TargetWeapon;
			result.Key = renderer is not null && renderer.Model is not null ? renderer.Model.ResourcePath ?? "" : hit.Item;
		}
		else if ( hit.Kind == PicassoPaintTarget.Cosmetic )
		{
			result.Target = PicassoStickerPlacement.TargetCosmetic;
			result.Key = hit.Item;
			renderer = Cosmetic( watch.Body, hit.Item, hit.Position );
		}
		else
		{
			result.Target = PicassoStickerPlacement.TargetBody;
			result.Key = "";
			result.Title = "Body";
			renderer = watch.Body;
		}

		if ( renderer is null || !renderer.IsValid() || renderer.Model is null ) return null;
		result.ModelPosition = ToModel( renderer, hit.Position );
		result.ModelNormal = NormalToModel( renderer, hit.Position, result.Normal );
		return result;
	}

	/// <summary>The renderer on <paramref name="body"/> drawing a cosmetic (clothing or model path), nearest the point.</summary>
	public static ModelRenderer Cosmetic( SkinnedModelRenderer body, string key, Vector3 near )
	{
		if ( body is null || !body.IsValid() ) return null;
		var model = ModelPathOf( key );
		ModelRenderer best = null;
		var bestDistance = float.MaxValue;
		foreach ( var renderer in body.GameObject.GetComponentsInChildren<SkinnedModelRenderer>( true ) )
		{
			if ( renderer.Model is null || !PicassoStickerWearer.SamePath( renderer.Model.ResourcePath ?? "", model ) ) continue;
			if ( renderer.GameObject.Name.StartsWith( PicassoStickerOverlay.HolderName ) ) continue;
			var d = renderer.Bounds.Center.Distance( near );
			if ( d < bestDistance )
			{
				bestDistance = d;
				best = renderer;
			}
		}

		return best;
	}

	/// <summary>A model path from a cosmetic key: a .clothing path through its clothing.</summary>
	public static string ModelPathOf( string key )
	{
		key = key ?? "";
		if ( !key.EndsWith( ".clothing" ) ) return key;
		var clothing = GameResource.Load<Clothing>( key );
		return clothing is null ? "" : clothing.Model ?? "";
	}

	/// <summary>A world point in the model's own space.</summary>
	public static Vector3 ToModel( ModelRenderer renderer, Vector3 world )
	{
		var skinned = renderer as SkinnedModelRenderer;
		var bone = skinned is null ? -1 : NearestBone( skinned, world );
		if ( bone < 0 ) return renderer.WorldTransform.PointToLocal( world );
		var posed = Posed( skinned, bone );
		var bind = skinned.Model.GetBoneTransform( bone );
		return bind.PointToWorld( posed.PointToLocal( world ) );
	}

	/// <summary>A world direction at a point, in the model's own space.</summary>
	public static Vector3 NormalToModel( ModelRenderer renderer, Vector3 world, Vector3 normal )
	{
		var skinned = renderer as SkinnedModelRenderer;
		var bone = skinned is null ? -1 : NearestBone( skinned, world );
		if ( bone < 0 ) return ( renderer.WorldRotation.Inverse * normal ).Normal;
		var posed = Posed( skinned, bone );
		var bind = skinned.Model.GetBoneTransform( bone );
		return ( bind.Rotation * ( posed.Rotation.Inverse * normal ) ).Normal;
	}

	// A bone as the body draws this frame: its pose in the model's space put through the renderer's transform (a body
	// moved after it was animated, like a view model, has a scene model a frame behind until the engine catches it up)
	static Transform Posed( SkinnedModelRenderer skinned, int bone )
	{
		var model = skinned.SceneModel;
		return skinned.WorldTransform.ToWorld( model.Transform.ToLocal( model.GetBoneWorldTransform( bone ) ) );
	}

	/// <summary>A point in the model's own space, in the world as the model stands now.</summary>
	public static Vector3 ToWorld( ModelRenderer renderer, Vector3 model )
	{
		var skinned = renderer as SkinnedModelRenderer;
		var bone = skinned is null ? -1 : NearestBindBone( skinned, model );
		if ( bone < 0 ) return renderer.WorldTransform.PointToWorld( model );
		var posed = Posed( skinned, bone );
		var bind = skinned.Model.GetBoneTransform( bone );
		return posed.PointToWorld( bind.PointToLocal( model ) );
	}

	/// <summary>A direction in the model's own space, in the world as the model stands now.</summary>
	public static Vector3 NormalToWorld( ModelRenderer renderer, Vector3 model, Vector3 normal )
	{
		var skinned = renderer as SkinnedModelRenderer;
		var bone = skinned is null ? -1 : NearestBindBone( skinned, model );
		if ( bone < 0 ) return ( renderer.WorldRotation * normal ).Normal;
		var posed = Posed( skinned, bone );
		var bind = skinned.Model.GetBoneTransform( bone );
		return ( posed.Rotation * ( bind.Rotation.Inverse * normal ) ).Normal;
	}

	static int NearestBone( SkinnedModelRenderer renderer, Vector3 world )
	{
		var model = renderer.Model;
		if ( model is null || model.BoneCount == 0 || renderer.SceneModel is null ) return -1;
		var best = -1;
		var bestDistance = float.MaxValue;
		for ( var i = 0; i < model.BoneCount; i++ )
		{
			var d = renderer.SceneModel.GetBoneWorldTransform( i ).Position.DistanceSquared( world );
			if ( d < bestDistance )
			{
				bestDistance = d;
				best = i;
			}
		}

		return best;
	}

	static int NearestBindBone( SkinnedModelRenderer renderer, Vector3 model )
	{
		var m = renderer.Model;
		if ( m is null || m.BoneCount == 0 || renderer.SceneModel is null ) return -1;
		var best = -1;
		var bestDistance = float.MaxValue;
		for ( var i = 0; i < m.BoneCount; i++ )
		{
			var d = m.GetBoneTransform( i ).Position.DistanceSquared( model );
			if ( d < bestDistance )
			{
				bestDistance = d;
				best = i;
			}
		}

		return best;
	}
}
