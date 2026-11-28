/// <summary>
/// Rigs for <see cref="PicassoArmatureTests"/>, as "name|parent|x y z" lines (bind positions in inches, Z up; only the
/// trunk's positions matter to the classifier). The naming of each follows its tool's real convention; <see cref="Real"/>
/// holds bone lists dumped from real models in the editor.
/// </summary>
public static class PicassoArmatureRigs
{
	public static string ValveBiped() => """
		ValveBiped.Bip01_Pelvis||0 0 38
		ValveBiped.Bip01_Spine|ValveBiped.Bip01_Pelvis|0 0 41
		ValveBiped.Bip01_Spine1|ValveBiped.Bip01_Spine|0 0 45
		ValveBiped.Bip01_Spine2|ValveBiped.Bip01_Spine1|0 0 50
		ValveBiped.Bip01_Spine4|ValveBiped.Bip01_Spine2|0 0 56
		ValveBiped.Bip01_Neck1|ValveBiped.Bip01_Spine4|0 0 61
		ValveBiped.Bip01_Head1|ValveBiped.Bip01_Neck1|0 0 64
		ValveBiped.Bip01_L_Clavicle|ValveBiped.Bip01_Spine4|2 0 58
		ValveBiped.Bip01_L_UpperArm|ValveBiped.Bip01_L_Clavicle|7 0 58
		ValveBiped.Bip01_L_Forearm|ValveBiped.Bip01_L_UpperArm|18 0 58
		ValveBiped.Bip01_L_Hand|ValveBiped.Bip01_L_Forearm|28 0 58
		ValveBiped.Bip01_L_Finger0|ValveBiped.Bip01_L_Hand|30 1 58
		ValveBiped.Bip01_L_Finger1|ValveBiped.Bip01_L_Hand|31 0 58
		ValveBiped.Bip01_R_Clavicle|ValveBiped.Bip01_Spine4|-2 0 58
		ValveBiped.Bip01_R_UpperArm|ValveBiped.Bip01_R_Clavicle|-7 0 58
		ValveBiped.Bip01_R_Forearm|ValveBiped.Bip01_R_UpperArm|-18 0 58
		ValveBiped.Bip01_R_Hand|ValveBiped.Bip01_R_Forearm|-28 0 58
		ValveBiped.Bip01_R_Finger0|ValveBiped.Bip01_R_Hand|-30 1 58
		ValveBiped.Bip01_L_Thigh|ValveBiped.Bip01_Pelvis|4 0 37
		ValveBiped.Bip01_L_Calf|ValveBiped.Bip01_L_Thigh|4 0 20
		ValveBiped.Bip01_L_Foot|ValveBiped.Bip01_L_Calf|4 0 3
		ValveBiped.Bip01_L_Toe0|ValveBiped.Bip01_L_Foot|4 5 0
		ValveBiped.Bip01_R_Thigh|ValveBiped.Bip01_Pelvis|-4 0 37
		ValveBiped.Bip01_R_Calf|ValveBiped.Bip01_R_Thigh|-4 0 20
		ValveBiped.Bip01_R_Foot|ValveBiped.Bip01_R_Calf|-4 0 3
		ValveBiped.Bip01_R_Toe0|ValveBiped.Bip01_R_Foot|-4 5 0
		""";

	public static string Mixamo() => """
		mixamorig:Hips||0 0 100
		mixamorig:Spine|mixamorig:Hips|0 0 110
		mixamorig:Spine1|mixamorig:Spine|0 0 122
		mixamorig:Spine2|mixamorig:Spine1|0 0 135
		mixamorig:Neck|mixamorig:Spine2|0 0 150
		mixamorig:Head|mixamorig:Neck|0 0 160
		mixamorig:HeadTop_End|mixamorig:Head|0 0 180
		mixamorig:LeftShoulder|mixamorig:Spine2|6 0 145
		mixamorig:LeftArm|mixamorig:LeftShoulder|15 0 145
		mixamorig:LeftForeArm|mixamorig:LeftArm|40 0 145
		mixamorig:LeftHand|mixamorig:LeftForeArm|65 0 145
		mixamorig:LeftHandIndex1|mixamorig:LeftHand|72 0 145
		mixamorig:LeftHandThumb1|mixamorig:LeftHand|68 3 145
		mixamorig:RightShoulder|mixamorig:Spine2|-6 0 145
		mixamorig:RightArm|mixamorig:RightShoulder|-15 0 145
		mixamorig:RightForeArm|mixamorig:RightArm|-40 0 145
		mixamorig:RightHand|mixamorig:RightForeArm|-65 0 145
		mixamorig:RightHandIndex1|mixamorig:RightHand|-72 0 145
		mixamorig:LeftUpLeg|mixamorig:Hips|9 0 95
		mixamorig:LeftLeg|mixamorig:LeftUpLeg|9 0 52
		mixamorig:LeftFoot|mixamorig:LeftLeg|9 0 8
		mixamorig:LeftToeBase|mixamorig:LeftFoot|9 12 2
		mixamorig:RightUpLeg|mixamorig:Hips|-9 0 95
		mixamorig:RightLeg|mixamorig:RightUpLeg|-9 0 52
		mixamorig:RightFoot|mixamorig:RightLeg|-9 0 8
		mixamorig:RightToeBase|mixamorig:RightFoot|-9 12 2
		""";

	public static string Mannequin() => """
		root||0 0 0
		pelvis|root|0 0 96
		spine_01|pelvis|0 0 106
		spine_02|spine_01|0 0 120
		spine_03|spine_02|0 0 135
		neck_01|spine_03|0 0 150
		head|neck_01|0 0 160
		clavicle_l|spine_03|5 0 146
		upperarm_l|clavicle_l|16 0 144
		upperarm_twist_01_l|upperarm_l|25 0 144
		lowerarm_l|upperarm_l|42 0 144
		lowerarm_twist_01_l|lowerarm_l|52 0 144
		hand_l|lowerarm_l|66 0 144
		index_01_l|hand_l|72 0 144
		thumb_01_l|hand_l|69 3 144
		clavicle_r|spine_03|-5 0 146
		upperarm_r|clavicle_r|-16 0 144
		upperarm_twist_01_r|upperarm_r|-25 0 144
		lowerarm_r|upperarm_r|-42 0 144
		hand_r|lowerarm_r|-66 0 144
		index_01_r|hand_r|-72 0 144
		thigh_l|pelvis|9 0 92
		thigh_twist_01_l|thigh_l|9 0 75
		calf_l|thigh_l|9 0 50
		calf_twist_01_l|calf_l|9 0 30
		foot_l|calf_l|9 0 8
		ball_l|foot_l|9 12 2
		thigh_r|pelvis|-9 0 92
		calf_r|thigh_r|-9 0 50
		foot_r|calf_r|-9 0 8
		ball_r|foot_r|-9 12 2
		ik_foot_root|root|0 0 0
		ik_foot_l|ik_foot_root|9 0 8
		ik_foot_r|ik_foot_root|-9 0 8
		ik_hand_root|root|0 0 0
		ik_hand_r|ik_hand_root|-66 0 144
		""";

