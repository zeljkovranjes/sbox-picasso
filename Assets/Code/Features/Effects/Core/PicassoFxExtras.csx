/// <summary>
/// The effect-code additions on the machine's registers: the functions <c>Gradient</c>, <c>Curve</c>,
/// <c>Curve.Keys</c> and <c>Decal</c>; layer fields for collision, curves, forces, models and sub-emitters; members of
/// curves, gradients, a sprite's moment (<see cref="PicassoFxSpark"/>) and the wearer (<c>Player</c>); and the methods
/// <c>At</c>, <c>AttractTo</c>, <c>RepelFrom</c>, <c>SubEmit</c>. The machine and <see cref="PicassoFxMembers"/>
/// hand over what they don't know: each member call returns 1 done, 0 failed (the machine's fault is set) or -1 not
/// one of these. Whoever runs the effect sets <see cref="Wearer"/>, <see cref="World"/>, <see cref="Owner"/> and
/// <see cref="Anchor"/>.
/// </summary>
public sealed class PicassoFxExtras
{
	PicassoFxMachine _m;

	public PicassoFxExtras( PicassoFxMachine machine )
	{
		_m = machine;
		_motion = new PicassoFxMotionCalls( machine, this );
		Shows = new PicassoFxShowCalls( machine, this );
		Reacts = new PicassoFxReactCalls( machine, this );
		Gears = new PicassoFxGearCalls( machine, this );
		Rig = new PicassoFxRigCalls( machine, this );
		Crafts = new PicassoFxCraftCalls( machine, this );
		Props = new PicassoFxPropCalls( machine );
		Sounds = new PicassoFxSoundCalls( machine, this );
		Things = new PicassoFxThingCalls( machine );
	}

	PicassoFxMotionCalls _motion;

	/// <summary>Batch 3's calls: the beat, pixel pictures, copies, blending, emotes, aim, morphing, sprite lights and the body's dissolve.</summary>
	public PicassoFxShowCalls Shows { get; private set; }

	/// <summary>Batch 4's calls: signals, wearer params, the outfit palette, fades, the light level, occlusion and the authoring overlay.</summary>
	public PicassoFxReactCalls Reacts { get; private set; }

	/// <summary>Batch 5's calls: weapon-part and cosmetic anchors, what a shot hit, blends of two saved effects.</summary>
	public PicassoFxGearCalls Gears { get; private set; }
	/// <summary>Batch 6's calls: lightning, the physgun's and toolgun's state, recorded trails, the date, the team colour and the seat.</summary>
	public PicassoFxRigCalls Rig { get; private set; }
	/// <summary>Batch 7's calls: pixel flipbooks, a light's projected pattern and the held weapon's skin colours.</summary>
	public PicassoFxCraftCalls Crafts { get; private set; }
	/// <summary>A scene object's prop (<c>Prop</c>) for a script run on one.</summary>
	public PicassoFxPropCalls Props { get; private set; }
	/// <summary>Sounds asked for (<c>Sound.Play</c>, made sounds, layers' <c>Sound</c>), waiting for the run to play them.</summary>
	public PicassoFxSoundCalls Sounds { get; private set; }
	/// <summary>The thing a script runs on (<c>Thing</c>, <c>Effects.Play</c>).</summary>
	public PicassoFxThingCalls Things { get; private set; }

	/// <summary>The run's timers and sequences (<c>After</c>, <c>Every</c>, <c>Sequence</c>), run by whoever runs the effect.</summary>
	public PicassoFxTimers Timers { get; private set; } = new PicassoFxTimers();

	/// <summary>The synced random numbers (<c>Random.*</c>), seeded by whoever runs the effect.</summary>
	public PicassoFxSyncedRandom Random { get; private set; } = new PicassoFxSyncedRandom();

	/// <summary>The effect's spring chains (<c>Chain( ... )</c>), at most <see cref="PicassoFxCaps.ChainsPerEffect"/>.</summary>
	public List<PicassoFxChain> Chains { get; private set; } = new List<PicassoFxChain>();

	/// <summary>The texts the effect popped (<c>Text( ... )</c>).</summary>
	public PicassoFxTexts Texts { get; private set; } = new PicassoFxTexts();

	/// <summary>The other players near the wearer, as <c>Players</c> reads them (the scene's, set by whoever runs the effect).</summary>
	public PicassoFxCrowd Crowd { get; set; } = new PicassoFxCrowd();

	// Where the last shot read for its surface (shot.Surface) was looked at, and what was found (one look a shot)
	Vector3 _probedFrom;
	Vector3 _probedTo;
	bool _probed;
	string _shotSurface = "";

