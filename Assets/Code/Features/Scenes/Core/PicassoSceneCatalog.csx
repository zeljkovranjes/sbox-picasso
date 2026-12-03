/// <summary>
/// The fixed lists the scenes offer and the host accepts (nothing outside them is loaded from a file or another
/// machine): the Sandbox game's weapon world models an NPC can hold (with the citizen's hold type for each), the
/// character bodies, the Sandbox game's NPC entities, its tool decals for stickers, and a few materials. Engine-free.
/// </summary>
public static class PicassoSceneCatalog
{
	/// <summary>The citizen, the default body.</summary>
	public const string Citizen = "models/citizen/citizen.vmdl";

	public static string[] Bodies() => new string[]
	{
		Citizen,
		// The game ships one human body (its heads and bodies are body groups); citizen_human_male/female don't exist
		"models/citizen_human/human.vmdl",
	};

	public static string[] BodyNames() => new string[] { "Citizen", "Human" };

	public static string[] Weapons() => new string[]
	{
		"weapons/usp/w_usp.vmdl",
		"weapons/1911/w_1911.vmdl",
		"weapons/magnum/w_magnum.vmdl",
		"weapons/mp5/w_mp5.vmdl",
		"weapons/m4a1/w_m4a1.vmdl",
		"weapons/shotgun/w_spaghellim4.vmdl",
		"weapons/m700/w_m700.vmdl",
		"weapons/rpg/w_recoillessrifle.vmdl",
		"weapons/crowbar/w_crowbar.vmdl",
		"weapons/grenade/w_he_grenade.vmdl",
		"weapons/physgun/w_physgun.vmdl",
		"weapons/camera/camera_film.vmdl",
	};

	public static string[] WeaponNames() => new string[]
	{
		"USP", "1911", "Revolver", "MP5", "M4A1", "Shotgun", "Sniper", "Rocket launcher", "Crowbar", "Grenade", "Physgun", "Camera",
	};

	/// <summary>The citizen's hold type for weapon <paramref name="path"/> (CitizenAnimationHelper.HoldTypes); 0 for none.</summary>
	public static int HoldTypeOf( string path )
	{
		if ( string.IsNullOrEmpty( path ) ) return 0;
		if ( path.Contains( "m4a1" ) || path.Contains( "mp5" ) || path.Contains( "m700" ) ) return 2;
		if ( path.Contains( "spaghelli" ) ) return 3;
		if ( path.Contains( "recoilless" ) ) return 7;
		if ( path.Contains( "crowbar" ) ) return 6;
		if ( path.Contains( "grenade" ) || path.Contains( "camera" ) ) return 4;
		if ( path.Contains( "physgun" ) ) return 8;
		return 1;
	}

	/// <summary>The aim pose a weapon is held with ("pistol", "rifle", "shotgun", "rpg"; "" for none): Poses' AimPose kinds.</summary>
	public static string AimOf( string path )
	{
		var hold = HoldTypeOf( path );
		if ( hold == 1 ) return "pistol";
		if ( hold == 2 ) return "rifle";
		if ( hold == 3 ) return "shotgun";
		if ( hold == 7 ) return "rpg";
		return "";
	}

	public static bool IsWeapon( string path ) => IndexOf( Weapons(), path ) >= 0;

	public static string WeaponName( string path )
	{
		var at = IndexOf( Weapons(), path );
		return at >= 0 ? WeaponNames()[at] : "";
	}

	/// <summary>The Sandbox game's NPC entities (they bring their own behaviour).</summary>
	public static string[] Npcs() => new string[]
	{
		"entities/sents/npc/scientist.sent",
		"entities/sents/npc/combat_npc_friendly.sent",
		"entities/sents/npc/combat_npc.sent",
		"entities/sents/npc/roller.sent",
	};

	public static string[] NpcNames() => new string[] { "Scientist", "Soldier (friendly)", "Soldier (hostile)", "Rollermine" };

	/// <summary>The Sandbox game's tool decals, as sticker names (tools/decals/defs/&lt;name&gt;.ddef).</summary>
	public static string[] Stickers() => new string[]
	{
		"graffiti_peace", "graffiti_hearts01", "graffiti_smilie", "graffiti_king", "graffiti_zap", "graffiti_alien01",
		"graffiti_alien02", "graffiti_quack", "graffiti_doug", "graffiti_brb", "graffiti_io", "graffiti_mind",
		"graffiti_ouioui", "graffiti_time", "graffiti_stuff", "graffiti_from", "graffiti_die01", "graffiti_collection01",
		"graffiti_collection02", "graffiti_collection03", "graffiti_scribble01", "graffiti_scribble02", "graffiti_scribble03",
		"graffiti_scribble04", "graffiti_scribble05", "graffiti_scribble06",
	};

	public static bool IsSticker( string name ) => IndexOf( Stickers(), name ) >= 0;

	/// <summary>A sticker's decal definition path.</summary>
	public static string StickerPath( string name ) => "tools/decals/defs/" + name + ".ddef";

	/// <summary>A sticker's name a player reads: "graffiti_hearts01" is "Hearts 01".</summary>
	public static string StickerName( string name )
	{
		var text = (name ?? "").Replace( "graffiti_", "" );
		var b = new System.Text.StringBuilder();
		for ( int i = 0; i < text.Length; i++ )
		{
			var c = text[i];
			if ( i == 0 ) b.Append( char.ToUpperInvariant( c ) );
			else if ( char.IsDigit( c ) && !char.IsDigit( text[i - 1] ) ) b.Append( ' ' ).Append( c );
			else b.Append( c );
		}
		return b.ToString();
	}

	/// <summary>Materials offered beside the eyedropper (any material copied from another prop works too).</summary>
	public static string[] Materials() => new string[]
	{
		"materials/default.vmat",
		"materials/shine.vmat",
		"materials/black_matte.vmat",
		"materials/dev/black_grid_8.vmat",
		"materials/dev/bright_10.vmat",
	};

	public static string[] MaterialNames() => new string[] { "Plain", "Shine", "Matte black", "Grid", "Glow" };

	public static int IndexOf( string[] list, string value )
	{
		if ( string.IsNullOrEmpty( value ) ) return -1;
		for ( int i = 0; i < list.Length; i++ )
			if ( list[i] == value ) return i;
		return -1;
	}
}
