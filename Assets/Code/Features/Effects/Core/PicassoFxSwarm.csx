/// <summary>
/// The sprites of one sprite layer, simulated here in fixed arrays (no allocation per frame): made where the layer's
/// <c>ComesFrom</c> says around its place, moving out at its speed, falling with its gravity, living their lifetime;
/// or, with <c>Keep</c>, that many kept out all the time, evenly round its ring or formation. Each frame every sprite
/// gets its default look (colour fading to the end colour, size to the end size, alpha fading in and out) in the
/// <c>Out*</c> arrays, which the layer's particle function may then change, and which the renderer draws.
/// </summary>
public sealed class PicassoFxSwarm
{
	public const int Most = 64;

	// Sprites fade in over the first part of their life and out over the last
	const float FadeIn = 0.15f;
	const float FadeOutFrom = 0.6f;

	public int Count { get; private set; }

	// Where each is: in the world, or (following, or kept) from the layer's place in its facing's frame
	public float[] Px { get; set; } = new float[Most];
	public float[] Py { get; set; } = new float[Most];
	public float[] Pz { get; set; } = new float[Most];
	public float[] Vx { get; set; } = new float[Most];
	public float[] Vy { get; set; } = new float[Most];
	public float[] Vz { get; set; } = new float[Most];
	public float[] Age { get; set; } = new float[Most];
	public float[] Seed { get; set; } = new float[Most];

	// What each looks like this frame, for the particle function and the renderer
	public float[] OutSize { get; set; } = new float[Most];
	public float[] OutAlpha { get; set; } = new float[Most];
	public float[] OutRoll { get; set; } = new float[Most];
	public float[] OutR { get; set; } = new float[Most];
	public float[] OutG { get; set; } = new float[Most];
	public float[] OutB { get; set; } = new float[Most];
	public float[] OutX { get; set; } = new float[Most];
	public float[] OutY { get; set; } = new float[Most];
	public float[] OutZ { get; set; } = new float[Most];

	/// <summary>Whether positions are from the place (following or kept) rather than in the world.</summary>
	public bool Local { get; private set; }

	/// <summary>Whether the script has ever put sprites at places in the world (<see cref="EmitAt"/>: sparks where a shot hit), so they belong to the world, not the joint.</summary>
	public bool EmitsAtPlaces { get; private set; }

	/// <summary>Per-sprite state of the effect-code additions (collision, forces, curves, sub-emitters).</summary>
	public PicassoFxSwarmExtras Extras { get; private set; } = new PicassoFxSwarmExtras();

	PicassoFxRandom _random = new PicassoFxRandom();
	float _carry;
	int _burst;
	float _spin;

	/// <summary>Where a line runs to (<c>ComesFrom.Line</c> with a <c>ToJoint</c>, a beam's far end) and the last shot (<c>ComesFrom.Shot</c>), in the world; set by the run before each <see cref="Step"/>.</summary>
	public Vector3 LineEnd { get; set; }
	public bool HasLineEnd { get; set; }
	public Vector3 ShotFrom { get; set; }
	public Vector3 ShotTo { get; set; }
	public bool HasShot { get; set; }

	/// <summary>The order each sprite came in (colour modes go by it).</summary>
	public int[] Serial { get; set; } = new int[Most];
	int _serial;

	// This frame's line end and shot in the place's frame (x right, y up, z out)
	Vector3 _line;
	Vector3 _shotFrom;
	Vector3 _shotTo;
	// Half the citizen's height (inches): how tall ComesFrom.AroundBody reaches up and down
	const float HalfBody = 36f;

	// Bursts asked for at world places (EmitAt), made next frame
	const int MostPlaces = 8;
	Vector3[] _placeAt = new Vector3[MostPlaces];
	int[] _placeCount = new int[MostPlaces];
	int _places;

	/// <summary>Queues <paramref name="count"/> sprites to appear next frame (a script's <c>layer.Emit</c>).</summary>
	public void Emit( int count ) => _burst = Math.Clamp( _burst + Extras.Allow( count ), 0, Most );

