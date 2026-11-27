/// <summary>
/// Lets every player see everyone's appearance: Customize's look, the Dresser's cosmetics, body paint, worn effects and
/// weapon skins. Built for many players (see Network/CLAUDE.md):
/// - **Objects:** the host spawns and owns one <see cref="PicassoAppearanceNet"/> per connection, and removes it when
///   the player leaves.
/// - **Sending:** a section is exported only after its feature reports a change (its <c>Changes</c> count; weapons are
///   asked every <see cref="WeaponSeconds"/>), <see cref="DebounceSeconds"/> after the last one, and sent to the host
///   only when the text differs and fits its cap. The host checks it (owner, cap, the admin rules) and writes each
///   player's waiting sections at most <see cref="UpdatesPerSecond"/> times a second, the last text sent winning.
///   Nothing is sent per frame.
/// - **Showing:** for every other player, a change of the object's revision (or a read every
///   <see cref="ReadSeconds"/>) reads its sections. A section that differs from what was shown is parsed and handed to
///   its feature (<c>ShowRemote</c>), at most one a frame across every player, nearest first by turn, none for players
///   beyond <see cref="PicassoAppearanceSight.DetailRange"/>. Each player's <see cref="PicassoAppearanceSight"/> is
///   worked out once a frame and tells the features how much to do for them.
/// - **Heavy steps:** every other player's heavy work (parsing a section, a paint picture, compiling or building an
///   effect, fitting a cosmetic) takes the one remote step a frame (<see cref="TakeHeavy"/>).
/// </summary>
public sealed class PicassoAppearanceSystem : GameObjectSystem
{
	/// <summary>The sections, in <see cref="PicassoAppearancePeer.Incoming"/> order.</summary>
	public const int LookSection = 0;
	public const int CosmeticsSection = 1;
	public const int PaintSection = 2;
	public const int EffectsSection = 3;
	public const int WeaponsSection = 4;
	public const int Sections = 5;

	/// <summary>A section is sent this long after the last change to it.</summary>
	public const float DebounceSeconds = 0.5f;
	/// <summary>The host writes a player's waiting sections at most this many times a second (the last text sent wins).</summary>
	public const float UpdatesPerSecond = 2f;
	/// <summary>How often players are matched to appearance objects (joins, leaves, respawns, another character), and the host spawns missing objects.</summary>
	public const float ScanSeconds = 1f;
	/// <summary>How often another player's sections are read even with no new revision (a revision can arrive before its section).</summary>
	public const float ReadSeconds = 2f;
	/// <summary>How often your weapon skins are exported to look for a change (the weapons feature has no change count).</summary>
	public const float WeaponSeconds = 2f;
	// A body this far round from the camera's forward (half the view plus this) is off screen
	const float ViewMargin = 15f;

	// The most characters each section may be: larger ones aren't sent, aren't taken by the host, and aren't shown when
	// heard. Paint halves its pictures until it fits 46,000 (see PicassoBodyPaintSystem.Export); effects allow four
	// 16 KB scripts, escaped
	const int LookCap = 8000;
	const int CosmeticsCap = 16000;
	const int PaintCap = 48000;
	const int EffectsCap = 72000;
	const int WeaponsCap = 48000;

	PicassoAppearanceWeapons _weapons = new PicassoAppearanceWeapons();
	PicassoAppearanceAdmin _admin = new PicassoAppearanceAdmin();
	PicassoAppearanceNet _mine;
	string _me = "";
	List<PicassoAppearancePeer> _peers = new List<PicassoAppearancePeer>();
	List<PicassoAppearanceInbox> _inboxes = new List<PicassoAppearanceInbox>();
	float _scannedAt = -1000f;
	// The next peer whose sections are looked at first, so every player gets their turn
	int _nextPeer;
	// Whether this frame's one remote heavy step is still free
	bool _heavyFree;

	// Your sections: the feature's change count last seen, when it changed, whether it waits to be sent, the text sent
	// last, how many times each was sent
	int[] _seen = new int[Sections];
	float[] _changedAt = new float[Sections];
	bool[] _pending = new bool[Sections];
	string[] _sent = new string[Sections];
	int[] _sends = new int[Sections];
	bool[] _warned = new bool[Sections];

