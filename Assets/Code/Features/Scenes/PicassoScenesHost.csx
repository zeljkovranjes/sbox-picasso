/// <summary>
/// The host's side of the world editor: every request passes a token bucket per connection first (edits 20 a second
/// after a burst of 80, drags 40, cursors 20; the host's own are free), then the server's "scenes" rule, the scene's
/// owner and invitations, the object's locks (an owner's lock, a live edit lock), Sandbox's prop protection, the caps
/// (the scene owner's, none for the host and Sandbox admins) and <see cref="PicassoSceneRules.Clean"/>. Only then does
/// it spawn (real networked objects with Sandbox's own components: <c>Prop</c>, <c>Rigidbody</c>, <c>Ownable</c>,
/// <c>PointLightEntity</c>, the game's NPC prefabs), change or delete, and write the synced state. Edit locks last
/// <see cref="PicassoSceneAccess.LeaseSeconds"/> unless the holder's cursor renews them, and go with the holder.
/// Every change goes into <see cref="History"/> with who made it, for the host to put back.
/// </summary>
public sealed class PicassoScenesHost
{
	public const float LoadSeconds = 30f;
	public const int MostRequest = 400000;
	public const int MostScenesEach = 8;
	public const string WorldId = "world";
	const string BulbModel = "models/sbox/industrial/light_bulb_fitting/light_bulb_fitting.vmdl";

	PicassoScenesSystem _system;
	PicassoTokenBuckets _requests = new PicassoTokenBuckets( 20f, 80f );
	PicassoTokenBuckets _drags = new PicassoTokenBuckets( 40f, 40f );
	PicassoTokenBuckets _cursors = new PicassoTokenBuckets( 20f, 20f );
	PicassoTokenBuckets _uses = new PicassoTokenBuckets( 4f, 4f );
	PicassoTokenBuckets _touches = new PicassoTokenBuckets( 4f, 4f );
	Dictionary<string, float> _leases = new Dictionary<string, float>();
	// What an object was when its editor took it (before any drag), for the history of a move
	Dictionary<string, string> _before = new Dictionary<string, string>();
	List<PicassoScenesSpawn> _spawning = new List<PicassoScenesSpawn>();
	List<GameObject> _settling = new List<GameObject>();
	List<int> _settleFrames = new List<int>();
	PicassoSceneShares _shares = new PicassoSceneShares();
	PicassoSceneMapEdits _world = new PicassoSceneMapEdits();
	float _clockAt = -10f;
	float _heldAt = -10f;
	HashSet<string> _held = new HashSet<string>();
	bool _started;
	bool _sharesDirty;
	bool _worldDirty;
	float _checkedAt;

	public PicassoScenesHost( PicassoScenesSystem system )
	{
		_system = system;
	}

	public PicassoSceneHistory History { get; private set; } = new PicassoSceneHistory();

	/// <summary>Requests dropped by the meter or for size, and refused by the checks (for probes).</summary>
	public int Dropped { get; private set; }
	public int Refused { get; private set; }

	/// <summary>No caps and every scene open: the host, and Sandbox admins.</summary>
	public static bool IsUnlimited( Connection c ) => c is not null && (c.IsHost || Permissions.Has( c, Permissions.Admin ));

	Scene Scene => _system.Scene;

	// ---- Every frame

	public void Tick( float now )
	{
		var net = _system.Net;
		if ( net is null ) return;
		if ( !_started ) Start( net );
		if ( now - _clockAt >= 1f )
		{
			_clockAt = now;
			net.HostMs = PicassoScenesSystem.UtcMs();
		}

		for ( int i = _spawning.Count - 1; i >= 0; i-- )
		{
			var spawn = _spawning[i];
			if ( spawn.Loaded )
			{
				_spawning.RemoveAt( i );
				Finish( spawn );
			}
			else if ( now - spawn.Since > LoadSeconds )
			{
				_spawning.RemoveAt( i );
				Reply( spawn.Caller, spawn.Serial, No( "It took too long to load on the host. Try again." ) );
			}
		}

		// Components that set themselves up once enabled (a prop's body, a ragdoll) get their physics a frame later too
		for ( int i = _settling.Count - 1; i >= 0; i-- )
		{
			var go = _settling[i];
			var o = go.IsValid() ? go.Components.Get<PicassoSceneObject>() : null;
			if ( o is not null ) ApplyHost( go, o.Item(), o.LockedBy != "", o.OriginalTint );
			_settleFrames[i]--;
			if ( o is null || _settleFrames[i] <= 0 )
			{
				_settling.RemoveAt( i );
				_settleFrames.RemoveAt( i );
			}
		}

		// Being edited (someone holds its lock): frozen and still while held, its own state back when let go
		if ( now - _heldAt >= 0.1f )
		{
			_heldAt = now;
			for ( int i = 0; i < _system.Objects.Count; i++ )
			{
				var o = _system.Objects[i];
				if ( !o.IsValid() ) continue;
				var held = o.LockedBy != "";
				var key = o.Key;
				if ( held == _held.Contains( key ) ) continue;
				if ( held ) _held.Add( key );
				else _held.Remove( key );
				ApplyHost( o.GameObject, o.Item(), held, o.OriginalTint );
			}
		}

		Touches( now );
		if ( now - _checkedAt >= 1f )
		{
			_checkedAt = now;
			CheckLocks( now );
			NewSpawns();
			_requests.Prune( now );
			_drags.Prune( now );
			_cursors.Prune( now );
			_uses.Prune( now );
			_touches.Prune( now );
		}

		if ( _sharesDirty )
		{
			_sharesDirty = false;
			net.Shares = _shares.Write();
		}
		if ( _worldDirty )
		{
			_worldDirty = false;
			net.World = _world.Write();
			net.WorldMap = PicassoScenesWorld.MapName( Scene );
		}
	}

	// A new host keeps what the last one left on the network object; the World is the host's scene
	void Start( PicassoSceneNet net )
	{
		_started = true;
		_shares = PicassoSceneShares.Read( net.Shares ?? "" );
		if ( (net.WorldMap ?? "") == PicassoScenesWorld.MapName( Scene ) ) _world = PicassoSceneMapEdits.Read( net.World ?? "" );
		var world = _shares.Find( WorldId );
		if ( world is null )
		{
			world = new PicassoSceneShare();
			world.Id = WorldId;
			world.Name = "World";
			_shares.All.Insert( 0, world );
		}
		world.Owner = _system.Me;
		world.OwnerName = _system.MyName;
		_sharesDirty = true;
	}

	// Edit locks end when their lease runs out or their holder leaves
	void CheckLocks( float now )
	{
		var connected = new HashSet<string>();
		foreach ( var c in Connection.All ) connected.Add( c.SteamId.ToString() );
		if ( Connection.Local is not null ) connected.Add( _system.Me );
		foreach ( var o in _system.Objects )
		{
			if ( !o.IsValid() || o.LockedBy == "" ) continue;
			var key = o.Key;
			var over = !_leases.ContainsKey( key ) || _leases[key] < now;
			if ( !over && connected.Contains( o.LockedBy ) ) continue;
			o.LockedBy = "";
			o.LockedName = "";
			_leases.Remove( key );
			_before.Remove( key );
		}
	}

	// ---- Requests