	/// <summary>
	/// Queues <paramref name="count"/> sprites to appear next frame at <paramref name="at"/> in the world (a script's
	/// <c>layer.EmitAt</c>: sparks where a shot hit); a following layer makes them at its place.
	/// </summary>
	public void EmitAt( Vector3 at, int count )
	{
		count = Math.Clamp( count, 0, Most );
		if ( count == 0 || !PicassoFxCaps.Finite( at ) ) return;
		count = Extras.Allow( count );
		if ( count == 0 ) return;
		EmitsAtPlaces = true;
		if ( _places == MostPlaces ) _places--;
		_placeAt[_places] = at;
		_placeCount[_places] = count;
		Extras.QueuedPlace( _places );
		_places++;
	}

	/// <summary>Removes every sprite.</summary>
	public void Clear()
	{
		Count = 0;
		_carry = 0f;
		_burst = 0;
		_places = 0;
		Extras.Clear();
	}

	/// <summary>
	/// Moves the sprites on by <paramref name="dt"/> seconds for <paramref name="layer"/> at <paramref name="place"/>
	/// facing <paramref name="facing"/>, makes new ones, and works out their default look. <paramref name="scale"/> is the
	/// body's size against the citizen's; <paramref name="geometry"/> is the layer's formation, worked out (or null).
	/// <paramref name="flowing"/> false (a hidden effect) makes no sprites over time; bursts still come.
	/// <paramref name="bolted"/> (the layer locked to its joint) keeps flowing sprites in the place's frame, as Follow does.
	/// </summary>
	public void Step( PicassoFxLayer layer, float dt, Vector3 place, Rotation facing, float scale, PicassoFxShapeGeometry geometry, bool flowing, bool bolted )
	{
		_spin += layer.Spin * dt;
		var hasShape = layer.ComesFrom == PicassoFxLibrary.ComesFromShape && geometry is not null && geometry.Use( layer.Formation );
		var from = layer.ComesFrom;
		if ( from == PicassoFxLibrary.ComesFromLine || from == PicassoFxLibrary.ComesFromShot )
		{
			// A line's end and a shot within reach of the place (a beam no longer than its cap)
			var inverse = facing.Inverse;
			_line = HasLineEnd ? Reach( Frame( inverse * (LineEnd - place) ) ) : Vector3.Zero;
			_shotFrom = HasShot ? Reach( Frame( inverse * (ShotFrom - place) ) ) : Vector3.Zero;
			_shotTo = HasShot ? Reach( Frame( inverse * (ShotTo - place) ) ) : Vector3.Zero;
		}
		Extras.At( place, facing, layer.Keep > 0 || layer.Follow || bolted, dt );
		if ( layer.Keep > 0 ) Keep( layer, dt, scale, geometry, hasShape );
		else Flow( layer, dt, place, facing, scale, geometry, hasShape, flowing, layer.Follow || bolted );
		Look( layer, scale );
	}

	// A world direction turned into the facing's frame (x right, y up, z out)
	static Vector3 Frame( Vector3 v ) => new Vector3( -v.y, v.z, v.x );

	// A point in the frame no farther than a beam may reach
	static Vector3 Reach( Vector3 v )
	{
		var length = v.Length;
		if ( !(length <= PicassoFxCaps.BeamMostLength) ) return length > 0f && float.IsFinite( length ) ? v * (PicassoFxCaps.BeamMostLength / length) : Vector3.Zero;
		return v;
	}