	public PicassoAppearanceSystem( Scene scene ) : base( scene )
	{
		Forget();
		// Before the features put appearances on bodies (FinishUpdate)
		// Only in a game's scene: a reload in the editor can't carry a script listener across, and the editor scene's
		// would then fail every frame
		if ( scene.IsEditor ) return;
		Listen( GameObjectSystem.Stage.StartUpdate, 1, Update, "PicassoAppearance" );
	}

	PicassoLookSystem Looks => Scene.GetSystem<PicassoLookSystem>();
	PicassoDresserSystem Dresser => Scene.GetSystem<PicassoDresserSystem>();
	PicassoBodyPaintSystem Paint => Scene.GetSystem<PicassoBodyPaintSystem>();
	PicassoEffectsSystem Effects => Scene.GetSystem<PicassoEffectsSystem>();

	/// <summary>Your appearance object, or null (none spawned yet, or not networked).</summary>
	public PicassoAppearanceNet Mine => _mine;

	/// <summary>How many times section <paramref name="section"/> was sent to the host, for checks.</summary>
	public int Sends( int section ) => _sends[section];

	/// <summary>On the host: how many times it wrote a player's waiting sections, for checks.</summary>
	public int HostWrites { get; private set; }

	/// <summary>How many other players (and stand-ins) are shown.</summary>
	public int PeerCount => _peers.Count;

	/// <summary>Whether this frame's one heavy step for other players is still free (see <see cref="TakeHeavy"/>).</summary>
	public bool HeavyFree => _heavyFree;

	/// <summary>
	/// Takes this frame's one heavy step for other players' appearances (parsing a section, a paint picture, compiling
	/// or building an effect, fitting a cosmetic); false when it is taken: wait for a later frame.
	/// </summary>
	public bool TakeHeavy()
	{
		if ( !_heavyFree ) return false;
		_heavyFree = false;
		return true;
	}

	void Update()
	{
		// Every scene gets this system: only the game's scene has players
		if ( !Game.IsPlaying || Scene != Game.ActiveScene ) return;

		_heavyFree = true;
		var now = RealTime.Now;
		if ( now - _scannedAt >= ScanSeconds )
		{
			_scannedAt = now;
			Scan();
		}

		if ( _mine is not null && _mine.IsValid() ) Publish( now );
		if ( _inboxes.Count > 0 ) Flush( now );
		if ( _peers.Count == 0 ) return;

		See();
		WatchRules();
		var count = _peers.Count;
		var handed = false;
		_nextPeer = (_nextPeer + 1) % count;
		for ( int n = 0; n < count; n++ )
		{
			var peer = _peers[(_nextPeer + n) % count];
			Refresh( peer, now );
			if ( !handed ) handed = HandOne( peer );
		}
	}

	// Each peer's sight from the camera, once a frame
	void See()
	{
		var camera = Scene.Camera;
		var seeing = camera.IsValid();
		var eye = seeing ? camera.WorldPosition : Vector3.Zero;
		var forward = seeing ? camera.WorldRotation.Forward : Vector3.Forward;
		var cosine = seeing ? MathF.Cos( MathX.DegreeToRadian( MathF.Min( camera.FieldOfView * 0.5f + ViewMargin, 180f ) ) ) : -1f;
		for ( int i = 0; i < _peers.Count; i++ )
		{
			var peer = _peers[i];
			if ( !seeing || !peer.Body.IsValid() ) peer.Sight.Everything();
			else peer.Sight.Update( eye, forward, cosine, peer.Body.WorldPosition );
		}
	}

	// ---- Sending yours

