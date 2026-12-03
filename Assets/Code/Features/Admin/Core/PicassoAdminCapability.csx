/// <summary>
/// What a host can turn off, server-wide or for one player: each a short key kept in the server rules, with the words
/// the admin page and the refusals use. Appearance capabilities change what others see of a player; action
/// capabilities change what a player may do (the host refuses those).
/// </summary>
public static class PicassoAdminCapability
{
	// What others see of a player
	public const string Look = "look";
	public const string Cosmetics = "cosmetics";
	public const string CosmeticSkins = "cosmeticskins";
	public const string Paint = "paint";
	public const string Effects = "effects";
	public const string Scripts = "scripts";
	public const string WorkshopEffects = "workshopeffects";
	public const string WeaponSkins = "weaponskins";
	public const string Finishes = "finishes";
	public const string WeaponEffects = "weaponeffects";
	public const string Emotes = "emotes";
	public const string PoseProps = "poseprops";

	// What a player may do in the workshop
	public const string Publish = "publish";
	public const string Vote = "vote";
	public const string Report = "report";
	public const string WorkshopItems = "workshopitems";

	// What a player may do in the world
	public const string Scenes = "scenes";

	/// <summary>Every capability, in the order the admin page lists them.</summary>
	public static List<string> All()
	{
		var all = Appearance();
		all.Add( Publish );
		all.Add( Vote );
		all.Add( Report );
		all.Add( WorkshopItems );
		all.Add( Scenes );
		return all;
	}

	/// <summary>The few capabilities most hosts change, in the order the Server window lists them first.</summary>
	public static List<string> Main() => new List<string> { Look, Cosmetics, Paint, Effects, WeaponSkins, Emotes, Publish, Scenes };

	/// <summary>The rest, under Advanced: each refines one of <see cref="Main"/> or the workshop.</summary>
	public static List<string> More() => new List<string> { CosmeticSkins, Finishes, WeaponEffects, Scripts, WorkshopEffects, PoseProps, Vote, Report, WorkshopItems };

	/// <summary>How many appearance capabilities there are (<see cref="AppearanceAt"/>).</summary>
	public const int AppearanceCount = 12;

	/// <summary>The capabilities that change what others see of a player, in bit order of a shown mask.</summary>
	public static List<string> Appearance()
	{
		var all = new List<string>();
		for ( int i = 0; i < AppearanceCount; i++ ) all.Add( AppearanceAt( i ) );
		return all;
	}

	/// <summary>Appearance capability number <paramref name="index"/> (0 to <see cref="AppearanceCount"/> - 1), without allocating.</summary>
	public static string AppearanceAt( int index )
	{
		switch ( index )
		{
			case 0: return Look;
			case 1: return Cosmetics;
			case 2: return CosmeticSkins;
			case 3: return Paint;
			case 4: return Effects;
			case 5: return Scripts;
			case 6: return WorkshopEffects;
			case 7: return WeaponSkins;
			case 8: return Finishes;
			case 9: return WeaponEffects;
			case 10: return Emotes;
		}
		return PoseProps;
	}

	/// <summary>Whether <paramref name="what"/> is one of the known capabilities.</summary>
	public static bool IsKnown( string what ) => Title( what ) != "";

	/// <summary>Whether <paramref name="what"/> changes what others see (rather than what a player may do).</summary>
	public static bool IsAppearance( string what ) => what != Publish && what != Vote && what != Report && what != WorkshopItems && what != Scenes;

	/// <summary>
	/// The capability <paramref name="what"/> needs on as well: scripts and workshop effects need effects, weapon
	/// effects need effects and weapon skins, cosmetic colours need cosmetics, finishes need weapon skins, posing props
	/// need emotes. "" for none.
	/// </summary>
	public static string Needs( string what )
	{
		switch ( what )
		{
			case "scripts": return Effects;
			case "workshopeffects": return Effects;
			case "weaponeffects": return Effects;
			case "cosmeticskins": return Cosmetics;
			case "finishes": return WeaponSkins;
			case "poseprops": return Emotes;
		}
		return "";
	}

	/// <summary>A second capability <paramref name="what"/> needs on ("" for none): weapon effects need weapon skins too.</summary>
	public static string AlsoNeeds( string what ) => what == WeaponEffects ? WeaponSkins : "";

