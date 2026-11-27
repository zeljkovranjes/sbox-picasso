/// <summary>
/// What a player wears now, read from the appearance they send (<see cref="PicassoAppearanceNet"/>): their effects (by
/// fingerprint, the same as the workshop's) and their cosmetics (by clothing path), for the admin page to block one.
/// Read only when the page asks; nothing here changes what they wear.
/// </summary>
public sealed class PicassoAdminWorn
{
	/// <summary>What <paramref name="player"/> wears; empty when they aren't here or wear nothing.</summary>
	public List<PicassoAdminWornItem> Of( Scene scene, Connection player )
	{
		var worn = new List<PicassoAdminWornItem>();
		if ( player is null ) return worn;

		PicassoAppearanceNet net = null;
		foreach ( var candidate in scene.GetAllComponents<PicassoAppearanceNet>() )
			if ( candidate.IsValid() && candidate.Network.OwnerId.Equals( player.Id ) ) net = candidate;
		if ( net is null ) return worn;

		AddEffects( worn, net.Effects ?? "" );
		AddCosmetics( worn, scene, net.Cosmetics ?? "" );
		return worn;
	}

	void AddEffects( List<PicassoAdminWornItem> worn, string json )
	{
		if ( json == "" ) return;
		PicassoEffectsOutfit outfit = null;
		try
		{
			outfit = Json.Deserialize<PicassoEffectsOutfit>( json );
		}
		catch ( Exception e )
		{
			Log.Warning( $"Picasso: couldn't read a player's effects for the admin page: {e.Message}" );
		}
		if ( outfit is null || outfit.Effects is null ) return;

		foreach ( var effect in outfit.Effects )
		{
			if ( effect is null || string.IsNullOrEmpty( effect.Source ) ) continue;
			var item = new PicassoAdminWornItem();
			item.Kind = PicassoAdminItemKind.Effect;
			item.Key = PicassoFingerprint.Of( effect.Source );
			item.Name = string.IsNullOrEmpty( effect.Name ) ? "Untitled effect" : effect.Name;
			worn.Add( item );
		}
	}

	void AddCosmetics( List<PicassoAdminWornItem> worn, Scene scene, string json )
	{
		if ( json == "" ) return;
		PicassoAppearanceCosmetics cosmetics = null;
		try
		{
			cosmetics = Json.Deserialize<PicassoAppearanceCosmetics>( json );
		}
		catch ( Exception e )
		{
			Log.Warning( $"Picasso: couldn't read a player's cosmetics for the admin page: {e.Message}" );
		}
		if ( cosmetics is null || cosmetics.Worn is null ) return;

		var dresser = scene.GetSystem<PicassoDresserSystem>();
		var catalog = dresser is not null ? dresser.Catalog : null;
		foreach ( var cosmetic in cosmetics.Worn )
		{
			if ( cosmetic is null || string.IsNullOrEmpty( cosmetic.Item ) ) continue;
			var known = catalog is not null ? catalog.Find( cosmetic.Item ) : null;
			var item = new PicassoAdminWornItem();
			item.Kind = PicassoAdminItemKind.Cosmetic;
			item.Key = cosmetic.Item;
			item.Name = known is not null && known.Title != "" ? known.Title : cosmetic.Item;
			worn.Add( item );
		}
	}
}
