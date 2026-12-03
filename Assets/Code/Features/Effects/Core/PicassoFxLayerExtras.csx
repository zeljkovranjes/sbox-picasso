/// <summary>
/// A layer's settings from the effect-code additions, held to their ranges: collision (<c>Collide</c>, <c>Bounce</c>,
/// <c>Friction</c>, <c>StickOnHit</c>, <c>DieOnHit</c>, <c>DecalOnHit</c>), looks over a sprite's life
/// (<c>ColorOverLife</c>, <c>SizeOverLife</c>, <c>AlphaOverLife</c>, <c>SpeedOverLife</c>), forces (<c>Swirl</c>,
/// <c>AttractTo</c>, <c>Turbulence</c>, <c>Wind</c>, <c>Drag</c>), mesh particles (<c>Model</c>, <c>Tumble</c>) and
/// sub-emitters (<c>OnDie</c>, <c>OnHit</c>, <c>OnSpawn</c>, <c>SubEmit</c>, <c>InheritVelocity</c>,
/// <c>InheritColor</c>). Every one is off until a script sets it, so older effects run exactly as before.
/// </summary>
public sealed class PicassoFxLayerExtras
{
	public const float MaxSwirl = 1440f;
	public const float MaxAttract = 4000f;
	public const float MaxTurbulence = 2000f;
	public const float MaxWind = 2000f;
	public const float MaxDrag = 20f;
	public const float MaxTumble = 1440f;

	/// <summary>A sub-emit's moment (<c>On.Die</c>, <c>On.Hit</c>, <c>On.Spawn</c>).</summary>
	public const int OnDieMoment = 0;
	public const int OnHitMoment = 1;
	public const int OnSpawnMoment = 2;

	/// <summary>AttractTo's target: none, a world point, or a joint (<see cref="AttractJoint"/>).</summary>
	public const int AttractNone = 0;
	public const int AttractPoint = 1;
	public const int AttractJointTarget = 2;

	// Collision
	public bool Collide { get; set; }
	public float Bounce { get; set; } = 0.3f;
	public float Friction { get; set; } = 0.2f;
	public bool StickOnHit { get; set; }
	public bool DieOnHit { get; set; }
	/// <summary>The decal a hit leaves (<see cref="PicassoFxDecalKinds"/>), -1 for none; its size (inches) and seconds.</summary>
	public int DecalOnHit { get; set; } = -1;
	public float DecalSize { get; set; } = 6f;
	public float DecalSeconds { get; set; } = PicassoFxCaps.DecalSeconds;
	/// <summary>The bundled sound it plays when it starts showing (<see cref="PicassoFxSounds"/>), -1 for none.</summary>
	public int SoundId { get; set; } = -1;
	/// <summary>Whether it showed last frame (for <see cref="PicassoFxSoundCalls.LayerStarts"/>).</summary>
	public bool SoundShowing { get; set; }

	// Looks over life (null: the layer's own fields)
	public PicassoFxGradient ColorOverLife { get; set; }
	public PicassoFxCurve SizeOverLife { get; set; }
	public PicassoFxCurve AlphaOverLife { get; set; }
	public PicassoFxCurve SpeedOverLife { get; set; }

	// Forces
	/// <summary>Degrees a second round <see cref="SwirlAxis"/> through the layer's place.</summary>
	public float Swirl { get; set; }
	public Vector3 SwirlAxis { get; set; } = new Vector3( 0f, 0f, 1f );
	public int AttractKind { get; set; }
	public int AttractJoint { get; set; } = -1;
	public Vector3 AttractPointAt { get; set; }
	/// <summary>Inches a second squared towards the target; negative repels.</summary>
	public float AttractStrength { get; set; }
	/// <summary>Where the target is this frame, in the world (the run places a joint's).</summary>
	public Vector3 AttractAt { get; set; }
	public float Turbulence { get; set; }
	public float TurbulenceScale { get; set; } = 24f;
	public Vector3 Wind { get; set; }
	public float Drag { get; set; }

	// Mesh particles
	/// <summary>The model sprites are drawn as (<see cref="PicassoFxModels"/>), -1 for sprites.</summary>
	public int ModelId { get; set; } = -1;
	/// <summary>Degrees a second each model turns over.</summary>
	public float Tumble { get; set; } = 90f;

