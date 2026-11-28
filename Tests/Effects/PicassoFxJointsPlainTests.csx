/// <summary>
/// Engine-free checks of <see cref="PicassoFxJoints.Plain"/>: the same bone spelled by the citizen, Team Fortress 2,
/// Half-Life 2 and Mixamo rigs comes out the same, and different bones stay apart. <see cref="Run"/> returns the failures.
/// </summary>
public static class PicassoFxJointsPlainTests
{
	public static List<string> Run()
	{
		var failures = new List<string>();
		Same( failures, "spine_2", "bip_spine_2" );
		Same( failures, "spine_2", "ValveBiped.Bip01_Spine2" );
		Same( failures, "spine_2", "mixamorig:Spine2" );
		Same( failures, "neck", "bip_neck" );
		Same( failures, "hand_L", "bip_hand_l" );
		Same( failures, "bip01_l_forearm", "ValveBiped.Bip01_L_Forearm" );
		Same( failures, "lowerarm_l", "bip_lowerarm_l" );
		if ( PicassoFxJoints.Plain( "spine_1" ) == PicassoFxJoints.Plain( "bip_spine_2" ) ) failures.Add( "Plain: spine_1 and spine_2 met" );
		if ( PicassoFxJoints.Plain( "hand_L" ) == PicassoFxJoints.Plain( "hand_R" ) ) failures.Add( "Plain: the two hands met" );
		if ( PicassoFxJoints.Plain( null ) != "" ) failures.Add( "Plain: null wasn't empty" );
		return failures;
	}

	static void Same( List<string> failures, string a, string b )
	{
		if ( PicassoFxJoints.Plain( a ) != PicassoFxJoints.Plain( b ) )
			failures.Add( "Plain: “" + a + "” (" + PicassoFxJoints.Plain( a ) + ") and “" + b + "” (" + PicassoFxJoints.Plain( b ) + ") differ" );
	}
}
