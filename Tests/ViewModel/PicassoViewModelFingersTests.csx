/// <summary>
/// Engine-free checks of <see cref="PicassoViewModelFingers"/>: the citizen's own names, Valve's bipeds, Mixamo's,
/// chains it can't tell left out, the other hand untouched. <see cref="Run"/> returns the failures.
/// </summary>
public static class PicassoViewModelFingersTests
{
	public static List<string> Run()
	{
		var failures = new List<string>();
		var fingers = new PicassoViewModelFingers();

		// The citizen: meta bones, then three segments; the thumb has none
		var names = new List<string>();
		var parents = new List<int>();
		Add( names, parents, "hand_R", -1 );
		var meta = Add( names, parents, "finger_index_meta_R", 0 );
		var index0 = Add( names, parents, "finger_index_0_R", meta );
		var index1 = Add( names, parents, "finger_index_1_R", index0 );
		Add( names, parents, "finger_index_2_R", index1 );
		var thumb0 = Add( names, parents, "finger_thumb_0_R", 0 );
		var thumb1 = Add( names, parents, "finger_thumb_1_R", thumb0 );
		Add( names, parents, "finger_thumb_2_R", thumb1 );
		Add( names, parents, "hold_R", 0 );
		var found = fingers.Match( names, parents, 0, "R" );
		for ( int i = 1; i < names.Count; i++ )
		{
			var want = names[i] == "hold_R" ? "" : names[i];
			if ( found[i] != want ) failures.Add( "Citizen: " + names[i] + " came out '" + found[i] + "'" );
		}
		if ( found[0] != "" ) failures.Add( "Citizen: the hand itself was named a finger" );

		// Valve's biped: Finger0 the thumb … Finger4 the pinky, the tip past three segments left out
		names = new List<string>();
		parents = new List<int>();
		Add( names, parents, "ValveBiped.Bip01_L_Hand", -1 );
		var right = Add( names, parents, "ValveBiped.Bip01_R_Hand", -1 );
		for ( int digit = 0; digit < 5; digit++ )
		{
			var at = Add( names, parents, "ValveBiped.Bip01_R_Finger" + digit, right );
			at = Add( names, parents, "ValveBiped.Bip01_R_Finger" + digit + "1", at );
			at = Add( names, parents, "ValveBiped.Bip01_R_Finger" + digit + "2", at );
			Add( names, parents, "ValveBiped.Bip01_R_Finger" + digit + "2_end", at );
		}
		var valve = fingers.Match( names, parents, right, "R" );
		if ( valve[names.IndexOf( "ValveBiped.Bip01_R_Finger0" )] != "finger_thumb_0_R" ) failures.Add( "Valve: Finger0 isn't the thumb's first" );
		if ( valve[names.IndexOf( "ValveBiped.Bip01_R_Finger12" )] != "finger_index_2_R" ) failures.Add( "Valve: Finger12 isn't the index's third" );
		if ( valve[names.IndexOf( "ValveBiped.Bip01_R_Finger41" )] != "finger_pinky_1_R" ) failures.Add( "Valve: Finger41 isn't the pinky's second" );
		if ( valve[names.IndexOf( "ValveBiped.Bip01_R_Finger22_end" )] != "" ) failures.Add( "Valve: a fourth bone was named" );
		if ( valve[0] != "" ) failures.Add( "Valve: the other hand was named" );

		// Mixamo: digits by word; a chain without one is left out
		names = new List<string>();
		parents = new List<int>();
		var hand = Add( names, parents, "mixamorig:LeftHand", -1 );
		var ring = Add( names, parents, "mixamorig:LeftHandRing1", hand );
		Add( names, parents, "mixamorig:LeftHandRing2", ring );
		var odd = Add( names, parents, "mixamorig:LeftHandStrap", hand );
		var little = Add( names, parents, "Little_01_L", hand );
		var mixamo = fingers.Match( names, parents, hand, "L" );
		if ( mixamo[ring] != "finger_ring_0_L" || mixamo[ring + 1] != "finger_ring_1_L" ) failures.Add( "Mixamo: the ring finger came out '" + mixamo[ring] + "', '" + mixamo[ring + 1] + "'" );
		if ( mixamo[odd] != "" ) failures.Add( "Mixamo: a strap was named a finger" );
		if ( mixamo[little] != "finger_pinky_0_L" ) failures.Add( "Mixamo: 'Little' isn't the pinky" );

		if ( fingers.Match( names, parents, -1, "L" ).Count != names.Count ) failures.Add( "No hand: the list isn't one per bone" );
		return failures;
	}

	static int Add( List<string> names, List<int> parents, string name, int parent )
	{
		names.Add( name );
		parents.Add( parent );
		return names.Count - 1;
	}
}