	/// <summary>
	/// The setting's name in the Server window, read after "Players can" (the Rules list's heading) or about one player;
	/// "" for an unknown key.
	/// </summary>
	public static string Title( string what )
	{
		switch ( what )
		{
			case "look": return "Change their look";
			case "cosmetics": return "Wear cosmetics";
			case "cosmeticskins": return "Recolour cosmetics";
			case "paint": return "Paint their character";
			case "effects": return "Wear effects";
			case "scripts": return "Run effect scripts";
			case "workshopeffects": return "Wear workshop effects";
			case "weaponskins": return "Use weapon skins";
			case "finishes": return "Use custom finishes";
			case "weaponeffects": return "Use weapon effects";
			case "emotes": return "Emote and pose";
			case "poseprops": return "Hold props in poses";
			case "publish": return "Publish to the workshop";
			case "vote": return "Vote on shares";
			case "report": return "Report shares";
			case "workshopitems": return "Use workshop items";
			case "scenes": return "Use the world editor";
		}
		return "";
	}

	/// <summary>What turning the setting off does, one line (the row's tooltip in the Server window).</summary>
	public static string Hint( string what )
	{
		switch ( what )
		{
			case "look": return "Off: others see their character as it comes, without Customize's changes.";
			case "cosmetics": return "Off: others see no cosmetics on them.";
			case "cosmeticskins": return "Off: cosmetics show their own colours.";
			case "paint": return "Off: others see no paint on them.";
			case "effects": return "Off: others see none of their effects, weapon effects included.";
			case "scripts": return "Off: an effect shows what it built when it was saved, and nothing of its script runs.";
			case "workshopeffects": return "Off: effects taken from the workshop don't show.";
			case "weaponskins": return "Off: weapons show as they come.";
			case "finishes": return "Off: weapon skins show without custom finishes; the game's own finishes stay.";
			case "weaponeffects": return "Off: weapons show without their effects.";
			case "emotes": return "Off: others see no emotes or poses from them.";
			case "poseprops": return "Off: others see no props with their poses.";
			case "publish": return "Off: they can't publish to the workshop from here.";
			case "vote": return "Off: they can't vote on workshop shares from here.";
			case "report": return "Off: they can't report workshop shares from here.";
			case "workshopitems": return "Off: they can't fetch, wear or add workshop items here.";
			case "scenes": return "Off: they can't spawn, move or restyle props, NPCs and lights, or paint on the world.";
		}
		return "";
	}

	/// <summary>The capability in words inside a sentence ("The host turned off <c>paint</c> …").</summary>
	public static string Noun( string what )
	{
		switch ( what )
		{
			case "look": return "look changes";
			case "cosmetics": return "cosmetics";
			case "cosmeticskins": return "cosmetic colours";
			case "paint": return "paint";
			case "effects": return "effects";
			case "scripts": return "effect scripts";
			case "workshopeffects": return "workshop effects";
			case "weaponskins": return "weapon skins";
			case "finishes": return "custom finishes";
			case "weaponeffects": return "weapon effects";
			case "emotes": return "emotes";
			case "poseprops": return "posing props";
			case "publish": return "publishing";
			case "vote": return "voting";
			case "report": return "reporting";
			case "workshopitems": return "workshop items";
			case "scenes": return "the world editor";
		}
		return what;
	}

	/// <summary>
	/// Whether hiding an author's shares of <paramref name="kind"/> (see <see cref="PicassoAdminItemKind"/>) also takes
	/// <paramref name="what"/> from that author's own appearance: an author hidden for effects loses their worn effects
	/// too, one hidden for outfits their look, cosmetics and paint.
	/// </summary>
	public static bool KindCovers( string kind, string what )
	{
		switch ( kind )
		{
			case "outfit": return what == Look || what == Cosmetics || what == Paint;
			case "effect": return what == Effects;
			case "skin": return what == WeaponSkins;
			case "cosmetic-skin": return what == CosmeticSkins;
			case "weapon-effect": return what == WeaponEffects;
			case "finish": return what == Finishes;
		}
		return false;
	}
}
