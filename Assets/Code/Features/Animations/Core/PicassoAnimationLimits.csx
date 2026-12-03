/// <summary>
/// Custom animations' caps, the same for the editor, the host and every receiver:
/// - at most <see cref="MostSeconds"/> seconds, keys of one bone at least <see cref="LeastGap"/> apart (at most
///   <see cref="MostKeysPerSecond"/> a second: what a pasted 60 or 120 fps mocap is resampled to);
/// - only the 22 humanoid bones (<see cref="PicassoAnimationBones"/>) and the pelvis's move, turns within
///   <see cref="MostAngle"/> degrees and moves within <see cref="MostMove"/> inches;
/// - the code at most <see cref="MostCode"/> characters: the size of the network's other big appearance sections
///   (paint, weapons: 48,000) and of a pose in the workshop (48 KB), so one animation fits one synced string and one
///   workshop record. A pasted mocap is thinned to fit (fewer keys where the motion is even), and refused only when
///   even that doesn't fit;
/// - what can be pasted to convert: at most <see cref="MostPaste"/> characters (a 30 s, 120 fps BVH of a full
///   Mixamo skeleton is about 2.5 MB);
/// - at most <see cref="MostSaved"/> saved animations per player, and a name of <see cref="MostName"/> characters.
/// Engine-free.
/// </summary>
public static class PicassoAnimationLimits
{
	public const int MostCode = 48000;
	public const float MostSeconds = 30f;
	public const int MostKeysPerSecond = 30;
	public const float LeastGap = 0.03f;
	public const float LeastSpeed = 0.1f;
	public const float MostSpeed = 4f;
	public const float MostAngle = 3600f;
	public const float MostMove = 2000f;
	public const int MostName = 32;
	public const int MostSaved = 50;
	public const int MostPaste = 4000000;
	/// <summary>The most eye tracks one animation has (fields, blends and the look together).</summary>
	public const int MostEyeTracks = 64;
	/// <summary>The most degrees the eyes look away from where the head faces.</summary>
	public const float MostLook = 35f;
	/// <summary>The longest a track may take to repeat, and the shortest.</summary>
	public const float LeastRepeat = 0.1f;
	/// <summary>The network state: the code and a little JSON around it.</summary>
	public const int MostState = MostCode + 1000;

	/// <summary>Why <paramref name="code"/> can't be played, sent or published ("Line 4: …"), or "".</summary>
	public static string Refusal( string code )
	{
		if ( code is null ) return "The animation is malformed.";
		if ( code.Length > MostCode ) return "It is " + PicassoAnimationCode.Thousands( code.Length ) + " characters; the most is " + PicassoAnimationCode.Thousands( MostCode );
		return PicassoAnimationCode.Why( PicassoAnimationCode.Read( code ) );
	}

	/// <summary>Why one more saved animation can't be kept when <paramref name="saved"/> already are, or "".</summary>
	public static string SavedRefusal( int saved ) => saved >= MostSaved ? "You have " + MostSaved + " animations, the most: delete one to keep another" : "";
}
