/// <summary>
/// What a sprite layer's swarm (<see cref="PicassoFxSwarm"/>) keeps for the effect-code additions, per sprite in
/// fixed arrays beside the swarm's own: its generation (a sub-emitter's child is one below its parent), a colour
/// it inherited, the surface plane it last traced towards (collision), and whether it stuck. Plus the moments this
/// frame (sprites dying, hitting, being made) for the layer's <c>OnDie</c> / <c>OnHit</c> / <c>OnSpawn</c>
/// functions, and the children queued for this layer by sub-emits. Moves sprites under forces and collision
/// (<see cref="Move"/>) and bends their look by the layer's curves (<see cref="Look"/>). Nothing allocates per frame.
/// Collision: each colliding layer traces at most <see cref="PicassoFxCaps.TracesPerLayer"/> sprites a frame (taking
/// turns), each along the path it will travel until its next turn; the plane it finds is tested every frame without a trace.
/// </summary>
public sealed class PicassoFxSwarmExtras
{
	const int Most = PicassoFxSwarm.Most;
	const int MostMoments = PicassoFxCaps.MomentsPerLayer;
	const int MostChildren = 16;
	const int MostPlaces = 8;
	// A hit faster than this into the surface counts as a hit (moments, decals); slower is resting on it
	const float HitSpeed = 20f;
	// How far above a plane a sprite is put back after crossing it (inches)
	const float Skin = 0.05f;

	public int[] Depth { get; set; } = new int[Most];
	public bool[] Tinted { get; set; } = new bool[Most];
	public float[] TintR { get; set; } = new float[Most];
	public float[] TintG { get; set; } = new float[Most];
	public float[] TintB { get; set; } = new float[Most];
	public bool[] HasPlane { get; set; } = new bool[Most];
	public float[] PlaneX { get; set; } = new float[Most];
	public float[] PlaneY { get; set; } = new float[Most];
	public float[] PlaneZ { get; set; } = new float[Most];
	public float[] PlaneD { get; set; } = new float[Most];
	public bool[] Stuck { get; set; } = new bool[Most];

	/// <summary>The world collision traces through (set by whoever runs the effect); null traces nothing.</summary>
	public PicassoFxWorld World { get; set; }

	/// <summary>The children every layer of the effect may make this frame together (set by whoever runs it).</summary>
	public PicassoFxSpawnBudget Budget { get; set; }

	/// <summary>Whose effect this is, for decal caps.</summary>
	public string Owner { get; set; } = "";

	/// <summary>The effect's time, for turbulence drifting.</summary>
	public float Time { get; set; }

	/// <summary>
	/// The generation a sprite made now would be: 0 normally; while a sprite's moment function runs, one below that
	/// sprite (so <c>EmitAt</c> inside <c>OnDie</c> makes children, held to the depth and the frame's budget).
	/// </summary>
	public int CallDepth { get; set; }

	// This frame's moments
	public int MomentCount { get; private set; }
	public int[] MomentKind { get; set; } = new int[MostMoments];
	public float[] MX { get; set; } = new float[MostMoments];
	public float[] MY { get; set; } = new float[MostMoments];
	public float[] MZ { get; set; } = new float[MostMoments];
	public float[] MVx { get; set; } = new float[MostMoments];
	public float[] MVy { get; set; } = new float[MostMoments];
	public float[] MVz { get; set; } = new float[MostMoments];
	public float[] MNx { get; set; } = new float[MostMoments];
	public float[] MNy { get; set; } = new float[MostMoments];
	public float[] MNz { get; set; } = new float[MostMoments];
	public float[] MR { get; set; } = new float[MostMoments];
	public float[] MG { get; set; } = new float[MostMoments];
	public float[] MB { get; set; } = new float[MostMoments];
	public float[] MSeed { get; set; } = new float[MostMoments];
	public float[] MAge { get; set; } = new float[MostMoments];
	public float[] MLife { get; set; } = new float[MostMoments];
	public int[] MDepth { get; set; } = new int[MostMoments];

