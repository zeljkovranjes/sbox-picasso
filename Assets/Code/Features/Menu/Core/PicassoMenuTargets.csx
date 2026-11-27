/// <summary>
/// Which body part a bone belongs to, by its name, for the 3D context menu: Head, Torso, Arms, Hands, Legs or Feet
/// (Customize's callout names); "" when the name says nothing. Works for the citizen and common rigs (Mixamo,
/// Valve, Unreal names). Engine-free.
/// </summary>
public static class PicassoMenuTargets
{
	public static string PartOfBone( string bone )
	{
		var name = (bone ?? "").ToLowerInvariant();
		if ( name == "" ) return "";
		if ( HasAny( name, "head neck jaw eye face" ) ) return "Head";
		if ( HasAny( name, "hand finger thumb index middle ring pinky wrist" ) ) return "Hands";
		if ( HasAny( name, "foot toe ankle ball" ) ) return "Feet";
		if ( HasAny( name, "arm elbow shoulder clavicle bicep" ) ) return "Arms";
		if ( HasAny( name, "leg knee thigh calf shin" ) ) return "Legs";
		if ( HasAny( name, "spine pelvis hip chest torso belly root" ) ) return "Torso";
		return "";
	}

	// Whether the name has any of the space-separated words in it (only on a right click: the split is fine)
	static bool HasAny( string name, string words )
	{
		foreach ( var word in words.Split( ' ' ) )
			if ( name.Contains( word ) ) return true;
		return false;
	}

	/// <summary>The paint piece a part paints ("" for none).</summary>
	public static string PaintPiece( string part )
	{
		switch ( part )
		{
			case "Head": return "face";
			case "Torso": return "chest";
			case "Arms": return "arms";
			case "Hands": return "hands";
			case "Legs": return "legs";
			case "Feet": return "feet";
		}
		return "";
	}
}
