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
	// The characters the host set (never saved), as synced; on the host, each force's part texts by player (parallel
	// lists: a dictionary's script values can't be read back)
	PicassoAdminForces _forces = new PicassoAdminForces();
	string _forcesText = "";
	bool _forcesUnsent;
	List<string> _forcedPlayers = new List<string>();
	List<string[]> _forcedTexts = new List<string[]>();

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
			if ( _net is not null && _net.IsValid() && (_net.Forces ?? "") != _forcesText ) ReadForces( _net.Forces ?? "" );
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
			else
			{
				// Model paths saved by an earlier version, as the games name them today (saved again when any moved)
				var saved = _store.LoadRules();
				var models = Scene.GetSystem<PicassoModelsSystem>();
				System.Func<string, string> current = null;
				if ( models is not null ) current = models.CurrentPath;
				Apply( saved, current is not null && saved.Models.Migrate( current ) );
			}
			_unsent = true;
			// Characters set by a previous host stay (their parts' texts are already on the players' objects)
			var forces = _net is not null && _net.IsValid() ? _net.Forces ?? "" : "";
			if ( forces != "" && Networking.IsActive ) ReadForces( forces );
			_forcesUnsent = true;
		}

		if ( RealTime.Now - _prunedAt >= PruneSeconds )
		{
			_prunedAt = RealTime.Now;
			if ( _rules.Prune( Now ) ) Commit( "Ended", "restrictions and blocks whose time ran out", "" );
			LeaveForces();
		}

		if ( _net is not null && _net.IsValid() )
		{
			if ( _unsent )
			{
				_net.Rules = _rulesText;
				_unsent = false;
			}
			if ( _forcesUnsent )
			{
				_net.Forces = _forcesText;
				_forcesUnsent = false;
			}
		}
	}

	// A player: the host's forces arrived or changed
	void ReadForces( string text )
	{
		PicassoAdminForces forces = null;
		try
		{
			forces = text == "" ? new PicassoAdminForces() : Json.Deserialize<PicassoAdminForces>( text );
		}
		catch ( Exception e )
		{
			Log.Warning( $"Picasso: couldn't read the server's set characters: {e.Message}" );
		}
		if ( forces is null ) forces = new PicassoAdminForces();
		forces.Tidy();
		_forces = forces;
		_forcesText = text;
		Version++;
	}

	// The host: a player who left takes their force with them
	void LeaveForces()
	{
		if ( _forces.Players.Count == 0 || !Networking.IsActive ) return;
		var connected = new List<string>();
		foreach ( var connection in Connection.All )
			if ( connection is not null ) connected.Add( connection.Id.ToString() );
		var names = new List<string>();
		foreach ( var force in _forces.Players )
			if ( !force.Everyone && !connected.Contains( force.Connection ?? "" ) ) names.Add( force.Name );
		if ( _forces.Leave( connected ) == 0 ) return;
		DropTexts();
		CommitForces( "Ended a set character (they left)", string.Join( ", ", names ), "" );
	}

	// Part texts whose force went
	void DropTexts()
	{
		for ( int i = _forcedPlayers.Count - 1; i >= 0; i-- )
		{
			if ( _forces.Exactly( _forcedPlayers[i] ) is not null ) continue;
			_forcedPlayers.RemoveAt( i );
			_forcedTexts.RemoveAt( i );
		}
	}

	/// <summary>
	/// The host: the forces changed (by <see cref="Edits"/>): sent to everyone, never saved, logged as
	/// <paramref name="action"/> on <paramref name="target"/>.
	/// </summary>
	public void CommitForces( string action, string target, string detail )
	{
		if ( !IsHost ) return;
		_forcesText = Json.Serialize( _forces );
		_forcesUnsent = true;
		Version++;
		AdminLog.Add( Now, action, target, detail );
		_store.SaveLog( AdminLog );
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

	// ---- Player models and set characters

	/// <summary>
	/// Why <paramref name="who"/> may not wear a model here, in words; "" when they may (the host always may, and so
	/// may everyone the default citizen). <paramref name="source"/>, <paramref name="ident"/>, <paramref name="model"/>
	/// and <paramref name="kind"/> are the model selector's (<c>PicassoModelChoice</c>), <paramref name="tags"/> a
	/// package's tags, comma separated ("" when unknown). See <see cref="PicassoAdminModelRules.Refusal"/>.
	/// </summary>
	public string ModelRefusal( string source, string ident, string model, string kind, string tags, Connection who )
	{
		if ( IsHostOf( who ) ) return "";
		return _rules.Models.Refusal( source, ident, model, kind, tags );
	}

	/// <summary>The characters the host set now (read only: change them through <see cref="Edits"/>).</summary>
	public PicassoAdminForces Forces => _forces;

	/// <summary>What the host set on <paramref name="who"/>'s character (their own, else the one for everyone); null for none, and always for the host.</summary>
	public PicassoAdminForce ForceOn( Connection who ) => IsHostOf( who ) ? null : _forces.For( SteamOf( who ) );

	/// <summary>
	/// The host: the text the host writes as part <paramref name="section"/> (0 look, 1 cosmetics, 2 paint, 3 effects;
	/// "" for cleared) of <paramref name="who"/>'s appearance in place of theirs; null when that part is theirs.
	/// </summary>
	public string ForcedText( Connection who, int section )
	{
		var force = ForceOn( who );
		if ( force is null || !force.Sets( section ) ) return null;
		var at = _forcedPlayers.IndexOf( force.Player );
		if ( at < 0 ) return null;
		var texts = _forcedTexts[at];
		return section < texts.Length ? texts[section] ?? "" : null;
	}

	/// <summary>The host: the part texts set for <paramref name="player"/> ("" for everyone), or null.</summary>
	public string[] ForcedTexts( string player )
	{
		var at = _forcedPlayers.IndexOf( player ?? "" );
		return at < 0 ? null : _forcedTexts[at];
	}

	/// <summary>
	/// The host: sets <paramref name="force"/> with its parts' <paramref name="texts"/> (look, cosmetics, paint,
	/// effects; read only for the parts it sets); false when it isn't valid. Call <see cref="CommitForces"/> after.
	/// </summary>
	public bool SetForce( PicassoAdminForce force, string[] texts )
	{
		if ( !IsHost || force is null || !_forces.Set( force ) ) return false;
		var kept = new string[4];
		for ( int i = 0; i < 4; i++ ) kept[i] = texts is not null && i < texts.Length ? texts[i] ?? "" : "";
		var at = _forcedPlayers.IndexOf( force.Player );
		if ( at < 0 )
		{
			_forcedPlayers.Add( force.Player );
			_forcedTexts.Add( kept );
		}
		else _forcedTexts[at] = kept;
		return true;
	}

	/// <summary>The host: takes the force off <paramref name="player"/> ("" for everyone); false when there was none. Call <see cref="CommitForces"/> after.</summary>
	public bool RemoveForce( string player )
	{
		if ( !IsHost || !_forces.Remove( player ?? "" ) ) return false;
		DropTexts();
		return true;
	}

	/// <summary>
	/// The mounted games the Models tab lists, with their logos: filled by the model selector's link
	/// (<c>PicassoAdminModelsLink</c>) when the Models feature is here; games named by bans are listed either way.
	/// </summary>
	public List<PicassoAdminGame> Games { get; set; } = new List<PicassoAdminGame>();

	/// <summary>
	/// Opens the model selector to pick a model (<see cref="PicassoAdminModelAsk"/>: its title, then told the pick);
	/// null while the Models feature isn't here (the admin then types a path or package ident). See <see cref="PickModel"/>.
	/// </summary>
	public System.Action<PicassoAdminModelAsk> ModelPicker { get; set; }

	/// <summary>Asks the model selector for a model titled <paramref name="title"/>; false when it isn't here.</summary>
	public bool PickModel( string title, System.Action<PicassoAdminModelPick> picked )
	{
		var picker = ModelPicker;
		if ( picker is null ) return false;
		var ask = new PicassoAdminModelAsk();
		ask.Title = title ?? "";
		ask.Picked = picked;
		picker( ask );
		return true;
	}

	/// <summary>The model a player's body shows, as the model selector describes it (null while it isn't here, or unknown).</summary>
	public System.Func<Connection, PicassoAdminModelPick> ModelOf { get; set; }

	// ---- The world editor (Scenes)

	/// <summary>
	/// <paramref name="who"/>'s limit of <paramref name="kind"/> (<see cref="PicassoAdminSceneCaps"/> kinds) in one scene:
	/// <see cref="PicassoAdminSceneCaps.Unlimited"/> (-1) for the host, else their own limit when the host set one, else
	/// the server's. Sandbox admins are the Scenes feature's to exempt.
	/// </summary>
	public int SceneCap( string kind, Connection who ) => _rules.SceneCap( kind, SteamOf( who ), IsHostOf( who ) );

	/// <summary>The limit of <paramref name="kind"/> for the player with Steam id <paramref name="steamId"/> (the host's: Unlimited).</summary>
	public int SceneCapOf( string kind, string steamId )
	{
		var connection = Find( steamId );
		return _rules.SceneCap( kind, steamId ?? "", connection is not null && IsHostOf( connection ) );
	}

	/// <summary>
	/// A player's scenes for their page in the Server window (Steam id in, the list out): installed by the Scenes
	/// feature, so this system never names its types; null while it isn't here.
	/// </summary>
	public System.Func<string, List<PicassoAdminSceneInfo>> ScenesOf { get; set; }

	/// <summary>Opens the world editor on a scene by its id: installed by the Scenes feature; null while it isn't here.</summary>
	public System.Action<string> SceneOpener { get; set; }

	/// <summary>Opens the menu's Server window (installed by <c>PicassoAdminMenuLink</c>); null while the menu isn't here.</summary>
	public System.Action ServerOpener { get; set; }

	/// <summary>
	/// The player the world prompt asked for, held until a Server window on screen takes it (<see cref="TakePlayerAsked"/>);
	/// "" for none. See <see cref="OpenPlayerControls"/>.
	/// </summary>
	public string PlayerAsked { get; private set; } = "";

	/// <summary>
	/// The host: opens the Server window on <paramref name="steamId"/>'s page (their limits, scenes and switches), as the
	/// world prompt over a player asks. Nothing on other machines; dropped at once when nothing can open the window, so
	/// it can never reopen a page later.
	/// </summary>
	public void OpenPlayerControls( string steamId )
	{
		if ( !IsHost || string.IsNullOrEmpty( steamId ) ) return;
		var open = ServerOpener;
		if ( open is null )
		{
			PlayerAsked = "";
			return;
		}
		PlayerAsked = steamId;
		open();
	}

	/// <summary>A Server window on screen shows <see cref="PlayerAsked"/>: returns it and forgets it.</summary>
	public string TakePlayerAsked()
	{
		var asked = PlayerAsked;
		PlayerAsked = "";
		return asked;
	}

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