	/// <summary>How many hits it has had, traces it made and children it was refused (budget or depth), since the start (for checks).</summary>
	public int Hits { get; private set; }
	public int Traces { get; private set; }
	public int ChildrenRefused { get; private set; }

	// ---- Batch 2: trails, emitting from the wearer's surfaces, paths

	/// <summary>Each trailed sprite's last points (world), newest at its head: row i holds sprite i's (the first <see cref="PicassoFxCaps.TrailedPerLayer"/> sprites).</summary>
	public float[] TrailX { get; set; } = new float[PicassoFxCaps.TrailedPerLayer * PicassoFxCaps.TrailPoints];
	public float[] TrailY { get; set; } = new float[PicassoFxCaps.TrailedPerLayer * PicassoFxCaps.TrailPoints];
	public float[] TrailZ { get; set; } = new float[PicassoFxCaps.TrailedPerLayer * PicassoFxCaps.TrailPoints];
	public int[] TrailCount { get; set; } = new int[PicassoFxCaps.TrailedPerLayer];
	public int[] TrailHead { get; set; } = new int[PicassoFxCaps.TrailedPerLayer];
	float[] _trailNext = new float[PicassoFxCaps.TrailedPerLayer];

	/// <summary>Where sprites come from with <c>ComesFrom.Body</c>, <c>Cosmetics</c> or <c>Weapon</c> (null: from the layer's place).</summary>
	public PicassoFxSurfacePort Surfaces { get; set; }

	// The layer's place and frame this step, and whether its sprites follow it (their places are then in its frame)
	Vector3 _place;
	Rotation _facing = Rotation.Identity;
	bool _local;

	/// <summary>The layer's place and frame for this step (the swarm calls it first), and how long the step is (seconds: the place's speed comes from its last two places).</summary>
	public void At( Vector3 place, Rotation facing, bool local, float dt )
	{
		Track( place, dt );
		_place = place;
		_facing = facing;
		_local = local;
	}

	// The anchor's last place, whether there is one, and its velocity from the last two (a jump too fast is a teleport: none)
	Vector3 _lastPlace;
	bool _tracked;

	/// <summary>How fast the layer's place moves (inches a second, at most <see cref="PicassoFxCaps.AnchorMostSpeed"/>): what InheritVelocity gives new sprites.</summary>
	public Vector3 AnchorVelocity { get; private set; }

	void Track( Vector3 place, float dt )
	{
		if ( !PicassoFxCaps.Finite( place ) ) return;
		if ( _tracked && dt > 0f )
		{
			var v = (place - _lastPlace) / dt;
			var speed = v.Length;
			if ( !float.IsFinite( speed ) || speed > PicassoFxCaps.AnchorTeleportSpeed ) v = Vector3.Zero;
			else if ( speed > PicassoFxCaps.AnchorMostSpeed ) v = v * (PicassoFxCaps.AnchorMostSpeed / speed);
			AnchorVelocity = v;
		}
		_lastPlace = place;
		_tracked = true;
	}

	/// <summary>Where sprite <paramref name="i"/> is in the world (a following sprite's place is in the layer's frame: x right, y up, z out).</summary>
	public Vector3 WorldOf( PicassoFxSwarm s, int i ) => _local ? _place + _facing * new Vector3( s.Pz[i], -s.Px[i], s.Py[i] ) : new Vector3( s.Px[i], s.Py[i], s.Pz[i] );

	/// <summary>Trail point <paramref name="k"/> of sprite <paramref name="i"/>, 0 the newest.</summary>
	public Vector3 TrailPoint( int i, int k )
	{
		var n = PicassoFxCaps.TrailPoints;
		var at = i * n + ((TrailHead[i] - k + n * 2) % n);
		return new Vector3( TrailX[at], TrailY[at], TrailZ[at] );
	}

