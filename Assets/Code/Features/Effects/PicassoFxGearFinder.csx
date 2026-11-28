/// <summary>
/// Finds the wearer's own gear for a run's gear anchors (<see cref="PicassoFxGearCalls"/>'s slots): the held weapon's
/// named parts (its world model's shape, <see cref="PicassoItemShape"/>, as the Weapons page and item paint name them:
/// the part's middle, turning with the weapon; a name the weapon hasn't sits at the muzzle, said once in the code
/// window) and the worn cosmetics named or counted (the Dresser's item on the body, moved, turned and sized as worn,
/// avatar items included: the middle of what it draws, turning with it). Only ever the wearer's: their held weapon and
/// their own rack, by their id. Names are matched again to what is held and worn once a second; nothing is made per
/// frame.
/// </summary>
public sealed class PicassoFxGearFinder : PicassoFxAnchors
{
	const int NotLooked = -2;

	PicassoFxGearCalls _gear;
	PicassoFxExtras _extras;
	PicassoWeaponSystem _weapons;
	PicassoDresserSystem _dresser;
	PicassoFxActor _actor;

	// The held weapon, its world model's renderer and shape (ready once worked out), its parts' names, and each part
	// slot's part (-1 none: the muzzle; NotLooked until matched) and whether a missing one was said
	BaseCombatWeapon _weapon;
	SkinnedModelRenderer _renderer;
	PicassoItemShape _shape;
	bool _ready;
	List<string> _names = new List<string>();
	int[] _parts = new int[PicassoFxCaps.GearPartsPerEffect];
	bool[] _said = new bool[PicassoFxCaps.GearPartsPerEffect];

	// Each cosmetic slot's place in what is worn (-1 none), matched again every GearLookSeconds
	int[] _worn = new int[PicassoFxCaps.GearWornPerEffect];
	int _wornMatched;
	float _lookedAt = -100f;

	public PicassoFxGearFinder( Scene scene, PicassoFxGearCalls gear, PicassoFxExtras extras )
	{
		_gear = gear;
		_extras = extras;
		_weapons = scene.GetSystem<PicassoWeaponSystem>();
		_dresser = scene.GetSystem<PicassoDresserSystem>();
		for ( int i = 0; i < _worn.Length; i++ ) _worn[i] = -1;
		Forget();
	}

	/// <summary>The wearer this frame: their held weapon followed, their worn cosmetics matched again when it is time.</summary>
	public void Use( PicassoFxActor actor )
	{
		_actor = actor;
		var weapon = actor.Alive ? actor.Held : null;
		if ( weapon != _weapon || (_renderer is not null && !_renderer.IsValid()) ) Hold( weapon );
		if ( !_ready && _shape is not null && (_shape.Ready || _shape.Failed) )
		{
			_ready = true;
			_names.Clear();
			for ( int i = 0; i < _shape.Parts.Count; i++ ) _names.Add( _shape.Parts[i].Name );
		}

		var now = Time.Now;
		if ( now - _lookedAt < PicassoFxCaps.GearLookSeconds && now >= _lookedAt && _wornMatched == _gear.WornCount ) return;
		_lookedAt = now;
		MatchWorn();
	}

	// Another weapon in the hands (or none): its world model's renderer and shape, every part slot looked again
	void Hold( BaseCombatWeapon weapon )
	{
		_weapon = weapon;
		_renderer = null;
		_shape = null;
		var world = weapon.IsValid() ? weapon.WorldModel : null;
		if ( world.IsValid() ) _renderer = world.Components.Get<SkinnedModelRenderer>( FindMode.EverythingInSelfAndDescendants );
		if ( _renderer is not null && _renderer.Model is not null && _weapons is not null ) _shape = _weapons.Shapes.Of( _renderer.Model );
		Forget();
	}

	void Forget()
	{
		_ready = false;
		_names.Clear();
		for ( int i = 0; i < _parts.Length; i++ )
		{
			_parts[i] = NotLooked;
			_said[i] = false;
		}
	}

