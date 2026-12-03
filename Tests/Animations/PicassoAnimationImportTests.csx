/// <summary>
/// Engine-free checks of pasting mocap: a small BVH with Mixamo names (Y up, facing +Z, a T-pose), one with Unreal
/// mannequin names (Z up, facing -Y, an A-pose), and a glTF with Unity humanoid names and its data as base64 under a
/// turned, scaled armature node. Each is retargeted onto the citizen-like rest and checked where it matters: limbs
/// point where the take had them, turns keep their sense, the pelvis's travel is scaled by the hip heights, the code
/// fits and reads back. Also refusals (not a human, a cut-off file). <see cref="Run"/> returns the failures.
/// </summary>
public static class PicassoAnimationImportTests
{
	// Frames 1 and 2 of a 30 fps take, as the code writes their times (two decimals)
	const float Frame1 = 0.03f;
	const float Frame2 = 0.07f;

	public static List<string> Run()
	{
		var failures = new List<string>();
		Detect( failures );
		Mixamo( failures );
		Unreal( failures );
		Gltf( failures );
		Refusals( failures );
		return failures;
	}

	static void Detect( List<string> failures )
	{
		if ( PicassoAnimationImport.Detect( MixamoBvh() ) != PicassoAnimationImport.Bvh ) failures.Add( "A BVH wasn't told apart" );
		if ( PicassoAnimationImport.Detect( UnityGltf() ) != PicassoAnimationImport.Gltf ) failures.Add( "A glTF wasn't told apart" );
		if ( PicassoAnimationImport.Detect( PicassoAnimationDocs.Starter( "W" ) ) != "" ) failures.Add( "Code was taken for mocap" );
	}

	// Frame 0 the T-pose, frame 1 the left arm lowered (Z -90), frame 2 the hips 10 cm forward and the spine turned 30 about Y (up)
	static void Mixamo( List<string> failures )
	{
		var import = Convert( MixamoBvh(), "Mixamo BVH", failures );
		if ( import is null ) return;
		if ( import.Skeleton != "Mixamo" ) failures.Add( "The Mixamo BVH read as " + import.Skeleton );
		var clip = import.Clip;
		var rest = PicassoAnimationRest.Standard();
		var turns = new Rotation[PicassoAnimationBones.Count];

		// T-pose on the A-pose rest: the left arm straight out to the left
		clip.Sample( 0f, turns );
		var arm = Arm( rest, turns, PicassoAnimationBones.UpperArmL );
		if ( (arm - new Vector3( 0f, 1f, 0f )).Length > 0.05f ) failures.Add( "Mixamo frame 0: the left arm wasn't out to the left: " + arm );
		var right = Arm( rest, turns, PicassoAnimationBones.UpperArmR );
		if ( (right - new Vector3( 0f, -1f, 0f )).Length > 0.05f ) failures.Add( "Mixamo frame 0: the right arm wasn't out to the right: " + right );
		var spine = Arm( rest, turns, PicassoAnimationBones.Spine0 );
		if ( spine.z < 0.95f ) failures.Add( "Mixamo frame 0: the spine wasn't upright: " + spine );

		// Lowered
		clip.Sample( Frame1, turns );
		arm = Arm( rest, turns, PicassoAnimationBones.UpperArmL );
		if ( (arm - new Vector3( 0f, 0f, -1f )).Length > 0.05f ) failures.Add( "Mixamo frame 1: the left arm wasn't down: " + arm );

		// The spine turned left about up; the pelvis 10 cm forward scaled by 36 / 90
		clip.Sample( Frame2, turns );
		var spineTrack = clip.Bones[PicassoAnimationBones.Spine0];
		var yaw = spineTrack is null ? 0f : (turns[PicassoAnimationBones.Spine0] * turns[PicassoAnimationBones.Pelvis].Inverse).Angles().yaw;
		if ( MathF.Abs( yaw - 30f ) > 1f ) failures.Add( "Mixamo frame 2: the spine's turn about up was " + yaw );
		clip.Travel = true;
		clip.Sample( Frame2, turns );
		if ( MathF.Abs( clip.Root.x - 4f ) > 0.2f || MathF.Abs( clip.Root.z ) > 0.2f ) failures.Add( "Mixamo frame 2: the pelvis moved " + clip.Root + ", not 4 inches forward" );
		if ( clip.Loop ) failures.Add( "A take ending away from its start was made to loop" );
		if ( import.Code.Length > PicassoAnimationLimits.MostCode || !import.Code.StartsWith( "Animation" ) ) failures.Add( "The Mixamo code was too long or headless" );
	}

