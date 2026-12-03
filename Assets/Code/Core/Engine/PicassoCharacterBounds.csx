/// <summary>
/// The box a character really fills in the world, for cameras that frame it (photo mode, the menu's home view,
/// Customize): its posed bones (so a body made taller or shorter by Customize's proportions, a scaled object, a pose
/// or an emote all count), padded by a limb's thickness and the skull above the highest bone, both grown with the
/// body; then every other drawn model on the character (cosmetics, a held weapon, pose props), each held to a
/// little beyond the body so a model whose own box lags its bones can't push the camera far away.
/// <see cref="Distance"/> then gives how far a camera stands back so the box fills a view.
/// </summary>
public static class PicassoCharacterBounds
{
	// A limb's half thickness round its bones, as a share of the model's height at rest
	const float LimbShare = 0.08f;
	// How far beyond the body (a share of its height) another model on it may reach
	const float ReachShare = 0.35f;
	const string ViewModelTag = "viewmodel";

	/// <summary>
	/// The world box of the character drawn as <paramref name="shown"/> (the body you see; a bone-merged stand-in's
	/// target is read through it). An empty box at its feet when it has no model.
	/// </summary>
	public static BBox Of( SkinnedModelRenderer shown )
	{
		if ( shown is null || !shown.IsValid() ) return new BBox( Vector3.Zero, Vector3.Zero );
		var model = shown.Model;
		var posed = shown.SceneModel;
		BBox box;
		if ( model is null || posed is null || model.BoneCount < 2 ) box = shown.Bounds;
		else box = OfBones( shown, model, posed );
		var height = MathF.Max( box.Size.z, 1f );
		var reach = height * ReachShare;
		var outer = new BBox( box.Mins - new Vector3( reach, reach, reach ), box.Maxs + new Vector3( reach, reach, reach ) );
		var mins = box.Mins;
		var maxs = box.Maxs;
		foreach ( var renderer in shown.GameObject.Root.GetComponentsInChildren<ModelRenderer>( false ) )
		{
			if ( renderer == shown || renderer.Model is null || !renderer.RenderOptions.Game || renderer.Tags.Has( ViewModelTag ) ) continue;
			var own = renderer.Bounds;
			if ( own.Size.Length < 0.01f ) continue;
			mins = new Vector3( MathF.Min( mins.x, MathF.Max( own.Mins.x, outer.Mins.x ) ), MathF.Min( mins.y, MathF.Max( own.Mins.y, outer.Mins.y ) ), MathF.Min( mins.z, MathF.Max( own.Mins.z, outer.Mins.z ) ) );
			maxs = new Vector3( MathF.Max( maxs.x, MathF.Min( own.Maxs.x, outer.Maxs.x ) ), MathF.Max( maxs.y, MathF.Min( own.Maxs.y, outer.Maxs.y ) ), MathF.Max( maxs.z, MathF.Min( own.Maxs.z, outer.Maxs.z ) ) );
		}
		return new BBox( mins, maxs );
	}

	// The posed bones' box, padded: the body's growth is how much longer its bones are than at rest
	static BBox OfBones( SkinnedModelRenderer shown, Model model, SceneModel posed )
	{
		var count = model.BoneCount;
		var mins = new Vector3( float.MaxValue, float.MaxValue, float.MaxValue );
		var maxs = new Vector3( float.MinValue, float.MinValue, float.MinValue );
		var lengthNow = 0f;
		var lengthRest = 0f;
		var highestRest = float.MinValue;
		for ( int b = 0; b < count; b++ )
		{
			var at = posed.GetBoneWorldTransform( b ).Position;
			mins = new Vector3( MathF.Min( mins.x, at.x ), MathF.Min( mins.y, at.y ), MathF.Min( mins.z, at.z ) );
			maxs = new Vector3( MathF.Max( maxs.x, at.x ), MathF.Max( maxs.y, at.y ), MathF.Max( maxs.z, at.z ) );
			var rest = model.GetBoneTransform( b ).Position;
			highestRest = MathF.Max( highestRest, rest.z );
			var parent = model.GetBoneParent( b );
			if ( parent < 0 ) continue;
			lengthNow += (at - posed.GetBoneWorldTransform( parent ).Position).Length;
			lengthRest += (rest - model.GetBoneTransform( parent ).Position).Length;
		}
		var growth = lengthRest > 0.01f ? lengthNow / lengthRest : MathF.Abs( shown.WorldScale.z );
		var restHeight = MathF.Max( model.Bounds.Size.z, 1f );
		var limb = restHeight * LimbShare * growth;
		var skull = MathF.Max( model.Bounds.Maxs.z - highestRest, 0f ) * growth;
		return new BBox( mins - new Vector3( limb, limb, limb ), maxs + new Vector3( limb, limb, MathF.Max( limb, skull ) ) );
	}

	/// <summary>
	/// How far from the box's middle a camera turned <paramref name="view"/> stands so the whole box is inside
	/// <paramref name="fill"/> of a view with half tangents <paramref name="tangents"/>
	/// (<see cref="PicassoFraming.HalfTangents"/>).
	/// </summary>
	public static float Distance( BBox box, Rotation view, float[] tangents, float fill )
	{
		var centre = box.Center;
		var offsets = new float[24];
		for ( int c = 0; c < 8; c++ )
		{
			var corner = new Vector3( (c & 1) == 0 ? box.Mins.x : box.Maxs.x, (c & 2) == 0 ? box.Mins.y : box.Maxs.y, (c & 4) == 0 ? box.Mins.z : box.Maxs.z );
			var offset = corner - centre;
			offsets[c * 3] = Vector3.Dot( offset, view.Right );
			offsets[c * 3 + 1] = Vector3.Dot( offset, view.Up );
			offsets[c * 3 + 2] = Vector3.Dot( offset, view.Forward );
		}
		return PicassoFraming.Distance( offsets, tangents[0], tangents[1], fill );
	}
}