	// Sprite i came from the wearer's body, cosmetics or weapon: a point on that surface, out along its normal
	void FromSurface( PicassoFxSwarm s, PicassoFxLayer layer, int i )
	{
		var which = layer.ComesFrom - PicassoFxExtraNames.ComesFromBody;
		if ( Surfaces is null || which < 0 || which > 2 ) return;
		var u = s.Seed[i];
		var v = PicassoFxRandom.Hash( u * 7919.0 + i * 0.37 );
		if ( !Surfaces.Pick( which, u, v ) ) return;
		var speed = MathF.Sqrt( s.Vx[i] * s.Vx[i] + s.Vy[i] * s.Vy[i] + s.Vz[i] * s.Vz[i] );
		var at = new Vector3( Surfaces.X, Surfaces.Y, Surfaces.Z );
		var normal = new Vector3( Surfaces.NX, Surfaces.NY, Surfaces.NZ );
		if ( !PicassoFxCaps.Finite( at ) || !PicassoFxCaps.Within( at, _place, PicassoFxCaps.MostFromBody ) ) return;
		if ( !_local )
		{
			s.Px[i] = at.x;
			s.Py[i] = at.y;
			s.Pz[i] = at.z;
			s.Vx[i] = normal.x * speed;
			s.Vy[i] = normal.y * speed;
			s.Vz[i] = normal.z * speed;
			return;
		}
		var back = _facing.Inverse;
		var d = back * (at - _place);
		var w = back * normal;
		s.Px[i] = -d.y;
		s.Py[i] = d.z;
		s.Pz[i] = d.x;
		s.Vx[i] = -w.y * speed;
		s.Vy[i] = w.z * speed;
		s.Vz[i] = w.x * speed;
	}

	// The layer's path: each sprite at its place along it (its offset by seed, plus its age times the path's speed)
	void Ride( PicassoFxSwarm s, PicassoFxLayer layer, float scale )
	{
		var e = layer.Extras;
		var path = e.Path;
		var spread = path.InShapeUnits ? layer.Spread * scale : scale;
		var speed = layer.Speed * scale;
		for ( int i = 0; i < s.Count; i++ )
		{
			path.At( e.PathOffset * s.Seed[i] + s.Age[i] * e.PathSpeed );
			var x = path.PX * spread;
			var y = path.PY * spread;
			var z = path.PZ * spread;
			if ( _local )
			{
				s.Px[i] = x;
				s.Py[i] = y;
				s.Pz[i] = z;
				s.Vx[i] = path.WX * speed;
				s.Vy[i] = path.WY * speed;
				s.Vz[i] = path.WZ * speed;
				continue;
			}
			var at = _place + _facing * new Vector3( z, -x, y );
			var way = _facing * new Vector3( path.WZ, -path.WX, path.WY );
			s.Px[i] = at.x;
			s.Py[i] = at.y;
			s.Pz[i] = at.z;
			s.Vx[i] = way.x * speed;
			s.Vy[i] = way.y * speed;
			s.Vz[i] = way.z * speed;
		}
	}

	// The trailed sprites' points: one more every Trail / TrailPoints seconds of their life
	void Record( PicassoFxSwarm s, PicassoFxLayer layer )
	{
		var every = layer.Extras.Trail / PicassoFxCaps.TrailPoints;
		var n = PicassoFxCaps.TrailPoints;
		var trailed = Math.Min( s.Count, PicassoFxCaps.TrailedPerLayer );
		for ( int i = 0; i < trailed; i++ )
		{
			if ( TrailCount[i] > 0 && s.Age[i] < _trailNext[i] ) continue;
			_trailNext[i] = s.Age[i] + every;
			var at = WorldOf( s, i );
			TrailHead[i] = (TrailHead[i] + 1) % n;
			var k = i * n + TrailHead[i];
			TrailX[k] = at.x;
			TrailY[k] = at.y;
			TrailZ[k] = at.z;
			if ( TrailCount[i] < n ) TrailCount[i]++;
		}
	}

