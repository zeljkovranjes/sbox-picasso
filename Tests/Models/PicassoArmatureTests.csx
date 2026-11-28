/// <summary>
/// Engine-free checks of <see cref="PicassoArmature"/>: rigs of every common naming (the citizen, Valve's biped,
/// Mixamo, Unreal's mannequin, Blender's), animals, birds, props and vehicles, and the citizen bone mapping.
/// Rigs written as "name|parent|x y z" lines (bind positions, Z up); the real dumps are in
/// <see cref="PicassoArmatureRigs"/>. <see cref="Run"/> returns the failures.
/// </summary>
public static class PicassoArmatureTests
{
	public static List<string> Run()
	{
		var failures = new List<string>();

		// Humans by naming convention
		Expect( failures, "valve biped", PicassoArmatureRigs.ValveBiped(), PicassoModelKind.Human );
		Expect( failures, "mixamo", PicassoArmatureRigs.Mixamo(), PicassoModelKind.Human );
		Expect( failures, "unreal mannequin", PicassoArmatureRigs.Mannequin(), PicassoModelKind.Human );
		Expect( failures, "blender", PicassoArmatureRigs.Blender(), PicassoModelKind.Human );

		// A human with wings and a tail is still a human; one missing an arm is only part of a body (the owner's rule,
		// 2026-11-28: a human needs a pelvis, a spine, a head, both arms and both legs)
		Expect( failures, "winged human", PicassoArmatureRigs.Mixamo() + "\nWing.L|mixamorig:Spine2|-5 -5 140\nWing.R|mixamorig:Spine2|5 -5 140\nTail_01|mixamorig:Hips|0 -10 95\nTail_02|Tail_01|0 -20 90", PicassoModelKind.Human );
		Expect( failures, "one-armed human", Without( PicassoArmatureRigs.Mannequin(), "_r", "arm", "hand", "clavicle" ), PicassoModelKind.NotBody );

		// Parts of a body: first-person arms, a pair of hands, a bust
		Expect( failures, "first-person arms", """
			ValveBiped.Bip01_Spine4||0 0 56
			ValveBiped.Bip01_L_Clavicle|ValveBiped.Bip01_Spine4|2 0 58
			ValveBiped.Bip01_L_UpperArm|ValveBiped.Bip01_L_Clavicle|7 0 58
			ValveBiped.Bip01_L_Forearm|ValveBiped.Bip01_L_UpperArm|18 0 58
			ValveBiped.Bip01_L_Hand|ValveBiped.Bip01_L_Forearm|28 0 58
			ValveBiped.Bip01_L_Finger0|ValveBiped.Bip01_L_Hand|30 1 58
			ValveBiped.Bip01_L_Finger1|ValveBiped.Bip01_L_Hand|31 0 58
			ValveBiped.Bip01_L_Finger2|ValveBiped.Bip01_L_Hand|31 0 57
			ValveBiped.Bip01_R_Clavicle|ValveBiped.Bip01_Spine4|-2 0 58
			ValveBiped.Bip01_R_UpperArm|ValveBiped.Bip01_R_Clavicle|-7 0 58
			ValveBiped.Bip01_R_Forearm|ValveBiped.Bip01_R_UpperArm|-18 0 58
			ValveBiped.Bip01_R_Hand|ValveBiped.Bip01_R_Forearm|-28 0 58
			ValveBiped.Bip01_R_Finger0|ValveBiped.Bip01_R_Hand|-30 1 58
			ValveBiped.Bip01_R_Finger1|ValveBiped.Bip01_R_Hand|-31 0 58
			ValveBiped.Bip01_R_Finger2|ValveBiped.Bip01_R_Hand|-31 0 57
			""", PicassoModelKind.NotBody );
		Expect( failures, "a VR hand", """
			hand_R||0 0 0
			wrist_R|hand_R|0 1 0
			thumb_0_R|hand_R|1 1 0
			thumb_1_R|thumb_0_R|2 2 0
			index_0_R|hand_R|1 3 0
			index_1_R|index_0_R|1 4 0
			middle_0_R|hand_R|0 3 0
			middle_1_R|middle_0_R|0 4 0
			ring_0_R|hand_R|-1 3 0
			ring_1_R|ring_0_R|-1 4 0
			""", PicassoModelKind.NotBody );
		Expect( failures, "a bust (no legs)", """
			pelvis||0 0 38
			spine_0|pelvis|0 0 44
			spine_1|spine_0|0 0 50
			neck_0|spine_1|0 0 60
			head|neck_0|0 0 64
			clavicle_L|spine_1|2 0 58
			arm_upper_L|clavicle_L|7 0 58
			arm_lower_L|arm_upper_L|18 0 58
			hand_L|arm_lower_L|28 0 58
			clavicle_R|spine_1|-2 0 58
			arm_upper_R|clavicle_R|-7 0 58
			arm_lower_R|arm_upper_R|-18 0 58
			hand_R|arm_lower_R|-28 0 58
			""", PicassoModelKind.NotBody );

		// HL2's own birds, as dumped from the mounted game (their wings are arm bones; talons and tarsi tell)
		Expect( failures, "hl2 crow", """
			Crow.Body||0 0 8
			Crow.Tail_L|Crow.Body|1 -6 8
			Crow.Head|Crow.Body|0 6 11
			Crow.Clavical_L|Crow.Body|1 2 9
			Crow.Humerus_L|Crow.Clavical_L|2 2 9
			Crow.Ulna_L|Crow.Humerus_L|4 1 9
			Crow.Phalanges1_L|Crow.Ulna_L|6 0 9
			Crow.Femur_L|Crow.Body|1 0 6
			Crow.Tibia_L|Crow.Femur_L|1 1 3
			Crow.Talon_L|Crow.Tibia_L|1 1 0
			Crow.Tail_R|Crow.Body|-1 -6 8
			Crow.Clavical_R|Crow.Body|-1 2 9
			Crow.Humerus_R|Crow.Clavical_R|-2 2 9
			Crow.Ulna_R|Crow.Humerus_R|-4 1 9
			Crow.Phalanges1_R|Crow.Ulna_R|-6 0 9
			Crow.Femur_R|Crow.Body|-1 0 6
			Crow.Tibia_R|Crow.Femur_R|-1 1 3
			Crow.Talon_R|Crow.Tibia_R|-1 1 0
			""", PicassoModelKind.Bird );
		Expect( failures, "hl2 seagull", """
			Seagull.Pelvis||0 0 8
			Seagull.Femur_L|Seagull.Pelvis|1 0 6
			Seagull.Tibia_L|Seagull.Femur_L|1 1 3
			Seagull.Tarsus_L|Seagull.Tibia_L|1 1 0
			Seagull.Tail|Seagull.Pelvis|0 -6 8
			Seagull.Neck|Seagull.Pelvis|0 4 10
			Seagull.Head|Seagull.Neck|0 6 12
			Seagull.Humerus_L|Seagull.Pelvis|1 2 9
			Seagull.Radius_L|Seagull.Humerus_L|4 1 9
			Seagull.Carpals_L|Seagull.Radius_L|6 0 9
			Seagull.Primaries_L|Seagull.Carpals_L|9 0 9
			Seagull.Humerus_R|Seagull.Pelvis|-1 2 9
			Seagull.Radius_R|Seagull.Humerus_R|-4 1 9
			Seagull.Carpals_R|Seagull.Radius_R|-6 0 9
			Seagull.Primaries_R|Seagull.Carpals_R|-9 0 9
			Seagull.Femur_R|Seagull.Pelvis|-1 0 6
			Seagull.Tibia_R|Seagull.Femur_R|-1 1 3
			Seagull.Tarsus_R|Seagull.Tibia_R|-1 1 0
			""", PicassoModelKind.Bird );

		// Animals and birds
		Expect( failures, "dog (front/hind)", PicassoArmatureRigs.Dog(), PicassoModelKind.Animal );
		Expect( failures, "horse (FL/RR)", PicassoArmatureRigs.Horse(), PicassoModelKind.Animal );
		Expect( failures, "cat (arm/leg on a level body)", PicassoArmatureRigs.Cat(), PicassoModelKind.Animal );
		Expect( failures, "raptor (two legs and a tail)", PicassoArmatureRigs.Raptor(), PicassoModelKind.Animal );
		Expect( failures, "crow", PicassoArmatureRigs.Crow(), PicassoModelKind.Bird );
		Expect( failures, "spider (eight legs)", PicassoArmatureRigs.Spider(), PicassoModelKind.Animal );

		// Not bodies
		Expect( failures, "prop (3 bones)", "root||0 0 0\nlid|root|0 0 10\nhinge|root|0 5 10", PicassoModelKind.NotBody );
		Expect( failures, "car", PicassoArmatureRigs.Car(), PicassoModelKind.NotBody );
		Expect( failures, "rope", PicassoArmatureRigs.Rope(), PicassoModelKind.NotBody );
		Expect( failures, "nothing", "", PicassoModelKind.NotBody );

		// Unknown positions: names alone decide
		var bare = Read( PicassoArmatureRigs.Mixamo(), false );
		if ( bare.Kind != PicassoModelKind.Human ) failures.Add( "Armature: Mixamo without positions is " + PicassoArmature.NameOf( bare.Kind ) );

		// The citizen bone mapping
		var mixamo = Read( PicassoArmatureRigs.Mixamo(), true );
		Role( failures, mixamo, "head", "mixamorig:Head" );
		Role( failures, mixamo, "hand_R", "mixamorig:RightHand" );
		Role( failures, mixamo, "hold_R", "mixamorig:RightHand" );
		Role( failures, mixamo, "finger_index_0_L", "mixamorig:LeftHand" );
		Role( failures, mixamo, "arm_upper_L", "mixamorig:LeftArm" );
		Role( failures, mixamo, "arm_lower_L", "mixamorig:LeftForeArm" );
		Role( failures, mixamo, "leg_upper_R", "mixamorig:RightUpLeg" );
		Role( failures, mixamo, "leg_lower_R", "mixamorig:RightLeg" );
		Role( failures, mixamo, "ankle_L", "mixamorig:LeftFoot" );
		Role( failures, mixamo, "spine_2", "mixamorig:Spine2" );
		Role( failures, mixamo, "spine_0", "mixamorig:Spine" );
		Role( failures, mixamo, "pelvis", "mixamorig:Hips" );
		Role( failures, mixamo, "neck_0", "mixamorig:Neck" );
		Role( failures, mixamo, "face_jaw", "mixamorig:Head" );

		var valve = Read( PicassoArmatureRigs.ValveBiped(), true );
		Role( failures, valve, "hand_L", "ValveBiped.Bip01_L_Hand" );
		Role( failures, valve, "ankle_R", "ValveBiped.Bip01_R_Foot" );
		Role( failures, valve, "spine_2", "ValveBiped.Bip01_Spine4" );
		Role( failures, valve, "head", "ValveBiped.Bip01_Head1" );
		Role( failures, valve, "arm_lower_R", "ValveBiped.Bip01_R_Forearm" );

		var mannequin = Read( PicassoArmatureRigs.Mannequin(), true );
		Role( failures, mannequin, "ball_L", "ball_l" );
		Role( failures, mannequin, "arm_upper_R", "upperarm_r" );
		// Twist and IK bones are never the limb
		Role( failures, mannequin, "hand_R", "hand_r" );
		Role( failures, mannequin, "ankle_R", "foot_r" );

		var dog = Read( PicassoArmatureRigs.Dog(), true );
		Role( failures, dog, "head", "Dog_Head" );
		Role( failures, dog, "tail_0", "Dog_Tail1" );
		Role( failures, dog, "spine_2", "Dog_Spine3" );
		Role( failures, dog, "hand_L", "Dog_FrontLeg_Paw_L" );
		Role( failures, dog, "ankle_R", "Dog_HindLeg_Paw_R" );
		if ( dog.Has( "arm_upper_L" ) ) failures.Add( "Armature: a dog has an upper arm" );

		var crow = Read( PicassoArmatureRigs.Crow(), true );
		Role( failures, crow, "wing_L", "Crow.Wing_Humerus_L" );
		Role( failures, crow, "head", "Crow.Head" );

		// Bones nobody plays: "" (an animal has no clavicle up to its spine... it falls back to the spine)
		if ( dog.BoneFor( "clavicle_L" ) != "Dog_Spine3" ) failures.Add( "Armature: a dog's clavicle should fall back to its chest, got " + dog.BoneFor( "clavicle_L" ) );
		var car = Read( PicassoArmatureRigs.Car(), true );
		if ( car.BoneFor( "head" ) != "" ) failures.Add( "Armature: a car has a head" );

		// The real rigs dumped from models
		foreach ( var line in PicassoArmatureRigs.Real() )
		{
			var bar = line.IndexOf( '=' );
			var name = line.Substring( 0, bar );
			var rest = line.Substring( bar + 1 );
			var colon = rest.IndexOf( '=' );
			var kind = rest.Substring( 0, colon );
			var rig = rest.Substring( colon + 1 ).Replace( ";", "\n" );
			var read = Read( rig, true );
			if ( PicassoArmature.NameOf( read.Kind ) != kind ) failures.Add( "Armature: " + name + " read as " + PicassoArmature.NameOf( read.Kind ) + " (" + read.Reason + "), expected " + kind );
		}

		return failures;
	}

