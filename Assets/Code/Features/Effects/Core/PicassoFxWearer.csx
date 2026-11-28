/// <summary>
/// The wearer as a script reads it (<c>Player.Speed</c>, <c>Player.OnGround</c>, ...): read only, set each frame by
/// whoever runs the effect from what that machine already has of the player (their controller and body; nothing new
/// is sent for it).
/// </summary>
public sealed class PicassoFxWearer
{
	public float Speed { get; set; }
	public Vector3 Velocity { get; set; }
	public bool OnGround { get; set; } = true;
	public bool Crouching { get; set; }
	public bool Sprinting { get; set; }
	public bool InWater { get; set; }
	public Vector3 LookDirection { get; set; } = new Vector3( 1f, 0f, 0f );
	public float Health { get; set; } = 100f;
	public float MaxHealth { get; set; } = 100f;
	public bool IsLocal { get; set; }
	/// <summary>How loud their voice is now, 0 to 1 (0 when silent).</summary>
	public float Voice { get; set; }
	/// <summary>Seconds without input or movement, and how deep in water (inches): the effect's own readings.</summary>
	public float IdleTime { get; set; }
	public float WaterDepth { get; set; }
	/// <summary>What the wearer stands on: one of the fixed surface words (<see cref="PicassoFxStep.Surfaces"/>), "" when not known or in the air.</summary>
	public string Surface { get; set; } = "";
	/// <summary>The emote the wearer plays now (the emote catalog's id, at most <see cref="PicassoFxCaps.EmoteMostLength"/> characters), "" for none.</summary>
	public string Emote { get; set; } = "";
	/// <summary>Which way the wearer aims (length 1), and the first world surface along it (within <see cref="PicassoFxCaps.AimMostReach"/>; the farthest point when nothing is hit).</summary>
	public Vector3 AimDirection { get; set; } = new Vector3( 1f, 0f, 0f );
	public Vector3 AimPoint { get; set; }
	/// <summary>Set when a script reads <c>AimPoint</c>: whoever runs the effect looks for it from then on.</summary>
	public bool WantsAim { get; set; }
}
