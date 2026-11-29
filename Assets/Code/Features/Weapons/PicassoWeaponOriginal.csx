/// <summary>
/// "Original": a weapon (or a cosmetic's skins) shown as it comes, no skin, effects or paint, your skins all kept;
/// only which skin is in use changes (saved, and sent to other players like any skin choice). A toast's Undo puts the
/// skin that was in use back.
/// </summary>
public static class PicassoWeaponOriginal
{
	/// <summary>The picture of the plain model, for a card (the model's own thumbnail).</summary>
	public static string Picture( string key ) => "thumb:" + (key ?? "");

	/// <summary>Wears <paramref name="key"/>'s item as it comes (the original); the toast (with Undo) shows on <paramref name="toastOn"/>'s page.</summary>
	public static void Use( PicassoWeaponSystem weapons, string key, Sandbox.UI.Panel toastOn )
	{
		if ( weapons is null || string.IsNullOrEmpty( key ) ) return;
		var was = weapons.ActiveSkin( key );
		var name = weapons.WeaponName( key );
		if ( was < 0 )
		{
			PicassoToasts.Show( toastOn, name + " is already the original", "info", "", null );
			return;
		}
		weapons.UseSkin( key, -1 );
		System.Action undo = () => weapons.UseSkin( key, was );
		PicassoToasts.Show( toastOn, name + " is the original again", "info", "Undo", undo );
	}
}
