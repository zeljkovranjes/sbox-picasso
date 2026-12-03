/// <summary>
/// The face shapes an animation's <c>face</c> tracks name (<see cref="PicassoAnimationCode"/>), each 0 to 1 over time:
/// the eyes closing (<c>blink</c>, <c>blink_L</c>, <c>blink_R</c>), the mouth's vowels for lip sync (<c>a i u e o</c>)
/// and the effects' expressions (<c>smile</c>, <c>frown</c>..., <see cref="PicassoFxFace.ExpressionOf"/>). Each is a
/// few face morphs at a weight (<see cref="MorphsOf"/>), named every way common models name them: the cartoon
/// citizen's (<c>openjawL</c>...), ARKit's (the human citizen, Character Creator, ActorCore: <c>jawOpen</c>,
/// <c>eyeBlink_L</c>...), VRM 0's (<c>Fcl_EYE_Close</c>, <c>Fcl_MTH_A</c>...), VRM 1's (<c>blink</c>, <c>aa</c>,
/// <c>happy</c>...), MMD's (<c>まばたき</c>, <c>あ</c>...) and a few plain ones (<c>Blink_L</c>, <c>Smile</c>). A body uses
/// the ones it has; names are matched without case and without _ . - or spaces (<see cref="Key"/>). A body with no
/// blink morph closes its eyelid bones instead (<see cref="LidsOf"/>). Engine-free.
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
	/// The face morphs shape <paramref name="face"/> sets and how far each goes at 1, as "morph weight" pairs in one
	/// text: the cartoon citizen's, then the human citizen's (ARKit) names.
	/// </summary>
	public static string MorphsOf( int face )
	{
		var citizen = face < 8 ? Citizen( face ) : PicassoFxFace.ExpressionOf( NameOf( face ) );
		var text = Join( citizen, Human( face ) );
		return Join( text, Others( face ) );
	}

	static string Join( string a, string b ) => a == "" ? b : b == "" ? a : a + " " + b;

	/// <summary>A morph name as matched: lower case, without _ . - or spaces ("Fcl_EYE_Close" and "fcleyeclose" match).</summary>
	public static string Key( string name )
	{
		var key = new System.Text.StringBuilder();
		foreach ( var c in name ?? "" )
		{
			if ( c == '_' || c == '.' || c == '-' || c == ' ' ) continue;
			key.Append( char.ToLowerInvariant( c ) );
		}
		return key.ToString();
	}

	// VRM 0 and 1, MMD (Japanese) and plain names, each at full weight
	static string Others( int face )
	{
		switch ( face )
		{
			case 0: return "Fcl_EYE_Close 1 blink 1 まばたき 1 Blink 1 Eye_Blink 1 EyesClosed 1";
			case 1: return "Fcl_EYE_Close_L 1 blinkLeft 1 ウィンク 1 Blink_L 1 Eye_Blink_L 1";
			case 2: return "Fcl_EYE_Close_R 1 blinkRight 1 ウィンク右 1 Blink_R 1 Eye_Blink_R 1";
			case 3: return "Fcl_MTH_A 1 aa 1 あ 1 vrc.v_aa 1";
			case 4: return "Fcl_MTH_I 1 ih 1 い 1 vrc.v_ih 1";
			case 5: return "Fcl_MTH_U 1 ou 1 う 1 vrc.v_ou 1";
			case 6: return "Fcl_MTH_E 1 ee 1 え 1 vrc.v_e 1";
			case 7: return "Fcl_MTH_O 1 oh 1 お 1 vrc.v_oh 1";
			case 8: return "Fcl_ALL_Joy 1 happy 1 joy 1 にこり 1 Smile 1 Mouth_Smile 1";
			case 9: return "Fcl_MTH_Angry 1 ∧ 1 Frown 1 Mouth_Frown 1";
			case 10: return "Fcl_ALL_Surprised 1 surprised 1 びっくり 1 Surprise 1";
			case 11: return "Fcl_ALL_Angry 1 angry 1 怒り 1 Angry 1";
			case 12: return "Fcl_ALL_Sorrow 1 sad 1 sorrow 1 困る 1 Sad 1";
			case 13: return "はぅ 1";
			case 14: return "ω 0.6";
			case 15: return "ω 1";
			case 16: return "Cheek_Puff 1";
			case 17: return "Fcl_MTH_Large 1 ▲ 1 Mouth_Open 1";
		}
		return "";
	}

	// The cartoon citizen's morphs for the vowels (it has none for the blinks)
	static string Citizen( int face )
	{
		switch ( face )
		{
			case 3: return "openjawL 0.7 openjawR 0.7 openmouthL 0.6 openmouthR 0.6";
			case 4: return "lipcornerpullerL 0.7 lipcornerpullerR 0.7 openmouthL 0.3 openmouthR 0.3 openjawL 0.15 openjawR 0.15";
			case 5: return "lippuckerer 0.9 lowerLipFunneler 0.4 upperLipFunneler 0.4 openjawL 0.15 openjawR 0.15";
			case 6: return "openjawL 0.4 openjawR 0.4 openmouthL 0.4 openmouthR 0.4 lipcornerpullerL 0.4 lipcornerpullerR 0.4";
			case 7: return "openjawL 0.5 openjawR 0.5 lippuckerer 0.6 lowerLipFunneler 0.5 upperLipFunneler 0.5";
		}
		return "";
	}

	// The human citizen's (ARKit) morphs for every shape
	static string Human( int face )
	{
		switch ( face )
		{
			case 0: return "eyeBlink_L 1 eyeBlink_R 1";
			case 1: return "eyeBlink_L 1";
			case 2: return "eyeBlink_R 1";
			case 3: return "jawOpen 0.7 mouthLowerDown_L 0.3 mouthLowerDown_R 0.3";
			case 4: return "mouthStretch_L 0.6 mouthStretch_R 0.6 mouthSmile_L 0.3 mouthSmile_R 0.3 jawOpen 0.15";
			case 5: return "mouthPucker 0.9 mouthFunnel 0.4 jawOpen 0.15";
			case 6: return "jawOpen 0.4 mouthStretch_L 0.4 mouthStretch_R 0.4 mouthLowerDown_L 0.2 mouthLowerDown_R 0.2";
			case 7: return "jawOpen 0.5 mouthFunnel 0.7 mouthPucker 0.3";
			case 8: return "mouthSmile_L 1 mouthSmile_R 1 cheekSquint_L 0.4 cheekSquint_R 0.4";
			case 9: return "mouthFrown_L 1 mouthFrown_R 1 browDown_L 0.6 browDown_R 0.6";
			case 10: return "browInnerUp 1 browOuterUp_L 1 browOuterUp_R 1 eyeWide_L 0.6 eyeWide_R 0.6 jawOpen 0.5";
			case 11: return "browDown_L 1 browDown_R 1 noseSneer_L 0.5 noseSneer_R 0.5 mouthUpperUp_L 0.3 mouthUpperUp_R 0.3";
			case 12: return "browInnerUp 0.8 mouthFrown_L 0.7 mouthFrown_R 0.7";
			case 13: return "browDown_L 0.8 browDown_R 0.8 noseSneer_L 0.8 noseSneer_R 0.8 eyeSquint_L 1 eyeSquint_R 1 mouthSmile_L 0.4 mouthSmile_R 0.4";
			case 14: return "mouthPucker 1 mouthShrugLower 0.5";
			case 15: return "mouthPucker 1 mouthFunnel 0.5";
			case 16: return "cheekPuff 1";
			case 17: return "jawOpen 1 mouthLowerDown_L 0.6 mouthLowerDown_R 0.6";
		}
		return "";
	}

	/// <summary>Which eyelid bones shape <paramref name="face"/> closes on a body without blink morphs: 0 none, 1 the left, 2 the right, 3 both.</summary>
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