	/// <summary>The wearer as <c>Player</c> reads it.</summary>
	public PicassoFxWearer Wearer { get; set; } = new PicassoFxWearer();

	/// <summary>The world decals go to (null: none are made).</summary>
	public PicassoFxWorld World { get; set; }

	/// <summary>Whose effect this is (decal caps), and where their body is (decals are put within reach of it).</summary>
	public string Owner { get; set; } = "";
	public Vector3 Anchor { get; set; }

	/// <summary>What a thing of these is called in messages and <c>Print</c>; null when it isn't one.</summary>
	public static string Show( object o ) => o is PicassoFxGradient ? "Gradient" : o is PicassoFxCurve ? "Curve" : o is PicassoFxSpark ? "Particle" : o is PicassoFxWearer ? "Player"
		: o is PicassoFxChain ? "Chain" : o is PicassoFxTimer ? "Timer" : o is PicassoFxSequence ? "Sequence" : o is PicassoFxCrowd ? "Players" : o is PicassoFxPixels ? "Pixels"
		: o is PicassoFxPalette ? "Look" : o is PicassoFxSurroundings ? "World" : o is PicassoFxDebug ? "Debug" : PicassoFxGearCalls.Show( o ) ?? PicassoFxRigCalls.Show( o ) ?? PicassoFxPropCalls.Show( o ) ?? PicassoFxThingCalls.Show( o );

	// ---- Inputs

	public void Input( int at, int input )
	{
		if ( input == PicassoFxExtraNames.InputPlayer ) _m.SetObject( at, PicassoFxOps.KindObject, Wearer );
		else if ( input == PicassoFxExtraNames.InputPlayers ) _m.SetObject( at, PicassoFxOps.KindObject, Crowd );
		else if ( !Reacts.Input( at, input ) && !Rig.Input( at, input ) && !Props.Input( at, input ) && !Things.Input( at, input ) ) _m.SetNil( at );
	}

	// ---- Library functions

	public bool Call( int id, int first, int count )
	{
		switch ( id )
		{
			case PicassoFxExtraNames.Gradient: return MakeGradient( first, count );
			case PicassoFxExtraNames.Curve: return MakeCurve( first, count, false );
			case PicassoFxExtraNames.CurveKeys: return MakeCurve( first, count, true );
			case PicassoFxExtraNames.Decal: return MakeDecal( first, count );
		}
		var done = _motion.Call( id, first, count );
		if ( done < 0 ) done = Shows.Call( id, first, count );
		if ( done < 0 ) done = Reacts.Call( id, first, count );
		if ( done < 0 ) done = Gears.Call( id, first, count );
		if ( done < 0 ) done = Rig.Call( id, first, count );
		if ( done < 0 ) done = Crafts.Call( id, first, count );
		if ( done < 0 ) done = Sounds.Call( id, first, count );
		if ( done < 0 ) done = Things.Call( id, first, count );
		if ( done >= 0 ) return done == 1;
		return _m.Fail( "Unknown library function" );
	}

	// Gradient( c1, c2, ... ) evenly, or Gradient( 0, c1, 0.4, c2, 1, c3 ) at places
	bool MakeGradient( int first, int count )
	{
		var m = _m;
		var g = new PicassoFxGradient();
		var placed = m.K[first] == PicassoFxOps.KindNumber;
		if ( placed && count % 2 != 0 ) return m.Fail( "Gradient with places takes pairs: place, colour, place, colour, ..." );
		var stops = placed ? count / 2 : count;
		for ( int i = 0; i < stops; i++ )
		{
			var c = placed ? first + i * 2 + 1 : first + i;
			if ( placed && !m.IsNumber( c - 1, "A gradient's place" ) ) return false;
			if ( !m.IsKind( c, PicassoFxOps.KindColour, "A gradient's colour" ) ) return false;
			var place = placed ? (float)m.X[c - 1] : stops > 1 ? (float)i / (stops - 1) : 0f;
			g.Add( place, (float)m.X[c], (float)m.Y[c], (float)m.Z[c], (float)m.W[c] );
		}
		m.SetObject( first, PicassoFxOps.KindObject, g );
		return true;
	}

	// Curve( a, b, c ) evenly; Curve.Keys( place, value, place, value, ... )
	bool MakeCurve( int first, int count, bool keyed )
	{
		var m = _m;
		if ( keyed && count % 2 != 0 ) return m.Fail( "Curve.Keys takes pairs: place, value, place, value, ..." );
		for ( int i = 0; i < count; i++ ) if ( !m.IsNumber( first + i, keyed ? "Curve.Keys' places and values" : "A curve's values" ) ) return false;
		var curve = new PicassoFxCurve();
		var keys = keyed ? count / 2 : count;
		for ( int i = 0; i < keys; i++ )
		{
			if ( keyed ) curve.Add( (float)m.X[first + i * 2], Finite( m.X[first + i * 2 + 1] ) );
			else curve.Add( keys > 1 ? (float)i / (keys - 1) : 0f, Finite( m.X[first + i] ) );
		}
		m.SetObject( first, PicassoFxOps.KindObject, curve );
		return true;
	}