	void CopyTrail( int from, int to )
	{
		if ( to >= PicassoFxCaps.TrailedPerLayer ) return;
		if ( from >= PicassoFxCaps.TrailedPerLayer )
		{
			TrailCount[to] = 0;
			return;
		}
		var n = PicassoFxCaps.TrailPoints;
		for ( int k = 0; k < n; k++ )
		{
			TrailX[to * n + k] = TrailX[from * n + k];
			TrailY[to * n + k] = TrailY[from * n + k];
			TrailZ[to * n + k] = TrailZ[from * n + k];
		}
		TrailCount[to] = TrailCount[from];
		TrailHead[to] = TrailHead[from];
		_trailNext[to] = _trailNext[from];
	}

	// Children queued for this layer by sub-emits, made at its next step
	int _children;
	float[] _cx = new float[MostChildren];
	float[] _cy = new float[MostChildren];
	float[] _cz = new float[MostChildren];
	float[] _cvx = new float[MostChildren];
	float[] _cvy = new float[MostChildren];
	float[] _cvz = new float[MostChildren];
	float[] _cr = new float[MostChildren];
	float[] _cg = new float[MostChildren];
	float[] _cb = new float[MostChildren];
	int[] _ccount = new int[MostChildren];
	int[] _cdepth = new int[MostChildren];

	int[] _placeDepth = new int[MostPlaces];
	int _spawnDepth;
	int _cursor;
	PicassoFxForces _forces = new PicassoFxForces();

	/// <summary>Empties it with the swarm.</summary>
	public void Clear()
	{
		MomentCount = 0;
		_children = 0;
		_cursor = 0;
	}

	/// <summary>A new frame's step: last frame's moments were taken.</summary>
	public void Begin() => MomentCount = 0;

	/// <summary>Sprite <paramref name="from"/> takes <paramref name="to"/>'s place (the swarm drops a dead one).</summary>
	public void Copy( int from, int to )
	{
		Depth[to] = Depth[from];
		Tinted[to] = Tinted[from];
		TintR[to] = TintR[from];
		TintG[to] = TintG[from];
		TintB[to] = TintB[from];
		HasPlane[to] = HasPlane[from];
		PlaneX[to] = PlaneX[from];
		PlaneY[to] = PlaneY[from];
		PlaneZ[to] = PlaneZ[from];
		PlaneD[to] = PlaneD[from];
		Stuck[to] = Stuck[from];
		CopyTrail( from, to );
	}

	/// <summary>Sprite <paramref name="i"/> was just made: it starts clean, a generation of <see cref="_spawnDepth"/>, and its moment is kept when wanted.</summary>
	public void Spawned( PicassoFxSwarm s, PicassoFxLayer layer, int i )
	{
		Depth[i] = _spawnDepth;
		Tinted[i] = false;
		HasPlane[i] = false;
		// New sprites in the world (not a sub-emitter's children: theirs is their parent's) take a share of the anchor's speed
		if ( _spawnDepth == 0 && !s.Local && layer.Extras.InheritVelocity > 0f )
		{
			var v = AnchorVelocity * layer.Extras.InheritVelocity;
			s.Vx[i] += v.x;
			s.Vy[i] += v.y;
			s.Vz[i] += v.z;
		}
		Stuck[i] = false;
		if ( i < PicassoFxCaps.TrailedPerLayer ) TrailCount[i] = 0;
		if ( layer.ComesFrom >= PicassoFxExtraNames.ComesFromBody ) FromSurface( s, layer, i );
		if ( layer.Extras.WantsMoment( PicassoFxLayerExtras.OnSpawnMoment ) ) Moment( s, layer, i, PicassoFxLayerExtras.OnSpawnMoment, 0f, 0f, 1f );
	}

