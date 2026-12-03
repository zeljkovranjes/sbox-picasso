/// <summary>
/// The world editor's shared state on every machine (GameObjectSystem, after the menu's key at StartUpdate 10): the
/// network object (<see cref="PicassoSceneNet"/>, spawned by the host), the scenes in the world, every Picasso object
/// found (<see cref="Objects"/>, looked up again twice a second), requests to the host with their answers, and its
/// parts: the host's checks and spawning (<see cref="Host"/>), what every machine shows of each object
/// (<see cref="View"/>), the map's own objects as the World changed them (<see cref="World"/>), the collaborators' cursors (<see cref="Presence"/>) and the "Modify with Picasso" prompt in
/// play (<see cref="Prompt"/>). It installs the admin's scene list and opener on the server rules.
/// </summary>
public sealed class PicassoScenesSystem : GameObjectSystem
{
	const float ScanSeconds = 0.5f;
	const float LookSeconds = 1f;

	PicassoSceneNet _net;
	float _lookedAt = -10f;
	float _scannedAt = -10f;
	string _sharesText = "";
	int _serial;
	Dictionary<int, System.Action<string>> _waiting = new Dictionary<int, System.Action<string>>();
	Dictionary<string, PicassoSceneObject> _byKey = new Dictionary<string, PicassoSceneObject>();

	public PicassoScenesSystem( Scene scene ) : base( scene )
	{
		Host = new PicassoScenesHost( this );
		View = new PicassoScenesView( this );
		Presence = new PicassoScenesPresence( this );
		Prompt = new PicassoScenesPrompt( this );
		World = new PicassoScenesWorld( this );
		Studio = new PicassoScenesStudio();
		// Only in a game's scene: the editor's scene can't keep a script listener across a reload
		if ( scene.IsEditor ) return;
		Listen( GameObjectSystem.Stage.StartUpdate, 10, Update, "PicassoScenes" );
	}

	public PicassoScenesHost Host { get; private set; }
	public PicassoScenesView View { get; private set; }
	public PicassoScenesPresence Presence { get; private set; }
	public PicassoScenesPrompt Prompt { get; private set; }
	public PicassoScenesWorld World { get; private set; }
	/// <summary>The editor's studio light on what is picked (this machine only).</summary>
	public PicassoScenesStudio Studio { get; private set; }

	/// <summary>Every Picasso object in the world, as last looked up.</summary>
	public List<PicassoSceneObject> Objects { get; private set; } = new List<PicassoSceneObject>();

	/// <summary>The scenes in the world, as the host last sent them.</summary>
	public PicassoSceneShares Shares { get; private set; } = new PicassoSceneShares();

	/// <summary>Goes up whenever <see cref="Shares"/> or <see cref="Objects"/> changed (pages rebuild their lists on it).</summary>
	public int Changes { get; private set; }

	/// <summary>The scene the local editor adds to (its id; "" before one is picked).</summary>
	public string Working { get; set; } = "";

	/// <summary>An object to open the editor on (the prompt's key), taken by the Scenes page when it opens.</summary>
	public string Wanted { get; set; } = "";

	public bool IsHost => !Networking.IsActive || Networking.IsHost;

	public PicassoSceneNet Net => _net is not null && _net.IsValid() ? _net : null;

	/// <summary>Your Steam id ("" before there is a connection).</summary>
	public string Me => Connection.Local is null ? "" : Connection.Local.SteamId.ToString();

	public string MyName => Connection.Local is null ? "" : Connection.Local.DisplayName ?? "";

	/// <summary>Whether you may use the world editor on this server ("" when you may, else why not).</summary>
	public string Refusal()
	{
		var rules = Scene.GetSystem<PicassoServerRulesSystem>();
		return rules is null || Connection.Local is null ? "" : rules.Refusal( "scenes", Connection.Local );
	}

	/// <summary>Whether you have no caps (the host, or a Sandbox admin).</summary>
	public bool Unlimited => Connection.Local is null || PicassoScenesHost.IsUnlimited( Connection.Local );

	void Update()
	{
		if ( !Game.IsPlaying || Scene != Game.ActiveScene ) return;
		var now = RealTime.Now;
		if ( Net is null && now - _lookedAt >= LookSeconds )
		{
			_lookedAt = now;
			FindNet();
		}
		if ( now - _scannedAt >= ScanSeconds )
		{
			_scannedAt = now;
			Scan();
			Link();
		}
		var net = Net;
		if ( net is not null && (net.Shares ?? "") != _sharesText )
		{
			_sharesText = net.Shares ?? "";
			Shares = PicassoSceneShares.Read( _sharesText );
			Changes++;
		}
		if ( IsHost ) Host.Tick( now );
		Shots();
		View.Tick();
		World.Tick();
		Presence.Tick( now );
		Prompt.Tick();
	}

	// Your shots that hit a scene object running a script (the effects runtime queues them): to the host, for OnShot everywhere
	void Shots()
	{
		var effects = Scene.GetSystem<PicassoEffectsSystem>();
		var net = Net;
		if ( effects is null || net is null ) return;
		for ( int i = 0; i < 4; i++ )
		{
			var id = effects.TakeObjectShot();
			if ( string.IsNullOrEmpty( id ) ) return;
			if ( !id.StartsWith( "scene-" ) ) continue;
			var key = id.Substring( 6 );
			if ( IsHost ) Host.Act( net, Connection.Local, key, "shot" );
			else net.Act( key, "shot" );
		}
	}

