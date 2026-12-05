/// <summary>
/// What a click on your character in the Effects stage writes: the picked layer's (or the whole effect's) joint and
/// offset (forward, left, up inches), in one change.
/// - A click on a joint's ring puts it on that joint itself: no offset of its own. An offset is measured from its
///   joint, so one kept from another joint lands somewhere else entirely (the owner's devil horns, dragged up from his
///   right hand with the gizmo, kept 24 inches up when a double-click on the crown brought them back, and floated
///   over his head).
/// - A click on a limb puts it at that spot: the joint it hangs from and the offset there.
/// - Moving the whole effect keeps the layers with a joint of their own where they were: the effect's offset adds to
///   every layer's, so theirs takes the difference (held to <see cref="PicassoFxLayer.MaxOffset"/>). Layers on the
///   effect's joint go with it.
/// Fields the code decides are left as they are.
/// </summary>
public static class PicassoEffectPlacing
{
	/// <summary><paramref name="source"/> with <paramref name="owner"/> (a layer, or the whole effect) on <paramref name="joint"/> itself (a script name, "Crown").</summary>
	public static string OnJoint( string source, string owner, string joint ) => At( source, owner, joint, 0f, 0f, 0f );

	/// <summary><paramref name="source"/> with <paramref name="owner"/> on <paramref name="joint"/>, <paramref name="forward"/>, <paramref name="left"/>, <paramref name="up"/> inches from it.</summary>
	public static string At( string source, string owner, string joint, float forward, float left, float up )
	{
		source = source ?? "";
		var effect = owner == PicassoEffectRecipe.EffectOwner;
		var recipe = PicassoEffectRecipe.Read( source );
		var before = OffsetOf( recipe, PicassoEffectRecipe.EffectOwner );

		var jointSet = recipe.Field( owner, "Joint" );
		var written = PicassoEffectRecipe.Set( source, owner, "Joint", effect && joint == "Chest" && (jointSet is null || jointSet.Start < 0) ? null : PicassoEffectRecipe.Choice( "Joint", joint ) );
		written = PicassoEffectRecipe.Set( written, owner, "Offset", OffsetCode( forward, left, up ) );
		if ( !effect || before is null ) return written;

		// The layers on joints of their own keep their places: what the effect's offset lost, theirs gains
		var after = OffsetOf( PicassoEffectRecipe.Read( written ), PicassoEffectRecipe.EffectOwner );
		if ( after is null ) return written;
		var dx = before[0] - after[0];
		var dy = before[1] - after[1];
		var dz = before[2] - after[2];
		if ( MathF.Abs( dx ) < 0.001f && MathF.Abs( dy ) < 0.001f && MathF.Abs( dz ) < 0.001f ) return written;
		foreach ( var layer in recipe.Layers )
		{
			var own = layer.Field( "Joint" );
			if ( own is null || own.Start < 0 ) continue;
			var offset = OffsetOf( recipe, layer.Name );
			if ( offset is null ) continue;
			written = PicassoEffectRecipe.Set( written, layer.Name, "Offset", OffsetCode( offset[0] + dx, offset[1] + dy, offset[2] + dz ) );
		}
		return written;
	}

	// The offset owner has (none set: zero), null when the code decides it
	static List<float> OffsetOf( PicassoEffectRecipe recipe, string owner )
	{
		var field = recipe.Field( owner, "Offset" );
		if ( field is null || field.Start < 0 ) return new List<float> { 0f, 0f, 0f };
		return field.Plain ? PicassoEffectRecipe.VectorOf( field.Code ) : null;
	}

	// An offset as code, held to the language's reach each way; none (the line out) when it is nothing
	static string OffsetCode( float forward, float left, float up )
	{
		var most = PicassoFxLayer.MaxOffset;
		forward = Math.Clamp( forward, -most, most );
		left = Math.Clamp( left, -most, most );
		up = Math.Clamp( up, -most, most );
		var zero = MathF.Abs( forward ) < 0.05f && MathF.Abs( left ) < 0.05f && MathF.Abs( up ) < 0.05f;
		return zero ? null : PicassoEffectRecipe.Vector( forward, left, up );
	}
}