	/// <summary>A request from <paramref name="caller"/>: metered, checked, done, answered.</summary>
	public void Receive( PicassoSceneNet net, Connection caller, string text )
	{
		if ( caller is null || !_system.IsHost ) return;
		if ( !caller.IsHost && !_requests.Take( caller.Id.ToString(), RealTime.Now ) )
		{
			Dropped++;
			return;
		}
		if ( string.IsNullOrEmpty( text ) || text.Length > MostRequest )
		{
			Dropped++;
			return;
		}
		var f = PicassoSceneText.Fields( text );
		var serial = (int)PicassoSceneText.Whole( PicassoSceneText.Get( f, "s" ), 0 );
		var answer = Handle( caller, f, serial );
		if ( answer is null ) return;
		if ( answer.StartsWith( "r=no" ) ) Refused++;
		Reply( caller, serial, answer );
	}

	void Reply( Connection to, int serial, string text )
	{
		if ( to is null ) return;
		if ( !Networking.IsActive || (Connection.Local is not null && to.Id == Connection.Local.Id) )
		{
			_system.Delivered( serial, text );
			return;
		}
		var net = _system.Net;
		if ( net is null ) return;
		using ( Rpc.FilterInclude( to ) ) net.Answer( serial, text );
	}

	static string Ok( string id ) => "r=ok;id=" + PicassoSceneText.Escape( id ) + ";";
	static string No( string why ) => "r=no;t=" + PicassoSceneText.Escape( why ) + ";";

	// The answer, or null when it comes later (a spawn waiting on its model)
	string Handle( Connection caller, Dictionary<string, string> f, int serial )
	{
		string op = PicassoSceneText.Get( f, "op" );
		var steam = caller.SteamId.ToString();
		var super = IsUnlimited( caller );
		var id = PicassoSceneText.Get( f, "id" );
		if ( op == "unlock" ) return Unlock( caller, id );

		var rules = Scene.GetSystem<PicassoServerRulesSystem>();
		var refusal = rules is null ? "" : rules.Refusal( "scenes", caller );
		if ( refusal != "" ) return No( refusal );

		switch ( op )
		{
			case "scene.new": return NewScene( caller, PicassoSceneText.Get( f, "t" ) );
			case "scene.set": return SetScene( caller, id, f );
			case "scene.clear": return ClearScene( caller, id, PicassoSceneText.Get( f, "v" ) == "1" );
			case "spawn": return Spawn( caller, serial, f );
			case "adopt": return Adopt( caller, id, PicassoSceneText.Get( f, "scene" ) );
			case "map": return Map( caller, f );
			case "default.set": return SetDefault( caller, PicassoSceneText.Get( f, "i" ), PicassoSceneText.Get( f, "d" ) );
			case "default.clear":
				if ( _defaults.ContainsKey( steam ) ) _defaults[steam].Clear( PicassoSceneText.Get( f, "i" ) );
				return Ok( "" );
			case "history.revert":
				if ( !caller.IsHost ) return No( "Only the server owner can put changes back." );
				return Revert( History.Find( (int)PicassoSceneText.Whole( id, 0 ) ) );
			case "history.player":
				if ( !caller.IsHost ) return No( "Only the server owner can put changes back." );
				var all = History.ByPlayer( id );
				var put = 0;
				for ( int i = 0; i < all.Count; i++ )
					if ( Revert( all[i] ).StartsWith( "r=ok" ) ) put++;
				return Ok( put.ToString() );
		}

		var o = _system.ObjectOf( id );
		if ( o is null ) return No( "This object is gone." );
		var why = Access( o, caller, steam, super );
		if ( op == "lock" )
		{
			if ( why != "" ) return No( why );
			o.LockedBy = steam;
			o.LockedName = caller.DisplayName ?? "";
			_leases[o.Key] = RealTime.Now + PicassoSceneAccess.LeaseSeconds;
			if ( !_before.ContainsKey( o.Key ) ) _before[o.Key] = Snapshot( o );
			return Ok( o.Key );
		}
		if ( op == "pin" )
		{
			if ( !PicassoSceneAccess.MayPin( o.Owner, steam, super ) && !PicassoSceneAccess.MayPin( o.Maker, steam, super ) ) return No( "Only its owner can lock it." );
			var pinned = PicassoSceneText.Get( f, "v" ) == "1";
			if ( o.Pinned == pinned ) return Ok( o.Key );
			var before = Snapshot( o );
			o.Pinned = pinned;
			Record( caller, o, "set", "", (pinned ? "Locked " : "Unlocked ") + NameOf( o ), before, Snapshot( o ) );
			return Ok( o.Key );
		}
		if ( why != "" ) return No( why );
		switch ( op )
		{
			case "move": return Move( caller, o, PicassoSceneText.ReadItem( PicassoSceneText.Get( f, "item" ) ) );
			case "set": return Set( caller, o, PicassoSceneText.ReadItem( PicassoSceneText.Get( f, "item" ) ) );
			case "text":
				var answer = Text( caller, o, PicassoSceneText.Get( f, "f" ), PicassoSceneText.Get( f, "t" ), PicassoSceneText.Get( f, "n" ) );
				if ( answer.StartsWith( "r=ok" ) && PicassoSceneText.Get( f, "f" ) == "anim" ) o.AnimStart = StartOf( PicassoSceneText.Get( f, "st" ) );
				return answer;
			case "anim.start":
				// Play together: the picked characters restart on one shared beat
				o.AnimStart = StartOf( PicassoSceneText.Get( f, "st" ) );
				return Ok( o.Key );
			case "delete":
				Record( caller, o, "delete", "", "Deleted " + NameOf( o ), FullRecord( o ), "" );
				o.GameObject.Destroy();
				return Ok( id );
		}
		return No( "Unknown request." );
	}

	/// <summary>Why <paramref name="caller"/> may not change <paramref name="o"/> now ("" when they may).</summary>
	string Access( PicassoSceneObject o, Connection caller, string steam, bool super )
	{
		var share = _shares.Find( o.SceneId );
		var allows = share is null ? (o.Owner == steam || o.Maker == steam) : share.MayEdit( steam, super );
		var over = !_leases.ContainsKey( o.Key ) || _leases[o.Key] < RealTime.Now;
		var why = PicassoSceneAccess.EditRefusal( o.Owner, o.Pinned, o.LockedBy, o.LockedName, over, steam, super, allows );
		if ( why != "" || super ) return why;
		// Sandbox's prop protection still holds, and the server owner's own things are theirs
		if ( !OwnableExtensions.HasAccess( o.GameObject, caller ) ) return "Sandbox's prop protection keeps this to its owner.";
		var ownable = o.GameObject.Components.Get<Ownable>();
		if ( ownable is not null && ownable.Owner is not null && ownable.Owner.IsHost && share is not null && !share.MayEdit( steam, false ) ) return "This belongs to the server owner.";
		return "";
	}

	string Unlock( Connection caller, string id )
	{
		var o = _system.ObjectOf( id );
		if ( o is null ) return Ok( id );
		var steam = caller.SteamId.ToString();
		if ( o.LockedBy != steam && !IsUnlimited( caller ) ) return No( "Someone else is editing it." );
		o.LockedBy = "";
		o.LockedName = "";
		_leases.Remove( o.Key );
		_before.Remove( o.Key );
		return Ok( id );
	}

	// ---- Scenes

	string NewScene( Connection caller, string name )
	{
		var steam = caller.SteamId.ToString();
		if ( !IsUnlimited( caller ) && _shares.OwnedBy( steam ).Count >= MostScenesEach ) return No( "You have " + MostScenesEach + " scenes here. Delete one to start another." );
		if ( _shares.All.Count >= PicassoSceneShares.MostScenes ) return No( "This server has too many scenes. Ask the host to delete some." );
		var share = new PicassoSceneShare();
		share.Id = System.Guid.NewGuid().ToString();
		share.Owner = steam;
		share.OwnerName = caller.DisplayName ?? "";
		share.Name = PicassoSceneRules.CleanName( name );
		if ( share.Name == "" ) share.Name = "Scene " + (_shares.OwnedBy( steam ).Count + 1);
		_shares.All.Add( share );
		_sharesDirty = true;
		return Ok( share.Id );
	}

