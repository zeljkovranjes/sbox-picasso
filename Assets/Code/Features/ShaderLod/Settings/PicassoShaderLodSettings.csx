/// <summary>
/// When Picasso's shaders draw at less detail (<see cref="PicassoShaderLodSystem"/>, the D_PICASSO_LOD combo: 0 full,
/// 1 reduced, 2 lowest). The level follows the frame time (smoothed over <see cref="SmoothingSeconds"/>), each step with
/// a gap between its way down and its way back; something far from the camera draws at less detail still. Read live.
/// </summary>
public sealed class PicassoShaderLodSettings
{
	/// <summary>Over how long the frame time is smoothed, in seconds.</summary>
	[Property, Range( 0.1f, 10f )] public float SmoothingSeconds { get; set; } = 2f;

	/// <summary>Past this frame time (milliseconds; 22 is about 45 fps) the shaders drop to reduced detail.</summary>
	[Property, Range( 8f, 100f )] public float ReducedAboveMs { get; set; } = 22f;

	/// <summary>Under this frame time (milliseconds; 15 is about 67 fps) they come back to full detail.</summary>
	[Property, Range( 4f, 100f )] public float FullBelowMs { get; set; } = 15f;

	/// <summary>Past this frame time (milliseconds; 33 is about 30 fps) the shaders drop to their lowest detail.</summary>
	[Property, Range( 8f, 200f )] public float LowestAboveMs { get; set; } = 33f;

	/// <summary>Under this frame time (milliseconds; 24 is about 42 fps) they come back from lowest to reduced detail.</summary>
	[Property, Range( 4f, 200f )] public float ReducedBelowMs { get; set; } = 24f;

	/// <summary>Things at least this far from the camera (inches) draw at reduced detail or less.</summary>
	[Property, Range( 50f, 10000f )] public float ReducedBeyond { get; set; } = 600f;

	/// <summary>Things at least this far from the camera (inches) draw at the lowest detail.</summary>
	[Property, Range( 50f, 20000f )] public float LowestBeyond { get; set; } = 1500f;

	/// <summary>A fixed level for every Picasso shader, whatever the frame time and distance (-1: follow them).</summary>
	[Property, Range( -1f, 2f )] public int ForcedLevel { get; set; } = -1;
}