	// Kept sprites: always Keep of them, spread evenly, each living its lifetime over and over
	void Keep( PicassoFxLayer layer, float dt, float scale, PicassoFxShapeGeometry geometry, bool hasShape )
	{
		Local = true;
		Count = layer.Keep;
		var spread = layer.Spread * scale;
		var turn = _spin * MathF.PI / 180f;
		var cos = MathF.Cos( turn );
		var sin = MathF.Sin( turn );
		int from = layer.ComesFrom;
		for ( int i = 0; i < Count; i++ )
		{
			var share = (float)i / Count;
			// Along a line or a shot the ends are kept too
			var along = Count > 1 ? (float)i / (Count - 1) : 0f;
			Seed[i] = (i * 0.618034f) % 1f;
			Serial[i] = i;
			Age[i] = (Age[i] + dt) % layer.Lifetime;
			float x;
			float y;
			float z = 0f;
			if ( hasShape )
			{
				if ( layer.Fill ) geometry.Inside( share, Seed[i] );
				else geometry.Along( share );
				x = geometry.X;
				y = geometry.Y;
				z = geometry.Z;
			}
			else if ( from == PicassoFxLibrary.ComesFromPoint )
			{
				x = 0f;
				y = 0f;
			}
			else if ( from == PicassoFxLibrary.ComesFromLine || from == PicassoFxLibrary.ComesFromShot )
			{
				// In inches already, not turned by the spin
				var at = from == PicassoFxLibrary.ComesFromShot ? _shotFrom + (_shotTo - _shotFrom) * along
					: HasLineEnd ? _line * along : new Vector3( (along * 2f - 1f) * spread, 0f, 0f );
				Px[i] = at.x;
				Py[i] = at.y;
				Pz[i] = at.z;
				continue;
			}
			else if ( from == PicassoFxLibrary.ComesFromAroundBody || from == PicassoFxLibrary.ComesFromBox )
			{
				// Spread evenly over a ball (golden angle), turned round its up by the spin; a box pushes them out to its faces
				var up = 1f - 2f * (i + 0.5f) / Count;
				var round = MathF.Sqrt( MathF.Max( 0f, 1f - up * up ) );
				var a = i * 2.3999632f + turn;
				var bx = round * MathF.Cos( a );
				var bz = round * MathF.Sin( a );
				if ( from == PicassoFxLibrary.ComesFromBox )
				{
					var most = MathF.Max( MathF.Abs( bx ), MathF.Max( MathF.Abs( up ), MathF.Abs( bz ) ) );
					if ( most > 0.001f )
					{
						bx /= most;
						up /= most;
						bz /= most;
					}
					Px[i] = bx * spread;
					Py[i] = up * spread;
				}
				else
				{
					Px[i] = bx * spread;
					Py[i] = up * HalfBody * scale;
				}
				Pz[i] = bz * spread;
				continue;
			}
			else if ( from == PicassoFxLibrary.ComesFromCone )
			{
				// Round the cone's open end, Spread out along it
				var opening = layer.Angle * MathF.PI / 180f;
				x = MathF.Cos( share * MathF.PI * 2f ) * MathF.Sin( opening );
				y = MathF.Sin( share * MathF.PI * 2f ) * MathF.Sin( opening );
				z = MathF.Cos( opening );
			}
			else
			{
				x = MathF.Cos( share * MathF.PI * 2f );
				y = MathF.Sin( share * MathF.PI * 2f );
			}

			// The facing's frame: x right, y up, z out; turned by the spin in its plane
			Px[i] = (x * cos - y * sin) * spread;
			Py[i] = (x * sin + y * cos) * spread;
			Pz[i] = z * spread;
		}
	}

	void Flow( PicassoFxLayer layer, float dt, Vector3 place, Rotation facing, float scale, PicassoFxShapeGeometry geometry, bool hasShape, bool flowing, bool local )
	{
		if ( Local != local )
		{
			Count = 0;
			Local = local;
		}

		// Age, and drop the dead (the last one takes a dead one's place)
		Extras.Begin();
		for ( int i = 0; i < Count; i++ )
		{
			Age[i] += dt;
			if ( Age[i] < layer.Lifetime ) continue;
			Extras.Died( this, layer, i );
			Count--;
			Move( Count, i );
			i--;
		}

		if ( !layer.Off && flowing ) _carry += layer.Amount * layer.Shown * dt;
		var wanted = (int)_carry + _burst;
		_carry -= (int)_carry;
		_burst = 0;
		for ( int n = 0; n < wanted && Count < Most; n++ ) Spawn( layer, place, facing, scale, geometry, hasShape );
		for ( int k = 0; k < _places; k++ )
		{
			var at = Local ? place : _placeAt[k];
			Extras.MakingPlace( k );
			for ( int n = 0; n < _placeCount[k] && Count < Most; n++ ) Spawn( layer, at, facing, scale, geometry, hasShape );
		}
		Extras.MadePlaces();
		_places = 0;
		Extras.MakeChildren( this, layer, place, facing, scale, geometry, hasShape );

		// Move: gravity pulls down the world (or the place's own down, when following)
		var fall = layer.Gravity * scale * dt;
		if ( layer.Extras.Moves )
		{
			Extras.Move( this, layer, dt, fall, place, facing, Local );
			return;
		}
		for ( int i = 0; i < Count; i++ )
		{
			if ( Local ) Vy[i] -= fall;
			else Vz[i] -= fall;
			Px[i] += Vx[i] * dt;
			Py[i] += Vy[i] * dt;
			Pz[i] += Vz[i] * dt;
		}
	}