	void Publish( float now )
	{
		for ( int s = 0; s < Sections; s++ )
		{
			var changes = ChangesOf( s, now );
			if ( changes != _seen[s] )
			{
				_seen[s] = changes;
				_changedAt[s] = now;
				_pending[s] = true;
			}
			if ( !_pending[s] || now - _changedAt[s] < DebounceSeconds ) continue;

			var text = Export( s );
			if ( text is null )
			{
				// Not ready (no character yet): asked again a little later
				_changedAt[s] = now;
				continue;
			}

			_pending[s] = false;
			if ( text == _sent[s] ) continue;
			if ( text.Length > CapOf( s ) )
			{
				if ( !_warned[s] ) Log.Warning( $"Picasso: your {NameOf( s )} ({text.Length} characters) is over the {CapOf( s )} other players can get; they keep seeing the last that fitted" );
				_warned[s] = true;
				continue;
			}

			_sent[s] = text;
			_sends[s]++;
			_mine.Send( s, text );
		}
	}

	// A feature's change count; weapons have none, so theirs ticks every WeaponSeconds and the export decides
	int ChangesOf( int section, float now )
	{
		switch ( section )
		{
			case LookSection: return Looks.Changes;
			case CosmeticsSection: return Dresser.Changes;
			case PaintSection: return Paint.Changes;
			case EffectsSection: return Effects.Changes;
		}
		return (int)(now / WeaponSeconds);
	}

	/// <summary>Section <paramref name="section"/> of your appearance as it is sent; null while there is no character yet.</summary>
	public string Export( int section )
	{
		switch ( section )
		{
			case LookSection:
				var looks = Looks;
				if ( looks.Character == "" ) return null;
				var look = new PicassoAppearanceLook();
				look.Character = looks.Character;
				look.Look = looks.Look;
				return Json.Serialize( look );
			case CosmeticsSection:
				var dresser = Dresser;
				if ( dresser.Character == "" ) return null;
				var cosmetics = new PicassoAppearanceCosmetics();
				cosmetics.Character = dresser.Character;
				cosmetics.Worn = dresser.Cosmetics.Worn;
				return Json.Serialize( cosmetics );
			case PaintSection:
				var paint = Paint;
				return paint.HasPaint ? paint.Export() : "";
			case EffectsSection:
				return Effects.ExportShown();
		}
		return _weapons.Export( Scene ) ?? "";
	}

	static int CapOf( int section )
	{
		switch ( section )
		{
			case LookSection: return LookCap;
			case CosmeticsSection: return CosmeticsCap;
			case PaintSection: return PaintCap;
			case EffectsSection: return EffectsCap;
		}
		return WeaponsCap;
	}

	static string NameOf( int section )
	{
		switch ( section )
		{
			case LookSection: return "look";
			case CosmeticsSection: return "cosmetics";
			case PaintSection: return "paint";
			case EffectsSection: return "effects";
		}
		return "weapon skins";
	}

	static string Read( PicassoAppearanceNet net, int section )
	{
		switch ( section )
		{
			case LookSection: return net.Look;
			case CosmeticsSection: return net.Cosmetics;
			case PaintSection: return net.Paint;
			case EffectsSection: return net.Effects;
		}
		return net.Weapons;
	}

	static void Write( PicassoAppearanceNet net, int section, string text )
	{
		switch ( section )
		{
			case LookSection: net.Look = text; return;
			case CosmeticsSection: net.Cosmetics = text; return;
			case PaintSection: net.Paint = text; return;
			case EffectsSection: net.Effects = text; return;
		}
		net.Weapons = text;
	}

	// A new object (or none): every section is exported again, and sent where it differs from what the object holds
	void Forget()
	{
		for ( int s = 0; s < Sections; s++ )
		{
			_seen[s] = int.MinValue;
			_pending[s] = false;
			_sent[s] = _mine is not null && _mine.IsValid() ? Read( _mine, s ) : null;
			_warned[s] = false;
		}
	}

	// ---- The host

