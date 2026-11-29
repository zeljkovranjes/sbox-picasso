/// <summary>Engine-free checks of <see cref="PicassoModelsAssetConventions"/>: ranks per mountable engine, detection
/// by ident and by layout, skeleton families, scanning order and the table's own rules.</summary>
public static class PicassoModelsAssetConventionsTests
{
	public static List<string> Run()
	{
		var f = new List<string>();
		var source1 = PicassoModelsAssetConventions.Find( "source1" );
		var goldsrc = PicassoModelsAssetConventions.Find( "goldsrc" );
		var idtech3 = PicassoModelsAssetConventions.Find( "idtech3" );
		var quake = PicassoModelsAssetConventions.Find( "quake" );
		var doom = PicassoModelsAssetConventions.Find( "idtech1" );
		var spark = PicassoModelsAssetConventions.Find( "spark" );
		var serious = PicassoModelsAssetConventions.Find( "serious" );
		var renderware = PicassoModelsAssetConventions.Find( "renderware" );
		var unreal = PicassoModelsAssetConventions.Find( "unreal4" );
		var generic = PicassoModelsAssetConventions.GenericRow();

		// Source 1 (hl2, gmod, css).
		Check( f, Rank( source1, "mount://hl2/models/props_c17/chair02a.mdl.vmdl" ) == -1, "an HL2 prop is skipped" );
		Check( f, Rank( source1, "mount://hl2/models/humans/group01/male_07.mdl.vmdl" ) == 0, "an HL2 citizen is in a character folder" );
		Check( f, Rank( source1, "mount://css/models/player/ct_gign.mdl.vmdl" ) == 0, "a CS:S player" );
		Check( f, Rank( source1, "mount://gmod/models/player/alyx.mdl.vmdl" ) == 0, "a GMod player model" );
		Check( f, Rank( source1, "mount://hl2/models/crow.mdl.vmdl" ) >= 0, "the crow is never skipped" );
		Check( f, Rank( source1, "mount://hl2/models/crow.mdl.vmdl" ) == 1, "the crow is a named character" );
		Check( f, Rank( generic, "mount://hl2/models/crow.mdl.vmdl" ) == 2, "the crow is neutral under the generic rules" );
		Check( f, Rank( source1, "mount://hl2/models/weapons/w_pistol.mdl.vmdl" ) == -1, "a world weapon is skipped" );
		Check( f, Rank( source1, "mount://hl2/models/alyx.mdl.vmdl" ) == 1, "Alyx in models/ is a named character" );
		Check( f, Rank( source1, "mount://hl2/models/eli.mdl.vmdl" ) == 1, "Eli is a named character" );
		Check( f, Rank( source1, "mount://hl2/models/helicopter_bomb.mdl.vmdl" ) == 2, "a helicopter is not Eli" );
		Check( f, Rank( source1, "mount://hl2/models/gibs/crow_gibs.mdl.vmdl" ) == -1, "gibs are skipped" );
		Check( f, Rank( source1, "mount://gmod/models/weapons/c_arms_citizen.mdl.vmdl" ) == -1, "first-person arms are skipped" );
		Check( f, Rank( source1, "mount://gmod/models/player/w_custom.mdl.vmdl" ) == 0, "a character folder wins over a name skip" );
		Check( f, Rank( source1, "mount://gmod/models/zombie/fast.mdl.vmdl" ) == 0, "the zombie folder" );

		// GoldSrc (hl1, cstrike, ...): the mod folder stays in the path.
		Check( f, Rank( goldsrc, "mount://cstrike/models/player/gign/gign.mdl.vmdl" ) == 0, "a CS 1.6 player" );
		Check( f, Rank( goldsrc, "mount://cstrike/cstrike_hd/models/player/arctic/arctic.mdl.vmdl" ) == 0, "a CS 1.6 HD player" );
		Check( f, Rank( goldsrc, "mount://hl1/valve/models/player/helmet/Helmet.mdl.vmdl" ) == 0, "an HL1 player, any case" );
		Check( f, Rank( goldsrc, "mount://hl1/valve/models/scientist.mdl.vmdl" ) == 1, "an HL1 monster by name" );
		Check( f, Rank( goldsrc, "mount://hl1/valve/models/p_crowbar.mdl.vmdl" ) == -1, "a held weapon is skipped" );
		Check( f, Rank( goldsrc, "mount://hl1/valve/models/w_argrenade.mdl.vmdl" ) == -1, "a world weapon is skipped" );

		// id Tech 3 (quake3, rtcw, wolfet).
		Check( f, Rank( idtech3, "mount://quake3/models/players/sarge/upper.md3.vmdl" ) == 0, "a Quake 3 player" );
		Check( f, Rank( idtech3, "mount://quake3/models/weapons2/machinegun/machinegun.md3.vmdl" ) == -1, "a Quake 3 weapon" );
		Check( f, Rank( idtech3, "mount://quake3/models/mapobjects/teleporter/teleporter.md3.vmdl" ) == -1, "a Quake 3 map object" );

		// Quake: everything sits in progs/.
		Check( f, Rank( quake, "mount://quake/progs/player.mdl.vmdl" ) == 1, "the Quake player" );
		Check( f, Rank( quake, "mount://quake/progs/ogre.mdl.vmdl" ) == 1, "a Quake monster" );
		Check( f, Rank( quake, "mount://quake/progs/h_ogre.mdl.vmdl" ) == -1, "a thrown head" );
		Check( f, Rank( quake, "mount://quake/progs/v_axe.mdl.vmdl" ) == -1, "a view weapon" );
		Check( f, Rank( quake, "mount://quake/progs/gib1.mdl.vmdl" ) == -1, "a gib" );

		// Doom has no 3D bodies.
		Check( f, Rank( doom, "mount://doom/sprites/troo.vmdl" ) == -1, "a Doom sprite" );

		// Spark (ns2).
		Check( f, Rank( spark, "mount://ns2/models/alien/skulk/skulk.model.vmdl" ) == 1, "a skulk" );
		Check( f, Rank( spark, "mount://ns2/models/marine/male/male.model.vmdl" ) == 1, "a marine" );
		Check( f, Rank( spark, "mount://ns2/models/alien/fade/fade_view.model.vmdl" ) == -1, "a view model" );
		Check( f, Rank( spark, "mount://ns2/models/misc/door/door.model.vmdl" ) == -1, "a door" );

		// Serious Engine 3 (ss_hd_tfe, ss_hd_tse).
		Check( f, Rank( serious, "mount://ss_hd_tse/content/serioussamhd/models/enemies/gnaar/gnaar.mdl.vmdl" ) == 0, "a Serious Sam enemy" );
		Check( f, Rank( serious, "mount://ss_hd_tse/content/serioussamhd/models/weapons/colt/colt.mdl.vmdl" ) == -1, "a Serious Sam weapon" );

		// RenderWare (gtasa, local mount).
		Check( f, Rank( renderware, "mount://gtasa/models/peds/male01.vmdl" ) == 0, "a San Andreas ped" );

		// Unreal and the generic rules.
		Check( f, Rank( unreal, "/Game/Characters/Mannequin/Meshes/SK_Mannequin" ) == 0, "the Unreal Mannequin" );
		Check( f, Rank( unreal, "/Game/Props/SM_Chair" ) == -1, "an Unreal prop" );
		Check( f, Rank( unreal, "/Game/Blueprints/SKM_Hero_Custom" ) == 1, "an Unreal skeletal mesh by prefix" );
		Check( f, Rank( unreal, "/Game/Blueprints/SM_Rock" ) == -1, "an Unreal static mesh by prefix" );
		Check( f, Rank( generic, "C:\\Games\\X\\Models\\NPCs\\Guard.mdl" ) == 0, "backslashes and /npcs/" );
		Check( f, Rank( generic, "mount://x/models/npc_guard.mdl.vmdl" ) == 0, "/npc as a file-name start" );
		Check( f, Rank( generic, "mount://x/models/mantle/rock.mdl.vmdl" ) != 0, "/mantle/ is not a character folder" );
		Check( f, Rank( generic, "mount://x/models/misc/woman_01.mdl.vmdl" ) == 1, "man inside woman is a name hint" );
		Check( f, Rank( generic, "mount://x/models/crow_w_thing.mdl.vmdl" ) != -1, "w_ is only a file-name prefix" );
		Check( f, Rank( generic, "mount://x/models/misc/w_thing.mdl.vmdl" ) == -1, "w_ as a prefix is skipped" );
		Check( f, Rank( null, "mount://x/models/misc/thing.mdl.vmdl" ) == 2, "no row means the generic rules" );
		Check( f, Rank( generic, "" ) == 2, "an empty path is neutral" );

		// Detect: by ident, by layout, else generic.
		Check( f, Detect( "hl2", null ) == "source1", "hl2 is Source 1" );
		Check( f, Detect( "GMOD", null ) == "source1", "an ident in any case" );
		Check( f, Detect( "cstrike", null ) == "goldsrc", "cstrike is GoldSrc" );
		Check( f, Detect( "wolfet", null ) == "idtech3", "wolfet is id Tech 3" );
		Check( f, Detect( "quake", null ) == "quake", "quake is Quake" );
		Check( f, Detect( "doom", null ) == "idtech1", "doom is id Tech 1" );
		Check( f, Detect( "ns2", null ) == "spark", "ns2 is Spark" );
		Check( f, Detect( "ss_hd_tfe", null ) == "serious", "ss_hd_tfe is Serious Engine" );
		Check( f, Detect( "gtasa", null ) == "renderware", "gtasa is RenderWare" );
		Check( f, Detect( "zzz", Paths( "mount://zzz/valve/models/player/x/x.mdl.vmdl", "mount://zzz/valve/models/scientist.mdl.vmdl" ) ) == "goldsrc", "GoldSrc by layout" );
		Check( f, Detect( "zzz", Paths( "mount://zzz/models/props_c17/chair02a.mdl.vmdl", "mount://zzz/models/humans/group01/male_07.mdl.vmdl" ) ) == "source1", "Source 1 by layout" );
		Check( f, Detect( "zzz", Paths( "/Game/Characters/Mannequin/Meshes/SK_Mannequin.uasset", "/Game/Props/SM_Chair.uasset" ) ) == "unreal4", "Unreal by layout" );
		Check( f, Detect( "zzz", Paths( "mount://zzz/models/alien/skulk/skulk.model.vmdl", "mount://zzz/models/misc/door/door.model.vmdl" ) ) == "spark", "Spark by layout" );
		Check( f, Detect( "zzz", Paths( "mount://zzz/stuff/thing.vmdl", "mount://zzz/other/box.vmdl" ) ) == "generic", "nothing known is generic" );
		Check( f, Detect( "", null ) == "generic", "no ident and no samples" );
		Check( f, PicassoModelsAssetConventions.Find( "nope" ).Engine == "generic", "an unknown id finds the generic row" );
		Check( f, PicassoModelsAssetConventions.Find( "UNREAL4" ).Engine == "unreal4", "an id in any case" );

		// Skeleton families.
		Check( f, Family( "ValveBiped.Bip01_Pelvis,ValveBiped.Bip01_Spine,ValveBiped.Bip01_L_Thigh" ) == "valvebiped", "ValveBiped" );
		Check( f, Family( "Bip01,Bip01 Pelvis,Bip01 Spine,Bip01 L Thigh" ) == "bip01", "3ds Max Biped" );
		Check( f, Family( "Root, Pelvis, Spine, Spine1, L Thigh, R UpperArm, L Calf" ) == "bip01", "San Andreas ped bones" );
		Check( f, Family( "mixamorig:Hips,mixamorig:Spine,mixamorig:LeftUpLeg" ) == "mixamo", "Mixamo" );
		Check( f, Family( "root,pelvis,spine_01,spine_02,clavicle_l,upperarm_l,thigh_l,calf_l" ) == "unreal", "the Unreal Mannequin" );
		Check( f, Family( "Hips,Spine,Chest,LeftUpperLeg,LeftLowerLeg,LeftUpperArm" ) == "unity", "Unity Humanoid" );
		Check( f, Family( "pelvis,spine_0,spine_1,clavicle_L,arm_upper_L,arm_lower_L,leg_upper_L" ) == "citizen", "the s&box citizen" );
		Check( f, Family( "tag_torso,tag_head,tag_weapon" ) == "", "id Tech 3 tags are not a rig" );
		Check( f, PicassoModelsAssetConventions.SkeletonFamily( new List<string>() ) == "", "no bones" );
		Check( f, PicassoModelsAssetConventions.SkeletonFamily( null ) == "", "null bones" );

		// Scanning order: characters before neutrals.
		var order = new List<string> {
			"mount://hl2/models/props_junk/watermelon01.mdl.vmdl", "mount://hl2/models/manhack.mdl.vmdl",
			"mount://hl2/models/roller.mdl.vmdl", "mount://hl2/models/humans/group01/female_01.mdl.vmdl",
			"mount://hl2/models/gman.mdl.vmdl", "mount://hl2/models/sentry.mdl.vmdl", "mount://hl2/models/player/kleiner.mdl.vmdl",
		};
		var kept = new List<string>();
		foreach ( var path in order )
			if ( Rank( source1, path ) >= 0 ) kept.Add( path );
		kept.Sort( ( a, b ) => Rank( source1, a ).CompareTo( Rank( source1, b ) ) );
		var seenNeutral = false;
		var characterAfterNeutral = false;
		foreach ( var path in kept )
		{
			var rank = Rank( source1, path );
			if ( rank == 2 ) seenNeutral = true;
			else if ( seenNeutral ) characterAfterNeutral = true;
		}
		Check( f, kept.Count == 6, "only the prop is pruned" );
		Check( f, !characterAfterNeutral, "characters come before neutrals" );
		Check( f, kept.Count > 0 && Rank( source1, kept[0] ) == 0, "a character folder comes first" );

		// The table: unique lowercase ids, lowercase entries, every row titled, generic rows without folder rules.
		var ids = new HashSet<string>();
		foreach ( var row in PicassoModelsAssetConventions.Engines() )
		{
			Check( f, row.Engine != "" && row.Engine == row.Engine.ToLowerInvariant(), "a lowercase id: " + row.Engine );
			Check( f, ids.Add( row.Engine ), "a unique id: " + row.Engine );
			Check( f, row.Title != "", "a title: " + row.Engine );
			Check( f, Lowercase( row.Mounts ) && Lowercase( row.Layout ) && Lowercase( row.Extensions ) && Lowercase( row.Characters )
				&& Lowercase( row.Skip ) && Lowercase( row.CharacterNames ) && Lowercase( row.SkipNames ) && Lowercase( row.SkeletonHints ),
				"lowercase entries: " + row.Engine );
			if ( row.Generic )
				Check( f, row.Mounts.Length == 0 && row.Layout.Length == 0 && row.Characters.Length == 0 && row.Skip.Length == 0
					&& row.CharacterNames.Length == 0 && row.SkipNames.Length == 0, "a generic row has no folder rules: " + row.Engine );
		}
		Check( f, !ids.Contains( "generic" ), "the generic row is not an engine" );
		return f;
	}

	static int Rank( PicassoModelsEngineConventions row, string path ) => PicassoModelsAssetConventions.Rank( PicassoModelsAssetConventions.GenericRow(), row, path );

	static string Detect( string ident, List<string> samples ) => PicassoModelsAssetConventions.Detect( ident, samples ).Engine;

	static List<string> Paths( string a, string b ) => new List<string> { a, b };

	/// <summary>The family of a comma-separated bone list.</summary>
	static string Family( string names ) => PicassoModelsAssetConventions.SkeletonFamily( new List<string>( names.Split( ',' ) ) );

	static bool Lowercase( string[] list )
	{
		if ( list is null ) return false;
		foreach ( var item in list )
			if ( item is null || item != item.ToLowerInvariant() ) return false;
		return true;
	}

	static void Check( List<string> failures, bool ok, string what )
	{
		if ( !ok ) failures.Add( "PicassoModelsAssetConventions: " + what );
	}
}