	// Decal( kind, place, size[, normal[, colour[, seconds]]] ): a built-in kind only; held to the caps by the world
	bool MakeDecal( int first, int count )
	{
		var m = _m;
		var kind = KindOfDecal( first );
		if ( m.Fault is not null ) return false;
		if ( !m.IsKind( first + 1, PicassoFxOps.KindVector, "Decal's place" ) || !m.IsNumber( first + 2, "Decal's size" ) ) return false;
		if ( count > 3 && !m.IsKind( first + 3, PicassoFxOps.KindVector, "Decal's normal" ) ) return false;
		if ( count > 4 && !m.IsKind( first + 4, PicassoFxOps.KindColour, "Decal's colour" ) ) return false;
		if ( count > 5 && !m.IsNumber( first + 5, "Decal's seconds" ) ) return false;
		m.SetNil( first );
		if ( kind < 0 ) return true;

		var at = VectorAt( first + 1 );
		var normal = count > 3 ? VectorAt( first + 3 ) : new Vector3( 0f, 0f, 1f );
		var size = Math.Clamp( Finite( m.X[first + 2] ), 0.5f, PicassoFxCaps.DecalMostSize );
		var tint = count > 4 ? PicassoFxLayer.CleanColour( new Color( (float)m.X[first + 4], (float)m.Y[first + 4], (float)m.Z[first + 4], (float)m.W[first + 4] ) ) : new Color( 1f, 1f, 1f, 1f );
		var seconds = count > 5 ? Math.Clamp( Finite( m.X[first + 5] ), 0.1f, PicassoFxCaps.DecalMostSeconds ) : PicassoFxCaps.DecalSeconds;
		PutDecal( kind, at, normal, size, tint, seconds );
		return true;
	}

	/// <summary>Asks the world for a decal for this effect's wearer, after the place checks (finite, within reach of the body, a normal that has a way).</summary>
	public bool PutDecal( int kind, Vector3 at, Vector3 normal, float size, Color tint, float seconds )
	{
		if ( World is null || kind < 0 || kind >= PicassoFxDecalKinds.Count ) return false;
		if ( !PicassoFxCaps.Finite( at ) || !PicassoFxCaps.Finite( normal ) || !PicassoFxCaps.Within( at, Anchor, PicassoFxCaps.DecalMostReach ) ) return false;
		var length = normal.Length;
		normal = length > 0.001f ? normal / length : new Vector3( 0f, 0f, 1f );
		return World.Decal( Owner, kind, at, normal, Math.Clamp( size, 0.5f, PicassoFxCaps.DecalMostSize ), PicassoFxLayer.CleanColour( tint ), Math.Clamp( seconds, 0.1f, PicassoFxCaps.DecalMostSeconds ) );
	}

	// Decal.Scorch, or a name ("scorch"); an unknown name is said in the code window and makes no decal
	int KindOfDecal( int at )
	{
		var m = _m;
		if ( m.K[at] == PicassoFxOps.KindChoice && (int)m.Y[at] == PicassoFxExtraNames.ChoiceDecal ) return (int)m.X[at];
		if ( m.K[at] == PicassoFxOps.KindText )
		{
			var kind = PicassoFxDecalKinds.Find( (string)m.O[at] );
			if ( kind < 0 ) Say( $"No decal called \"{Short( (string)m.O[at] )}\" (Decal.Scorch, Footprint, Paint, Frost, Crack or Splat).{Near( PicassoFxDecalKinds.Names(), (string)m.O[at] )}" );
			return kind;
		}
		m.Fail( "A decal's kind must be one of Decal.* or its name" );
		return -1;
	}

	// ---- Members

