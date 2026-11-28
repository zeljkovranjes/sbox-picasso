/// <summary>
/// Engine-free checks of <see cref="PicassoFxBoneRoles"/> on real rigs' names: Team Fortress 2 (bip_), Half-Life 2
/// (ValveBiped.Bip01_), Mixamo (mixamorig:), VRM (J_Bip_C_ / J_Bip_L_) and Unreal (spine_03, lowerarm_l) find each joint,
/// helper bones (twist, end) never do, and the chest is the spine bone seven tenths of the way up.
/// <see cref="Run"/> returns the failures.
/// </summary>
public static class PicassoFxBoneRolesTests
{
	public static List<string> Run()
	{
		var failures = new List<string>();
		var roles = new PicassoFxBoneRoles();
		Rig( failures, roles, "VRM",
			new string[] { "J_Bip_C_Hips", "J_Bip_C_Spine", "J_Bip_C_Chest", "J_Bip_C_UpperChest", "J_Bip_C_Neck", "J_Bip_C_Head", "J_Bip_L_LowerArm", "J_Bip_L_Hand", "J_Bip_R_Hand", "J_Bip_L_LowerLeg", "J_Bip_R_Foot", "J_Bip_L_HandIndex1" },
			new float[] { 40, 44, 49, 53, 58, 62, 50, 45, 45, 20, 3, 44 } );
		var vrm = new List<string> { "J_Bip_C_Hips", "J_Bip_C_Spine", "J_Bip_C_Chest", "J_Bip_C_UpperChest", "J_Bip_C_Neck" };
		var heights = new List<float> { 40, 44, 49, 53, 58 };
		roles.Read( vrm );
		Expect( failures, "VRM chest", vrm, roles.Find( heights, PicassoFxJoints.Chest ), "J_Bip_C_UpperChest" );

		var unreal = new List<string> { "pelvis", "spine_01", "spine_02", "spine_03", "neck_01", "head", "lowerarm_twist_01_l", "lowerarm_l", "hand_r", "calf_l", "foot_r" };
		var uh = new List<float> { 40, 44, 48, 53, 58, 62, 50, 50, 45, 20, 3 };
		roles.Read( unreal );
		Expect( failures, "Unreal elbow", unreal, roles.Find( uh, PicassoFxJoints.LeftElbow ), "lowerarm_l" );
		Expect( failures, "Unreal chest", unreal, roles.Find( uh, PicassoFxJoints.Chest ), "spine_03" );
		Expect( failures, "Unreal knee", unreal, roles.Find( uh, PicassoFxJoints.LeftKnee ), "calf_l" );

		var mixamo = new List<string> { "mixamorig:Hips", "mixamorig:LeftForeArm", "mixamorig:RightHand", "mixamorig:LeftHandThumb1", "mixamorig:HeadTop_End", "mixamorig:Head" };
		var mh = new List<float> { 40, 50, 45, 45, 70, 62 };
		roles.Read( mixamo );
		Expect( failures, "Mixamo elbow", mixamo, roles.Find( mh, PicassoFxJoints.LeftElbow ), "mixamorig:LeftForeArm" );
		Expect( failures, "Mixamo head", mixamo, roles.Find( mh, PicassoFxJoints.Head ), "mixamorig:Head" );

		var tf2 = new List<string> { "bip_pelvis", "bip_hip_l", "bip_spine_2", "bip_lowerarm_l", "bip_knee_r" };
		var th = new List<float> { 48, 45, 64, 60, 25 };
		roles.Read( tf2 );
		Expect( failures, "TF2 hips", tf2, roles.Find( th, PicassoFxJoints.Hips ), "bip_pelvis" );
		Expect( failures, "TF2 knee", tf2, roles.Find( th, PicassoFxJoints.RightKnee ), "bip_knee_r" );

		if ( roles.Core( "ValveBiped.Bip01_L_Forearm" ) != "forearm" ) failures.Add( "Roles: ValveBiped.Bip01_L_Forearm's core was " + roles.Core( "ValveBiped.Bip01_L_Forearm" ) );
		if ( roles.Side( "ValveBiped.Bip01_L_Forearm" ) != "l" ) failures.Add( "Roles: ValveBiped.Bip01_L_Forearm wasn't left" );
		if ( roles.Core( "upperarm_twist_01_l" ) != "" ) failures.Add( "Roles: a twist bone had a core" );
		return failures;
	}

	static void Rig( List<string> failures, PicassoFxBoneRoles roles, string rig, string[] names, float[] heights )
	{
		var list = new List<string>( names );
		var h = new List<float>( heights );
		roles.Read( list );
		Expect( failures, rig + " head", list, roles.Find( h, PicassoFxJoints.Head ), names[5] );
		Expect( failures, rig + " neck", list, roles.Find( h, PicassoFxJoints.Neck ), names[4] );
		Expect( failures, rig + " hips", list, roles.Find( h, PicassoFxJoints.Hips ), names[0] );
		Expect( failures, rig + " left elbow", list, roles.Find( h, PicassoFxJoints.LeftElbow ), names[6] );
		Expect( failures, rig + " left hand", list, roles.Find( h, PicassoFxJoints.LeftHand ), names[7] );
		Expect( failures, rig + " right hand", list, roles.Find( h, PicassoFxJoints.RightHand ), names[8] );
		Expect( failures, rig + " left knee", list, roles.Find( h, PicassoFxJoints.LeftKnee ), names[9] );
		Expect( failures, rig + " right foot", list, roles.Find( h, PicassoFxJoints.RightFoot ), names[10] );
	}

	static void Expect( List<string> failures, string what, List<string> names, int found, string wanted )
	{
		var got = found < 0 ? "(none)" : names[found];
		if ( got != wanted ) failures.Add( "Roles: " + what + " found " + got + ", not " + wanted );
	}
}
