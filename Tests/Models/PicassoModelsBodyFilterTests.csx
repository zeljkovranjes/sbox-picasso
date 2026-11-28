/// <summary>
/// Engine-free checks of <see cref="PicassoModelsBodyFilter"/>: tags (plurals, any case), words in the title, ident and
/// summary, view-model prefixes, metadata, and real sbox.game packages (tags, titles, summaries and metadata as fetched
/// on 2026-11-28), the regressions first: the hands, arms and view models that showed as bodies.
/// </summary>
public static class PicassoModelsBodyFilterTests
{
	public static List<string> Run()
	{
		var f = new List<string>();
		Check( f, PicassoModelsBodyFilter.TagReason( new string[] { "Human", "PROPS" } ) != "", "a props tag" );
		Check( f, PicassoModelsBodyFilter.TagReason( new string[] { "chairs" } ) == "", "chairs is not in the list" );
		Check( f, PicassoModelsBodyFilter.TagReason( new string[] { "Vehicles" } ) != "", "a plural of vehicle" );
		Check( f, PicassoModelsBodyFilter.TagReason( new string[] { "hand" } ) != "", "the selector's own tags" );
		Check( f, PicassoModelsBodyFilter.TagReason( new string[] { "human", "animal" } ) == "", "body tags pass" );
		Check( f, PicassoModelsBodyFilter.TagReason( null ) == "", "no tags pass" );
		Check( f, Text( "Old House Prop" ) != "", "prop in a title" );
		Check( f, Text( "Map: de_dust" ) != "", "map in a title" );
		Check( f, Text( "Propeller Guy" ) == "", "prop inside a word passes" );
		Check( f, Text( "Mapache the raccoon" ) == "", "map inside a word passes" );
		Check( f, Text( "HANDS of fate" ) != "", "a word in any case" );
		Check( f, Text( "First Person Arms" ) != "", "first person as two words" );
		Check( f, Text( "Headcrab" ) == "", "head inside a word passes" );
		Check( f, Text( "Legend of Zelda Link" ) == "", "leg inside a word passes" );
		Check( f, PicassoModelsBodyFilter.TextReason( "Gunner", "org.v_gunner", "" ) != "", "an ident starting v_" );
		Check( f, PicassoModelsBodyFilter.TextReason( "Gunner", "org.gunner", "Comes with c_arms" ) != "", "c_arms in a summary" );
		Check( f, PicassoModelsBodyFilter.TextReason( "Soldier", "org.soldier_leg_left", "" ) != "", "a word in the ident" );
		Check( f, PicassoModelsBodyFilter.IdentName( "fish.yeti_hand" ) == "yeti_hand", "the ident's name part" );
		Check( f, PicassoModelsBodyFilter.MetadataReason( 0, 70f, false ) != "", "no skeleton" );
		Check( f, PicassoModelsBodyFilter.MetadataReason( 10, 70f, false ) != "", "ten bones" );
		Check( f, PicassoModelsBodyFilter.MetadataReason( 60, 20f, false ) != "", "small and not a creature" );
		Check( f, PicassoModelsBodyFilter.MetadataReason( 60, 20f, true ) == "", "a small bird passes" );
		Check( f, PicassoModelsBodyFilter.MetadataReason( 60, 5000f, true ) != "", "absurdly large" );
		Check( f, PicassoModelsBodyFilter.MetadataReason( 70, 72f, false ) == "", "a citizen-sized human" );
		Check( f, PicassoModelsBodyFilter.SkeletonReason( 0f, 506f, -506f, 36f ) != "", "the strider's mesh hangs below its bones" );
		Check( f, PicassoModelsBodyFilter.SkeletonReason( 34f, 67f, 0f, 24f ) != "", "a zombie torso's mesh under its spine" );
		Check( f, PicassoModelsBodyFilter.SkeletonReason( 4f, 84f, -21f, 150f ) == "", "the synth's mesh holds its bones" );
		Check( f, PicassoModelsBodyFilter.SkeletonReason( 0f, 0f, 0f, 72f ) == "", "a flat skeleton isn't judged" );
		Check( f, !PicassoModelsBodyFilter.MetadataKnown( -1, -1f ), "no metadata is unknown, never a pass" );
		Check( f, !PicassoModelsBodyFilter.MetadataKnown( 50, 0f ), "no bounds is unknown" );
		Check( f, PicassoModelsBodyFilter.MetadataKnown( 0, 40f ), "no bones with bounds is known (and fails)" );
		Check( f, PicassoModelsBodyFilter.SaysCreature( null, "Chicken", "rust.chicken" ), "a chicken says creature" );
		Check( f, !PicassoModelsBodyFilter.SaysCreature( new string[] { "gore" }, "Yeti Hand", "fish.yeti_hand" ), "a yeti hand doesn't" );

		// The owner's false positive and its kind, then props from the default list, then bodies that must pass
		Check( f, Quick( "gore", "Yeti Hand", "fish.yeti_hand", "", 0, 25.2f ) != "", "fish.yeti_hand" );
		Check( f, Quick( "hand,vr", "VR Terry Hand - Left", "shadb.hand_toon_left", "", 16, 10.6f ) != "", "shadb.hand_toon_left" );
		Check( f, Quick( "", "VR Hand Right", "krotter.vr_hand_right", "", 20, 7.8f ) != "", "krotter.vr_hand_right" );
		Check( f, Quick( "", "Left Hand", "salv.graveldos", "", 0, 50f ) != "", "salv.graveldos" );
		Check( f, Quick( "hand", "Handart - Pistol", "mbrawls.handclan_hand", "the Pistol Handart from Hand Clans", 19, 64.4f ) != "", "mbrawls.handclan_hand" );
		Check( f, Quick( "ak47,rust,viewmodel,weapon", "AK47 ViewModel", "rust.v_ak47", "", 48, 100.7f ) != "", "rust.v_ak47" );
		Check( f, Quick( "", "ViewModel Pistol", "rust.v_rust_pistol", "", 49, 100.7f ) != "", "rust.v_rust_pistol (no tags, 49 bones)" );
		Check( f, Quick( "", "viewmodel_usa_marine_arms_lod0", "yupigames.viewmodel_usa_marine_arms_lod0", "", 0, 68.9f ) != "", "yupigames marine arms" );
		Check( f, Quick( "", "Skeleton Hands Hoodie Black", "sugmaclothing.skeletonhandshoodieblack", "", 14, 44f ) != "", "a hoodie" );
		Check( f, Quick( "fnaf,swivelhands,hands,character", "Gumball Swivelhands", "jodiscontent.gumball_swivelhands", "", 7, 87.2f ) != "", "jodiscontent.gumball_swivelhands" );
		Check( f, Quick( "chair,seat,wood,wooden", "Weird Chair", "saandy.weird_chair", "", 0, 85.1f ) != "", "saandy.weird_chair" );
		Check( f, Quick( "", "Bird Cage 01A", "twothieves.birdcage01a", "", 0, 41.6f ) != "", "twothieves.birdcage01a" );
		Check( f, Quick( "battlefront,box,container,crates,starwars", "Small Star Wars Crate", "bdne.smallcrate", "", 0, 44f ) != "", "bdne.smallcrate" );
		Check( f, Quick( "wheel,tire,rubber", "Wheel", "garry.wheel", "", 0, 42.4f ) != "", "garry.wheel" );
		Check( f, Quick( "bird,dead,pigeon", "Dead Pigeon", "gunsightsoftware.model-deadpigeon", "", 0, 15.97f ) != "", "a dead pigeon" );
		Check( f, Quick( "fish,ragdoll", "Yellow Perch", "fish.perch", "", 4, 11.8f ) != "", "fish.perch" );
		Check( f, Quick( "outdoor,garden,fire,stone", "Stone Fire Pit", "polyhaven.stone_fire_pit", "", 0, 40f ) != "", "a fire pit" );
		Check( f, Quick( "house,building", "Old House", "x.old_house", "", 0, 600f ) != "", "a house by its tag" );
		Check( f, Quick( "game,net,sports,volleyball", "Volleyball Net", "mohlinventures.volleyball_net", "", 0, 1641.3f ) != "", "a volleyball net" );
		Check( f, Quick( "playermodel,animated,npc", "Hazmatsuit", "sboxmp.hazmatsuit", "", 133, 78.3f ) == "", "sboxmp.hazmatsuit passes" );
		Check( f, Quick( "anime,cute,human,playermodel,sexy,woman", "Luise", "fajito64.luise", "", 154, 66f ) == "", "fajito64.luise passes" );
		Check( f, Quick( "", "Wolf", "rust.wolf", "", 37, 75.6f ) == "", "rust.wolf passes" );
		Check( f, Quick( "", "Chicken", "rust.chicken", "", 69, 26.4f ) == "", "rust.chicken passes (says creature)" );
		Check( f, Quick( "", "Cat", "oki.test", "", 35, 115.3f ) == "", "oki.test passes" );
		Check( f, Quick( "smt,sati", "Sati", "bantu.satimodel", "Sati from Shin Megami Tensei", 105, 170.3f ) == "", "bantu.satimodel passes" );
		Check( f, Quick( "bonemerge,css,gign,gmod,playermodel,pm,soldier,swat", "CS:S GIGN", "playermodelports.cssgign", "", 70, 72f ) == "", "playermodelports.cssgign passes" );
		return f;
	}

	static string Text( string title ) => PicassoModelsBodyFilter.TextReason( title, "", "" );

	static string Quick( string tags, string title, string ident, string summary, int bones, float largest )
	{
		var list = tags == "" ? new string[0] : tags.Split( ',' );
		var why = PicassoModelsBodyFilter.TagReason( list );
		if ( why == "" ) why = PicassoModelsBodyFilter.TextReason( title, ident, summary );
		if ( why == "" ) why = PicassoModelsBodyFilter.MetadataReason( bones, largest, PicassoModelsBodyFilter.SaysCreature( list, title, ident ) );
		return why;
	}

	static void Check( List<string> failures, bool ok, string what )
	{
		if ( !ok ) failures.Add( "PicassoModelsBodyFilter: " + what );
	}
}
