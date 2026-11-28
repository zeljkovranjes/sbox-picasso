/// <summary>
/// "Reset to original" for a worn cosmetic and for your character, each one step with an Undo toast. It reaches over
/// several features, so it lives here: the Dresser's cosmetics, the weapon system's skin library (a cosmetic's skins
/// are kept there by its clothing path), Customize's look and the body's paint.
/// - A cosmetic: its colour and finish, its parts' own colours, the skin in use (your skins stay) and its paint go.
/// - Your character: Customize's look goes back to the model's default and the body's paint comes off.
/// </summary>
public static class PicassoOriginals
{
	/// <summary>Whether the cosmetic you wear at <paramref name="index"/> is changed from how it was made in any way a reset clears.</summary>
	public static bool CosmeticChanged( Scene scene, int index )
	{
		var dresser = scene.GetSystem<PicassoDresserSystem>();
		if ( dresser is null || index < 0 || index >= dresser.Cosmetics.Worn.Count ) return false;
		var worn = dresser.Cosmetics.Worn[index];
		var weapons = scene.GetSystem<PicassoWeaponSystem>();
		var skin = weapons is null ? -1 : weapons.ActiveSkin( worn.Item ?? "" );
		return skin >= 0 || (worn.PaintCode ?? "") != "" || worn.Parts.Count > 0 || Json.Serialize( worn.Paint ) != Json.Serialize( new PicassoPaint() );
	}

	/// <summary>Resets the cosmetic you wear at <paramref name="index"/> to how it was made; the toast shows on <paramref name="toastOn"/>'s page.</summary>
	public static void ResetCosmetic( Scene scene, int index, Sandbox.UI.Panel toastOn )
	{
		var dresser = scene.GetSystem<PicassoDresserSystem>();
		if ( dresser is null || index < 0 || index >= dresser.Cosmetics.Worn.Count ) return;
		var worn = dresser.Cosmetics.Worn[index];
		var item = worn.Item ?? "";
		var was = Json.Serialize( worn );
		var weapons = scene.GetSystem<PicassoWeaponSystem>();
		var skin = weapons is null ? -1 : weapons.ActiveSkin( item );

		worn.Paint = new PicassoPaint();
		worn.Parts = new List<PicassoPaint>();
		worn.PaintCode = "";
		if ( skin >= 0 ) weapons.UseSkin( item, -1 );
		dresser.Save();

		System.Action undo = () =>
		{
			var list = dresser.Cosmetics.Worn;
			if ( index >= list.Count || (list[index].Item ?? "") != item ) return;
			list[index] = Json.Deserialize<PicassoCosmetic>( was );
			if ( skin >= 0 ) weapons.UseSkin( item, skin );
			dresser.Save();
		};
		var title = dresser.Catalog.Find( item )?.Title ?? "Cosmetic";
		PicassoToasts.Show( toastOn, title + " reset to original", "info", "Undo", undo );
	}

	/// <summary>Whether your character differs from its model's default look, or has body paint.</summary>
	public static bool CharacterChanged( Scene scene )
	{
		var looks = scene.GetSystem<PicassoLookSystem>();
		var paint = scene.GetSystem<PicassoBodyPaintSystem>();
		var look = looks is not null && Json.Serialize( looks.Look ) != Json.Serialize( new PicassoLook() );
		return look || (paint is not null && paint.HasPaint);
	}

	/// <summary>Resets your character to its model's default look and takes its body paint off, one step with Undo.</summary>
	public static void ResetCharacter( Scene scene, Sandbox.UI.Panel toastOn )
	{
		var looks = scene.GetSystem<PicassoLookSystem>();
		var paint = scene.GetSystem<PicassoBodyPaintSystem>();
		if ( looks is null || paint is null ) return;
		var look = Json.Serialize( looks.Look );
		var painted = paint.HasPaint ? paint.Snapshot() : "";

		looks.Reset();
		if ( painted != "" ) paint.Import( "" );

		System.Action undo = () =>
		{
			looks.Wear( Json.Deserialize<PicassoLook>( look ) );
			if ( painted != "" ) paint.RestoreSnapshot( painted );
		};
		PicassoToasts.Show( toastOn, "Character reset to original", "info", "Undo", undo );
	}
}
