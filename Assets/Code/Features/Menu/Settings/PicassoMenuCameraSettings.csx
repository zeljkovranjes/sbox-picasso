/// <summary>
/// The menu camera: where it starts, in front of your character, and how Blender-style mouse moves drive it.
/// Read live, so they tune in play.
/// </summary>
public sealed class PicassoMenuCameraSettings
{
	/// <summary>How far from your character the camera starts, in inches.</summary>
	[Property, Range( 40f, 240f )] public float Distance { get; set; } = 100f;

	/// <summary>The height on your character the camera turns round and looks at, in inches above the feet.</summary>
	[Property, Range( 0f, 96f )] public float LookHeight { get; set; } = 36f;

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
}
