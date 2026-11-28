/// <summary>
/// The level of detail Picasso's shaders draw at, from how the game runs (<see cref="PicassoShaderLodSystem"/> feeds it
/// each frame): the frame time smoothed over a few seconds, and a level with a gap between each step's way down and
/// its way back, so it doesn't flicker on a threshold. 0 full, 1 reduced, 2 lowest. Engine-free: the caller passes the
/// frame's length and the thresholds (milliseconds).
/// </summary>
public sealed class PicassoShaderLodMeter
{
	/// <summary>The smoothed frame time, in milliseconds (starts at 60 fps).</summary>
	public float FrameMs { get; private set; } = 16.7f;

	/// <summary>0 full, 1 reduced, 2 lowest.</summary>
	public int Level { get; private set; }

	/// <summary>Over how long the frame time is smoothed, in seconds.</summary>
	public float SmoothingSeconds { get; set; } = 2f;

	/// <summary>Past this (ms) it drops from full to reduced.</summary>
	public float ReducedAboveMs { get; set; } = 22f;

	/// <summary>Under this (ms) it comes back from reduced to full.</summary>
	public float FullBelowMs { get; set; } = 15f;

	/// <summary>Past this (ms) it drops to lowest.</summary>
	public float LowestAboveMs { get; set; } = 33f;

	/// <summary>Under this (ms) it comes back from lowest to reduced (or to full, under <see cref="FullBelowMs"/>).</summary>
	public float ReducedBelowMs { get; set; } = 24f;

	/// <summary>
	/// Frames longer than this (seconds) count as this long: a loading stall reads as a slow frame, not as one that
	/// keeps the level down for many seconds after.
	/// </summary>
	public float LongestFrameSeconds { get; set; } = 0.25f;

	/// <summary>Takes in a frame <paramref name="seconds"/> long; true when the level changed.</summary>
	public bool Step( float seconds )
	{
		if ( seconds <= 0f ) return false;
		seconds = MathF.Min( seconds, LongestFrameSeconds );
		var blend = 1f - MathF.Exp( -seconds / MathF.Max( SmoothingSeconds, 0.01f ) );
		FrameMs += (seconds * 1000f - FrameMs) * blend;

		var was = Level;
		if ( FrameMs > LowestAboveMs ) Level = 2;
		else if ( Level == 2 )
		{
			if ( FrameMs < FullBelowMs ) Level = 0;
			else if ( FrameMs < ReducedBelowMs ) Level = 1;
		}
		else if ( Level == 1 )
		{
			if ( FrameMs < FullBelowMs ) Level = 0;
		}
		else if ( FrameMs > ReducedAboveMs ) Level = 1;
		return Level != was;
	}

	/// <summary>
	/// The level for something <paramref name="distance"/> away from the camera: 0 nearer than
	/// <paramref name="reducedBeyond"/>, 1 nearer than <paramref name="lowestBeyond"/>, 2 beyond.
	/// </summary>
	public static int DistanceLevel( float distance, float reducedBeyond, float lowestBeyond )
	{
		if ( distance >= lowestBeyond ) return 2;
		return distance >= reducedBeyond ? 1 : 0;
	}
}
