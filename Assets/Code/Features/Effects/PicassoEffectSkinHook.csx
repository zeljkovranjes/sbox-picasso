/// <summary>
/// Where effects' skin changes (<c>Skin.Part( name )</c>) go when the name isn't a body part: a cosmetic's or the held
/// weapon's part. They are written as skin code lines (Features/Weapons' format) and laid over whatever skin shows on
/// that item (<see cref="PicassoWeaponSystem.ShowEffectParts"/>), for weapons and cosmetics alike:
/// - "weapon" is the whole held weapon; any other name not a cosmetic's is a part of the held weapon;
/// - a cosmetic's title (as the Dresser shows it) is the whole cosmetic, "title/part" one of its parts.
/// Called by <see cref="PicassoEffectsSystem"/> when a player's effects change what they ask for, never per frame.
/// </summary>
public sealed class PicassoEffectSkinHook
{
	/// <summary>The key the weapons feature reads as whatever that player holds.</summary>
	public const string HeldKey = "@held";
	const string WholeWeapon = "weapon";

	PicassoItemCode _code = new PicassoItemCode();

	/// <summary>
	/// Shows <paramref name="parts"/> (each a part name with a colour and/or finish; see <see cref="PicassoFxSkinPart"/>)
	/// on the items of <paramref name="player"/> (the player's object; <paramref name="id"/> their connection id, "" for
	/// yours) in place of the last ones; an empty list takes them off.
	/// </summary>
	public void ShowItems( Scene scene, string id, GameObject player, List<PicassoFxSkinPart> parts )
	{
		var weapons = scene.GetSystem<PicassoWeaponSystem>();
		if ( weapons is null ) return;
		// The weapons feature knows yours as no player at all
		var whose = string.IsNullOrEmpty( id ) ? null : player;
		if ( whose is null && !string.IsNullOrEmpty( id ) ) return;

		var dresser = scene.GetSystem<PicassoDresserSystem>();
		var lines = new List<string>();
		foreach ( var part in parts )
		{
			if ( part is null || !part.IsSet() ) continue;
			var name = (part.Name ?? "").Trim();
			var key = HeldKey;
			var target = "";
			var slash = name.IndexOf( '/' );
			var item = dresser is null ? null : Cosmetic( dresser, slash >= 0 ? name.Substring( 0, slash ) : name );
			if ( item is not null )
			{
				key = item.Path;
				target = slash >= 0 ? name.Substring( slash + 1 ).Trim() : "";
			}
			else if ( !name.Equals( WholeWeapon, StringComparison.OrdinalIgnoreCase ) ) target = name;

			var on = target == "" ? "Skin" : "Part( " + _code.Quote( target ) + " )";
			if ( part.HasColour ) lines.Add( key + "\t" + on + ".Color = " + _code.WriteColour( _code.HexOf( part.Colour.r, part.Colour.g, part.Colour.b ) ) + ";" );
			if ( part.Finish != "" ) lines.Add( key + "\t" + on + ".Finish = " + _code.Quote( part.Finish ) + ";" );
		}
		weapons.ShowEffectParts( whose, lines );
	}

	// The catalog's cosmetic titled title (any case), or null
	static PicassoCosmeticItem Cosmetic( PicassoDresserSystem dresser, string title )
	{
		title = title.Trim();
		if ( title == "" ) return null;
		foreach ( var item in dresser.Catalog.Items )
			if ( item.Title.Equals( title, StringComparison.OrdinalIgnoreCase ) ) return item;
		return null;
	}
}
