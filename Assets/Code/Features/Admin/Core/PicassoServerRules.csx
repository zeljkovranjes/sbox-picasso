/// <summary>
/// What a host lets players do on their server, kept on the host's machine and synced to everyone as JSON:
/// - capabilities turned off for everyone (<see cref="Off"/>), and for one player for a while or until lifted
///   (<see cref="Restrictions"/>);
/// - the effects budget, the longest script that runs, the publishing rate and the workshop's report thresholds;
/// - things forbidden one by one (<see cref="Blocks"/>: a share and every copy by fingerprint, a cosmetic, a category,
///   skins on a weapon) and authors whose work hides (<see cref="Authors"/>).
/// These are overlays on what is shown and allowed: nobody's own data is ever changed, so everything comes back when
/// the host allows it again, and on another server. The host is never held to them. Plain data and its rules.
/// </summary>
public sealed class PicassoServerRules
{
	public const int MostRestrictions = 500;
	public const int MostBlocks = 300;
	public const int MostAuthors = 100;
	public const int MostName = 32;
	public const int LeastScriptKb = 2;
	public const int MostScriptKb = 16;
	public const int MostPublishLimit = 50;
	public const int MostPublishMinutes = 60;
	public const int MostReports = 50;
	public const int MostHeldHours = 720;
	public const int LeastWorkshopMost = 100;
	public const int MostWorkshopMost = 10000;
	public const int MostCloudUrl = 200;
	public const int MostSceneOverrides = 200;

	/// <summary>Capabilities turned off for everyone but the host.</summary>
	public List<string> Off { get; set; } = new List<string>();

	/// <summary>The effects budget each player shows (<see cref="PicassoAdminBudget"/> level), and a custom one's numbers.</summary>
	public string Budget { get; set; } = PicassoAdminBudget.Normal;
	public int Layers { get; set; } = PicassoAdminBudget.NormalLayers;
	public int Lights { get; set; } = PicassoAdminBudget.NormalLights;
	public int Sprites { get; set; } = PicassoAdminBudget.NormalSprites;

	/// <summary>The longest effect script that runs, in KB (2 to 16); a longer one shows what it built, nothing runs.</summary>
	public int ScriptKb { get; set; } = MostScriptKb;

	/// <summary>How many shares each player may publish per <see cref="PublishMinutes"/>.</summary>
	public int PublishLimit { get; set; } = 3;
	public int PublishMinutes { get; set; } = 10;

	/// <summary>How many players must report a share before the workshop holds it back (the workshop's 5 by default).</summary>
	public int ReportsToUnlist { get; set; } = 5;

	/// <summary>Hours a held share waits before it is deleted; 0 never deletes (the workshop's 24 by default).</summary>
	public int HeldHours { get; set; } = 24;

	/// <summary>
	/// The cloud workshop this server uses (synced to everyone with the rules): Picasso's shared one by default; "" for
	/// the workshop this host keeps itself.
	/// </summary>
	public string CloudUrl { get; set; } = "https://api.chomnr.com/sbox/picasso";

	/// <summary>The most shares the host-kept workshop keeps (the oldest go first).</summary>
	public int WorkshopMost { get; set; } = 2000;

	public List<PicassoAdminRestriction> Restrictions { get; set; } = new List<PicassoAdminRestriction>();
	public List<PicassoAdminBlock> Blocks { get; set; } = new List<PicassoAdminBlock>();
	public List<PicassoAdminAuthorFilter> Authors { get; set; } = new List<PicassoAdminAuthorFilter>();

	/// <summary>Which player models may be worn here (sources, animals and birds, what is turned off).</summary>
	public PicassoAdminModelRules Models { get; set; } = new PicassoAdminModelRules();

	/// <summary>How much each player but the host may put in a scene with the world editor.</summary>
	public PicassoAdminSceneCaps SceneCaps { get; set; } = new PicassoAdminSceneCaps();

	/// <summary>Players with their own world editor limits.</summary>
	public List<PicassoAdminSceneOverride> SceneOverrides { get; set; } = new List<PicassoAdminSceneOverride>();