	string SetScene( Connection caller, string id, Dictionary<string, string> f )
	{
		var share = _shares.Find( id );
		if ( share is null ) return No( "This scene is gone." );
		if ( share.Owner != caller.SteamId.ToString() && !IsUnlimited( caller ) ) return No( "Only the scene's owner can change who may edit it." );
		var line = PicassoSceneText.Get( f, "share" );
		var changed = PicassoSceneShare.Read( line );
		if ( changed is null ) return No( "Unknown request." );
		share.Name = changed.Name != "" ? changed.Name : share.Name;
		share.Open = changed.Open;
		share.Closed = changed.Closed;
		share.Members = changed.Members;
		share.Names = changed.Names;
		_sharesDirty = true;
		return Ok( id );
	}

	string ClearScene( Connection caller, string id, bool remove )
	{
		var share = _shares.Find( id );
		if ( share is null ) return No( "This scene is gone." );
		if ( share.Owner != caller.SteamId.ToString() && !IsUnlimited( caller ) ) return No( "Only the scene's owner can delete it." );
		foreach ( var o in _system.Objects.ToList() )
		{
			if ( !o.IsValid() || o.SceneId != id ) continue;
			Record( caller, o, "delete", "", "Deleted " + NameOf( o ), FullRecord( o ), "" );
			o.GameObject.Destroy();
		}
		if ( remove && id != WorldId )
		{
			_shares.All.Remove( share );
			_sharesDirty = true;
		}
		return Ok( id );
	}

	// ---- Spawning

	string Spawn( Connection caller, int serial, Dictionary<string, string> f )
	{
		var steam = caller.SteamId.ToString();
		var super = IsUnlimited( caller );
		var share = _shares.Find( PicassoSceneText.Get( f, "scene" ) );
		if ( share is null ) return No( "Pick or start a scene first." );
		if ( !share.MayEdit( steam, super ) ) return No( "This scene's owner hasn't invited you to add to it." );
		var item = PicassoSceneText.ReadItem( PicassoSceneText.Get( f, "item" ) );
		var bad = PicassoSceneRules.Clean( item );
		if ( bad != "" ) return No( bad );
		var capKey = PicassoSceneRules.CapKey( item.Kind );
		var cap = CapFor( capKey, share, caller );
		var full = PicassoSceneRules.CapRefusal( capKey, _system.CountOf( share.Owner, capKey ), cap );
		if ( full != "" ) return No( full );
		var refused = ModelRefusal( caller, item );
		if ( refused != "" ) return No( refused );

		var spawn = new PicassoScenesSpawn();
		spawn.Caller = caller;
		spawn.Serial = serial;
		spawn.Share = share;
		spawn.Item = item;
		spawn.Sit = PicassoSceneText.Get( f, "sit" ) == "1";
		spawn.Since = RealTime.Now;
		var colon = item.Source.IndexOf( ':' );
		var type = colon > 0 ? item.Source.Substring( 0, colon ) : "";
		var path = colon > 0 ? item.Source.Substring( colon + 1 ) : "";
		if ( type == "prop" ) spawn.Prop = new PropSpawner( path );
		else if ( type == "mount" || type == "npcmount" ) spawn.Mount = new MountSpawner( path, null );
		else if ( type == "npcpkg" ) spawn.Prop = new PropSpawner( path );
		else if ( type == "entity" ) spawn.Entity = new EntitySpawner( path );
		else if ( type == "mountprefab" ) spawn.MountPrefab = new MountPrefabSpawner( path );
		else
		{
			// Made here and now: characters, lights, paint
			var go = item.Kind == PicassoSceneRules.Npc ? MakeCharacter( item, path )
				: item.Kind == PicassoSceneRules.Light ? MakeLight( item )
				: MakePaint( item, PicassoSceneText.Get( f, "at" ) );
			if ( go is null ) return No( "This couldn't be made here." );
			return Placed( spawn, go );
		}
		_spawning.Add( spawn );
		return null;
	}

	int CapFor( string capKey, PicassoSceneShare share, Connection caller )
	{
		if ( IsUnlimited( caller ) ) return -1;
		foreach ( var c in Connection.All )
			if ( c.SteamId.ToString() == share.Owner && IsUnlimited( c ) ) return -1;
		return _system.CapOf( capKey, share.Owner );
	}

	// The host's own model checks: the server's blocked props and games, the body models it allows
	string ModelRefusal( Connection caller, PicassoSceneItem item )
	{
		var rules = Scene.GetSystem<PicassoServerRulesSystem>();
		var colon = item.Source.IndexOf( ':' );
		if ( colon <= 0 ) return "";
		var type = item.Source.Substring( 0, colon );
		var path = item.Source.Substring( colon + 1 );
		if ( type == "prop" && rules is not null ) return rules.ItemRefusal( "prop", path.ToLowerInvariant(), caller );
		if ( type == "mount" || type == "mountprefab" )
		{
			var rest = path.Substring( 8 );
			var game = rest.Substring( 0, rest.IndexOf( '/' ) );
			return rules is null ? "" : rules.ItemRefusal( "mount", game, caller );
		}
		if ( type == "entity" ) return PicassoSceneCatalog.IndexOf( PicassoSceneCatalog.Npcs(), path ) >= 0 ? "" : "This entity isn't offered here.";
		if ( type == "npcmount" )
		{
			var rest = path.Substring( 8 );
			var game = rest.Substring( 0, rest.IndexOf( '/' ) );
			var mount = rules is null ? "" : rules.ItemRefusal( "mount", game, caller );
			if ( mount != "" ) return mount;
			return rules is null ? "" : rules.ModelRefusal( PicassoAdminModelRules.SourceMount, "", path, "", "", caller ) ?? "";
		}
		if ( type == "npcpkg" ) return rules is null ? "" : rules.ModelRefusal( PicassoAdminModelRules.SourceWorkshop, path, "", "", "", caller ) ?? "";
		if ( type == "npc" )
		{
			if ( PicassoSceneCatalog.IndexOf( PicassoSceneCatalog.Bodies(), path ) >= 0 ) return "";
			if ( !FileSystem.Mounted.FileExists( path + "_c" ) ) return "The host doesn't have this model.";
			return rules is null ? "" : rules.ModelRefusal( "game", "", path, "", "", caller );
		}
		return "";
	}