	void FindNet()
	{
		_net = Scene.GetAllComponents<PicassoSceneNet>().FirstOrDefault();
		if ( _net is not null || !IsHost ) return;
		var holder = new GameObject( true, "Picasso scenes" );
		holder.Flags = holder.Flags | GameObjectFlags.NotSaved;
		_net = holder.Components.Create<PicassoSceneNet>();
		if ( Networking.IsActive ) holder.NetworkSpawn();
	}

	void Scan()
	{
		var count = Objects.Count;
		Objects.Clear();
		_byKey.Clear();
		foreach ( var found in Scene.GetAllComponents<PicassoSceneObject>() )
		{
			if ( !found.IsValid() ) continue;
			Objects.Add( found );
			_byKey[found.Key] = found;
		}
		if ( Objects.Count != count ) Changes++;
	}

	/// <summary>The Picasso object with id <paramref name="key"/>, or null.</summary>
	public PicassoSceneObject ObjectOf( string key )
	{
		if ( string.IsNullOrEmpty( key ) ) return null;
		if ( _byKey.ContainsKey( key ) && _byKey[key].IsValid() ) return _byKey[key];
		Scan();
		return _byKey.ContainsKey( key ) ? _byKey[key] : null;
	}

	/// <summary>The Picasso object on <paramref name="go"/> or above it, or null.</summary>
	public static PicassoSceneObject OnObject( GameObject go )
	{
		if ( !go.IsValid() ) return null;
		return go.Components.Get<PicassoSceneObject>( FindMode.EverythingInSelfAndAncestors );
	}

	/// <summary>How many objects of scene owner <paramref name="owner"/> count against <paramref name="capKey"/>.</summary>
	public int CountOf( string owner, string capKey )
	{
		var count = 0;
		for ( int i = 0; i < Objects.Count; i++ )
		{
			var o = Objects[i];
			if ( o.IsValid() && o.Owner == owner && PicassoSceneRules.CapKey( PicassoSceneText.Get( PicassoSceneText.Fields( o.Record ), "k" ) ) == capKey ) count++;
		}
		return count;
	}

	/// <summary>A player's cap for <paramref name="capKey"/> (-1: none), as the host set it.</summary>
	public int CapOf( string capKey, string steam )
	{
		var rules = Scene.GetSystem<PicassoServerRulesSystem>();
		return rules is null ? PicassoSceneRules.DefaultCap( capKey ) : rules.SceneCapOf( capKey, steam );
	}

	// ---- Requests

	/// <summary>
	/// Sends request <paramref name="fields"/> (a <see cref="PicassoSceneText"/> record without its serial) to the host;
	/// <paramref name="answered"/> (may be null) gets the answer record ("r=ok;…" or "r=no;t=why;").
	/// </summary>
	public void Send( string fields, System.Action<string> answered )
	{
		_serial++;
		if ( answered is not null ) _waiting[_serial] = answered;
		var text = "s=" + _serial + ";" + fields;
		if ( IsHost )
		{
			Host.Receive( Net, Connection.Local, text );
			return;
		}
		var net = Net;
		if ( net is null )
		{
			Delivered( _serial, "r=no;t=" + PicassoSceneText.Escape( "Not connected to the host yet." ) + ";" );
			return;
		}
		net.Request( text );
	}

	/// <summary>An answer from the host (only the host's are taken).</summary>
	public void Answered( Connection from, int serial, string text )
	{
		if ( from is not null && !from.IsHost ) return;
		Delivered( serial, text );
	}

	public void Delivered( int serial, string text )
	{
		if ( !_waiting.ContainsKey( serial ) ) return;
		var answered = _waiting[serial];
		_waiting.Remove( serial );
		answered.Invoke( text ?? "" );
	}

	// ---- The admin's view of scenes

	/// <summary>The scenes Steam id <paramref name="steam"/> owns.</summary>
	public List<PicassoSceneShare> ScenesOf( string steam ) => Shares.OwnedBy( steam );

	/// <summary>Opens the Scenes editor on scene <paramref name="id"/> (the admin's player page, the scene list).</summary>
	public void OpenScene( string id )
	{
		Working = id ?? "";
		Wanted = "";
		var menus = Scene.GetSystem<PicassoMenuSystem>();
		var menu = menus is null ? null : menus.OpenMenu();
		if ( menu is not null ) menu.PickSection( "scenes" );
	}

	/// <summary>Opens the Scenes editor on object <paramref name="key"/> (the prompt's key).</summary>
	public void OpenOn( string key )
	{
		Wanted = key ?? "";
		var menus = Scene.GetSystem<PicassoMenuSystem>();
		var menu = menus is null ? null : menus.OpenMenu();
		if ( menu is not null ) menu.PickSection( "scenes" );
	}

	// The server window lists a player's scenes and opens one through these (it never names Scenes' types)
	void Link()
	{
		var rules = Scene.GetSystem<PicassoServerRulesSystem>();
		if ( rules is null ) return;
		if ( rules.ScenesOf is null )
		{
			System.Func<string, List<PicassoAdminSceneInfo>> list = Infos;
			rules.ScenesOf = list;
		}
		if ( rules.SceneOpener is null )
		{
			System.Action<string> open = OpenScene;
			rules.SceneOpener = open;
		}
	}

	List<PicassoAdminSceneInfo> Infos( string steam )
	{
		var list = new List<PicassoAdminSceneInfo>();
		foreach ( var share in Shares.OwnedBy( steam ?? "" ) )
		{
			var info = new PicassoAdminSceneInfo();
			info.Id = share.Id;
			info.Name = share.Name;
			info.Open = share.Open && !share.Closed;
			for ( int i = 0; i < Objects.Count; i++ )
				if ( Objects[i].IsValid() && Objects[i].SceneId == share.Id ) info.Objects++;
			list.Add( info );
		}
		return list;
	}
}
