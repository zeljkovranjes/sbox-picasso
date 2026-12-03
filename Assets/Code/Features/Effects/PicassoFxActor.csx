/// <summary>
/// A player whose effects run here (you, or another player), watched for what their effects react to: health and
/// being alive (deaths and respawns are their edges), running, the weapon held (where it and its muzzle are), and the
/// events their weapons post (<see cref="PicassoFxWeaponListener"/>: shots, reloads, another weapon; the engine posts
/// these on every machine, so other players' shots are seen without any traffic of ours). A shot is traced here from
/// the weapon's aim to find where it ended and what it hit. Events wait in <see cref="Events"/> for the player's runs
/// this frame, then <see cref="Clear"/> empties it; nothing is allocated per frame.
/// </summary>
public sealed class PicassoFxActor
{
	public const int MostEvents = 8;
	// After a death caught as a swap of player objects, how long until the respawn is told (so their effects play apart)
	const float RespawnSeconds = 0.5f;
	// When that respawn is told; -1 for none waiting
	float _respawnAt = -1f;
	// How far a shot goes, and a swing (a weapon without ammo that posts attacks: the crowbar), in inches
	const float ShotReach = 8192f;
	const float SwingReach = 96f;
	// Running: faster along the ground than this share of the way from walking to running speed
	const float SprintShare = 0.5f;
	// How often the held weapon is looked for anew (it is followed by its events in between)
	const float WeaponSeconds = 1f;
	// Idle: moving faster than this (inches a second) or turning the view more than this (degrees) wakes the player
	const float IdleSpeed = 5f;
	const float IdleTurn = 1f;
	// How often the water under the body is looked for (seconds), and how far above the feet it is looked for (inches)
	const float WaterSeconds = 0.25f;
	const float WaterReach = 80f;

	List<PicassoFxEvent> _pool = new List<PicassoFxEvent>();
	PicassoFxWeaponListener _listener;
	Player _player;
	PicassoFxHitParts _parts;
	bool _known;
	float _weaponLookedAt = -100f;
	float _attackAt = -100f;
	// Weapons seen posting attacks: a click on any other (physgun, toolgun) counts as a shot
	HashSet<string> _attacking = new HashSet<string>();
	float _lastYaw;
	float _lastPitch;
	float _waterLookedAt = -100f;
	// The water trace, built once a scene (a builder read from Scene.Trace is copied onto the heap each time)
	SceneTrace _water;
	Scene _waterScene;

	/// <summary>Whose: their connection id, "" for you.</summary>
	public string Id { get; private set; } = "";
	public bool IsLocal { get; private set; }
	public PlayerController Controller { get; private set; }
	public SkinnedModelRenderer Body { get; private set; }

	public float Health { get; private set; } = 100f;
	public bool Alive { get; private set; } = true;
	public bool Sprinting { get; private set; }

	/// <summary>The weapon held, as scripts read it; and the engine's, or null.</summary>
	public PicassoFxWeapon Weapon { get; private set; } = new PicassoFxWeapon();
	public BaseCombatWeapon Held { get; private set; }
	/// <summary>Where the held weapon is (its shown model).</summary>
	public Vector3 WeaponAt { get; private set; }

	/// <summary>This frame's events, the first <see cref="EventCount"/> of them.</summary>
	public List<PicassoFxEvent> Events => _pool;
	public int EventCount { get; private set; }

	/// <summary>The keys they hold down (<c>Key.Held</c>), shared by their effects: yours from the keyboard, another player's from the keys they send (pressed and let go).</summary>
	public PicassoFxKeys Keys { get; private set; } = new PicassoFxKeys();

	/// <summary>Seconds without moving or turning (held to <see cref="PicassoFxCaps.MostIdleSeconds"/>); whether their body is in water and how deep, inches.</summary>
	public float IdleTime { get; private set; }
	public bool InWater { get; private set; }
	public float WaterDepth { get; private set; }

	/// <summary>The run whose face (<c>Face.Set</c>) and body overlay (<c>Body.Overlay</c>) the wearer shows: one of each a player, the first to ask keeps it until it lets go.</summary>
	public PicassoEffectRun FaceOwner { get; set; }
	public PicassoEffectRun OverlayOwner { get; set; }

	/// <summary>The last shot made up here from a click (a weapon that posts no attacks), for sending to other players; null after it is taken.</summary>
	public PicassoFxEvent ClickShot { get; set; }

