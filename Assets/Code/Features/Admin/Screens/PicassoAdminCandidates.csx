/// <summary>
/// What the Server window can block one by one, and their pictures: cosmetics and their categories from the Dresser's
/// catalog, the weapons the weapons feature knows, a posing prop typed by its model path, the mounted games.
/// </summary>
public static class PicassoAdminCandidates
{
	/// <summary>The things of <paramref name="kind"/> (<see cref="PicassoAdminItemKind"/>) matching <paramref name="filter"/> (lower case, "" for all).</summary>
	public static void Of( PicassoAdminNavigator owner, string kind, string filter, List<string> keys, List<string> titles )
	{
		if ( kind == PicassoAdminItemKind.Weapon ) Weapons( owner, filter, keys, titles );
		else if ( kind == PicassoAdminItemKind.Prop ) Prop( filter, keys, titles );
		else if ( kind == PicassoAdminItemKind.Mount ) Mounts( owner, filter, keys, titles );
		else Cosmetics( owner, kind == PicassoAdminItemKind.CosmeticCategory, filter, keys, titles );
	}

	static void Cosmetics( PicassoAdminNavigator owner, bool categories, string filter, List<string> keys, List<string> titles )
	{
		var dresser = owner.GameScene.GetSystem<PicassoDresserSystem>();
		if ( dresser is null || dresser.Catalog is null ) return;
		foreach ( var item in dresser.Catalog.Items )
		{
			if ( item is null ) continue;
			var key = categories ? PicassoAdminItemKind.CategoryOf( item.Path ) : item.Path;
			if ( key == "" || keys.Contains( key ) ) continue;
			var title = categories ? key : item.Title;
			if ( !Matches( title + " " + key, filter ) ) continue;
			keys.Add( key );
			titles.Add( title );
		}
	}

	static void Weapons( PicassoAdminNavigator owner, string filter, List<string> keys, List<string> titles )
	{
		var weapons = owner.GameScene.GetSystem<PicassoWeaponSystem>();
		if ( weapons is null ) return;
		foreach ( var key in weapons.KnownWeapons() )
		{
			var title = weapons.WeaponName( key );
			if ( !Matches( title + " " + key, filter ) ) continue;
			keys.Add( key );
			titles.Add( title );
		}
	}

	// A prop is typed by its model path
	static void Prop( string typed, List<string> keys, List<string> titles )
	{
		var path = (typed ?? "").Trim();
		if ( !PicassoAdminModelRule.IsModelPath( path.ToLowerInvariant() ) ) return;
		keys.Add( path );
		titles.Add( PicassoCharacterName.Of( path ) );
	}

	// The mounted games known (the model selector's list), or one typed by its ident
	static void Mounts( PicassoAdminNavigator owner, string filter, List<string> keys, List<string> titles )
	{
		foreach ( var game in owner.Rules.Games )
		{
			if ( game is null || !PicassoAdminModelRule.IsWord( game.Ident ) || !Matches( game.Title + " " + game.Ident, filter ) ) continue;
			keys.Add( game.Ident );
			titles.Add( (game.Title ?? "") != "" ? game.Title : game.Ident );
		}
		var typed = (filter ?? "").Trim();
		if ( PicassoAdminModelRule.IsWord( typed ) && !keys.Contains( typed ) )
		{
			keys.Add( typed );
			titles.Add( typed );
		}
	}

	/// <summary>A thing's picture: a cosmetic's icon, a prop's model, a game's logo; "" for none.</summary>
	public static string PictureOf( PicassoAdminNavigator owner, string kind, string key )
	{
		if ( kind == PicassoAdminItemKind.Cosmetic )
		{
			var dresser = owner.GameScene.GetSystem<PicassoDresserSystem>();
			if ( dresser is null || dresser.Catalog is null ) return "";
			foreach ( var item in dresser.Catalog.Items )
				if ( item is not null && item.Path == key ) return item.Icon ?? "";
			return "";
		}
		if ( kind == PicassoAdminItemKind.Prop ) return "thumb:" + key;
		if ( kind == PicassoAdminItemKind.Mount ) return owner.RuleThumb( PicassoAdminModelRule.Game, key );
		return "";
	}

	static bool Matches( string text, string filter ) => (filter ?? "") == "" || (text ?? "").ToLowerInvariant().IndexOf( filter ) >= 0;
}
