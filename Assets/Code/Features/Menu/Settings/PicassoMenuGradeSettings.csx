/// <summary>
/// The studio's grade and texture (<see cref="PicassoMenuGrade"/>), on the menu camera only while the stage is shown:
/// slightly cool shadows and slightly warm highlights (a colour-grading curve per channel, in display values 0–1),
/// very light film grain and a gentle vignette; and a fixed exposure, so the dark stage isn't brightened by auto
/// exposure. Read live.
/// </summary>
public sealed class PicassoMenuGradeSettings
{
	/// <summary>How much blue the shadows gain, in display value (0.02 is 2% at black).</summary>
	[Property, Range( 0f, 0.1f )] public float CoolShadows { get; set; } = 0.018f;

	/// <summary>How warm the highlights turn: red up and blue down by this much near white.</summary>
	[Property, Range( 0f, 0.1f )] public float WarmHighlights { get; set; } = 0.02f;

	/// <summary>The film grain's strength in the dark theme.</summary>
	[Property, Range( 0f, 1f )] public float GrainDark { get; set; } = 0.035f;

	/// <summary>The film grain's strength in the light theme.</summary>
	[Property, Range( 0f, 1f )] public float GrainLight { get; set; } = 0.02f;

	/// <summary>How the grain follows brightness (0 even, 1 mostly in the darks).</summary>
	[Property, Range( 0f, 1f )] public float GrainResponse { get; set; } = 0.7f;

	/// <summary>The vignette's strength in the dark theme.</summary>
	[Property, Range( 0f, 1f )] public float VignetteDark { get; set; } = 0.32f;

	/// <summary>The vignette's strength in the light theme (a warm grey at the corners).</summary>
	[Property, Range( 0f, 1f )] public float VignetteLight { get; set; } = 0.12f;

	/// <summary>How soft the vignette's edge is.</summary>
	[Property, Range( 0f, 1f )] public float VignetteSmoothness { get; set; } = 0.85f;

	/// <summary>The vignette's colour in the dark theme.</summary>
	[Property] public Color VignetteColourDark { get; set; } = new Color( 0f, 0f, 0.004f );

	/// <summary>The vignette's colour in the light theme.</summary>
	[Property] public Color VignetteColourLight { get; set; } = new Color( 0.45f, 0.43f, 0.41f );

	/// <summary>The dark theme's fixed exposure (1 is the scene as lit).</summary>
	[Property, Range( 0.1f, 4f )] public float Exposure { get; set; } = 1f;
}