	/// <summary>
	/// <paramref name="player"/>'s limit of <paramref name="kind"/> (<see cref="PicassoAdminSceneCaps"/>) in one scene:
	/// their own when the host set one, else the server's; <see cref="PicassoAdminSceneCaps.Unlimited"/> for the host.
	/// </summary>
	public int SceneCap( string kind, string player, bool isHost )
	{
		if ( isHost ) return PicassoAdminSceneCaps.Unlimited;
		var own = SceneOverrideOf( player );
		var value = own is null ? PicassoAdminSceneCaps.Unset : own.Caps.Get( kind );
		return value != PicassoAdminSceneCaps.Unset ? value : SceneCaps.Get( kind );
	}

	/// <summary>The host's own limits for <paramref name="player"/>, or null.</summary>
	public PicassoAdminSceneOverride SceneOverrideOf( string player )
	{
		foreach ( var own in SceneOverrides )
			if ( own.Player == player ) return own;
		return null;
	}

	/// <summary>
	/// Sets <paramref name="player"/>'s own limit of <paramref name="kind"/> (<see cref="PicassoAdminSceneCaps.Unset"/>
	/// gives them the server's again; an override with nothing left goes); false when nothing changed or the list is full.
	/// </summary>
	public bool SetSceneCapFor( string player, string name, string kind, int value )
	{
		if ( string.IsNullOrEmpty( player ) ) return false;
		var own = SceneOverrideOf( player );
		if ( own is null )
		{
			if ( value == PicassoAdminSceneCaps.Unset || SceneOverrides.Count >= MostSceneOverrides ) return false;
			own = new PicassoAdminSceneOverride();
			own.Player = player;
			SceneOverrides.Add( own );
		}
		own.PlayerName = Cut( name );
		var changed = own.Caps.Set( kind, value, true );
		if ( own.Caps.IsBlank() ) SceneOverrides.Remove( own );
		return changed;
	}

	// ---- Asking

	/// <summary>Whether <paramref name="what"/> (and what it needs) is on for everyone.</summary>
	public bool IsOn( string what )
	{
		if ( Off.Contains( what ) ) return false;
		var needs = PicassoAdminCapability.Needs( what );
		if ( needs != "" && !IsOn( needs ) ) return false;
		var also = PicassoAdminCapability.AlsoNeeds( what );
		return also == "" || IsOn( also );
	}

	/// <summary>
	/// Whether <paramref name="player"/> (Steam id) may do or show <paramref name="what"/> at <paramref name="now"/>
	/// (UTC ticks): on for everyone, not taken from them, not hidden as an author. The host always may.
	/// </summary>
	public bool Allows( string what, string player, bool isHost, long now )
	{
		if ( isHost ) return true;
		if ( !IsOn( what ) ) return false;
		return Withheld( what, player, now ) == "";
	}

	/// <summary>Why <paramref name="player"/> may not do or show <paramref name="what"/>, in words; "" when they may.</summary>
	public string Refusal( string what, string player, bool isHost, long now )
	{
		if ( isHost ) return "";
		var off = FirstOff( what );
		if ( off != "" ) return "The host turned off " + PicassoAdminCapability.Noun( off ) + " on this server.";

		var withheld = Withheld( what, player, now );
		if ( withheld == "" ) return "";

		var restriction = RestrictionOf( player, withheld, now );
		if ( restriction is not null )
			return "The host turned off your " + PicassoAdminCapability.Noun( withheld ) + " here (" + PicassoAdminDuration.Left( restriction.Until, now ) + ").";
		var author = AuthorOf( player, now );
		var left = author is not null ? PicassoAdminDuration.Left( author.Until, now ) : "until lifted";
		return "The host hides your " + PicassoAdminCapability.Noun( withheld ) + " on this server (" + left + ").";
	}

