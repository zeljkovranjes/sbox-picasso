/// <summary>
/// Draws a sprite layer's swarm (<see cref="PicassoFxSwarm"/>): a particle effect whose particles are made once (one per
/// sprite the swarm can hold) and never simulated by the engine (no emitter, no velocity, a lifetime longer than any
/// session); each frame they are placed and coloured from the swarm, and those not in use are hidden. Nothing is
/// allocated per frame.
/// </summary>
public sealed class PicassoFxSpriteDrawer
{
	// Long enough that the engine never ages a particle out: the swarm decides each sprite's life
	const float NeverDies = 1000000f;

	// What each Picture is drawn with, by Picture value
	static string PicturePath( int picture ) => picture == 1 ? "textures/particles/flame/ember.vtex" : picture == 2 ? "textures/beams/soft.png" : "textures/particles/base_sprite.vtex";

	ParticleEffect _particles;
	ParticleSpriteRenderer _renderer;
	List<Particle> _pool = new List<Particle>();
	int _picture = -1;
	int _additive = -1;

	public PicassoFxSpriteDrawer( GameObject root )
	{
		_particles = root.Components.Create<ParticleEffect>();
		_particles.MaxParticles = PicassoFxSwarm.Most;
		_particles.Lifetime = NeverDies;
		_particles.ApplyColor = false;
		_particles.ApplyAlpha = false;
		_particles.ApplyShape = false;
		_particles.ApplyRotation = false;
		_particles.StartVelocity = 0f;
		_renderer = root.Components.Create<ParticleSpriteRenderer>();
		_renderer.Lighting = false;
		_renderer.Shadows = false;
		_renderer.Opaque = false;
	}

	/// <summary>Places the sprites of <paramref name="layer"/>, the first <paramref name="most"/> at most (a budget thins them; a hidden effect's kept sprites draw none): local ones from <paramref name="place"/> in <paramref name="facing"/>'s frame.</summary>
	public void Draw( PicassoFxLayer layer, Vector3 place, Rotation facing, int most )
	{
		if ( _picture != layer.Picture )
		{
			_picture = layer.Picture;
			_renderer.Sprite = Sprite.FromTexture( Texture.Load( PicturePath( _picture ) ) );
		}

		var additive = layer.Solid ? 0 : 1;
		if ( _additive != additive )
		{
			_additive = additive;
			_renderer.Additive = additive == 1;
		}

		if ( _pool.Count == 0 )
		{
			for ( int i = 0; i < PicassoFxSwarm.Most; i++ ) _pool.Add( _particles.Emit( place, 0f ) );
		}

		var s = layer.Swarm;
		var count = Math.Min( s.Count, most );
		for ( int i = 0; i < _pool.Count; i++ )
		{
			var p = _pool[i];
			if ( i >= count )
			{
				p.Alpha = 0f;
				p.Size = Vector3.Zero;
				continue;
			}

			var at = s.Local ? place + facing * new Vector3( s.Pz[i], -s.Px[i], s.Py[i] ) : new Vector3( s.Px[i], s.Py[i], s.Pz[i] );
			p.Position = at + facing * new Vector3( s.OutZ[i], -s.OutX[i], s.OutY[i] );
			p.Velocity = Vector3.Zero;
			var size = s.OutSize[i];
			p.Size = new Vector3( size, size, size );
			p.Color = new Color( s.OutR[i], s.OutG[i], s.OutB[i], 1f );
			p.Alpha = s.OutAlpha[i];
			p.Angles = new Angles( 0f, 0f, s.OutRoll[i] );
		}
	}
}
