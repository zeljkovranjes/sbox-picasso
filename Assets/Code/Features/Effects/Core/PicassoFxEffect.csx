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
	/// <summary>Every layer locked to its joint (<c>Effect.Bolted</c>; see <see cref="BoltedOf"/>).</summary>
	public bool Bolted { get; set; }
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
	/// <summary>
	/// A preview of the whole effect (a still, the workspace's "show all"): every layer shows as if its trigger were on
	/// (states hold, speed counts as full, moments stay shown and burst again every <see cref="PicassoFxLook.PreviewBurstSeconds"/>).
	/// </summary>
	public bool PreviewAll { get; set; }
	public bool Sprinting { get; set; }
	public float Health { get; set; } = 100f;
	public bool Alive { get; set; } = true;
	/// <summary>The weapon held (<c>Weapon</c>); its name is "" for none.</summary>
	public PicassoFxWeapon Weapon { get; set; } = new PicassoFxWeapon();

	/// <summary>What the effect changes on its wearer's skin (<c>Skin.Part</c>).</summary>
	public PicassoFxSkin Skin { get; set; } = new PicassoFxSkin();

	/// <summary>What it asked of its wearer's stickers since the stickers feature last took them (<c>Stickers.Flash</c> …).</summary>
	public List<PicassoFxStickerCall> StickerCalls { get; set; } = new List<PicassoFxStickerCall>();

	/// <summary>Its tracers in flight (<c>Tracer( from, to )</c>).</summary>
	public PicassoFxTracers Tracers { get; set; } = new PicassoFxTracers();

	/// <summary>
	/// Whether the effect is hidden (<c>Effect.Hidden</c>, or the "Plays" triggers): its lights, trails, drawn shapes and
	/// kept sprites don't show and its sprites stop flowing (bursts and sprites out still show).
	/// </summary>
	public bool Hidden { get; set; }

	/// <summary>When (<see cref="T"/>) a shown effect hides again (<c>Effect.Show( seconds )</c>); -1 for not.</summary>
	public float HideAt { get; set; } = -1f;

	/// <summary>This frame's moments (<see cref="PicassoFxWhen.Bit"/> of each that happened) and which feet stepped, for layers' <c>When</c>; cleared after the layers see them.</summary>
	public int Moments { get; set; }
	public int Feet { get; set; }

	/// <summary>The last shot (<c>ComesFrom.Shot</c>): from the muzzle to where it ended; <see cref="HasShot"/> once there was one.</summary>
	public Vector3 ShotFrom { get; set; }
	public Vector3 ShotTo { get; set; }
	public bool HasShot { get; set; }

	/// <summary>The keys its wearer holds down (<c>Key.Held</c>, <c>Key.HeldFor</c>; the wearer's, shared by their effects) and the wearer's clock they are timed by (seconds).</summary>
	public PicassoFxKeys Keys { get; set; } = new PicassoFxKeys();
	public float Clock { get; set; }

	/// <summary>The face morphs it asks of its wearer (<c>Face.Set</c>) and the overlay over their body (<c>Body.Overlay</c>).</summary>
	public PicassoFxFace Face { get; set; } = new PicassoFxFace();
	public PicassoFxOverlay Overlay { get; set; } = new PicassoFxOverlay();

	/// <summary>Seconds without input or movement (another player: without moving or turning), held to 0..3600; and whether in water, how deep (inches).</summary>
	public float IdleTime { get; set; }
	public bool InWater { get; set; }
	public float WaterDepth { get; set; }

	/// <summary>Marks moment <paramref name="when"/> (<see cref="PicassoFxWhen"/>) as happened this frame.</summary>
	public void Happened( int when ) => Moments = Moments | PicassoFxWhen.Bit( when );

	/// <summary>Where the wearer's body is this frame (set by whoever runs it): bursts at places (<c>EmitAt</c>) stay within reach of it.</summary>
	public Vector3 Anchor { get; set; }

	// When (T) its last visibility changes were, oldest at _nextChange: held to PicassoFxCaps.VisibilityChangesPerSecond
	float[] _changes = new float[] { -10f, -10f, -10f };
	int _nextChange;

	/// <summary>The joint <paramref name="layer"/> comes from: its own, else the effect's.</summary>
	public int JointOf( PicassoFxLayer layer ) => layer.JointId >= 0 ? layer.JointId : JointId;

	/// <summary>
	/// Whether <paramref name="layer"/> is locked to its joint: the effect's <c>Effect.Bolted</c> or its own
	/// <c>layer.Bolted</c>. A locked layer sits and turns with the joint itself (not only the body's facing) and keeps
	/// its sprites in the joint's space, as <c>Follow</c> does.
	/// </summary>
	public bool BoltedOf( PicassoFxLayer layer ) => Bolted || layer.Bolted;

	/// <summary>Shows the effect for <paramref name="seconds"/> (0 or less: until hidden).</summary>
	public void Show( float seconds )
	{
		if ( Hidden && !MayChange() ) return;
		Hidden = false;
		HideAt = seconds > 0f ? T + seconds : -1f;
	}

	public void Hide()
	{
		if ( !Hidden && !MayChange() ) return;
		Hidden = true;
		HideAt = -1f;
	}

	// A show or hide may happen: no more than VisibilityChangesPerSecond in any second (no strobing). A refused change
	// leaves it as it is; one at a set time (HideAt) is tried again next frame
	bool MayChange()
	{
		if ( T - _changes[_nextChange] < 1f ) return false;
		_changes[_nextChange] = T;
		_nextChange = (_nextChange + 1) % _changes.Length;
		return true;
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