	// The first capability of what and what it needs that is off for everyone; "" for none
	string FirstOff( string what )
	{
		if ( Off.Contains( what ) ) return what;
		var needs = PicassoAdminCapability.Needs( what );
		if ( needs != "" )
		{
			var off = FirstOff( needs );
			if ( off != "" ) return off;
		}
		var also = PicassoAdminCapability.AlsoNeeds( what );
		return also == "" ? "" : FirstOff( also );
	}

	// The first capability of what and what it needs taken from the player (a restriction or an author filter); ""
	// for none
	string Withheld( string what, string player, long now )
	{
		if ( RestrictionOf( player, what, now ) is not null || AuthorHides( player, what, now ) ) return what;
		var needs = PicassoAdminCapability.Needs( what );
		if ( needs != "" )
		{
			var withheld = Withheld( needs, player, now );
			if ( withheld != "" ) return withheld;
		}
		var also = PicassoAdminCapability.AlsoNeeds( what );
		return also == "" ? "" : Withheld( also, player, now );
	}

	/// <summary>The restriction taking <paramref name="what"/> from <paramref name="player"/> now, or null.</summary>
	public PicassoAdminRestriction RestrictionOf( string player, string what, long now )
	{
		foreach ( var restriction in Restrictions )
			if ( restriction.Player == player && restriction.What == what && restriction.IsActive( now ) ) return restriction;
		return null;
	}

	/// <summary>The restrictions on <paramref name="player"/> now.</summary>
	public List<PicassoAdminRestriction> RestrictionsOf( string player, long now )
	{
		var found = new List<PicassoAdminRestriction>();
		foreach ( var restriction in Restrictions )
			if ( restriction.Player == player && restriction.IsActive( now ) ) found.Add( restriction );
		return found;
	}

	/// <summary>The filter on author <paramref name="author"/> now, or null.</summary>
	public PicassoAdminAuthorFilter AuthorOf( string author, long now )
	{
		foreach ( var filter in Authors )
			if ( filter.Author == author && filter.IsActive( now ) ) return filter;
		return null;
	}

	// Whether an author filter on the player takes what from their own appearance (or, for publishing, every kind)
	bool AuthorHides( string player, string what, long now )
	{
		var filter = AuthorOf( player, now );
		if ( filter is null ) return false;
		if ( what == PicassoAdminCapability.Publish ) return filter.Kinds.Count == 0;
		if ( filter.Kinds.Count == 0 ) return PicassoAdminCapability.IsAppearance( what );
		foreach ( var kind in filter.Kinds )
			if ( PicassoAdminCapability.KindCovers( kind, what ) ) return true;
		return false;
	}

	/// <summary>
	/// Whether <paramref name="key"/> of <paramref name="kind"/> (<see cref="PicassoAdminItemKind"/>) is forbidden for
	/// <paramref name="player"/> now: blocked for everyone or for them, a cosmetic's category too. Never for the host.
	/// </summary>
	public bool BlocksItem( string kind, string key, string player, bool isHost, long now )
	{
		if ( isHost || string.IsNullOrEmpty( key ) ) return false;
		if ( FindBlock( kind, key, player, now ) is not null ) return true;
		if ( kind != PicassoAdminItemKind.Cosmetic || !HasBlocks( PicassoAdminItemKind.CosmeticCategory ) ) return false;
		return FindBlock( PicassoAdminItemKind.CosmeticCategory, PicassoAdminItemKind.CategoryOf( key ), player, now ) is not null;
	}

	/// <summary>Why <paramref name="key"/> of <paramref name="kind"/> is forbidden for <paramref name="player"/>, in words; "" when it isn't.</summary>
	public string ItemRefusal( string kind, string key, string player, bool isHost, long now )
	{
		if ( !BlocksItem( kind, key, player, isHost, now ) ) return "";
		var block = FindBlock( kind, key, player, now );
		if ( block is null ) block = FindBlock( PicassoAdminItemKind.CosmeticCategory, PicassoAdminItemKind.CategoryOf( key ), player, now );
		var what = block is not null && block.Kind == PicassoAdminItemKind.CosmeticCategory ? "this cosmetic category" : "this " + PicassoAdminItemKind.Title( kind ).ToLowerInvariant();
		var whom = block is not null && block.Player != "" ? "for you" : "on this server";
		var left = block is not null ? PicassoAdminDuration.Left( block.Until, now ) : "until lifted";
		return "The host blocked " + what + " " + whom + " (" + left + ").";
	}

