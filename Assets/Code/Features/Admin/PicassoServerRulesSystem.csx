/// <summary>
/// The server rules: what the host lets players do and show here, and what you choose to see.
/// - The host applies the rules saved on its machine (<see cref="PicassoAdminStore"/>) whenever it hosts, keeps them on
///   a networked <see cref="PicassoServerRulesNet"/> it spawns, and changes them through <see cref="Edits"/> (the admin
///   page). After a host migration the new host keeps the rules as they were until it changes them.
/// - Every player reads the rules when they change (<see cref="Version"/>) and every feature asks them: what a player
///   may do (<see cref="Allows"/>, <see cref="Refusal"/>), what of them shows to you (<see cref="Shows"/>,
///   <see cref="ShowsItem"/>, the effects budget), and the workshop through <see cref="PicassoAdminWorkshopPolicy"/>
///   (installed by <see cref="PicassoAdminWorkshop"/>, so this system never names the workshop's types).
/// Everything is an overlay on what is shown and allowed: nobody's saved data changes, so all of it comes back when the
/// host allows it again, and on another server. The host's own always shows.
/// </summary>
public sealed class PicassoServerRulesSystem : GameObjectSystem
{
	// How often a player without the rules' object looks for it, and the host drops what ended
	const float LookSeconds = 1f;
	const float PruneSeconds = 1f;

	PicassoAdminStore _store = new PicassoAdminStore();
	PicassoAdminPublishLimiter _limiter = new PicassoAdminPublishLimiter();
	PicassoServerRulesNet _net;
	PicassoServerRules _rules = new PicassoServerRules();
	PicassoAdminView _view;
	PicassoAdminLog _log;
	string _rulesText = "";
	string _itemsText = "";
	bool _hosting;
	bool _unsent;
	float _lookedAt = -100f;
	float _prunedAt;
	PicassoAdminBudget _budget = PicassoAdminBudget.Of( PicassoAdminBudget.Normal, 0, 0, 0 );
	PicassoAdminBudget _ownBudget = PicassoAdminBudget.OfQuality( PicassoAdminView.High );

	public PicassoServerRulesSystem( Scene scene ) : base( scene )
	{
		Edits = new PicassoServerRulesEdits( this );
		// Only in a game's scene: a reload in the editor can't carry a script listener across
		if ( scene.IsEditor ) return;
		Listen( GameObjectSystem.Stage.StartUpdate, 0, Keep, "PicassoServerRules" );
	}

	/// <summary>The rules now (read only: change them through <see cref="Edits"/>).</summary>
	public PicassoServerRules Rules => _rules;

	/// <summary>The host's changes to the rules (the admin page); does nothing on other machines.</summary>
	public PicassoServerRulesEdits Edits { get; private set; }

	/// <summary>Goes up with every change to the rules or to what you see: a feature showing others checks it.</summary>
	public int Version { get; private set; }

	/// <summary>Goes up when blocked things or hidden authors change: worn items need checking again.</summary>
	public int ItemsVersion { get; private set; }

	/// <summary>Whether this machine holds the rules (the host, or playing alone).</summary>
	public bool IsHost => !Networking.IsActive || Networking.IsHost;

	/// <summary>Now, in UTC ticks: the clock every time in the rules is on.</summary>
	public long Now => System.DateTime.UtcNow.Ticks;

	// ---- Keeping the rules

	void Keep()
	{
		if ( !Game.IsPlaying || Scene != Game.ActiveScene ) return;

		if ( (_net is null || !_net.IsValid()) && RealTime.Now - _lookedAt >= LookSeconds )
		{
			_lookedAt = RealTime.Now;
			FindNet();
		}

		if ( IsHost ) Host();
		else
		{
			_hosting = false;
			if ( _net is not null && _net.IsValid() && _net.Rules != _rulesText ) Read( _net.Rules );
		}
	}

	void FindNet()
	{
		_net = Scene.GetAllComponents<PicassoServerRulesNet>().FirstOrDefault();
		if ( _net is not null || !IsHost ) return;

		var holder = new GameObject( true, "Picasso server rules" );
		holder.Flags = holder.Flags | GameObjectFlags.NotSaved;
		_net = holder.Components.Create<PicassoServerRulesNet>();
		if ( Networking.IsActive ) holder.NetworkSpawn();
	}