	/// <summary>A member of a gradient, curve, sprite moment or the wearer.</summary>
	public int Get( int at, object o, int member )
	{
		var m = _m;
		if ( o is PicassoFxWearer w ) return GetWearer( at, w, member );
		if ( o is PicassoFxSpark p ) return GetSpark( at, p, member );
		if ( o is PicassoFxCurve curve )
		{
			if ( member == PicassoFxLibrary.Count ) m.SetNumber( at, curve.Count );
			else if ( member == PicassoFxExtraNames.EaseField ) m.SetChoice( at, curve.Ease, PicassoFxExtraNames.ChoiceEase );
			else return -1;
			return 1;
		}
		if ( o is PicassoFxGradient gradient )
		{
			if ( member == PicassoFxLibrary.Count ) m.SetNumber( at, gradient.Count );
			else if ( member == PicassoFxExtraNames.EaseField ) m.SetChoice( at, gradient.Ease, PicassoFxExtraNames.ChoiceEase );
			else return -1;
			return 1;
		}
		if ( member == PicassoFxExtraNames.Surface && o is PicassoFxShot ) return GetShot( at, (PicassoFxShot)o, member );
		var got = _motion.Get( at, o, member );
		if ( got < 0 ) got = Shows.Get( at, o, member );
		if ( got < 0 ) got = Reacts.Get( at, o, member );
		if ( got < 0 ) got = Gears.Get( at, o, member );
		if ( got < 0 ) got = Rig.Get( at, o, member );
		if ( got < 0 ) got = Props.Get( at, o, member );
		if ( got < 0 ) got = Things.Get( at, o, member );
		return got >= 0 ? got : Crafts.Get( at, o, member );
	}

	// shot.Surface: what the shot hit, looked at once a shot (one trace from the wearer's budget), "" for nothing or not known
	int GetShot( int at, PicassoFxShot shot, int member )
	{
		if ( member != PicassoFxExtraNames.Surface ) return -1;
		if ( !shot.Hit )
		{
			_m.SetObject( at, PicassoFxOps.KindText, "" );
			return 1;
		}
		if ( !_probed || _probedFrom != shot.From || _probedTo != shot.To )
		{
			_probed = true;
			_probedFrom = shot.From;
			_probedTo = shot.To;
			_shotSurface = ProbeSurface( shot.From, shot.To );
		}
		_m.SetObject( at, PicassoFxOps.KindText, _shotSurface );
		return 1;
	}

	/// <summary>The surface word where a line from <paramref name="from"/> to <paramref name="to"/> ends (a short trace back from its end), "" when not known.</summary>
	public string ProbeSurface( Vector3 from, Vector3 to )
	{
		if ( World is null || !PicassoFxCaps.Finite( from ) || !PicassoFxCaps.Finite( to ) ) return "";
		var way = to - from;
		var length = way.Length;
		if ( length < 0.01f ) return "";
		var step = way / length;
		var start = to - step * 4f;
		var end = to + step * 4f;
		return World.Probe( start.x, start.y, start.z, end.x, end.y, end.z ) ? World.HitSurface : "";
	}

	int GetWearer( int at, PicassoFxWearer w, int member )
	{
		var m = _m;
		switch ( member )
		{
			case PicassoFxLibrary.Speed: m.SetNumber( at, w.Speed ); return 1;
			case PicassoFxExtraNames.Velocity: Vector( at, w.Velocity ); return 1;
			case PicassoFxExtraNames.OnGround: m.SetBool( at, w.OnGround ); return 1;
			case PicassoFxExtraNames.Crouching: m.SetBool( at, w.Crouching ); return 1;
			case PicassoFxExtraNames.Sprinting: m.SetBool( at, w.Sprinting ); return 1;
			case PicassoFxExtraNames.InWater: m.SetBool( at, w.InWater ); return 1;
			case PicassoFxExtraNames.LookDirection: Vector( at, w.LookDirection ); return 1;
			case PicassoFxExtraNames.Health: m.SetNumber( at, w.Health ); return 1;
			case PicassoFxExtraNames.MaxHealth: m.SetNumber( at, w.MaxHealth ); return 1;
			case PicassoFxExtraNames.IsLocal: m.SetBool( at, w.IsLocal ); return 1;
			case PicassoFxExtraNames.Voice: m.SetNumber( at, w.Voice ); return 1;
			case PicassoFxExtraNames.IdleTime: m.SetNumber( at, w.IdleTime ); return 1;
			case PicassoFxExtraNames.WaterDepth: m.SetNumber( at, w.WaterDepth ); return 1;
			case PicassoFxExtraNames.Surface: m.SetObject( at, PicassoFxOps.KindText, w.Surface ); return 1;
		}
		var shown = Shows.Get( at, w, member );
		return shown >= 0 ? shown : Rig.Get( at, w, member );
	}

