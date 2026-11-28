/// <summary>
/// The menu camera: where it starts, in front of your character, and how Blender-style mouse moves drive it.
/// The start is fitted to your character's height and the camera's field of view, so the whole character shows at
/// any screen size. Read live, so they tune in play.
/// </summary>
public sealed class PicassoMenuCameraSettings
{
	/// <summary>
	/// How much of the screen's height the start leaves free above your character's head (and below its feet), as a
	/// share (0.22 is 22%). The camera starts as far away as that needs, and looks at the character's middle.
	/// </summary>
	[Property, Range( 0f, 0.4f )] public float Headroom { get; set; } = 0.22f;

	/// <summary>How far round from straight in front the camera starts, in degrees.</summary>
	[Property, Range( -180f, 180f )] public float Yaw { get; set; } = 20f;

	/// <summary>How far the camera starts looking down at your character, in degrees.</summary>
	[Property, Range( -60f, 60f )] public float Pitch { get; set; } = 5f;

	/// <summary>How far a middle-mouse drag turns the camera, in degrees per pixel.</summary>
	[Property, Range( 0.05f, 2f )] public float TurnSpeed { get; set; } = 0.4f;

	/// <summary>How much one wheel notch scales the distance.</summary>
	[Property, Range( 1.01f, 2f )] public float ZoomStep { get; set; } = 1.15f;

	/// <summary>How many pixels of Ctrl + middle-mouse drag make one wheel notch of zoom.</summary>
	[Property, Range( 2f, 100f )] public float ZoomDragPixels { get; set; } = 20f;

	/// <summary>The nearest the camera can come, in inches.</summary>
	[Property, Range( 5f, 200f )] public float MinDistance { get; set; } = 20f;

	/// <summary>The furthest the camera can go, in inches: enough to see the whole character with room round it.</summary>
	[Property, Range( 100f, 400f )] public float MaxDistance { get; set; } = 180f;

	/// <summary>
	/// How long the camera takes to glide to a part you open, and back, in seconds. It eases in and out over the
	/// whole time.
	/// </summary>
	[Property, Range( 0.1f, 3f )] public float FlightSeconds { get; set; } = 0.8f;

	/// <summary>
	/// Beside a floating window (Models): how much room is left round your character, as a share of its height and its
	/// width (0.3 is 15% each side), so it stands whole in the free side, head to feet.
	/// </summary>
	[Property, Range( 0f, 1f )] public float WindowMargin { get; set; } = 0.3f;

	/// <summary>Beside a floating window: how much further than the start the camera stands at least (1.15 is 15%).</summary>
	[Property, Range( 1f, 2f )] public float WindowZoomOut { get; set; } = 1.15f;
}