	// Frame 0 the A-pose rest; frame 1 the pelvis turned 90 about Z (up); frame 2 the left thigh lifted forward 90
	static void Unreal( List<string> failures )
	{
		var import = Convert( UnrealBvh(), "Unreal BVH", failures );
		if ( import is null ) return;
		if ( import.Skeleton != "Unreal" ) failures.Add( "The Unreal BVH read as " + import.Skeleton );
		var clip = import.Clip;
		var rest = PicassoAnimationRest.Standard();
		var turns = new Rotation[PicassoAnimationBones.Count];
		clip.Sample( 0f, turns );
		var arm = Arm( rest, turns, PicassoAnimationBones.UpperArmL );
		if ( (arm - rest.Direction( PicassoAnimationBones.UpperArmL )).Length > 0.05f ) failures.Add( "Unreal frame 0: an A-pose arm didn't stay as the rest's: " + arm );
		clip.Sample( Frame1, turns );
		var forward = turns[PicassoAnimationBones.Pelvis] * new Vector3( 1f, 0f, 0f );
		if ( (forward - new Vector3( 0f, 1f, 0f )).Length > 0.05f ) failures.Add( "Unreal frame 1: turning left 90 about up faced " + forward );
		clip.Sample( Frame2, turns );
		var thigh = Arm( rest, turns, PicassoAnimationBones.ThighL );
		if ( (thigh - new Vector3( 1f, 0f, 0f )).Length > 0.05f ) failures.Add( "Unreal frame 2: the left thigh wasn't lifted forward: " + thigh );
	}

	// Two keys: at 0 the T-pose, at 1 s the left upper arm lowered; the armature node turned +90 about X and scaled 0.01
	static void Gltf( List<string> failures )
	{
		var import = Convert( UnityGltf(), "glTF", failures );
		if ( import is null ) return;
		if ( import.Skeleton != "Unity" ) failures.Add( "The glTF read as " + import.Skeleton );
		var clip = import.Clip;
		if ( MathF.Abs( clip.Seconds - 1f ) > 0.01f ) failures.Add( "The glTF lasted " + clip.Seconds );
		if ( clip.Name != "Lower arm" ) failures.Add( "The glTF's animation name wasn't taken: " + clip.Name );
		var rest = PicassoAnimationRest.Standard();
		var turns = new Rotation[PicassoAnimationBones.Count];
		clip.Sample( 0f, turns );
		var arm = Arm( rest, turns, PicassoAnimationBones.UpperArmL );
		if ( (arm - new Vector3( 0f, 1f, 0f )).Length > 0.05f ) failures.Add( "glTF at 0: the left arm wasn't out to the left: " + arm );
		clip.Sample( 1f, turns );
		arm = Arm( rest, turns, PicassoAnimationBones.UpperArmL );
		if ( (arm - new Vector3( 0f, 0f, -1f )).Length > 0.05f ) failures.Add( "glTF at 1 s: the left arm wasn't down: " + arm );
		clip.Sample( 0.5f, turns );
		arm = Arm( rest, turns, PicassoAnimationBones.UpperArmL );
		var halfway = new Vector3( 0f, 0.7071f, -0.7071f );
		if ( (arm - halfway).Length > 0.08f ) failures.Add( "glTF at 0.5 s: the left arm wasn't halfway down: " + arm );
	}