	int GetSpark( int at, PicassoFxSpark p, int member )
	{
		var m = _m;
		switch ( member )
		{
			case PicassoFxLibrary.Position: Vector( at, p.Position ); return 1;
			case PicassoFxExtraNames.Velocity: Vector( at, p.Velocity ); return 1;
			case PicassoFxLibrary.Normal: Vector( at, p.Normal ); return 1;
			case PicassoFxLibrary.ColorField: m.SetColour( at, p.Colour.r, p.Colour.g, p.Colour.b, 1 ); return 1;
			case PicassoFxLibrary.Seed: m.SetNumber( at, p.Seed ); return 1;
			case PicassoFxLibrary.Life: m.SetNumber( at, p.Life ); return 1;
			case PicassoFxLibrary.Age: m.SetNumber( at, p.Age ); return 1;
			case PicassoFxExtraNames.Depth: m.SetNumber( at, p.Depth ); return 1;
		}
		return -1;
	}

	/// <summary>A particle function's sprite's velocity and generation.</summary>
	public int GetParticle( int at, PicassoFxParticle p, int member )
	{
		var s = p.Layer.Swarm;
		var i = p.Index;
		if ( member == PicassoFxExtraNames.Velocity )
		{
			_m.SetVector( at, s.Vx[i], s.Vy[i], s.Vz[i] );
			return 1;
		}
		if ( member == PicassoFxExtraNames.Depth )
		{
			_m.SetNumber( at, s.Extras.Depth[i] );
			return 1;
		}
		return -1;
	}

	/// <summary>Sets a curve's or gradient's Ease.</summary>
	public int Set( object o, int member, int v )
	{
		var done = _motion.Set( o, member, v );
		if ( done >= 0 ) return done;
		done = Reacts.Set( o, member, v );
		if ( done >= 0 ) return done;
		done = Gears.Set( o, member, v );
		if ( done >= 0 ) return done;
		done = Rig.Set( o, member, v );
		if ( done >= 0 ) return done;
		done = Props.Set( o, member, v );
		if ( done >= 0 ) return done;
		done = Things.Set( o, member, v );
		if ( done >= 0 ) return done;
		if ( member != PicassoFxExtraNames.EaseField || !(o is PicassoFxCurve || o is PicassoFxGradient) ) return -1;
		if ( !Choice( v, PicassoFxExtraNames.ChoiceEase, "Ease" ) ) return 0;
		var ease = (int)_m.X[v];
		if ( o is PicassoFxCurve curve ) curve.Ease = ease;
		else ((PicassoFxGradient)o).Ease = ease;
		return 1;
	}

	public int GetLayer( int at, PicassoFxLayer l, int member )
	{
		var m = _m;
		var e = l.Extras;
		switch ( member )
		{
			case PicassoFxExtraNames.Collide: m.SetBool( at, e.Collide ); return 1;
			case PicassoFxExtraNames.Bounce: m.SetNumber( at, e.Bounce ); return 1;
			case PicassoFxExtraNames.Friction: m.SetNumber( at, e.Friction ); return 1;
			case PicassoFxExtraNames.StickOnHit: m.SetBool( at, e.StickOnHit ); return 1;
			case PicassoFxExtraNames.DieOnHit: m.SetBool( at, e.DieOnHit ); return 1;
			case PicassoFxExtraNames.DecalOnHit:
				if ( e.DecalOnHit < 0 ) m.SetObject( at, PicassoFxOps.KindText, "" );
				else m.SetChoice( at, e.DecalOnHit, PicassoFxExtraNames.ChoiceDecal );
				return 1;
			case PicassoFxExtraNames.DecalSize: m.SetNumber( at, e.DecalSize ); return 1;
			case PicassoFxExtraNames.DecalSeconds: m.SetNumber( at, e.DecalSeconds ); return 1;
			case PicassoFxExtraNames.ColorOverLife: return Thing( at, e.ColorOverLife, "ColorOverLife" );
			case PicassoFxExtraNames.SizeOverLife: return Thing( at, e.SizeOverLife, "SizeOverLife" );
			case PicassoFxExtraNames.AlphaOverLife: return Thing( at, e.AlphaOverLife, "AlphaOverLife" );
			case PicassoFxExtraNames.SpeedOverLife: return Thing( at, e.SpeedOverLife, "SpeedOverLife" );
			case PicassoFxExtraNames.Swirl: m.SetNumber( at, e.Swirl ); return 1;
			case PicassoFxExtraNames.SwirlAxis: Vector( at, e.SwirlAxis ); return 1;
			case PicassoFxExtraNames.Turbulence: m.SetNumber( at, e.Turbulence ); return 1;
			case PicassoFxExtraNames.TurbulenceScale: m.SetNumber( at, e.TurbulenceScale ); return 1;
			case PicassoFxExtraNames.Wind: Vector( at, e.Wind ); return 1;
			case PicassoFxExtraNames.Drag: m.SetNumber( at, e.Drag ); return 1;
			case PicassoFxExtraNames.ModelField: m.SetObject( at, PicassoFxOps.KindText, PicassoFxModels.NameOf( e.ModelId ) ); return 1;
			case PicassoFxExtraNames.Tumble: m.SetNumber( at, e.Tumble ); return 1;
			case PicassoFxExtraNames.InheritVelocity: m.SetNumber( at, e.InheritVelocity ); return 1;
			case PicassoFxExtraNames.InheritColor: m.SetBool( at, e.InheritColor ); return 1;
			case PicassoFxExtraNames.Hits: m.SetNumber( at, l.Swarm.Extras.Hits ); return 1;
			case PicassoFxExtraNames.OnDie:
			case PicassoFxExtraNames.OnHit:
			case PicassoFxExtraNames.OnSpawn:
			{
				var function = member == PicassoFxExtraNames.OnDie ? e.OnDie : member == PicassoFxExtraNames.OnHit ? e.OnHit : e.OnSpawn;
				if ( function < 0 ) return m.Fail( "This layer has no such function yet" ) ? 1 : 0;
				m.K[at] = PicassoFxOps.KindFunction;
				m.X[at] = function;
				m.O[at] = null;
				return 1;
			}
		}
		var got = _motion.GetLayer( at, l, member );
		if ( got < 0 ) got = Shows.GetLayer( at, l, member );
		if ( got < 0 ) got = Reacts.GetLayer( at, l, member );
		if ( got < 0 ) got = Sounds.GetLayer( at, l, member );
		return got >= 0 ? got : Crafts.GetLayer( at, l, member );
	}