	/// <summary>
	/// Whether the workshop share of <paramref name="kind"/> with <paramref name="fingerprint"/> by
	/// <paramref name="author"/> stays out of the workshop now: blocked for everyone, or its author's work of that kind
	/// is hidden.
	/// </summary>
	public bool BlocksShare( string kind, string fingerprint, string author, long now )
	{
		if ( !string.IsNullOrEmpty( fingerprint ) )
		{
			foreach ( var block in Blocks )
				if ( block.Kind == kind && block.Key == fingerprint && block.Player == "" && block.IsActive( now ) ) return true;
		}
		var filter = AuthorOf( author ?? "", now );
		return filter is not null && filter.Covers( kind );
	}

	/// <summary>Whether anything of <paramref name="kind"/> is blocked at all (so a caller can skip fingerprinting).</summary>
	public bool HasBlocks( string kind )
	{
		foreach ( var block in Blocks )
			if ( block.Kind == kind ) return true;
		return false;
	}

	PicassoAdminBlock FindBlock( string kind, string key, string player, long now )
	{
		foreach ( var block in Blocks )
		{
			if ( block.Kind != kind || block.Key != key || !block.IsActive( now ) ) continue;
			if ( block.Player == "" || block.Player == player ) return block;
		}
		return null;
	}

	/// <summary>The effects budget every player but the host shows.</summary>
	public PicassoAdminBudget BudgetNow() => PicassoAdminBudget.Of( Budget, Layers, Lights, Sprites );

	/// <summary>The longest script that runs, in characters.</summary>
	public int ScriptChars => ScriptKb * 1024;

	// ---- Changing (the host)

	/// <summary>Turns <paramref name="what"/> on or off for everyone; false when nothing changed.</summary>
	public bool SetOn( string what, bool on )
	{
		if ( !PicassoAdminCapability.IsKnown( what ) || Off.Contains( what ) != on ) return false;
		if ( on ) Off.Remove( what );
		else Off.Add( what );
		return true;
	}

	/// <summary>Takes <paramref name="what"/> from <paramref name="player"/> until <paramref name="until"/> (0: until lifted), replacing any earlier one.</summary>
	public bool Restrict( string player, string name, string what, long until, long now )
	{
		if ( string.IsNullOrEmpty( player ) || !PicassoAdminCapability.IsKnown( what ) ) return false;
		Lift( player, what );
		if ( Restrictions.Count >= MostRestrictions ) return false;

		var restriction = new PicassoAdminRestriction();
		restriction.Player = player;
		restriction.PlayerName = Cut( name );
		restriction.What = what;
		restriction.Until = until;
		restriction.Since = now;
		Restrictions.Add( restriction );
		return true;
	}

	/// <summary>Gives <paramref name="what"/> back to <paramref name="player"/>; false when it wasn't taken.</summary>
	public bool Lift( string player, string what )
	{
		var lifted = false;
		for ( int i = Restrictions.Count - 1; i >= 0; i-- )
		{
			if ( Restrictions[i].Player != player || Restrictions[i].What != what ) continue;
			Restrictions.RemoveAt( i );
			lifted = true;
		}
		return lifted;
	}

	/// <summary>Gives <paramref name="player"/> everything back; how many restrictions went.</summary>
	public int LiftAll( string player )
	{
		var lifted = 0;
		for ( int i = Restrictions.Count - 1; i >= 0; i-- )
		{
			if ( Restrictions[i].Player != player ) continue;
			Restrictions.RemoveAt( i );
			lifted++;
		}
		return lifted;
	}