	static void Refusals( List<string> failures )
	{
		var bird = new PicassoAnimationImport( "HIERARCHY\nROOT Body\n{\n\tOFFSET 0 0 0\n\tCHANNELS 3 Zrotation Xrotation Yrotation\n\tJOINT Wing_L\n\t{\n\t\tOFFSET 1 0 0\n\t\tCHANNELS 3 Zrotation Xrotation Yrotation\n\t\tEnd Site\n\t\t{\n\t\t\tOFFSET 1 0 0\n\t\t}\n\t}\n}\nMOTION\nFrames: 1\nFrame Time: 0.0333\n0 0 0 0 0 0\n", PicassoAnimationRest.Standard(), "" );
		bird.RunAll();
		if ( !bird.Error.Contains( "human" ) ) failures.Add( "A wing alone wasn't refused as no human: " + bird.Error );
		var text = MixamoBvh();
		var cut = new PicassoAnimationImport( text.Substring( 0, text.IndexOf( "MOTION" ) ), PicassoAnimationRest.Standard(), "" );
		cut.RunAll();
		if ( !cut.Error.Contains( "MOTION" ) ) failures.Add( "A BVH without its motion wasn't refused for it: " + cut.Error );
		var shortFrame = new PicassoAnimationImport( text.Replace( "0 100 0 0 0 0", "0 100 0 0 0" ), PicassoAnimationRest.Standard(), "" );
		shortFrame.RunAll();
		if ( !shortFrame.Error.Contains( "numbers" ) ) failures.Add( "A frame short of a number wasn't refused: " + shortFrame.Error );
		var bin = new PicassoAnimationImport( "{ \"asset\": { \"version\": \"2.0\" }, \"nodes\": [ { \"name\": \"Hips\" } ], \"animations\": [ { \"channels\": [], \"samplers\": [] } ], \"buffers\": [ { \"uri\": \"walk.bin\", \"byteLength\": 4 } ] }", PicassoAnimationRest.Standard(), "" );
		bin.RunAll();
		if ( !bin.Error.Contains( ".bin" ) ) failures.Add( "A glTF with its data in a .bin wasn't refused for it: " + bin.Error );
	}

	static PicassoAnimationImport Convert( string text, string what, List<string> failures )
	{
		var job = new PicassoAnimationImport( text, PicassoAnimationRest.Standard(), "" );
		job.RunAll();
		if ( !job.Done || job.Error != "" )
		{
			failures.Add( what + " didn't convert: " + job.Error );
			return null;
		}
		if ( job.Clip is null || !job.Clip.IsGood )
		{
			failures.Add( what + "'s code didn't read back" );
			return null;
		}
		return job;
	}

	// Where bone's limb points under the turns, on the rest (its aim's place less its own)
	static Vector3 Arm( PicassoAnimationRest rest, Rotation[] turns, int bone )
	{
		var places = PicassoAnimationCodeTests.Places( rest, turns );
		var aim = bone == PicassoAnimationBones.Spine0 ? PicassoAnimationBones.Spine2 : PicassoAnimationBones.AimOf( bone );
		return (places[aim] - places[bone]).Normal;
	}

	// ------------------------------------------------------------------ takes

	// Mixamo names, Y up, facing +Z (left is +X), centimetres, a T-pose
	public static string MixamoBvh()
	{
		var joints = new System.Text.StringBuilder();
		joints.Append( "HIERARCHY\nROOT mixamorig:Hips\n{\n\tOFFSET 0 0 0\n\tCHANNELS 6 Xposition Yposition Zposition Zrotation Xrotation Yrotation\n" );
		Chain( joints, new string[] { "Spine", "Spine1", "Spine2" }, new string[] { "0 10 0", "0 12 0", "0 13 0" }, "mixamorig:" );
		// Spine2's children: neck and head, then the shoulders
		joints.Append( Joint( "mixamorig:Neck", "0 15 0" ) ).Append( Joint( "mixamorig:Head", "0 10 0" ) ).Append( End( "0 18 0" ) ).Append( "}\n}\n" );
		foreach ( var side in new string[] { "Left", "Right" } )
		{
			var x = side == "Left" ? 1 : -1;
			joints.Append( Joint( "mixamorig:" + side + "Shoulder", 6 * x + " 10 0" ) );
			joints.Append( Joint( "mixamorig:" + side + "Arm", 12 * x + " 0 0" ) );
			joints.Append( Joint( "mixamorig:" + side + "ForeArm", 26 * x + " 0 0" ) );
			joints.Append( Joint( "mixamorig:" + side + "Hand", 24 * x + " 0 0" ) );
			joints.Append( End( 8 * x + " 0 0" ) ).Append( "}\n}\n}\n}\n" );
		}
		// Close Spine2, Spine1, Spine
		joints.Append( "}\n}\n}\n" );
		foreach ( var side in new string[] { "Left", "Right" } )
		{
			var x = side == "Left" ? 1 : -1;
			joints.Append( Joint( "mixamorig:" + side + "UpLeg", 9 * x + " -5 0" ) );
			joints.Append( Joint( "mixamorig:" + side + "Leg", "0 -43 0" ) );
			joints.Append( Joint( "mixamorig:" + side + "Foot", "0 -42 0" ) );
			joints.Append( Joint( "mixamorig:" + side + "ToeBase", "0 -6 12" ) );
			joints.Append( End( "0 0 6" ) ).Append( "}\n}\n}\n}\n" );
		}
		joints.Append( "}\n" );
		// 22 joints: the hips' 6 channels and 21 × 3
		var motion = new System.Text.StringBuilder();
		motion.Append( "MOTION\nFrames: 3\nFrame Time: 0.0333333\n" );
		motion.Append( Frame( "0 100 0 0 0 0", -1, "" ) );
		motion.Append( Frame( "0 100 0 0 0 0", 7, "-90 0 0" ) );
		motion.Append( Frame( "0 100 10 0 0 0", 1, "0 0 30" ) );
		return joints.ToString() + motion.ToString();
	}