	public override bool Locate( int joint )
	{
		if ( _actor is null ) return false;
		if ( PicassoFxGearCalls.IsPart( joint ) ) return Part( joint - PicassoFxGearCalls.FirstPart );
		if ( PicassoFxGearCalls.IsWorn( joint ) ) return Worn( joint - PicassoFxGearCalls.FirstWorn );
		return false;
	}

	// A weapon part's middle, turning with the weapon; the muzzle while the shape is worked out or the name isn't one
	bool Part( int slot )
	{
		if ( _weapon is null || !_weapon.IsValid() || slot >= _gear.PartCount ) return false;
		var r = _renderer;
		if ( _ready && _parts[slot] == NotLooked ) Match( slot );
		var part = _ready ? _parts[slot] : -1;
		if ( part >= 0 && part < _shape.Parts.Count && r.IsValid() )
		{
			var p = _shape.Parts[part];
			var turn = r.WorldRotation;
			At = r.WorldPosition + turn * ((p.Min + p.Max) * 0.5f * r.WorldScale);
			Turn = turn;
			return true;
		}
		At = _actor.Weapon.Muzzle;
		Turn = r.IsValid() ? r.WorldRotation : Rotation.LookAt( _actor.Weapon.Aim );
		return true;
	}

	// A part slot's name against the weapon's parts; one the weapon hasn't is said once (yours only) and sits at the muzzle
	void Match( int slot )
	{
		var name = _gear.PartNames[slot];
		_parts[slot] = PicassoFxGearMatch.Part( name, _names );
		if ( _parts[slot] >= 0 || _said[slot] || !_actor.IsLocal ) return;
		_said[slot] = true;
		var parts = _names.Count == 0 ? "none of its own" : string.Join( ", ", _names );
		_extras.Say( $"The weapon in your hands has no part called \"{name}\": it sits at the muzzle. Its parts: {parts}." );
	}

	// A worn cosmetic's middle, turning with it; not there (not worn, not placed yet): false, the body's middle
	bool Worn( int slot )
	{
		if ( slot >= _gear.WornCount || slot >= _wornMatched ) return false;
		var on = WornAt( _worn[slot] );
		if ( on is null || !on.Renderer.IsValid() || !on.Renderer.Enabled ) return false;
		var bounds = on.Renderer.Bounds;
		At = bounds.Center;
		Turn = on.Renderer.WorldRotation;
		return true;
	}

	// What the wearer wears at index (their own rack only), or null
	PicassoWornCosmetic WornAt( int index )
	{
		if ( index < 0 || _dresser is null ) return null;
		return _actor.IsLocal ? _dresser.WornAt( index ) : _dresser.RemoteWornAt( _actor.Id, index );
	}

	// Each cosmetic slot against what is worn now: an index as it is, a name the best match (first on a tie); and the count
	void MatchWorn()
	{
		var count = 0;
		while ( count < PicassoFxCaps.GearWornMost && WornAt( count ) is not null ) count++;
		_gear.Worn = count;
		for ( int slot = 0; slot < _gear.WornCount; slot++ )
		{
			var name = _gear.WornNames[slot];
			if ( name is null )
			{
				var index = _gear.WornIndex[slot];
				_worn[slot] = index < count ? index : -1;
				continue;
			}
			var best = -1;
			var score = 0;
			for ( int i = 0; i < count; i++ )
			{
				var on = WornAt( i );
				var item = on.Item;
				var path = on.Cosmetic is not null ? on.Cosmetic.Item : on.Built;
				var s = PicassoFxGearMatch.Cosmetic( name, path, item is null ? "" : item.Title, item is null ? "" : item.Shelf );
				if ( s <= score ) continue;
				score = s;
				best = i;
			}
			_worn[slot] = best;
		}
		_wornMatched = _gear.WornCount;
	}
}
