/// <summary>
/// How each game engine conventionally stores character assets, used to order and prune a mount's model paths before
/// the skeleton classifier (which stays the deciding check) looks at the bones. <see cref="Engines"/> is the table (one
/// <see cref="PicassoModelsEngineConventions"/> per engine, built per call), <see cref="GenericRow"/> the Player Model
/// Selector's generic rules (applied with every row), <see cref="Detect"/> picks a mount's row, <see cref="Rank"/>
/// orders its paths and <see cref="SkeletonFamily"/> names the rig a bone list reads as. Rows marked Generic have no
/// documented folder or naming convention. Sources per row are in the feature's CLAUDE.md. Engine-free.
/// </summary>
public static class PicassoModelsAssetConventions
{
	/// <summary>Rank of a path in a character folder.</summary>
	public const int CharacterFolder = 0;
	/// <summary>Rank of a path whose file name only hints a character.</summary>
	public const int CharacterName = 1;
	/// <summary>Rank of a path nothing is known about.</summary>
	public const int Unknown = 2;
	/// <summary>Rank of a path that is never scanned.</summary>
	public const int Skipped = -1;
	/// <summary>Most sample paths <see cref="Detect"/> looks at (spread over the list).</summary>
	public const int MostSamples = 256;

	// The generic rules, kept once for Rank (read only; GenericRow hands out copies).
	static readonly string[] GenericCharacterFolders = GenericCharacters();
	static readonly string[] GenericSkipFolders = GenericSkip();
	static readonly string[] GenericCharacterNameList = GenericCharacterNames();
	static readonly string[] GenericSkipNameList = GenericSkipNames();

	/// <summary>Character folders of the Player Model Selector (any engine).</summary>
	static string[] GenericCharacters() => new string[] {
		"/player/", "/players/", "/humans/", "/characters/", "/character/", "/npc", "/heroes", "/hero/", "/agents/",
		"/survivors/", "/infected/", "/combine", "/police", "/zombie", "/actors/", "/actor/", "/ped", "/people/", "/chars/",
		"/pawns/", "/bodies/", "/skins/", "/animals/", "/animal/", "/creatures/", "/creature/", "/birds/", "/monsters/",
		"/monster/", "/fauna/",
	};

	/// <summary>File-name words of the Player Model Selector hinting a character (any engine).</summary>
	static string[] GenericCharacterNames() => new string[] {
		"ped", "player", "npc", "char", "human", "man", "woman", "male", "female", "body", "hero", "soldier", "citizen",
	};

	/// <summary>Folders of the Player Model Selector that hold no bodies (any engine).</summary>
	static string[] GenericSkip() => new string[] {
		"/props", "/prop_", "/weapons/", "/weapon/", "/items/", "/effects/", "/gibs/", "/vehicles/", "/maps/", "/skybox",
		"/editor/", "/dev/", "/hud", "/shells/", "/debris/", "/foliage/", "/environment/", "/architecture/", "/buildings/",
		"/furniture/",
	};

	/// <summary>File-name prefixes and words of the Player Model Selector that are not bodies (any engine).</summary>
	static string[] GenericSkipNames() => new string[] {
		"gesture", "posture", "_gib", "ragdoll_", "v_", "w_", "c_", "_arms", "hands", "arms_", "_lod", "_dx7", "_dx8",
	};

	static string[] None() => new string[0];

	/// <summary>The generic rules (Engine "generic"): they apply with every row.</summary>
	public static PicassoModelsEngineConventions GenericRow()
	{
		return new PicassoModelsEngineConventions
		{
			Engine = "generic", Title = "Generic", Generic = true,
			Characters = GenericCharacters(), Skip = GenericSkip(),
			CharacterNames = GenericCharacterNames(), SkipNames = GenericSkipNames(),
			SkeletonHints = new string[] { "mixamorig:", "bip01", "bip001", "pelvis", "hips", "spine" }
		};
	}

	static PicassoModelsEngineConventions Row( string engine, string title, string[] mounts, string[] layout,
		string[] extensions, string[] characters, string[] skip, string[] characterNames, string[] skipNames,
		string[] skeletonHints )
	{
		return new PicassoModelsEngineConventions
		{
			Engine = engine, Title = title, Mounts = mounts, Layout = layout, Extensions = extensions,
			Characters = characters, Skip = skip, CharacterNames = characterNames, SkipNames = skipNames,
			SkeletonHints = skeletonHints, Generic = false
		};
	}

	/// <summary>An engine with no documented folder or naming convention: the generic rules only, plus the file
	/// types and rig names that are documented, if any.</summary>
	static PicassoModelsEngineConventions Undocumented( string engine, string title, string[] extensions, string[] skeletonHints )
	{
		return new PicassoModelsEngineConventions
		{
			Engine = engine, Title = title, Extensions = extensions, SkeletonHints = skeletonHints, Generic = true
		};
	}

