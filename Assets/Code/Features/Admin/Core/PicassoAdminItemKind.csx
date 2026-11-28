/// <summary>
/// The kinds of thing a host can forbid one by one (see <see cref="PicassoAdminBlock"/>). Shares are keyed by their
/// content fingerprint (<c>PicassoShareRules.Fingerprint</c>), so every copy of one is caught whatever its name, and
/// their kinds are the workshop's own (<c>PicassoShareRules.OutfitKind</c> …, the same strings); cosmetics are keyed by
/// their clothing path, cosmetic categories by the folder after <c>citizen_clothes/</c>, weapons by their key (world
/// model path).
/// </summary>
public static class PicassoAdminItemKind
{
	// The workshop's share kinds
	public const string Outfit = "outfit";
	public const string Effect = "effect";
	public const string WeaponSkin = "skin";
	public const string CosmeticSkin = "cosmetic-skin";
	public const string WeaponEffect = "weapon-effect";
	public const string Finish = "finish";
	public const string ViewModel = "viewmodel";
	public const string ViewModelEffect = "viewmodel-effect";

	// Things that aren't shares
	public const string Cosmetic = "cosmetic";
	public const string CosmeticCategory = "cosmeticcategory";
	public const string Weapon = "weapon";
	// Photo mode: a prop by its model path, and every prop of a mounted game by its mount ident ("hl2")
	public const string Prop = "prop";
	public const string Mount = "mount";

	const string ClothesFolder = "citizen_clothes/";

	/// <summary>The share kinds an author filter can cover, in the order the admin page lists them.</summary>
	public static List<string> Shares() => new List<string> { Outfit, Effect, WeaponSkin, CosmeticSkin, WeaponEffect, Finish, ViewModel, ViewModelEffect };

	/// <summary>Whether <paramref name="kind"/> is a workshop share kind (keyed by fingerprint).</summary>
	public static bool IsShare( string kind )
	{
		return kind == Outfit || kind == Effect || kind == WeaponSkin || kind == CosmeticSkin || kind == WeaponEffect || kind == Finish || kind == ViewModel || kind == ViewModelEffect;
	}

	/// <summary>The kind's name on the admin page.</summary>
	public static string Title( string kind )
	{
		switch ( kind )
		{
			case "outfit": return "Outfit";
			case "effect": return "Effect";
			case "skin": return "Weapon skin";
			case "cosmetic-skin": return "Cosmetic skin";
			case "weapon-effect": return "Weapon effect";
			case "finish": return "Finish";
			case "viewmodel": return "View model skin";
			case "viewmodel-effect": return "View model effect";
			case "cosmetic": return "Cosmetic";
			case "cosmeticcategory": return "Cosmetic category";
			case "weapon": return "Weapon";
			case "prop": return "Prop";
			case "mount": return "Game's props";
		}
		return kind;
	}

	/// <summary>
	/// A cosmetic's category from its clothing path: the folder after <c>citizen_clothes/</c> ("hat" for
	/// <c>models/citizen_clothes/hat/beanie/beanie.clothing</c>), else its first folder; "" for none.
	/// </summary>
	public static string CategoryOf( string path )
	{
		if ( string.IsNullOrEmpty( path ) ) return "";
		var tidy = path.Replace( '\\', '/' ).ToLowerInvariant();
		var at = tidy.IndexOf( ClothesFolder );
		var from = at >= 0 ? at + ClothesFolder.Length : 0;
		var end = tidy.IndexOf( '/', from );
		return end > from ? tidy.Substring( from, end - from ) : "";
	}
}
