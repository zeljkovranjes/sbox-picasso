/// <summary>
/// Engine-free checks of animation code: reading settings and keys, every cap with its message, a write/read round
/// trip, numbers in any setting, sampling (blends, the loop's wrap, the move on the spot), the starter wave lifting the
/// hand, lining a T-pose up with an A-pose, the library's cap, the network state, base64 and floats.
/// <see cref="Run"/> returns the failures.
/// </summary>
public static class PicassoAnimationCodeTests
{
	public static List<string> Run()
	{
		var failures = new List<string>();
		Numbers( failures );
		Reading( failures );
		Caps( failures );
		RoundTrip( failures );
		Sampling( failures );
		Starter( failures );
		Align( failures );
		Library( failures );
		Bytes( failures );
		return failures;
	}

	static void Numbers( List<string> failures )
	{
		if ( MathF.Abs( PicassoAnimationNumbers.ParseAll( "1.5e-05" ) - 0.000015f ) > 1e-9f ) failures.Add( "An exponent didn't read" );
		if ( PicassoAnimationNumbers.ParseAll( "-12" ) != -12f ) failures.Add( "-12 didn't read" );
		if ( !float.IsNaN( PicassoAnimationNumbers.ParseAll( "1,5" ) ) ) failures.Add( "A comma read as a number" );
		if ( !float.IsNaN( PicassoAnimationNumbers.ParseAll( "abc" ) ) ) failures.Add( "A word read as a number" );
		if ( PicassoAnimationNumbers.Write( 3.14159f, 2 ) != "3.14" ) failures.Add( "3.14159 wrote as " + PicassoAnimationNumbers.Write( 3.14159f, 2 ) );
		if ( PicassoAnimationNumbers.Write( -0.04f, 1 ) != "0" ) failures.Add( "-0.04 at one decimal wasn't 0" );
		if ( PicassoAnimationNumbers.Write( -2.5f, 2 ) != "-2.5" ) failures.Add( "-2.5 wrote as " + PicassoAnimationNumbers.Write( -2.5f, 2 ) );
		if ( PicassoAnimationNumbers.Write( 30f, 2 ) != "30" ) failures.Add( "30 kept its zeros" );
	}

	static void Reading( List<string> failures )
	{
		var clip = PicassoAnimationCode.Read( "// a comment first\nAnimation \"Bow // low\"\nlength 2\nloop no\nspeed 1.5\nsmooth yes\ntravel yes\n\nspine_2\n\t0 0 0 0\n\t1, 40, 0, 0 // forward\nHAND_r 0.5 0 10 0\nmove\n\t0 0 0 0\n\t2 10 0 -3\n" );
		if ( !clip.IsGood ) failures.Add( "Good code had mistakes: " + PicassoAnimationCode.Why( clip ) );
		if ( clip.Name != "Bow // low" ) failures.Add( "The name with // in its quotes read as " + clip.Name );
		if ( clip.Seconds != 2f || clip.Loop || clip.Speed != 1.5f || !clip.Smooth || !clip.Travel ) failures.Add( "The settings didn't read" );
		var spine = clip.Bones[PicassoAnimationBones.Spine2];
		if ( spine is null || spine.Count != 2 || MathF.Abs( spine.Turns[1].Angles().pitch - 40f ) > 0.01f ) failures.Add( "spine_2's keys didn't read" );
		var hand = clip.Bones[PicassoAnimationBones.HandR];
		if ( hand is null || hand.Count != 1 || hand.Times[0] != 0.5f ) failures.Add( "A key on its bone's line (any case) didn't read" );
		if ( clip.Move is null || clip.Move.Count != 2 || clip.Move.Moves[1].x != 10f ) failures.Add( "The move didn't read" );
		if ( clip.KeyCount != 5 || clip.BoneCount != 2 ) failures.Add( "Keys and bones were counted as " + clip.KeyCount + " and " + clip.BoneCount );
		if ( PicassoAnimationCode.NameOf( "  Animation \"Wave\"\nlength 1" ) != "Wave" ) failures.Add( "NameOf didn't find the name" );
		if ( PicassoAnimationCode.NameOf( PicassoAnimationCode.Rename( "Animation \"Wave\"\nlength 1\n", "Hello there" ) ) != "Hello there" ) failures.Add( "Rename didn't rename" );
	}