	/// <summary>The whole table, one row per engine; the engines s&amp;box mounts now come first. Built per call.</summary>
	public static List<PicassoModelsEngineConventions> Engines()
	{
		var rows = new List<PicassoModelsEngineConventions>();
		var valveBiped = new string[] { "valvebiped.bip01_", "valvebiped." };
		var biped = new string[] { "bip01" };
		var citizen = new string[] { "pelvis", "spine_0", "clavicle_l", "arm_upper_l", "leg_upper_l", "ankle_l" };
		var mannequin = new string[] { "root", "pelvis", "spine_01", "clavicle_l", "upperarm_l", "lowerarm_l", "thigh_l", "calf_l", "ik_foot_root" };
		var humanoid = new string[] { "hips", "spine", "chest", "leftupperleg", "leftlowerleg", "leftupperarm", "leftlowerarm" };
		var gltf = new string[] { ".gltf", ".glb" };

		// Mountable in s&box now (installed mount packages, plus the local San Andreas mount project).
		// Source 1 mount: "mount://hl2/models/humans/group01/male_07.mdl.vmdl"; HL2's named NPCs sit in models/ itself.
		rows.Add( Row( "source1", "Source 1", new string[] { "hl2", "gmod", "css" },
			new string[] { "/models/props_", "/models/humans/group0", "/models/weapons/c_", "/models/weapons/v_", "/models/weapons/w_" },
			new string[] { ".mdl" },
			new string[] { "/models/player/", "/models/humans/", "/models/characters/", "/models/zombie/" },
			new string[] { "/models/props_", "/models/weapons/", "/models/items/", "/models/gibs/", "/models/effects/", "/models/vehicles/", "/models/shells/", "/models/editor/" },
			// "eli." rather than "eli": the bare word is inside "helicopter".
			new string[] { "alyx", "kleiner", "barney", "gman", "monk", "eli.", "mossman", "breen", "odessa", "vortigaunt",
				"crow", "pigeon", "seagull", "dog", "antlion", "headcrab", "stalker", "hunter", "zombie", "combine_s",
				"police", "scientist", "gordon", "magnusson", "male_0", "female_0" },
			new string[] { "w_", "v_", "c_arms", "gibs", "_shared", "_gestures", "_postures", "_animations", "_anims" },
			valveBiped ) );
		// GoldSrc mount keeps the mod folder: "mount://cstrike/cstrike_hd/models/player/arctic/arctic.mdl.vmdl".
		rows.Add( Row( "goldsrc", "GoldSrc", new string[] { "bshift", "cof", "cstrike", "czero", "dmc", "dod", "hl1", "opfor", "ricochet", "svencoop", "tfc" },
			new string[] { "/valve/models/", "/valve_hd/models/", "/cstrike/models/", "/cstrike_hd/models/", "/czero/models/",
				"/gearbox/models/", "/gearbox_hd/models/", "/bshift/models/", "/bshift_hd/models/", "/dmc/models/", "/dod/models/",
				"/ricochet/models/", "/tfc/models/", "/svencoop/models/", "/cryoffear/models/" },
			new string[] { ".mdl" },
			new string[] { "/models/player/" },
			new string[] { "/sprites/", "/gfx/" },
			new string[] { "player", "scientist", "barney", "gman", "hgrunt", "islave", "agrunt", "hassassin", "houndeye",
				"bullsquid", "headcrab", "garg", "controller", "big_mom", "nihilanth", "tentacle", "zombie", "leech", "icky", "hostage" },
			new string[] { "w_", "v_", "p_", "gib", "shell", "holo" },
			biped ) );
		// id Tech 3 player: models/players/<name>/{head,upper,lower}.md3 joined by tag_ markers (RTCW: body.mds).
		rows.Add( Row( "idtech3", "id Tech 3", new string[] { "quake3", "rtcw", "wolfet" },
			new string[] { "/models/players/", "/models/mapobjects/", "/models/weapons2/" },
			new string[] { ".md3", ".mdc", ".mds", ".mdm" },
			new string[] { "/models/players/", "/animations/human/" },
			new string[] { "/models/weapons2/", "/models/weaphits/", "/models/powerups/", "/models/mapobjects/", "/models/flags/", "/models/ammo/" },
			None(),
			new string[] { "_hand", "_flash", "_barrel" },
			new string[] { "tag_torso", "tag_head", "tag_weapon" } ) );
		// Quake: every model is in progs/ (monsters by name, h_ heads and gibs, v_ view and g_ pickup weapons).
		rows.Add( Row( "quake", "Quake (id Tech 2)", new string[] { "quake" },
			new string[] { "/progs/" },
			new string[] { ".mdl", ".md5mesh" },
			None(),
			new string[] { "/gfx/" },
			new string[] { "player", "soldier", "dog", "ogre", "knight", "demon", "shambler", "zombie", "wizard", "enforcer",
				"fish", "shalrath", "tarbaby", "boss", "oldone" },
			new string[] { "h_", "v_", "g_", "b_", "s_", "m_", "gib", "_key", "lavaball", "missile", "grenade", "spike", "bolt",
				"flame", "laser", "eyes", "armor", "backpack", "quaddama", "invisibl", "invulner", "suit", "teleport" },
			None() ) );
		// Doom: monsters and players are 2D sprites; there are no 3D bodies.
		rows.Add( Row( "idtech1", "id Tech 1 (Doom)", new string[] { "doom" },
			new string[] { "/sprites/", "/things/", "/flats/" },
			new string[] { ".wad", ".sprite" },
			None(),
			new string[] { "/sprites/", "/flats/", "/textures/", "/skies/", "/maps/", "/sounds/" },
			None(), None(), None() ) );
		// Spark (NS2): models/<team>/<lifeform>/<lifeform>.model, first-person arms as <name>_view.model.
		rows.Add( Row( "spark", "Spark (Natural Selection 2)", new string[] { "ns2" },
			new string[] { "/models/marine/", "/models/alien/" },
			new string[] { ".model" },
			None(),
			new string[] { "/models/props/", "/models/misc/" },
			new string[] { "male", "female", "exosuit", "skulk", "gorge", "lerk", "fade", "onos", "prowler", "babbler" },
			new string[] { "_view", "_shadow", "_egg", "_ball" },
			None() ) );
		// Serious Engine: Models/Enemies/<name>/, Models/Player/<name>/ (Serious Engine 1 source; HD keeps the layout).
		rows.Add( Row( "serious", "Serious Engine (Croteam)", new string[] { "ss_hd_tfe", "ss_hd_tse" },
			new string[] { "/content/serioussamhd", "/models/enemies/" },
			new string[] { ".mdl" },
			new string[] { "/models/enemies/", "/models/player/" },
			new string[] { "/models/weapons/", "/models/items/", "/models/effects/" },
			None(), None(), None() ) );
		// RenderWare (GTA III, VC, SA): the local mount lists peds as "mount://gtasa/models/peds/<model>".
		rows.Add( Row( "renderware", "RenderWare (GTA III, Vice City, San Andreas)", new string[] { "gtasa" },
			new string[] { "/models/peds/", "/models/gta3.img", "/data/maps/" },
			new string[] { ".dff", ".txd", ".ifp" },
			new string[] { "/models/peds/" },
			None(), None(), None(),
			new string[] { "pelvis", "spine1", "l thigh", "r upperarm", "l calf", "r forearm" } ) );

		// Not mountable in s&box now, with documented conventions.
		rows.Add( Row( "source2", "Source 2", None(),
			new string[] { "/agents/models/", "/characters/models/", "/models/heroes/", "/models/creeps/" },
			new string[] { ".vmdl_c", ".vpk" },
			new string[] { "/agents/models/", "/characters/models/", "/models/characters/", "/models/heroes/", "/models/creeps/" },
			new string[] { "/weapons/models/", "/models/props", "/models/weapons/" },
			new string[] { "ctm_", "tm_" },
			new string[] { "weapon_", "glove" },
			citizen ) );
		rows.Add( Row( "sbox", "s&box", None(),
			new string[] { "/models/citizen/", "/models/citizen_human/" },
			None(),
			new string[] { "/models/citizen/", "/models/citizen_human/" },
			new string[] { "/models/citizen_clothes/", "/models/citizen_props/" },
			new string[] { "citizen" },
			None(),
			citizen ) );
		rows.Add( Row( "unreal4", "Unreal Engine 4 and 5", None(),
			new string[] { "/game/", "/content/characters/", "/content/paks/" },
			new string[] { ".uasset", ".uexp", ".umap", ".pak", ".utoc", ".ucas" },
			new string[] { "/game/characters/", "/content/characters/", "/mannequin/", "/mannequins/" },
			new string[] { "/game/props/", "/game/environment/", "/game/maps/", "/vfx/", "/fx/" },
			new string[] { "sk_", "skm_", "_skeleton", "skel_", "mannequin", "manny", "quinn" },
			new string[] { "sm_", "t_", "m_", "mi_", "_physicsasset", "phys_" },
			mannequin ) );
		rows.Add( Row( "unreal3", "Unreal Engine 3 (UT3, Gears of War, UDK)", None(),
			None(),
			new string[] { ".upk", ".ut3", ".udk" },
			None(), None(),
			new string[] { "ch_", "sk_" },
			new string[] { "sm_" },
			None() ) );
		rows.Add( Row( "unreal2", "Unreal Engine 2 (UT2003, UT2004)", None(),
			new string[] { "/animations/", "/staticmeshes/" },
			new string[] { ".ukx", ".usx", ".utx", ".ut2" },
			new string[] { "/animations/" },
			new string[] { "/staticmeshes/", "/textures/", "/sounds/" },
			None(), None(),
			biped ) );
		rows.Add( Undocumented( "unreal1", "Unreal Engine 1 (Unreal, UT99)", new string[] { ".u", ".utx", ".unr", ".uax" }, None() ) );
		rows.Add( Row( "unity", "Unity", None(),
			new string[] { "_data/", "/assets/" },
			new string[] { ".unity3d", ".assets", ".asset", ".bundle" },
			new string[] { "/assets/characters/", "/assets/art/characters/" },
			new string[] { "/assets/props/", "/assets/environment/" },
			None(), None(),
			humanoid ) );
		rows.Add( Row( "cryengine", "CryEngine (1 to 5, Far Cry 1, Crysis)", None(),
			new string[] { "/objects/characters/" },
			new string[] { ".chr", ".cdf", ".cgf", ".cga", ".skin" },
			new string[] { "/objects/characters/" },
			new string[] { "/objects/props/", "/objects/weapons/", "/objects/natural/" },
			new string[] { ".chr", ".cdf" },
			new string[] { ".cgf" },
			biped ) );
		rows.Add( Row( "idtech4", "id Tech 4 (Doom 3, Quake 4)", None(),
			new string[] { "/models/md5/" },
			new string[] { ".md5mesh", ".md5anim" },
			new string[] { "/models/md5/monsters/", "/models/md5/characters/", "/models/md5/chars/" },
			new string[] { "/models/md5/weapons/", "/models/mapobjects/" },
			None(), None(), None() ) );
		rows.Add( Row( "build", "Build (Duke Nukem 3D)", None(),
			None(),
			new string[] { ".art", ".grp" },
			None(), None(), None(), None(), None() ) );
		rows.Add( Row( "gamebryo", "Gamebryo (Morrowind to Fallout New Vegas)", None(),
			new string[] { "/meshes/characters/", "/meshes/creatures/" },
			new string[] { ".nif", ".kf", ".bsa", ".egm", ".tri" },
			new string[] { "/meshes/characters/", "/meshes/creatures/" },
			new string[] { "/meshes/architecture/", "/meshes/clutter/", "/meshes/landscape/", "/meshes/weapons/", "/meshes/furniture/", "/meshes/dungeons/", "/meshes/plants/", "/meshes/effects/", "/meshes/lod/" },
			None(), None(),
			new string[] { "bip01 pelvis", "bip01 spine", "bip01" } ) );
		rows.Add( Row( "creation", "Creation Engine (Skyrim, Fallout 4)", None(),
			new string[] { "/meshes/actors/" },
			new string[] { ".nif", ".hkx", ".bsa", ".ba2", ".tri" },
			new string[] { "/meshes/actors/" },
			new string[] { "/meshes/architecture/", "/meshes/clutter/", "/meshes/landscape/", "/meshes/weapons/", "/meshes/furniture/", "/meshes/dungeons/", "/meshes/plants/", "/meshes/effects/", "/meshes/lod/", "/meshes/setdressing/" },
			None(), None(),
			new string[] { "npc root", "npc pelvis", "npc spine", "npc l thigh", "lleg_thigh", "larm_upperarm" } ) );
		rows.Add( Row( "openmw", "OpenMW (Morrowind data)", None(),
			new string[] { "/meshes/b/", "/meshes/r/" },
			new string[] { ".nif", ".kf", ".bsa" },
			new string[] { "/meshes/b/", "/meshes/r/" },
			new string[] { "/meshes/w/", "/meshes/a/", "/meshes/c/", "/meshes/f/", "/meshes/i/", "/meshes/x/", "/meshes/l/", "/meshes/m/", "/meshes/d/" },
			new string[] { "b_n_", "base_anim" },
			None(),
			biped ) );
		rows.Add( Row( "rage", "RAGE (Rockstar: GTA IV, GTA V, RDR2)", None(),
			new string[] { "/componentpeds", "/streamedpeds", "/cdimages/" },
			new string[] { ".ydd", ".yft", ".ydr", ".ytd", ".rpf", ".wdd", ".wft" },
			new string[] { "/componentpeds", "/streamedpeds", "/cutspeds" },
			None(),
			new string[] { "a_m_", "a_f_", "a_c_", "s_m_", "s_f_", "g_m_", "g_f_", "u_m_", "u_f_", "ig_", "csb_", "cs_", "mp_m_", "mp_f_", "player_" },
			new string[] { "prop_", "p_" },
			new string[] { "skel_root", "skel_pelvis", "skel_spine0", "skel_l_thigh", "skel_r_upperarm", "skel_head" } ) );
		rows.Add( Row( "iw", "IW engine (Infinity Ward: Call of Duty)", None(),
			new string[] { "/xmodel/", "/xmodelparts/", "/xmodelsurfs/" },
			new string[] { ".xmodel_export", ".iwi", ".ff" },
			None(),
			None(),
			new string[] { "body_", "playerbody_", "character_" },
			new string[] { "head_", "viewmodel_", "viewhands_", "weapon_", "vehicle_", "projectile_", "foliage_", "prop_", "fx_", "com_" },
			new string[] { "tag_origin", "j_mainroot", "j_spinelower", "j_hip_le", "j_shoulder_le" } ) );
		rows.Add( Row( "redengine", "REDengine (CD Projekt Red: Cyberpunk 2077, Witcher 3)", None(),
			new string[] { "/base/characters/", "/characters/models/" },
			new string[] { ".mesh", ".ent", ".app", ".archive", ".rig" },
			new string[] { "/base/characters/", "/characters/models/" },
			new string[] { "/base/environment/", "/base/weapons/", "/base/vehicles/" },
			None(), None(), None() ) );
		rows.Add( Row( "xray", "X-Ray (GSC: S.T.A.L.K.E.R., OpenXRay)", None(),
			new string[] { "/meshes/actors/", "/meshes/dynamics/" },
			new string[] { ".ogf", ".omf", ".db0" },
			new string[] { "/meshes/actors/", "/meshes/monsters/" },
			new string[] { "/meshes/dynamics/", "/meshes/weapons/" },
			new string[] { "stalker_" },
			new string[] { "wpn_", "_hud" },
			biped ) );
		rows.Add( Row( "torque3d", "Torque3D", None(),
			new string[] { "/art/shapes/" },
			new string[] { ".dts", ".dsq" },
			new string[] { "/art/shapes/actors/" },
			None(), None(), None(), None() ) );
		rows.Add( Row( "minecraft", "Minecraft (Java and Bedrock)", None(),
			new string[] { "/models/entity/", "/textures/entity/", "/assets/minecraft/" },
			new string[] { ".geo.json" },
			new string[] { "/models/entity/", "/textures/entity/" },
			new string[] { "/models/block/", "/models/item/" },
			None(), None(),
			new string[] { "body", "head", "leftarm", "rightarm", "leftleg", "rightleg" } ) );
		rows.Add( Row( "o3de", "Open 3D Engine (O3DE)", None(),
			None(),
			new string[] { ".actor", ".azmodel", ".motion" },
			None(), None(),
			new string[] { ".actor" },
			None(), None() ) );

		// General engines with no documented folder or naming convention.
		rows.Add( Undocumented( "godot", "Godot", new string[] { ".tscn", ".scn", ".pck" }, humanoid ) );
		rows.Add( Undocumented( "unturned", "Unturned (Unity)", None(), humanoid ) );
		rows.Add( Undocumented( "flax", "Flax Engine", new string[] { ".flax" }, None() ) );
		rows.Add( Undocumented( "stride", "Stride", None(), None() ) );
		rows.Add( Undocumented( "unigine", "Unigine", None(), None() ) );
		rows.Add( Undocumented( "wicked", "Wicked Engine", new string[] { ".wiscene" }, None() ) );
		rows.Add( Undocumented( "esenthel", "Esenthel Engine", None(), None() ) );
		rows.Add( Undocumented( "neoaxis", "NeoAxis", None(), None() ) );
		rows.Add( Undocumented( "bevy", "Bevy", gltf, None() ) );
		rows.Add( Undocumented( "fyrox", "Fyrox", new string[] { ".rgs" }, None() ) );
		rows.Add( Undocumented( "flare", "Flare Engine", None(), None() ) );
		rows.Add( Undocumented( "ezengine", "ezEngine", None(), None() ) );
		rows.Add( Undocumented( "lumix", "Lumix Engine", None(), None() ) );
		rows.Add( Undocumented( "upbge", "UPBGE", new string[] { ".blend" }, None() ) );
		rows.Add( Undocumented( "panda3d", "Panda3D", new string[] { ".egg", ".bam" }, None() ) );
		rows.Add( Undocumented( "urho3d", "Urho3D", None(), None() ) );
		rows.Add( Undocumented( "rbfx", "rbfx", None(), None() ) );
		rows.Add( Undocumented( "banshee", "Banshee Engine", None(), None() ) );
		rows.Add( Undocumented( "cave", "Cave Engine", None(), None() ) );
		rows.Add( Undocumented( "armory3d", "Armory3D", None(), None() ) );
		rows.Add( Undocumented( "limon", "Limon Engine", None(), None() ) );
		rows.Add( Undocumented( "castle", "Castle Game Engine", new string[] { ".x3d", ".castle-anim-frames" }, None() ) );
		rows.Add( Undocumented( "jmonkeyengine", "jMonkeyEngine", new string[] { ".j3o" }, None() ) );
		rows.Add( Undocumented( "harfang3d", "Harfang3D", None(), None() ) );
		rows.Add( Undocumented( "irrlicht", "Irrlicht", None(), None() ) );
		rows.Add( Undocumented( "vanda", "Vanda Engine", None(), None() ) );
		rows.Add( Undocumented( "theforge", "The Forge", None(), None() ) );
		rows.Add( Undocumented( "g3d", "G3D Innovation Engine", None(), None() ) );
		// BRUTAL is a C# framework, not an engine: models load as glTF (a file with skins[] is rigged); used by
		// RocketWerkz titles and Ludeon's Waylith (RimWorld's pawns are 2D sprites).
		rows.Add( Undocumented( "brutal", "BRUTAL (Waylith)", gltf,
			new string[] { "mixamorig:", "def-", "org-", "spine.001", "thigh.l", "upper_arm.l", "forearm.l", "shin.l" } ) );
		rows.Add( Undocumented( "roblox", "Roblox", new string[] { ".rbxm", ".rbxmx", ".rbxl" },
			new string[] { "humanoidrootpart", "uppertorso", "lowertorso", "leftupperarm", "leftupperleg" } ) );

		// Studio engines with no documented folder or naming convention.
		rows.Add( Undocumented( "idtech7", "id Tech 5 to 7 (DOOM 2016, DOOM Eternal)", None(), None() ) );
		rows.Add( Undocumented( "frostbite", "Frostbite (EA: Battlefield, earlier titles too)", None(), None() ) );
		rows.Add( Undocumented( "reengine", "RE Engine (Capcom)", None(), None() ) );
		rows.Add( Undocumented( "decima", "Decima (Guerrilla, Kojima Productions)", None(), None() ) );
		rows.Add( Undocumented( "anvil", "Anvil (Ubisoft: Assassin's Creed)", None(), None() ) );
		rows.Add( Undocumented( "snowdrop", "Snowdrop (Ubisoft: The Division)", None(), None() ) );
		rows.Add( Undocumented( "dunia", "Dunia (Ubisoft: Far Cry)", None(), None() ) );
		rows.Add( Undocumented( "northlight", "Northlight (Remedy: Alan Wake 2)", None(), None() ) );
		rows.Add( Undocumented( "creation2", "Creation Engine 2 (Bethesda: Starfield)", None(), None() ) );
		rows.Add( Undocumented( "treyarch", "Treyarch IW-based engine (Black Ops)", None(), None() ) );
		rows.Add( Undocumented( "slipspace", "Slipspace (Halo Infinite)", None(), None() ) );
		rows.Add( Undocumented( "glacier", "Glacier 1 and 2 (IO Interactive: Hitman)", None(), None() ) );
		rows.Add( Undocumented( "apex", "Apex Engine (Avalanche: Just Cause, earlier titles too)", None(), None() ) );
		rows.Add( Undocumented( "asura", "Asura (Rebellion: Sniper Elite)", None(), None() ) );
		rows.Add( Undocumented( "4a", "4A Engine (4A Games: Metro)", None(), None() ) );
		rows.Add( Undocumented( "forzatech", "ForzaTech (Turn 10: Forza)", None(), None() ) );
		rows.Add( Undocumented( "fox", "Fox Engine (Kojima: MGSV)", None(), None() ) );
		rows.Add( Undocumented( "luminous", "Luminous Engine (Square Enix: Forspoken)", None(), None() ) );
		rows.Add( Undocumented( "naughtydog", "Naughty Dog Engine (The Last of Us)", None(), None() ) );
		rows.Add( Undocumented( "suckerpunch", "Sucker Punch Engine (Ghost of Tsushima)", None(), None() ) );
		rows.Add( Undocumented( "insomniac", "Insomniac Engine (Spider-Man)", None(), None() ) );
		rows.Add( Undocumented( "evolution", "Evolution Engine (Digital Extremes: Warframe)", None(), None() ) );
		rows.Add( Undocumented( "diesel", "Diesel Engine (Payday 2)", new string[] { ".unit" }, None() ) );
		rows.Add( Undocumented( "stingray", "Stingray and Bitsquid (Vermintide)", new string[] { ".unit" }, None() ) );
		rows.Add( Undocumented( "dagor", "Dagor Engine (Gaijin: War Thunder)", None(), None() ) );
		rows.Add( Undocumented( "chrome", "Chrome Engine (Techland: Dying Light)", None(), None() ) );
		rows.Add( Undocumented( "cengine", "C-Engine (Techland: Dying Light 2)", None(), None() ) );
		rows.Add( Undocumented( "unityderived", "Unity-derived proprietary technology", None(), humanoid ) );
		rows.Add( Undocumented( "clausewitz", "Clausewitz (Paradox)", None(), None() ) );
		rows.Add( Undocumented( "lithtech", "LithTech (F.E.A.R.)", None(), None() ) );
		rows.Add( Undocumented( "bluepoint", "Bluepoint Engine", None(), None() ) );
		return rows;
	}