	// The host: applies its saved rules when it starts hosting (or keeps the previous host's), drops what ended, sends
	// changes, and makes the workshop ask the rules
	void Host()
	{
		if ( !_hosting )
		{
			_hosting = true;
			var inherited = _net is not null && _net.IsValid() ? _net.Rules : "";
			if ( inherited != "" && Networking.IsActive ) Read( inherited );
			else Apply( _store.LoadRules(), false );
			_unsent = true;
		}

		if ( RealTime.Now - _prunedAt >= PruneSeconds )
		{
			_prunedAt = RealTime.Now;
			if ( _rules.Prune( Now ) ) Commit( "Ended", "restrictions and blocks whose time ran out", "" );
		}

		if ( _unsent && _net is not null && _net.IsValid() )
		{
			_net.Rules = _rulesText;
			_unsent = false;
		}
	}

	// A player: the host's rules arrived or changed
	void Read( string text )
	{
		PicassoServerRules rules = null;
		try
		{
			rules = text == "" ? new PicassoServerRules() : Json.Deserialize<PicassoServerRules>( text );
		}
		catch ( Exception e )
		{
			Log.Warning( $"Picasso: couldn't read the server's rules: {e.Message}" );
		}
		if ( rules is null ) rules = new PicassoServerRules();
		rules.Tidy();
		Apply( rules, false );
		// Kept as it came, so the next frame doesn't read it again
		_rulesText = text;
	}

	// Takes rules in: what they mean for budgets and worn items, and a new version
	void Apply( PicassoServerRules rules, bool save )
	{
		_rules = rules;
		_rulesText = Json.Serialize( rules );
		if ( save ) _store.SaveRules( _rulesText );

		var items = Json.Serialize( rules.Blocks ) + Json.Serialize( rules.Authors );
		if ( items != _itemsText )
		{
			_itemsText = items;
			ItemsVersion++;
		}
		Rebudget();
		Version++;
	}

	void Rebudget()
	{
		_ownBudget = PicassoAdminBudget.OfQuality( MyView.Quality );
		_budget = _rules.BudgetNow().Min( _ownBudget );
	}

	/// <summary>
	/// The host: the rules changed (by <see cref="Edits"/>): saved on this machine, sent to everyone, logged as
	/// <paramref name="action"/> on <paramref name="target"/>.
	/// </summary>
	public void Commit( string action, string target, string detail )
	{
		if ( !IsHost ) return;
		Apply( _rules, true );
		_unsent = true;
		AdminLog.Add( Now, action, target, detail );
		_store.SaveLog( AdminLog );
	}

	/// <summary>The host: writes <paramref name="action"/> on <paramref name="target"/> to the admin log (no rule changed).</summary>
	public void Note( string action, string target, string detail )
	{
		if ( !IsHost ) return;
		AdminLog.Add( Now, action, target, detail );
		_store.SaveLog( AdminLog );
	}

	/// <summary>The host's log of what it did as an admin, newest first.</summary>
	public PicassoAdminLog AdminLog
	{
		get
		{
			if ( _log is null ) _log = _store.LoadLog();
			return _log;
		}
	}

	// ---- Asking the rules

	/// <summary>Whether <paramref name="player"/> may do or show <paramref name="what"/> (<see cref="PicassoAdminCapability"/>) here.</summary>
	public bool Allows( string what, Connection player ) => _rules.Allows( what, SteamOf( player ), IsHostOf( player ), Now );

	/// <summary>Why <paramref name="player"/> may not do or show <paramref name="what"/>, in words; "" when they may.</summary>
	public string Refusal( string what, Connection player ) => _rules.Refusal( what, SteamOf( player ), IsHostOf( player ), Now );

	/// <summary>Why your own <paramref name="what"/> doesn't show to others or can't be used here; "" when it does.</summary>
	public string WhyHidden( string what ) => Refusal( what, Connection.Local );

	/// <summary>
	/// Whether <paramref name="what"/> of <paramref name="player"/> shows on your screen: the host allows it, you didn't
	/// hide it for yourself, and (for effects) your quality isn't Off.
	/// </summary>
	public bool Shows( string what, Connection player )
	{
		if ( !Allows( what, player ) ) return false;
		var isEffect = what == PicassoAdminCapability.Effects || what == PicassoAdminCapability.WeaponEffects || what == PicassoAdminCapability.Scripts || what == PicassoAdminCapability.WorkshopEffects;
		if ( isEffect && MyView.Quality == PicassoAdminView.Off ) return false;
		if ( player is null || IsLocal( player ) ) return true;
		return !MyView.Hides( SteamOf( player ), what );
	}

	/// <summary>
	/// Whether <paramref name="key"/> of <paramref name="kind"/> (<see cref="PicassoAdminItemKind"/>: a share's
	/// fingerprint, a clothing path, a weapon key) shows when <paramref name="wearer"/> wears it.
	/// </summary>
	public bool ShowsItem( string kind, string key, Connection wearer ) => !_rules.BlocksItem( kind, key, SteamOf( wearer ), IsHostOf( wearer ), Now );