	/// <summary>Sprite <paramref name="i"/> is dying now.</summary>
	public void Died( PicassoFxSwarm s, PicassoFxLayer layer, int i )
	{
		if ( layer.Extras.WantsMoment( PicassoFxLayerExtras.OnDieMoment ) ) Moment( s, layer, i, PicassoFxLayerExtras.OnDieMoment, 0f, 0f, 1f );
	}

	/// <summary>How many of <paramref name="count"/> sprites asked for by a script (<c>EmitAt</c>, <c>Emit</c>) may be made now: all, outside a sprite's moment function; inside one, those the depth and the frame's budget allow.</summary>
	public int Allow( int count )
	{
		if ( CallDepth <= 0 ) return count;
		if ( CallDepth > PicassoFxCaps.SubEmitDepth )
		{
			ChildrenRefused += count;
			return 0;
		}
		var allowed = Budget is null ? count : Budget.Take( count );
		ChildrenRefused += count - allowed;
		return allowed;
	}

	/// <summary>The swarm queued a place (<c>EmitAt</c>) at <paramref name="index"/>: its sprites are a generation of <see cref="CallDepth"/>.</summary>
	public void QueuedPlace( int index )
	{
		if ( index >= 0 && index < MostPlaces ) _placeDepth[index] = Math.Max( 0, CallDepth );
	}

	/// <summary>The generation sprites made for queued place <paramref name="index"/> are, set before the swarm makes them.</summary>
	public void MakingPlace( int index ) => _spawnDepth = index >= 0 && index < MostPlaces ? _placeDepth[index] : 0;

	/// <summary>Back to the layer's own generation after places were made.</summary>
	public void MadePlaces() => _spawnDepth = 0;

	/// <summary>Queues <paramref name="count"/> children for this layer at a place, moving and tinted as given, of generation <paramref name="depth"/>; refused past the depth or the budget.</summary>
	public bool QueueChild( float x, float y, float z, float vx, float vy, float vz, float r, float g, float b, int count, int depth )
	{
		if ( count <= 0 ) return false;
		if ( depth > PicassoFxCaps.SubEmitDepth )
		{
			ChildrenRefused += count;
			return false;
		}
		var allowed = Budget is null ? count : Budget.Take( count );
		ChildrenRefused += count - allowed;
		if ( allowed <= 0 || _children >= MostChildren ) return false;
		var c = _children++;
		_cx[c] = x;
		_cy[c] = y;
		_cz[c] = z;
		_cvx[c] = vx;
		_cvy[c] = vy;
		_cvz[c] = vz;
		_cr[c] = r;
		_cg[c] = g;
		_cb[c] = b;
		_ccount[c] = allowed;
		_cdepth[c] = depth;
		return true;
	}

	/// <summary>Makes the children queued for this layer (the swarm's per-layer cap still holds).</summary>
	public void MakeChildren( PicassoFxSwarm s, PicassoFxLayer layer, Vector3 place, Rotation facing, float scale, PicassoFxShapeGeometry geometry, bool hasShape )
	{
		if ( _children == 0 ) return;
		var e = layer.Extras;
		for ( int c = 0; c < _children; c++ )
		{
			_spawnDepth = _cdepth[c];
			var at = s.Local ? place : new Vector3( _cx[c], _cy[c], _cz[c] );
			for ( int n = 0; n < _ccount[c] && s.Count < PicassoFxSwarm.Most; n++ )
			{
				s.Spawn( layer, at, facing, scale, geometry, hasShape );
				var i = s.Count - 1;
				if ( !s.Local && e.InheritVelocity > 0f )
				{
					s.Vx[i] += _cvx[c] * e.InheritVelocity;
					s.Vy[i] += _cvy[c] * e.InheritVelocity;
					s.Vz[i] += _cvz[c] * e.InheritVelocity;
				}
				if ( e.InheritColor )
				{
					Tinted[i] = true;
					TintR[i] = _cr[c];
					TintG[i] = _cg[c];
					TintB[i] = _cb[c];
				}
			}
		}
		_children = 0;
		_spawnDepth = 0;
	}