	/// <summary>The row with this id, or <see cref="GenericRow"/> when there is none.</summary>
	public static PicassoModelsEngineConventions Find( string engine )
	{
		var id = (engine ?? "").Trim().ToLowerInvariant();
		if ( id == "" || id == "generic" ) return GenericRow();
		foreach ( var row in Engines() )
			if ( row.Engine == id ) return row;
		return GenericRow();
	}

	/// <summary>
	/// The engine of a mount: by its ident (<see cref="PicassoModelsEngineConventions.Mounts"/>) first, else by votes
	/// over up to <see cref="MostSamples"/> sample paths (one for a <see cref="PicassoModelsEngineConventions.Layout"/>
	/// piece, one for an <see cref="PicassoModelsEngineConventions.Extensions"/> type; ties go to the earlier row),
	/// else <see cref="GenericRow"/>.
	/// </summary>
	public static PicassoModelsEngineConventions Detect( string ident, List<string> samples )
	{
		var id = (ident ?? "").Trim().ToLowerInvariant();
		var rows = Engines();
		if ( id != "" )
		{
			foreach ( var row in rows )
				if ( row.Mounts is not null )
					foreach ( var mount in row.Mounts )
						if ( mount == id ) return row;
		}
		if ( samples is null || samples.Count == 0 ) return GenericRow();

		var votes = new int[rows.Count];
		var step = samples.Count > MostSamples ? samples.Count / MostSamples : 1;
		for ( int i = 0; i < samples.Count; i += step )
		{
			var path = Normalize( samples[i] );
			if ( path == "/" ) continue;
			for ( int r = 0; r < rows.Count; r++ )
			{
				if ( AnyPiece( path, rows[r].Layout ) ) votes[r]++;
				if ( AnyExtension( path, rows[r].Extensions ) ) votes[r]++;
			}
		}
		var best = -1;
		var bestVotes = 0;
		for ( int r = 0; r < rows.Count; r++ )
		{
			if ( votes[r] <= bestVotes ) continue;
			best = r;
			bestVotes = votes[r];
		}
		return best < 0 ? GenericRow() : rows[best];
	}

