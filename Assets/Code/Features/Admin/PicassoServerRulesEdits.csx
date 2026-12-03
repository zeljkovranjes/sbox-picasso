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

	/// <summary>Sets the cloud workshop this server uses ("" for the one this host keeps).</summary>
	public void SetCloudUrl( string url )
	{
		if ( !_system.IsHost ) return;
		var before = Rules.CloudUrl;
		Rules.CloudUrl = url ?? "";
		Rules.Tidy();
		if ( Rules.CloudUrl == before ) return;
		_system.Commit( "Set the cloud workshop", "workshop", Rules.CloudUrl == "" ? "kept by this server" : Rules.CloudUrl );
	}

	/// <summary>Sets the most shares the host-kept workshop keeps.</summary>
	public void SetWorkshopMost( int most )
	{
		if ( !_system.IsHost || Rules.WorkshopMost == most ) return;
		Rules.WorkshopMost = most;
		Rules.Tidy();
		_system.Commit( "Set the shares kept", "workshop", Rules.WorkshopMost + " shares" );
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

	// ---- Player models

	/// <summary>Sets where models may come from (<see cref="PicassoAdminModelRules"/> All, OnlyWorkshop, OnlyMounts, OnlyListed).</summary>
	public void SetModelMode( string mode )
	{
		if ( !_system.IsHost || !Rules.Models.SetMode( mode ) ) return;
		_system.Commit( "Set the models allowed", "everyone", PicassoAdminModelRules.ModeTitle( mode ) );
	}

	/// <summary>Lets players wear animal (<paramref name="birds"/> false) or bird models, or not.</summary>
	public void SetCreatures( bool birds, bool on )
	{
		if ( !_system.IsHost ) return;
		var models = Rules.Models;
		if ( (birds ? models.Birds : models.Animals) == on ) return;
		if ( birds ) models.Birds = on;
		else models.Animals = on;
		_system.Commit( (on ? "Turned on " : "Turned off ") + (birds ? "bird models" : "animal models"), "everyone", "" );
	}

	/// <summary>
	/// Turns <paramref name="key"/> of <paramref name="kind"/> (<see cref="PicassoAdminModelRule"/>) off for everyone:
	/// every player wearing it goes back to their own character at once. "" when done, else why not, in words.
	/// </summary>
	public string BanModel( string kind, string key, string title, string reason )
	{
		if ( !_system.IsHost ) return "Only the host can do this.";
		var rule = Rule( kind, key, title, reason );
		if ( rule is null ) return KeyRefusal( kind );
		if ( !Rules.Models.Ban( rule ) ) return "The list is full: turn something back on first.";
		_system.Commit( "Turned off " + PicassoAdminModelRule.KindTitle( kind ).ToLowerInvariant(), rule.Name, rule.Reason );
		return "";
	}

	/// <summary>Turns <paramref name="key"/> of <paramref name="kind"/> back on.</summary>
	public void UnbanModel( string kind, string key, string name )
	{
		if ( !_system.IsHost || !Rules.Models.Unban( kind, key ) ) return;
		_system.Commit( "Turned on " + PicassoAdminModelRule.KindTitle( kind ).ToLowerInvariant(), name, "" );
	}

	/// <summary>Lists <paramref name="key"/> of <paramref name="kind"/> as allowed (when only listed models are). "" when done, else why not.</summary>
	public string ListModel( string kind, string key, string title )
	{
		if ( !_system.IsHost ) return "Only the host can do this.";
		var rule = Rule( kind, key, title, "" );
		if ( rule is null ) return KeyRefusal( kind );
		if ( !Rules.Models.Allow( rule ) ) return "The list is full: take something off first.";
		_system.Commit( "Listed " + PicassoAdminModelRule.KindTitle( kind ).ToLowerInvariant(), rule.Name, "" );
		return "";
	}

	/// <summary>Takes <paramref name="key"/> of <paramref name="kind"/> off the allowed list.</summary>
	public void UnlistModel( string kind, string key, string name )
	{
		if ( !_system.IsHost || !Rules.Models.Unlist( kind, key ) ) return;
		_system.Commit( "Unlisted " + PicassoAdminModelRule.KindTitle( kind ).ToLowerInvariant(), name, "" );
	}

	PicassoAdminModelRule Rule( string kind, string key, string title, string reason )
	{
		var normal = PicassoAdminModelRule.Normal( kind, key );
		if ( normal == "" ) return null;
		var rule = new PicassoAdminModelRule();
		rule.Kind = kind;
		rule.Key = normal;
		rule.Title = title ?? "";
		rule.Reason = reason ?? "";
		rule.Since = _system.Now;
		return rule;
	}

	static string KeyRefusal( string kind ) => "That isn't valid here. " + PicassoAdminModelRule.KeyHint( kind ) + ".";

	// ---- The world editor

	/// <summary>Sets everyone's limit of <paramref name="kind"/> (<see cref="PicassoAdminSceneCaps"/>) in one scene; -1 lifts it.</summary>
	public void SetSceneCap( string kind, int value )
	{
		if ( !_system.IsHost || !Rules.SceneCaps.Set( kind, value, false ) ) return;
		_system.Commit( "Set the world editor limit", "everyone", PicassoAdminSceneCaps.Title( kind ) + ": " + PicassoAdminSceneCaps.Words( Rules.SceneCaps.Get( kind ) ) );
	}

	/// <summary>
	/// Sets <paramref name="player"/>'s own limit of <paramref name="kind"/>: a number, -1 Unlimited, or -2 to give
	/// them the server's again.
	/// </summary>
	public void SetSceneCapFor( string player, string name, string kind, int value )
	{
		if ( !_system.IsHost || !Rules.SetSceneCapFor( player, name, kind, value ) ) return;
		_system.Commit( "Set their world editor limit", name, PicassoAdminSceneCaps.Title( kind ) + ": " + PicassoAdminSceneCaps.Words( value ) );
	}

	/// <summary>Gives <paramref name="player"/> no limits in the world editor (<paramref name="unlimited"/>) or the server's again.</summary>
	public void SetSceneUnlimitedFor( string player, string name, bool unlimited )
	{
		if ( !_system.IsHost ) return;
		var changed = false;
		foreach ( var kind in PicassoAdminSceneCaps.Kinds() )
			if ( Rules.SetSceneCapFor( player, name, kind, unlimited ? PicassoAdminSceneCaps.Unlimited : PicassoAdminSceneCaps.Unset ) ) changed = true;
		if ( changed ) _system.Commit( unlimited ? "Gave unlimited world editor limits" : "Gave the server's world editor limits back", name, "" );
	}

	// ---- Set characters

	/// <summary>
	/// Sets a player's character (<paramref name="player"/> their Steam id and <paramref name="connection"/> their
	/// connection id; both "" for everyone but the host): <paramref name="model"/> to wear (null: their own) and the
	/// parts of their appearance <paramref name="parts"/> marks (look, cosmetics, paint, effects) as
	/// <paramref name="texts"/> ("" clears that part). It lasts until they leave or it is reverted, and replaces what
	/// was set on them before. "" when done, else why not, in words.
	/// </summary>
	public string Force( string player, string connection, string name, string reason, PicassoAdminModelPick model, bool[] parts, string[] texts )
	{
		if ( !_system.IsHost ) return "Only the host can do this.";
		var force = new PicassoAdminForce();
		force.Player = player ?? "";
		force.Connection = force.Player == "" ? "" : connection ?? "";
		force.Name = force.Player == "" ? "Everyone" : name ?? "";
		force.Reason = reason ?? "";
		force.By = Connection.Local is not null ? Connection.Local.DisplayName ?? "" : "";
		force.Since = _system.Now;
		if ( model is not null )
		{
			force.ModelSource = model.Source ?? "";
			force.ModelIdent = model.Ident ?? "";
			force.ModelPath = model.Model ?? "";
			force.ModelKind = model.Kind ?? "";
			force.ModelTitle = model.Name;
			if ( !force.ModelValid() ) return "That model can't be set: use a package ident (org.name) or a model path.";
		}
		for ( int i = 0; i < 4; i++ ) force.Set( i, parts is not null && i < parts.Length && parts[i] );
		if ( !force.Any ) return "Pick a model or a part of their appearance to set.";
		if ( !_system.SetForce( force, texts ) ) return "Too many characters are set: revert one first.";
		_system.CommitForces( "Set the character of", force.Name, force.Summary() + (force.Reason != "" ? ": " + force.Reason : "") );
		return "";
	}

	/// <summary>Gives <paramref name="player"/> ("" everyone) their own character back.</summary>
	public void Revert( string player, string name )
	{
		if ( !_system.RemoveForce( player ?? "" ) ) return;
		_system.CommitForces( "Gave back the character of", (player ?? "") == "" ? "everyone" : name, "" );
	}

	/// <summary>Gives every player their own character back.</summary>
	public void RevertAll()
	{
		if ( !_system.IsHost || _system.Forces.Players.Count == 0 ) return;
		var players = new List<string>();
		foreach ( var force in _system.Forces.Players ) players.Add( force.Player );
		foreach ( var player in players ) _system.RemoveForce( player );
		_system.CommitForces( "Gave every character back", "everyone", players.Count + " set" );
	}
}