	/// <summary>The signals the wearer's worn effects send each other (<c>Signal</c>, <c>OnSignal</c>): on this machine only.</summary>
	public PicassoFxSignals Signals { get; private set; } = new PicassoFxSignals();

	public PicassoFxActor( string id, bool local, PicassoFxHitParts parts )
	{
		Id = id;
		IsLocal = local;
		_parts = parts;
		for ( int i = 0; i < MostEvents; i++ ) _pool.Add( new PicassoFxEvent() );
	}

	/// <summary>Watches <paramref name="controller"/> (may be null: a stand-in) with <paramref name="body"/> from now on.</summary>
	public void Follow( PlayerController controller, SkinnedModelRenderer body )
	{
		Body = body;
		if ( Controller == controller && (controller is null || _listener.IsValid()) ) return;

		// The game can take a dead player's object away and spawn the new one between two frames, so no frame sees
		// them dead: a controller gone and another there is a death now and a respawn a moment later
		if ( _known && Alive && Controller is not null && !Controller.IsValid() && controller.IsValid() )
		{
			Add( PicassoFxEvent.Death );
			Alive = false;
			_respawnAt = Time.Now + RespawnSeconds;
		}

		Controller = controller;
		_player = null;
		Held = null;
		_weaponLookedAt = -100f;
		if ( !controller.IsValid() ) return;

		_player = controller.GameObject.Components.Get<Player>();
		_listener = controller.GameObject.Components.Get<PicassoFxWeaponListener>();
		if ( !_listener.IsValid() )
		{
			_listener = controller.GameObject.Components.Create<PicassoFxWeaponListener>();
			_listener.Flags = _listener.Flags | ComponentFlags.NotNetworked | ComponentFlags.NotSaved | ComponentFlags.Hidden;
		}
		_listener.Actor = this;
	}

	/// <summary>Stops listening (the player's effects stopped).</summary>
	public void Forget()
	{
		if ( _listener.IsValid() ) _listener.Destroy();
		_listener = null;
		Controller = null;
		Held = null;
		Keys.Release();
	}

	/// <summary>Reads the player for this frame: health, alive (a death or respawn is an event), running, the weapon. A stand-in body (no controller) is alive while it is there.</summary>
	public void Poll()
	{
		var controller = Controller;
		var alive = Body.IsValid() && (controller is null || controller.IsValid()) && (!_player.IsValid() || _player.Health > 0f);
		if ( _respawnAt >= 0f && Time.Now < _respawnAt ) alive = false;
		else _respawnAt = -1f;
		Health = _player.IsValid() ? _player.Health : alive ? 100f : 0f;
		if ( _known && alive != Alive ) Add( alive ? PicassoFxEvent.Respawn : PicassoFxEvent.Death );
		_known = true;
		Alive = alive;

		Sprinting = false;
		var controlled = alive && controller is not null;
		if ( controlled )
		{
			var ground = controller.Velocity.WithZ( 0f ).Length;
			var walk = controller.WalkSpeed;
			Sprinting = controller.IsOnGround && ground > walk + (controller.RunSpeed - walk) * SprintShare;
		}

		ReadWeapon( controlled );
		ReadIdle( controlled );
		ReadWater( controlled );
		Keys.Expire( Time.Now );
	}

	// Idle: time since they last moved or turned their view (a stand-in is never idle)
	void ReadIdle( bool controlled )
	{
		if ( !controlled )
		{
			IdleTime = 0f;
			return;
		}

		var eyes = Controller.EyeAngles;
		var turned = MathF.Abs( eyes.yaw - _lastYaw ) > IdleTurn || MathF.Abs( eyes.pitch - _lastPitch ) > IdleTurn;
		if ( turned || Controller.Velocity.Length > IdleSpeed )
		{
			_lastYaw = eyes.yaw;
			_lastPitch = eyes.pitch;
			IdleTime = 0f;
			return;
		}

		IdleTime = MathF.Min( IdleTime + Time.Delta, PicassoFxCaps.MostIdleSeconds );
	}

	// Water: a trigger tagged "water" between the feet and above the head, looked for a few times a second
	void ReadWater( bool controlled )
	{
		if ( !controlled || !Body.IsValid() )
		{
			InWater = false;
			WaterDepth = 0f;
			return;
		}

		var now = Time.Now;
		if ( now - _waterLookedAt < WaterSeconds ) return;
		_waterLookedAt = now;
		var feet = Body.WorldPosition;
		var scene = Body.Scene;
		if ( _waterScene != scene )
		{
			_waterScene = scene;
			_water = scene.Trace.HitTriggers().WithAnyTags( "water" );
		}
		var trace = _water.Ray( feet + Vector3.Up * WaterReach, feet ).Run();
		InWater = trace.Hit;
		WaterDepth = InWater ? MathF.Max( 0f, trace.HitPosition.z - feet.z ) : 0f;
	}

