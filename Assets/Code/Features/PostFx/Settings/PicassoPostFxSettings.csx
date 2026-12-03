/// <summary>
/// Where the look's two full-screen passes run (<see cref="PicassoPostFxSystem"/>): both are camera command lists in
/// the AfterPostProcess stage, which the camera runs after that stage's post-process components (the engine's film
/// grain, colour adjustments and grading, the Sandbox game's own effects), whatever their order, and before the UI.
/// The orders only place them among other command lists: the style first, then the grade. And how long after the
/// last change the look is written to disk. Read live.
/// </summary>
public sealed class PicassoPostFxSettings
{
	/// <summary>Order of the style pass within AfterPostProcess (lower draws first).</summary>
	[Property, Range( 0, 2000 )] public int StyleOrder { get; set; } = 300;

	/// <summary>Order of the grade pass within AfterPostProcess; after the style, so grain and vignette lie on top.</summary>
	[Property, Range( 0, 2000 )] public int GradeOrder { get; set; } = 310;

	/// <summary>Seconds after the last change before the look is saved (a slider drag writes once).</summary>
	[Property, Range( 0.1f, 5f )] public float SaveDelaySeconds { get; set; } = 0.5f;
}