	void Finish( PicassoScenesSpawn spawn )
	{
		var item = spawn.Item;
		var place = PlaceOf( item );
		GameObject go = null;
		if ( spawn.Prop is not null || spawn.Mount is not null )
		{
			var model = spawn.Prop is not null ? spawn.Prop.Model : spawn.Mount.Model;
			// A character's body that won't load stands as the citizen (never effects with no body)
			if ( (model is null || model.IsError) && item.Kind == PicassoSceneRules.Npc ) model = Model.Load( PicassoSceneCatalog.Citizen );
			if ( model is null || model.IsError )
			{
				Reply( spawn.Caller, spawn.Serial, No( "This model didn't load on the host." ) );
				return;
			}
			if ( spawn.Sit ) place.Position += place.Rotation.Up * (-model.Bounds.Mins.z * item.Scale);
			// A player model from a mounted game or sbox.game, standing as a character
			if ( item.Kind == PicassoSceneRules.Npc )
			{
				var character = MakeCharacterOf( item, model );
				character.WorldTransform = place;
				Reply( spawn.Caller, spawn.Serial, Placed( spawn, character ) );
				return;
			}
			go = new GameObject( false, "prop" );
			go.Tags.Add( "removable" );
			go.WorldTransform = place;
			var prop = go.Components.Create<Prop>();
			prop.Model = model;
			var physics = model.Physics;
			if ( physics is null || physics.Parts is null || physics.Parts.Count == 0 )
			{
				var box = go.Components.Create<BoxCollider>();
				box.Scale = model.Bounds.Size;
				box.Center = model.Bounds.Center;
				go.Components.Create<Rigidbody>();
			}
			if ( spawn.Mount is not null )
			{
				var meta = go.Components.Create<MountMetadata>();
				meta.GameTitle = spawn.Mount.GameTitle;
				meta.BoundsSize = model.Bounds.Size;
				meta.BoundsCenter = model.Bounds.Center;
			}
		}
		else
		{
			PrefabFile prefab = spawn.Entity is not null ? (spawn.Entity.Entity is not null ? spawn.Entity.Entity.Prefab : null) : spawn.MountPrefab.PrefabFile;
			if ( prefab is null )
			{
				Reply( spawn.Caller, spawn.Serial, No( "This didn't load on the host." ) );
				return;
			}
			var bounds = spawn.Entity is not null ? spawn.Entity.Bounds : spawn.MountPrefab.Bounds;
			if ( spawn.Sit ) place.Position += place.Rotation.Up * (-bounds.Mins.z * item.Scale);
			go = GameObject.Clone( prefab, place, null, false, null );
			if ( go is null )
			{
				Reply( spawn.Caller, spawn.Serial, No( "This didn't load on the host." ) );
				return;
			}
			go.Tags.Add( "removable" );
		}
		var answer = Placed( spawn, go );
		Reply( spawn.Caller, spawn.Serial, answer );
	}

	// The object made: owned as Sandbox owns spawns, Picasso's part added, then on the network for everyone
	string Placed( PicassoScenesSpawn spawn, GameObject go )
	{
		var caller = spawn.Caller;
		Ownable.Set( go, caller );
		var o = go.Components.Create<PicassoSceneObject>();
		o.Owner = spawn.Share.Owner;
		o.Maker = caller.SteamId.ToString();
		o.MakerName = caller.DisplayName ?? "";
		o.SceneId = spawn.Share.Id;
		Write( o, spawn.Item );
		o.Original = PicassoSceneText.WriteItem( PicassoSceneRules.Plain( spawn.Item ), false );
		o.Spawner = caller.Id.ToString();
		o.Revision = 1;
		go.NetworkSpawn( true, null );
		ApplyHost( go, spawn.Item, false, "" );
		_settling.Add( go );
		_settleFrames.Add( 3 );
		Record( caller, o, "spawn", "", "Placed " + NameOf( o ), "", Snapshot( o ) );
		return Ok( o.Key );
	}

	static Transform PlaceOf( PicassoSceneItem item )
	{
		var t = new Transform( new Vector3( item.X, item.Y, item.Z ), Rotation.From( item.Pitch, item.Yaw, item.Roll ), item.Scale );
		return t;
	}

	GameObject MakeCharacter( PicassoSceneItem item, string path )
	{
		var model = Model.Load( path );
		if ( model is null || model.IsError ) model = Model.Load( PicassoSceneCatalog.Citizen );
		if ( model is null || model.IsError ) return null;
		return MakeCharacterOf( item, model );
	}

	GameObject MakeCharacterOf( PicassoSceneItem item, Model model )
	{
		var go = new GameObject( false, "Picasso character" );
		go.Tags.Add( "removable" );
		go.WorldTransform = PlaceOf( item );
		var body = go.Components.Create<SkinnedModelRenderer>();
		body.Model = model;
		body.UseAnimGraph = true;
		var height = MathF.Max( model.Bounds.Size.z, 16f );
		var capsule = go.Components.Create<CapsuleCollider>();
		capsule.Radius = MathF.Min( 12f, height * 0.25f );
		capsule.Start = Vector3.Up * capsule.Radius;
		capsule.End = Vector3.Up * (height - capsule.Radius);
		var rigid = go.Components.Create<Rigidbody>();
		var upright = new PhysicsLock();
		upright.Pitch = true;
		upright.Roll = true;
		rigid.Locking = upright;
		return go;
	}

	GameObject MakeLight( PicassoSceneItem item )
	{
		var go = new GameObject( false, "light" );
		go.Tags.Add( "removable" );
		go.WorldTransform = PlaceOf( item );
		var bulb = Model.Load( BulbModel );
		if ( bulb is not null && !bulb.IsError )
		{
			var shape = go.Components.Create<ModelRenderer>();
			shape.Model = bulb;
		}
		var box = go.Components.Create<BoxCollider>();
		box.Scale = new Vector3( 6f, 6f, 8f );
		go.Components.Create<Rigidbody>();
		var glow = new GameObject( go, true, "bulb" );
		glow.Components.Create<PointLight>();
		go.Components.Create<PointLightEntity>();
		return go;
	}

	// A stroke stands at its first dab, its dabs kept relative to it, riding the object it was painted on
	GameObject MakePaint( PicassoSceneItem item, string attach )
	{
		var dabs = item.Dabs.Split( '|' );
		var first = PicassoSceneText.Numbers( dabs[0], 10f, 6, 0f );
		var origin = new Vector3( first[0], first[1], first[2] );
		var b = new System.Text.StringBuilder( item.Dabs.Length );
		for ( int i = 0; i < dabs.Length; i++ )
		{
			var d = dabs[i].Split( ',' );
			if ( i > 0 ) b.Append( '|' );
			b.Append( PicassoSceneText.Whole( d[0], 0 ) - (long)MathF.Round( origin.x * 10f ) ).Append( ',' );
			b.Append( PicassoSceneText.Whole( d[1], 0 ) - (long)MathF.Round( origin.y * 10f ) ).Append( ',' );
			b.Append( PicassoSceneText.Whole( d[2], 0 ) - (long)MathF.Round( origin.z * 10f ) ).Append( ',' );
			b.Append( d[3] ).Append( ',' ).Append( d[4] ).Append( ',' ).Append( d[5] );
		}
		item.Dabs = b.ToString();
		item.X = origin.x;
		item.Y = origin.y;
		item.Z = origin.z;
		item.Pitch = 0f;
		item.Yaw = 0f;
		item.Roll = 0f;
		item.Scale = 1f;
		var go = new GameObject( false, item.Kind == PicassoSceneRules.Sticker ? "Picasso sticker" : "Picasso paint" );
		go.Tags.Add( "removable" );
		go.WorldPosition = origin;
		var on = _system.ObjectOf( attach );
		if ( on is not null ) go.SetParent( on.GameObject, true );
		return go;
	}

	// ---- Editing what is there