	/// <summary>
	/// Scanning order of a model path under <paramref name="row"/> and the generic rules: <see cref="CharacterFolder"/>
	/// (0), <see cref="CharacterName"/> (1), <see cref="Unknown"/> (2) or <see cref="Skipped"/> (-1: a skip folder or a
	/// skip name, unless it is in a character folder, which wins: models/player/w_x stays). Case-insensitive.
	/// </summary>
	public static int Rank( PicassoModelsEngineConventions row, string path )
	{
		var p = Normalize( path );
		var name = p.Substring( p.LastIndexOf( '/' ) + 1 );
		var own = row is not null && row.Engine != "generic";
		if ( AnyPiece( p, GenericCharacterFolders ) || (own && AnyPiece( p, row.Characters )) ) return CharacterFolder;
		if ( AnyPiece( p, GenericSkipFolders ) || (own && AnyPiece( p, row.Skip )) ) return Skipped;
		if ( AnyName( name, GenericSkipNameList ) || (own && AnyName( name, row.SkipNames )) ) return Skipped;
		if ( AnyName( name, GenericCharacterNameList ) || (own && AnyName( name, row.CharacterNames )) ) return CharacterName;
		return Unknown;
	}

	/// <summary>
	/// The rig family a bone list reads as: "valvebiped", "mixamo", "citizen" (s&amp;box and Source 2: spine_0,
	/// arm_upper_L, leg_upper_L), "unreal" (Mannequin: spine_01, clavicle_l, upperarm_l, thigh_l, calf_l), "bip01"
	/// (3ds Max Biped, also its names without the "Bip01" prefix as GTA San Andreas has them), "unity" (Humanoid names:
	/// Hips, LeftUpperLeg ...), or "" when none. id Tech 3's tag_ markers are not bones: they read as "".
	/// </summary>
	public static string SkeletonFamily( List<string> boneNames )
	{
		if ( boneNames is null || boneNames.Count == 0 ) return "";
		var citizenBones = new string[] { "spine_0", "arm_upper_l", "arm_lower_l", "leg_upper_l", "leg_lower_l", "arm_upper_r", "leg_upper_r" };
		var unrealBones = new string[] { "spine_01", "clavicle_l", "upperarm_l", "lowerarm_l", "thigh_l", "calf_l", "upperarm_r", "thigh_r" };
		var unityBones = new string[] { "hips", "leftupperleg", "leftlowerleg", "leftupperarm", "leftlowerarm", "rightupperleg", "rightupperarm" };
		var bipedBones = new string[] { "l thigh", "r thigh", "l calf", "r calf", "l upperarm", "r upperarm", "l forearm", "r forearm" };
		var valve = 0;
		var mixamo = 0;
		var citizen = 0;
		var unreal = 0;
		var unity = 0;
		var biped = 0;
		var bipPrefix = 0;
		foreach ( var bone in boneNames )
		{
			var n = (bone ?? "").Trim().ToLowerInvariant();
			if ( n == "" ) continue;
			if ( n.StartsWith( "valvebiped.", StringComparison.Ordinal ) ) { valve++; continue; }
			if ( n.StartsWith( "mixamorig", StringComparison.Ordinal ) ) { mixamo++; continue; }
			if ( n.StartsWith( "bip01", StringComparison.Ordinal ) || n.StartsWith( "bip001", StringComparison.Ordinal ) || n.StartsWith( "bip 01", StringComparison.Ordinal ) ) { bipPrefix++; continue; }
			var cut = Math.Max( n.LastIndexOf( ':' ), n.LastIndexOf( '|' ) );
			var tail = cut >= 0 ? n.Substring( cut + 1 ) : n;
			if ( In( tail, citizenBones ) ) citizen++;
			else if ( In( tail, unrealBones ) ) unreal++;
			else if ( In( tail, unityBones ) ) unity++;
			else if ( In( tail, bipedBones ) ) biped++;
		}
		if ( valve > 0 ) return "valvebiped";
		if ( mixamo > 0 ) return "mixamo";
		if ( citizen >= 2 ) return "citizen";
		if ( unreal >= 2 ) return "unreal";
		if ( bipPrefix > 0 || biped >= 2 ) return "bip01";
		if ( unity >= 2 ) return "unity";
		return "";
	}

