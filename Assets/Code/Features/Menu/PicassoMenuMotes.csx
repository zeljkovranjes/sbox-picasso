/// <summary>
/// A few dust motes drifting slowly round your character (<see cref="PicassoMenuMoteSettings"/>): a particle effect
/// whose particles are made once and never simulated by the engine; each frame they drift, wrap round the space they
/// live in, and glow with the key light's colour, brightest where they cross its beam. In the light theme they are faint
/// grey dust instead. At most <see cref="Most"/>; nothing is allocated per frame.
/// </summary>
public sealed class PicassoMenuMotes
{
	/// <summary>The most motes there can be.</summary>
	public const int Most = 64;
	const float NeverDies = 1000000f;

	ParticleEffect _particles;
	ParticleSpriteRenderer _renderer;
	List<Particle> _pool = new List<Particle>();
	// Each mote's place in the drift space (x, y round your character, z over the floor, at a 72" scale), its own
	// slow wander (speed and phase) and size
	float[] _x;
	float[] _y;
	float[] _z;
	float[] _rise;
	float[] _phase;
	float[] _size;
	bool _additive = true;

	/// <summary>Makes the motes under <paramref name="root"/>.</summary>
	public void Create( GameObject root, PicassoMenuMoteSettings settings )
	{
		var holder = new GameObject( root, true, "Picasso Studio Dust" );
		_particles = holder.Components.Create<ParticleEffect>();
		_particles.MaxParticles = Most;
		_particles.Lifetime = NeverDies;
		_particles.ApplyColor = false;
		_particles.ApplyAlpha = false;
		_particles.ApplyShape = false;
		_particles.ApplyRotation = false;
		_particles.StartVelocity = 0f;
		_renderer = holder.Components.Create<ParticleSpriteRenderer>();
		_renderer.Lighting = false;
		_renderer.Shadows = false;
		_renderer.Opaque = false;
		_renderer.Additive = true;
		_renderer.Sprite = Sprite.FromTexture( Texture.Load( "textures/particles/base_sprite.vtex" ) );

		_x = new float[Most];
		_y = new float[Most];
		_z = new float[Most];
		_rise = new float[Most];
		_phase = new float[Most];
		_size = new float[Most];
		var random = new System.Random( 1907 );
		for ( int i = 0; i < Most; i++ )
		{
			var angle = (float)random.NextDouble() * 2f * MathF.PI;
			var r = MathF.Sqrt( (float)random.NextDouble() );
			_x[i] = MathF.Cos( angle ) * r;
			_y[i] = MathF.Sin( angle ) * r;
			_z[i] = (float)random.NextDouble();
			_rise[i] = 0.4f + (float)random.NextDouble() * 0.6f;
			_phase[i] = (float)random.NextDouble() * 2f * MathF.PI;
			_size[i] = 0.6f + (float)random.NextDouble() * 0.8f;
		}
	}

	/// <summary>Drifts and lights the motes round <paramref name="feet"/> for a character <paramref name="scale"/> times 72" tall.</summary>
	public void Follow( Vector3 feet, float scale, Vector3 keyAt, Vector3 aim, PicassoMenuMoteSettings settings, PicassoMoodSystem mood, bool dark )
	{
		if ( !_particles.IsValid() ) return;
		if ( _pool.Count == 0 )
		{
			for ( int i = 0; i < Most; i++ ) _pool.Add( _particles.Emit( feet, 0f ) );
		}
		if ( _additive != dark )
		{
			_additive = dark;
			_renderer.Additive = dark;
		}

		var count = Math.Clamp( (int)settings.Count, 0, Most );
		var now = RealTime.Now;
		var step = Time.Delta * settings.Speed / MathF.Max( settings.Reach, 1f );
		var height = settings.Height * scale;
		var reach = settings.Reach * scale;
		var beam = (aim - keyAt).Normal;
		var beamWidth = settings.BeamWidth * scale;
		var light = mood.Light;
		var dust = new Color( 0.35f, 0.33f, 0.31f, 1f );

		for ( int i = 0; i < _pool.Count; i++ )
		{
			var p = _pool[i];
			if ( i >= count )
			{
				p.Alpha = 0f;
				p.Size = Vector3.Zero;
				continue;
			}

			// A slow rise with a lazy sideways wander; leaving the top, a mote comes back at the bottom
			_z[i] = PicassoMenuEase.Wrap( _z[i] + step * _rise[i] * 0.5f, 0f, 1f );
			_x[i] += MathF.Sin( now * 0.21f + _phase[i] ) * step * 0.6f;
			_y[i] += MathF.Cos( now * 0.17f + _phase[i] * 1.3f ) * step * 0.6f;
			// Kept inside the space: one that strays past its edge comes back across the middle
			if ( _x[i] * _x[i] + _y[i] * _y[i] > 1f )
			{
				_x[i] = -_x[i] * 0.9f;
				_y[i] = -_y[i] * 0.9f;
			}

			var at = feet + new Vector3( _x[i] * reach, _y[i] * reach, _z[i] * height );
			// How near the key's beam: the distance from its axis
			var along = Vector3.Dot( at - keyAt, beam );
			var across = (keyAt + beam * along - at).Length;
			var inBeam = along > 0f ? MathF.Exp( -(across * across) / (beamWidth * beamWidth) ) : 0f;
			// Fading in at the bottom and out at the top, so a wrap never pops
			var edge = MathF.Min( MathF.Min( _z[i] * 6f, (1f - _z[i]) * 6f ), 1f );
			var twinkle = 0.75f + 0.25f * MathF.Sin( now * 0.9f + _phase[i] * 3f );

			p.Position = at;
			p.Velocity = Vector3.Zero;
			var size = settings.Size * scale * _size[i];
			p.Size = new Vector3( size, size, size );
			if ( dark )
			{
				var glow = (settings.Glow + settings.BeamGlow * inBeam) * twinkle;
				p.Color = new Color( light.r * glow, light.g * glow, light.b * glow, 1f );
				p.Alpha = edge;
			}
			else
			{
				p.Color = dust;
				p.Alpha = edge * settings.LightAlpha * (0.4f + 0.6f * inBeam) * twinkle;
			}
		}
	}
}