	// A prop or NPC from Sandbox's spawn menu (or anyone's) becomes editable: it joins a scene
	string Adopt( Connection caller, string id, string sceneId )
	{
		var steam = caller.SteamId.ToString();
		var super = IsUnlimited( caller );
		GameObject go = null;
		foreach ( var found in Scene.GetAllObjects( true ) )
			if ( found.Id.ToString() == id ) go = found;
		if ( go is null || !go.IsValid() ) return No( "This object is gone." );
		go = go.Root;
		var had = go.Components.Get<PicassoSceneObject>();
		if ( had is not null ) return Ok( had.Key );
		if ( !go.Network.Active ) return No( "Only things spawned in the game can be changed, not the map itself. Use the World for the map." );
		if ( go.Components.Get<PlayerController>( FindMode.EverythingInSelfAndDescendants ) is not null ) return No( "Players can't be changed here." );
		if ( !super && !OwnableExtensions.HasAccess( go, caller ) ) return No( "Sandbox's prop protection keeps this to its owner." );
		var share = _shares.Find( sceneId );
		if ( share is null ) return No( "Pick or start a scene first." );
		if ( !share.MayEdit( steam, super ) ) return No( "This scene's owner hasn't invited you to add to it." );
		var ownable = go.Components.Get<Ownable>();
		if ( !super && ownable is not null && ownable.Owner is not null && ownable.Owner.IsHost ) return No( "This belongs to the server owner." );

		if ( go.Components.Get<ModelRenderer>( FindMode.EverythingInSelfAndDescendants ) is null ) return No( "There's nothing to see on this to change." );

		// What it is and how it stands now: its original, captured before anything changes
		var item = new PicassoSceneItem();
		var npc = go.Components.Get<Sandbox.Npcs.BaseNpc>( FindMode.EverythingInSelfAndDescendants );
		var ragdoll = go.Components.Get<ModelPhysics>();
		var prop = go.Components.Get<Prop>();
		item.Kind = npc is not null ? PicassoSceneRules.Entity : ragdoll is not null ? PicassoSceneRules.Ragdoll : PicassoSceneRules.Prop;
		item.Source = IdentOf( go );
		item.Name = PicassoSceneRules.CleanName( npc is not null ? npc.DisplayName : go.Name );
		var rigid = go.Components.Get<Rigidbody>();
		item.Frozen = rigid is not null && !rigid.MotionEnabled;
		item.Gravity = rigid is null || rigid.Gravity;
		item.Solid = false;
		foreach ( var collider in go.Components.GetAll<Collider>( FindMode.EverythingInSelf ) )
			if ( !collider.IsTrigger && collider.Enabled ) item.Solid = true;
		if ( go.Components.Get<Collider>( FindMode.EverythingInSelf ) is null ) item.Solid = true;
		item.Paused = npc is not null && !npc.Enabled;
		var place = go.WorldTransform;
		item.X = place.Position.x;
		item.Y = place.Position.y;
		item.Z = place.Position.z;
		var angles = place.Rotation.Angles();
		item.Pitch = angles.pitch;
		item.Yaw = angles.yaw;
		item.Roll = angles.roll;
		item.Scale = place.Scale.x;
		var capKey = PicassoSceneRules.CapKey( item.Kind );
		var full = PicassoSceneRules.CapRefusal( capKey, _system.CountOf( share.Owner, capKey ), CapFor( capKey, share, caller ) );
		if ( full != "" ) return No( full );

		var o = go.Components.Create<PicassoSceneObject>();
		o.Owner = share.Owner;
		o.Maker = steam;
		o.MakerName = caller.DisplayName ?? "";
		o.SceneId = share.Id;
		o.Record = PicassoSceneText.WriteItem( item, false );
		o.Original = o.Record;
		o.OriginalTint = prop is not null ? Hex( prop.Tint ) : "";
		var spawner = ownable is not null ? ownable.Owner : null;
		o.Spawner = spawner is not null ? spawner.Id.ToString() : "";
		o.Revision = 1;
		go.Network.Refresh();
		Record( caller, o, "spawn", "", "Started editing " + NameOf( o ), "", Snapshot( o ) );
		return Ok( o.Key );
	}

	// ---- Sandbox's Remover: it removes Picasso's objects as it does any spawn ("removable", Sandbox's prop protection);
	// what it took goes into the history as a delete, to be put back from there

	// Picasso objects already on their way out when the Remover started (not its doing)
	HashSet<string> _goingBefore = new HashSet<string>();

	/// <summary>The Remover is about to act on the host.</summary>
	public void RemoverStarts()
	{
		_goingBefore.Clear();
		foreach ( var o in Scene.GetAllComponents<PicassoSceneObject>() )
			if ( o.IsValid() && Going( o.GameObject ) ) _goingBefore.Add( o.Key );
	}

	/// <summary>The Remover removed something for <paramref name="who"/>: the Picasso objects it took (and those riding them) are recorded as deletes.</summary>
	public void RemoverDone( Connection who )
	{
		// Offline the only player is this machine's (a player's network owner is null there)
		if ( who is null && !Networking.IsActive ) who = Connection.Local;
		if ( who is null || !_system.IsHost ) return;
		foreach ( var o in Scene.GetAllComponents<PicassoSceneObject>() )
		{
			if ( !o.IsValid() || _goingBefore.Contains( o.Key ) || !Going( o.GameObject ) ) continue;
			Record( who, o, "delete", "", "Removed " + NameOf( o ) + " with the Remover", FullRecord( o ), "" );
		}
		_goingBefore.Clear();
	}

	// Destroyed at the end of this frame, itself or with what it rides on
	static bool Going( GameObject go )
	{
		for ( var g = go; g is not null; g = g.Parent )
			if ( g.IsDestroyed ) return true;
		return false;
	}

	// ---- Defaults: "Use this look for every … I spawn"

	// Each player's defaults as their machine sent them (kept for the session; their file is the lasting copy)
	Dictionary<string, PicassoSceneDefaults> _defaults = new Dictionary<string, PicassoSceneDefaults>();
	// Spawned things already looked at, so each spawn gets its default once
	List<GameObject> _seen = new List<GameObject>();
	HashSet<System.Guid> _seenIds = new HashSet<System.Guid>();
	bool _seenStarted;

	public const string SpawnsSceneName = "My spawns";

	/// <summary>Probes: how many defaults the host keeps for <paramref name="steam"/>, and how many spawns got one.</summary>
	public int DefaultsOf( string steam ) => _defaults.ContainsKey( steam ) ? _defaults[steam].Idents.Count : 0;
	public int DefaultsApplied { get; private set; }

	string SetDefault( Connection caller, string ident, string design )
	{
		var steam = caller.SteamId.ToString();
		if ( !_defaults.ContainsKey( steam ) ) _defaults[steam] = new PicassoSceneDefaults();
		var why = _defaults[steam].Set( ident, design );
		return why == "" ? Ok( "" ) : No( why );
	}

	// Things players spawned since the last look (the spawn menu, tools): the spawner's default for that thing goes on,
	// through the same checks and caps as their own edits, in their "My spawns" scene
	void NewSpawns()
	{
		for ( int i = _seen.Count - 1; i >= 0; i-- )
		{
			if ( _seen[i].IsValid() ) continue;
			_seen.RemoveAt( i );
		}
		if ( _seenIds.Count > _seen.Count + 256 )
		{
			_seenIds.Clear();
			foreach ( var go in _seen ) _seenIds.Add( go.Id );
		}
		var first = !_seenStarted;
		_seenStarted = true;
		foreach ( var ownable in Scene.GetAllComponents<Ownable>() )
		{
			if ( !ownable.IsValid() ) continue;
			var go = ownable.GameObject.Root;
			if ( go is null || !go.IsValid() || _seenIds.Contains( go.Id ) ) continue;
			_seenIds.Add( go.Id );
			_seen.Add( go );
			// What stood here before the host looked keeps its own look
			if ( first || go.Components.Get<PicassoSceneObject>() is not null ) continue;
			var owner = ownable.Owner;
			if ( owner is null ) continue;
			var steam = owner.SteamId.ToString();
			if ( !_defaults.ContainsKey( steam ) ) continue;
			var design = _defaults[steam].Of( IdentOf( go ) );
			if ( design != "" ) ApplyDefault( owner, go, design );
		}
	}

