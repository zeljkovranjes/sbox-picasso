/// <summary>
/// A held weapon's aim for a body whose own animation doesn't hold one (a Workshop model whose animgraph ignores the
/// hold type): each hand goes where <see cref="PicassoPoseAimArm.Target"/> says, from the right shoulder in shares of
/// the body's height, by a two-bone solve of that arm alone (upper arm and forearm; the hand keeps its place on the
/// forearm). Bones are found by role (arm_upper_R, arm_lower_R, hand_R and the left ones), so any rig the pose system
/// reads works (citizen, human, ValveBiped ports). Only the arms from the upper arm down are in the pose; everything else
/// stays the animgraph's (<see cref="PicassoPosePlayer.HoldOver"/>). Hold types: "pistol", "rifle", "shotgun", "rpg".
/// </summary>
public static class PicassoPoseAim
{
	/// <summary>The aim for <paramref name="holdtype"/> on <paramref name="rig"/> (its model <paramref name="height"/> inches tall), null when it can't.</summary>
	public static PicassoPoseFile Make( PicassoPoseBody rig, string holdtype, float height )
	{
		if ( rig is null || !rig.Skeleton.IsValid || height < 1f || PicassoPoseAimArm.Target( holdtype, true ) is null ) return null;
		var skeleton = rig.Skeleton;
		var rightShoulder = Bone( rig, "arm_upper_R" );
		if ( rightShoulder < 0 ) return null;
		var count = skeleton.Count;
		var turns = new Rotation[count];
		var given = new bool[count];
		for ( int i = 0; i < count; i++ ) turns[i] = Rotation.Identity;
		var from = skeleton.BindPositions[rightShoulder];
		var any = Arm( rig, holdtype, true, from, height, turns, given );
		if ( Arm( rig, holdtype, false, from, height, turns, given ) ) any = true;
		if ( !any ) return null;
		var pose = new PicassoPoseFile();
		pose.Name = "Aim " + holdtype;
		pose.Model = rig.Path;
		skeleton.Write( pose, turns, given, rig.RoleOf );
		return pose;
	}

	// One arm to its target: its upper arm and forearm turned, the hand riding the forearm. False when it has no target
	// or its bones aren't there
	static bool Arm( PicassoPoseBody rig, string holdtype, bool right, Vector3 rightShoulder, float height, Rotation[] turns, bool[] given )
	{
		var share = PicassoPoseAimArm.Target( holdtype, right );
		if ( share is null ) return false;
		var side = right ? "_R" : "_L";
		var upper = Bone( rig, "arm_upper" + side );
		var lower = Bone( rig, "arm_lower" + side );
		var hand = Bone( rig, "hand" + side );
		if ( upper < 0 || lower < 0 || hand < 0 ) return false;
		var bind = rig.Skeleton.BindPositions;
		var target = rightShoulder + new Vector3( share[0], share[1], share[2] ) * height;
		var solved = PicassoPoseAimArm.Solve( bind[upper], bind[lower], bind[hand], target, PicassoPoseAimArm.Pole( right ) );
		turns[upper] = solved[0];
		given[upper] = true;
		turns[lower] = solved[1];
		given[lower] = true;
		// The hand as it sits on the forearm in the bind pose
		turns[hand] = solved[1];
		given[hand] = true;
		return true;
	}

	static int Bone( PicassoPoseBody rig, string role )
	{
		var name = rig.BoneForRole is null ? role : rig.BoneForRole.Invoke( role );
		return string.IsNullOrEmpty( name ) ? -1 : rig.Skeleton.IndexOf( name );
	}
}