	// Sub-emitters
	public int OnDie { get; set; } = -1;
	public int OnHit { get; set; } = -1;
	public int OnSpawn { get; set; } = -1;
	public PicassoFxLayer[] SubLayers { get; set; } = new PicassoFxLayer[PicassoFxCaps.SubEmitsPerLayer];
	public int[] SubMoments { get; set; } = new int[PicassoFxCaps.SubEmitsPerLayer];
	public int[] SubCounts { get; set; } = new int[PicassoFxCaps.SubEmitsPerLayer];
	public int SubCount { get; set; }
	/// <summary>Children made from this layer's sprites (as a sub-emitter's child) take this share of their parent's velocity, and its colour when <see cref="InheritColor"/>.</summary>
	public float InheritVelocity { get; set; }
	public bool InheritColor { get; set; }

	// Trails, connecting lines, paths, texts (batch 2)
	/// <summary>How long each sprite's trail lasts, seconds (0: none; <see cref="PicassoFxCaps.TrailMostSeconds"/> at most).</summary>
	public float Trail { get; set; }
	/// <summary>Sprites closer than this (inches, scaled) are joined by a line (0: none).</summary>
	public float Connect { get; set; }
	/// <summary>The path its sprites ride (null: they fly as usual), laps a second along it, and how spread out along it they start (0 to 1).</summary>
	public PicassoFxPath Path { get; set; }
	public float PathSpeed { get; set; } = 0.25f;
	public float PathOffset { get; set; }
	/// <summary>The text shown at the layer's place ("" for none), already cut to <see cref="PicassoFxCaps.TextMostLength"/>.</summary>
	public string Text { get; set; } = "";

	// Batch 3: mirror and radial copies, blending, lights on the sprites, a pixel picture
	/// <summary>Sprites also drawn mirrored left to right across the layer's middle.</summary>
	public bool Mirror { get; set; }
	/// <summary>Copies turned round the layer's out axis (1 none; the copies together never pass <see cref="PicassoFxCaps.MostCopies"/>).</summary>
	public int Radial { get; set; } = 1;
	/// <summary>A <c>Blend.*</c> value, or -1 for the layer's own way (additive unless Solid).</summary>
	public int Blend { get; set; } = -1;
	/// <summary>Point lights riding the sprites (0 to <see cref="PicassoFxCaps.SpriteLightsPerLayer"/>).</summary>
	public int Lights { get; set; }
	/// <summary>The pixel picture the sprites show (<c>layer.Picture = Pixels( ... )</c>), or null.</summary>
	public PicassoFxPixels Pixels { get; set; }
	/// <summary>Batch 7: a flipbook's pace and frame, a light's projected pattern (<see cref="PicassoFxCraftLayer"/>); null until a script sets one or the layer shows a flipbook.</summary>
	public PicassoFxCraftLayer Craft { get; set; }

	// Batch 4: fades by distance from the camera and behind walls
	/// <summary>Sprites closer to the camera than this fade out (inches; 0 none), and farther than this (0 none).</summary>
	public float FadeNear { get; set; }
	public float FadeFar { get; set; }
	/// <summary>Dims when its place is behind world geometry from the camera.</summary>
	public bool Occlude { get; set; }
	/// <summary>How much shows past walls this frame (1 all; eased by whoever runs the effect while <see cref="Occlude"/>).</summary>
	public float Seen { get; set; } = 1f;
	/// <summary>Whether it fades by distance at all.</summary>
	public bool Fades => FadeNear > 0f || FadeFar > 0f;
	/// <summary>How much of a sprite at <paramref name="distance"/> from the camera shows (distance fades and walls together).</summary>
	public float Shows( float distance ) => Seen * (Fades ? PicassoFxFade.ByDistance( distance, FadeNear, FadeFar ) : 1f);
	/// <summary>Where the layer was placed this frame and its frame (the authoring overlay draws them).</summary>
	public Vector3 DrawnAt { get; set; }
	public Rotation DrawnFacing { get; set; } = Rotation.Identity;

	/// <summary>How many times each sprite is drawn (itself and its copies).</summary>
	public int CopyCount => PicassoFxCopies.Count( Mirror, Radial );
	/// <summary>The radial turns kept within the cap.</summary>
	public int Turns => PicassoFxCopies.RadialOf( Mirror, Radial );
	/// <summary>Whether the sprites draw additively: the Blend set, else the layer's own way.</summary>
	public bool Adds( bool solid ) => Blend < 0 ? !solid : Blend == PicassoFxExtraNames.BlendAdditive;

