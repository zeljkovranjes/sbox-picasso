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

	long _hostMsSeen;
	long _hostOffset;

	public static long UtcMs() => System.DateTime.UtcNow.Ticks / 10000;

	/// <summary>The host's clock (UTC ms) as this machine reckons it.</summary>
	public long HostMs => UtcMs() + _hostOffset;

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
		if ( net is not null && net.HostMs != _hostMsSeen )
		{
			// The host's clock against ours (the one-way delay is left in: well under a beat)
			_hostMsSeen = net.HostMs;
			_hostOffset = IsHost ? 0 : net.HostMs - UtcMs();
		}
		if ( IsHost ) Host.Tick( now );
		Shots();
		SendDefaults();
		ComeBack( now );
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
	// ---- Defaults: "Use this look for every … I spawn" (this player's, kept in a file, sent to the host)

	const string DefaultsPath = "picasso/spawn-defaults.txt";
	PicassoSceneDefaults _defaults;
	PicassoSceneNet _defaultsSentTo;

	/// <summary>Your defaults per kind of thing (read from your file the first time).</summary>
	public PicassoSceneDefaults Defaults
	{
		get
		{
			if ( _defaults is not null ) return _defaults;
			var text = FileSystem.Data.FileExists( DefaultsPath ) ? FileSystem.Data.ReadAllText( DefaultsPath ) : "";
			_defaults = PicassoSceneDefaults.Read( text );
			return _defaults;
		}
	}

	// Once per host (and again after a reconnect): every default you keep, so your spawns get theirs
	void SendDefaults()
	{
		var net = Net;
		if ( net is null || net == _defaultsSentTo || Connection.Local is null ) return;
		_defaultsSentTo = net;
		var defaults = Defaults;
		for ( int i = 0; i < defaults.Idents.Count; i++ ) Send( DefaultFields( defaults.Idents[i], defaults.Designs[i] ), null );
	}

	static string DefaultFields( string ident, string design ) => "op=default.set;i=" + PicassoSceneText.Escape( ident ) + ";d=" + PicassoSceneText.Escape( design ) + ";";

	/// <summary>Keeps <paramref name="o"/>'s design as the look for every one of its kind you spawn from now on; why not, or "".</summary>
	public string UseAsDefault( PicassoSceneObject o )
	{
		var item = o.Item();
		item.Look = o.Look ?? "";
		item.Animation = o.Animation ?? "";
		item.Effects = o.Effects ?? "";
		item.Skin = o.Skin ?? "";
		item.Cosmetics = o.Cosmetics ?? "";
		item.PaintCode = o.PaintCode ?? "";
		var ident = IdentOf( o );
		var design = PicassoSceneText.WriteItem( PicassoSceneDefaults.DesignOf( item ), true );
		var why = Defaults.Set( ident, design );
		if ( why != "" ) return why;
		FileSystem.Data.WriteAllText( DefaultsPath, Defaults.Write() );
		Send( DefaultFields( ident, design ), null );
		return "";
	}

	/// <summary>What kind of thing <paramref name="o"/> is, as its defaults are kept: the same for every copy spawned.</summary>
	public static string IdentOf( PicassoSceneObject o )
	{
		if ( o is null || !o.IsValid() ) return "";
		var ident = PicassoScenesHost.IdentOf( o.GameObject );
		return ident != "" ? ident : o.Item().Source;
	}

	/// <summary>New spawns of <paramref name="ident"/> come out as made again.</summary>
	public void ClearDefault( string ident )
	{
		Defaults.Clear( ident );
		FileSystem.Data.WriteAllText( DefaultsPath, Defaults.Write() );
		Send( "op=default.clear;i=" + PicassoSceneText.Escape( ident ) + ";", null );
	}

	/// <summary>Whether you keep a default for <paramref name="ident"/>.</summary>
	public bool HasDefault( string ident ) => Defaults.Of( ident ) != "";

	// ---- Back to original

	static readonly string[] TextFields = new string[] { "look", "anim", "fx", "skin", "cos", "paint" };

	/// <summary>
	/// Puts <paramref name="o"/> back as it was before Picasso changed it (its captured original: design gone, its own
	/// physics back; where it stands now stays). Returns the step that undoes it (null when there was nothing to do).
	/// </summary>
	public PicassoScenesStep Restore( PicassoSceneObject o )
	{
		if ( o is null || (o.Original ?? "") == "" ) return null;
		var step = new PicassoScenesStep();
		step.Label = "Back to original";
		step.SceneId = o.SceneId;
		var before = o.Record;
		var original = PicassoSceneText.ReadItem( o.Original );
		var item = o.Item();
		var after = item.Copy();
		PicassoSceneDefaults.CopyDesign( original, after );
		after.Frozen = original.Frozen;
		after.Gravity = original.Gravity;
		after.Solid = original.Solid;
		after.Paused = original.Paused;
		after.Scale = original.Scale;
		var afterText = PicassoSceneText.WriteItem( after, false );
		if ( afterText != before )
		{
			step.Add( o.Key, "set", "", before, afterText );
			Send( "op=set;id=" + PicassoSceneText.Escape( o.Key ) + ";item=" + PicassoSceneText.Escape( afterText ) + ";", null );
		}
		for ( int i = 0; i < TextFields.Length; i++ )
		{
			var field = TextFields[i];
			var text = PicassoScenesEditor.TextOf( o, field );
			if ( text == "" ) continue;
			step.Add( o.Key, "text", field, text, "" );
			Send( "op=text;id=" + PicassoSceneText.Escape( o.Key ) + ";f=" + field + ";t=;n=;", null );
		}
		return step.Keys.Count > 0 ? step : null;
	}

	/// <summary>Plays a step of "set" and "text" changes forwards or back (an Undo from a toast outside the editor).</summary>
	public void Replay( PicassoScenesStep step, bool back )
	{
		if ( step is null ) return;
		for ( int j = 0; j < step.Keys.Count; j++ )
		{
			var i = back ? step.Keys.Count - 1 - j : j;
			var record = back ? step.Befores[i] : step.Afters[i];
			var key = PicassoSceneText.Escape( step.Keys[i] );
			if ( step.Ops[i] == "set" ) Send( "op=set;id=" + key + ";item=" + PicassoSceneText.Escape( record ) + ";", null );
			else if ( step.Ops[i] == "text" ) Send( "op=text;id=" + key + ";f=" + step.Fields[i] + ";t=" + PicassoSceneText.Escape( record ) + ";n=;", null );
		}
	}

	/// <summary>Whether <paramref name="o"/> differs from its original (Back to original has something to do).</summary>
	public static bool IsChanged( PicassoSceneObject o )
	{
		if ( o is null || (o.Original ?? "") == "" ) return false;
		var item = o.Item();
		var original = PicassoSceneText.ReadItem( o.Original );
		return PicassoSceneRules.IsDesigned( item ) || (o.Look ?? "") != "" || (o.Animation ?? "") != "" || (o.Effects ?? "") != "" || (o.Skin ?? "") != ""
			|| (o.Cosmetics ?? "") != "" || (o.PaintCode ?? "") != "" || item.Frozen != original.Frozen || item.Scale != original.Scale;
	}

	// ---- Coming back from the Models window with a model to place

	PicassoSceneItem _placing;
	float _comeBackAt = -1f;

	/// <summary>Opens Scenes again (the Models window closes itself after a pick) and starts placing <paramref name="item"/>.</summary>
	public void ComeBackPlacing( PicassoSceneItem item )
	{
		_placing = item;
		_comeBackAt = RealTime.Now + 0.05f;
	}

	/// <summary>The item waiting to be placed (taken once by the Scenes page), or null.</summary>
	public PicassoSceneItem TakePlacing()
	{
		if ( _comeBackAt >= 0f ) return null;
		var item = _placing;
		_placing = null;
		return item;
	}

	void ComeBack( float now )
	{
		if ( _comeBackAt < 0f || now < _comeBackAt ) return;
		_comeBackAt = -1f;
		var menus = Scene.GetSystem<PicassoMenuSystem>();
		var menu = menus is null ? null : menus.OpenMenu();
		if ( menu is not null ) menu.PickSection( "scenes" );
	}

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
