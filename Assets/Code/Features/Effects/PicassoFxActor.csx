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

	List<PicassoFxEvent> _pool = new List<PicassoFxEvent>();
	PicassoFxWeaponListener _listener;
	Player _player;
	PicassoFxHitParts _parts;
	bool _known;
	float _weaponLookedAt = -100f;
	float _attackAt = -100f;
	// Weapons seen posting attacks: a click on any other (physgun, toolgun) counts as a shot
	HashSet<string> _attacking = new HashSet<string>();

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

	/// <summary>The last shot made up here from a click (a weapon that posts no attacks), for sending to other players; null after it is taken.</summary>
	public PicassoFxEvent ClickShot { get; set; }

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
		ClickShot = Shoot( Held, ShotReach );
	}

	/// <summary>Your key presses (no menu open): <paramref name="keys"/> each pressed this frame is an event.</summary>
	public void PollKeys( List<string> keys )
	{
		if ( !IsLocal || Mouse.Visible ) return;
		for ( int i = 0; i < keys.Count; i++ )
		{
			if ( !Input.Keyboard.Pressed( keys[i] ) ) continue;
			var e = Add( PicassoFxEvent.Key );
			if ( e is not null ) e.Text = keys[i];
		}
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

	// A shot along the weapon's aim: where it ends, what it hits (and the body part of a player hit). Shoot, then Hit
	PicassoFxEvent Shoot( BaseCombatWeapon weapon, float reach )
	{
		var ray = weapon.AimRay;
		var root = Controller.IsValid() ? Controller.GameObject : weapon.GameObject;
		var trace = weapon.Scene.Trace.Ray( ray, reach ).IgnoreGameObjectHierarchy( root ).WithoutTags( "playercontroller" ).UseHitboxes().Run();
		var to = trace.Hit ? trace.HitPosition : ray.Position + ray.Forward * reach;
		var part = "";
		if ( trace.Hit && trace.GameObject.IsValid() )
		{
			var victim = trace.GameObject.Components.GetInAncestorsOrSelf<PlayerController>();
			if ( victim.IsValid() ) part = _parts.At( victim.Renderer, trace.HitPosition );
		}

		return Shot( NameOf( weapon ), weapon.GetMuzzleTransform().Position, to, trace.Hit, part );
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

	/// <summary>The player was hurt at <paramref name="at"/> (the head when <paramref name="head"/>).</summary>
	public void Hurt( Vector3 at, float damage, bool head )
	{
		var e = Add( PicassoFxEvent.Hurt );
		if ( e is null ) return;
		e.Text = head ? "head" : _parts.At( Body, at );
		e.Number = damage;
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