	/// <summary>
	/// Moves the sprites on by <paramref name="dt"/> under gravity (<paramref name="fall"/>, already scaled), the
	/// layer's forces and speed curve, and collision. <paramref name="place"/> / <paramref name="facing"/> are the
	/// layer's; following sprites (<paramref name="local"/>) move in its frame and never collide.
	/// </summary>
	public void Move( PicassoFxSwarm s, PicassoFxLayer layer, float dt, float fall, Vector3 place, Rotation facing, bool local )
	{
		var e = layer.Extras;
		var f = _forces;
		Frame( e, place, facing, local, dt );
		var speedCurve = e.SpeedOverLife;
		for ( int i = 0; i < s.Count; i++ )
		{
			if ( Stuck[i] ) continue;
			if ( local ) s.Vy[i] -= fall;
			else s.Vz[i] -= fall;
			f.Step( s.Px[i], s.Py[i], s.Pz[i], s.Vx[i], s.Vy[i], s.Vz[i], s.Seed[i], dt );
			s.Vx[i] = f.VX;
			s.Vy[i] = f.VY;
			s.Vz[i] = f.VZ;
			var k = speedCurve is null ? dt : dt * speedCurve.At( s.LifeOf( i, layer ) );
			s.Px[i] = f.PX + f.VX * k;
			s.Py[i] = f.PY + f.VY * k;
			s.Pz[i] = f.PZ + f.VZ * k;
		}

		if ( !e.Collide || local ) return;
		for ( int i = 0; i < s.Count; i++ ) if ( HasPlane[i] && !Stuck[i] ) Against( s, layer, i );
		TraceTurns( s, layer, dt, fall );
	}

	// The forces' shared values in the swarm's space this frame
	void Frame( PicassoFxLayerExtras e, Vector3 place, Rotation facing, bool local, float dt )
	{
		var f = _forces;
		f.Time = Time;
		f.SwirlRate = e.Swirl * MathF.PI / 180f;
		f.Turbulence = e.Turbulence;
		f.TurbulenceScale = e.TurbulenceScale;
		f.Drag = e.Drag;
		f.Attracts = e.AttractKind != PicassoFxLayerExtras.AttractNone;
		f.AttractStrength = e.AttractStrength;
		if ( !local )
		{
			f.CentreX = place.x;
			f.CentreY = place.y;
			f.CentreZ = place.z;
			f.AxisX = e.SwirlAxis.x;
			f.AxisY = e.SwirlAxis.y;
			f.AxisZ = e.SwirlAxis.z;
			f.WindX = e.Wind.x;
			f.WindY = e.Wind.y;
			f.WindZ = e.Wind.z;
			f.AttractX = e.AttractAt.x;
			f.AttractY = e.AttractAt.y;
			f.AttractZ = e.AttractAt.z;
		}
		else
		{
			// The layer's frame: x right, y up, z out; world = place + facing * ( z, -x, y )
			var back = facing.Inverse;
			var axis = back * e.SwirlAxis;
			var wind = back * e.Wind;
			var target = back * (e.AttractAt - place);
			f.CentreX = 0f;
			f.CentreY = 0f;
			f.CentreZ = 0f;
			f.AxisX = -axis.y;
			f.AxisY = axis.z;
			f.AxisZ = axis.x;
			f.WindX = -wind.y;
			f.WindY = wind.z;
			f.WindZ = wind.x;
			f.AttractX = -target.y;
			f.AttractY = target.z;
			f.AttractZ = target.x;
		}
		f.Begin( dt );
	}

