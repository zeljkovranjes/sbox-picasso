/// <summary>
/// The host's changes to the server rules, each saved, sent to everyone at once and written to the admin log. Every
/// change is reversible: taking something away never touches a player's data, and giving it back shows it again. Does
/// nothing on a machine that isn't hosting.
/// </summary>
public sealed class PicassoServerRulesEdits
{
	PicassoServerRulesSystem _system;

	public PicassoServerRulesEdits( PicassoServerRulesSystem system )
	{
		_system = system;
	}

	PicassoServerRules Rules => _system.Rules;

	// ---- What everyone may do

	/// <summary>Turns <paramref name="what"/> (<see cref="PicassoAdminCapability"/>) on or off for everyone.</summary>
	public void SetOn( string what, bool on )
	{
		if ( !_system.IsHost || !Rules.SetOn( what, on ) ) return;
		_system.Commit( (on ? "Turned on " : "Turned off ") + PicassoAdminCapability.Noun( what ), "everyone", "" );
	}

	/// <summary>Sets the effects budget level (<see cref="PicassoAdminBudget"/> Low, Normal, High, Custom).</summary>
	public void SetBudget( string level )
	{
		if ( !_system.IsHost || Rules.Budget == level ) return;
		Rules.Budget = level;
		Rules.Tidy();
		_system.Commit( "Set the effects budget", "everyone", Rules.Budget + ": " + Rules.BudgetNow().Words() );
	}

	/// <summary>Sets a custom budget's numbers (held within the most).</summary>
	public void SetCustomBudget( int layers, int lights, int sprites )
	{
		if ( !_system.IsHost ) return;
		Rules.Layers = layers;
		Rules.Lights = lights;
		Rules.Sprites = sprites;
		Rules.Tidy();
		_system.Commit( "Set the custom effects budget", "everyone", Rules.BudgetNow().Words() );
	}

	/// <summary>Sets the longest script that runs, in KB (2 to 16).</summary>
	public void SetScriptKb( int kb )
	{
		if ( !_system.IsHost || Rules.ScriptKb == kb ) return;
		Rules.ScriptKb = kb;
		Rules.Tidy();
		_system.Commit( "Set the longest script", "everyone", Rules.ScriptKb + " KB" );
	}

	/// <summary>Sets how many shares each player may publish per so many minutes.</summary>
	public void SetPublishRate( int limit, int minutes )
	{
		if ( !_system.IsHost ) return;
		Rules.PublishLimit = limit;
		Rules.PublishMinutes = minutes;
		Rules.Tidy();
		_system.Commit( "Set the publishing rate", "everyone", Rules.PublishLimit + " per " + Rules.PublishMinutes + " min" );
	}

	/// <summary>Sets how many reports hold a share back.</summary>
	public void SetReportsToUnlist( int reports )
	{
		if ( !_system.IsHost || Rules.ReportsToUnlist == reports ) return;
		Rules.ReportsToUnlist = reports;
		Rules.Tidy();
		_system.Commit( "Set reports to hold a share", "workshop", Rules.ReportsToUnlist + " reports" );
	}

	/// <summary>Sets the hours a held share waits before it is deleted (0: never).</summary>
	public void SetHeldHours( int hours )
	{
		if ( !_system.IsHost || Rules.HeldHours == hours ) return;
		Rules.HeldHours = hours;
		Rules.Tidy();
		_system.Commit( "Set auto-delete of held shares", "workshop", Rules.HeldHours == 0 ? "never" : "after " + Rules.HeldHours + " h" );
	}

	// ---- One player

	/// <summary>Takes <paramref name="what"/> from the player for <paramref name="duration"/> (<see cref="PicassoAdminDuration"/>).</summary>
	public void Restrict( string player, string name, string what, string duration )
	{
		if ( !_system.IsHost ) return;
		var now = _system.Now;
		if ( !Rules.Restrict( player, name, what, PicassoAdminDuration.Until( duration, now ), now ) ) return;
		_system.Commit( "Turned off " + PicassoAdminCapability.Noun( what ), name, PicassoAdminDuration.Title( duration ) );
	}