	public static string Blender() => """
		DEF-hips||0 0 1
		DEF-spine|DEF-hips|0 0 1.1
		DEF-spine.001|DEF-spine|0 0 1.3
		DEF-neck|DEF-spine.001|0 0 1.5
		DEF-head|DEF-neck|0 0 1.6
		DEF-shoulder.L|DEF-spine.001|0.05 0 1.45
		DEF-upper_arm.L|DEF-shoulder.L|0.15 0 1.45
		DEF-forearm.L|DEF-upper_arm.L|0.4 0 1.45
		DEF-hand.L|DEF-forearm.L|0.65 0 1.45
		DEF-shoulder.R|DEF-spine.001|-0.05 0 1.45
		DEF-upper_arm.R|DEF-shoulder.R|-0.15 0 1.45
		DEF-forearm.R|DEF-upper_arm.R|-0.4 0 1.45
		DEF-hand.R|DEF-forearm.R|-0.65 0 1.45
		DEF-thigh.L|DEF-hips|0.09 0 0.95
		DEF-shin.L|DEF-thigh.L|0.09 0 0.5
		DEF-foot.L|DEF-shin.L|0.09 0 0.08
		DEF-toe.L|DEF-foot.L|0.09 0.12 0.02
		DEF-thigh.R|DEF-hips|-0.09 0 0.95
		DEF-shin.R|DEF-thigh.R|-0.09 0 0.5
		DEF-foot.R|DEF-shin.R|-0.09 0 0.08
		DEF-toe.R|DEF-foot.R|-0.09 0.12 0.02
		""";

	public static string Dog() => """
		Dog_Root||0 0 0
		Dog_Pelvis|Dog_Root|0 -12 20
		Dog_Spine1|Dog_Pelvis|0 -6 21
		Dog_Spine2|Dog_Spine1|0 0 21
		Dog_Spine3|Dog_Spine2|0 8 21
		Dog_Neck|Dog_Spine3|0 13 24
		Dog_Head|Dog_Neck|0 17 27
		Dog_Jaw|Dog_Head|0 20 25
		Dog_Ear_L|Dog_Head|2 16 30
		Dog_Ear_R|Dog_Head|-2 16 30
		Dog_Tail1|Dog_Pelvis|0 -15 21
		Dog_Tail2|Dog_Tail1|0 -19 22
		Dog_Tail3|Dog_Tail2|0 -23 23
		Dog_FrontLeg_Upper_L|Dog_Spine3|3 9 18
		Dog_FrontLeg_Lower_L|Dog_FrontLeg_Upper_L|3 9 9
		Dog_FrontLeg_Paw_L|Dog_FrontLeg_Lower_L|3 10 1
		Dog_FrontLeg_Upper_R|Dog_Spine3|-3 9 18
		Dog_FrontLeg_Lower_R|Dog_FrontLeg_Upper_R|-3 9 9
		Dog_FrontLeg_Paw_R|Dog_FrontLeg_Lower_R|-3 10 1
		Dog_HindLeg_Upper_L|Dog_Pelvis|3 -12 17
		Dog_HindLeg_Lower_L|Dog_HindLeg_Upper_L|3 -13 9
		Dog_HindLeg_Paw_L|Dog_HindLeg_Lower_L|3 -12 1
		Dog_HindLeg_Upper_R|Dog_Pelvis|-3 -12 17
		Dog_HindLeg_Lower_R|Dog_HindLeg_Upper_R|-3 -13 9
		Dog_HindLeg_Paw_R|Dog_HindLeg_Lower_R|-3 -12 1
		""";

	public static string Horse() => """
		Horse_Root||0 0 0
		Horse_Hips|Horse_Root|0 -25 55
		Horse_Back|Horse_Hips|0 0 56
		Horse_Chest|Horse_Back|0 25 55
		Horse_Neck_1|Horse_Chest|0 32 65
		Horse_Neck_2|Horse_Neck_1|0 38 75
		Horse_Head|Horse_Neck_2|0 44 80
		Horse_Tail_1|Horse_Hips|0 -32 56
		Horse_FL_Upper|Horse_Chest|5 26 45
		Horse_FL_Lower|Horse_FL_Upper|5 26 25
		Horse_FL_Hoof|Horse_FL_Lower|5 27 2
		Horse_FR_Upper|Horse_Chest|-5 26 45
		Horse_FR_Lower|Horse_FR_Upper|-5 26 25
		Horse_FR_Hoof|Horse_FR_Lower|-5 27 2
		Horse_RL_Upper|Horse_Hips|5 -26 45
		Horse_RL_Lower|Horse_RL_Upper|5 -27 25
		Horse_RL_Hoof|Horse_RL_Lower|5 -26 2
		Horse_RR_Upper|Horse_Hips|-5 -26 45
		Horse_RR_Lower|Horse_RR_Upper|-5 -27 25
		Horse_RR_Hoof|Horse_RR_Lower|-5 -26 2
		""";

	public static string Cat() => """
		Cat_Pelvis||0 -8 10
		Cat_Spine|Cat_Pelvis|0 0 10.5
		Cat_Chest|Cat_Spine|0 7 11
		Cat_Neck|Cat_Chest|0 10 13
		Cat_Head|Cat_Neck|0 12 15
		Cat_Arm_L|Cat_Chest|2 7 9
		Cat_Forearm_L|Cat_Arm_L|2 7 5
		Cat_Hand_L|Cat_Forearm_L|2 8 1
		Cat_Arm_R|Cat_Chest|-2 7 9
		Cat_Forearm_R|Cat_Arm_R|-2 7 5
		Cat_Hand_R|Cat_Forearm_R|-2 8 1
		Cat_Thigh_L|Cat_Pelvis|2 -8 9
		Cat_Calf_L|Cat_Thigh_L|2 -9 5
		Cat_Foot_L|Cat_Calf_L|2 -8 1
		Cat_Thigh_R|Cat_Pelvis|-2 -8 9
		Cat_Calf_R|Cat_Thigh_R|-2 -9 5
		Cat_Foot_R|Cat_Calf_R|-2 -8 1
		Cat_Tail1|Cat_Pelvis|0 -11 11
		""";

	public static string Raptor() => """
		Root||0 0 0
		Hips|Root|0 0 40
		Spine|Hips|0 10 42
		Neck1|Spine|0 22 48
		Head|Neck1|0 30 52
		Tail1|Hips|0 -10 40
		Tail2|Tail1|0 -20 39
		Thigh_L|Hips|5 0 38
		Shin_L|Thigh_L|5 -3 20
		Foot_L|Shin_L|5 2 2
		Thigh_R|Hips|-5 0 38
		Shin_R|Thigh_R|-5 -3 20
		Foot_R|Shin_R|-5 2 2
		""";

	public static string Crow() => """
		Crow.Root||0 0 0
		Crow.Body|Crow.Root|0 0 6
		Crow.Neck|Crow.Body|0 2 8
		Crow.Head|Crow.Neck|0 3 10
		Crow.Beak|Crow.Head|0 5 10
		Crow.Tail|Crow.Body|0 -4 6
		Crow.Wing_Humerus_L|Crow.Body|1 1 7
		Crow.Wing_Radius_L|Crow.Wing_Humerus_L|3 1 7
		Crow.Wing_Hand_L|Crow.Wing_Radius_L|5 1 7
		Crow.Wing_Humerus_R|Crow.Body|-1 1 7
		Crow.Wing_Radius_R|Crow.Wing_Humerus_R|-3 1 7
		Crow.Wing_Hand_R|Crow.Wing_Radius_R|-5 1 7
		Crow.Leg_L|Crow.Body|1 0 5
		Crow.Foot_L|Crow.Leg_L|1 0 0
		Crow.Leg_R|Crow.Body|-1 0 5
		Crow.Foot_R|Crow.Leg_R|-1 0 0
		""";

	public static string Spider() => """
		Spider_Body||0 0 10
		Spider_Head|Spider_Body|0 6 10
		Leg1_L|Spider_Body|3 4 10
		Leg1_L_2|Leg1_L|8 6 12
		Leg2_L|Spider_Body|3 2 10
		Leg2_L_2|Leg2_L|8 2 12
		Leg3_L|Spider_Body|3 -1 10
		Leg3_L_2|Leg3_L|8 -2 12
		Leg4_L|Spider_Body|3 -3 10
		Leg4_L_2|Leg4_L|8 -6 12
		Leg1_R|Spider_Body|-3 4 10
		Leg2_R|Spider_Body|-3 2 10
		Leg3_R|Spider_Body|-3 -1 10
		Leg4_R|Spider_Body|-3 -3 10
		""";

