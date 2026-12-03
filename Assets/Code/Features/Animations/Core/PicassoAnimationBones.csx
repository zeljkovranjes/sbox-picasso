/// <summary>
/// The 22 humanoid bones a Picasso animation moves, by the citizen's names, parents first (the pelvis, the spine to the
/// head, each arm from the clavicle to the hand, each leg from the thigh to the ball of the foot). Indices are what
/// clips and tracks use; parents follow <see cref="PicassoArmature.CitizenParent"/>. Engine-free, no allocation.
/// </summary>
public static class PicassoAnimationBones
{
	public const int Count = 22;
	public const int Pelvis = 0;
	public const int Spine0 = 1;
	public const int Spine2 = 3;
	public const int Neck = 4;
	public const int Head = 5;
	public const int ClavicleL = 6;
	public const int UpperArmL = 7;
	public const int ForearmL = 8;
	public const int HandL = 9;
	public const int ClavicleR = 10;
	public const int UpperArmR = 11;
	public const int ForearmR = 12;
	public const int HandR = 13;
	public const int ThighL = 14;
	public const int CalfL = 15;
	public const int AnkleL = 16;
	public const int BallL = 17;
	public const int ThighR = 18;
	public const int CalfR = 19;
	public const int AnkleR = 20;
	public const int BallR = 21;

	/// <summary>Bone <paramref name="bone"/>'s citizen name; "" when out of range.</summary>
	public static string NameOf( int bone )
	{
		switch ( bone )
		{
			case 0: return "pelvis";
			case 1: return "spine_0";
			case 2: return "spine_1";
			case 3: return "spine_2";
			case 4: return "neck_0";
			case 5: return "head";
			case 6: return "clavicle_L";
			case 7: return "arm_upper_L";
			case 8: return "arm_lower_L";
			case 9: return "hand_L";
			case 10: return "clavicle_R";
			case 11: return "arm_upper_R";
			case 12: return "arm_lower_R";
			case 13: return "hand_R";
			case 14: return "leg_upper_L";
			case 15: return "leg_lower_L";
			case 16: return "ankle_L";
			case 17: return "ball_L";
			case 18: return "leg_upper_R";
			case 19: return "leg_lower_R";
			case 20: return "ankle_R";
			case 21: return "ball_R";
		}
		return "";
	}

	/// <summary>The bone named <paramref name="name"/> (any case), or -1.</summary>
	public static int IndexOf( string name )
	{
		if ( string.IsNullOrEmpty( name ) ) return -1;
		for ( int i = 0; i < Count; i++ )
			if ( string.Equals( NameOf( i ), name, System.StringComparison.OrdinalIgnoreCase ) ) return i;
		return -1;
	}

	/// <summary>The bone <paramref name="bone"/> hangs from (-1 for the pelvis).</summary>
	public static int ParentOf( int bone )
	{
		switch ( bone )
		{
			case 1: return 0;
			case 2: return 1;
			case 3: return 2;
			case 4: return 3;
			case 5: return 4;
			case 6: return 3;
			case 7: return 6;
			case 8: return 7;
			case 9: return 8;
			case 10: return 3;
			case 11: return 10;
			case 12: return 11;
			case 13: return 12;
			case 14: return 0;
			case 15: return 14;
			case 16: return 15;
			case 17: return 16;
			case 18: return 0;
			case 19: return 18;
			case 20: return 19;
			case 21: return 20;
		}
		return -1;
	}

	/// <summary>
	/// The bone a limb bone points at in the rest pose (the upper arm at the forearm), whose direction lines rests up
	/// between skeletons (a T-pose's arms onto an A-pose's); -1 for bones that aren't lined up (pelvis, spine, neck,
	/// head, hands, balls).
	/// </summary>
	public static int AimOf( int bone )
	{
		switch ( bone )
		{
			case 6: return 7;
			case 7: return 8;
			case 8: return 9;
			case 10: return 11;
			case 11: return 12;
			case 12: return 13;
			case 14: return 15;
			case 15: return 16;
			case 16: return 17;
			case 18: return 19;
			case 19: return 20;
			case 20: return 21;
		}
		return -1;
	}

	/// <summary>The bone whose lining up <paramref name="bone"/> takes: a hand its forearm's, any other its own.</summary>
	public static int AlignFrom( int bone )
	{
		if ( bone == HandL ) return ForearmL;
		if ( bone == HandR ) return ForearmR;
		return bone;
	}
}
