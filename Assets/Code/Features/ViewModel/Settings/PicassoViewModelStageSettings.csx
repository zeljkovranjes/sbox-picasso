/// <summary>
/// How the menu's stage shows your view model in your place (the View model section, a view model try-on): where the
/// camera starts round it, and the framing used before the view model's size is known. Read live.
/// </summary>
public sealed class PicassoViewModelStageSettings
{
	/// <summary>
	/// The camera's heading at the start, in degrees from the way your eyes look (180 looks back down the muzzle;
	/// less stands the camera further to your right).
	/// </summary>
	[Property, Range( 0f, 360f )] public float OrbitYaw { get; set; } = 130f;

	/// <summary>How far the camera looks down at the view model at the start, in degrees.</summary>
	[Property, Range( -45f, 60f )] public float OrbitPitch { get; set; } = 12f;

	/// <summary>How much room is left round the view model at the start: 1 fits its bounding sphere exactly into the view's height (the arms and weapon fill less of it).</summary>
	[Property, Range( 0.5f, 3f )] public float Fit { get; set; } = 0.85f;

	/// <summary>Where the view model's middle is taken to be until it is measured, in inches from your eyes: forward.</summary>
	[Property, Range( 0f, 40f )] public float PivotForward { get; set; } = 14f;

	/// <summary>The same, in inches to the left (negative is right).</summary>
	[Property, Range( -20f, 20f )] public float PivotLeft { get; set; } = -4f;

	/// <summary>The same, in inches up (negative is down).</summary>
	[Property, Range( -20f, 20f )] public float PivotUp { get; set; } = -6f;

	/// <summary>The view model's radius until it is measured, and the most and least a measure is believed, in inches.</summary>
	[Property, Range( 2f, 60f )] public float Radius { get; set; } = 14f;
	[Property, Range( 2f, 30f )] public float LeastRadius { get; set; } = 4f;
	[Property, Range( 10f, 120f )] public float MostRadius { get; set; } = 40f;

	/// <summary>How near the camera must be to your eyes to count as looking through them, in inches (the weapon's camera bone sways it a little).</summary>
	[Property, Range( 0.01f, 8f )] public float EyeReach { get; set; } = 2f;
}
