/// <summary>
/// Engine-free checks of the pose editor's model: a turned joint carries its set children, snapshots round trip, a
/// dragged hand reaches while pinned feet stay put, the head looks at a point (within its limit), mirroring twice
/// gives the pose back. <see cref="Run"/> returns the failures.
/// </summary>
public static class PicassoPoseEditingTests
{
	public static List<string> Run()
	{
		var failures = new List<string>();
		var editing = new PicassoPoseEditing( Skeleton(), null );
		var skeleton = editing.Skeleton;
		var upper = skeleton.IndexOf( "arm_upper_L" );
		var lower = skeleton.IndexOf( "arm_lower_L" );
		var hand = skeleton.IndexOf( "hand_L" );

		// A set child turns with its parent
		editing.TurnBone( lower, Rotation.FromAxis( new Vector3( 0f, 0f, 1f ), 30f ) );
		var before = editing.Positions[hand] - editing.Positions[upper];
		var turn = Rotation.FromAxis( new Vector3( 1f, 0f, 0f ), 90f );
		editing.TurnBone( upper, turn );
		var after = editing.Positions[hand] - editing.Positions[upper];
		if ( (after - turn * before).Length > 0.05f ) failures.Add( "A set child didn't turn with its parent" );

		// Snapshots round trip
		var snapshot = editing.Snapshot();
		var handAt = editing.Positions[hand];
		editing.Clear();
		if ( !editing.Restore( snapshot ) || (editing.Positions[hand] - handAt).Length > 0.05f ) failures.Add( "A snapshot didn't round trip" );
		if ( editing.Restore( "x;y" ) ) failures.Add( "A broken snapshot was taken" );

		// Reach: the right hand goes towards a point in front; pinned feet stay
		editing.Clear();
		if ( !editing.HasIk ) failures.Add( "No IK on a skeleton with hands and feet" );
		var right = editing.EndBone( 1 );
		var footL = editing.EndBone( 2 );
		var footAt = editing.Positions[footL];
		var target = editing.Positions[right] + new Vector3( 10f, 0f, 8f );
		var startGap = (editing.Positions[right] - target).Length;
		for ( int i = 0; i < 4; i++ ) editing.Reach( 1, target );
		var gap = (editing.Positions[right] - target).Length;
		if ( gap > startGap * 0.5f ) failures.Add( "The dragged hand didn't reach (" + gap + " of " + startGap + ")" );
		if ( (editing.Positions[footL] - footAt).Length > 1f ) failures.Add( "A pinned foot moved" );

		// Look at a point up and to the left: the head faces it
		editing.Clear();
		var head = editing.Head;
		var point = editing.Positions[head] + new Vector3( 40f, 20f, 10f );
		editing.LookAt( point );
		var facing = editing.Rotations[head] * new Vector3( 1f, 0f, 0f );
		var wanted = (point - editing.Positions[head]).Normal;
		if ( Vector3.Dot( facing, wanted ) < 0.98f ) failures.Add( "The head didn't look at the point" );
		// Behind: turned at most the limit
		editing.Clear();
		editing.LookAt( editing.Positions[head] + new Vector3( -40f, 1f, 0f ) );
		facing = editing.Rotations[head] * new Vector3( 1f, 0f, 0f );
		var degrees = MathF.Acos( Math.Clamp( facing.x, -1f, 1f ) ) * 180f / MathF.PI;
		if ( degrees > PicassoPoseEditing.MostLook + 1f ) failures.Add( "The head turned past its limit (" + degrees + ")" );

		// Mirror twice: the pose comes back
		editing.Clear();
		editing.TurnBone( upper, Rotation.FromAxis( new Vector3( 0f, 1f, 1f ).Normal, 40f ) );
		var once = editing.Snapshot();
		editing.Mirror();
		if ( editing.Given[upper] ) failures.Add( "Mirroring left the left arm set" );
		editing.Mirror();
		var twice = new PicassoPoseEditing( Skeleton(), null );
		twice.Restore( once );
		if ( (editing.Positions[hand] - twice.Positions[hand]).Length > 0.05f ) failures.Add( "Mirroring twice didn't give the pose back" );
		return failures;
	}

	// A citizen-like skeleton facing +X, left +Y: pelvis, spine, neck, head, arms with hands, legs with ankles
	static PicassoPoseSkeleton Skeleton()
	{
		var names = new List<string> { "root", "pelvis", "spine_0", "neck_0", "head", "arm_upper_L", "arm_lower_L", "hand_L", "arm_upper_R", "arm_lower_R", "hand_R", "leg_upper_L", "leg_lower_L", "ankle_L", "leg_upper_R", "leg_lower_R", "ankle_R" };
		var parents = new List<int> { -1, 0, 1, 2, 3, 2, 5, 6, 2, 8, 9, 1, 11, 12, 1, 14, 15 };
		var positions = new Vector3[]
		{
			Vector3.Zero, new Vector3( 0f, 0f, 38f ), new Vector3( 0f, 0f, 48f ), new Vector3( 0f, 0f, 60f ), new Vector3( 0f, 0f, 64f ),
			new Vector3( 0f, 7f, 58f ), new Vector3( 0f, 18f, 58f ), new Vector3( 0f, 28f, 58f ),
			new Vector3( 0f, -7f, 58f ), new Vector3( 0f, -18f, 58f ), new Vector3( 0f, -28f, 58f ),
			new Vector3( 0f, 4f, 36f ), new Vector3( 0.5f, 4f, 20f ), new Vector3( 0f, 4f, 4f ),
			new Vector3( 0f, -4f, 36f ), new Vector3( 0.5f, -4f, 20f ), new Vector3( 0f, -4f, 4f ),
		};
		var rotations = new Rotation[names.Count];
		for ( int i = 0; i < rotations.Length; i++ ) rotations[i] = Rotation.Identity;
		return new PicassoPoseSkeleton( names, parents, positions, rotations );
	}
}