	int Thing( int at, object thing, string what )
	{
		if ( thing is null ) return _m.Fail( $"This layer has no {what} yet" ) ? 1 : 0;
		_m.SetObject( at, PicassoFxOps.KindObject, thing );
		return 1;
	}

	public int SetLayer( PicassoFxLayer l, int member, int v )
	{
		var m = _m;
		var e = l.Extras;
		var sound = Sounds.SetLayer( l, member, v );
		if ( sound >= 0 ) return sound;
		switch ( member )
		{
			case PicassoFxExtraNames.Collide:
			case PicassoFxExtraNames.StickOnHit:
			case PicassoFxExtraNames.DieOnHit:
			case PicassoFxExtraNames.InheritColor:
			{
				if ( !m.IsKind( v, PicassoFxOps.KindBool, "It" ) ) return 0;
				if ( l.Kind != PicassoFxLayer.KindSprite ) return m.Fail( "Only sprite layers' sprites collide, stick, die on hits or inherit" ) ? 1 : 0;
				var on = m.X[v] != 0;
				if ( member == PicassoFxExtraNames.Collide ) e.Collide = on;
				else if ( member == PicassoFxExtraNames.StickOnHit ) e.StickOnHit = on;
				else if ( member == PicassoFxExtraNames.DieOnHit ) e.DieOnHit = on;
				else e.InheritColor = on;
				return 1;
			}
			case PicassoFxExtraNames.DecalOnHit:
			{
				if ( m.K[v] == PicassoFxOps.KindText && ((string)m.O[v]).Trim() == "" )
				{
					e.DecalOnHit = -1;
					return 1;
				}
				var kind = KindOfDecal( v );
				if ( m.Fault is not null ) return 0;
				if ( kind >= 0 ) e.DecalOnHit = kind;
				return 1;
			}
			case PicassoFxExtraNames.ColorOverLife:
				if ( !(m.O[v] is PicassoFxGradient gradient) || m.K[v] != PicassoFxOps.KindObject ) return m.Fail( "ColorOverLife takes a Gradient( ... )" ) ? 1 : 0;
				e.ColorOverLife = gradient;
				return 1;
			case PicassoFxExtraNames.SizeOverLife:
			case PicassoFxExtraNames.AlphaOverLife:
			case PicassoFxExtraNames.SpeedOverLife:
			{
				if ( !(m.O[v] is PicassoFxCurve curve) || m.K[v] != PicassoFxOps.KindObject ) return m.Fail( "It takes a Curve( ... )" ) ? 1 : 0;
				if ( member == PicassoFxExtraNames.SizeOverLife ) e.SizeOverLife = curve;
				else if ( member == PicassoFxExtraNames.AlphaOverLife ) e.AlphaOverLife = curve;
				else e.SpeedOverLife = curve;
				return 1;
			}
			case PicassoFxExtraNames.SwirlAxis:
			case PicassoFxExtraNames.Wind:
			{
				if ( !m.IsKind( v, PicassoFxOps.KindVector, member == PicassoFxExtraNames.Wind ? "Wind" : "SwirlAxis" ) ) return 0;
				var vector = VectorAt( v );
				if ( member == PicassoFxExtraNames.Wind ) e.SetWind( vector );
				else e.SetSwirlAxis( vector );
				return 1;
			}
			case PicassoFxExtraNames.ModelField:
				return SetModel( l, v );
			case PicassoFxExtraNames.OnDie:
			case PicassoFxExtraNames.OnHit:
			case PicassoFxExtraNames.OnSpawn:
			{
				if ( !m.IsKind( v, PicassoFxOps.KindFunction, "It" ) ) return 0;
				if ( m.Program.FunctionArguments[(int)m.X[v]] != 1 ) return m.Fail( "OnDie, OnHit and OnSpawn take one argument: the sprite" ) ? 1 : 0;
				if ( l.Kind != PicassoFxLayer.KindSprite ) return m.Fail( "Only sprite layers have OnDie, OnHit and OnSpawn" ) ? 1 : 0;
				var function = (int)m.X[v];
				if ( member == PicassoFxExtraNames.OnDie ) e.OnDie = function;
				else if ( member == PicassoFxExtraNames.OnHit ) e.OnHit = function;
				else e.OnSpawn = function;
				return 1;
			}
		}

		switch ( member )
		{
			case PicassoFxExtraNames.Bounce:
			case PicassoFxExtraNames.Friction:
			case PicassoFxExtraNames.DecalSize:
			case PicassoFxExtraNames.DecalSeconds:
			case PicassoFxExtraNames.Swirl:
			case PicassoFxExtraNames.Turbulence:
			case PicassoFxExtraNames.TurbulenceScale:
			case PicassoFxExtraNames.Drag:
			case PicassoFxExtraNames.Tumble:
			case PicassoFxExtraNames.InheritVelocity:
				break;
			default:
			{
				var set = _motion.SetLayer( l, member, v );
				if ( set < 0 ) set = Shows.SetLayer( l, member, v );
				if ( set < 0 ) set = Reacts.SetLayer( l, member, v );
				return set >= 0 ? set : Crafts.SetLayer( l, member, v );
			}
		}

		if ( !m.IsNumber( v, "It" ) ) return 0;
		var n = Finite( m.X[v] );
		switch ( member )
		{
			case PicassoFxExtraNames.Bounce: e.SetBounce( n ); break;
			case PicassoFxExtraNames.Friction: e.SetFriction( n ); break;
			case PicassoFxExtraNames.DecalSize: e.SetDecalSize( n ); break;
			case PicassoFxExtraNames.DecalSeconds: e.SetDecalSeconds( n ); break;
			case PicassoFxExtraNames.Swirl: e.SetSwirl( n ); break;
			case PicassoFxExtraNames.Turbulence: e.SetTurbulence( n ); break;
			case PicassoFxExtraNames.TurbulenceScale: e.SetTurbulenceScale( n ); break;
			case PicassoFxExtraNames.Drag: e.SetDrag( n ); break;
			case PicassoFxExtraNames.Tumble: e.SetTumble( n ); break;
			default: e.SetInheritVelocity( n ); break;
		}
		return 1;
	}

