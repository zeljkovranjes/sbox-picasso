/// <summary>
/// Engine-free checks of the server rules: what a player may show and do (everyone, one player, timed, dependencies,
/// the host exempt), author filters, blocks by fingerprint and cosmetic category, and the pager's slots.
/// <see cref="Run"/> returns the failures.
/// </summary>
public static class PicassoServerRulesTests
{
	public static List<string> Run()
	{
		var failures = new List<string>();
		var now = 1000L * PicassoAdminDuration.TicksPerMinute;
		var rules = new PicassoServerRules();

		// Off for everyone: what needs it goes too, the host keeps it, and turning it on gives it back
		rules.SetOn( PicassoAdminCapability.Effects, false );
		if ( rules.Allows( PicassoAdminCapability.Scripts, "p", false, now ) ) failures.Add( "Scripts ran with effects off" );
		if ( !rules.Allows( PicassoAdminCapability.Scripts, "host", true, now ) ) failures.Add( "The host was held to the rules" );
		if ( rules.Refusal( PicassoAdminCapability.WeaponEffects, "p", false, now ).IndexOf( "effects on this server" ) < 0 ) failures.Add( "Weapon effects didn't say effects are off" );
		rules.SetOn( PicassoAdminCapability.Effects, true );
		if ( !rules.Allows( PicassoAdminCapability.Scripts, "p", false, now ) ) failures.Add( "Scripts stayed off after effects came back" );

		// One player, for ten minutes: others unaffected, and it ends by itself
		rules.Restrict( "p", "Pat", PicassoAdminCapability.Paint, PicassoAdminDuration.Until( PicassoAdminDuration.TenMinutes, now ), now );
		if ( rules.Allows( PicassoAdminCapability.Paint, "p", false, now ) ) failures.Add( "A restricted player kept their paint" );
		if ( !rules.Allows( PicassoAdminCapability.Paint, "q", false, now ) ) failures.Add( "Another player lost their paint" );
		var later = now + 11 * PicassoAdminDuration.TicksPerMinute;
		if ( !rules.Allows( PicassoAdminCapability.Paint, "p", false, later ) ) failures.Add( "A ten-minute restriction outlived its time" );
		if ( !rules.Prune( later ) || rules.Restrictions.Count != 0 ) failures.Add( "An ended restriction wasn't dropped" );

		// An author hidden for effects: their shares leave the workshop, copies anyone wears hide, their own effects too
		var filter = new PicassoAdminAuthorFilter();
		filter.Author = "a";
		filter.Kinds.Add( PicassoAdminItemKind.Effect );
		var copy = new PicassoAdminBlock();
		copy.Kind = PicassoAdminItemKind.Effect;
		copy.Key = "f00d";
		rules.FilterAuthor( filter, new List<PicassoAdminBlock> { copy } );
		if ( !rules.BlocksShare( PicassoAdminItemKind.Effect, "other", "a", now ) ) failures.Add( "A hidden author's share stayed listed" );
		if ( rules.BlocksShare( PicassoAdminItemKind.Outfit, "other", "a", now ) ) failures.Add( "An author hidden for effects lost their outfits" );
		if ( !rules.BlocksItem( PicassoAdminItemKind.Effect, "f00d", "q", false, now ) ) failures.Add( "A copy of a hidden author's effect showed on someone else" );
		if ( rules.Allows( PicassoAdminCapability.Effects, "a", false, now ) ) failures.Add( "A hidden author still showed their own effects" );
		rules.Unfilter( "a" );
		if ( rules.Blocks.Count != 0 || rules.BlocksItem( PicassoAdminItemKind.Effect, "f00d", "q", false, now ) ) failures.Add( "Lifting an author left their blocks" );

		// A cosmetic category blocks every cosmetic in it
		var category = new PicassoAdminBlock();
		category.Kind = PicassoAdminItemKind.CosmeticCategory;
		category.Key = "hat";
		rules.Block( category );
		if ( !rules.BlocksItem( PicassoAdminItemKind.Cosmetic, "models/citizen_clothes/hat/beanie/beanie.clothing", "q", false, now ) ) failures.Add( "A blocked category's cosmetic showed" );
		if ( rules.BlocksItem( PicassoAdminItemKind.Cosmetic, "models/citizen_clothes/shoes/boots/boots.clothing", "q", false, now ) ) failures.Add( "A cosmetic outside the blocked category hid" );

		// The pager: first, last, the current page and its neighbours, gaps between
		var slots = string.Join( " ", PicassoAdminPaging.Slots( 5, 10 ) );
		if ( slots != "0 -1 4 5 6 -1 9" ) failures.Add( "Pager slots for page 6 of 10 were " + slots );

		return failures;
	}
}