	/// <summary>
	/// On the host: <paramref name="caller"/> sends section <paramref name="section"/> of <paramref name="net"/>. Taken
	/// only from the object's owner, within the section's cap and the admin rules; it waits to be written (see
	/// <see cref="UpdatesPerSecond"/>), replacing any text of that section still waiting.
	/// </summary>
	public void HostReceive( PicassoAppearanceNet net, Connection caller, int section, string text )
	{
		if ( !Networking.IsHost || !net.IsValid() || caller is null ) return;
		if ( section < 0 || section >= Sections || text is null || text.Length > CapOf( section ) ) return;
		if ( caller.Id.ToString() != net.Owner ) return;
		if ( !_admin.Allows( Scene, net.Owner, section, text ) ) return;

		var inbox = InboxOf( net );
		inbox.Pending[section] = text;
		inbox.Waiting = true;
	}

	PicassoAppearanceInbox InboxOf( PicassoAppearanceNet net )
	{
		for ( int i = 0; i < _inboxes.Count; i++ )
			if ( _inboxes[i].Net == net ) return _inboxes[i];
		var inbox = new PicassoAppearanceInbox();
		inbox.Net = net;
		_inboxes.Add( inbox );
		return inbox;
	}

	// Writes each player's waiting sections, at most UpdatesPerSecond times a second each
	void Flush( float now )
	{
		for ( int i = _inboxes.Count - 1; i >= 0; i-- )
		{
			var inbox = _inboxes[i];
			if ( !inbox.Net.IsValid() )
			{
				_inboxes.RemoveAt( i );
				continue;
			}
			if ( !inbox.Waiting || now - inbox.WrittenAt < 1f / UpdatesPerSecond ) continue;

			var changed = false;
			for ( int s = 0; s < Sections; s++ )
			{
				var text = inbox.Pending[s];
				if ( text is null ) continue;
				inbox.Pending[s] = null;
				if ( text == Read( inbox.Net, s ) ) continue;
				Write( inbox.Net, s, text );
				changed = true;
			}
			inbox.Waiting = false;
			inbox.WrittenAt = now;
			if ( !changed ) continue;
			inbox.Net.Revision = inbox.Net.Revision + 1;
			HostWrites++;
		}
	}

	// The host gives every connection an appearance object of its own (and only one), and takes away those of players
	// who left
	void Spawn( List<PicassoAppearanceNet> nets )
	{
		var connected = new List<string>();
		foreach ( var connection in Connection.All )
			if ( connection is not null ) connected.Add( connection.Id.ToString() );

		var owners = new List<string>();
		foreach ( var net in nets )
		{
			if ( !net.IsValid() ) continue;
			if ( owners.Contains( net.Owner ) || !connected.Contains( net.Owner ) ) net.GameObject.Destroy();
			else owners.Add( net.Owner );
		}

		foreach ( var id in connected )
		{
			if ( owners.Contains( id ) ) continue;

			var holder = new GameObject( true, "Picasso appearance" );
			holder.Flags = holder.Flags | GameObjectFlags.NotSaved;
			var made = holder.Components.Create<PicassoAppearanceNet>();
			made.Owner = id;
			holder.NetworkSpawn();
		}
	}

	// ---- Matching players to objects

	void Scan()
	{
		var nets = Scene.GetAllComponents<PicassoAppearanceNet>().ToList();
		if ( Networking.IsActive && Networking.IsHost ) Spawn( nets );

		_me = Connection.Local is not null ? Connection.Local.Id.ToString() : "";
		PicassoAppearanceNet mine = null;
		var players = new List<PlayerController>();
		var playerOwners = new List<string>();
		foreach ( var player in Scene.GetAllComponents<PlayerController>() )
		{
			if ( !player.IsValid() || !player.IsProxy ) continue;
			players.Add( player );
			playerOwners.Add( player.Network.OwnerId.ToString() );
		}

		var seen = new List<string>();
		foreach ( var net in nets )
		{
			if ( !net.IsValid() || net.Owner == "" ) continue;
			if ( net.Owner == _me )
			{
				if ( mine is null ) mine = net;
				continue;
			}

			var id = net.Owner;
			if ( seen.Contains( id ) ) continue;
			seen.Add( id );
			var peer = PeerOf( id );
			if ( peer is null )
			{
				peer = new PicassoAppearancePeer();
				peer.Id = id;
				_peers.Add( peer );
			}
			peer.Net = net;

			var at = playerOwners.IndexOf( id );
			var found = at >= 0 ? players[at] : null;
			Follow( peer, found, found is null ? null : found.Renderer );
		}

		if ( mine != _mine )
		{
			_mine = mine;
			Forget();
		}

		// Players who left, and stand-ins whose body went
		for ( int i = _peers.Count - 1; i >= 0; i-- )
		{
			var peer = _peers[i];
			var gone = peer.Net is not null ? !seen.Contains( peer.Id ) : !peer.Body.IsValid();
			if ( !gone ) continue;
			Hide( peer );
			_peers.RemoveAt( i );
		}
	}

