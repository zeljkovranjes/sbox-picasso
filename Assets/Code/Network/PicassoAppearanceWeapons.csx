/// <summary>
/// The network's line to the weapons feature (weapon and cosmetic skins, their finishes and effects): the one place the
/// network names <c>PicassoWeaponSystem</c>.
/// </summary>
public sealed class PicassoAppearanceWeapons
{
	/// <summary>Your skins in use as one string to send ("" for none); asked every couple of seconds, sent only when it changed.</summary>
	public string Export( Scene scene )
	{
		var weapons = scene.GetSystem<PicassoWeaponSystem>();
		return weapons is null ? "" : weapons.ExportAll();
	}

	/// <summary>Shows another player's skins (<paramref name="json"/> from their <see cref="Export"/>; "" for none) on what <paramref name="player"/> holds.</summary>
	public void ShowOn( Scene scene, GameObject player, string json )
	{
		var weapons = scene.GetSystem<PicassoWeaponSystem>();
		if ( weapons is not null && player is not null ) weapons.ShowOn( player, json ?? "" );
	}

	/// <summary>Forgets <paramref name="player"/>'s skins (they left).</summary>
	public void Forget( Scene scene, GameObject player )
	{
		var weapons = scene.GetSystem<PicassoWeaponSystem>();
		if ( weapons is not null && player is not null ) weapons.Forget( player );
	}
}
