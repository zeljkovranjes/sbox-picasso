/// <summary>
/// The word lists of a finish's effects besides its layers (<see cref="PicassoFinishLayers"/>): how a layer is laid on
/// (<c>Finish.LayerMode</c>) and how it moves (<c>Finish.Motion</c>), as the shader's numbers. Engine-free.
/// </summary>
public static class PicassoFinishNames
{
	/// <summary>Layer modes: painted in its colour, glowing in its colour, or inlaid as polished metal.</summary>
	public const int Paint = 0;
	public const int Glow = 1;
	public const int Inlay = 2;
	public const int ModeCount = 3;

	/// <summary>Motions: still, scrolling, pulsing, playing its frames (flipbook layers), cycling through the colours.</summary>
	public const int Still = 0;
	public const int Scroll = 1;
	public const int Pulse = 2;
	public const int Flipbook = 3;
	public const int Cycle = 4;
	public const int MotionCount = 5;

	public static string Mode( int id ) => id == Glow ? "Glow" : id == Inlay ? "Inlay" : "Paint";

	public static string ModeSummary( int id ) => id == Glow ? "The layer lights itself in its colour." : id == Inlay ? "The layer is polished metal set into the surface." : "The layer is painted on in its colour.";

	public static string Motion( int id )
	{
		switch ( id )
		{
			case 1: return "Scroll";
			case 2: return "Pulse";
			case 3: return "Flipbook";
			case 4: return "Cycle";
		}
		return "Still";
	}

	public static string MotionSummary( int id )
	{
		switch ( id )
		{
			case 1: return "The layer slides across the surface.";
			case 2: return "The layer and the glow breathe in and out.";
			case 3: return "Fire and Smoke play their frames.";
			case 4: return "The colours run round the colour wheel.";
		}
		return "Nothing moves.";
	}

	/// <summary>The mode a word means, any case; -1 for an unknown word.</summary>
	public static int FindMode( string text )
	{
		var key = Key( text );
		for ( int i = 0; i < ModeCount; i++ )
		{
			if ( Key( Mode( i ) ) == key ) return i;
		}
		return -1;
	}

	/// <summary>The motion a word means, any case; "" is Still; -1 for an unknown word.</summary>
	public static int FindMotion( string text )
	{
		var key = Key( text );
		if ( key == "" || key == "none" ) return Still;
		for ( int i = 0; i < MotionCount; i++ )
		{
			if ( Key( Motion( i ) ) == key ) return i;
		}
		return -1;
	}

	/// <summary>A name's letters and digits, lower case: how names are compared ("Oil slick" is "oilslick").</summary>
	public static string Key( string text )
	{
		if ( text is null ) return "";
		var lower = text.ToLowerInvariant();
		var kept = new System.Text.StringBuilder();
		for ( int i = 0; i < lower.Length; i++ )
		{
			var c = lower[i];
			if ( char.IsLetterOrDigit( c ) ) kept.Append( c );
		}
		return kept.ToString();
	}
}