	PicassoAppearancePeer PeerOf( string id )
	{
		for ( int i = 0; i < _peers.Count; i++ )
			if ( _peers[i].Id == id ) return _peers[i];
		return null;
	}

	// Keeps a peer on its player's body: a new body (a respawn) or another character hands every section on again;
	// no body takes everything off
	void Follow( PicassoAppearancePeer peer, PlayerController player, SkinnedModelRenderer body )
	{
		var character = body.IsValid() && body.Model is not null ? body.Model.ResourcePath ?? "" : "";
		if ( peer.Body == body && peer.Character == character )
		{
			peer.Player = player;
			return;
		}

		Hide( peer );
		peer.Player = player;
		peer.Body = body;
		peer.Character = character;
		peer.Reshow();
	}

	// ---- Showing other players

	// The object's sections, when its revision moved (or now and then anyway)
	void Refresh( PicassoAppearancePeer peer, float now )
	{
		var net = peer.Net;
		if ( net is null || !net.IsValid() ) return;
		if ( net.Revision == peer.Revision && now - peer.ReadAt < ReadSeconds ) return;

		peer.Revision = net.Revision;
		peer.ReadAt = now;
		for ( int s = 0; s < Sections; s++ ) peer.Incoming[s] = Read( net, s );
	}

	// Hands on one section of the peer's that changed, if it is near enough and the frame's heavy step is free
	bool HandOne( PicassoAppearancePeer peer )
	{
		if ( !peer.Body.IsValid() || !peer.Sight.Kept ) return false;
		for ( int s = 0; s < Sections; s++ )
		{
			if ( peer.Incoming[s] == peer.Shown[s] ) continue;
			if ( !TakeHeavy() ) return true;
			Hand( peer, s );
			return true;
		}
		return false;
	}

	// Parses one section that changed and hands it to its feature; a section over its cap, unreadable, or for another
	// character than the body's shows nothing
	void Hand( PicassoAppearancePeer peer, int section )
	{
		var text = peer.Incoming[section] ?? "";
		peer.Shown[section] = peer.Incoming[section];
		if ( text.Length > CapOf( section ) )
		{
			Log.Warning( $"Picasso: another player's {NameOf( section )} ({text.Length} characters) is over {CapOf( section )}; not shown" );
			text = "";
		}

		// The server's rules are overlays on what shows here: nothing is taken from the player's own saves. A stand-in
		// (no connection) shows everything
		var rules = Scene.GetSystem<PicassoServerRulesSystem>();
		var who = rules is not null ? rules.Find( peer.Id ) : null;
		var id = peer.Id;
		var body = peer.Body;
		var character = peer.Character;
		var sight = peer.Sight;
		switch ( section )
		{
			case LookSection:
				var look = Shown( rules, PicassoAdminCapability.Look, who ) ? ReadLook( text ) : null;
				Looks.ShowRemote( id, body, look is not null && look.Character == character ? look.Look : null, sight );
				return;
			case CosmeticsSection:
				var cosmetics = Shown( rules, PicassoAdminCapability.Cosmetics, who ) ? ReadCosmetics( text ) : null;
				if ( cosmetics is not null ) Allowed( rules, cosmetics.Worn, who );
				Dresser.ShowRemote( id, body, cosmetics is not null && cosmetics.Character == character ? cosmetics.Worn : null, sight );
				return;
			case PaintSection:
				var paint = Shown( rules, PicassoAdminCapability.Paint, who ) ? ReadPaint( text ) : null;
				// Pictures are kept by content: players with the same paint share them
				Paint.ShowRemote( id, body, paint is not null && paint.Model == character ? paint : null, text == "" ? "" : text.Md5(), sight );
				return;
			case EffectsSection:
				// Worn effects and the held weapon's are separate capabilities
				var shown = ReadEffects( text );
				var effects = shown is not null && Shown( rules, PicassoAdminCapability.Effects, who ) ? SourcesOf( shown.Effects ) : null;
				var weapon = shown is not null && Shown( rules, PicassoAdminCapability.WeaponEffects, who ) ? SourcesOf( shown.Weapon ) : null;
				AllowedEffects( rules, effects, who );
				AllowedEffects( rules, weapon, who );
				var scripts = rules is null || who is null || rules.ScriptRuns( who, Math.Max( LongestOf( effects ), LongestOf( weapon ) ) );
				Effects.ShowRemote( id, peer.Player, body, effects, weapon, sight, scripts, rules is null || who is null ? null : rules.BudgetFor( who ) );
				return;
		}
		// Weapon and cosmetic skins share this section: the weapons feature applies the server's rules per item
		_weapons.ShowOn( Scene, PlayerObject( peer ), text );
	}

