/// <summary>
/// A held weapon's aim for a body whose own animation doesn't hold one (a Workshop model whose animgraph ignores the
/// hold type): the arms reach, by the pose editor's IK, for where the weapon's grips sit in front of the chest, sized
/// to the body's height, so any rig the pose system reads (citizen, human, ValveBiped ports) gets it. Only the arms
/// from the upper arm down are kept; everything else stays the animgraph's (<see cref="PicassoPosePlayer.HoldOver"/>).
/// Hold types: "pistol" (right hand out), "rifle" and "shotgun" (right hand at the chest, left on the barrel),
/// "rpg" (both hands up at the shoulder). Anything else gives null.
/// </summary>
public static class PicassoPoseAim
{
	/// <summary>The aim for <paramref name="holdtype"/> on <paramref name="rig"/> (its model <paramref name="height"/> inches tall), null when it can't.</summary>
	public static PicassoPoseFile Make( PicassoPoseBody rig, string holdtype, float height )
	{
		if ( rig is null || !rig.TakesPoses || height < 1f ) return null;
		var right = RightOf( holdtype );
		if ( right is null ) return null;
		var left = LeftOf( holdtype );
		var editing = new PicassoPoseEditing( rig.Skeleton, rig.BoneForRole );
		if ( !editing.HasIk ) return null;
		// Model space: x forward, y left, z up from the feet
		editing.Reach( 1, new Vector3( right[0], right[1], right[2] ) * height );
		if ( left is not null )
		{
			editing.SetPinned( 1, true );
			editing.Reach( 0, new Vector3( left[0], left[1], left[2] ) * height );
		}
		// Only the arms: the rest stays the animgraph's
		var skeleton = rig.Skeleton;
		var count = skeleton.Count;
		var turns = new Rotation[count];
		var given = new bool[count];
		var upperRight = Bone( rig, "arm_upper_R" );
		var upperLeft = left is null ? -1 : Bone( rig, "arm_upper_L" );
		var any = false;
		for ( int i = 0; i < count; i++ )
		{
			turns[i] = Rotation.Identity;
			if ( !Below( skeleton, i, upperRight ) && !Below( skeleton, i, upperLeft ) ) continue;
			turns[i] = editing.Turns[i];
			given[i] = true;
			any = true;
		}
		if ( !any ) return null;
		var pose = new PicassoPoseFile();
		pose.Name = "Aim " + holdtype;
		pose.Model = rig.Path;
		skeleton.Write( pose, turns, given, rig.RoleOf );
		return pose;
	}

	// Where the right hand goes, as shares of the body's height (forward, left, up)
	static float[] RightOf( string holdtype )
	{
		switch ( holdtype )
		{
			case "pistol": return new float[] { 0.3f, -0.03f, 0.74f };
			case "rifle": return new float[] { 0.17f, -0.07f, 0.71f };
			case "shotgun": return new float[] { 0.17f, -0.07f, 0.7f };
			case "rpg": return new float[] { 0.1f, -0.08f, 0.73f };
		}
		return null;
	}

	// Where the left hand goes (null: it stays the animgraph's)
	static float[] LeftOf( string holdtype )
	{
		switch ( holdtype )
		{
			case "rifle": return new float[] { 0.3f, 0f, 0.72f };
			case "shotgun": return new float[] { 0.3f, 0f, 0.71f };
			case "rpg": return new float[] { 0.25f, -0.02f, 0.78f };
		}
		return null;
	}

	static int Bone( PicassoPoseBody rig, string role )
	{
		var name = rig.BoneForRole is null ? role : rig.BoneForRole.Invoke( role );
		return string.IsNullOrEmpty( name ) ? -1 : rig.Skeleton.IndexOf( name );
	}

	// Whether bone is top or one of its children
	static bool Below( PicassoPoseSkeleton skeleton, int bone, int top )
	{
		if ( top < 0 ) return false;
		for ( var at = bone; at >= 0; at = skeleton.Parents[at] )
			if ( at == top ) return true;
		return false;
	}
}
