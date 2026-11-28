/// <summary>
/// The pushes a layer's flowing sprites feel besides <c>Speed</c> and <c>Gravity</c> (<c>layer.Swirl</c>,
/// <c>AttractTo</c>, <c>Turbulence</c>, <c>Wind</c>, <c>Drag</c>), worked out for one sprite at a time in the swarm's
/// space (the world, or the layer's frame for following sprites). Set the shared values once a frame (<see cref="Begin"/>),
/// then <see cref="Step"/> each sprite: its new place and velocity are left in <see cref="PX"/>.. <see cref="VZ"/>.
/// Turbulence is an ABC flow (a smooth swirling field with no sources or sinks), drifting with time and offset by
/// each sprite's seed. Nothing allocates.
/// </summary>
public sealed class PicassoFxForces
{
	// Attraction stops growing nearer than this (inches), so a sprite never flies off at the centre
	const float NearestPull = 2f;

	public float CentreX { get; set; }
	public float CentreY { get; set; }
	public float CentreZ { get; set; }
	public float AxisX { get; set; }
	public float AxisY { get; set; }
	public float AxisZ { get; set; } = 1f;
	/// <summary>Swirl: radians a second round the axis through the centre.</summary>
	public float SwirlRate { get; set; }
	public bool Attracts { get; set; }
	public float AttractX { get; set; }
	public float AttractY { get; set; }
	public float AttractZ { get; set; }
	/// <summary>Inches a second squared towards the point (negative pushes away).</summary>
	public float AttractStrength { get; set; }
	public float Turbulence { get; set; }
	public float TurbulenceScale { get; set; } = 24f;
	public float WindX { get; set; }
	public float WindY { get; set; }
	public float WindZ { get; set; }
	public float Drag { get; set; }
	public float Time { get; set; }

	public float PX { get; private set; }
	public float PY { get; private set; }
	public float PZ { get; private set; }
	public float VX { get; private set; }
	public float VY { get; private set; }
	public float VZ { get; private set; }

	float _cos;
	float _sin;
	float _keep;

	/// <summary>Works out what every sprite shares this frame of <paramref name="dt"/> seconds.</summary>
	public void Begin( float dt )
	{
		var length = MathF.Sqrt( AxisX * AxisX + AxisY * AxisY + AxisZ * AxisZ );
		if ( length < 0.0001f )
		{
			AxisX = 0f;
			AxisY = 0f;
			AxisZ = 1f;
		}
		else
		{
			AxisX /= length;
			AxisY /= length;
			AxisZ /= length;
		}
		var angle = SwirlRate * dt;
		_cos = MathF.Cos( angle );
		_sin = MathF.Sin( angle );
		_keep = Drag > 0f ? MathF.Exp( -Drag * dt ) : 1f;
	}

	/// <summary>One sprite at (<paramref name="px"/>, ...) moving at (<paramref name="vx"/>, ...) over <paramref name="dt"/>: its velocity after the pushes, and its place turned by the swirl (not yet moved by the velocity).</summary>
	public void Step( float px, float py, float pz, float vx, float vy, float vz, float seed, float dt )
	{
		if ( SwirlRate != 0f )
		{
			// Rodrigues: the offset from the centre, and the velocity, both turned round the axis
			var ox = px - CentreX;
			var oy = py - CentreY;
			var oz = pz - CentreZ;
			Turn( ox, oy, oz );
			px = CentreX + _tx;
			py = CentreY + _ty;
			pz = CentreZ + _tz;
			Turn( vx, vy, vz );
			vx = _tx;
			vy = _ty;
			vz = _tz;
		}

		if ( Attracts && AttractStrength != 0f )
		{
			var dx = AttractX - px;
			var dy = AttractY - py;
			var dz = AttractZ - pz;
			var d = MathF.Sqrt( dx * dx + dy * dy + dz * dz );
			if ( d > 0.001f )
			{
				var push = AttractStrength * dt * MathF.Min( 1f, d / NearestPull ) / d;
				vx += dx * push;
				vy += dy * push;
				vz += dz * push;
			}
		}

		if ( Turbulence != 0f )
		{
			var k = 1f / MathF.Max( 1f, TurbulenceScale );
			var phase = seed * 6.2831853f + Time * 0.7f;
			var x = px * k + phase;
			var y = py * k + phase * 0.8f;
			var z = pz * k + phase * 1.3f;
			var push = Turbulence * dt;
			vx += (MathF.Sin( z ) + MathF.Cos( y )) * push;
			vy += (MathF.Sin( x ) + MathF.Cos( z )) * push;
			vz += (MathF.Sin( y ) + MathF.Cos( x )) * push;
		}

		vx += WindX * dt;
		vy += WindY * dt;
		vz += WindZ * dt;
		PX = px;
		PY = py;
		PZ = pz;
		VX = vx * _keep;
		VY = vy * _keep;
		VZ = vz * _keep;
	}

	float _tx;
	float _ty;
	float _tz;

	// v cos + (k x v) sin + k (k . v)(1 - cos)
	void Turn( float x, float y, float z )
	{
		var kx = AxisX;
		var ky = AxisY;
		var kz = AxisZ;
		var dot = (kx * x + ky * y + kz * z) * (1f - _cos);
		_tx = x * _cos + (ky * z - kz * y) * _sin + kx * dot;
		_ty = y * _cos + (kz * x - kx * z) * _sin + ky * dot;
		_tz = z * _cos + (kx * y - ky * x) * _sin + kz * dot;
	}
}