	static int LongestOf( List<string> sources )
	{
		var longest = 0;
		if ( sources is null ) return longest;
		foreach ( var source in sources ) longest = Math.Max( longest, source.Length );
		return longest;
	}

	// Whether the server's rules let <paramref name="who"/>'s <paramref name="what"/> show here (no rules: everything)
	static bool Shown( PicassoServerRulesSystem rules, string what, Connection who ) => rules is null || who is null || rules.Shows( what, who );

	// Drops the cosmetics the rules forbid for <paramref name="who"/>, and their colours when skins are off
	static void Allowed( PicassoServerRulesSystem rules, List<PicassoCosmetic> worn, Connection who )
	{
		if ( rules is null || who is null || worn is null ) return;
		var skins = rules.Shows( PicassoAdminCapability.CosmeticSkins, who );
		for ( int i = worn.Count - 1; i >= 0; i-- )
		{
			var c = worn[i];
			if ( !rules.ShowsItem( PicassoAdminItemKind.Cosmetic, c.Item, who ) )
			{
				worn.RemoveAt( i );
				continue;
			}
			if ( skins ) continue;
			c.Paint = new PicassoPaint();
			c.Parts.Clear();
		}
	}

	// Drops the effects the rules forbid for <paramref name="who"/>: blocked scripts, and the workshop's when those are off
	static void AllowedEffects( PicassoServerRulesSystem rules, List<string> sources, Connection who )
	{
		if ( rules is null || who is null || sources is null ) return;
		var blocks = rules.HasBlocks( PicassoAdminItemKind.Effect );
		var workshop = rules.Shows( PicassoAdminCapability.WorkshopEffects, who );
		var shared = workshop ? null : Game.ActiveScene.GetSystem<PicassoWorkshopSystem>();
		for ( int i = sources.Count - 1; i >= 0; i-- )
		{
			if ( !blocks && workshop ) break;
			var fingerprint = PicassoFingerprint.Of( sources[i] );
			if ( blocks && !rules.ShowsItem( PicassoAdminItemKind.Effect, fingerprint, who ) ) sources.RemoveAt( i );
			else if ( shared is not null && shared.IsShared( fingerprint ) ) sources.RemoveAt( i );
		}
	}

	// Hands every peer's sections on again when the server's rules change what they may show
	void WatchRules()
	{
		var rules = Scene.GetSystem<PicassoServerRulesSystem>();
		if ( rules is null || rules.Version == _rulesVersion ) return;
		_rulesVersion = rules.Version;
		var items = rules.ItemsVersion != _itemsVersion;
		_itemsVersion = rules.ItemsVersion;
		var budget = rules.EffectBudgetLayers * 1000000 + rules.EffectBudgetLights * 10000 + rules.EffectBudgetSprites;
		var budgetChanged = budget != _budgetKey;
		_budgetKey = budget;
		foreach ( var peer in _peers )
		{
			var mask = rules.MaskOf( rules.Find( peer.Id ) );
			if ( !items && !budgetChanged && mask == peer.RulesMask ) continue;
			peer.RulesMask = mask;
			peer.Reshow();
		}
	}

