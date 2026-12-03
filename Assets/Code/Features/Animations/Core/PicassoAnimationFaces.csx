/// <summary>
/// The face shapes an animation's <c>face</c> tracks name (<see cref="PicassoAnimationCode"/>), each 0 to 1 over time:
/// the eyes closing (<c>blink</c>, <c>blink_L</c>, <c>blink_R</c>: the citizen's eyelid bones), the mouth's vowels for
/// lip sync (<c>a i u e o</c>) and the effects' expressions (<c>smile</c>, <c>frown</c>...,
/// <see cref="PicassoFxFace.ExpressionOf"/>). Each is a few of the citizen's face morphs at a weight
/// (<see cref="MorphsOf"/>). Engine-free.
/// </summary>
public static class PicassoAnimationFaces
{
	public const int Count = 18;
	public const int Blink = 0;
	public const int BlinkL = 1;
	public const int BlinkR = 2;

	/// <summary>Shape <paramref name="face"/>'s name; "" when out of range.</summary>
	public static string NameOf( int face )
	{
		switch ( face )
		{
			case 0: return "blink";
			case 1: return "blink_L";
			case 2: return "blink_R";
			case 3: return "a";
			case 4: return "i";
			case 5: return "u";
			case 6: return "e";
			case 7: return "o";
			case 8: return "smile";
			case 9: return "frown";
			case 10: return "surprise";
			case 11: return "angry";
			case 12: return "sad";
			case 13: return "wince";
			case 14: return "pout";
			case 15: return "kiss";
			case 16: return "puff";
			case 17: return "open";
		}
		return "";
	}

	/// <summary>The shape named <paramref name="name"/> (blink_L in any case), or -1.</summary>
	public static int IndexOf( string name )
	{
		for ( int f = 0; f < Count; f++ )
			if ( string.Equals( NameOf( f ), name, System.StringComparison.OrdinalIgnoreCase ) ) return f;
		return -1;
	}

	/// <summary>
	/// The citizen's face morphs shape <paramref name="face"/> sets and how far each goes at 1, as "morph weight" pairs
	/// in one text ("" for the blinks, which close the eyelid bones: <see cref="LidsOf"/>).
	/// </summary>
	public static string MorphsOf( int face )
	{
		switch ( face )
		{
			case 3: return "openjawL 0.7 openjawR 0.7 openmouthL 0.6 openmouthR 0.6";
			case 4: return "lipcornerpullerL 0.7 lipcornerpullerR 0.7 openmouthL 0.3 openmouthR 0.3 openjawL 0.15 openjawR 0.15";
			case 5: return "lippuckerer 0.9 lowerLipFunneler 0.4 upperLipFunneler 0.4 openjawL 0.15 openjawR 0.15";
			case 6: return "openjawL 0.4 openjawR 0.4 openmouthL 0.4 openmouthR 0.4 lipcornerpullerL 0.4 lipcornerpullerR 0.4";
			case 7: return "openjawL 0.5 openjawR 0.5 lippuckerer 0.6 lowerLipFunneler 0.5 upperLipFunneler 0.5";
		}
		return face < 8 ? "" : PicassoFxFace.ExpressionOf( NameOf( face ) );
	}

	/// <summary>Which eyelids shape <paramref name="face"/> closes: 0 none, 1 the left, 2 the right, 3 both.</summary>
	public static int LidsOf( int face )
	{
		if ( face == Blink ) return 3;
		if ( face == BlinkL ) return 1;
		if ( face == BlinkR ) return 2;
		return 0;
	}

	/// <summary>Every shape's name, with commas between ("blink, blink_L, ..., open"), for help and mistakes.</summary>
	public static string List()
	{
		var text = "";
		for ( int f = 0; f < Count; f++ ) text += (f == 0 ? "" : ", ") + NameOf( f );
		return text;
	}
}