	/// <summary>Forbids <paramref name="block"/>'s thing (replacing a block of the same thing for the same players); false when full or empty.</summary>
	public bool Block( PicassoAdminBlock block )
	{
		if ( block is null || string.IsNullOrEmpty( block.Key ) || string.IsNullOrEmpty( block.Kind ) ) return false;
		Unblock( block.Kind, block.Key, block.Player );
		if ( Blocks.Count >= MostBlocks ) return false;
		block.Name = Cut( block.Name );
		Blocks.Insert( 0, block );
		return true;
	}

	/// <summary>Lifts the block on <paramref name="key"/> of <paramref name="kind"/> for <paramref name="player"/> ("" everyone); false when there was none.</summary>
	public bool Unblock( string kind, string key, string player )
	{
		var removed = false;
		for ( int i = Blocks.Count - 1; i >= 0; i-- )
		{
			var block = Blocks[i];
			if ( block.Kind != kind || block.Key != key || block.Player != (player ?? "") ) continue;
			Blocks.RemoveAt( i );
			removed = true;
		}
		return removed;
	}

	/// <summary>
	/// Hides <paramref name="filter"/>'s author's work (replacing an earlier filter on them), with blocks for the
	/// fingerprints of their shares (<paramref name="copies"/>) so copies anyone wears hide too.
	/// </summary>
	public bool FilterAuthor( PicassoAdminAuthorFilter filter, List<PicassoAdminBlock> copies )
	{
		if ( filter is null || string.IsNullOrEmpty( filter.Author ) ) return false;
		Unfilter( filter.Author );
		if ( Authors.Count >= MostAuthors ) return false;
		filter.AuthorName = Cut( filter.AuthorName );
		Authors.Insert( 0, filter );
		foreach ( var copy in copies )
		{
			if ( Blocks.Count >= MostBlocks ) break;
			if ( copy is null || !filter.Covers( copy.Kind ) || FindBlock( copy.Kind, copy.Key, "", filter.Since ) is not null ) continue;
			copy.Origin = filter.Author;
			copy.Until = filter.Until;
			copy.Name = Cut( copy.Name );
			Blocks.Add( copy );
		}
		return true;
	}

	/// <summary>Lifts the filter on <paramref name="author"/> and the blocks it made; false when there was none.</summary>
	public bool Unfilter( string author )
	{
		var removed = false;
		for ( int i = Authors.Count - 1; i >= 0; i-- )
		{
			if ( Authors[i].Author != author ) continue;
			Authors.RemoveAt( i );
			removed = true;
		}
		for ( int i = Blocks.Count - 1; i >= 0; i-- )
			if ( Blocks[i].Origin == author ) Blocks.RemoveAt( i );
		return removed;
	}

	/// <summary>Drops whatever ended by <paramref name="now"/>; true when something did.</summary>
	public bool Prune( long now )
	{
		var pruned = false;
		for ( int i = Restrictions.Count - 1; i >= 0; i-- )
		{
			if ( Restrictions[i].IsActive( now ) ) continue;
			Restrictions.RemoveAt( i );
			pruned = true;
		}
		for ( int i = Blocks.Count - 1; i >= 0; i-- )
		{
			if ( Blocks[i].IsActive( now ) ) continue;
			Blocks.RemoveAt( i );
			pruned = true;
		}
		for ( int i = Authors.Count - 1; i >= 0; i-- )
		{
			if ( Authors[i].IsActive( now ) ) continue;
			Authors.RemoveAt( i );
			pruned = true;
		}
		return pruned;
	}

