/// <summary>Words for the pose editor: a joint's name from its citizen role ("left elbow"), else the bone's own name. Engine-free.</summary>
public static class PicassoPoseNames
{
	public static string Joint( string role, string bone )
	{
		switch ( role == "" ? bone : role )
		{
			case "pelvis": return "hips";
			case "spine_0": return "lower back";
			case "spine_1": return "back";
			case "spine_2": return "chest";
			case "neck_0": return "neck";
			case "head": return "head";
			case "clavicle_L": return "left shoulder";
			case "arm_upper_L": return "left upper arm";
			case "arm_lower_L": return "left elbow";
			case "hand_L": return "left hand";
			case "clavicle_R": return "right shoulder";
			case "arm_upper_R": return "right upper arm";
			case "arm_lower_R": return "right elbow";
			case "hand_R": return "right hand";
			case "leg_upper_L": return "left hip";
			case "leg_lower_L": return "left knee";
			case "ankle_L": return "left ankle";
			case "ball_L": return "left toes";
			case "leg_upper_R": return "right hip";
			case "leg_lower_R": return "right knee";
			case "ankle_R": return "right ankle";
			case "ball_R": return "right toes";
		}
		return bone;
	}
}
