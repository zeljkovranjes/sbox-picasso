/// <summary>
/// Photo mode's expressions: a few faces made of ARKit morphs (the citizen's face has them; a model without one just
/// skips it). Engine-free.
/// </summary>
public static class PicassoPhotoExpression
{
	public const int Count = 8;

	/// <summary>"" (the face as it is), then "smile", "grin", …</summary>
	public static string IdAt( int i )
	{
		switch ( i )
		{
			case 1: return "smile";
			case 2: return "grin";
			case 3: return "surprised";
			case 4: return "angry";
			case 5: return "sad";
			case 6: return "wink";
			case 7: return "eyes-closed";
		}
		return "";
	}

	public static string NameAt( int i )
	{
		switch ( i )
		{
			case 1: return "Smile";
			case 2: return "Grin";
			case 3: return "Surprised";
			case 4: return "Angry";
			case 5: return "Sad";
			case 6: return "Wink";
			case 7: return "Eyes closed";
		}
		return "As posed";
	}

	public static bool Known( string id )
	{
		if ( id is null ) return false;
		for ( int i = 0; i < Count; i++ )
			if ( IdAt( i ) == id ) return true;
		return false;
	}

	/// <summary>The morphs <paramref name="id"/> sets (none for "" or one it doesn't know); weights in <see cref="WeightsOf"/>.</summary>
	public static string[] MorphsOf( string id )
	{
		switch ( id )
		{
			case "smile": return new string[] { "mouthSmileLeft", "mouthSmileRight", "cheekSquintLeft", "cheekSquintRight" };
			case "grin": return new string[] { "mouthSmileLeft", "mouthSmileRight", "jawOpen", "eyeSquintLeft", "eyeSquintRight" };
			case "surprised": return new string[] { "jawOpen", "browInnerUp", "browOuterUpLeft", "browOuterUpRight", "eyeWideLeft", "eyeWideRight" };
			case "angry": return new string[] { "browDownLeft", "browDownRight", "mouthFrownLeft", "mouthFrownRight", "noseSneerLeft", "noseSneerRight" };
			case "sad": return new string[] { "browInnerUp", "mouthFrownLeft", "mouthFrownRight", "mouthPucker" };
			case "wink": return new string[] { "eyeBlinkLeft", "mouthSmileLeft", "mouthSmileRight" };
			case "eyes-closed": return new string[] { "eyeBlinkLeft", "eyeBlinkRight" };
		}
		return new string[0];
	}

	/// <summary>Each of <see cref="MorphsOf"/>'s weights (0 to 1), in the same order.</summary>
	public static float[] WeightsOf( string id )
	{
		switch ( id )
		{
			case "smile": return new float[] { 0.8f, 0.8f, 0.3f, 0.3f };
			case "grin": return new float[] { 1f, 1f, 0.25f, 0.3f, 0.3f };
			case "surprised": return new float[] { 0.5f, 0.8f, 0.7f, 0.7f, 0.7f, 0.7f };
			case "angry": return new float[] { 0.9f, 0.9f, 0.5f, 0.5f, 0.4f, 0.4f };
			case "sad": return new float[] { 0.7f, 0.7f, 0.7f, 0.2f };
			case "wink": return new float[] { 1f, 0.5f, 0.3f };
			case "eyes-closed": return new float[] { 1f, 1f };
		}
		return new float[0];
	}
}
