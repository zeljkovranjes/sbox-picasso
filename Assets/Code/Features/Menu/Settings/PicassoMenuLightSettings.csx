/// <summary>
/// The studio lights on your character while the menu is open (<see cref="PicassoMenuStudio"/>): a warm key high and
/// 45° front-left of the camera's view, a cool fill low front-right, a rim from behind. Read live, so they tune in
/// play.
/// </summary>
public sealed class PicassoMenuLightSettings
{
	/// <summary>The key light's brightness (1 is plain white).</summary>
	[Property, Range( 0f, 10f )] public float KeyBrightness { get; set; } = 2.2f;

	/// <summary>The fill light's brightness.</summary>
	[Property, Range( 0f, 10f )] public float FillBrightness { get; set; } = 0.9f;

	/// <summary>The rim light's brightness.</summary>
	[Property, Range( 0f, 10f )] public float RimBrightness { get; set; } = 1.6f;

	/// <summary>How far the lights stand from your character, in inches.</summary>
	[Property, Range( 20f, 400f )] public float Distance { get; set; } = 110f;

	/// <summary>How high the key light is over your character's middle, in inches.</summary>
	[Property, Range( -100f, 200f )] public float KeyUp { get; set; } = 70f;

	/// <summary>Your character's middle over its feet, in inches: where the lights aim.</summary>
	[Property, Range( 0f, 100f )] public float Height { get; set; } = 40f;

	/// <summary>How far each light reaches, in inches.</summary>
	[Property, Range( 50f, 1000f )] public float Radius { get; set; } = 420f;

	/// <summary>The key light's tint: a warm white, as the logo's cream.</summary>
	[Property] public Color KeyColor { get; set; } = new Color( 1f, 0.94f, 0.85f );

	/// <summary>The fill's tint: a cool white.</summary>
	[Property] public Color FillColor { get; set; } = new Color( 0.85f, 0.9f, 1f );

	/// <summary>The rim's tint: plain white.</summary>
	[Property] public Color RimColor { get; set; } = new Color( 1f, 1f, 1f );
}