	static void Caps( List<string> failures )
	{
		Refused( failures, "length 1\nhead 0 0 0 0", 1, "Animation", "no header" );
		Refused( failures, "Animation \"A\"\nlength 31\nhead 0 0 0 0", 2, "seconds", "a 31 s length" );
		Refused( failures, "Animation \"A\"\nhead\n\t0 0 0 0\n\t0.01 0 10 0", 4, "apart", "keys 0.01 s apart" );
		Refused( failures, "Animation \"A\"\nhead\n\t1 0 0 0\n\t0.5 0 10 0", 4, "Times go up", "keys going back in time" );
		Refused( failures, "Animation \"A\"\narm_upper_right\n\t0 0 0 0", 2, "arm_upper_R", "a mistyped bone (with a suggestion)" );
		Refused( failures, "Animation \"A\"\nspeed 5\nhead 0 0 0 0", 2, "speed", "speed 5" );
		Refused( failures, "Animation \"A\"\nhead\n\t0 0 0", 3, "three numbers", "a key short of a number" );
		Refused( failures, "Animation \"A\"\nmove\n\t0 3000 0 0", 3, "inches", "a move too far" );
		Refused( failures, "Animation \"A\"\nlength 1\nhead\n\t2 0 0 0", 4, "after the length", "a key after the length" );
		Refused( failures, "Animation \"A\"\nloop maybe\nhead 0 0 0 0", 2, "yes or no", "loop maybe" );
		Refused( failures, "Animation \"A\"\nlength 1", 2, "no keys", "no keys" );
		Refused( failures, "1 0 0 0", 1, "Animation", "a key before the header" );
		// Too big: refused before it is read, with both sizes
		var big = new System.Text.StringBuilder();
		big.Append( "Animation \"Big\"\nhead\n" );
		while ( big.Length <= PicassoAnimationLimits.MostCode ) big.Append( "// padding padding padding padding padding\n" );
		var refusal = PicassoAnimationLimits.Refusal( big.ToString() );
		if ( !refusal.Contains( "48,000" ) ) failures.Add( "Oversized code wasn't refused with the cap: " + refusal );
		// Keys exactly 1/30 s apart (rounded to 0.03 and 0.04) are fine
		var fine = PicassoAnimationCode.Read( "Animation \"A\"\nhead\n\t0 0 0 0\n\t0.03 0 1 0\n\t0.07 0 2 0\n\t0.1 0 3 0" );
		if ( !fine.IsGood ) failures.Add( "30 keys a second were refused: " + PicassoAnimationCode.Why( fine ) );
		if ( PicassoAnimationLimits.SavedRefusal( PicassoAnimationLimits.MostSaved ) == "" ) failures.Add( "A 51st saved animation wasn't refused" );
		var state = new PicassoAnimationState();
		state.Code = "Animation \"A\"\nhead\n\t0 0 0 0\n\t0.01 0 10 0";
		if ( state.Refusal() == "" ) failures.Add( "A state with bad code wasn't refused" );
		state.Code = "";
		if ( state.Refusal() != "" || state.IsActive ) failures.Add( "An empty state was refused or active" );
	}

	static void Refused( List<string> failures, string code, int line, string words, string what )
	{
		var clip = PicassoAnimationCode.Read( code );
		var error = clip.FirstError();
		if ( error is null )
		{
			failures.Add( "Not refused: " + what );
			return;
		}
		if ( error.Line != line || !error.Message.Contains( words ) ) failures.Add( "Refused " + what + " as line " + error.Line + ": " + error.Message );
	}

	static void RoundTrip( List<string> failures )
	{
		var code = "Animation \"Trip\"\nlength 1.5\nloop yes\nspeed 0.5\nsmooth no\ntravel no\n\narm_upper_L\n\t0 10 20 30\n\t0.75 -45.5 90 -170\n\t1.5 0 0 0\nleg_lower_R\n\t0.2 0 0 -60\nmove\n\t0 0 0 0\n\t1 5.5 -2 1\n";
		var first = PicassoAnimationCode.Read( code );
		var written = PicassoAnimationCode.Write( first, "From a test", 1 );
		var second = PicassoAnimationCode.Read( written );
		if ( !second.IsGood ) failures.Add( "Written code didn't read back: " + PicassoAnimationCode.Why( second ) );
		if ( !written.Contains( "// From a test" ) ) failures.Add( "The comment wasn't written" );
		if ( second.Name != first.Name || second.Seconds != first.Seconds || second.Speed != first.Speed || second.Loop != first.Loop ) failures.Add( "Settings changed in a round trip" );
		if ( second.KeyCount != first.KeyCount ) failures.Add( "Keys changed in a round trip: " + first.KeyCount + " to " + second.KeyCount );
		for ( int b = 0; b < PicassoAnimationBones.Count; b++ )
		{
			var a = first.Bones[b];
			var c = second.Bones[b];
			if ( a is null && c is null ) continue;
			if ( a is null || c is null || a.Count != c.Count )
			{
				failures.Add( PicassoAnimationBones.NameOf( b ) + " changed in a round trip" );
				continue;
			}
			for ( int k = 0; k < a.Count; k++ )
				if ( Angle( a.Turns[k], c.Turns[k] ) > 0.2f || a.Times[k] != c.Times[k] ) failures.Add( PicassoAnimationBones.NameOf( b ) + " key " + k + " moved in a round trip" );
		}
		if ( (second.Move.Moves[1] - first.Move.Moves[1]).Length > 0.06f ) failures.Add( "The move changed in a round trip" );
	}