	// Unreal mannequin names, Z up, facing -Y (left is +X), centimetres, an A-pose (arms 45 degrees down)
	public static string UnrealBvh()
	{
		var joints = new System.Text.StringBuilder();
		joints.Append( "HIERARCHY\nROOT pelvis\n{\n\tOFFSET 0 0 95\n\tCHANNELS 6 Xposition Yposition Zposition Zrotation Xrotation Yrotation\n" );
		Chain( joints, new string[] { "spine_01", "spine_02", "spine_03" }, new string[] { "0 0 10", "0 0 12", "0 0 13" }, "" );
		joints.Append( Joint( "neck_01", "0 0 15" ) ).Append( Joint( "head", "0 0 10" ) ).Append( End( "0 0 18" ) ).Append( "}\n}\n" );
		foreach ( var side in new string[] { "l", "r" } )
		{
			var x = side == "l" ? 1 : -1;
			joints.Append( Joint( "clavicle_" + side, 6 * x + " 0 10" ) );
			joints.Append( Joint( "upperarm_" + side, 12 * x + " 0 0" ) );
			joints.Append( Joint( "lowerarm_" + side, 18 * x + " 0 -18" ) );
			joints.Append( Joint( "hand_" + side, 17 * x + " 0 -17" ) );
			joints.Append( End( 6 * x + " 0 -6" ) ).Append( "}\n}\n}\n}\n" );
		}
		joints.Append( "}\n}\n}\n" );
		foreach ( var side in new string[] { "l", "r" } )
		{
			var x = side == "l" ? 1 : -1;
			joints.Append( Joint( "thigh_" + side, 9 * x + " 0 -5" ) );
			joints.Append( Joint( "calf_" + side, "0 0 -43" ) );
			joints.Append( Joint( "foot_" + side, "0 0 -42" ) );
			joints.Append( Joint( "ball_" + side, "0 -12 -6" ) );
			joints.Append( End( "0 -6 0" ) ).Append( "}\n}\n}\n}\n" );
		}
		joints.Append( "}\n" );
		var motion = new System.Text.StringBuilder();
		motion.Append( "MOTION\nFrames: 3\nFrame Time: 0.0333333\n" );
		motion.Append( Frame( "0 0 95 0 0 0", -1, "" ) );
		motion.Append( Frame( "0 0 95 90 0 0", -1, "" ) );
		// The left thigh (joint 14) lifted forward: from down (-Z) to forward (-Y), a turn of -90 about X
		motion.Append( Frame( "0 0 95 0 0 0", 14, "0 -90 0" ) );
		return joints.ToString() + motion.ToString();
	}

	static void Chain( System.Text.StringBuilder into, string[] names, string[] offsets, string prefix )
	{
		for ( int i = 0; i < names.Length; i++ ) into.Append( Joint( prefix + names[i], offsets[i] ) );
	}

	static string Joint( string name, string offset ) => "JOINT " + name + "\n{\n\tOFFSET " + offset + "\n\tCHANNELS 3 Zrotation Xrotation Yrotation\n";

	static string End( string offset ) => "End Site\n{\n\tOFFSET " + offset + "\n}\n";

	// A frame line: the root's six numbers, then 21 joints at rest but joint `turned` (1-based after the root) given `turn` (Z X Y)
	static string Frame( string root, int turned, string turn )
	{
		var line = root;
		for ( int j = 1; j <= 21; j++ ) line += " " + (j == turned ? turn : "0 0 0");
		return line + "\n";
	}