	void ApplyDefault( Connection owner, GameObject go, string design )
	{
		var steam = owner.SteamId.ToString();
		var share = _shares.OwnedBy( steam ).FirstOrDefault( s => s.Name == SpawnsSceneName );
		if ( share is null )
		{
			var made = NewScene( owner, SpawnsSceneName );
			if ( !made.StartsWith( "r=ok" ) ) return;
			share = _shares.Find( PicassoSceneText.Get( PicassoSceneText.Fields( made ), "id" ) );
			if ( share is null ) return;
		}
		var adopted = Adopt( owner, go.Id.ToString(), share.Id );
		if ( !adopted.StartsWith( "r=ok" ) ) return;
		var o = go.Components.Get<PicassoSceneObject>();
		if ( o is null ) return;
		var wanted = PicassoSceneText.ReadItem( design );
		var item = o.Item();
		PicassoSceneDefaults.CopyDesign( wanted, item );
		Set( owner, o, item );
		string[] fields = new string[] { "look", "anim", "fx", "skin", "cos", "paint" };
		for ( int i = 0; i < fields.Length; i++ )
		{
			var text = TextField( wanted, fields[i] );
			if ( text != "" ) Text( owner, o, fields[i], text, fields[i] == "anim" ? wanted.AnimationName : "" );
		}
		DefaultsApplied++;
	}

	/// <summary>One of an item's heavy texts by its request field name ("look", "anim", "fx", "skin", "cos", "paint", "dabs").</summary>
	public static string TextField( PicassoSceneItem item, string field )
	{
		if ( field == "look" ) return item.Look ?? "";
		if ( field == "anim" ) return item.Animation ?? "";
		if ( field == "fx" ) return item.Effects ?? "";
		if ( field == "skin" ) return item.Skin ?? "";
		if ( field == "cos" ) return item.Cosmetics ?? "";
		if ( field == "paint" ) return item.PaintCode ?? "";
		return item.Dabs ?? "";
	}

	/// <summary>
	/// A spawned thing's identity, the same for every copy the spawn menu or a tool makes: its prefab
	/// ("entity:…prefab", NPCs, vehicles, balloons, thrusters), else its model ("prop:…vmdl" or "mount:…"); "" for none.
	/// </summary>
	public static string IdentOf( GameObject go )
	{
		if ( go is null || !go.IsValid() ) return "";
		var prefab = go.PrefabInstanceSource ?? "";
		if ( prefab.EndsWith( ".prefab" ) && !prefab.Contains( ";" ) ) return "entity:" + prefab;
		var prop = go.Components.Get<Prop>();
		var path = prop is not null && prop.Model is not null ? prop.Model.ResourcePath ?? "" : "";
		if ( path == "" ) return "";
		return path.StartsWith( "mount://" ) ? "mount:" + path : "prop:" + path;
	}

	/// <summary>A colour as "#rrggbb".</summary>
	public static string Hex( Color c )
	{
		var r = (int)MathF.Round( Math.Clamp( c.r, 0f, 1f ) * 255f );
		var g = (int)MathF.Round( Math.Clamp( c.g, 0f, 1f ) * 255f );
		var b = (int)MathF.Round( Math.Clamp( c.b, 0f, 1f ) * 255f );
		return "#" + r.ToString( "x2" ) + g.ToString( "x2" ) + b.ToString( "x2" );
	}

	string Move( Connection caller, PicassoSceneObject o, PicassoSceneItem to )
	{
		to.Kind = PicassoSceneRules.Light;
		PicassoSceneRules.Clean( to );
		var before = _before.ContainsKey( o.Key ) ? _before[o.Key] : Snapshot( o );
		Place( o.GameObject, to.X, to.Y, to.Z, Rotation.From( to.Pitch, to.Yaw, to.Roll ), to.Scale );
		var after = Snapshot( o );
		Record( caller, o, "move", "", "Moved " + NameOf( o ), before, after );
		if ( o.LockedBy != "" ) _before[o.Key] = after;
		return Ok( o.Key );
	}

	string Set( Connection caller, PicassoSceneObject o, PicassoSceneItem incoming )
	{
		var item = o.Item();
		var before = Snapshot( o );
		item.Name = incoming.Name;
		item.Tint = incoming.Tint;
		item.Material = incoming.Material;
		item.Finish = incoming.Finish;
		item.OwnFx = incoming.OwnFx;
		item.Frozen = incoming.Frozen;
		item.Gravity = incoming.Gravity;
		item.Solid = incoming.Solid;
		item.Paused = incoming.Paused;
		item.Weapon = incoming.Weapon;
		item.LightColour = incoming.LightColour;
		item.Brightness = incoming.Brightness;
		item.Radius = incoming.Radius;
		item.Colour = incoming.Colour;
		item.Size = incoming.Size;
		// Adopted things may carry a source Picasso can't spawn (what they are); the rest is made safe all the same
		var bad = PicassoSceneRules.CleanAdopted( item );
		if ( bad != "" ) return No( bad );
		Write( o, item );
		o.Revision++;
		ApplyHost( o.GameObject, item, o.LockedBy != "", o.OriginalTint );
		Record( caller, o, "set", "", "Changed " + NameOf( o ), before, Snapshot( o ) );
		return Ok( o.Key );
	}

	// A start the editor asked for (so characters started together share one), kept within 10 s of now
	static long StartOf( string asked )
	{
		var now = PicassoScenesSystem.UtcMs();
		var start = PicassoSceneText.Whole( asked, 0 );
		return start > 0 && Math.Abs( start - now ) <= 10000 ? start : now;
	}

	string Text( Connection caller, PicassoSceneObject o, string field, string text, string name )
	{
		text = text ?? "";
		var item = o.Item();
		var character = PicassoSceneRules.IsCharacter( item.Kind );
		string before = "";
		if ( field == "look" )
		{
			if ( !character || text.Length > PicassoSceneRules.MostLook || !LookFits( text ) ) return No( "This look is too large for a character." );
			before = o.Look;
			o.Look = text;
		}
		else if ( field == "anim" )
		{
			if ( !PicassoSceneRules.SafeAnimation( text ) ) return No( "This animation can't be played here." );
			if ( text.StartsWith( "Animation" ) )
			{
				var why = PicassoAnimationLimits.Refusal( text );
				if ( why != "" ) return No( why );
			}
			before = o.Animation;
			o.Animation = text;
			item.AnimationName = text == "" ? "" : PicassoSceneRules.CleanName( name );
			o.Record = PicassoSceneText.WriteItem( item, false );
		}
		else if ( field == "fx" )
		{
			if ( text.Length > PicassoSceneRules.MostEffects ) return No( "These effects are too large." );
			before = o.Effects;
			o.Effects = text;
		}
		else if ( field == "skin" )
		{
			if ( text.Length > PicassoSceneRules.MostSkin ) return No( "This code is too long." );
			before = o.Skin;
			o.Skin = text;
		}
		else if ( field == "cos" )
		{
			if ( character || text.Length > PicassoSceneRules.MostCosmetics ) return No( "Too many cosmetics." );
			before = o.Cosmetics;
			o.Cosmetics = text;
		}
		else if ( field == "paint" )
		{
			if ( character || text.Length > PicassoSceneRules.MostPaintCode ) return No( "This paint is too large for a prop." );
			before = o.PaintCode;
			o.PaintCode = text;
		}
		else if ( field == "dabs" )
		{
			var cleaned = PicassoSceneRules.CleanDabs( text );
			if ( cleaned == "" || (item.Kind != PicassoSceneRules.Paint && item.Kind != PicassoSceneRules.Sticker) ) return No( "Unknown request." );
			before = o.Dabs;
			o.Dabs = cleaned;
		}
		else return No( "Unknown request." );
		o.Revision++;
		var change = Record( caller, o, "text", field, Words( field ) + NameOf( o ), before, text );
		return Ok( o.Key );
	}