	// Sprite i against the plane it last traced towards: put back on it and bounced, stuck or killed
	void Against( PicassoFxSwarm s, PicassoFxLayer layer, int i )
	{
		var nx = PlaneX[i];
		var ny = PlaneY[i];
		var nz = PlaneZ[i];
		var above = nx * s.Px[i] + ny * s.Py[i] + nz * s.Pz[i] - PlaneD[i];
		if ( above >= Skin ) return;
		var push = Skin - above;
		s.Px[i] += nx * push;
		s.Py[i] += ny * push;
		s.Pz[i] += nz * push;
		var into = nx * s.Vx[i] + ny * s.Vy[i] + nz * s.Vz[i];
		if ( into >= 0f ) return;

		var e = layer.Extras;
		var struck = into < -HitSpeed;
		if ( struck )
		{
			Hits++;
			if ( e.WantsMoment( PicassoFxLayerExtras.OnHitMoment ) ) Moment( s, layer, i, PicassoFxLayerExtras.OnHitMoment, nx, ny, nz );
			if ( e.DecalOnHit >= 0 && World is not null )
			{
				var c = layer.Colour;
				World.Decal( Owner, e.DecalOnHit, new Vector3( s.Px[i], s.Py[i], s.Pz[i] ), new Vector3( nx, ny, nz ), e.DecalSize, new Color( c.r, c.g, c.b, 1f ), e.DecalSeconds );
			}
		}

		if ( e.DieOnHit && struck )
		{
			s.Age[i] = layer.Lifetime;
			s.Vx[i] = 0f;
			s.Vy[i] = 0f;
			s.Vz[i] = 0f;
			return;
		}

		if ( e.StickOnHit )
		{
			Stuck[i] = true;
			s.Vx[i] = 0f;
			s.Vy[i] = 0f;
			s.Vz[i] = 0f;
			return;
		}

		// Bounce: the part into the surface turned back (times Bounce), the rest slowed by Friction
		var tx = s.Vx[i] - nx * into;
		var ty = s.Vy[i] - ny * into;
		var tz = s.Vz[i] - nz * into;
		var keep = 1f - e.Friction;
		var back = -into * e.Bounce;
		if ( back < HitSpeed * 0.5f ) back = 0f;
		s.Vx[i] = tx * keep + nx * back;
		s.Vy[i] = ty * keep + ny * back;
		s.Vz[i] = tz * keep + nz * back;
	}

	// The traces this frame: a few sprites, taking turns, each along the path it will travel until its next turn
	void TraceTurns( PicassoFxSwarm s, PicassoFxLayer layer, float dt, float fall )
	{
		var w = World;
		if ( w is null || s.Count == 0 ) return;
		var turns = Math.Min( PicassoFxCaps.TracesPerLayer, s.Count );
		var ahead = dt * ((s.Count + turns - 1) / turns + 1) * 1.25f;
		var g = dt > 0f ? fall / dt : 0f;
		for ( int k = 0; k < turns; k++ )
		{
			if ( w.OwnerTracesLeft <= 0 ) return;
			if ( _cursor >= s.Count ) _cursor = 0;
			var i = _cursor++;
			if ( Stuck[i] ) continue;
			var dx = s.Vx[i] * ahead;
			var dy = s.Vy[i] * ahead;
			var dz = s.Vz[i] * ahead - 0.5f * g * ahead * ahead;
			// Resting sprites still look a little down, so they keep the ground under them
			if ( dx * dx + dy * dy + dz * dz < 1f ) dz -= 2f;
			Traces++;
			if ( !w.Trace( s.Px[i], s.Py[i], s.Pz[i], s.Px[i] + dx, s.Py[i] + dy, s.Pz[i] + dz ) )
			{
				HasPlane[i] = false;
				continue;
			}
			HasPlane[i] = true;
			PlaneX[i] = w.NormalX;
			PlaneY[i] = w.NormalY;
			PlaneZ[i] = w.NormalZ;
			PlaneD[i] = w.NormalX * w.HitX + w.NormalY * w.HitY + w.NormalZ * w.HitZ;
		}
	}

