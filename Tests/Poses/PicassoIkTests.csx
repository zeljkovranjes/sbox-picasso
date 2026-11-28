/// <summary>
/// Engine-free checks of the pose editor's full body IK (the Bullshido port): a hand reaches a goal within reach and
/// keeps its bone lengths, a goal out of reach stays finite, a pinned foot holds while the hand moves, a hinge's limit
/// keeps the elbow nearly straight where a free one bends, and the skeleton order puts parents first.
/// <see cref="Run"/> returns the failures.
/// </summary>
public static class PicassoIkTests
{
	public static List<string> Run()
	{
		var failures = new List<string>();

		// Reach within reach
		var rig = Rig( false );
		var positions = Positions();
		var rotations = Rotations();
		var hand = rig.EffectorOf( "hand" );
		var foot = rig.EffectorOf( "foot" );
		if ( !rig.IsReady ) failures.Add( "The rig didn't build: " + rig.Error );
		var goal = new Vector3( 14f, 0f, 18f );
		rig.SetGoal( hand, goal, Rotation.Identity );
		rig.SetGoal( foot, positions[6], Rotation.Identity );
		rig.Solve( positions, rotations );
		if ( (positions[4] - goal).Length > 0.5f ) failures.Add( "The hand missed a goal within reach by " + (positions[4] - goal).Length );
		if ( MathF.Abs( (positions[3] - positions[2]).Length - 10.05f ) > 0.3f ) failures.Add( "The upper arm stretched to " + (positions[3] - positions[2]).Length );
		if ( MathF.Abs( (positions[4] - positions[3]).Length - 10.05f ) > 0.3f ) failures.Add( "The forearm stretched to " + (positions[4] - positions[3]).Length );
		// Pin: the foot stays where it was
		if ( (positions[6] - new Vector3( 0f, 3f, -20f )).Length > 0.3f ) failures.Add( "The pinned foot moved by " + (positions[6] - new Vector3( 0f, 3f, -20f )).Length );
		// Root pinned to its input
		if ( positions[0].Length > 0.01f ) failures.Add( "The pinned root moved" );

		// Out of reach: finite, the arm straight towards it, no longer than it is
		positions = Positions();
		rotations = Rotations();
		rig.SetGoal( hand, new Vector3( 100f, 0f, 10f ), Rotation.Identity );
		rig.Solve( positions, rotations );
		var finite = true;
		for ( int i = 0; i < positions.Length; i++ )
			if ( !float.IsFinite( positions[i].x ) || !float.IsFinite( positions[i].y ) || !float.IsFinite( positions[i].z ) || !float.IsFinite( rotations[i].w ) ) finite = false;
		if ( !finite ) failures.Add( "A goal out of reach gave a non-finite pose" );
		if ( (positions[4] - positions[0]).Length > 20.5f + 10f ) failures.Add( "The arm stretched past its length reaching far" );

		// Joint limits: a hinge elbow limited to ±4 degrees stays nearly straight; a free one bends
		var free = Bend( Rig( false ) );
		var limited = Bend( Rig( true ) );
		if ( free < 20f ) failures.Add( "A free elbow bent only " + free + " degrees reaching near" );
		// The reference pose already bends 11.4 degrees (the elbow sits 1 above the line): the limit allows 4 more
		if ( limited > 11.4f + 6f ) failures.Add( "A limited elbow bent " + limited + " degrees (11.4 at rest, limit 4)" );

		// Depth-first order: parents first, children in index order
		var order = PicassoIkRig.DepthFirst( new List<int> { -1, 0, 0, 1, -1 } );
		if ( string.Join( ",", order ) != "0,1,3,2,4" ) failures.Add( "Depth-first order was " + string.Join( ",", order ) );
		if ( PicassoIkRig.DepthFirst( new List<int> { 1, 0 } ).Length != 0 ) failures.Add( "A loop of parents was ordered" );
		return failures;
	}

	// root, spine, shoulder, elbow (slightly bent), hand along +x; hip, foot below
	static PicassoIkRig Rig( bool limitElbow )
	{
		var names = new List<string> { "root", "spine", "shoulder", "elbow", "hand", "hip", "foot" };
		var parents = new List<int> { -1, 0, 1, 2, 3, 0, 5 };
		var rig = new PicassoIkRig( names, parents, Positions(), Rotations(), "root", new List<string> { "hand", "foot" } );
		rig.Settings.RootMode = PicassoIkRootMode.PinToInput;
		rig.Settings.Iterations = 30;
		if ( limitElbow )
		{
			var elbow = rig.BoneSettings( "elbow" );
			elbow.X = PicassoIkLimit.Locked;
			elbow.Z = PicassoIkLimit.Locked;
			elbow.Y = PicassoIkLimit.Limited;
			elbow.MinY = -4f;
			elbow.MaxY = 4f;
		}
		return rig;
	}

	static Vector3[] Positions() => new Vector3[] { new Vector3( 0f, 0f, 0f ), new Vector3( 0f, 0f, 5f ), new Vector3( 0f, 0f, 10f ), new Vector3( 10f, 0f, 11f ), new Vector3( 20f, 0f, 10f ), new Vector3( 0f, 3f, -10f ), new Vector3( 0f, 3f, -20f ) };

	static Rotation[] Rotations() => new Rotation[] { Rotation.Identity, Rotation.Identity, Rotation.Identity, Rotation.Identity, Rotation.Identity, Rotation.Identity, Rotation.Identity };

	// How far the elbow bends (degrees between upper arm and forearm) reaching for a goal near the shoulder
	static float Bend( PicassoIkRig rig )
	{
		var positions = Positions();
		var rotations = Rotations();
		rig.SetGoal( rig.EffectorOf( "hand" ), new Vector3( 6f, 0f, 12f ), Rotation.Identity );
		rig.SetGoal( rig.EffectorOf( "foot" ), positions[6], Rotation.Identity );
		rig.Solve( positions, rotations );
		var upper = (positions[3] - positions[2]).Normal;
		var lower = (positions[4] - positions[3]).Normal;
		return PicassoIkMath.Degrees( PicassoIkMath.Acos( Vector3.Dot( upper, lower ) ) );
	}
}