	// Each section of a look within the network's caps
	static bool LookFits( string text )
	{
		var f = PicassoSceneText.Fields( text );
		foreach ( var key in f.Keys )
			if ( f[key].Length > PicassoSceneRules.MostLookSection ) return false;
		return true;
	}

	static string Words( string field )
	{
		if ( field == "look" ) return "Dressed ";
		if ( field == "anim" ) return "Animated ";
		if ( field == "fx" ) return "Changed the effects of ";
		if ( field == "skin" ) return "Changed the code of ";
		if ( field == "cos" ) return "Changed the cosmetics on ";
		if ( field == "paint" ) return "Painted ";
		return "Repainted ";
	}

	// The World: a change to one of the map's own objects
	string Map( Connection caller, Dictionary<string, string> f )
	{
		var world = _shares.Find( WorldId );
		var steam = caller.SteamId.ToString();
		if ( world is null || !world.MayEdit( steam, IsUnlimited( caller ) ) ) return No( "Only the server owner, and players they invite to the World, can change the map." );
		var edit = PicassoSceneMapEdit.Read( PicassoSceneText.Get( f, "edit" ) );
		if ( edit is null ) return No( "Unknown request." );
		var had = _world.Find( edit.Key );
		var before = had is null ? "" : had.Write();
		if ( !_world.Set( edit ) ) return No( "The World holds as many map changes as it can." );
		_worldDirty = true;
		var change = new PicassoSceneChange();
		change.Time = System.DateTime.UtcNow.Ticks;
		change.Who = steam;
		change.WhoName = caller.DisplayName ?? "";
		change.SceneId = WorldId;
		change.Key = "map:" + edit.Key;
		change.Op = "map";
		change.What = (edit.Hidden ? "Hid " : "Changed ") + (edit.Name == "" ? "a map object" : edit.Name);
		change.Before = before == "" ? "key=" + PicassoSceneText.Escape( edit.Key ) + ";e=L.;" : before;
		change.After = edit.Write();
		History.Add( change );
		return Ok( edit.Key );
	}

	/// <summary>The World's edits now (the host's copy).</summary>
	public PicassoSceneMapEdits World => _world;

	/// <summary>Replaces the World's map edits (the host loading a World).</summary>
	public void ReplaceWorld( PicassoSceneMapEdits edits )
	{
		_world = edits ?? new PicassoSceneMapEdits();
		_worldDirty = true;
	}

	// ---- Live edits

	/// <summary>A gizmo drag: only from whoever holds the object's edit lock, metered; renews the lease.</summary>
	public void Drag( Connection caller, string id, Vector3 position, Rotation rotation, float scale )
	{
		if ( caller is null || !_system.IsHost ) return;
		if ( !caller.IsHost && !_drags.Take( caller.Id.ToString(), RealTime.Now ) ) return;
		var o = _system.ObjectOf( id );
		if ( o is null || o.LockedBy != caller.SteamId.ToString() ) return;
		if ( float.IsNaN( position.x + position.y + position.z + scale ) || float.IsInfinity( position.x + position.y + position.z + scale ) ) return;
		Place( o.GameObject, position.x, position.y, position.z, rotation, scale );
		_leases[o.Key] = RealTime.Now + PicassoSceneAccess.LeaseSeconds;
	}

	static void Place( GameObject go, float x, float y, float z, Rotation rotation, float scale )
	{
		go.WorldPosition = new Vector3( PicassoSceneRules.Place( x ), PicassoSceneRules.Place( y ), PicassoSceneRules.Place( z ) );
		go.WorldRotation = rotation;
		go.WorldScale = PicassoSceneRules.Between( scale, PicassoSceneRules.SmallestScale, PicassoSceneRules.LargestScale, 1f );
		var rigid = go.Components.Get<Rigidbody>();
		if ( rigid is not null && rigid.MotionEnabled ) rigid.Velocity = Vector3.Zero;
	}

	/// <summary>A collaborator's cursor: metered, renews the leases of what they hold, relayed to everyone.</summary>
	public void Cursor( PicassoSceneNet net, Connection caller, Vector3 at, bool hit, string picked )
	{
		if ( caller is null || !_system.IsHost || net is null || !net.IsValid() ) return;
		if ( !caller.IsHost && !_cursors.Take( caller.Id.ToString(), RealTime.Now ) ) return;
		if ( float.IsNaN( at.x + at.y + at.z ) || float.IsInfinity( at.x + at.y + at.z ) || at.Length > PicassoSceneRules.Reach * 2f ) return;
		picked = picked ?? "";
		if ( picked.Length > 400 ) picked = "";
		var steam = caller.SteamId.ToString();
		if ( picked != "" )
		{
			var keys = picked.Split( ',' );
			for ( int i = 0; i < keys.Length && i < 8; i++ )
			{
				var o = _system.ObjectOf( keys[i] );
				if ( o is not null && o.LockedBy == steam ) _leases[o.Key] = RealTime.Now + PicassoSceneAccess.LeaseSeconds;
			}
		}
		net.CursorRelay( steam, caller.DisplayName ?? "", at, hit, picked );
	}

	// ---- Script events

	/// <summary>Use on an object (only near it) or a shot that hit it: metered, relayed to every machine's script.</summary>
	public void Act( PicassoSceneNet net, Connection caller, string key, string kind )
	{
		if ( caller is null || !_system.IsHost || net is null || (kind != "use" && kind != "shot") ) return;
		if ( !_uses.Take( caller.Id.ToString(), RealTime.Now ) ) return;
		var o = _system.ObjectOf( key );
		if ( o is null || (o.Skin ?? "") == "" ) return;
		var near = kind == "shot";
		foreach ( var player in Scene.GetAllComponents<PlayerController>() )
			if ( player.Network.Owner is not null && player.Network.Owner.Id == caller.Id && (player.WorldPosition - o.GameObject.WorldPosition).Length < 240f ) near = true;
		if ( !near ) return;
		net.EventRelay( o.Key, kind, caller.DisplayName ?? "" );
	}

	// Touches: players standing against an object whose code has OnTouch, looked at 5 times a second on the host
	// (collision events aren't reachable from scripts). A player counts once on coming into touch, again after leaving.
	HashSet<string> _touching = new HashSet<string>();
	HashSet<string> _touchingNow = new HashSet<string>();
	float _touchedAt;

	void Touches( float now )
	{
		if ( now - _touchedAt < 0.2f ) return;
		_touchedAt = now;
		_touchingNow.Clear();
		var players = Scene.GetAllComponents<PlayerController>().ToList();
		foreach ( var o in _system.Objects )
		{
			if ( !o.IsValid() || (o.Skin ?? "") == "" || !o.Skin.Contains( "OnTouch" ) ) continue;
			var r = o.GameObject.Components.Get<ModelRenderer>( FindMode.EverythingInSelfAndDescendants );
			if ( r is null ) continue;
			var box = r.Bounds;
			for ( int i = 0; i < players.Count; i++ )
			{
				var p = players[i].WorldPosition;
				// The player's body as a box (32 wide, 72 tall) against the object's bounds grown by 2"
				if ( p.x + 18f < box.Mins.x || p.x - 18f > box.Maxs.x || p.y + 18f < box.Mins.y || p.y - 18f > box.Maxs.y || p.z + 74f < box.Mins.z || p.z - 2f > box.Maxs.z ) continue;
				var owner = players[i].Network.Owner;
				var pair = o.Key + "/" + players[i].GameObject.Id;
				_touchingNow.Add( pair );
				if ( !_touching.Contains( pair ) ) Touched( o, owner is null ? "" : owner.DisplayName ?? "" );
			}
		}
		var swap = _touching;
		_touching = _touchingNow;
		_touchingNow = swap;
	}

