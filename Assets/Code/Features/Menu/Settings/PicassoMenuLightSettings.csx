/// <summary>
/// The studio lights on your character while the menu is open (<see cref="PicassoMenuLights"/>): a warm key spot from
/// the camera's left and above, a cool rim spot from behind along the silhouette's edge, and a soft fill from low in
/// front, all placed round the camera's view so the light stays put as you orbit. Distances are for a 72" character and
/// scale with yours. Colours come from the section's mood (<see cref="PicassoMenuMoodSettings"/>). Read live.
/// </summary>
public sealed class PicassoMenuLightSettings
{
	/// <summary>The key light's brightness (1 is plain white).</summary>
	[Property, Range( 0f, 10f )] public float KeyBrightness { get; set; } = 3.2f;

	/// <summary>The rim light's brightness.</summary>
	[Property, Range( 0f, 10f )] public float RimBrightness { get; set; } = 4.5f;

	/// <summary>The fill light's brightness.</summary>
	[Property, Range( 0f, 10f )] public float FillBrightness { get; set; } = 0.55f;

	/// <summary>How far the key and rim stand from your character's middle, in inches.</summary>
	[Property, Range( 20f, 400f )] public float Distance { get; set; } = 120f;

	/// <summary>How far round from the camera the key stands, to its left, in degrees (0 is beside the camera).</summary>
	[Property, Range( 0f, 120f )] public float KeyAngle { get; set; } = 55f;

	/// <summary>How high the key is over your character's middle, in inches.</summary>
	[Property, Range( -100f, 200f )] public float KeyUp { get; set; } = 70f;

	/// <summary>The key's cone: full strength inside, in degrees from its axis.</summary>
	[Property, Range( 1f, 89f )] public float KeyInnerCone { get; set; } = 6f;

	/// <summary>The key's cone: fading out to here, in degrees from its axis.</summary>
	[Property, Range( 1f, 89f )] public float KeyOuterCone { get; set; } = 40f;

	/// <summary>How far round from straight behind your character the rim stands, to the camera's right, in degrees.</summary>
	[Property, Range( 0f, 90f )] public float RimAngle { get; set; } = 35f;

	/// <summary>
	/// How high the rim is over your character's middle, in inches. Kept low: from high up, its beam would glint off
	/// the floor straight into the camera in front of your character.
	/// </summary>
	[Property, Range( -100f, 200f )] public float RimUp { get; set; } = 20f;

	/// <summary>The rim's cone, in degrees from its axis (it fades out over the outer half).</summary>
	[Property, Range( 1f, 89f )] public float RimCone { get; set; } = 22f;

	/// <summary>How far in front of your character (towards the camera) the fill stands, in inches.</summary>
	[Property, Range( 0f, 300f )] public float FillDistance { get; set; } = 110f;

	/// <summary>How high over the floor the fill stands: it lights from below, in inches.</summary>
	[Property, Range( 0f, 60f )] public float FillHeight { get; set; } = 30f;

	/// <summary>Your character's middle over its feet, as a share of its height: where the lights aim.</summary>
	[Property, Range( 0f, 1f )] public float AimHeight { get; set; } = 0.55f;

	/// <summary>How far each light reaches, in inches.</summary>
	[Property, Range( 50f, 1000f )] public float Radius { get; set; } = 420f;

	/// <summary>How much the lights breathe: their brightness rises and falls by this share (0.02 is ±2%).</summary>
	[Property, Range( 0f, 0.2f )] public float Breath { get; set; } = 0.02f;

	/// <summary>How long one breath takes, in seconds.</summary>
	[Property, Range( 1f, 30f )] public float BreathSeconds { get; set; } = 9f;
}
