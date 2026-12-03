/// <summary>
/// Engine-free checks of Customize's morpher data: a look's body amounts (limits, forgetting zeros, anyone's out of
/// range or not-a-number values read safely, copied whole), bones put in their stretches by name and place (citizen,
/// Mixamo, Unreal), the factors each dial gives which bones, and the presets (put on, recognised, combined).
/// </summary>
public static class PicassoBodyDialsTests
{
	public static List<string> Run()
	{
		var failures = new List<string>();
		var dials = new PicassoBodyDials();

		// Limits: amounts are kept within -1..1, a 0 isn't kept, not a number counts as untouched
		var look = new PicassoLook();
		look.SetBodyAmount( "height", 2.5f );
		Near( failures, "clamped up", look.BodyAmount( "height" ), 1f );
		look.SetBodyAmount( "height", -9f );
		Near( failures, "clamped down", look.BodyAmount( "height" ), -1f );
		look.SetBodyAmount( "height", 0f );
		if ( look.Body.Count != 0 ) failures.Add( "a zero amount stayed in the look" );
		look.SetBodyAmount( "head", float.NaN );
		if ( look.Body.Count != 0 ) failures.Add( "a not-a-number amount was kept" );
		if ( look.IsChanged ) failures.Add( "a look with nothing set counts as changed" );

		// Anyone's look (over the network) is read within limits
		var sent = new PicassoLook();
		sent.Body.Add( new PicassoBodyAmount { Dial = "chest", Amount = 40f } );
		sent.Body.Add( new PicassoBodyAmount { Dial = "waist", Amount = float.NaN } );
		sent.Body.Add( null );
		Near( failures, "sent too much", sent.BodyAmount( "chest" ), 1f );
		Near( failures, "sent not a number", sent.BodyAmount( "waist" ), 0f );
		sent.Body = null;
		Near( failures, "no list", sent.BodyAmount( "chest" ), 0f );
		sent.SetBodyAmount( "hips", 0.5f );
		Near( failures, "set on a look without a list", sent.BodyAmount( "hips" ), 0.5f );

		// Factors: a full amount is the dial's reach, more is clamped
		var height = dials.Find( "height" );
		Near( failures, "height at most", height.Factor( 1f ), 1f + height.Reach );
		Near( failures, "height past most", height.Factor( 3f ), 1f + height.Reach );
		Near( failures, "height least", height.Factor( -1f ), 1f - height.Reach );

		// Changed and cleared
		look.SetBodyAmount( "arm_length", 0.4f );
		if ( !look.IsChanged ) failures.Add( "a body amount doesn't count as a change" );
		look.Clear();
		if ( look.Body is null || look.Body.Count != 0 ) failures.Add( "Clear kept the body amounts" );

		// Stretches by name: citizen
		Segment( failures, dials, "arm_upper_L_twist0", PicassoBodySegment.UpperArm );
		Segment( failures, dials, "arm_lower_R", PicassoBodySegment.LowerArm );
		Segment( failures, dials, "hand_R", PicassoBodySegment.Hand );
		Segment( failures, dials, "finger_index_0_L", PicassoBodySegment.Finger );
		Segment( failures, dials, "leg_upper_R", PicassoBodySegment.UpperLeg );
		Segment( failures, dials, "leg_lower_L_twist1", PicassoBodySegment.LowerLeg );
		Segment( failures, dials, "ankle_L", PicassoBodySegment.Foot );
		Segment( failures, dials, "ball_R", PicassoBodySegment.Toe );
		Segment( failures, dials, "clavicle_L", PicassoBodySegment.Clavicle );
		Segment( failures, dials, "hold_R", PicassoBodySegment.Other );
		// Mixamo and Unreal
		Segment( failures, dials, "LeftHandIndex1", PicassoBodySegment.Finger );
		Segment( failures, dials, "LeftForeArm", PicassoBodySegment.LowerArm );
		Segment( failures, dials, "LeftArm", PicassoBodySegment.UpperArm );
		Segment( failures, dials, "LeftUpLeg", PicassoBodySegment.UpperLeg );
		Segment( failures, dials, "LeftLeg", PicassoBodySegment.LowerLeg );
		Segment( failures, dials, "LeftShoulder", PicassoBodySegment.Clavicle );
		Segment( failures, dials, "Hips", PicassoBodySegment.Pelvis );
		Segment( failures, dials, "thigh_l", PicassoBodySegment.UpperLeg );
		Segment( failures, dials, "calf_r", PicassoBodySegment.LowerLeg );

		// Sides
		if ( dials.SideOf( "hand_L" ) != -1 || dials.SideOf( "upperarm_r" ) != 1 || dials.SideOf( "LeftArm" ) != -1 || dials.SideOf( "spine_2" ) != 0 )
			failures.Add( "a bone's side was misread" );

		// A small citizen: root, pelvis, spine_0..2, neck, head, head_end (under the head), a clavicle, the upper arm and its
		// twist, the forearm, the hand, a finger, a thigh
		var names = new string[] { "root", "pelvis", "spine_0", "spine_1", "spine_2", "neck_0", "head", "head_end", "clavicle_L", "arm_upper_L", "arm_upper_L_twist0", "arm_lower_L", "hand_L", "finger_index_0_L", "leg_upper_L" };
		var parents = new int[] { -1, 0, 1, 2, 3, 4, 5, 6, 4, 8, 9, 9, 11, 12, 1 };
		var segments = new PicassoBodySegment[names.Length];
		dials.SegmentsOf( names, parents, segments );
		if ( segments[4] != PicassoBodySegment.Chest ) failures.Add( $"spine_2 (carrying the neck) is {segments[4]}, want Chest" );
		if ( segments[3] != PicassoBodySegment.Waist ) failures.Add( $"spine_1 is {segments[3]}, want Waist" );

		var grow = new float[names.Length];
		var length = new float[names.Length];
		var girth = new float[names.Length];
		if ( dials.Factors( segments, parents, new PicassoLook(), grow, length, girth ) ) failures.Add( "an untouched look poses the body" );

		var shaped = new PicassoLook();
		shaped.SetBodyAmount( "height", 1f );
		shaped.SetBodyAmount( "head", 1f );
		shaped.SetBodyAmount( "arm_length", -1f );
		shaped.SetBodyAmount( "hips", 1f );
		if ( !dials.Factors( segments, parents, shaped, grow, length, girth ) ) failures.Add( "a shaped look doesn't pose the body" );
		Near( failures, "height grows the root", grow[0], height.Factor( 1f ) );
		Near( failures, "height leaves the pelvis to follow", grow[1], 1f );
		Near( failures, "head grows the head", grow[6], dials.Find( "head" ).Factor( 1f ) );
		Near( failures, "head grows once (not the head_end under it)", grow[7], 1f );
		var arm = dials.Find( "arm_length" ).Factor( -1f );
		Near( failures, "arm length on the upper arm", length[9], arm );
		Near( failures, "arm length on its twist", length[10], arm );
		Near( failures, "arm length on the forearm", length[11], arm );
		Near( failures, "arm length leaves the hand", length[12], 1f );
		Near( failures, "hips fatten the pelvis", girth[1], dials.Find( "hips" ).Factor( 1f ) );
		Near( failures, "hips leave the chest", girth[4], 1f );

		// Presets: put on, recognised, combined (a build and a stature), and a build replaces a build
		var body = new PicassoLook();
		var slim = Preset( dials, "slim" );
		var heavy = Preset( dials, "heavy" );
		var tall = Preset( dials, "tall" );
		dials.Apply( slim, body );
		if ( !dials.Wears( slim, body ) ) failures.Add( "Slim isn't recognised once put on" );
		dials.Apply( tall, body );
		if ( !dials.Wears( slim, body ) || !dials.Wears( tall, body ) ) failures.Add( "Slim and Tall don't combine" );
		dials.Apply( heavy, body );
		if ( dials.Wears( slim, body ) || !dials.Wears( heavy, body ) ) failures.Add( "Heavy didn't replace Slim" );
		if ( !dials.Wears( tall, body ) ) failures.Add( "a build took the stature off" );
		if ( dials.Wears( slim, new PicassoLook() ) ) failures.Add( "an untouched body wears a preset" );
		foreach ( var preset in dials.Presets )
			foreach ( var amount in preset.Amounts )
				if ( dials.Find( amount.Dial ) is null || !preset.Owns.Contains( amount.Dial ) || amount.Amount < -1f || amount.Amount > 1f )
					failures.Add( $"{preset.Name} sets {amount.Dial} to {amount.Amount}: not a dial it owns, or out of range" );

		// Every dial but the whole body's belongs to a callout part and names a stretch
		foreach ( var dial in dials.All )
			if ( !dial.IsWhole() && dial.Part == PicassoBodyDials.WholeBody ) failures.Add( $"{dial.Name} has stretches but sits with the whole body" );
		return failures;
	}

	static PicassoBodyPreset Preset( PicassoBodyDials dials, string name )
	{
		foreach ( var preset in dials.Presets )
			if ( preset.Name == name ) return preset;
		return null;
	}

	static void Segment( List<string> failures, PicassoBodyDials dials, string bone, PicassoBodySegment want )
	{
		var got = dials.SegmentOf( bone );
		if ( got != want ) failures.Add( $"{bone} is {got}, want {want}" );
	}

	static void Near( List<string> failures, string what, float got, float want )
	{
		if ( MathF.Abs( got - want ) > 0.0001f ) failures.Add( $"{what}: got {got}, want {want}" );
	}
}
