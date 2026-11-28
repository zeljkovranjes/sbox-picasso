/// <summary>
/// How the view model's own motion feels where Picasso works it out (bob replacing the game's, lag) and how the menu
/// previews it. Read live, so they tune in play.
/// </summary>
public sealed class PicassoViewModelFeelSettings
{
	/// <summary>How fast the view model catches up a turn at lag 1, per second (lag 0.5 is twice as fast).</summary>
	[Property, Range( 1f, 30f )] public float LagRate { get; set; } = 6f;

	/// <summary>How far a step lifts it, in inches per unit of the stride's rise (the game's own: 0.1).</summary>
	[Property, Range( 0f, 1f )] public float BobRise { get; set; } = 0.1f;

	/// <summary>How far a step sways it sideways, in inches per unit of the stride's sway (the game's own: 0.8).</summary>
	[Property, Range( 0f, 4f )] public float BobSide { get; set; } = 0.8f;

	/// <summary>How far a step tilts it, in degrees per unit of the stride (the game's own: 0.4 pitch, 0.3 yaw, 0.5 roll).</summary>
	[Property, Range( 0f, 2f )] public float BobTilt { get; set; } = 0.4f;

	/// <summary>How long after an edit your view model is written to disk, in seconds.</summary>
	[Property, Range( 0.1f, 5f )] public float SaveSeconds { get; set; } = 0.5f;
}