	public static string Car() => """
		Car_Root||0 0 0
		Body|Car_Root|0 0 20
		Wheel_FL|Car_Root|30 50 12
		Wheel_FR|Car_Root|-30 50 12
		Wheel_RL|Car_Root|30 -50 12
		Wheel_RR|Car_Root|-30 -50 12
		Suspension_FL|Body|30 50 15
		Door_L|Body|35 0 25
		Door_R|Body|-35 0 25
		Steering|Body|10 20 30
		""";

	public static string Rope() => """
		Rope1||0 0 0
		Rope2|Rope1|0 0 5
		Rope3|Rope2|0 0 10
		Rope4|Rope3|0 0 15
		Rope5|Rope4|0 0 20
		Rope6|Rope5|0 0 25
		Rope7|Rope6|0 0 30
		Rope8|Rope7|0 0 35
		Rope9|Rope8|0 0 40
		""";

	/// <summary>Real models' rigs, dumped in the editor: "title=Kind=line;line;…".</summary>
	public static List<string> Real()
	{
		var rigs = new List<string>();
		// Dumped 2026-11-27 (Model.Bones.AllBones, bind positions model space)
		rigs.Add( "citizen=Human=" + "pelvis||1.3 0 31.1;spine_0|pelvis|1.3 -0 35;spine_1|spine_0|1.3 -0 40.6;spine_2|spine_1|1.3 -0 46.2;neck_0|spine_2|1.2 -0 52;head|neck_0|1 -0 56.5;clavicle_L|spine_2|1.5 1.1 50.3;arm_upper_L|clavicle_L|0.1 7.1 50.6;arm_upper_L_twist1|arm_upper_L|-0 10.9 47.3;arm_lower_L|arm_upper_L|-0.1 14.6 43.9;arm_lower_L_twist0|arm_lower_L|-0.1 14.6 43.9;hand_L|arm_lower_L|2 20.4 39.2;hold_L|hand_L|4.3 21.7 33.5;clavicle_R|spine_2|1.5 -1.1 50.3;arm_upper_R|clavicle_R|0.1 -7.1 50.6;arm_lower_R|arm_upper_R|-0.1 -14.6 43.9;arm_lower_R_twist0|arm_lower_R|-0.1 -14.6 43.9;hand_R|arm_lower_R|2 -20.4 39.2;hold_R|hand_R|4.3 -21.7 33.5;arm_upper_R_twist1|arm_upper_R|-0 -10.9 47.3;leg_upper_R|pelvis|0.8 -4.4 30.8;leg_lower_R|leg_upper_R|0.8 -4.4 16.3;ankle_R|leg_lower_R|0.4 -4.4 3.8;ball_R|ankle_R|3.5 -4.4 0.6;leg_lower_R_twist0|leg_lower_R|0.8 -4.4 16.3;leg_upper_R_twist1|leg_upper_R|0.8 -4.4 23.6;leg_upper_L|pelvis|0.8 4.4 30.8;leg_lower_L|leg_upper_L|0.8 4.4 16.3;ankle_L|leg_lower_L|0.4 4.4 3.8;ball_L|ankle_L|3.5 4.4 0.6;leg_lower_L_twist0|leg_lower_L|0.8 4.4 16.3;leg_upper_L_twist1|leg_upper_L|0.8 4.4 23.6;root_IK||1.3 0 0;hand_R_IK_target|root_IK|2 -20.4 39.2;hand_L_IK_target|root_IK|2 20.4 39.2;aim_matrix_02a|root_IK|5.9 0 9.8;aim_matrix_02b|aim_matrix_02a|9.8 0 9.8;aim_matrix_01|root_IK|5.9 0 11.8;ear_R|head|0.6 -5.9 62.2;ear_L|head|0.6 5.9 62.2;arm_upper_L_twist0|arm_upper_L|0.1 7.1 50.6;arm_lower_L_twist1|arm_lower_L|0.9 17.5 41.6;arm_elbow_helper_L|arm_lower_L|-0.1 14.6 43.9;hand_R_to_L_ikrule|hand_L|2 -20.4 39.2;arm_upper_R_twist0|arm_upper_R|0.1 -7.1 50.6;arm_lower_R_twist1|arm_lower_R|0.9 -17.5 41.6;arm_elbow_helper_R|arm_lower_R_twist0|-0.1 -14.6 43.9;hand_L_to_R_ikrule|hand_R|2 20.4 39.2;neck_clothing|spine_2|1.2 -0 52;leg_lower_R_twist1|leg_lower_R|0.6 -4.4 10.1;leg_knee_helper_R|leg_lower_R|0.8 -4.4 16.3;leg_upper_R_twist0|leg_upper_R|0.8 -4.4 30.8;leg_lower_L_twist1|leg_lower_L|0.6 4.4 10.1;leg_knee_helper_L|leg_lower_L|0.8 4.4 16.3;leg_upper_L_twist0|leg_upper_L|0.8 4.4 30.8;foot_R_IK_target|root_IK|0.4 -4.4 3.8;foot_L_IK_target|root_IK|0.4 4.4 3.8;face_lid_lower_R|head|6.1 -3.2 63.5;face_lid_lower_L|head|6.1 3.2 63.5;face_lid_upper_L|head|6.1 3.2 63.5;face_lid_upper_R|head|6.1 -3.2 63.5;eye_L|head|6.1 3.2 63.5;eye_R|head|6.1 -3.2 63.5;finger_thumb_0_L|hand_L|3.9 20.1 38.2;finger_index_meta_L|hand_L|3.8 21.2 37.9;finger_index_0_L|finger_index_meta_L|5.5 23.3 36.3;finger_index_1_L|finger_index_0_L|6.2 24.1 34.3;finger_middle_meta_L|hand_L|2.5 21.7 37.7;finger_middle_0_L|finger_middle_meta_L|3.5 23.9 35.9;finger_middle_1_L|finger_middle_0_L|4.2 24.9 33.7;finger_ring_meta_L|hand_L|1.3 22.1 37.4;finger_ring_0_L|finger_ring_meta_L|1.6 24 35.4;finger_ring_1_L|finger_ring_0_L|2.1 24.8 33.4;finger_thumb_0_R|hand_R|3.9 -20.1 38.2;finger_index_meta_R|hand_R|3.8 -21.2 37.9;finger_index_0_R|finger_index_meta_R|5.5 -23.3 36.3;finger_index_1_R|finger_index_0_R|6.2 -24.1 34.3;finger_middle_meta_R|hand_R|2.5 -21.7 37.7;finger_middle_0_R|finger_middle_meta_R|3.5 -23.9 35.9;finger_middle_1_R|finger_middle_0_R|4.2 -24.9 33.7;finger_ring_meta_R|hand_R|1.3 -22.1 37.4;finger_ring_0_R|finger_ring_meta_R|1.6 -24 35.4;finger_ring_1_R|finger_ring_0_R|2.1 -24.8 33.4;finger_thumb_1_L|finger_thumb_0_L|5.6 20.2 37.4;finger_thumb_2_L|finger_thumb_1_L|7 20.6 35.9;finger_index_2_L|finger_index_1_L|6.4 23.9 32.7;finger_middle_2_L|finger_middle_1_L|4.5 24.8 32;finger_ring_2_L|finger_ring_1_L|2.4 24.6 31.9;finger_thumb_1_R|finger_thumb_0_R|5.6 -20.2 37.4;finger_thumb_2_R|finger_thumb_1_R|7 -20.6 35.9;finger_index_2_R|finger_index_1_R|6.4 -23.9 32.7;finger_middle_2_R|finger_middle_1_R|4.5 -24.8 32;finger_ring_2_R|finger_ring_1_R|2.4 -24.6 31.9;leg_glute_helper_R|leg_upper_R|0.8 -4.4 30.8;leg_glute_helper_L|leg_upper_L|0.8 4.4 30.8" );
		rigs.Add( "citizen human male=Human=" + "root_IK||0.2 0 0;aim_matrix_01|root_IK|5.9 0 11.8;aim_matrix_02a|root_IK|5.9 0 9.8;aim_matrix_02b|aim_matrix_02a|9.8 0 9.8;hand_R_IK_attach|root_IK|0.2 0 0;hand_R_IK_target|hand_R_IK_attach|1.2 -20.2 38.8;hand_L_IK_attach|root_IK|0.2 0 0;hand_L_IK_target|hand_L_IK_attach|1.2 20.2 38.8;pelvis||0.2 0 36.6;spine_0|pelvis|0.5 0 39.8;spine_1|spine_0|0.5 0 44.2;spine_2|spine_1|0.5 0 48.6;neck_0|spine_2|-0.5 0 57.2;head|neck_0|0.9 0 60.4;eye_L|head|4 1.3 64.6;eye_R|head|4.1 -1.5 64.5;clavicle_L|spine_2|-0.3 0.8 54.3;arm_upper_L|clavicle_L|-1.1 7.3 53.8;arm_upper_L_twist1|arm_upper_L|-1.5 10.5 49.6;arm_lower_L|arm_upper_L|-2 13.6 45.4;arm_lower_L_twist0|arm_lower_L|-2 13.6 45.4;hand_L|arm_lower_L|1.2 20.2 38.8;hold_L|hand_L|2.4 20.7 34.6;clavicle_R|spine_2|-0.3 -0.8 54.3;arm_upper_R|clavicle_R|-1.1 -7.3 53.8;arm_upper_R_twist1|arm_upper_R|-1.5 -10.5 49.6;arm_lower_R|arm_upper_R|-2 -13.6 45.4;arm_lower_R_twist0|arm_lower_R|-2 -13.6 45.4;hand_R|arm_lower_R|1.2 -20.2 38.8;hold_R|hand_R|2.4 -20.7 34.6;leg_upper_R|pelvis|-0.3 -3.9 34.9;leg_upper_R_twist1|leg_upper_R|-0.4 -4.9 26.7;leg_lower_R|leg_upper_R|-0.6 -5.8 18.9;leg_lower_R_twist0|leg_lower_R|-0.6 -5.8 18.9;ankle_R|leg_lower_R|-1.9 -7.4 3.6;ball_R|ankle_R|2.2 -8.2 0.4;leg_upper_L|pelvis|-0.3 3.9 34.9;leg_upper_L_twist1|leg_upper_L|-0.4 4.9 26.7;leg_lower_L|leg_upper_L|-0.6 5.8 18.9;leg_lower_L_twist0|leg_lower_L|-0.6 5.8 18.9;ankle_L|leg_lower_L|-1.9 7.4 3.6;ball_L|ankle_L|2.2 8.2 0.4;foot_R_IK_target|root_IK|-1.9 -7.4 3.6;foot_L_IK_target|root_IK|-1.9 7.4 3.6;arm_lower_L_twist1|arm_lower_L|-0.4 16.9 42.1;finger_thumb_0_L|hand_L|2.7 20 37.7;finger_thumb_1_L|finger_thumb_0_L|3.9 20.5 36.6;finger_thumb_2_L|finger_thumb_1_L|4.5 21.1 35.4;finger_index_meta_L|hand_L|2.6 21 38.1;finger_index_0_L|finger_index_meta_L|3.7 22.7 36.4;finger_index_1_L|finger_index_0_L|4 23.4 34.9;finger_index_2_L|finger_index_1_L|4.2 23.3 33.8;finger_middle_meta_L|hand_L|2.1 21.1 37.9;finger_middle_0_L|finger_middle_meta_L|2.7 23 36.2;finger_middle_1_L|finger_middle_0_L|2.9 23.5 34.1;finger_ring_meta_L|hand_L|1.6 21.2 37.8;finger_ring_0_L|finger_ring_meta_L|1.7 22.8 35.9;finger_ring_1_L|finger_ring_0_L|1.8 23.3 34.2;finger_ring_2_L|finger_ring_1_L|2 23.2 33;finger_pinky_meta_L|hand_L|0.9 21.3 37.5;finger_pinky_0_L|finger_pinky_meta_L|0.8 22.2 35.7;finger_pinky_1_L|finger_pinky_0_L|0.8 22.6 34.3;finger_pinky_2_L|finger_pinky_1_L|0.9 22.6 33.4;hand_R_to_L_ikrule|hand_L|1.2 -20.2 38.8;arm_elbow_helper_L|arm_lower_L|-2 13.6 45.4;arm_upper_R_twist0|arm_upper_R|-1.1 -7.3 53.8;arm_lower_R_twist1|arm_lower_R|-0.4 -16.9 42.1;finger_thumb_0_R|hand_R|2.7 -20 37.7;finger_thumb_1_R|finger_thumb_0_R|3.9 -20.5 36.6;finger_thumb_2_R|finger_thumb_1_R|4.5 -21.1 35.4;finger_index_meta_R|hand_R|2.6 -21 38.1;finger_index_0_R|finger_index_meta_R|3.7 -22.7 36.4;finger_index_1_R|finger_index_0_R|4 -23.4 34.9;finger_index_2_R|finger_index_1_R|4.2 -23.3 33.8;finger_middle_meta_R|hand_R|2.1 -21.1 37.9;finger_middle_0_R|finger_middle_meta_R|2.7 -23 36.2;finger_middle_1_R|finger_middle_0_R|2.9 -23.5 34.1;finger_middle_2_R|finger_middle_1_R|3.1 -23.3 32.9;finger_ring_meta_R|hand_R|1.6 -21.2 37.8;finger_pinky_meta_R|hand_R|0.9 -21.3 37.5;finger_pinky_0_R|finger_pinky_meta_R|0.8 -22.2 35.7;finger_pinky_1_R|finger_pinky_0_R|0.8 -22.6 34.3;finger_pinky_2_R|finger_pinky_1_R|0.9 -22.6 33.4;hand_L_to_R_ikrule|hand_R|1.2 20.2 38.8;arm_elbow_helper_R|arm_lower_R|-2 -13.6 45.4;leg_upper_R_twist0|leg_upper_R|-0.3 -3.9 34.9;leg_lower_R_twist1|leg_lower_R|-1.3 -6.6 11.3;leg_knee_helper_R|leg_lower_R|-0.6 -5.8 18.9;leg_upper_L_twist0|leg_upper_L|-0.3 3.9 34.9;leg_lower_L_twist1|leg_lower_L|-1.3 6.6 11.3;leg_knee_helper_L|leg_lower_L|-0.6 5.8 18.9;finger_middle_2_L|finger_middle_1_L|3.1 23.3 32.9;finger_ring_0_R|finger_ring_meta_R|1.7 -22.8 35.9;finger_ring_1_R|finger_ring_0_R|1.8 -23.3 34.2;finger_ring_2_R|finger_ring_1_R|2 -23.2 33;arm_upper_L_twist0|arm_upper_L|-1.1 7.3 53.8" );
		// Dumped 2026-11-28: HL2's zombie torsos (no legs: parts of a body; animals before, every Valve forearm holding
		// "rear"), its dropship (legs, arms, thrusters, no head; "D_ship" read as hips), So Joo-hee (sbox.game: her
		// skirt's FL/BL flaps read as four legs)
		rigs.Add( "hl2 fast zombie torso=NotBody=" + "ValveBiped.Bip01||0 1.5 38.4;ValveBiped.Bip01_Pelvis|ValveBiped.Bip01|0 1.5 38.4;ValveBiped.Bip01_Spine|ValveBiped.Bip01|0 4.5 41.7;ValveBiped.Bip01_Spine1|ValveBiped.Bip01_Spine|0 4.7 45.8;ValveBiped.Bip01_Spine2|ValveBiped.Bip01_Spine1|0 5.3 49.4;ValveBiped.Bip01_Spine4|ValveBiped.Bip01_Spine2|0 5.4 58.6;ValveBiped.Bip01_Neck1|ValveBiped.Bip01_Spine4|0 4.8 61.7;ValveBiped.Bip01_Head1|ValveBiped.Bip01_Neck1|0 6 62.9;ValveBiped.Bip01_L_Clavicle|ValveBiped.Bip01_Spine4|2.6 3.9 60.0;ValveBiped.Bip01_L_UpperArm|ValveBiped.Bip01_L_Clavicle|8.4 3.9 58.3;ValveBiped.Bip01_L_Forearm|ValveBiped.Bip01_L_UpperArm|16.5 3 48.6;ValveBiped.Bip01_L_Hand|ValveBiped.Bip01_L_Forearm|21.5 -5.5 42.5;ValveBiped.Bip01_L_Finger3|ValveBiped.Bip01_L_Hand|23.8 -9.2 39.1;ValveBiped.Bip01_L_Finger31|ValveBiped.Bip01_L_Finger3|26.2 -12.1 35.5;ValveBiped.Bip01_L_Finger32|ValveBiped.Bip01_L_Finger31|27.7 -14 33.2;ValveBiped.Bip01_L_Finger1|ValveBiped.Bip01_L_Hand|23.6 -10.7 40.8;ValveBiped.Bip01_L_Finger11|ValveBiped.Bip01_L_Finger1|26 -14.8 38.4;ValveBiped.Bip01_L_Finger12|ValveBiped.Bip01_L_Finger11|27.3 -17.2 37.0;ValveBiped.Bip01_L_Finger2|ValveBiped.Bip01_L_Hand|24 -9.9 39.9;ValveBiped.Bip01_L_Finger21|ValveBiped.Bip01_L_Finger2|26.4 -13.9 36.7;ValveBiped.Bip01_L_Finger22|ValveBiped.Bip01_L_Finger21|27.9 -16.2 34.8;ValveBiped.Bip01_R_Clavicle|ValveBiped.Bip01_Spine4|-2.6 3.9 60.0;ValveBiped.Bip01_R_UpperArm|ValveBiped.Bip01_R_Clavicle|-8.4 3.8 58.3;ValveBiped.Bip01_R_Forearm|ValveBiped.Bip01_R_UpperArm|-16.5 3.4 48.6;ValveBiped.Bip01_R_Hand|ValveBiped.Bip01_R_Forearm|-21.5 -5.3 42.7;ValveBiped.Bip01_R_Finger3|ValveBiped.Bip01_R_Hand|-24 -9.1 38.9;ValveBiped.Bip01_R_Finger31|ValveBiped.Bip01_R_Finger3|-26.4 -12 35.4;ValveBiped.Bip01_R_Finger32|ValveBiped.Bip01_R_Finger31|-27.9 -13.9 33.2;ValveBiped.Bip01_R_Finger2|ValveBiped.Bip01_R_Hand|-24.1 -10.1 39.7;ValveBiped.Bip01_R_Finger21|ValveBiped.Bip01_R_Finger2|-26.5 -13.9 36.5;ValveBiped.Bip01_R_Finger22|ValveBiped.Bip01_R_Finger21|-27.9 -16.3 34.6;ValveBiped.Bip01_R_Finger1|ValveBiped.Bip01_R_Hand|-23.6 -10.7 40.7;ValveBiped.Bip01_R_Finger11|ValveBiped.Bip01_R_Finger1|-25.9 -14.8 38.3;ValveBiped.Bip01_R_Finger12|ValveBiped.Bip01_R_Finger11|-27.2 -17.3 36.8;ValveBiped.HC_BodyCube|ValveBiped.Bip01_Spine4|0.6 5 66.2;ValveBiped.HC_HeadCube|ValveBiped.HC_BodyCube|0.7 1.8 64.1;ValveBiped.HC_BoneLF|ValveBiped.HC_HeadCube|4.6 1.8 64.0;ValveBiped.HC_BoneLF1|ValveBiped.HC_BoneLF|13.5 -5.4 57.7;ValveBiped.HC_BoneRF|ValveBiped.HC_HeadCube|-3.2 1.7 64.1;ValveBiped.HC_BoneRF1|ValveBiped.HC_BoneRF|-12.5 -5.2 57.9;ValveBiped.HC_BoneLB|ValveBiped.HC_BodyCube|3.6 9.3 66.8;ValveBiped.HC_BoneLB1|ValveBiped.HC_BoneLB|11 15.6 69.5;ValveBiped.HC_BoneLB2|ValveBiped.HC_BoneLB1|14.3 15 59.7;ValveBiped.HC_BoneRB|ValveBiped.HC_BodyCube|-2.1 9.3 66.8;ValveBiped.HC_BoneRB1|ValveBiped.HC_BoneRB|-8.5 16.8 69.0;ValveBiped.HC_BoneRB2|ValveBiped.HC_BoneRB1|-12.4 15.8 59.6" );
		rigs.Add( "hl2 classic zombie torso=NotBody=" + "ValveBiped.Bip01_Spine||0 4.5 41.7;ValveBiped.Bip01_Spine1|ValveBiped.Bip01_Spine|0 4.9 45.8;ValveBiped.Bip01_Spine2|ValveBiped.Bip01_Spine1|0 5.3 49.4;ValveBiped.Bip01_Spine4|ValveBiped.Bip01_Spine2|0 5.4 58.6;ValveBiped.Bip01_Neck1|ValveBiped.Bip01_Spine4|0 4.8 61.7;ValveBiped.Bip01_Head1|ValveBiped.Bip01_Neck1|0 6.1 62.9;ValveBiped.Bip01_L_Clavicle|ValveBiped.Bip01_Spine4|2.6 3.9 60.0;ValveBiped.Bip01_L_UpperArm|ValveBiped.Bip01_L_Clavicle|8.4 3.9 58.3;ValveBiped.Bip01_L_Forearm|ValveBiped.Bip01_L_UpperArm|15.9 3.7 49.4;ValveBiped.Bip01_L_Hand|ValveBiped.Bip01_L_Forearm|21.4 -4.8 42.8;ValveBiped.Bip01_L_Finger3|ValveBiped.Bip01_L_Hand|21.5 -8.4 38.5;ValveBiped.Bip01_L_Finger31|ValveBiped.Bip01_L_Finger3|18.5 -10.6 34.4;ValveBiped.Bip01_L_Finger32|ValveBiped.Bip01_L_Finger31|14.8 -9.6 34.8;ValveBiped.Bip01_L_Finger2|ValveBiped.Bip01_L_Hand|21.4 -9.3 39.1;ValveBiped.Bip01_L_Finger21|ValveBiped.Bip01_L_Finger2|17.9 -12.1 35.0;ValveBiped.Bip01_L_Finger22|ValveBiped.Bip01_L_Finger21|14.8 -10.9 35.3;ValveBiped.Bip01_L_Finger1|ValveBiped.Bip01_L_Hand|20.9 -10 40.0;ValveBiped.Bip01_L_Finger11|ValveBiped.Bip01_L_Finger1|17.4 -13.5 37.3;ValveBiped.Bip01_L_Finger12|ValveBiped.Bip01_L_Finger11|14.8 -12.1 36.7;ValveBiped.Bip01_R_Clavicle|ValveBiped.Bip01_Spine4|-2.6 3.9 60.0;ValveBiped.Bip01_R_UpperArm|ValveBiped.Bip01_R_Clavicle|-8.4 3.9 58.3;ValveBiped.Bip01_R_Forearm|ValveBiped.Bip01_R_UpperArm|-15.9 3.7 49.4;ValveBiped.Bip01_R_Hand|ValveBiped.Bip01_R_Forearm|-21.4 -4.8 42.8;ValveBiped.Bip01_R_Finger3|ValveBiped.Bip01_R_Hand|-24.9 -8.6 39.7;ValveBiped.Bip01_R_Finger31|ValveBiped.Bip01_R_Finger3|-24.9 -12.7 36.8;ValveBiped.Bip01_R_Finger32|ValveBiped.Bip01_R_Finger31|-21.2 -14.4 36.8;ValveBiped.Bip01_R_Finger2|ValveBiped.Bip01_R_Hand|-25.3 -9.2 40.7;ValveBiped.Bip01_R_Finger21|ValveBiped.Bip01_R_Finger2|-25.2 -14.1 38.0;ValveBiped.Bip01_R_Finger22|ValveBiped.Bip01_R_Finger21|-22.1 -15.1 37.7;ValveBiped.Bip01_R_Finger1|ValveBiped.Bip01_R_Hand|-25 -9.7 41.9;ValveBiped.Bip01_R_Finger11|ValveBiped.Bip01_R_Finger1|-25.1 -14.9 40.6;ValveBiped.Bip01_R_Finger12|ValveBiped.Bip01_R_Finger11|-22.3 -15.7 39.4;ValveBiped.HC_Body_Bone|ValveBiped.Bip01_Spine4|2.4 2 66.8;ValveBiped.HC_Head_Bone|ValveBiped.HC_Body_Bone|1.7 -0.3 62.7;ValveBiped.HC_FangL_Bone1|ValveBiped.HC_Head_Bone|4.8 -2 61.5;ValveBiped.HC_FangL_Bone2|ValveBiped.HC_FangL_Bone1|3.8 0.2 58.7;ValveBiped.HC_FangR_Bone1|ValveBiped.HC_Head_Bone|-1.6 -2.2 62.5;ValveBiped.HC_FangR_Bone2|ValveBiped.HC_FangR_Bone1|-1.6 0 59.6" );
		rigs.Add( "hl2 combine dropship=NotBody=" + "D_ship.Pelvis||0 91.7 119.1;D_ship.Leg1_R|D_ship.Pelvis|-40.9 101.4 104.5;D_ship.Leg2_R|D_ship.Leg1_R|-82.3 103 110.9;D_ship.Ankle_R|D_ship.Leg2_R|-117.2 104.4 87.5;D_ship.Toe1_R1|D_ship.Ankle_R|-151.5 64.1 43.2;D_ship.Toe2_R1|D_ship.Toe1_R1|-157.1 45.5 18.9;D_ship.Toe1_R2|D_ship.Ankle_R|-176.4 106.4 47.0;D_ship.Toe2_R2|D_ship.Toe1_R2|-191.5 104.7 22.0;D_ship.Toe1_R3|D_ship.Ankle_R|-150.8 145.7 44.3;D_ship.Toe2_R3|D_ship.Toe1_R3|-154.9 162.8 19.4;D_ship.FootThruster_R|D_ship.Ankle_R|-127.5 104.8 38.6;D_ship.Spine1|D_ship.Pelvis|0 53.8 117.6;D_ship.Sucker1_Rear_R|D_ship.Spine1|-66.2 9.7 98.9;D_ship.Sucker2_Rear_R|D_ship.Sucker1_Rear_R|-121.1 8.6 96.0;D_ship.Sucker_Wrist_Rear_R|D_ship.Sucker2_Rear_R|-140.6 8.2 62.0;D_ship.Sucker1_Front_R|D_ship.Spine1|-56.9 -26.3 94.3;D_ship.Sucker2_Front_R|D_ship.Sucker1_Front_R|-108.6 -50.2 93.8;D_ship.Sucker_Wrist_Front_R|D_ship.Sucker2_Front_R|-126.9 -58.6 59.5;D_ship.Spine2|D_ship.Spine1|0 -42 112.0;D_ship.Arm1_R|D_ship.Spine2|-43.1 -52.6 88.6;D_ship.Arm2_R|D_ship.Arm1_R|-105.8 -108.4 90.2;D_ship.Pinky1_R|D_ship.Arm2_R|-162.3 -143 71.5;D_ship.Pinky2_R|D_ship.Pinky1_R|-156 -141.7 66.4;D_ship.Index1_R|D_ship.Arm2_R|-150 -160.7 72.7;D_ship.Index2_R|D_ship.Index1_R|-145.7 -157.8 68.5;D_ship.Blade_R|D_ship.Arm2_R|-211.9 -200.4 84.5;D_ship.Arm1_L|D_ship.Spine2|43.1 -52.6 88.6;D_ship.Arm2_L|D_ship.Arm1_L|105.8 -108.4 90.2;D_ship.Pinky1_L|D_ship.Arm2_L|162.3 -143 71.5;D_ship.Pinky2_L|D_ship.Pinky1_L|156 -141.7 66.4;D_ship.Index1_L|D_ship.Arm2_L|150 -160.7 72.7;D_ship.Index2_L|D_ship.Index1_L|145.7 -157.8 68.5;D_ship.Blade_L|D_ship.Arm2_L|211.9 -200.4 84.5;D_ship.Sucker1_Rear_L|D_ship.Spine1|66.2 9.7 98.9;D_ship.Sucker2_Rear_L|D_ship.Sucker1_Rear_L|121.1 8.6 96.0;D_ship.Sucker_Wrist_Rear_L|D_ship.Sucker2_Rear_L|140.6 8.2 62.0;D_ship.Sucker1_Front_L|D_ship.Spine1|56.9 -26.3 94.3;D_ship.Sucker2_Front_L|D_ship.Sucker1_Front_L|108.6 -50.2 93.8;D_ship.Sucker_Wrist_Front_L|D_ship.Sucker2_Front_L|126.9 -58.6 59.5;D_ship.cargo_attachment|D_ship.Spine1|0.4 -4 23.4;D_ship.Thruster1_R|D_ship.Pelvis|-35.3 140.8 128.9;D_ship.Thruster2_R|D_ship.Thruster1_R|-51.2 198.7 153.8;D_ship.Thruster_R_Vent3|D_ship.Thruster2_R|-77.6 391.4 170.3;D_ship.Thruster_R_Vent2|D_ship.Thruster2_R|-103.8 384.7 198.9;D_ship.Thruster_R_Vent1|D_ship.Thruster2_R|-128.2 382.7 170.5;D_ship.RearThruster_R|D_ship.Thruster2_R|-95.2 357.2 180.2;D_ship.Thruster1_L|D_ship.Pelvis|35.3 140.8 128.9;D_ship.Thruster2_L|D_ship.Thruster1_L|51.2 198.7 153.8;D_ship.Thruster_L_Vent1|D_ship.Thruster2_L|77.6 391.4 170.3;D_ship.Thruster_L_Vent2|D_ship.Thruster2_L|103.8 384.7 198.9;D_ship.Thruster_L_Vent3|D_ship.Thruster2_L|128.2 382.7 170.5;D_ship.RearThruster_L|D_ship.Thruster2_L|95.2 357.2 180.2;D_ship.Leg1_L|D_ship.Pelvis|40.9 101.4 104.5;D_ship.Leg2_L|D_ship.Leg1_L|82.3 103 110.9;D_ship.Ankle_L|D_ship.Leg2_L|117.2 104.4 87.5;D_ship.Toe1_L1|D_ship.Ankle_L|151.5 64.1 43.2;D_ship.Toe2_L1|D_ship.Toe1_L1|157.1 45.5 18.9;D_ship.Toe1_L2|D_ship.Ankle_L|176.4 106.4 47.0;D_ship.Toe2_L2|D_ship.Toe1_L2|191.5 104.7 22.0;D_ship.Toe1_L3|D_ship.Ankle_L|150.8 145.7 44.3;D_ship.Toe2_L3|D_ship.Toe1_L3|154.9 162.8 19.4;D_ship.FootThruster_L|D_ship.Ankle_L|127.5 104.8 38.6;D_ship||0 0 0.0;D_ship.Leg_R_Root|D_ship.Pelvis|-40.9 101.4 104.5;D_ship.Leg_R_eff|D_ship.Leg2_R|-117.2 104.4 87.5;D_ship.Ankle_R_Root|D_ship.Leg_R_eff|-117.2 104.4 87.5;D_ship.Spine_Root|D_ship.Pelvis|0 53.8 117.6;D_ship.Spine_eff|D_ship.Spine2|0 -82.9 98.6;D_ship.Arm_R_Root|D_ship.Spine_eff|-43.1 -52.6 88.6;D_ship.Arm_L_Root|D_ship.Spine_eff|43.1 -52.6 88.6;D_ship.Thruster1_R_Root|D_ship.Pelvis|-35.3 140.8 128.9;D_ship.Thruster1_R_eff|D_ship.Thruster1_R|-51.2 198.7 153.8;D_ship.Thruster2_R_Root|D_ship.Thruster1_R_eff|-51.2 198.7 153.8;D_ship.Thruster1_L_Root|D_ship.Pelvis|35.3 140.8 128.9;D_ship.Thruster1_L_eff|D_ship.Thruster1_L|51.2 198.7 153.8;D_ship.Thruster2_L_Root|D_ship.Thruster1_L_eff|51.2 198.7 153.8;D_ship.Leg_L_Root|D_ship.Pelvis|40.9 101.4 104.5;D_ship.Leg_L_eff|D_ship.Leg2_L|117.2 104.4 87.5;D_ship.Ankle_L_Root|D_ship.Leg_L_eff|117.2 104.4 87.5" );
		rigs.Add( "so joo-hee=Human=" + "root_IK||0.20 0.00 0.00;aim_matrix_01|root_IK|5.91 0.00 11.81;hand_R_IK_attach|root_IK|0.20 0.00 0.00;hand_R_IK_target|hand_R_IK_attach|1.34 -17.04 39.49;hand_L_IK_attach|root_IK|0.20 0.00 0.00;hand_L_IK_target|hand_L_IK_attach|1.34 17.04 39.49;Bip001||0.00 -0.00 38.10;pelvis|Bip001|0.00 0.00 38.10;spine_0|pelvis|1.63 -0.00 42.47;spine_1|spine_0|1.64 -0.00 45.75;spine_2|spine_1|1.53 -0.00 48.09;neck_0|spine_2|-1.17 -0.00 55.62;head|neck_0|-1.17 -0.00 58.58;eye_L|head|1.06 1.18 61.20;eye_R|head|1.06 -1.18 61.20;clavicle_L|spine_2|-0.62 0.82 54.29;arm_upper_L|clavicle_L|-1.08 4.50 53.98;arm_upper_L_twist1|arm_upper_L|-1.47 7.41 50.12;arm_lower_L|arm_upper_L|-1.86 10.33 46.26;arm_lower_L_twist0|arm_lower_L|-1.86 10.33 46.26;hand_L|arm_lower_L|1.34 17.04 39.49;hold_L|hand_L|277.71 16.93 39.25;clavicle_R|spine_2|-0.62 -0.82 54.29;arm_upper_R|clavicle_R|-1.08 -4.50 53.98;arm_upper_R_twist1|arm_upper_R|-1.47 -7.41 50.12;arm_lower_R|arm_upper_R|-1.86 -10.33 46.26;arm_lower_R_twist0|arm_lower_R|-1.86 -10.33 46.26;hand_R|arm_lower_R|1.34 -17.04 39.49;hold_R|hand_R|277.71 -16.93 39.25;leg_upper_R|pelvis|0.00 -3.93 38.10;leg_upper_R_twist1|leg_upper_R|-0.18 -4.89 29.74;leg_lower_R|leg_upper_R|-0.35 -5.86 21.39;leg_lower_R_twist0|leg_lower_R|-0.35 -5.86 21.39;ankle_R|leg_lower_R|-1.70 -7.55 5.88;ball_R|ankle_R|0.67 -7.87 0.10;leg_upper_L|pelvis|0.00 3.93 38.10;leg_upper_L_twist1|leg_upper_L|-0.18 4.89 29.74;leg_lower_L|leg_upper_L|-0.35 5.86 21.39;leg_lower_L_twist0|leg_lower_L|-0.35 5.86 21.39;ankle_L|leg_lower_L|-1.70 7.55 5.88;ball_L|ankle_L|0.67 7.87 0.10;foot_R_IK_target|root_IK|-1.70 -7.55 5.88;foot_L_IK_target|root_IK|-1.70 7.55 5.88;Bone_Earring_001|head|-0.70 -2.05 59.63;Bone_Earring_002|Bone_Earring_001|-0.63 -2.05 58.31;Bone_Hair_BL_001|head|-4.49 1.56 62.09;Bone_Hair_BL_002|Bone_Hair_BL_001|-5.05 1.80 56.28;Bone_Hair_BL_003|Bone_Hair_BL_002|-5.40 1.76 51.14;Bone_Hair_BR_001|head|-4.37 -1.55 62.19;Bone_Hair_BR_002|Bone_Hair_BR_001|-5.08 -2.26 56.44;Bone_Hair_BR_003|Bone_Hair_BR_002|-5.46 -2.99 51.35;Bone_Hair_FL_001|head|0.97 -0.02 64.63;Bone_Hair_FL_002|Bone_Hair_FL_001|1.67 1.41 62.82;Bone_Hair_FL_003|Bone_Hair_FL_002|1.06 2.35 61.21;Bone_Hair_SL_001|head|-2.42 2.46 59.56;Bone_Hair_SL_002|Bone_Hair_SL_001|-0.60 2.76 57.20;Bone_Hair_SL_003|Bone_Hair_SL_002|2.02 3.21 55.57;Bone_Hair_SL_004|Bone_Hair_SL_003|4.92 3.71 54.27;arm_lower_L_twist1|arm_lower_L|-0.26 13.69 42.88;finger_thumb_0_L|hand_L|2.12 16.93 39.25;finger_thumb_1_L|finger_thumb_0_L|3.00 17.32 38.33;finger_thumb_2_L|finger_thumb_1_L|3.30 17.60 37.79;finger_index_meta_L|hand_L|2.01 17.64 38.81;finger_index_0_L|finger_index_meta_L|2.46 18.36 38.07;finger_index_1_L|finger_index_0_L|2.69 18.79 37.16;finger_index_2_L|finger_index_1_L|2.78 18.73 36.46;finger_middle_meta_L|hand_L|1.76 17.74 38.75;finger_middle_0_L|finger_middle_meta_L|1.99 18.53 38.02;finger_middle_1_L|finger_middle_0_L|2.13 18.82 36.87;finger_middle_2_L|finger_middle_1_L|2.22 18.68 36.05;finger_ring_meta_L|hand_L|1.48 17.75 38.71;finger_ring_0_L|finger_ring_meta_L|1.53 18.45 37.92;finger_ring_1_L|finger_ring_0_L|1.60 18.78 36.83;finger_ring_2_L|finger_ring_1_L|1.71 18.72 36.17;finger_pinky_meta_L|hand_L|1.22 17.71 38.65;finger_pinky_0_L|finger_pinky_meta_L|1.16 18.20 37.69;finger_pinky_1_L|finger_pinky_0_L|1.17 18.42 36.89;finger_pinky_2_L|finger_pinky_1_L|1.23 18.39 36.30;hand_R_to_L_ikrule|hand_L|1.34 -17.04 39.49;Bip001_L_ForeTwist|arm_lower_L|-1.86 10.33 46.26;Bone_L_Sleeve|arm_lower_L|-1.86 10.33 46.26;Bone_L_Wrist_001|arm_lower_L|0.50 15.28 41.27;Bone_L_Wrist_002|Bone_L_Wrist_001|1.08 16.47 40.05;Bone_L_Elbow|arm_upper_L|-1.86 10.33 46.26;Bone_L_UpperArm_001|arm_upper_L|-1.08 4.50 53.98;Bone_L_UpperArm_002|Bone_L_UpperArm_001|-1.41 6.96 50.73;arm_lower_R_twist1|arm_lower_R|-0.26 -13.69 42.88;finger_thumb_0_R|hand_R|2.12 -16.93 39.25;finger_thumb_1_R|finger_thumb_0_R|3.00 -17.32 38.33;finger_thumb_2_R|finger_thumb_1_R|3.30 -17.60 37.79;finger_index_meta_R|hand_R|2.01 -17.64 38.81;finger_index_0_R|finger_index_meta_R|2.46 -18.36 38.07;finger_index_1_R|finger_index_0_R|2.69 -18.79 37.16;finger_index_2_R|finger_index_1_R|2.78 -18.73 36.46;finger_middle_meta_R|hand_R|1.76 -17.74 38.75;finger_middle_0_R|finger_middle_meta_R|1.99 -18.53 38.02;finger_middle_1_R|finger_middle_0_R|2.13 -18.82 36.87;finger_middle_2_R|finger_middle_1_R|2.22 -18.68 36.05;finger_ring_meta_R|hand_R|1.48 -17.75 38.71;finger_ring_0_R|finger_ring_meta_R|1.53 -18.45 37.92;finger_ring_1_R|finger_ring_0_R|1.60 -18.78 36.83;finger_ring_2_R|finger_ring_1_R|1.71 -18.71 36.17;finger_pinky_meta_R|hand_R|1.22 -17.71 38.65;finger_pinky_0_R|finger_pinky_meta_R|1.16 -18.20 37.69;finger_pinky_1_R|finger_pinky_0_R|1.17 -18.42 36.89;finger_pinky_2_R|finger_pinky_1_R|1.23 -18.39 36.30;hand_L_to_R_ikrule|hand_R|1.34 17.04 39.49;Bip001_R_ForeTwist|arm_lower_R|-1.86 -10.33 46.26;Bone_R_Sleeve|arm_lower_R|-1.86 -10.33 46.26;Bone_R_Wrist_001|arm_lower_R|0.50 -15.27 41.28;Bone_R_Wrist_002|Bone_R_Wrist_001|1.08 -16.49 40.05;Bone_R_Elbow|arm_upper_R|-1.86 -10.33 46.26;Bone_R_UpperArm_001|arm_upper_R|-1.08 -4.50 53.98;Bone_R_UpperArm_002|Bone_R_UpperArm_001|-1.41 -6.96 50.73;Bone_Necklace_001|spine_2|0.13 -0.00 56.20;Bone_Necklace_002|Bone_Necklace_001|1.60 -0.00 55.47;Root_Breasts|spine_2|1.97 -0.00 53.05;Bone_L_Breast_001|Root_Breasts|1.10 2.07 53.55;Bone_L_Breast_002|Bone_L_Breast_001|4.45 2.66 51.25;Bone_R_Breast_001|Root_Breasts|1.10 -2.07 53.55;Bone_R_Breast_002|Bone_R_Breast_001|4.45 -2.66 51.25;leg_lower_R_twist1|leg_lower_R|-1.02 -6.70 13.64;Root_R_CalfShape|leg_lower_R|-1.70 -7.55 5.88;Bone_R_CalfShape|Root_R_CalfShape|-1.70 -7.55 5.88;Bip001_RThighTwist|leg_upper_R|0.00 -3.93 38.10;Bone_R_Knee|leg_upper_R|-0.35 -5.86 21.39;Root_Skirt_R|leg_upper_R|0.00 -3.93 38.10;Bone_Skirt_BR_001|Root_Skirt_R|-5.14 -3.82 36.98;Bone_Skirt_BR_002|Bone_Skirt_BR_001|-3.97 -3.78 32.95;Bone_Skirt_BR_003|Bone_Skirt_BR_002|-3.63 -3.81 29.92;Bone_Skirt_FC_001|Root_Skirt_R|4.79 -3.38 37.36;Bone_Skirt_FC_002|Bone_Skirt_FC_001|5.14 -3.15 33.26;Bone_Skirt_FC_003|Bone_Skirt_FC_002|4.94 -2.96 29.74;Bone_Skirt_FR_001|Root_Skirt_R|3.68 -6.74 37.88;Bone_Skirt_FR_002|Bone_Skirt_FR_001|3.68 -7.26 33.77;Bone_Skirt_FR_003|Bone_Skirt_FR_002|3.44 -7.46 30.03;Bone_Skirt_SR_001|Root_Skirt_R|0.42 -7.38 37.87;Bone_Skirt_SR_002|Bone_Skirt_SR_001|0.33 -7.85 33.75;Bone_Skirt_SR_003|Bone_Skirt_SR_002|0.28 -7.92 30.00;leg_lower_L_twist1|leg_lower_L|-1.03 6.70 13.64;Root_L_CalfShape|leg_lower_L|-1.70 7.55 5.88;Bone_L_CalfShape|Root_L_CalfShape|-1.70 7.55 5.88;Bone_L_Knee|leg_upper_L|-0.35 5.86 21.39;Root_Skirt_L|leg_upper_L|0.00 3.93 38.10;Bone_Skirt_BL_001|Root_Skirt_L|-5.14 3.82 36.98;Bone_Skirt_BL_002|Bone_Skirt_BL_001|-3.97 3.78 32.95;Bone_Skirt_BL_003|Bone_Skirt_BL_002|-3.63 3.81 29.92;Bone_Skirt_FL_001|Root_Skirt_L|4.90 3.66 37.31;Bone_Skirt_FL_002|Bone_Skirt_FL_001|5.04 4.08 33.37;Bone_Skirt_FL_003|Bone_Skirt_FL_002|4.84 4.42 30.14;Bone_Skirt_SL_001|Root_Skirt_L|0.42 7.38 37.87;Bone_Skirt_SL_002|Bone_Skirt_SL_001|0.32 7.92 33.76;Bone_Skirt_SL_003|Bone_Skirt_SL_002|0.26 8.02 30.54;Bip001_LThighTwist|leg_upper_L|0.00 3.93 38.10;Root_L_Hip|pelvis|0.00 3.93 38.10;Bone_L_Hip|Root_L_Hip|-3.09 3.33 37.00;Root_R_Hip|pelvis|0.00 -3.93 38.10;Bone_R_Hip|Root_R_Hip|-3.09 -3.33 37.00" );
		return rigs;
	}
}
