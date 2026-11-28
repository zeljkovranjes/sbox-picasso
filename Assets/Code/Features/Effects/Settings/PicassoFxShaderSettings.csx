/// <summary>
/// How Picasso's stock particle shaders draw (<see cref="PicassoFxShaderRenderer"/>, <see cref="PicassoFxShaders"/>):
/// the soft fade against the world, the streaks, trails and the cloth banners. Each shader's own look constants are
/// in its material and shader header (Assets/shaders/fx). Read live, per frame.
/// </summary>
public sealed class PicassoFxShaderSettings
{
	/// <summary>Over how many inches a particle fades out where it meets the world behind it, at ShaderAmount 0.5.</summary>
	[Property, Range( 0f, 48f )] public float Softness { get; set; } = 6f;

	/// <summary>Over how many inches in front of the camera particles fade in, so none pops against the lens.</summary>
	[Property, Range( 0f, 48f )] public float NearFade { get; set; } = 6f;

	/// <summary>Seconds of flight the longest spark streak shows behind its head (ShaderAmount 1).</summary>
	[Property, Range( 0.01f, 0.5f )] public float StretchSeconds { get; set; } = 0.12f;

	/// <summary>A spark streak's thickness, as a share of its sprite's size.</summary>
	[Property, Range( 0.05f, 1f )] public float StreakWidth { get; set; } = 0.35f;

	/// <summary>How far (inches) a trail moves before it lays its next point for a shader to draw.</summary>
	[Property, Range( 0.25f, 24f )] public float TrailSpacing { get; set; } = 2f;

	/// <summary>A ribbon's strands repeat once per this many of its widths along it.</summary>
	[Property, Range( 0.5f, 32f )] public float RibbonRepeatWidths { get; set; } = 4f;

	/// <summary>Most cloth banners (Shader.Flag) one layer shows at once: each is a small mesh, not a quad.</summary>
	[Property, Range( 1f, 64f )] public int MostFlags { get; set; } = 16;

	/// <summary>How tall a banner is (inches) for each inch of its sprite's size; it is twice as wide as tall.</summary>
	[Property, Range( 0.1f, 8f )] public float FlagHeightPerSize { get; set; } = 1.5f;

	/// <summary>How fast banners wave at ShaderAmount 0, times the baked cloth's own speed.</summary>
	[Property, Range( 0f, 4f )] public float FlagSlowSpeed { get; set; } = 0.5f;

	/// <summary>How fast banners wave at ShaderAmount 1, times the baked cloth's own speed.</summary>
	[Property, Range( 0f, 4f )] public float FlagFastSpeed { get; set; } = 1.6f;

	/// <summary>
	/// How far a banner is turned from square-on to the camera (degrees): the baked wave runs across the cloth's face,
	/// so a banner facing you square shows it only as shading; turned, its edges ripple.
	/// </summary>
	[Property, Range( 0f, 80f )] public float FlagTurn { get; set; } = 40f;
}
