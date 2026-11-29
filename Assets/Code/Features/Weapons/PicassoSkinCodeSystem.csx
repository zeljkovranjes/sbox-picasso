/// <summary>
/// A weapon skin as code: opens one skin of an item in the menu's code window (opening the menu when it is closed),
/// the effects IDE on the skin's code (see <see cref="PicassoSkinCodePanel"/>). Edits show on the item as you type;
/// Save keeps them in the skin; Go back or Escape puts the skin back as last saved.
/// </summary>
public sealed class PicassoSkinCodeSystem : GameObjectSystem
{
	/// <summary>The name a skin made for editing gets when the original is in use, before its number.</summary>
	const string NewSkinName = "Skin ";

	public PicassoSkinCodeSystem( Scene scene ) : base( scene )
	{
	}

	/// <summary>Opens skin <paramref name="skin"/> of item <paramref name="key"/> (a weapon's world model, or a cosmetic's clothing path) as code.</summary>
	public void Open( string key, int skin )
	{
		if ( string.IsNullOrEmpty( key ) ) return;
		var weapons = Scene.GetSystem<PicassoWeaponSystem>();
		if ( weapons is null || skin < 0 || skin >= weapons.SkinCount( key ) ) return;
		var menu = Scene.GetSystem<PicassoMenuSystem>().OpenMenu();
		if ( menu is not null ) menu.OpenSkinCode( key, skin );
	}

	/// <summary>
	/// Opens the skin in use on <paramref name="key"/> as code, making a new skin (and using it) when the original is
	/// in use; false when there is no room for one.
	/// </summary>
	public bool OpenInUse( string key )
	{
		if ( string.IsNullOrEmpty( key ) ) return false;
		var weapons = Scene.GetSystem<PicassoWeaponSystem>();
		if ( weapons is null ) return false;
		var skin = weapons.SkinForEdit( key, NewSkinName + (weapons.SkinCount( key ) + 1) );
		if ( skin < 0 ) return false;
		Open( key, skin );
		return true;
	}
}
