/// <summary>
/// The face an effect asks of its wearer (<c>Face.Set( "smile", 0.8 )</c>, <c>Face.Get( name )</c>,
/// <c>Face.Reset()</c>): up to <see cref="Most"/> of the body's face morphs, each a target 0 to 1 and the amount shown,
/// eased towards it each frame (no flicker, a full swing takes about a third of a second). Whoever runs the effect lays
/// the shown amounts over the body's own morphs (never saved into the look) and gives them back when the effect stops;
/// a pose's face wins while a pose holds. Names are checked against the body's model there.
/// </summary>
public sealed class PicassoFxFace
{
	/// <summary>Morphs one effect may set.</summary>
	public const int Most = 8;
	/// <summary>The longest morph name.</summary>
	public const int LongestName = 32;
	/// <summary>How fast a shown amount moves towards its target at most, a second (no more than three full swings a second).</summary>
	public const float MostChange = 3f;
	/// <summary>The ease's time constant, seconds.</summary>
	public const float EaseSeconds = 0.08f;

	public List<string> Names { get; set; } = new List<string>();
	public float[] Targets { get; set; } = new float[Most];
	public float[] Shown { get; set; } = new float[Most];

	/// <summary>Bumped when a name is added or the face is reset, so the runner knows to check names again.</summary>
	public int Version { get; private set; }

	/// <summary>Whether any morph is set or still easing back to nothing.</summary>
	public bool Active => Names.Count > 0;

	/// <summary>Sets <paramref name="name"/>'s target; false (and nothing set) past <see cref="Most"/> names or for a bad name.</summary>
	public bool Set( string name, float amount )
	{
		if ( name is null || name.Length == 0 || name.Length > LongestName ) return false;
		var target = float.IsFinite( amount ) ? Math.Clamp( amount, 0f, 1f ) : 0f;
		var at = Names.IndexOf( name );
		if ( at < 0 )
		{
			if ( Names.Count >= Most ) return false;
			at = Names.Count;
			Names.Add( name );
			Shown[at] = 0f;
			Version++;
		}

		Targets[at] = target;
		return true;
	}

	/// <summary>The target set for <paramref name="name"/>, 0 for none.</summary>
	public float Get( string name )
	{
		var at = name is null ? -1 : Names.IndexOf( name );
		return at < 0 ? 0f : Targets[at];
	}

	/// <summary>Every morph's target back to 0 (they ease out).</summary>
	public void Reset()
	{
		for ( int i = 0; i < Names.Count; i++ ) Targets[i] = 0f;
	}

	/// <summary>Moves every shown amount towards its target over <paramref name="dt"/> seconds.</summary>
	public void Step( float dt )
	{
		if ( !(dt > 0f) ) return;
		var k = 1f - MathF.Exp( -dt / EaseSeconds );
		var most = MostChange * dt;
		for ( int i = 0; i < Names.Count; i++ )
		{
			var change = (Targets[i] - Shown[i]) * k;
			Shown[i] += Math.Clamp( change, -most, most );
		}
	}

	/// <summary>The expressions a script may name besides the body's own morphs: each sets a few of the citizen's.</summary>
	public static List<string> Expressions() => new List<string> { "smile", "frown", "surprise", "angry", "sad", "wince", "pout", "kiss", "puff", "open" };

	/// <summary>The citizen's face morphs, as its model names them.</summary>
	public static List<string> CitizenMorphs() => new List<string>
	{
		"openjawL", "openjawR", "openmouthL", "openmouthR", "jawsidewaysL", "jawsidewaysR", "jawthrust", "jawsuck", "eyelidbulgeupper",
		"browlowererL", "browlowererR", "outerbrowraiserL", "outerbrowraiserR", "innerbrowraiserL", "innerbrowraiserR", "nosewrinklerL",
		"nosewrinklerR", "eyelidbulgelower", "lipcornerpullerL", "lipcornerpullerR", "lippuckerer", "lipcornerdepressorL",
		"lipcornerdepressorR", "upperlipraiserL", "upperlipraiserR", "nostrildilator", "cheekinflateL", "cheekinflateR", "lowerLipFunneler",
		"upperLipFunneler", "upperLipsTowardAndPart", "lowerLipsTowardAndPart", "ChinRaiser", "LowerLipDrepressor", "LipSidewaysL", "LipSidewaysR",
	};

	/// <summary>Every name <c>Face.Set</c> offers: the expressions, then the citizen's morphs (other bodies have their own).</summary>
	public static List<string> MorphNames()
	{
		var names = Expressions();
		names.AddRange( CitizenMorphs() );
		return names;
	}

	/// <summary>
	/// The morphs expression <paramref name="name"/> sets and how far each goes at amount 1, as "morph weight" pairs in
	/// one text ("" when it isn't an expression). Read once per name by whoever applies the face.
	/// </summary>
	public static string ExpressionOf( string name )
	{
		switch ( name )
		{
			case "smile": return "lipcornerpullerL 1 lipcornerpullerR 1 upperlipraiserL 0.2 upperlipraiserR 0.2";
			case "frown": return "lipcornerdepressorL 1 lipcornerdepressorR 1 browlowererL 0.6 browlowererR 0.6";
			case "surprise": return "innerbrowraiserL 1 innerbrowraiserR 1 outerbrowraiserL 1 outerbrowraiserR 1 openjawL 0.5 openjawR 0.5";
			case "angry": return "browlowererL 1 browlowererR 1 nosewrinklerL 0.5 nosewrinklerR 0.5 upperlipraiserL 0.3 upperlipraiserR 0.3";
			case "sad": return "innerbrowraiserL 0.8 innerbrowraiserR 0.8 lipcornerdepressorL 0.7 lipcornerdepressorR 0.7";
			case "wince": return "browlowererL 0.8 browlowererR 0.8 nosewrinklerL 0.8 nosewrinklerR 0.8 eyelidbulgelower 1 lipcornerpullerL 0.4 lipcornerpullerR 0.4";
			case "pout": return "lippuckerer 1 ChinRaiser 0.5";
			case "kiss": return "lippuckerer 1 lowerLipFunneler 0.5 upperLipFunneler 0.5";
			case "puff": return "cheekinflateL 1 cheekinflateR 1";
			case "open": return "openjawL 1 openjawR 1 openmouthL 0.6 openmouthR 0.6";
		}

		return "";
	}
}
