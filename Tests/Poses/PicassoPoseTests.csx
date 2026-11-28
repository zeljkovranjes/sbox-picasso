/// <summary>
/// Engine-free checks of poses: a skeleton's pose and its turns round trip, unposed bones ride their parent, mirror
/// names and a mirrored pose, blending halfway, reading a pose by role for another rig, undo and redo, and the limits
/// on paths, idents, props and the emote state. <see cref="Run"/> returns the failures.
/// </summary>
public static class PicassoPoseTests
{
	public static List<string> Run()
	{
		var failures = new List<string>();
		var skeleton = Skeleton();
		var count = skeleton.Count;
		var turns = new Rotation[count];
		var given = new bool[count];
		var used = new Rotation[count];
		var positions = new Vector3[count];
		var rotations = new Rotation[count];
		for ( int i = 0; i < count; i++ ) turns[i] = Rotation.Identity;

		// Turn the left upper arm 90 degrees about X: its child follows it
		var upper = skeleton.IndexOf( "arm_upper_L" );
		var lower = skeleton.IndexOf( "arm_lower_L" );
		turns[upper] = Rotation.FromAxis( new Vector3( 1f, 0f, 0f ), 90f );
		given[upper] = true;
		skeleton.Pose( turns, given, Vector3.Zero, -1, positions, rotations, used );
		var expected = skeleton.BindPositions[upper] + turns[upper] * (skeleton.BindPositions[lower] - skeleton.BindPositions[upper]);
		if ( (positions[lower] - expected).Length > 0.01f ) failures.Add( "An unposed child didn't ride its turned parent" );
		var back = skeleton.TurnOf( upper, rotations[upper] );
		if ( MathF.Abs( MathF.Abs( back.x * turns[upper].x + back.y * turns[upper].y + back.z * turns[upper].z + back.w * turns[upper].w ) - 1f ) > 0.001f ) failures.Add( "A turn didn't round trip through the model" );
		// Root move: the first posed bone without a root bone; the pelvis and everything under it with one
		skeleton.Pose( turns, given, new Vector3( 0f, 0f, -5f ), -1, positions, rotations, used );
		if ( MathF.Abs( positions[upper].z - (skeleton.BindPositions[upper].z - 5f) ) > 0.01f ) failures.Add( "The root move missed the first posed bone" );
		System.Func<string, string> none = role => "";
		var pelvis = skeleton.RootBone( none );
		skeleton.Pose( turns, given, new Vector3( 0f, 0f, -5f ), pelvis, positions, rotations, used );
		if ( pelvis != 1 || MathF.Abs( positions[lower].z - (expected.z - 5f) ) > 0.01f || MathF.Abs( positions[0].z ) > 0.01f ) failures.Add( "The pelvis move didn't carry what hangs from it" );

		// Mirror names
		if ( PicassoPoseSkeleton.MirrorName( "arm_upper_L" ) != "arm_upper_R" ) failures.Add( "arm_upper_L didn't mirror" );
		if ( PicassoPoseSkeleton.MirrorName( "hand_R_finger_1" ) != "hand_L_finger_1" ) failures.Add( "A middle _R_ didn't mirror" );
		if ( PicassoPoseSkeleton.MirrorName( "ValveBiped.Bip01_L_Hand" ) != "ValveBiped.Bip01_R_Hand" ) failures.Add( "A Valve biped name didn't mirror" );
		if ( PicassoPoseSkeleton.MirrorName( "mixamorig:LeftArm" ) != "mixamorig:RightArm" ) failures.Add( "A Mixamo name didn't mirror" );
		if ( PicassoPoseSkeleton.MirrorName( "spine_0" ) != "spine_0" ) failures.Add( "A middle bone mirrored" );
		// A mirrored pose: the right arm takes the left's turn reflected, and the left loses its own
		skeleton.Mirror( turns, given );
		var right = skeleton.IndexOf( "arm_upper_R" );
		if ( !given[right] || given[upper] ) failures.Add( "Mirroring didn't move the pose to the other arm" );
		var reflected = PicassoPoseSkeleton.MirrorTurn( Rotation.FromAxis( new Vector3( 1f, 0f, 0f ), 90f ) );
		if ( MathF.Abs( turns[right].x - reflected.x ) > 0.001f ) failures.Add( "The mirrored turn wasn't reflected" );
		// Reflecting twice is the same turn
		var twice = PicassoPoseSkeleton.MirrorTurn( reflected );
		if ( MathF.Abs( twice.x - Rotation.FromAxis( new Vector3( 1f, 0f, 0f ), 90f ).x ) > 0.001f ) failures.Add( "Reflecting twice changed the turn" );

		// Blend halfway between the bind pose and 90 degrees is 45
		var a = new Rotation[count];
		var b = new Rotation[count];
		var ga = new bool[count];
		var gb = new bool[count];
		var into = new Rotation[count];
		var gi = new bool[count];
		for ( int i = 0; i < count; i++ )
		{
			a[i] = Rotation.Identity;
			b[i] = Rotation.Identity;
		}
		b[upper] = Rotation.FromAxis( new Vector3( 0f, 0f, 1f ), 90f );
		gb[upper] = true;
		PicassoPoseSkeleton.Blend( a, ga, b, gb, 0.5f, into, gi );
		var angle = PicassoIkMath.Degrees( 2f * PicassoIkMath.Acos( MathF.Abs( into[upper].w ) ) );
		if ( MathF.Abs( angle - 45f ) > 0.5f || !gi[upper] ) failures.Add( "Blending halfway gave " + angle + " degrees" );

		// Reading a pose made on another rig by its citizen role
		var file = new PicassoPoseFile();
		var bone = new PicassoPoseBone();
		bone.B = "ValveBiped.Bip01_L_UpperArm";
		bone.R = "arm_upper_L";
		bone.SetTurn( Rotation.FromAxis( new Vector3( 0f, 1f, 0f ), 30f ) );
		file.Bones.Add( bone );
		System.Func<string, string> same = role => role;
		var found = skeleton.Read( file, same, turns, given );
		if ( found != 1 || !given[upper] ) failures.Add( "A pose from another rig wasn't read by its role" );
		System.Func<string, string> roleOf = name => name;
		skeleton.Write( file, turns, given, roleOf );
		if ( file.Bones.Count != 1 || file.Bones[0].B != "arm_upper_L" ) failures.Add( "Writing a pose kept the wrong bones" );

		// Undo and redo
		var history = new PicassoUndoHistory();
		history.Record( "Turn arm", "a", "b" );
		history.Record( "Turn arm", "b", "c" );
		history.Record( "Same", "c", "c" );
		if ( history.Count != 2 ) failures.Add( "A step that changed nothing was kept" );
		if ( history.Undo() != "b" || history.Undo() != "a" || history.Undo() is not null ) failures.Add( "Undo didn't step back in order" );
		if ( history.Redo() != "b" ) failures.Add( "Redo didn't step forward" );
		history.Record( "Other", "b", "x" );
		if ( history.CanRedo ) failures.Add( "A new step kept the redo side" );
		for ( int i = 0; i < 150; i++ ) history.Record( "n", "s" + i, "s" + (i + 1) );
		if ( history.Count != PicassoUndoHistory.MostSteps ) failures.Add( "The history kept " + history.Count + " steps" );

		// Limits: paths and idents
		if ( !PicassoPoseLimits.IsModelPath( "models/citizen_props/chair01.vmdl" ) ) failures.Add( "A stock prop path was refused" );
		if ( !PicassoPoseLimits.IsModelPath( "mount://hl2/models/props_c17/chair_office01a.mdl.vmdl" ) ) failures.Add( "A mount prop path was refused" );
		if ( PicassoPoseLimits.MountOfPath( "mount://hl2/models/x.vmdl" ) != "hl2" ) failures.Add( "The mount wasn't read from its path" );
		string[] bad = new string[] { "models/../secret.vmdl", "https://x.y/z.vmdl", "models/a b.vmdl", "mount://HL2/models/x.vmdl", "models/x.vmdl\n", "/models/x.vmdl", "models/x.png", "mount:///models/x.vmdl" };
		foreach ( var path in bad )
			if ( PicassoPoseLimits.IsModelPath( path ) ) failures.Add( "A bad path passed: " + path );
		if ( PicassoPoseLimits.IsIdent( "Hl2" ) || PicassoPoseLimits.IsIdent( "-x" ) || PicassoPoseLimits.IsIdent( "a..b" ) || !PicassoPoseLimits.IsIdent( "facepunch.chair_01" ) ) failures.Add( "Idents were judged wrongly" );

		// A pose's props: count, size, reach, game matching its path
		var scene = new PicassoPoseFile();
		var prop = new PicassoPoseProp();
		prop.Model = "mount://hl2/models/props_c17/chair_office01a.mdl.vmdl";
		prop.Mount = "hl2";
		scene.Props.Add( prop );
		scene.CollectMounts();
		if ( scene.Mounts.Count != 1 || scene.Mounts[0] != "hl2" ) failures.Add( "The pose didn't record the game its prop needs" );
		if ( PicassoPoseLimits.Refusal( scene, false ) != "" ) failures.Add( "A good scene was refused: " + PicassoPoseLimits.Refusal( scene, false ) );
		prop.Mount = "";
		if ( PicassoPoseLimits.Refusal( scene, false ) == "" ) failures.Add( "A prop whose game didn't match its path passed" );
		prop.Mount = "hl2";
		prop.Scale = 50f;
		if ( PicassoPoseLimits.Refusal( scene, false ) == "" ) failures.Add( "A huge prop passed" );
		prop.Scale = 1f;
		prop.Place( new Vector3( 5000f, 0f, 0f ), new Angles( 0f, 0f, 0f ) );
		if ( PicassoPoseLimits.Refusal( scene, false ) == "" ) failures.Add( "A far prop passed" );
		prop.Place( Vector3.Zero, new Angles( 0f, 0f, 0f ) );
		for ( int i = 0; i < PicassoPoseLimits.MostSharedProps; i++ ) scene.Props.Add( prop );
		if ( PicassoPoseLimits.Refusal( scene, true ) == "" ) failures.Add( "Too many props shown to others passed" );
		if ( PicassoPoseLimits.Refusal( scene, false ) != "" ) failures.Add( "A local scene within its limit was refused" );

		// The emote state
		var state = new PicassoPoseState();
		state.Emote = "wave";
		if ( state.Refusal() != "" ) failures.Add( "A plain emote state was refused" );
		state.Emote = "Wave Now";
		if ( state.Refusal() == "" ) failures.Add( "A malformed emote id passed" );
		state.Emote = "";
		state.Pose = new PicassoPoseFile();
		state.Pose.Picture = new byte[10];
		if ( state.Refusal() == "" ) failures.Add( "A pose sent to others with a picture passed" );
		var nan = new PicassoPoseBone();
		nan.B = "head";
		nan.Q = new float[] { float.NaN, 0f, 0f, 1f };
		state.Pose.Picture = null;
		state.Pose.Bones.Add( nan );
		if ( state.Refusal() == "" ) failures.Add( "A NaN bone passed" );
		return failures;
	}

	// A small citizen-like skeleton: root, pelvis, spine, both arms
	static PicassoPoseSkeleton Skeleton()
	{
		var names = new List<string> { "root", "pelvis", "spine_0", "arm_upper_L", "arm_lower_L", "arm_upper_R", "arm_lower_R" };
		var parents = new List<int> { -1, 0, 1, 2, 3, 2, 5 };
		var positions = new Vector3[] { Vector3.Zero, new Vector3( 0f, 0f, 38f ), new Vector3( 0f, 0f, 45f ), new Vector3( 0f, 7f, 58f ), new Vector3( 0f, 18f, 58f ), new Vector3( 0f, -7f, 58f ), new Vector3( 0f, -18f, 58f ) };
		var rotations = new Rotation[7];
		for ( int i = 0; i < 7; i++ ) rotations[i] = Rotation.Identity;
		return new PicassoPoseSkeleton( names, parents, positions, rotations );
	}
}
