/// <summary>
/// An effect as its script built it: its name, the joint and offset its layers come from unless they say, its layers,
/// and what its functions read while it runs (the body's state, set each frame by whoever runs it). <c>Effect</c> in a
/// script is this.
/// </summary>
public sealed class PicassoFxEffect
{
	public const int MaxLayers = 8;
	public const int MaxNameLength = 32;

	public string Name { get; set; } = "";
	public int JointId { get; set; } = PicassoFxJoints.Chest;
	public Vector3 Offset { get; set; }
	public List<PicassoFxLayer> Layers { get; set; } = new List<PicassoFxLayer>();
	/// <summary>Shapes the script made, so the editor can show them.</summary>
	public List<PicassoFxShape> Shapes { get; set; } = new List<PicassoFxShape>();

	// Inputs
	public float T { get; set; }
	public float Dt { get; set; }
	public float Speed { get; set; }
	public Vector3 Velocity { get; set; }
	public bool Grounded { get; set; } = true;
	public bool Crouching { get; set; }
	public bool Moving { get; set; }
	public bool Sprinting { get; set; }
	public float Health { get; set; } = 100f;
	public bool Alive { get; set; } = true;
	/// <summary>The weapon held (<c>Weapon</c>); its name is "" for none.</summary>
	public PicassoFxWeapon Weapon { get; set; } = new PicassoFxWeapon();

	/// <summary>What the effect changes on its wearer's skin (<c>Skin.Part</c>).</summary>
	public PicassoFxSkin Skin { get; set; } = new PicassoFxSkin();

	/// <summary>Its tracers in flight (<c>Tracer( from, to )</c>).</summary>
	public PicassoFxTracers Tracers { get; set; } = new PicassoFxTracers();

	/// <summary>
	/// Whether the effect is hidden (<c>Effect.Hidden</c>, or the "Plays" triggers): its lights, trails, drawn shapes and
	/// kept sprites don't show and its sprites stop flowing (bursts and sprites out still show).
	/// </summary>
	public bool Hidden { get; set; }

	/// <summary>When (<see cref="T"/>) a shown effect hides again (<c>Effect.Show( seconds )</c>); -1 for not.</summary>
	public float HideAt { get; set; } = -1f;

	/// <summary>The joint <paramref name="layer"/> comes from: its own, else the effect's.</summary>
	public int JointOf( PicassoFxLayer layer ) => layer.JointId >= 0 ? layer.JointId : JointId;

	/// <summary>Shows the effect for <paramref name="seconds"/> (0 or less: until hidden).</summary>
	public void Show( float seconds )
	{
		Hidden = false;
		HideAt = seconds > 0f ? T + seconds : -1f;
	}

	public void Hide()
	{
		Hidden = true;
		HideAt = -1f;
	}

	/// <summary>Shown: hides it; hidden: shows it until hidden again (a trigger's "until the next time").</summary>
	public void Toggle()
	{
		if ( Hidden ) Show( 0f );
		else Hide();
	}

	/// <summary>
	/// Plays the effect once: every sprite layer bursts (its Amount over its lifetime, a second at most, 8 at least) and
	/// the effect shows for as long as its longest-lived sprites (half a second at least).
	/// </summary>
	public void PlayOnce()
	{
		var longest = 0.5f;
		for ( int i = 0; i < Layers.Count; i++ )
		{
			var layer = Layers[i];
			if ( layer.Kind != PicassoFxLayer.KindSprite || layer.Keep > 0 ) continue;
			layer.Swarm.Emit( Math.Max( 8, (int)(layer.Amount * MathF.Min( layer.Lifetime, 1f )) ) );
			longest = MathF.Max( longest, layer.Lifetime );
		}

		Show( longest );
	}

	/// <summary>Hides a shown effect whose time is up, and reverts skin changes whose time is up; once a frame.</summary>
	public void Step()
	{
		if ( HideAt >= 0f && T >= HideAt ) Hide();
		Skin.Step( T );
	}
}

/// <summary>The sprite a particle function is run for (<c>p</c>): which layer and which of its sprites. One is reused for every call.</summary>
public sealed class PicassoFxParticle
{
	public PicassoFxLayer Layer { get; set; }
	public int Index { get; set; }
}

/// <summary>A list a script made: fixed size, any values, in parallel arrays like the machine's registers.</summary>
public sealed class PicassoFxList
{
	public int[] K { get; set; }
	public double[] X { get; set; }
	public double[] Y { get; set; }
	public double[] Z { get; set; }
	public double[] W { get; set; }
	public object[] O { get; set; }

	public int Count => K.Length;

	public PicassoFxList( int count )
	{
		K = new int[count];
		X = new double[count];
		Y = new double[count];
		Z = new double[count];
		W = new double[count];
		O = new object[count];
	}
}
