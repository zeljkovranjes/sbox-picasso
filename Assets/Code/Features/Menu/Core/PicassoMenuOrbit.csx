/// <summary>
/// A camera orbiting a pivot, moved the way Blender's viewport moves: turn round the pivot, slide the pivot across the
/// view, and move nearer or further. Pure math, no engine objects.
/// </summary>
public sealed class PicassoMenuOrbit
{
	// Straight up or down would flip the view over the pivot
	const float PitchLimit = 89f;

	/// <summary>The point the camera turns round and looks at.</summary>
	public Vector3 Target { get; set; }

	/// <summary>The camera's heading, in degrees.</summary>
	public float Yaw { get; set; }

	/// <summary>How far the camera looks down at the pivot, in degrees; negative looks up.</summary>
	public float Pitch { get; set; }

	/// <summary>How far the camera is from the pivot, in inches.</summary>
	public float Distance { get; set; }

	/// <summary>Where the camera looks.</summary>
	public Rotation Orientation => Rotation.From( Pitch, Yaw, 0f );

	/// <summary>Where the camera stands.</summary>
	public Vector3 Position => Target - Orientation.Forward * Distance;

	/// <summary>
	/// Turns round the pivot like grabbing the world: dragging right turns it right, dragging down shows it from above.
	/// </summary>
	public void Turn( Vector2 pixels, float degreesPerPixel )
	{
		Yaw -= pixels.x * degreesPerPixel;
		Pitch = Math.Clamp( Pitch + pixels.y * degreesPerPixel, -PitchLimit, PitchLimit );
	}

	/// <summary>Slides the pivot so the world follows the mouse.</summary>
	public void Slide( Vector2 pixels, float inchesPerPixel )
	{
		var rotation = Orientation;
		Target += rotation.Left * (pixels.x * inchesPerPixel) + rotation.Up * (pixels.y * inchesPerPixel);
	}

	/// <summary>Moves nearer (negative steps) or further, each step scaling the distance by <paramref name="stepScale"/>.</summary>
	public void Zoom( float steps, float stepScale, float minDistance, float maxDistance )
	{
		Distance = Math.Clamp( Distance * MathF.Pow( stepScale, steps ), minDistance, maxDistance );
	}
}