	/// <summary>Makes one sprite of <paramref name="layer"/> from <paramref name="place"/> (it is the last, at <c>Count - 1</c>).</summary>
	public void Spawn( PicassoFxLayer layer, Vector3 place, Rotation facing, float scale, PicassoFxShapeGeometry geometry, bool hasShape )
	{
		var i = Count++;
		Age[i] = 0f;
		Seed[i] = _random.Next();
		Serial[i] = _serial++;
		var spread = layer.Spread * scale;
		int from = layer.ComesFrom;

		// Where in the facing's frame (x right, y up, z out), and which way out
		float x;
		float y;
		float z;
		float dx;
		float dy;
		float dz;
		if ( layer.ComesFrom == PicassoFxLibrary.ComesFromRing )
		{
			var a = _random.Next() * MathF.PI * 2f;
			dx = MathF.Cos( a );
			dy = MathF.Sin( a );
			dz = 0f;
			x = dx * spread;
			y = dy * spread;
			z = 0f;
		}
		else if ( hasShape )
		{
			if ( layer.Fill ) geometry.Inside( _random.Next(), _random.Next() );
			else geometry.Along( _random.Next() );
			x = geometry.X * spread;
			y = geometry.Y * spread;
			z = geometry.Z * spread;
			var length = MathF.Sqrt( geometry.X * geometry.X + geometry.Y * geometry.Y );
			dx = length > 0.001f ? geometry.X / length : 0f;
			dy = length > 0.001f ? geometry.Y / length : 1f;
			dz = 0f;
		}
		else
		{
			// A random way out: a point sends sprites every way, a sphere from inside its ball
			dz = _random.Next() * 2f - 1f;
			var a = _random.Next() * MathF.PI * 2f;
			var r = MathF.Sqrt( MathF.Max( 0f, 1f - dz * dz ) );
			dx = r * MathF.Cos( a );
			dy = r * MathF.Sin( a );
			var reach = from == PicassoFxLibrary.ComesFromSphere ? spread * MathF.Pow( _random.Next(), 0.333f ) : 0f;
			x = dx * reach;
			y = dy * reach;
			z = dz * reach;
			if ( from == PicassoFxLibrary.ComesFromAroundBody )
			{
				// On an upright ball as tall as the body, round the place
				x = dx * spread;
				y = dy * HalfBody * scale;
				z = dz * spread;
			}
			else if ( from == PicassoFxLibrary.ComesFromBox )
			{
				x = (_random.Next() * 2f - 1f) * spread;
				y = (_random.Next() * 2f - 1f) * spread;
				z = (_random.Next() * 2f - 1f) * spread;
			}
			else if ( from == PicassoFxLibrary.ComesFromCone )
			{
				// Out the way it faces, within Angle of its middle, from anywhere up to Spread along it
				var opening = layer.Angle * MathF.PI / 180f;
				var cosOut = 1f - _random.Next() * (1f - MathF.Cos( opening ));
				var sinOut = MathF.Sqrt( MathF.Max( 0f, 1f - cosOut * cosOut ) );
				var round = _random.Next() * MathF.PI * 2f;
				dx = sinOut * MathF.Cos( round );
				dy = sinOut * MathF.Sin( round );
				dz = cosOut;
				var along = spread * _random.Next();
				x = dx * along;
				y = dy * along;
				z = dz * along;
			}
			else if ( from == PicassoFxLibrary.ComesFromLine || from == PicassoFxLibrary.ComesFromShot )
			{
				var share = _random.Next();
				var point = from == PicassoFxLibrary.ComesFromShot ? _shotFrom + (_shotTo - _shotFrom) * share
					: HasLineEnd ? _line * share : new Vector3( (share * 2f - 1f) * spread, 0f, 0f );
				x = point.x;
				y = point.y;
				z = point.z;
			}
		}

		var speed = layer.Speed * scale;
		if ( Local )
		{
			Px[i] = x;
			Py[i] = y;
			Pz[i] = z;
			Vx[i] = dx * speed;
			Vy[i] = dy * speed;
			Vz[i] = dz * speed;
			Extras.Spawned( this, layer, i );
			return;
		}

		// Into the world: the facing's frame is x right, y up, z out (its forward)
		var at = place + facing * new Vector3( z, -x, y );
		var way = facing * new Vector3( dz, -dx, dy ) * speed;
		Px[i] = at.x;
		Py[i] = at.y;
		Pz[i] = at.z;
		Vx[i] = way.x;
		Vy[i] = way.y;
		Vz[i] = way.z;
		Extras.Spawned( this, layer, i );
	}