	/// <summary>Why <paramref name="player"/> can't use <paramref name="key"/> of <paramref name="kind"/> here; "" when they can.</summary>
	public string ItemRefusal( string kind, string key, Connection player ) => _rules.ItemRefusal( kind, key, SteamOf( player ), IsHostOf( player ), Now );

	/// <summary>Whether anything of <paramref name="kind"/> is blocked (skip fingerprinting when not).</summary>
	public bool HasBlocks( string kind ) => _rules.HasBlocks( kind );

	/// <summary>Whether the host took <paramref name="what"/> from the player with Steam id <paramref name="steamId"/> (muted, hidden …).</summary>
	public bool IsMuted( string steamId, string what ) => _rules.RestrictionOf( steamId ?? "", what, Now ) is not null;

	/// <summary>
	/// The appearance capabilities that show of <paramref name="player"/> on your screen, one bit each in
	/// <see cref="PicassoAdminCapability.AppearanceAt"/> order: when it changes, show that player again.
	/// </summary>
	public int MaskOf( Connection player )
	{
		var mask = 0;
		for ( int i = 0; i < PicassoAdminCapability.AppearanceCount; i++ )
			if ( Shows( PicassoAdminCapability.AppearanceAt( i ), player ) ) mask |= 1 << i;
		return mask;
	}

	/// <summary>The effects budget each player but the host shows on your screen (the host's level, lowered by your quality).</summary>
	public int EffectBudgetLayers => _budget.Layers;
	public int EffectBudgetLights => _budget.Lights;
	public int EffectBudgetSprites => _budget.Sprites;

	/// <summary>The effects budget <paramref name="player"/> shows on your screen (the host only by your quality).</summary>
	public PicassoAdminBudget BudgetFor( Connection player ) => IsHostOf( player ) ? _ownBudget : _budget;

	/// <summary>Whether a script of <paramref name="length"/> characters <paramref name="player"/> wears runs here.</summary>
	public bool ScriptRuns( Connection player, int length )
	{
		if ( !Shows( PicassoAdminCapability.Scripts, player ) ) return false;
		return IsHostOf( player ) || length <= _rules.ScriptChars;
	}

	// ---- The workshop (host)

	/// <summary>Why <paramref name="caller"/> may not publish now (the rate), counting the publish when they may.</summary>
	public string PublishRefusal( Connection caller )
	{
		if ( IsHostOf( caller ) ) return "";
		return _limiter.Take( SteamOf( caller ), Now, _rules.PublishLimit, _rules.PublishMinutes );
	}

	/// <summary>Whether a share stays out of the workshop: blocked by fingerprint, or its author's work is hidden.</summary>
	public bool ShareBlocked( string kind, string fingerprint, string author ) => _rules.BlocksShare( kind, fingerprint, author, Now );

	// ---- Players

	/// <summary>A player's Steam id as text; "" for none.</summary>
	public static string SteamOf( Connection player ) => player is null ? "" : player.SteamId.ToString();

	// Alone, or a body with no connection (a stand-in), counts as the host: nothing held back
	bool IsHostOf( Connection player ) => player is null || !Networking.IsActive || player.IsHost;

	static bool IsLocal( Connection player ) => Connection.Local is not null && player.Id.Equals( Connection.Local.Id );

	/// <summary>The connected player with connection id or Steam id <paramref name="id"/>, or null.</summary>
	public Connection Find( string id )
	{
		if ( string.IsNullOrEmpty( id ) ) return null;
		foreach ( var connection in Connection.All )
		{
			if ( connection is null ) continue;
			if ( connection.Id.ToString() == id || connection.SteamId.ToString() == id ) return connection;
		}
		return null;
	}

	// ---- What you see

	/// <summary>Your own choices of what you see, on any server.</summary>
	public PicassoAdminView MyView
	{
		get
		{
			if ( _view is null ) _view = _store.LoadView();
			return _view;
		}
	}

	/// <summary>Sets your effects quality (<see cref="PicassoAdminView"/> High, Normal, Low, Off).</summary>
	public void SetQuality( string quality )
	{
		MyView.Quality = quality;
		MyView.Tidy();
		_store.SaveView( MyView );
		Rebudget();
		Version++;
	}

	/// <summary>Hides or shows the effects (<paramref name="effects"/>) or skins of the player <paramref name="steamId"/> for you alone.</summary>
	public void HideForMe( string steamId, string name, bool effects, bool hidden )
	{
		MyView.Set( steamId, name, effects, hidden );
		_store.SaveView( MyView );
		Version++;
	}
}
