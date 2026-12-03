/// <summary>
/// The places on the body an effect can come from (<c>Joint.Head</c>, ...), the part of the body each belongs to (what
/// the Effects page filters by), and the bones or attachments each is found at on a model, most specific first: the
/// citizen's names, then common ones. Crown sits above the head and Ground under the body (see
/// <see cref="PicassoFxBody"/>).
/// </summary>
public sealed class PicassoFxJoints
{
	public const int Head = 0;
	public const int Eyes = 1;
	public const int Crown = 2;
	public const int Neck = 3;
	public const int Chest = 4;
	public const int Hips = 5;
	public const int LeftElbow = 6;
	public const int RightElbow = 7;
	public const int LeftHand = 8;
	public const int RightHand = 9;
	public const int LeftKnee = 10;
	public const int RightKnee = 11;
	public const int LeftFoot = 12;
	public const int RightFoot = 13;
	public const int Ground = 14;
	/// <summary>The held weapon, and its muzzle (the world model's, the view model's in first person); without a weapon, the right hand.</summary>
	public const int Weapon = 15;
	public const int Muzzle = 16;

	/// <summary>The joints' names, by id.</summary>
	public List<string> Names { get; set; } = new List<string>
	{
		"Head", "Eyes", "Crown", "Neck", "Chest", "Hips", "LeftElbow", "RightElbow", "LeftHand", "RightHand",
		"LeftKnee", "RightKnee", "LeftFoot", "RightFoot", "Ground", "Weapon", "Muzzle",
	};

	/// <summary>The part of the body each joint belongs to, by id; the parts the Effects page and the workshop filter by. The ground under the body counts as the feet, the weapon as the hands.</summary>
	public List<string> PartOf { get; set; } = new List<string>
	{
		"Head", "Face", "Head", "Torso", "Torso", "Torso", "Arms", "Arms", "Hands", "Hands",
		"Legs", "Legs", "Feet", "Feet", "Feet", "Hands", "Hands",
	};

	/// <summary>Every part, in the page's order.</summary>
	public List<string> Parts { get; set; } = new List<string> { "Head", "Face", "Torso", "Arms", "Hands", "Legs", "Feet" };

	/// <summary>Where each joint is found, by id: names tried in turn, as an attachment then as a bone. Empty for Ground.</summary>
	public List<List<string>> Points { get; set; } = new List<List<string>>
	{
		new List<string> { "head", "Head", "bip01_head", "mixamorig:Head" },
		new List<string> { "eyes", "eye", "head", "Head", "bip01_head" },
		new List<string> { "head", "Head", "bip01_head", "mixamorig:Head" },
		new List<string> { "neck_0", "neck", "Neck", "bip01_neck", "mixamorig:Neck" },
		new List<string> { "spine_2", "chest", "spine2", "Spine2", "bip01_spine2", "mixamorig:Spine2", "spine_1" },
		new List<string> { "pelvis", "Pelvis", "hips", "Hips", "bip01_pelvis", "mixamorig:Hips" },
		new List<string> { "arm_lower_L", "forearm_L", "LeftForeArm", "bip01_l_forearm", "mixamorig:LeftForeArm", "lowerarm_l" },
		new List<string> { "arm_lower_R", "forearm_R", "RightForeArm", "bip01_r_forearm", "mixamorig:RightForeArm", "lowerarm_r" },
		new List<string> { "hand_L", "hand_l", "LeftHand", "bip01_l_hand", "mixamorig:LeftHand" },
		new List<string> { "hand_R", "hand_r", "RightHand", "bip01_r_hand", "mixamorig:RightHand" },
		new List<string> { "leg_lower_L", "calf_L", "LeftLeg", "bip01_l_calf", "mixamorig:LeftLeg", "knee_l" },
		new List<string> { "leg_lower_R", "calf_R", "RightLeg", "bip01_r_calf", "mixamorig:RightLeg", "knee_r" },
		new List<string> { "foot_L", "foot_l", "ankle_L", "LeftFoot", "bip01_l_foot", "mixamorig:LeftFoot" },
		new List<string> { "foot_R", "foot_r", "ankle_R", "RightFoot", "bip01_r_foot", "mixamorig:RightFoot" },
		new List<string>(),
		// Weapon and Muzzle: the right hand, until a weapon is held (see PicassoFxBody)
		new List<string> { "hold_R", "hand_R", "hand_r", "RightHand", "bip01_r_hand", "mixamorig:RightHand" },
		new List<string> { "hold_R", "hand_R", "hand_r", "RightHand", "bip01_r_hand", "mixamorig:RightHand" },
	};

	/// <summary>
	/// A bone name with its rig's prefix, case and separators taken off ("bip_spine_2", "ValveBiped.Bip01_Spine2" and
	/// "mixamorig:Spine2" are all "spine2"), so a joint's names find the same bone on rigs that spell it their own way.
	/// </summary>
	public static string Plain( string name )
	{
		var plain = (name ?? "").ToLowerInvariant();
		foreach ( var prefix in new string[] { "valvebiped.", "mixamorig:", "bip01_", "bip01 ", "bip_" } )
			if ( plain.StartsWith( prefix ) ) plain = plain.Substring( prefix.Length );
		return plain.Replace( "_", "" ).Replace( " ", "" ).Replace( ".", "" );
	}

	/// <summary>How far above the head the crown is, in citizen units (scaled with the body).</summary>
	public const float CrownRise = 9f;

	/// <summary>The part <paramref name="joint"/> belongs to, or "" for no joint.</summary>
	public string Part( int joint ) => joint >= 0 && joint < PartOf.Count ? PartOf[joint] : "";

	/// <summary>
	/// Whether an effect on <paramref name="joint"/> stays in your own first-person view: the hands, the held weapon (its
	/// muzzle) and the held weapon's named parts (<c>Weapon.Part( "Front" )</c>, placed on the first-person model there).
	/// The rest of the body is hidden from your first-person camera, and its effects with it.
	/// </summary>
	public static bool SeenInFirstPerson( int joint ) => joint == LeftHand || joint == RightHand || joint == Weapon || joint == Muzzle || PicassoFxGearCalls.IsPart( joint );
}
