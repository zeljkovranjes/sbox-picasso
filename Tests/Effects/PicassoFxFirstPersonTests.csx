/// <summary>
/// Engine-free checks of what your own first-person view keeps of your effects: only the hands and the held weapon's
/// joints (<see cref="PicassoFxJoints.SeenInFirstPerson"/>), and sprites a script put at world places
/// (<see cref="PicassoFxSwarm.EmitsAtPlaces"/>). <see cref="Run"/> returns the failures.
/// </summary>
public static class PicassoFxFirstPersonTests
{
	public static List<string> Run()
	{
		var failures = new List<string>();
		var joints = new PicassoFxJoints();
		var seen = new List<string> { "LeftHand", "RightHand", "Weapon", "Muzzle" };
		for ( int joint = 0; joint < joints.Names.Count; joint++ )
		{
			var name = joints.Names[joint];
			var expected = seen.Contains( name );
			if ( PicassoFxJoints.SeenInFirstPerson( joint ) != expected )
				failures.Add( name + ": seen in first person should be " + expected );
		}

		if ( PicassoFxJoints.SeenInFirstPerson( -1 ) ) failures.Add( "no joint: should not be seen in first person" );
		if ( !PicassoFxJoints.SeenInFirstPerson( PicassoFxGearCalls.FirstPart ) ) failures.Add( "a weapon part slot: should be seen in first person (it sits on the first-person model)" );
		if ( PicassoFxJoints.SeenInFirstPerson( PicassoFxGearCalls.FirstWorn ) ) failures.Add( "a worn cosmetic slot: should not be seen in first person" );

		var swarm = new PicassoFxSwarm();
		swarm.Emit( 4 );
		if ( swarm.EmitsAtPlaces ) failures.Add( "Emit: not at places" );
		swarm.EmitAt( new Vector3( 1f, 2f, 3f ), 0 );
		if ( swarm.EmitsAtPlaces ) failures.Add( "EmitAt of none: not at places" );
		swarm.EmitAt( new Vector3( 1f, 2f, 3f ), 3 );
		if ( !swarm.EmitsAtPlaces ) failures.Add( "EmitAt: at places" );
		swarm.Clear();
		if ( !swarm.EmitsAtPlaces ) failures.Add( "Clear: still a layer that puts sprites at places" );

		return failures;
	}
}
