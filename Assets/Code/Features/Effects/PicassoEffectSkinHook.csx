/// <summary>
/// Where effects' skin changes (<c>Skin.Part( name )</c>, <c>Skin.Color</c>, <c>Part( "x" )</c>) go when the name isn't a
/// body part: a cosmetic's or the held weapon's part. Every field set is written as a skin code line (Features/Weapons'
/// format) and laid over whatever skin shows on that item (<see cref="PicassoWeaponSystem.ShowEffectParts"/>), for
/// weapons and cosmetics alike:
/// - "weapon" is the whole held weapon, "weapon/x" its part x; any other name not a cosmetic's is a part of the held weapon;
/// - a cosmetic's title (as the Dresser shows it) is the whole cosmetic, "title/part" one of its parts.
/// Called by <see cref="PicassoEffectsSystem"/> when a player's effects change what they ask for, never per frame.
/// </summary>
public sealed class PicassoEffectSkinHook
{
	/// <summary>The key the weapons feature reads as whatever that player holds.</summary>
	public const string HeldKey = "@held";

	PicassoItemCode _code = new PicassoItemCode();

	/// <summary>
	/// Shows <paramref name="parts"/> (each a part name with the fields an effect set; see <see cref="PicassoFxSkinPart"/>)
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
			var held = name.StartsWith( PicassoFxSkin.WeaponPrefix, StringComparison.OrdinalIgnoreCase );
			var item = held || dresser is null ? null : Cosmetic( dresser, slash >= 0 ? name.Substring( 0, slash ) : name );
			if ( held ) target = name.Substring( PicassoFxSkin.WeaponPrefix.Length ).Trim();
			else if ( item is not null )
			{
				key = item.Path;
				target = slash >= 0 ? name.Substring( slash + 1 ).Trim() : "";
			}
			else if ( !name.Equals( PicassoFxSkin.WholeWeapon, StringComparison.OrdinalIgnoreCase ) ) target = name;

			Write( lines, key + "\t" + (target == "" ? "Skin" : "Part( " + _code.Quote( target ) + " )"), target != "", part );
		}
		weapons.ShowEffectParts( whose, lines );
	}

	// Every field part sets, as lines "key<tab>on.Field = value;" (Hidden only on a part: on names one)
	void Write( List<string> lines, string on, bool isPart, PicassoFxSkinPart part )
	{
		if ( part.HasColour ) lines.Add( on + ".Color = " + Colour( part.Colour ) + ";" );
		if ( part.Finish != "" ) lines.Add( on + ".Finish = " + _code.Quote( part.Finish ) + ";" );
		if ( part.Metalness >= 0f ) lines.Add( on + ".Metalness = " + _code.Write( part.Metalness ) + ";" );
		if ( part.Roughness >= 0f ) lines.Add( on + ".Roughness = " + _code.Write( part.Roughness ) + ";" );
		if ( part.Glow >= 0f ) lines.Add( on + ".Glow = " + _code.Write( part.Glow ) + ";" );
		if ( part.Pattern != "" ) lines.Add( on + ".Pattern = " + _code.Quote( part.Pattern ) + ";" );
		if ( part.HasPatternColour ) lines.Add( on + ".PatternColor = " + Colour( part.PatternColour ) + ";" );
		if ( part.PatternScale != 0f ) lines.Add( on + ".PatternScale = " + _code.Write( part.PatternScale ) + ";" );
		if ( part.HasPatternScroll ) lines.Add( on + ".PatternScroll = " + _code.Write( part.PatternScroll ) + ";" );
		if ( part.Motion != "" ) lines.Add( on + ".Motion = " + _code.Quote( part.Motion ) + ";" );
		if ( part.Speed != 0f ) lines.Add( on + ".Speed = " + _code.Write( part.Speed ) + ";" );
		if ( part.Bands != 0 ) lines.Add( on + ".Bands = " + part.Bands + ";" );
		if ( part.Palette != "" ) lines.Add( on + ".Palette = " + _code.Quote( part.Palette ) + ";" );
		if ( part.HasHidden && isPart ) lines.Add( on + ".Hidden = " + (part.Hidden ? "true" : "false") + ";" );
	}

	string Colour( Color c ) => _code.WriteColour( _code.HexOf( c.r, c.g, c.b ) );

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