	void ReadWeapon( bool alive )
	{
		var now = Time.Now;
		if ( alive && (now - _weaponLookedAt > WeaponSeconds || (Held is not null && !Held.IsValid())) )
		{
			_weaponLookedAt = now;
			var held = Controller.GameObject.Components.GetAll<BaseCombatWeapon>( FindMode.EnabledInSelfAndDescendants ).FirstOrDefault();
			if ( held is not null && held.IsValid() ) Held = held;
			else Held = null;
		}

		var w = Weapon;
		if ( !alive || Held is null || !Held.IsValid() )
		{
			w.Name = "";
			w.Ammo = -1;
			w.Reloading = false;
			return;
		}

		var weapon = Held;
		w.Name = NameOf( weapon );
		var muzzle = weapon.GetMuzzleTransform();
		w.Muzzle = muzzle.Position;
		w.Aim = weapon.AimRay.Forward;
		w.Ammo = weapon.UsesAmmo ? weapon.Clip1 : -1;
		w.Reloading = weapon.IsReloading;
		var model = weapon.WeaponModel;
		WeaponAt = model is not null && model.IsValid() ? model.GameObject.WorldPosition : muzzle.Position;
	}

	/// <summary>Your clicks (no menu open) with a weapon that posts no attacks of its own (physgun, toolgun) count as shots.</summary>
	public void PollClicks()
	{
		if ( !IsLocal || !Alive || Held is null || !Held.IsValid() || Mouse.Visible ) return;
		if ( !Input.Pressed( "attack1" ) ) return;
		var name = Weapon.Name;
		if ( Held.UsesAmmo || _attacking.Contains( name ) || Time.Now - _attackAt < 0.05f ) return;
		// A physgun's or toolgun's click is a shot for effects, never a shot at a prop
		_clicking = true;
		ClickShot = Shoot( Held, ShotReach );
		_clicking = false;
	}

	// Whether the shot being traced is a click of a weapon that posts no attacks
	bool _clicking;

	/// <summary>
	/// Your keys (no menu open): of <paramref name="keys"/>, each pressed this frame is a Key event and held from now,
	/// each let go a KeyUp event; held ones are kept fresh. Opening a menu lets go of every held key.
	/// </summary>
	public void PollKeys( List<string> keys )
	{
		if ( !IsLocal ) return;
		var now = Time.Now;
		var menu = Mouse.Visible;
		for ( int i = 0; i < keys.Count; i++ )
		{
			var key = keys[i];
			if ( Keys.Held( key ) )
			{
				if ( menu || !Input.Keyboard.Down( key ) )
				{
					Keys.Up( key );
					var up = Add( PicassoFxEvent.KeyUp );
					if ( up is not null ) up.Text = key;
				}
				else Keys.Still( key, now );
				continue;
			}

			if ( menu || !Input.Keyboard.Pressed( key ) ) continue;
			Keys.Down( key, now );
			var e = Add( PicassoFxEvent.Key );
			if ( e is not null ) e.Text = key;
		}
	}

	/// <summary>Another player's key, as heard: pressed (held from now) or let go; an event for their effects either way.</summary>
	public void HeardKey( int kind, string key )
	{
		if ( kind == PicassoFxEvent.KeyUp ) Keys.Up( key );
		else Keys.Down( key, Time.Now );
		var e = Add( kind );
		if ( e is not null ) e.Text = key;
	}

	/// <summary>A weapon event (see <see cref="PicassoFxWeaponListener"/>): deploy is another weapon, attack a shot, reload a reload.</summary>
	public void WeaponEvent( BaseCombatWeapon weapon, string name )
	{
		if ( !weapon.IsValid() ) return;
		var what = name.ToLowerInvariant();
		if ( what == "deploy" )
		{
			Held = weapon;
			var e = Add( PicassoFxEvent.WeaponChange );
			if ( e is not null ) e.Text = NameOf( weapon );
			return;
		}

		// A weapon just put away can still post: only the one held counts
		if ( Held is not null && Held.IsValid() && weapon.Id != Held.Id ) return;
		if ( what == "reload" )
		{
			Add( PicassoFxEvent.Reload );
			return;
		}

		if ( what != "attack" ) return;
		_attackAt = Time.Now;
		_attacking.Add( NameOf( weapon ) );
		Shoot( weapon, weapon.UsesAmmo ? ShotReach : SwingReach );
	}

