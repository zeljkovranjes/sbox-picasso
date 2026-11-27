/// <summary>
/// Appearance as code: opens the shared IDE in the Picasso menu (opening the menu when it is closed) with what you wear
/// written as appearance code, or an outfit's. Edits show on your character as you type (a try-on that saves nothing);
/// Save keeps them, Go back or Escape puts back exactly what you wore. See <see cref="PicassoAppearanceCodeSession"/>
/// and <see cref="PicassoAppearanceCodePanel"/>.
/// </summary>
public sealed class PicassoAppearanceCodeSystem : GameObjectSystem
{
	public PicassoAppearanceCodeSystem( Scene scene ) : base( scene )
	{
	}

	/// <summary>
	/// Opens what you wear now as code, at <paramref name="focus"/>: "" (the top), "look", "cosmetics", "paint",
	/// "effects" or "weapons". Save keeps it as what you wear (and the weapons' skins).
	/// </summary>
	public void Open( string focus )
	{
		var menu = Scene.GetSystem<PicassoMenuSystem>().OpenMenu();
		if ( menu is not null ) menu.OpenCode( null, focus ?? "" );
	}

	/// <summary>
	/// Opens <paramref name="outfit"/> (a workshop fork, or one of your outfits) as code, shown on you as a try-on.
	/// Save keeps it among this character's outfits (in place of the one opened, when it is yours) and wears it.
	/// </summary>
	public void OpenOutfit( PicassoOutfit outfit )
	{
		if ( outfit is null ) return;
		var menu = Scene.GetSystem<PicassoMenuSystem>().OpenMenu();
		if ( menu is not null ) menu.OpenCode( outfit, "" );
	}
}