	// The rules' versions and effect budget last seen (see WatchRules)
	int _rulesVersion = -1;
	int _itemsVersion = -1;
	int _budgetKey = -1;

	// Takes everything shown on a peer's body off it
	void Hide( PicassoAppearancePeer peer )
	{
		Looks.ForgetRemote( peer.Id );
		Dresser.ForgetRemote( peer.Id );
		Paint.ForgetRemote( peer.Id );
		Effects.ForgetRemote( peer.Id );
		var player = PlayerObject( peer );
		if ( player is not null ) _weapons.Forget( Scene, player );
	}

	static GameObject PlayerObject( PicassoAppearancePeer peer )
	{
		if ( peer.Player.IsValid() ) return peer.Player.GameObject;
		return peer.Body.IsValid() ? peer.Body.GameObject : null;
	}

	// Scripts can't declare generic methods, so one reader per section
	static PicassoAppearanceLook ReadLook( string json )
	{
		if ( json == "" ) return null;
		try
		{
			return Json.Deserialize<PicassoAppearanceLook>( json );
		}
		catch ( Exception e )
		{
			Unread( "look", e );
			return null;
		}
	}

	static PicassoAppearanceCosmetics ReadCosmetics( string json )
	{
		if ( json == "" ) return null;
		try
		{
			return Json.Deserialize<PicassoAppearanceCosmetics>( json );
		}
		catch ( Exception e )
		{
			Unread( "cosmetics", e );
			return null;
		}
	}

	static PicassoPaintSave ReadPaint( string json )
	{
		if ( json == "" ) return null;
		try
		{
			return Json.Deserialize<PicassoPaintSave>( json );
		}
		catch ( Exception e )
		{
			Unread( "paint", e );
			return null;
		}
	}

	// The worn and weapon effects sent, or null for none
	static PicassoAppearanceEffects ReadEffects( string json )
	{
		if ( json == "" ) return null;
		try
		{
			return Json.Deserialize<PicassoAppearanceEffects>( json );
		}
		catch ( Exception e )
		{
			Unread( "effects", e );
			return null;
		}
	}

	// The scripts of shares, or null for none
	static List<string> SourcesOf( List<PicassoEffectShare> shares )
	{
		if ( shares is null ) return null;
		var sources = new List<string>();
		foreach ( var share in shares )
			if ( share is not null && share.Source is not null ) sources.Add( share.Source );
		return sources;
	}

	static void Unread( string section, Exception e ) => Log.Warning( $"Picasso: couldn't read another player's {section}: {e.Message}" );

	// ---- Stand-ins

	/// <summary>
	/// Shows an appearance on <paramref name="body"/>, any body (a mannequin, or a copy of a player to check what others
	/// see), as if it were another player's: set its sections in the returned peer's <see cref="PicassoAppearancePeer.Incoming"/>
	/// (for instance from <see cref="Export"/>). It goes when the body does, or with <see cref="DropStandIn"/>.
	/// </summary>
	public PicassoAppearancePeer StandIn( string id, SkinnedModelRenderer body, PlayerController player )
	{
		var peer = PeerOf( id );
		if ( peer is null )
		{
			peer = new PicassoAppearancePeer();
			peer.Id = id;
			_peers.Add( peer );
		}
		Follow( peer, player, body );
		return peer;
	}

	/// <summary>Takes a stand-in's appearance off its body.</summary>
	public void DropStandIn( string id )
	{
		for ( int i = 0; i < _peers.Count; i++ )
		{
			var peer = _peers[i];
			if ( peer.Id != id || peer.Net is not null ) continue;
			Hide( peer );
			_peers.RemoveAt( i );
			return;
		}
	}
}