	// Keeps sprite i's moment, and queues the children its layer's sub-emits make from it
	void Moment( PicassoFxSwarm s, PicassoFxLayer layer, int i, int kind, float nx, float ny, float nz )
	{
		var e = layer.Extras;
		float r = s.OutR[i];
		float g = s.OutG[i];
		float b = s.OutB[i];
		if ( kind == PicassoFxLayerExtras.OnSpawnMoment )
		{
			// Not looked at yet this frame: its start colour
			r = layer.Colour.r;
			g = layer.Colour.g;
			b = layer.Colour.b;
		}
		var world = !s.Local;
		for ( int k = 0; k < e.SubCount; k++ )
		{
			if ( e.SubMoments[k] != kind || e.SubLayers[k] is null || !world ) continue;
			e.SubLayers[k].Swarm.Extras.QueueChild( s.Px[i], s.Py[i], s.Pz[i], s.Vx[i], s.Vy[i], s.Vz[i], r, g, b, e.SubCounts[k], Depth[i] + 1 );
		}

		var wanted = kind == PicassoFxLayerExtras.OnDieMoment ? e.OnDie : kind == PicassoFxLayerExtras.OnHitMoment ? e.OnHit : e.OnSpawn;
		if ( wanted < 0 || MomentCount >= MostMoments ) return;
		var m = MomentCount++;
		MomentKind[m] = kind;
		MX[m] = s.Px[i];
		MY[m] = s.Py[i];
		MZ[m] = s.Pz[i];
		MVx[m] = s.Vx[i];
		MVy[m] = s.Vy[i];
		MVz[m] = s.Vz[i];
		MNx[m] = nx;
		MNy[m] = ny;
		MNz[m] = nz;
		MR[m] = r;
		MG[m] = g;
		MB[m] = b;
		MSeed[m] = s.Seed[i];
		MAge[m] = s.Age[i];
		MLife[m] = s.LifeOf( i, layer );
		MDepth[m] = Depth[i];
	}

	/// <summary>Bends the default look by the layer's curves and gradient over each sprite's life, and tints children that inherited a colour.</summary>
	public void Shade( PicassoFxSwarm s, PicassoFxLayer layer, float scale )
	{
		var e = layer.Extras;
		// A path puts each sprite on it; trails take their points after every move
		if ( e.Path is not null && e.Path.Count >= 2 ) Ride( s, layer, scale );
		if ( e.Trail > 0f ) Record( s, layer );
		var colours = e.ColorOverLife;
		var sizes = e.SizeOverLife;
		var alphas = e.AlphaOverLife;
		if ( colours is null && sizes is null && alphas is null )
		{
			for ( int i = 0; i < s.Count; i++ )
			{
				if ( !Tinted[i] ) continue;
				s.OutR[i] *= TintR[i];
				s.OutG[i] *= TintG[i];
				s.OutB[i] *= TintB[i];
			}
			return;
		}

		for ( int i = 0; i < s.Count; i++ )
		{
			var life = s.LifeOf( i, layer );
			if ( colours is not null )
			{
				colours.At( life );
				s.OutR[i] = colours.R;
				s.OutG[i] = colours.G;
				s.OutB[i] = colours.B;
				s.OutAlpha[i] *= colours.A;
			}
			if ( Tinted[i] )
			{
				s.OutR[i] *= TintR[i];
				s.OutG[i] *= TintG[i];
				s.OutB[i] *= TintB[i];
			}
			if ( sizes is not null ) s.OutSize[i] = Math.Clamp( layer.Size * sizes.At( life ) * (0.8f + 0.4f * s.Seed[i]) * scale, 0f, PicassoFxLayer.MaxSize * scale );
			if ( alphas is not null ) s.OutAlpha[i] = Math.Clamp( layer.Colour.a * alphas.At( life ) * (colours is not null ? colours.A : 1f), 0f, 1f );
		}
	}
}