	// layer.Model = "coin" (or a listed path); an unknown name keeps sprites and says so, never loading it
	int SetModel( PicassoFxLayer l, int v )
	{
		var m = _m;
		if ( !m.IsKind( v, PicassoFxOps.KindText, "Model" ) ) return 0;
		if ( l.Kind != PicassoFxLayer.KindSprite ) return m.Fail( "Only sprite layers can be drawn as models" ) ? 1 : 0;
		var name = (string)m.O[v];
		if ( name.Trim() == "" )
		{
			l.Extras.ModelId = -1;
			return 1;
		}
		var id = PicassoFxModels.Find( name );
		if ( id < 0 ) Say( $"No model called \"{Short( name )}\" in the list: drawn as sprites.{Near( PicassoFxModels.Names(), name )}" );
		l.Extras.ModelId = id;
		return 1;
	}

	// ---- Methods

	public int Call( int at, object o, int method, int count )
	{
		var m = _m;
		var a = at + 1;
		switch ( method )
		{
			case PicassoFxExtraNames.At:
			{
				if ( !(o is PicassoFxCurve) && !(o is PicassoFxGradient) ) return m.Fail( $"A {m.Show( at )} has no At: a curve or a gradient has" ) ? 1 : 0;
				if ( !m.IsNumber( a, "At's place" ) ) return 0;
				var t = Finite( m.X[a] );
				if ( o is PicassoFxCurve curve ) m.SetNumber( at, curve.At( t ) );
				else
				{
					var g = (PicassoFxGradient)o;
					g.At( t );
					m.SetColour( at, g.R, g.G, g.B, g.A );
				}
				return 1;
			}
			case PicassoFxExtraNames.AttractTo:
			case PicassoFxExtraNames.RepelFrom:
			{
				var l = o as PicassoFxLayer;
				if ( l is null || l.Kind != PicassoFxLayer.KindSprite ) return m.Fail( "AttractTo and RepelFrom are a sprite layer's" ) ? 1 : 0;
				if ( !m.IsNumber( a + 1, "Its strength" ) ) return 0;
				var e = l.Extras;
				if ( m.K[a] == PicassoFxOps.KindChoice && (int)m.Y[a] == PicassoFxLibrary.ChoiceJoint )
				{
					e.AttractKind = PicassoFxLayerExtras.AttractJointTarget;
					e.AttractJoint = (int)m.X[a];
				}
				else if ( m.K[a] == PicassoFxOps.KindVector )
				{
					var point = VectorAt( a );
					if ( !PicassoFxCaps.Finite( point ) ) return m.Fail( "Its point must be a finite place" ) ? 1 : 0;
					e.AttractKind = PicassoFxLayerExtras.AttractPoint;
					e.AttractPointAt = point;
					e.AttractAt = point;
				}
				else return m.Fail( "It takes a joint (Joint.*) or a world place (a Vector3)" ) ? 1 : 0;
				var strength = Finite( m.X[a + 1] );
				e.SetAttractStrength( method == PicassoFxExtraNames.RepelFrom ? -strength : strength );
				m.SetNil( at );
				return 1;
			}
			case PicassoFxExtraNames.SubEmit:
			{
				var l = o as PicassoFxLayer;
				var child = m.K[a] == PicassoFxOps.KindObject ? m.O[a] as PicassoFxLayer : null;
				if ( l is null || l.Kind != PicassoFxLayer.KindSprite || child is null || child.Kind != PicassoFxLayer.KindSprite ) return m.Fail( "SubEmit is a sprite layer's, with another sprite layer: parent.SubEmit( child, On.Die, 20 )" ) ? 1 : 0;
				if ( child == l ) return m.Fail( "A layer can't sub-emit itself" ) ? 1 : 0;
				if ( !Choice( a + 1, PicassoFxExtraNames.ChoiceOn, "SubEmit's moment" ) || !m.IsNumber( a + 2, "SubEmit's count" ) ) return 0;
				if ( !l.Extras.AddSubEmit( child, (int)m.X[a + 1], (int)Finite( m.X[a + 2] ) ) ) return m.Fail( $"A layer has at most {PicassoFxCaps.SubEmitsPerLayer} sub-emits" ) ? 1 : 0;
				m.SetNil( at );
				return 1;
			}
		}
		var called = _motion.Method( at, o, method, count );
		if ( called < 0 ) called = Shows.Method( at, o, method, count );
		if ( called < 0 ) called = Reacts.Method( at, o, method, count );
		if ( called < 0 ) called = Gears.Method( at, o, method, count );
		if ( called < 0 ) called = Rig.Method( at, o, method, count );
		if ( called < 0 ) called = Things.Method( at, o, method, count );
		return called >= 0 ? called : Crafts.Method( at, o, method, count );
	}