	/// <summary>Something touched an object: at most 4 a second per object, relayed to every machine's script.</summary>
	public void Touched( PicassoSceneObject o, string who )
	{
		var net = _system.Net;
		if ( net is null || !_system.IsHost || (o.Skin ?? "") == "" ) return;
		if ( !_touches.Take( o.Key, RealTime.Now ) ) return;
		net.EventRelay( o.Key, "touch", who ?? "" );
	}

	// ---- What the host does to the object itself (physics, behaviour, Sandbox's light)

	/// <summary>
	/// The host's part of <paramref name="item"/> on <paramref name="go"/>: physics, behaviour, the thing's own colour
	/// property, Sandbox's light. While <paramref name="held"/> (someone is editing it) it is frozen still and its AI is
	/// off whatever the item says; let go, the item's own state comes back (frozen only if pinned so).
	/// <paramref name="originalTint"/>: its own colour property as it was ("" for none), put back when the item has no tint.
	/// </summary>
	public static void ApplyHost( GameObject go, PicassoSceneItem item, bool held, string originalTint )
	{
		if ( !go.IsValid() ) return;
		var frozen = item.Frozen || held;
		var paused = item.Paused || held;
		var rigid = go.Components.Get<Rigidbody>();
		if ( rigid is not null )
		{
			// A vehicle or a thrown prop stops where it is
			if ( frozen && rigid.MotionEnabled )
			{
				rigid.Velocity = Vector3.Zero;
				rigid.AngularVelocity = Vector3.Zero;
			}
			rigid.MotionEnabled = !frozen;
			rigid.Gravity = item.Gravity;
		}
		var ragdoll = go.Components.Get<ModelPhysics>();
		if ( ragdoll is not null ) ragdoll.MotionEnabled = !frozen;
		foreach ( var collider in go.Components.GetAll<Collider>( FindMode.EverythingInSelf ) )
			if ( !collider.IsTrigger ) collider.Enabled = item.Solid;
		foreach ( var npc in go.Components.GetAll<Sandbox.Npcs.BaseNpc>( FindMode.EverythingInSelfAndDescendants ) ) npc.Enabled = !paused;
		foreach ( var agent in go.Components.GetAll<NavMeshAgent>( FindMode.EverythingInSelfAndDescendants ) ) agent.Enabled = !paused;
		// Its own colour property (a balloon's), set the game's way so the game's own uses of it (its pop) match
		var prop = go.Components.Get<Prop>();
		if ( prop is not null )
		{
			if ( item.Tint != "" ) prop.Tint = PicassoScenesView.ColourOf( item.Tint, prop.Tint );
			else if ( originalTint != "" ) prop.Tint = PicassoScenesView.ColourOf( originalTint, prop.Tint );
		}
		var light = go.Components.Get<PointLightEntity>();
		if ( light is not null )
		{
			light.Color = PicassoScenesView.ColourOf( item.LightColour, Color.White );
			light.Brightness = item.Brightness;
			light.Radius = item.Radius;
		}
	}

	// ---- The object's state and history

	void Write( PicassoSceneObject o, PicassoSceneItem item )
	{
		o.Record = PicassoSceneText.WriteItem( item, false );
		o.Look = item.Look ?? "";
		o.Animation = item.Animation ?? "";
		o.Dabs = item.Dabs ?? "";
		o.Effects = item.Effects ?? "";
		o.Skin = item.Skin ?? "";
		o.Cosmetics = item.Cosmetics ?? "";
		o.PaintCode = item.PaintCode ?? "";
		o.Pinned = item.Pinned;
	}

	/// <summary>The object's light state as a record: its item with where it stands now (no heavy texts).</summary>
	public static string Snapshot( PicassoSceneObject o )
	{
		var item = PicassoSceneText.ReadItem( o.Record );
		var go = o.GameObject;
		item.X = go.WorldPosition.x;
		item.Y = go.WorldPosition.y;
		item.Z = go.WorldPosition.z;
		var angles = go.WorldRotation.Angles();
		item.Pitch = angles.pitch;
		item.Yaw = angles.yaw;
		item.Roll = angles.roll;
		item.Scale = go.WorldScale.x;
		item.Pinned = o.Pinned;
		return PicassoSceneText.WriteItem( item, false );
	}

	/// <summary>Everything about the object, heavy texts too (to make it again: history, undo, saving).</summary>
	public static string FullRecord( PicassoSceneObject o )
	{
		var item = PicassoSceneText.ReadItem( Snapshot( o ) );
		item.Look = o.Look;
		item.Animation = o.Animation;
		item.Dabs = o.Dabs;
		item.Effects = o.Effects;
		item.Skin = o.Skin;
		item.Cosmetics = o.Cosmetics;
		item.PaintCode = o.PaintCode;
		return PicassoSceneText.WriteItem( item, true );
	}

	public static string NameOf( PicassoSceneObject o )
	{
		// An object destroyed since the last look has no GameObject: it has no name any more
		if ( o is null || !o.IsValid() || o.GameObject is null ) return "";
		var name = PicassoSceneText.Get( PicassoSceneText.Fields( o.Record ), "n" );
		return name != "" ? name : o.GameObject.Name;
	}

	PicassoSceneChange Record( Connection caller, PicassoSceneObject o, string op, string field, string what, string before, string after )
	{
		var change = new PicassoSceneChange();
		change.Time = System.DateTime.UtcNow.Ticks;
		change.Who = caller.SteamId.ToString();
		change.WhoName = caller.DisplayName ?? "";
		change.SceneId = o.SceneId;
		change.Key = o.Key;
		change.Op = op;
		change.Field = field;
		change.What = what;
		change.Before = before ?? "";
		change.After = after ?? "";
		return History.Add( change );
	}

	// Puts one change back as the host (a deleted object comes back as a new one, its later changes kept with it)
	string Revert( PicassoSceneChange change )
	{
		if ( !PicassoSceneHistory.CanRevert( change ) ) return No( "This change can't be put back." );
		var host = Connection.Local;
		if ( change.Op == "map" )
		{
			var edit = PicassoSceneMapEdit.Read( change.Before );
			if ( edit is null ) return No( "This change can't be put back." );
			_world.Set( edit );
			_worldDirty = true;
		}
		else if ( change.Op == "spawn" )
		{
			var o = _system.ObjectOf( change.Key );
			if ( o is not null ) o.GameObject.Destroy();
		}
		else if ( change.Op == "delete" )
		{
			var share = _shares.Find( change.SceneId );
			if ( share is null ) return No( "Its scene is gone." );
			var item = PicassoSceneText.ReadItem( change.Before );
			if ( PicassoSceneRules.Clean( item ) != "" ) return No( "This object can't be made again." );
			var f = new Dictionary<string, string>();
			f["scene"] = share.Id;
			f["item"] = PicassoSceneText.WriteItem( item, true );
			var answer = Spawn( host, 0, f );
			if ( answer is not null && answer.StartsWith( "r=no" ) ) return answer;
		}
		else
		{
			var o = _system.ObjectOf( change.Key );
			if ( o is null ) return No( "This object is gone." );
			if ( change.Op == "text" ) Text( host, o, change.Field, change.Before, PicassoSceneText.Get( PicassoSceneText.Fields( o.Record ), "an" ) );
			else
			{
				var item = PicassoSceneText.ReadItem( change.Before );
				Set( host, o, item );
				o.Pinned = item.Pinned;
				Place( o.GameObject, item.X, item.Y, item.Z, Rotation.From( item.Pitch, item.Yaw, item.Roll ), item.Scale );
			}
		}
		History.MarkReverted( change );
		return Ok( change.Id.ToString() );
	}
}
