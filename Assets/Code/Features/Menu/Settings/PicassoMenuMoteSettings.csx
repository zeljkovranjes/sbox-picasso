/// <summary>
/// The dust motes drifting slowly round your character (<see cref="PicassoMenuMotes"/>), brightest where they cross
/// the key light's beam. At most 64. Lengths are inches at a 72" character's scale. Read live.
/// </summary>
public sealed class PicassoMenuMoteSettings
{
	/// <summary>How many motes drift (capped at 64).</summary>
	[Property, Range( 0f, 64f )] public float Count { get; set; } = 26f;

	/// <summary>A mote's size, in inches.</summary>
	[Property, Range( 0.05f, 3f )] public float Size { get; set; } = 0.32f;

	/// <summary>The space they drift in: its radius round your character, in inches.</summary>
	[Property, Range( 10f, 300f )] public float Reach { get; set; } = 60f;

	/// <summary>The space they drift in: its height over the floor, in inches.</summary>
	[Property, Range( 10f, 300f )] public float Height { get; set; } = 92f;

	/// <summary>How fast they drift, in inches per second.</summary>
	[Property, Range( 0f, 20f )] public float Speed { get; set; } = 0.9f;

	/// <summary>How bright a mote is outside the key's beam (times the key's colour).</summary>
	[Property, Range( 0f, 4f )] public float Glow { get; set; } = 0.12f;

	/// <summary>How much brighter a mote is inside the key's beam.</summary>
	[Property, Range( 0f, 8f )] public float BeamGlow { get; set; } = 1.1f;

	/// <summary>The beam's half-width at your character, in inches: how far from its axis a mote still catches it.</summary>
	[Property, Range( 1f, 200f )] public float BeamWidth { get; set; } = 34f;

	/// <summary>How visible the motes are in the light theme (they turn to faint grey dust there).</summary>
	[Property, Range( 0f, 1f )] public float LightAlpha { get; set; } = 0.25f;
}