	static void Sampling( List<string> failures )
	{
		var clip = PicassoAnimationCode.Read( "Animation \"S\"\nlength 2\nloop yes\nhead\n\t0 0 0 0\n\t1 0 90 0\nmove\n\t0 0 0 0\n\t1 10 0 4\n\t2 20 0 0\n" );
		var turns = new Rotation[PicassoAnimationBones.Count];
		clip.Sample( 0.5f, turns );
		if ( MathF.Abs( turns[PicassoAnimationBones.Head].Angles().yaw - 45f ) > 0.5f ) failures.Add( "Halfway between keys wasn't half the turn" );
		// The loop's wrap: from the last key (1 s, 90) back to the first (0 s, 0) over the last second
		clip.Sample( 1.5f, turns );
		if ( MathF.Abs( turns[PicassoAnimationBones.Head].Angles().yaw - 45f ) > 0.5f ) failures.Add( "The loop didn't blend its last key into its first: " + turns[PicassoAnimationBones.Head].Angles().yaw );
		clip.Sample( 2.5f, turns );
		if ( MathF.Abs( turns[PicassoAnimationBones.Head].Angles().yaw - 45f ) > 0.5f ) failures.Add( "Time past the end didn't go round" );
		// The head rides the neck: a turned pelvis turns it
		var rides = PicassoAnimationCode.Read( "Animation \"R\"\npelvis 0 0 30 0\n" );
		rides.Sample( 0f, turns );
		if ( MathF.Abs( turns[PicassoAnimationBones.Head].Angles().yaw - 30f ) > 0.5f ) failures.Add( "A child didn't ride its turned parent" );
		// On the spot: the forward drift taken out, the bob kept
		clip.Sample( 1f, turns );
		if ( MathF.Abs( clip.Root.x ) > 0.01f || MathF.Abs( clip.Root.z - 4f ) > 0.01f ) failures.Add( "The move on the spot was " + clip.Root );
		clip.Travel = true;
		clip.Sample( 1f, turns );
		if ( MathF.Abs( clip.Root.x - 10f ) > 0.01f ) failures.Add( "The move didn't travel with travel yes" );
		// Once: held at the end
		var once = PicassoAnimationCode.Read( "Animation \"O\"\nloop no\nhead\n\t0 0 0 0\n\t1 0 90 0\n" );
		once.Sample( 5f, turns );
		if ( MathF.Abs( turns[PicassoAnimationBones.Head].Angles().yaw - 90f ) > 0.5f ) failures.Add( "A clip that plays once didn't hold its end" );
	}

	// The starter wave raises the right hand above the head on a citizen-like rest
	static void Starter( List<string> failures )
	{
		var clip = PicassoAnimationCode.Read( PicassoAnimationDocs.Starter( "Wave" ) );
		if ( !clip.IsGood )
		{
			failures.Add( "The starter didn't read: " + PicassoAnimationCode.Why( clip ) );
			return;
		}
		var rest = PicassoAnimationRest.Standard();
		var turns = new Rotation[PicassoAnimationBones.Count];
		clip.Sample( 0f, turns );
		var places = Places( rest, turns );
		if ( places[PicassoAnimationBones.HandR].z <= rest.Positions[PicassoAnimationBones.Head].z ) failures.Add( "The starter wave didn't raise the right hand above the head: " + places[PicassoAnimationBones.HandR] );
		if ( places[PicassoAnimationBones.HandR].y >= 0f ) failures.Add( "The starter wave's hand crossed to the left" );
		var docs = new PicassoAnimationDocs();
		foreach ( var doc in docs.Entries )
		{
			var example = PicassoAnimationCode.Read( doc.Example );
			if ( !example.IsGood ) failures.Add( "The reference's example for " + doc.Key + " has a mistake: " + PicassoAnimationCode.Why( example ) );
		}
	}

