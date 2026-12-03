/// <summary>
/// Engine-free checks of which joint a cosmetic rides (<see cref="PicassoCosmeticRules"/>): wristwear rides a hand, so
/// it can be moved, turned and sized (bone-merged, as it was, its own transform was ignored); auto-fit fits only head
/// and neck items; clothes ride a bone only once placed freely; no item rides the root or an IK target.
/// <see cref="Run"/> returns the failures.
/// </summary>
public static class PicassoCosmeticRulesTests
{
	public static List<string> Run()
	{
		var failures = new List<string>();
		var rules = new PicassoCosmeticRules();

		// Watches, bracelets and rings ride the nearer hand, without auto-fit
		foreach ( var category in new string[] { "WristWatch", "Wristwear", "Ring" } )
		{
			var joint = rules.JointOf( rules.GroupOf( category ) );
			if ( joint == "" ) failures.Add( $"{category} follows the whole body: it can't be moved, turned or sized" );
			else if ( rules.Fits( joint ) ) failures.Add( $"{category} rides '{joint}', which auto-fit fits (only head and neck are measured)" );
			else if ( !rules.PicksNearest( joint ) ) failures.Add( $"{category} rides the first of '{joint}''s bones, not the nearer hand" );
			else if ( !HasBoth( rules.BonesOf( joint ) ) ) failures.Add( $"{category}'s joint '{joint}' doesn't offer both hands" );
		}

		// Head and neck items keep auto-fit
		if ( !rules.Fits( rules.JointOf( rules.GroupOf( "Hat" ) ) ) ) failures.Add( "Hats lost auto-fit" );
		if ( !rules.Fits( rules.JointOf( rules.GroupOf( "Necklace" ) ) ) ) failures.Add( "Necklaces lost auto-fit" );

		// Clothes follow the body until placed freely; then they ride the bone nearest them; pinned items keep their joint
		var shirt = rules.JointOf( rules.GroupOf( "Shirt" ) );
		if ( rules.JointFor( shirt, false ) != "" ) failures.Add( "A shirt rides a bone while auto-fitted: it would stop bending with the body" );
		var freeShirt = rules.JointFor( shirt, true );
		if ( freeShirt == "" || !rules.AnyBone( freeShirt ) || !rules.PicksNearest( freeShirt ) || rules.Fits( freeShirt ) ) failures.Add( $"A shirt placed freely rides '{freeShirt}', not the body's nearest bone" );
		if ( rules.JointFor( "head", true ) != "head" ) failures.Add( "A hat placed freely left its head" );

		if ( rules.Rides( "root" ) || rules.Rides( "Root_IK" ) || rules.Rides( "hand_R_IK_target" ) || rules.Rides( "ik_hand_l" ) || rules.Rides( "" ) ) failures.Add( "A cosmetic may ride the root or an IK bone" );
		if ( !rules.Rides( "spine_2" ) || !rules.Rides( "hand_L" ) ) failures.Add( "A cosmetic may not ride a body bone" );

		// Free placement's numbers the Dresser's sliders show are its limits
		var hat = new PicassoCosmetic();
		hat.Forward = rules.FreeReachInches + 5f;
		hat.Scale = rules.FreeScaleMax + 1f;
		rules.BoundFree( hat );
		if ( hat.Forward != rules.FreeReachInches || hat.Scale != rules.FreeScaleMax ) failures.Add( $"Free placement's limits aren't the ones shown: forward {hat.Forward}, scale {hat.Scale}" );

		// Which version of an item a body wears: the human citizen is one model, its sex a skin (material group)
		var Human = "models/citizen_human/human.vmdl";
		if ( rules.IsFemaleBody( Human, "" ) || rules.IsFemaleBody( Human, "male_skin_light" ) || rules.IsFemaleBody( null, null ) ) failures.Add( "A man's body counted as a woman's" );
		if ( !rules.IsFemaleBody( Human, "female_skin_dark" ) || !rules.IsFemaleBody( Human, "Female_Body_02" ) ) failures.Add( "The human citizen in a woman's skin didn't count as a woman's body" );
		if ( !rules.IsFemaleBody( "models/citizen_human/citizen_human_female.vmdl", "" ) ) failures.Add( "The old female human model didn't count as a woman's body" );

		return failures;
	}

	static bool HasBoth( string[] bones )
	{
		var left = false;
		var right = false;
		foreach ( var bone in bones )
		{
			if ( bone.ToLowerInvariant() == "hand_l" ) left = true;
			if ( bone.ToLowerInvariant() == "hand_r" ) right = true;
		}
		return left && right;
	}
}
