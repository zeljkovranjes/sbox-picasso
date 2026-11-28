/// <summary>
/// A footstep, as <c>OnFootstep( Step s )</c> gets it: the foot (<c>s.Foot</c>, <c>Joint.LeftFoot</c> or
/// <c>Joint.RightFoot</c>), how fast the body went (<c>s.Speed</c>, inches a second), what it stepped on
/// (<c>s.Surface</c>: one of <see cref="Surfaces"/>, "" when not known), where (<c>s.Place</c>, on the ground under the
/// foot) and whether in water (<c>s.InWater</c>). Read from the body's own animation, so other players' steps are
/// seen without traffic. One is reused for every step.
/// </summary>
public sealed class PicassoFxStep
{
	public int Foot { get; set; } = PicassoFxJoints.LeftFoot;
	public float Speed { get; set; }
	public string Surface { get; set; } = "";
	public Vector3 Place { get; set; }
	public bool InWater { get; set; }

	/// <summary>The surface words a step or landing gives (never a material path): these, "other" for any else, "" for none.</summary>
	public static List<string> Surfaces() => new List<string>
	{
		"concrete", "dirt", "grass", "gravel", "metal", "wood", "water", "glass", "sand", "snow", "tile", "plastic", "rubber", "flesh", "carpet", "mud", "other",
	};

	/// <summary>
	/// The surface word for a surface resource's name ("surfaces/grass.surface", "metal.sheet", ...): the first of
	/// <see cref="Surfaces"/> it contains, "other" for a name with none, "" for no name.
	/// </summary>
	public static string SurfaceOf( string resource )
	{
		if ( string.IsNullOrEmpty( resource ) ) return "";
		var name = resource.ToLowerInvariant();
		var slash = name.LastIndexOf( '/' );
		if ( slash >= 0 ) name = name.Substring( slash + 1 );
		var words = Surfaces();
		for ( int i = 0; i < words.Count - 1; i++ )
		{
			if ( name.Contains( words[i] ) ) return words[i];
		}

		return "other";
	}
}
