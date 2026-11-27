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

	PicassoFxRandom _random = new PicassoFxRandom();
	float _carry;
	int _burst;
	float _spin;

	// Bursts asked for at world places (EmitAt), made next frame
	const int MostPlaces = 8;
	Vector3[] _placeAt = new Vector3[MostPlaces];
	int[] _placeCount = new int[MostPlaces];
	int _places;

	/// <summary>Queues <paramref name="count"/> sprites to appear next frame (a script's <c>layer.Emit</c>).</summary>
	public void Emit( int count ) => _burst = Math.Clamp( _burst + count, 0, Most );

	/// <summary>
	/// Queues <paramref name="count"/> sprites to appear next frame at <paramref name="at"/> in the world (a script's
	/// <c>layer.EmitAt</c>: sparks where a shot hit); a following layer makes them at its place.
	/// </summary>
	public void EmitAt( Vector3 at, int count )
	{
		count = Math.Clamp( count, 0, Most );
		if ( count == 0 || at.x != at.x || at.y != at.y || at.z != at.z ) return;
		EmitsAtPlaces = true;
		if ( _places == MostPlaces ) _places--;
		_placeAt[_places] = at;
		_placeCount[_places] = count;
		_places++;
	}

	/// <summary>Removes every sprite.</summary>
	public void Clear()
	{
		Count = 0;
		_carry = 0f;
		_burst = 0;
		_places = 0;
	}

	/// <summary>
	/// Moves the sprites on by <paramref name="dt"/> seconds for <paramref name="layer"/> at <paramref name="place"/>
	/// facing <paramref name="facing"/>, makes new ones, and works out their default look. <paramref name="scale"/> is the
	/// body's size against the citizen's; <paramref name="geometry"/> is the layer's formation, worked out (or null).
	/// <paramref name="flowing"/> false (a hidden effect) makes no sprites over time; bursts still come.
	/// </summary>
	public void Step( PicassoFxLayer layer, float dt, Vector3 place, Rotation facing, float scale, PicassoFxShapeGeometry geometry, bool flowing )
	{
		_spin += layer.Spin * dt;
		var hasShape = layer.ComesFrom == PicassoFxLibrary.ComesFromShape && geometry is not null && geometry.Use( layer.Formation );
		if ( layer.Keep > 0 ) Keep( layer, dt, scale, geometry, hasShape );
		else Flow( layer, dt, place, facing, scale, geometry, hasShape, flowing );
		Look( layer, scale );
	}

	// Kept sprites: always Keep of them, spread evenly, each living its lifetime over and over
	void Keep( PicassoFxLayer layer, float dt, float scale, PicassoFxShapeGeometry geometry, bool hasShape )
	{
		Local = true;
		Count = layer.Keep;
		var spread = layer.Spread * scale;
		var turn = _spin * MathF.PI / 180f;
		for ( int i = 0; i < Count; i++ )
		{
			var share = (float)i / Count;
			Seed[i] = (i * 0.618034f) % 1f;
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
			else if ( layer.ComesFrom == PicassoFxLibrary.ComesFromPoint )
			{
				x = 0f;
				y = 0f;
			}
			else
			{
				x = MathF.Cos( share * MathF.PI * 2f );
				y = MathF.Sin( share * MathF.PI * 2f );
			}

			// The facing's frame: x right, y up, z out; turned by the spin in its plane
			var cos = MathF.Cos( turn );
			var sin = MathF.Sin( turn );
			Px[i] = (x * cos - y * sin) * spread;
			Py[i] = (x * sin + y * cos) * spread;
			Pz[i] = z * spread;
		}
	}

	void Flow( PicassoFxLayer layer, float dt, Vector3 place, Rotation facing, float scale, PicassoFxShapeGeometry geometry, bool hasShape, bool flowing )
	{
		if ( Local != layer.Follow )
		{
			Count = 0;
			Local = layer.Follow;
		}

		// Age, and drop the dead (the last one takes a dead one's place)
		for ( int i = 0; i < Count; i++ )
		{
			Age[i] += dt;
			if ( Age[i] < layer.Lifetime ) continue;
			Count--;
			Move( Count, i );
			i--;
		}

		if ( !layer.Off && flowing ) _carry += layer.Amount * dt;
		var wanted = (int)_carry + _burst;
		_carry -= (int)_carry;
		_burst = 0;
		for ( int n = 0; n < wanted && Count < Most; n++ ) Spawn( layer, place, facing, scale, geometry, hasShape );
		for ( int k = 0; k < _places; k++ )
		{
			var at = Local ? place : _placeAt[k];
			for ( int n = 0; n < _placeCount[k] && Count < Most; n++ ) Spawn( layer, at, facing, scale, geometry, hasShape );
		}
		_places = 0;

		// Move: gravity pulls down the world (or the place's own down, when following)
		var fall = layer.Gravity * scale * dt;
		for ( int i = 0; i < Count; i++ )
		{
			if ( Local ) Vy[i] -= fall;
			else Vz[i] -= fall;
			Px[i] += Vx[i] * dt;
			Py[i] += Vy[i] * dt;
			Pz[i] += Vz[i] * dt;
		}
	}

	void Spawn( PicassoFxLayer layer, Vector3 place, Rotation facing, float scale, PicassoFxShapeGeometry geometry, bool hasShape )
	{
		var i = Count++;
		Age[i] = 0f;
		Seed[i] = _random.Next();
		var spread = layer.Spread * scale;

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
			var reach = layer.ComesFrom == PicassoFxLibrary.ComesFromSphere ? spread * MathF.Pow( _random.Next(), 0.333f ) : 0f;
			x = dx * reach;
			y = dy * reach;
			z = dz * reach;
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
	}

	// The default look, before the particle function
	void Look( PicassoFxLayer layer, float scale )
	{
		var start = layer.Colour;
		var end = layer.HasColourEnd ? layer.ColourEnd : start;
		var sizeEnd = layer.SizeEnd > 0f ? layer.SizeEnd : layer.Size;
		for ( int i = 0; i < Count; i++ )
		{
			var life = LifeOf( i, layer );
			OutR[i] = start.r + (end.r - start.r) * life;
			OutG[i] = start.g + (end.g - start.g) * life;
			OutB[i] = start.b + (end.b - start.b) * life;
			OutAlpha[i] = (start.a + (end.a - start.a) * life) * Fade( life, layer.Keep > 0 );
			OutSize[i] = (layer.Size + (sizeEnd - layer.Size) * life) * (0.8f + 0.4f * Seed[i]) * scale;
			OutRoll[i] = Seed[i] * 360f;
			OutX[i] = 0f;
			OutY[i] = 0f;
			OutZ[i] = 0f;
		}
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