	/// <summary>The lowercased path with '/' separators, without "mount://&lt;ident&gt;", starting with '/'.</summary>
	static string Normalize( string path )
	{
		var p = (path ?? "").Trim().ToLowerInvariant().Replace( '\\', '/' );
		if ( p.StartsWith( "mount://", StringComparison.Ordinal ) )
		{
			var slash = p.IndexOf( '/', 8 );
			p = slash < 0 ? "" : p.Substring( slash + 1 );
		}
		return p.StartsWith( "/", StringComparison.Ordinal ) ? p : "/" + p;
	}

	static bool AnyPiece( string path, string[] pieces )
	{
		if ( pieces is null ) return false;
		foreach ( var piece in pieces )
			if ( piece is not null && piece.Length > 0 && path.Contains( piece ) ) return true;
		return false;
	}

	/// <summary>A hint ending in '_' (and not starting with it) is a prefix of the name; any other is contained.</summary>
	static bool AnyName( string name, string[] hints )
	{
		if ( hints is null ) return false;
		foreach ( var hint in hints )
		{
			if ( hint is null || hint.Length == 0 ) continue;
			var prefix = hint.EndsWith( "_", StringComparison.Ordinal ) && !hint.StartsWith( "_", StringComparison.Ordinal );
			if ( prefix ? name.StartsWith( hint, StringComparison.Ordinal ) : name.Contains( hint ) ) return true;
		}
		return false;
	}

	/// <summary>Whether the path ends with one of the types or keeps it before another (".mdl" in "x.mdl.vmdl").</summary>
	static bool AnyExtension( string path, string[] extensions )
	{
		if ( extensions is null ) return false;
		foreach ( var extension in extensions )
		{
			if ( extension is null || extension.Length == 0 ) continue;
			if ( path.EndsWith( extension, StringComparison.Ordinal ) || path.Contains( extension + "." ) ) return true;
		}
		return false;
	}

	static bool In( string value, string[] list )
	{
		foreach ( var item in list )
			if ( item == value ) return true;
		return false;
	}
}
