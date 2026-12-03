/// <summary>
/// What player models the host lets players wear on their server, like the Player Model Selector's server settings:
/// where models may come from (<see cref="Mode"/>: everything, only sbox.game, only mounted games, only the models
/// listed in <see cref="Allowed"/>), whether animals and birds may be worn, and what is turned off
/// (<see cref="Bans"/>: whole games, models, packages, organisations, tags). Saved with the server's rules and synced
/// to everyone; asked with <see cref="Refusal"/>. The default citizen is always allowed: it is what a refused player
/// goes back to. Engine-free.
/// </summary>
public sealed class PicassoAdminModelRules
{
	public const string All = "all";
	public const string OnlyWorkshop = "workshop";
	public const string OnlyMounts = "mounts";
	public const string OnlyListed = "listed";

	/// <summary>A model's sources, as the model selector names them (<c>PicassoModelChoice.Source</c>).</summary>
	public const string SourceDefault = "default";
	public const string SourceWorkshop = "workshop";
	public const string SourceMount = "mount";
	public const string SourceModel = "model";

	public const int MostBans = 300;
	public const int MostAllowed = 300;

	/// <summary><see cref="All"/>, <see cref="OnlyWorkshop"/>, <see cref="OnlyMounts"/> or <see cref="OnlyListed"/>.</summary>
	public string Mode { get; set; } = All;

	/// <summary>Whether animal and bird models may be worn (humans always may).</summary>
	public bool Animals { get; set; } = true;
	public bool Birds { get; set; } = true;

	/// <summary>What is turned off, newest first.</summary>
	public List<PicassoAdminModelRule> Bans { get; set; } = new List<PicassoAdminModelRule>();

	/// <summary>What may be worn while <see cref="Mode"/> is <see cref="OnlyListed"/>, newest first.</summary>
	public List<PicassoAdminModelRule> Allowed { get; set; } = new List<PicassoAdminModelRule>();

	/// <summary>The modes in the order the admin page offers them.</summary>
	public static List<string> Modes() => new List<string> { All, OnlyWorkshop, OnlyMounts, OnlyListed };

	/// <summary>A mode's name on the admin page.</summary>
	public static string ModeTitle( string mode )
	{
		switch ( mode )
		{
			case "workshop": return "sbox.game";
			case "mounts": return "Games";
			case "listed": return "Listed";
		}
		return "All";
	}

	/// <summary>
	/// Why a model may not be worn here, in words; "" when it may. <paramref name="source"/>, <paramref name="ident"/>,
	/// <paramref name="model"/> and <paramref name="kind"/> are the selector's (<c>PicassoModelChoice</c>: Source,
	/// Ident, Model, Kind "Human"/"Animal"/"Bird"/"" when not read yet); <paramref name="tags"/> the package's tags,
	/// comma separated ("" when unknown). The default citizen is always allowed.
	/// </summary>
	public string Refusal( string source, string ident, string model, string kind, string tags )
	{
		source = source ?? "";
		if ( source == "" || source == SourceDefault ) return "";
		ident = (ident ?? "").Trim().ToLowerInvariant();
		model = (model ?? "").Trim().ToLowerInvariant();
		tags = (tags ?? "").ToLowerInvariant();

		var ban = Find( Bans, source, ident, model, tags );
		if ( ban is not null ) return "The server owner turned off " + ban.Name + (ban.Reason != "" ? ": " + ban.Reason : "") + ".";

		if ( kind == "Animal" && !Animals ) return "The server owner turned off animal models.";
		if ( kind == "Bird" && !Birds ) return "The server owner turned off bird models.";

		if ( Mode == OnlyWorkshop && source != SourceWorkshop ) return "This server only allows sbox.game models.";
		if ( Mode == OnlyMounts && source != SourceMount ) return "This server only allows models from mounted games.";
		if ( Mode == OnlyListed && Find( Allowed, source, ident, model, tags ) is null ) return "This server only allows the models its owner listed.";
		return "";
	}

	/// <summary>Whether anything at all can turn a model away (a quick skip for the common case).</summary>
	public bool Limits => Bans.Count > 0 || !Animals || !Birds || Mode != All;

	/// <summary>The first rule of <paramref name="rules"/> that covers the model, or null.</summary>
	public static PicassoAdminModelRule Find( List<PicassoAdminModelRule> rules, string source, string ident, string model, string tags )
	{
		foreach ( var rule in rules )
			if ( Covers( rule, source, ident, model, tags ) ) return rule;
		return null;
	}

	/// <summary>Whether <paramref name="rule"/> covers the model (keys and arguments lower case).</summary>
	public static bool Covers( PicassoAdminModelRule rule, string source, string ident, string model, string tags )
	{
		if ( rule is null ) return false;
		string kind = rule.Kind ?? "";
		switch ( kind )
		{
			case "game": return model != "" && PicassoAdminModelRule.GameOf( model ) == rule.Key;
			case "model": return model != "" && model == rule.Key;
			case "workshop": return source == SourceWorkshop && ident == rule.Key;
			case "org": return source == SourceWorkshop && PicassoAdminModelRule.OrgOf( ident ) == rule.Key;
			case "tag": return HasTag( tags, rule.Key );
		}
		return false;
	}

	static bool HasTag( string tags, string tag )
	{
		if ( string.IsNullOrEmpty( tags ) ) return false;
		foreach ( var part in tags.Split( ',' ) )
			if ( part.Trim() == tag ) return true;
		return false;
	}

