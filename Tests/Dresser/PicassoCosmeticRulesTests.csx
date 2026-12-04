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

		// Underwear and what covers it: by category, else by name (Workshop items leave the category unset)
		var hips = PicassoCosmeticRules.Hips;
		var chest = PicassoCosmeticRules.Chest;
		if ( rules.UnderwearOf( "Underwear", "models/citizen_clothes/underwear/boxers/white_boxers.clothing" ) != hips ) failures.Add( "Boxers weren't underwear for the hips" );
		if ( rules.UnderwearOf( "Bra", "bra_white" ) != chest ) failures.Add( "A bra wasn't underwear for the chest" );
		if ( rules.UnderwearOf( "None", "Y Front Pants White" ) != hips || rules.UnderwearOf( "", "models/citizen_clothes/underwear/y_front_pants/y_front_pants_white.clothing" ) != hips ) failures.Add( "Y front pants with no category weren't underwear" );
		if ( rules.UnderwearOf( "", "Lace Bralette" ) != chest || rules.UnderwearOf( "", "heart_pattern_boxers" ) != hips ) failures.Add( "Named underwear with no category wasn't found" );
		if ( rules.UnderwearOf( "", "Zebra Jacket" ) != 0 || rules.UnderwearOf( "", "Bracelet" ) != 0 || rules.UnderwearOf( "", "Boxing Gloves" ) != 0 || rules.UnderwearOf( "", "Frontier Hat" ) != 0 ) failures.Add( "A name only like underwear counted as underwear" );
		if ( rules.UnderwearOf( "Trousers", "boxer shorts style trousers" ) != 0 ) failures.Add( "Trousers named like underwear counted as underwear" );
		var jeansSlots = (1 << 11) | (1 << 12) | (1 << 13) | (1 << 14) | (1 << 15) | (1 << 16) | (1 << 17);
		if ( (rules.CoverOf( "Jeans", jeansSlots, "jeans" ) & hips) == 0 ) failures.Add( "Jeans didn't cover the hips" );
		if ( (rules.CoverOf( "None", 0, "OG Pants [Red]" ) & hips) == 0 || (rules.CoverOf( "", 0, "Cargo Shorts" ) & hips) == 0 ) failures.Add( "Trousers with no category didn't cover the hips" );
		if ( rules.CoverOf( "Skirt", 0, "" ) != hips || rules.CoverOf( "Dress", 0, "" ) != (hips | chest) || rules.CoverOf( "TShirt", 0, "" ) != chest ) failures.Add( "Skirt, dress or shirt covered the wrong parts" );
		if ( rules.CoverOf( "Underwear", jeansSlots, "boxers" ) != 0 || rules.CoverOf( "", 0, "Y Front Pants" ) != 0 ) failures.Add( "Underwear counted as covering" );
		if ( rules.CoverOf( "Hat", 0, "Pants Hat" ) != 0 || rules.CoverOf( "Shoes", 1 << 18, "" ) != 0 ) failures.Add( "A hat or shoes covered the hips" );

		// What covers the mouth (the face's mouth shapes are held still under it): HeadBottom, else by name
		var mouth = PicassoCosmeticRules.Mouth;
		var headTop = 1 << 1;
		var headBottom = 1 << 2;
		if ( rules.MouthOf( headTop | headBottom, "balaclava" ) != mouth || rules.MouthOf( headBottom, "gasmask" ) != mouth ) failures.Add( "A balaclava or gas mask (HeadBottom) didn't cover the mouth" );
		if ( rules.MouthOf( 0, "Bandana Mask" ) != mouth || rules.MouthOf( 0, "models/citizen_clothes/hat/balaclava/balaclava.clothing" ) != mouth || rules.MouthOf( 0, "Skull Facemask" ) != mouth ) failures.Add( "A mask with no slots set didn't cover the mouth" );
		if ( rules.MouthOf( headTop, "Racer Helmet" ) != 0 || rules.MouthOf( 0, "Baseball Cap" ) != 0 || rules.MouthOf( 1 << 30, "Nerdy Glasses" ) != 0 ) failures.Add( "A hat, helmet or glasses covered the mouth" );
		if ( rules.MouthOf( 0, "Sleep Mask" ) != 0 || rules.MouthOf( 0, "Masquerade Mask" ) != 0 || rules.MouthOf( 0, "Masked Hero Cape" ) != 0 ) failures.Add( "An eye mask or a name only like a mask covered the mouth" );
		if ( rules.MouthOf( headTop, "Halloween Mask" ) != 0 ) failures.Add( "Slots that leave the mouth free were overruled by the name" );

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