	/// <summary>Keeps rules read from disk or the network within bounds: anyone can send anything.</summary>
	public void Tidy()
	{
		if ( Models is null ) Models = new PicassoAdminModelRules();
		Models.Tidy();

		if ( Off is null ) Off = new List<string>();
		if ( Restrictions is null ) Restrictions = new List<PicassoAdminRestriction>();
		if ( Blocks is null ) Blocks = new List<PicassoAdminBlock>();
		if ( Authors is null ) Authors = new List<PicassoAdminAuthorFilter>();

		if ( SceneCaps is null ) SceneCaps = new PicassoAdminSceneCaps();
		SceneCaps.Tidy( false );
		if ( SceneOverrides is null ) SceneOverrides = new List<PicassoAdminSceneOverride>();
		for ( int i = SceneOverrides.Count - 1; i >= 0; i-- )
		{
			var own = SceneOverrides[i];
			if ( own is null || string.IsNullOrEmpty( own.Player ) || own.Caps is null || i >= MostSceneOverrides )
			{
				SceneOverrides.RemoveAt( i );
				continue;
			}
			own.PlayerName = Cut( own.PlayerName );
			own.Caps.Tidy( true );
			if ( own.Caps.IsBlank() ) SceneOverrides.RemoveAt( i );
		}
		for ( int i = Off.Count - 1; i >= 0; i-- )
			if ( !PicassoAdminCapability.IsKnown( Off[i] ) || Off.IndexOf( Off[i] ) != i ) Off.RemoveAt( i );
		for ( int i = Restrictions.Count - 1; i >= 0; i-- )
		{
			var restriction = Restrictions[i];
			if ( restriction is null || string.IsNullOrEmpty( restriction.Player ) || !PicassoAdminCapability.IsKnown( restriction.What ) || i >= MostRestrictions ) Restrictions.RemoveAt( i );
			else restriction.PlayerName = Cut( restriction.PlayerName );
		}
		for ( int i = Blocks.Count - 1; i >= 0; i-- )
		{
			var block = Blocks[i];
			if ( block is null || string.IsNullOrEmpty( block.Key ) || string.IsNullOrEmpty( block.Kind ) || i >= MostBlocks ) Blocks.RemoveAt( i );
			else
			{
				block.Name = Cut( block.Name );
				if ( block.Player is null ) block.Player = "";
				if ( block.Origin is null ) block.Origin = "";
				if ( block.Author is null ) block.Author = "";
			}
		}
		for ( int i = Authors.Count - 1; i >= 0; i-- )
		{
			var filter = Authors[i];
			if ( filter is null || string.IsNullOrEmpty( filter.Author ) || i >= MostAuthors ) Authors.RemoveAt( i );
			else
			{
				filter.AuthorName = Cut( filter.AuthorName );
				if ( filter.Kinds is null ) filter.Kinds = new List<string>();
			}
		}

		if ( Budget != PicassoAdminBudget.Low && Budget != PicassoAdminBudget.High && Budget != PicassoAdminBudget.Custom ) Budget = PicassoAdminBudget.Normal;
		Layers = Math.Clamp( Layers, 0, PicassoAdminBudget.MostLayers );
		Lights = Math.Clamp( Lights, 0, PicassoAdminBudget.MostLights );
		Sprites = Math.Clamp( Sprites, 0, PicassoAdminBudget.MostSprites );
		ScriptKb = Math.Clamp( ScriptKb, LeastScriptKb, MostScriptKb );
		PublishLimit = Math.Clamp( PublishLimit, 1, MostPublishLimit );
		PublishMinutes = Math.Clamp( PublishMinutes, 1, MostPublishMinutes );
		ReportsToUnlist = Math.Clamp( ReportsToUnlist, 1, MostReports );
		HeldHours = Math.Clamp( HeldHours, 0, MostHeldHours );
		WorkshopMost = Math.Clamp( WorkshopMost, LeastWorkshopMost, MostWorkshopMost );
		// Anyone can send anything: an address the game could ask, or none (the workshop then checks it further)
		CloudUrl = (CloudUrl ?? "").Trim();
		var lower = CloudUrl.ToLowerInvariant();
		if ( CloudUrl.Length > MostCloudUrl || CloudUrl != "" && !lower.StartsWith( "https://" ) && !lower.StartsWith( "http://" ) ) CloudUrl = "";
	}

	static string Cut( string text )
	{
		if ( string.IsNullOrEmpty( text ) ) return "";
		return text.Length > MostName ? text.Substring( 0, MostName ) : text;
	}
}