	/// <summary>Takes every appearance capability from the player: others see them as they come.</summary>
	public void ResetLook( string player, string name, string duration )
	{
		if ( !_system.IsHost ) return;
		var now = _system.Now;
		var until = PicassoAdminDuration.Until( duration, now );
		for ( int i = 0; i < PicassoAdminCapability.AppearanceCount; i++ )
			Rules.Restrict( player, name, PicassoAdminCapability.AppearanceAt( i ), until, now );
		_system.Commit( "Reset the look shown to others", name, PicassoAdminDuration.Title( duration ) );
	}

	/// <summary>Gives <paramref name="what"/> back to the player.</summary>
	public void Lift( string player, string name, string what )
	{
		if ( !_system.IsHost || !Rules.Lift( player, what ) ) return;
		_system.Commit( "Gave back " + PicassoAdminCapability.Noun( what ), name, "" );
	}

	/// <summary>Gives the player everything back.</summary>
	public void LiftAll( string player, string name )
	{
		if ( !_system.IsHost || Rules.LiftAll( player ) == 0 ) return;
		_system.Commit( "Gave everything back", name, "" );
	}

	// ---- Things

	/// <summary>
	/// Forbids <paramref name="key"/> of <paramref name="kind"/> (<see cref="PicassoAdminItemKind"/>) for
	/// <paramref name="player"/> ("" everyone) for <paramref name="duration"/>.
	/// </summary>
	public void BlockItem( string kind, string key, string name, string author, string player, string playerName, string duration )
	{
		if ( !_system.IsHost ) return;
		var now = _system.Now;
		var block = new PicassoAdminBlock();
		block.Kind = kind;
		block.Key = key;
		block.Name = name;
		block.Author = author ?? "";
		block.Player = player ?? "";
		block.Since = now;
		block.Until = PicassoAdminDuration.Until( duration, now );
		if ( !Rules.Block( block ) ) return;
		var whom = block.Player == "" ? "for everyone" : "for " + playerName;
		_system.Commit( "Blocked " + PicassoAdminItemKind.Title( kind ).ToLowerInvariant(), name, whom + ", " + PicassoAdminDuration.Title( duration ) );
	}

	/// <summary>Lifts the block on <paramref name="key"/> of <paramref name="kind"/> for <paramref name="player"/> ("" everyone).</summary>
	public void UnblockItem( string kind, string key, string player, string name )
	{
		if ( !_system.IsHost || !Rules.Unblock( kind, key, player ?? "" ) ) return;
		_system.Commit( "Unblocked " + PicassoAdminItemKind.Title( kind ).ToLowerInvariant(), name, "" );
	}

	/// <summary>
	/// Hides and forbids the author's work of <paramref name="kinds"/> (empty: every kind) for
	/// <paramref name="duration"/>: their shares leave the workshop, copies anyone wears hide (<paramref name="copies"/>:
	/// a block per share of theirs, by fingerprint, from <see cref="PicassoAdminWorkshop.HideAuthor"/>), they can't
	/// publish them, and what they wear of them hides.
	/// </summary>
	public void FilterAuthor( string author, string name, List<string> kinds, string duration, List<PicassoAdminBlock> copies )
	{
		if ( !_system.IsHost || string.IsNullOrEmpty( author ) ) return;
		var now = _system.Now;
		var filter = new PicassoAdminAuthorFilter();
		filter.Author = author;
		filter.AuthorName = name;
		filter.Kinds = kinds ?? new List<string>();
		filter.Since = now;
		filter.Until = PicassoAdminDuration.Until( duration, now );
		foreach ( var copy in copies ) copy.Since = now;
		if ( !Rules.FilterAuthor( filter, copies ) ) return;

		var what = filter.Kinds.Count == 0 ? "everything" : string.Join( ", ", filter.Kinds );
		_system.Commit( "Hid an author's work", name, what + ", " + PicassoAdminDuration.Title( duration ) );
	}

	/// <summary>Lifts the filter on the author and the blocks it made.</summary>
	public void Unfilter( string author, string name )
	{
		if ( !_system.IsHost || !Rules.Unfilter( author ) ) return;
		_system.Commit( "Showed an author's work again", name, "" );
	}
}