	// A shot along the weapon's aim: where it ends, what it hits (and the body part of a player hit, the surface's way
	// out there, whether the world, a prop or a player). Shoot, then Hit
	PicassoFxEvent Shoot( BaseCombatWeapon weapon, float reach )
	{
		var ray = weapon.AimRay;
		var root = Controller.IsValid() ? Controller.GameObject : weapon.GameObject;
		var trace = weapon.Scene.Trace.Ray( ray, reach ).IgnoreGameObjectHierarchy( root ).WithoutTags( "playercontroller" ).UseHitboxes().Run();
		var to = trace.Hit ? trace.HitPosition : ray.Position + ray.Forward * reach;
		var part = "";
		var kind = trace.Hit ? PicassoFxShot.HitWorld : PicassoFxShot.HitNone;
		if ( trace.Hit && trace.GameObject.IsValid() )
		{
			var victim = trace.GameObject.Components.GetInAncestorsOrSelf<PlayerController>();
			if ( victim.IsValid() )
			{
				part = _parts.At( victim.Renderer, trace.HitPosition );
				kind = PicassoFxShot.HitPlayer;
			}
			else if ( trace.GameObject.Components.GetInAncestorsOrSelf<Rigidbody>().IsValid() ) kind = PicassoFxShot.HitProp;
		}
		// Your own shot at a scene prop running a script: its OnShot, relayed to everyone by the scenes feature
		if ( IsLocal && !_clicking && kind != PicassoFxShot.HitPlayer && trace.Hit && trace.GameObject.IsValid() )
		{
			var effects = weapon.Scene.GetSystem<PicassoEffectsSystem>();
			if ( effects is not null ) effects.ObjectShot( trace.GameObject );
		}

		var e = Shot( NameOf( weapon ), weapon.GetMuzzleTransform().Position, to, trace.Hit, part );
		if ( e is not null )
		{
			e.Normal = trace.Hit ? trace.Normal : Vector3.Zero;
			e.HitKind = kind;
		}
		return e;
	}

	/// <summary>A shot (traced here, or heard from its player): Shoot, then Hit when it hit something. Returns the shot's event.</summary>
	public PicassoFxEvent Shot( string weapon, Vector3 from, Vector3 to, bool hit, string part )
	{
		var e = Add( PicassoFxEvent.Shoot );
		if ( e is null ) return null;
		e.Text = weapon;
		e.From = from;
		e.To = to;
		e.Struck = hit;
		e.Part = part;
		if ( hit )
		{
			var h = Add( PicassoFxEvent.Hit );
			if ( h is not null ) h.Text = part;
		}

		return e;
	}

	/// <summary>The player was hurt at <paramref name="at"/> (the head when <paramref name="head"/>) by something at <paramref name="from"/> (zero: not known).</summary>
	public void Hurt( Vector3 at, Vector3 from, float damage, bool head )
	{
		var e = Add( PicassoFxEvent.Hurt );
		if ( e is null ) return;
		e.Text = head ? "head" : _parts.At( Body, at );
		e.Number = damage;
		e.From = from;
		e.To = at;
	}

	/// <summary>Adds an event of <paramref name="kind"/> for this frame (its text "" and number 0); null when the frame has <see cref="MostEvents"/> already.</summary>
	public PicassoFxEvent Add( int kind )
	{
		if ( EventCount >= MostEvents ) return null;
		var e = _pool[EventCount++];
		e.Kind = kind;
		e.Text = "";
		e.Number = 0f;
		e.Struck = false;
		e.Part = "";
		e.Normal = Vector3.Zero;
		e.HitKind = PicassoFxShot.HitNone;
		return e;
	}

	/// <summary>Empties this frame's events (after every run had them).</summary>
	public void Clear() => EventCount = 0;

	// "physgun", "m4a1": the weapon object's name, lower case
	static string NameOf( BaseCombatWeapon weapon )
	{
		var name = weapon.GameObject.Name ?? "";
		var bracket = name.IndexOf( '(' );
		if ( bracket > 0 ) name = name.Substring( 0, bracket );
		return name.Trim().ToLowerInvariant();
	}
}