	// Unity humanoid names, glTF (Y up, facing +Z, metres) under an "Armature" node turned +90 about X and scaled 0.01
	// (its children in centimetres), one channel: LeftUpperArm from rest to -90 about Z over a second
	public static string UnityGltf()
	{
		var names = new string[] { "Hips", "Spine", "Chest", "UpperChest", "Neck", "Head", "LeftShoulder", "LeftUpperArm", "LeftLowerArm", "LeftHand", "RightShoulder", "RightUpperArm", "RightLowerArm", "RightHand", "LeftUpperLeg", "LeftLowerLeg", "LeftFoot", "LeftToes", "RightUpperLeg", "RightLowerLeg", "RightFoot", "RightToes" };
		var parents = new int[] { -1, 0, 1, 2, 3, 4, 3, 6, 7, 8, 3, 10, 11, 12, 0, 14, 15, 16, 0, 18, 19, 20 };
		var offsets = new string[] { "0,95,0", "0,10,0", "0,12,0", "0,13,0", "0,15,0", "0,10,0", "6,10,0", "12,0,0", "26,0,0", "24,0,0", "-6,10,0", "-12,0,0", "-26,0,0", "-24,0,0", "9,-5,0", "0,-43,0", "0,-42,0", "0,-6,12", "-9,-5,0", "0,-43,0", "0,-42,0", "0,-6,12" };
		// Node 0 is the armature; the joints are nodes 1 to 22 (in the order above)
		var nodes = "{ \"name\": \"Armature\", \"rotation\": [0.70710677, 0, 0, 0.70710677], \"scale\": [0.01, 0.01, 0.01], \"children\": [1] }";
		for ( int i = 0; i < names.Length; i++ )
		{
			var children = "";
			for ( int c = 0; c < names.Length; c++ )
				if ( parents[c] == i ) children += (children == "" ? "" : ", ") + (c + 1);
			nodes += ", { \"name\": \"" + names[i] + "\", \"translation\": [" + offsets[i] + "]" + (children == "" ? "" : ", \"children\": [" + children + "]") + " }";
		}
		var joints = "";
		for ( int i = 1; i <= names.Length; i++ ) joints += (i == 1 ? "" : ", ") + i;
		// Times 0 and 1; the quaternions (0, 0, 0, 1) and (0, 0, -0.7071, 0.7071)
		var bytes = new byte[] { 0, 0, 0, 0, 0, 0, 128, 63, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 128, 63, 0, 0, 0, 0, 0, 0, 0, 0, 243, 4, 53, 191, 243, 4, 53, 63 };
		return "{ \"asset\": { \"version\": \"2.0\" },\n\"scene\": 0, \"scenes\": [ { \"nodes\": [0] } ],\n\"nodes\": [ " + nodes + " ],\n"
			+ "\"skins\": [ { \"joints\": [ " + joints + " ] } ],\n"
			+ "\"animations\": [ { \"name\": \"Lower arm\", \"channels\": [ { \"sampler\": 0, \"target\": { \"node\": 8, \"path\": \"rotation\" } } ], \"samplers\": [ { \"input\": 0, \"output\": 1, \"interpolation\": \"LINEAR\" } ] } ],\n"
			+ "\"accessors\": [ { \"bufferView\": 0, \"componentType\": 5126, \"count\": 2, \"type\": \"SCALAR\", \"min\": [0], \"max\": [1] }, { \"bufferView\": 1, \"componentType\": 5126, \"count\": 2, \"type\": \"VEC4\" } ],\n"
			+ "\"bufferViews\": [ { \"buffer\": 0, \"byteOffset\": 0, \"byteLength\": 8 }, { \"buffer\": 0, \"byteOffset\": 8, \"byteLength\": 32 } ],\n"
			+ "\"buffers\": [ { \"byteLength\": 40, \"uri\": \"data:application/octet-stream;base64," + Base64( bytes ) + "\" } ] }";
	}

	static string Base64( byte[] bytes )
	{
		var letters = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789+/";
		var text = "";
		for ( int i = 0; i < bytes.Length; i += 3 )
		{
			var a = bytes[i];
			var b = i + 1 < bytes.Length ? bytes[i + 1] : 0;
			var c = i + 2 < bytes.Length ? bytes[i + 2] : 0;
			var three = (a << 16) | (b << 8) | c;
			text += letters[(three >> 18) & 63];
			text += letters[(three >> 12) & 63];
			text += i + 1 < bytes.Length ? letters[(three >> 6) & 63] : '=';
			text += i + 2 < bytes.Length ? letters[three & 63] : '=';
		}
		return text;
	}
}
