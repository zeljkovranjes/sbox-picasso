/// <summary>
/// Every weapon's chosen skin, or Original (as made). A skin you deleted since comes back from the loadout; a weapon or
/// skin the server blocks is left as it is and named in the note.
/// </summary>
public sealed class PicassoLoadoutWeaponsPart : PicassoLoadoutPart
{
	public override string Key() => "weapons";
	public override string Title() => "Weapons";
	public override string Icon() => "/ui/badges/weapons.svg";
	public override int Order() => 50;
	public override string Capability() => PicassoAdminCapability.WeaponSkins;

	public override string Export( Scene scene )
	{
		var weapons = scene.GetSystem<PicassoWeaponSystem>();
		var list = new List<PicassoLoadoutWeapon>();
		if ( weapons is null ) return Json.Serialize( list );
		foreach ( var key in weapons.KnownWeapons() )
		{
			var active = weapons.ActiveSkin( key );
			if ( active < 0 && weapons.SkinCount( key ) == 0 ) continue;
			var weapon = new PicassoLoadoutWeapon();
			weapon.Weapon = key;
			weapon.Original = active < 0;
			if ( active >= 0 ) weapon.Skin = weapons.ExportSkin( key, active );
			// A skin too big to share can't be kept: as made
			if ( active >= 0 && weapon.Skin == "" ) weapon.Original = true;
			list.Add( weapon );
		}
		return Json.Serialize( list );
	}

	public override string Apply( Scene scene, string text )
	{
		var weapons = scene.GetSystem<PicassoWeaponSystem>();
		if ( weapons is null ) return "";
		var rules = scene.GetSystem<PicassoServerRulesSystem>();
		var left = new List<string>();
		var why = "";
		foreach ( var weapon in Read( text ) )
		{
			var key = weapon.Weapon ?? "";
			if ( key == "" ) continue;
			if ( weapon.Original )
			{
				if ( weapons.ActiveSkin( key ) >= 0 ) weapons.UseSkin( key, -1 );
				continue;
			}

			var refusal = rules is null ? "" : rules.ItemRefusal( PicassoAdminItemKind.Weapon, key, Connection.Local ) ?? "";
			if ( refusal == "" && rules is not null ) refusal = rules.ItemRefusal( PicassoAdminItemKind.WeaponSkin, PicassoFingerprint.Of( SourceOf( weapon.Skin ) ), Connection.Local ) ?? "";
			if ( refusal != "" )
			{
				left.Add( weapons.WeaponName( key ) );
				why = refusal;
				continue;
			}

			// The same code already kept is reused (whatever its name); else it is added
			var index = weapons.ImportSkin( weapon.Skin ?? "" );
			if ( index < 0 )
			{
				left.Add( weapons.WeaponName( key ) );
				if ( why == "" ) why = "no room for another skin";
				continue;
			}
			if ( weapons.ActiveSkin( key ) != index ) weapons.UseSkin( key, index );
		}
		return left.Count == 0 ? "" : $"Weapon skins left out: {string.Join( ", ", left )} ({why}).";
	}

	public override string Describe( string text )
	{
		var skinned = 0;
		foreach ( var weapon in Read( text ) )
			if ( !weapon.Original ) skinned++;
		return skinned == 0 ? "Original weapons" : skinned == 1 ? "1 weapon skin" : $"{skinned} weapon skins";
	}

	static List<PicassoLoadoutWeapon> Read( string text )
	{
		if ( string.IsNullOrWhiteSpace( text ) ) return new List<PicassoLoadoutWeapon>();
		try
		{
			var list = Json.Deserialize<List<PicassoLoadoutWeapon>>( text );
			if ( list is not null ) return list;
		}
		catch ( Exception e )
		{
			Log.Warning( $"Picasso loadouts: couldn't read weapons: {e.Message}" );
		}
		return new List<PicassoLoadoutWeapon>();
	}

	static string SourceOf( string share )
	{
		if ( string.IsNullOrWhiteSpace( share ) ) return "";
		try
		{
			var skin = Json.Deserialize<PicassoItemSkinShare>( share );
			return skin is null ? "" : skin.Source ?? "";
		}
		catch ( Exception )
		{
			return "";
		}
	}
}