	void Move( int from, int to )
	{
		Px[to] = Px[from];
		Py[to] = Py[from];
		Pz[to] = Pz[from];
		Vx[to] = Vx[from];
		Vy[to] = Vy[from];
		Vz[to] = Vz[from];
		Age[to] = Age[from];
		Seed[to] = Seed[from];
		Serial[to] = Serial[from];
		Extras.Copy( from, to );
	}

	// The default look, before the particle function
	void Look( PicassoFxLayer layer, float scale )
	{
		var start = layer.Colour;
		var end = layer.HasColourEnd ? layer.ColourEnd : start;
		var sizeEnd = layer.SizeEnd > 0f ? layer.SizeEnd : layer.Size;
		var kept = layer.Keep > 0;
		var beam = layer.Kind == PicassoFxLayer.KindBeam;
		// Built-in animation: the rhythm's brightness and size, a kept formation's moment, each sprite's colour
		var bright = layer.LookBright * (kept ? layer.Shown : 1f);
		var grow = layer.LookSize;
		var colourful = PicassoFxLook.Colours( layer );
		if ( colourful ) PicassoFxLook.Prepare( layer );
		var t = layer.LookTime;
		// A slash (or any sweeping sprite) starts upright so it lies along its swing; others take a random turn
		var still = layer.Sweep != 0f || layer.Picture == PicassoFxLibrary.PictureSlash;
		for ( int i = 0; i < Count; i++ )
		{
			var life = LifeOf( i, layer );
			OutR[i] = start.r + (end.r - start.r) * (beam ? (Count > 1 ? (float)i / (Count - 1) : 0f) : life);
			OutG[i] = start.g + (end.g - start.g) * (beam ? (Count > 1 ? (float)i / (Count - 1) : 0f) : life);
			OutB[i] = start.b + (end.b - start.b) * (beam ? (Count > 1 ? (float)i / (Count - 1) : 0f) : life);
			if ( colourful )
			{
				var c = PicassoFxLook.Tint( layer, t, kept ? i : Serial[i], kept ? Count : 0, Seed[i], new Color( OutR[i], OutG[i], OutB[i], 1f ) );
				OutR[i] = c.r;
				OutG[i] = c.g;
				OutB[i] = c.b;
			}
			OutAlpha[i] = (start.a + (end.a - start.a) * life) * Fade( life, kept ) * bright;
			// A beam's width runs from Size at its start to SizeEnd at its end
			OutSize[i] = beam ? (layer.Size + (sizeEnd - layer.Size) * (Count > 1 ? (float)i / (Count - 1) : 0f)) * scale * grow
				: (layer.Size + (sizeEnd - layer.Size) * life) * (0.8f + 0.4f * Seed[i]) * scale * grow;
			OutRoll[i] = (still ? 0f : Seed[i] * 360f) + layer.Sweep * life;
			OutX[i] = 0f;
			OutY[i] = 0f;
			OutZ[i] = 0f;
		}
		Extras.Shade( this, layer, scale );
	}

	/// <summary>How far through its life sprite <paramref name="i"/> is, 0 to 1.</summary>
	public float LifeOf( int i, PicassoFxLayer layer ) => Math.Clamp( Age[i] / layer.Lifetime, 0f, 1f );

	static float Fade( float life, bool kept )
	{
		if ( kept ) return 1f;
		if ( life < FadeIn ) return life / FadeIn;
		if ( life > FadeOutFrom ) return (1f - life) / (1f - FadeOutFrom);
		return 1f;
	}
}