	static void Expect( List<string> failures, string name, string rig, PicassoModelKind kind )
	{
		var read = Read( rig, true );
		if ( read.Kind != kind ) failures.Add( "Armature: " + name + " read as " + PicassoArmature.NameOf( read.Kind ) + " (" + read.Reason + "), expected " + kind );
	}

	static void Role( List<string> failures, PicassoArmature armature, string role, string bone )
	{
		var found = armature.BoneFor( role );
		if ( found != bone ) failures.Add( "Armature: " + role + " is '" + found + "', expected '" + bone + "'" );
	}

	/// <summary>A rig without the bones whose lower-case names contain <paramref name="side"/> and any of the words.</summary>
	static string Without( string rig, string side, string a, string b, string c )
	{
		var kept = "";
		foreach ( var line in rig.Split( '\n' ) )
		{
			var name = line.Split( '|' )[0].ToLowerInvariant();
			if ( name.Contains( side ) && (name.Contains( a ) || name.Contains( b ) || name.Contains( c )) ) continue;
			kept += (kept == "" ? "" : "\n") + line;
		}
		return kept;
	}

	/// <summary>Reads a rig written as "name|parent|x y z" lines (the parent by name, "" for a root).</summary>
	public static PicassoArmature Read( string rig, bool positions )
	{
		var names = new List<string>();
		var parentNames = new List<string>();
		var xs = new List<float>();
		var ys = new List<float>();
		var zs = new List<float>();
		foreach ( var raw in (rig ?? "").Split( '\n' ) )
		{
			var line = raw.Trim();
			if ( line == "" ) continue;
			var fields = line.Split( '|' );
			names.Add( fields[0] );
			parentNames.Add( fields.Length > 1 ? fields[1] : "" );
			var p = fields.Length > 2 ? fields[2].Split( ' ' ) : new string[0];
			xs.Add( p.Length > 0 ? float.Parse( p[0] ) : 0f );
			ys.Add( p.Length > 1 ? float.Parse( p[1] ) : 0f );
			zs.Add( p.Length > 2 ? float.Parse( p[2] ) : 0f );
		}
		var parents = new List<int>();
		foreach ( var parent in parentNames ) parents.Add( names.IndexOf( parent ) );
		return positions ? PicassoArmature.Read( names, parents, xs, ys, zs ) : PicassoArmature.Read( names, parents, null, null, null );
	}
}
