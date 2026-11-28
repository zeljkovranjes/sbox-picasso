/// <summary>
/// Engine-free checks of free placement (<see cref="PicassoCosmetic.Free"/>): its limits are the same for every part
/// (<see cref="PicassoCosmeticRules.BoundFree"/>: past auto-fit's band, never absurd), it counts as an edit of an avatar
/// item, and appearance code carries it (<c>.Free()</c> written and read back). <see cref="Run"/> returns the failures.
/// </summary>
public static class PicassoCosmeticFreeTests
{
	const string Beanie = "models/citizen_clothes/hat/beanie/beanie.clothing";

	public static List<string> Run()
	{
		var failures = new List<string>();
		var rules = new PicassoCosmeticRules();

		if ( new PicassoCosmetic().Free ) failures.Add( "A new cosmetic was placed freely: auto-fit is the default" );

		// Free limits: past auto-fit's own (scale 1.35, a few inches) but bounded
		var hat = new PicassoCosmetic();
		hat.Free = true;
		hat.Up = -10f;
		hat.Scale = 2.5f;
		rules.BoundFree( hat );
		if ( hat.Up != -10f || hat.Scale != 2.5f ) failures.Add( $"Free placement was held to auto-fit's limits: up {hat.Up}, scale {hat.Scale}" );
		hat.Forward = 500f;
		hat.Left = float.NaN;
		hat.Scale = 100f;
		hat.Yaw = 400f;
		rules.BoundFree( hat );
		if ( hat.Forward > 24f || hat.Left != 0f || hat.Scale > 4f || hat.Yaw > 180f ) failures.Add( $"Free placement let it go absurd: forward {hat.Forward}, left {hat.Left}, scale {hat.Scale}, yaw {hat.Yaw}" );
		hat.Scale = 0.001f;
		rules.BoundFree( hat );
		if ( hat.Scale < 0.2f ) failures.Add( $"Free placement let it shrink to {hat.Scale}" );

		var avatar = new PicassoCosmetic();
		avatar.Item = Beanie;
		avatar.Avatar = true;
		if ( PicassoAvatarClothes.IsEdited( avatar ) ) failures.Add( "An untouched avatar item counted as edited" );
		avatar.Free = true;
		if ( !PicassoAvatarClothes.IsEdited( avatar ) ) failures.Add( "An avatar item placed freely didn't count as edited" );

		// Appearance code: written as .Free() on its Wear, read back as free; one without stays auto-fitted
		var appearance = new PicassoAppearance();
		var free = new PicassoCosmetic();
		free.Item = Beanie;
		free.Free = true;
		free.Up = 1.5f;
		appearance.Outfit.Cosmetics.Add( free );
		var fitted = new PicassoCosmetic();
		fitted.Item = Beanie;
		appearance.Outfit.Cosmetics.Add( fitted );
		var code = new PicassoAppearanceWriter().Write( appearance, null );
		if ( code.IndexOf( ").Free();" ) < 0 ) failures.Add( $"A free cosmetic wasn't written with .Free():\n{code}" );
		var result = new PicassoAppearanceReader().Read( code, null );
		if ( !result.IsGood ) failures.Add( $"Code with .Free() doesn't read: {result.FirstError()}\n{code}" );
		else
		{
			var worn = result.Appearance.Outfit.Cosmetics;
			if ( worn.Count != 2 || !worn[0].Free || worn[0].Up != 1.5f || worn[1].Free ) failures.Add( $"Free didn't read back as written:\n{code}" );
		}
		if ( new PicassoAppearanceReader().Read( "var hat = Wear( \"" + Beanie + "\" ).Free( 1 );", null ).IsGood ) failures.Add( ".Free( 1 ) read: it takes nothing" );

		return failures;
	}
}