	// A T-pose's limbs lined up with the A-pose: its turned rest arm points where the A-pose's does
	static void Align( List<string> failures )
	{
		var a = PicassoAnimationRest.Standard();
		var t = PicassoAnimationRest.Standard();
		t.Set( PicassoAnimationBones.ForearmL, new Vector3( 0f, 17f, 57f ) );
		t.Set( PicassoAnimationBones.HandL, new Vector3( 0f, 27f, 57f ) );
		var align = new Rotation[PicassoAnimationBones.Count];
		t.Align( a, align );
		var along = align[PicassoAnimationBones.UpperArmL] * t.Direction( PicassoAnimationBones.UpperArmL );
		if ( (along - a.Direction( PicassoAnimationBones.UpperArmL )).Length > 0.01f ) failures.Add( "Lining up didn't turn the T-pose arm onto the A-pose's" );
		if ( Angle( align[PicassoAnimationBones.HandL], align[PicassoAnimationBones.ForearmL] ) > 0.01f ) failures.Add( "The hand didn't take its forearm's lining up" );
		if ( Angle( align[PicassoAnimationBones.Head], Rotation.Identity ) > 0.01f ) failures.Add( "The head was lined up" );
		if ( MathF.Abs( a.Height - 36f ) > 0.01f ) failures.Add( "The standard rest's hip height was " + a.Height );
	}

	static void Library( List<string> failures )
	{
		var library = new PicassoAnimationLibrary();
		var code = "Animation \"L\"\nloop no\nhead\n\t0 0 0 0\n\t2 0 40 0\n";
		for ( int i = 0; i < PicassoAnimationLimits.MostSaved; i++ )
		{
			var why = library.Keep( "", code, "", "id" + i, i );
			if ( why != "" ) failures.Add( "Keeping animation " + i + " was refused: " + why );
		}
		if ( library.Keep( "", code, "", "extra", 99 ) == "" ) failures.Add( "The library kept more than the cap" );
		if ( library.Keep( "id3", code.Replace( "40", "50" ), "", "x", 0 ) != "" ) failures.Add( "Replacing a kept animation at the cap was refused" );
		var entry = library.Find( "id3" );
		if ( entry is null || entry.Seconds != 2f || entry.Loop || entry.Name != "L" ) failures.Add( "A kept entry's description was wrong" );
		if ( library.Keep( "", "Animation \"Bad\"\nhead 0 0 0", "", "bad", 0 ) == "" ) failures.Add( "The library kept code with a mistake" );
		if ( !library.Remove( "id3" ) || library.Find( "id3" ) is not null ) failures.Add( "Removing didn't remove" );
	}

	static void Bytes( List<string> failures )
	{
		var bytes = PicassoAnimationBase64.Read( "AAECAw==", 0, 1, 2 );
		if ( bytes is null || bytes.Length != 2 || bytes[0] != 1 || bytes[1] != 2 ) failures.Add( "Base64 from the middle didn't read" );
		if ( PicassoAnimationBase64.Read( "AA*CAw==", 0, 0, 3 ) is not null ) failures.Add( "Base64 with a stray character read" );
		var one = new byte[] { 0, 0, 128, 63, 243, 4, 53, 191 };
		if ( PicassoAnimationBase64.Float( one, 0 ) != 1f ) failures.Add( "1.0 didn't decode" );
		if ( MathF.Abs( PicassoAnimationBase64.Float( one, 4 ) + 0.70710677f ) > 1e-6f ) failures.Add( "-0.7071 didn't decode" );
		var shorts = new byte[] { 255, 127, 1, 128 };
		if ( PicassoAnimationBase64.Component( shorts, 0, 5122, true ) != 1f || PicassoAnimationBase64.Component( shorts, 2, 5122, true ) != -1f ) failures.Add( "Normalized shorts didn't decode" );
		var json = PicassoAnimationJson.Parse( "{ \"a\": [1, 2.5e1, -3], \"b\": \"x\\\"y\", \"c\": true, \"d\": null, \"e\": {} }" );
		if ( json is null || json.Get( "a" ).At( 1 ).Value != 25 || json.TextOf( "b" ) != "x\"y" || json.Get( "c" ).Value != 1 ) failures.Add( "JSON didn't read" );
		if ( PicassoAnimationJson.Parse( "{ \"a\": [1, 2 }" ) is not null ) failures.Add( "Broken JSON read" );
	}

	/// <summary>Where each bone stands under model-space turns on a rest (parents first).</summary>
	public static Vector3[] Places( PicassoAnimationRest rest, Rotation[] turns )
	{
		var places = new Vector3[PicassoAnimationBones.Count];
		for ( int b = 0; b < PicassoAnimationBones.Count; b++ )
		{
			var parent = PicassoAnimationBones.ParentOf( b );
			places[b] = parent < 0 ? rest.Positions[b] : places[parent] + turns[parent] * (rest.Positions[b] - rest.Positions[parent]);
		}
		return places;
	}

	public static float Angle( Rotation a, Rotation b )
	{
		var dot = MathF.Abs( a.x * b.x + a.y * b.y + a.z * b.z + a.w * b.w );
		return 2f * MathF.Acos( MathF.Min( dot, 1f ) ) * 180f / MathF.PI;
	}
}