	/// <summary>The ban on exactly <paramref name="key"/> of <paramref name="kind"/>, or null.</summary>
	public PicassoAdminModelRule BanOf( string kind, string key ) => Exactly( Bans, kind, key );

	/// <summary>The listing of exactly <paramref name="key"/> of <paramref name="kind"/>, or null.</summary>
	public PicassoAdminModelRule AllowedOf( string kind, string key ) => Exactly( Allowed, kind, key );

	static PicassoAdminModelRule Exactly( List<PicassoAdminModelRule> rules, string kind, string key )
	{
		var normal = PicassoAdminModelRule.Normal( kind, key );
		foreach ( var rule in rules )
			if ( rule.Kind == kind && rule.Key == normal ) return rule;
		return null;
	}

	// ---- Changing (the host)

	/// <summary>Sets the mode; false when unknown or unchanged.</summary>
	public bool SetMode( string mode )
	{
		if ( !Modes().Contains( mode ?? "" ) || Mode == mode ) return false;
		Mode = mode;
		return true;
	}

	/// <summary>Turns <paramref name="rule"/>'s thing off (replacing an earlier ban of it); false when invalid or full.</summary>
	public bool Ban( PicassoAdminModelRule rule ) => Add( Bans, rule, MostBans );

	/// <summary>Turns the thing back on; false when it wasn't off.</summary>
	public bool Unban( string kind, string key ) => Remove( Bans, kind, key );

	/// <summary>Lists <paramref name="rule"/>'s thing as allowed; false when invalid or full.</summary>
	public bool Allow( PicassoAdminModelRule rule ) => Add( Allowed, rule, MostAllowed );

	/// <summary>Takes the thing off the allowed list; false when it wasn't listed.</summary>
	public bool Unlist( string kind, string key ) => Remove( Allowed, kind, key );

	static bool Add( List<PicassoAdminModelRule> rules, PicassoAdminModelRule rule, int most )
	{
		if ( rule is null ) return false;
		var key = PicassoAdminModelRule.Normal( rule.Kind, rule.Key );
		if ( key == "" ) return false;
		Remove( rules, rule.Kind, key );
		if ( rules.Count >= most ) return false;
		rule.Key = key;
		rule.Title = PicassoAdminModelRule.Clean( rule.Title, PicassoAdminModelRule.MostTitle );
		rule.Reason = PicassoAdminModelRule.Clean( rule.Reason, PicassoAdminModelRule.MostReason );
		rules.Insert( 0, rule );
		return true;
	}

	static bool Remove( List<PicassoAdminModelRule> rules, string kind, string key )
	{
		var normal = PicassoAdminModelRule.Normal( kind, key );
		var removed = false;
		for ( int i = rules.Count - 1; i >= 0; i-- )
		{
			if ( rules[i].Kind != kind || rules[i].Key != normal ) continue;
			rules.RemoveAt( i );
			removed = true;
		}
		return removed;
	}

	/// <summary>
	/// Brings the model rules' paths to today's through <paramref name="current"/> (the models feature's
	/// <c>PicassoModelPaths</c>): a rule moved to its model's new path, or dropped when "" (the model is gone) or when a
	/// rule for the new path is already there. True when anything changed.
	/// </summary>
	public bool Migrate( System.Func<string, string> current )
	{
		var changed = MigrateList( Bans, current );
		if ( MigrateList( Allowed, current ) ) changed = true;
		return changed;
	}

	static bool MigrateList( List<PicassoAdminModelRule> rules, System.Func<string, string> current )
	{
		var changed = false;
		for ( int i = rules.Count - 1; i >= 0; i-- )
		{
			var rule = rules[i];
			if ( rule is null || rule.Kind != "model" ) continue;
			var now = PicassoAdminModelRule.Normal( "model", current( rule.Key ) );
			if ( now == rule.Key ) continue;
			changed = true;
			if ( now == "" || Exactly( rules, "model", now ) is not null ) rules.RemoveAt( i );
			else rule.Key = now;
		}
		return changed;
	}

	/// <summary>Keeps rules read from disk or the network within bounds: anyone can send anything.</summary>
	public void Tidy()
	{
		if ( !Modes().Contains( Mode ?? "" ) ) Mode = All;
		if ( Bans is null ) Bans = new List<PicassoAdminModelRule>();
		if ( Allowed is null ) Allowed = new List<PicassoAdminModelRule>();
		TidyList( Bans, MostBans );
		TidyList( Allowed, MostAllowed );
	}

	static void TidyList( List<PicassoAdminModelRule> rules, int most )
	{
		for ( int i = rules.Count - 1; i >= 0; i-- )
		{
			var rule = rules[i];
			var key = rule is null ? "" : PicassoAdminModelRule.Normal( rule.Kind, rule.Key );
			if ( key == "" || i >= most )
			{
				rules.RemoveAt( i );
				continue;
			}
			rule.Key = key;
			rule.Title = PicassoAdminModelRule.Clean( rule.Title, PicassoAdminModelRule.MostTitle );
			rule.Reason = PicassoAdminModelRule.Clean( rule.Reason, PicassoAdminModelRule.MostReason );
		}
		// One rule per thing (the newest, which comes first)
		for ( int i = rules.Count - 1; i >= 0; i-- )
		{
			for ( int j = 0; j < i; j++ )
			{
				if ( rules[j].Kind != rules[i].Kind || rules[j].Key != rules[i].Key ) continue;
				rules.RemoveAt( i );
				break;
			}
		}
	}
}
