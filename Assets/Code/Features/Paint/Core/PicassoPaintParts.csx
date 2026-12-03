/// <summary>
/// The body parts a stroke is kept to: the face, the chest, the arms, the hands, the legs, the feet (Customize's
/// pieces, with the arms on their own) and the eyes. A part is a small number (1 to 7; 0 for none). Which part a bit of
/// the body belongs to comes from the body group its mesh is in, when the model splits its body into groups named for
/// the parts (the citizen's Head, Chest, Hands, Legs, Feet), else from the bone it follows; the chest group's arms go
/// by their bones. The eyes are their material's meshes (see PicassoBodyMesh), whatever group shows them.
/// </summary>
public sealed class PicassoPaintParts
{
	public const int None = 0;
	public const int Face = 1;
	public const int Chest = 2;
	public const int Arms = 3;
	public const int Hands = 4;
	public const int Legs = 5;
	public const int Feet = 6;
	public const int Eyes = 7;
	public const int Count = 8;

	List<string> _names = new List<string> { "", "face", "chest", "arms", "hands", "legs", "feet", "eyes" };

	/// <summary>A part's name, lower case ("" for none).</summary>
	public string Name( int part ) => part > 0 && part < Count ? _names[part] : "";

	/// <summary>
	/// Whether a material (its file name, lower case) draws an eyeball: "eye" in its name, not the shadow over the eyes
	/// ("eyeao"), the brows, lashes or lids (the citizen's citizen_eyes_advanced and citizen_eyes are).
	/// </summary>
	public static bool IsEyeMaterial( string name ) => name.Contains( "eye" ) && !name.Contains( "ao" ) && !name.Contains( "brow" ) && !name.Contains( "lash" ) && !name.Contains( "lid" ) && !name.Contains( "shadow" );

	/// <summary>The part a body group shows by its name (any case), or none for a group not named for a part.</summary>
	public int FromGroup( string group )
	{
		var name = group.ToLowerInvariant();
		if ( name.Contains( "head" ) || name.Contains( "face" ) ) return Face;
		if ( name.Contains( "hand" ) || name.Contains( "glove" ) ) return Hands;
		if ( name.Contains( "feet" ) || name.Contains( "foot" ) || name.Contains( "shoe" ) ) return Feet;
		if ( name.Contains( "leg" ) || name.Contains( "pant" ) ) return Legs;
		if ( name.Contains( "arm" ) ) return Arms;
		if ( name.Contains( "chest" ) || name.Contains( "torso" ) || name.Contains( "body" ) ) return Chest;
		return None;
	}

	/// <summary>The part a bone is in by its name (citizen and common rig names); the chest when none fits.</summary>
	public int FromBone( string bone )
	{
		var name = bone.ToLowerInvariant();
		if ( name.Contains( "head" ) || name.Contains( "eye" ) || name.Contains( "jaw" ) || name.Contains( "face" ) ) return Face;
		if ( name.Contains( "hand" ) || name.Contains( "finger" ) || name.Contains( "thumb" ) || name.Contains( "wrist" ) ) return Hands;
		if ( name.Contains( "arm" ) || name.Contains( "elbow" ) ) return Arms;
		if ( name.Contains( "foot" ) || name.Contains( "ankle" ) || name.Contains( "ball" ) || name.Contains( "toe" ) ) return Feet;
		if ( name.Contains( "leg" ) || name.Contains( "thigh" ) || name.Contains( "knee" ) || name.Contains( "calf" ) || name.Contains( "shin" ) ) return Legs;
		return Chest;
	}

	/// <summary>
	/// The part of a bit of the body in a group showing <paramref name="groupPart"/> (none when its group isn't named
	/// for a part) and following a bone in <paramref name="bonePart"/>: its group's part, except the arms (and the
	/// wrists) inside a chest group, and the bone's part when the group says nothing.
	/// </summary>
	public int Of( int groupPart, int bonePart )
	{
		if ( groupPart == None ) return bonePart;
		if ( groupPart == Chest && (bonePart == Arms || bonePart == Hands) ) return Arms;
		return groupPart;
	}
}
