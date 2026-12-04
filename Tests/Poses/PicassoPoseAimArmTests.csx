/// <summary>
/// Engine-free checks of <see cref="PicassoPoseAimArm"/>: the solved arm puts the hand on a target in reach, keeps
/// both bones' lengths, bends the elbow towards the pole, and reaches towards a target too far away (arm nearly
/// straight); every hold type has a right hand, the two-handed ones a left. <see cref="Run"/> returns the failures.
/// </summary>
public static class PicassoPoseAimArmTests
{
	public static List<string> Run()
	{
		var failures = new List<string>();
		// A right arm hanging in an A-pose: shoulder, elbow, hand (model space, x forward, y left, z up)
		var shoulder = new Vector3( 0f, -7f, 55f );
		var elbow = new Vector3( 0f, -14f, 46f );
		var hand = new Vector3( 0f, -18f, 36f );
		var upperLength = (elbow - shoulder).Length;
		var lowerLength = (hand - elbow).Length;
		var pole = PicassoPoseAimArm.Pole( true );

		// In reach: just below and in front of the shoulder (the rpg's right hand)
		var near = shoulder + new Vector3( 6f, 1f, -5f );
		var at = Place( shoulder, elbow, hand, PicassoPoseAimArm.Solve( shoulder, elbow, hand, near, pole ) );
		if ( (at[1] - near).Length > 0.05f ) failures.Add( "A target in reach was missed by " + (at[1] - near).Length );
		if ( MathF.Abs( (at[0] - shoulder).Length - upperLength ) > 0.01f || MathF.Abs( (at[1] - at[0]).Length - lowerLength ) > 0.01f ) failures.Add( "The arm's bones changed length" );
		// The elbow bends down and out (the right side is -y), not up
		var middle = (shoulder + near) * 0.5f;
		if ( at[0].z >= middle.z || at[0].y >= middle.y ) failures.Add( "The elbow didn't bend down and out: " + at[0] );

		// Out of reach: out front at shoulder height (the pistol): towards it, the arm nearly straight
		var far = shoulder + new Vector3( 40f, 2f, -1f );
		var reached = Place( shoulder, elbow, hand, PicassoPoseAimArm.Solve( shoulder, elbow, hand, far, pole ) );
		var span = (reached[1] - shoulder).Length;
		var expected = (upperLength + lowerLength) * PicassoPoseAimArm.MostReach;
		if ( MathF.Abs( span - expected ) > 0.05f ) failures.Add( "A far target reached " + span + ", not " + expected );
		var aim = Vector3.Dot( (reached[1] - shoulder).Normal, (far - shoulder).Normal );
		if ( aim < 0.999f ) failures.Add( "A far target wasn't reached towards (" + aim + ")" );
		if ( MathF.Abs( reached[1].z - shoulder.z ) > 2f ) failures.Add( "The pistol hand isn't at shoulder height: " + reached[1].z );

		// A target on the shoulder itself doesn't break it
		var odd = PicassoPoseAimArm.Solve( shoulder, elbow, hand, shoulder, pole );
		if ( odd.Length != 2 ) failures.Add( "A target on the shoulder gave no turns" );

		// Every hold type has a right hand; the two-handed ones a left; others none
		var types = new string[] { "pistol", "rifle", "shotgun", "rpg" };
		foreach ( var type in types )
		{
			if ( PicassoPoseAimArm.Target( type, true ) is null ) failures.Add( type + " has no right hand" );
			if ( (PicassoPoseAimArm.Target( type, false ) is null) != (type == "pistol") ) failures.Add( type + "'s left hand is wrong" );
		}
		if ( PicassoPoseAimArm.Target( "melee", true ) is not null || PicassoPoseAimArm.Target( null, true ) is not null ) failures.Add( "An unknown hold type has an aim" );
		// The rpg's right hand stays by the shoulder, the pistol's goes well out front
		if ( PicassoPoseAimArm.Target( "rpg", true )[0] > 0.12f || PicassoPoseAimArm.Target( "pistol", true )[0] < 0.35f ) failures.Add( "The rpg or pistol hand is in the wrong place" );
		return failures;
	}

	// Elbow and hand after the turns (each bone's offset from its parent turned by its own turn)
	static Vector3[] Place( Vector3 shoulder, Vector3 elbow, Vector3 hand, Rotation[] turns )
	{
		var elbowNow = shoulder + turns[0] * (elbow - shoulder);
		var handNow = elbowNow + turns[1] * (hand - elbow);
		return new Vector3[] { elbowNow, handNow };
	}
}