	public void SetTrail( float v ) => Trail = Math.Clamp( Clean( v ), 0f, PicassoFxCaps.TrailMostSeconds );
	public void SetConnect( float v ) => Connect = Math.Clamp( Clean( v ), 0f, PicassoFxCaps.ConnectMostDistance );
	public void SetPathSpeed( float v ) => PathSpeed = Math.Clamp( Clean( v ), -4f, 4f );
	public void SetPathOffset( float v ) => PathOffset = Math.Clamp( Clean( v ), 0f, 1f );

	/// <summary>Whether its sprites move by more than speed and gravity (forces, collision, a speed curve).</summary>
	public bool Moves => Collide || Swirl != 0f || (AttractKind != AttractNone && AttractStrength != 0f) || Turbulence != 0f
		|| Wind.x != 0f || Wind.y != 0f || Wind.z != 0f || Drag > 0f || SpeedOverLife is not null;

	/// <summary>Whether its sprites' moments (dying, hitting, being made) are wanted by a function or a sub-emit.</summary>
	public bool WantsMoment( int moment )
	{
		if ( moment == OnDieMoment && OnDie >= 0 ) return true;
		if ( moment == OnHitMoment && OnHit >= 0 ) return true;
		if ( moment == OnSpawnMoment && OnSpawn >= 0 ) return true;
		for ( int i = 0; i < SubCount; i++ ) if ( SubMoments[i] == moment ) return true;
		return false;
	}

	/// <summary>Adds a sub-emit (<c>layer.SubEmit( child, On.Die, 20 )</c>); the same child and moment again changes its count. False past the cap.</summary>
	public bool AddSubEmit( PicassoFxLayer child, int moment, int count )
	{
		count = Math.Clamp( count, 0, PicassoFxSwarm.Most );
		for ( int i = 0; i < SubCount; i++ )
		{
			if ( SubLayers[i] != child || SubMoments[i] != moment ) continue;
			SubCounts[i] = count;
			return true;
		}
		if ( SubCount >= PicassoFxCaps.SubEmitsPerLayer ) return false;
		SubLayers[SubCount] = child;
		SubMoments[SubCount] = moment;
		SubCounts[SubCount] = count;
		SubCount++;
		return true;
	}

	public void SetBounce( float v ) => Bounce = Math.Clamp( Clean( v ), 0f, 1f );
	public void SetFriction( float v ) => Friction = Math.Clamp( Clean( v ), 0f, 1f );
	public void SetDecalSize( float v ) => DecalSize = Math.Clamp( Clean( v ), 0.5f, PicassoFxCaps.DecalMostSize );
	public void SetDecalSeconds( float v ) => DecalSeconds = Math.Clamp( Clean( v ), 0.1f, PicassoFxCaps.DecalMostSeconds );
	public void SetSwirl( float v ) => Swirl = Math.Clamp( Clean( v ), -MaxSwirl, MaxSwirl );
	public void SetTurbulence( float v ) => Turbulence = Math.Clamp( Clean( v ), 0f, MaxTurbulence );
	public void SetTurbulenceScale( float v ) => TurbulenceScale = Math.Clamp( Clean( v ), 1f, 512f );
	public void SetDrag( float v ) => Drag = Math.Clamp( Clean( v ), 0f, MaxDrag );
	public void SetTumble( float v ) => Tumble = Math.Clamp( Clean( v ), -MaxTumble, MaxTumble );
	public void SetInheritVelocity( float v ) => InheritVelocity = Math.Clamp( Clean( v ), 0f, 1f );
	public void SetAttractStrength( float v ) => AttractStrength = Math.Clamp( Clean( v ), -MaxAttract, MaxAttract );

	public void SetWind( Vector3 v ) => Wind = new Vector3( Math.Clamp( Clean( v.x ), -MaxWind, MaxWind ), Math.Clamp( Clean( v.y ), -MaxWind, MaxWind ), Math.Clamp( Clean( v.z ), -MaxWind, MaxWind ) );

	public void SetSwirlAxis( Vector3 v )
	{
		var x = Clean( v.x );
		var y = Clean( v.y );
		var z = Clean( v.z );
		var length = MathF.Sqrt( x * x + y * y + z * z );
		SwirlAxis = length > 0.0001f ? new Vector3( x / length, y / length, z / length ) : new Vector3( 0f, 0f, 1f );
	}

	static float Clean( float value ) => value != value ? 0f : value;
}