	// ---- Helpers

	bool Choice( int at, int kind, string what )
	{
		var m = _m;
		if ( m.K[at] == PicassoFxOps.KindChoice && (int)m.Y[at] == kind ) return true;
		var space = kind == PicassoFxExtraNames.ChoiceEase ? "Ease.*" : kind == PicassoFxExtraNames.ChoiceDecal ? "Decal.*" : "On.*";
		return m.Fail( $"{what} must be one of {space}" );
	}

	// Said in the code window, as Print is; never stops the effect
	public void Say( string text )
	{
		var printed = _m.Printed;
		printed.Add( text );
		if ( printed.Count > PicassoFxNatives.MaxPrinted ) printed.RemoveAt( 0 );
	}

	static string Near( List<string> options, string value )
	{
		var near = PicassoFxValueSets.NearestOf( options, value );
		return near is null ? "" : $" Did you mean {near}?";
	}

	static string Short( string text ) => text.Length > 40 ? text.Substring( 0, 40 ) : text;

	static float Finite( double value ) => double.IsFinite( value ) ? (float)Math.Clamp( value, -1e6, 1e6 ) : 0f;

	Vector3 VectorAt( int at ) => new Vector3( Finite( _m.X[at] ), Finite( _m.Y[at] ), Finite( _m.Z[at] ) );

	void Vector( int at, Vector3 v ) => _m.SetVector( at, v.x, v.y, v.z );
}
