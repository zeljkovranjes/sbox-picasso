/// <summary>
/// Which body part a hit landed on: the part ("head", "torso", "arms", "hands", "legs", "feet") of the bone nearest the
/// hit on the body. Each model's bones are sorted into parts by name once; a hit looks at every bone (events only,
/// never per frame).
/// </summary>
public sealed class PicassoFxHitParts
{
	Dictionary<string, List<string>> _parts = new Dictionary<string, List<string>>();

	/// <summary>The part of <paramref name="body"/> nearest <paramref name="at"/>; "" without a body.</summary>
	public string At( SkinnedModelRenderer body, Vector3 at )
	{
		if ( !body.IsValid() || body.Model is null || body.SceneModel is null ) return "";
		var model = body.Model;
		var path = model.ResourcePath ?? "";
		if ( !_parts.ContainsKey( path ) ) _parts[path] = Sort( model );
		var parts = _parts[path];

		var best = "torso";
		var nearest = float.MaxValue;
		for ( int i = 0; i < parts.Count; i++ )
		{
			var distance = (body.SceneModel.GetBoneWorldTransform( i ).Position - at).LengthSquared;
			if ( distance >= nearest ) continue;
			nearest = distance;
			best = parts[i];
		}

		return best;
	}

	static List<string> Sort( Model model )
	{
		var parts = new List<string>();
		for ( int i = 0; i < model.BoneCount; i++ ) parts.Add( PartOf( model.GetBoneName( i ).ToLowerInvariant() ) );
		return parts;
	}

	static string PartOf( string bone )
	{
		if ( bone.Contains( "head" ) || bone.Contains( "eye" ) || bone.Contains( "jaw" ) ) return "head";
		if ( bone.Contains( "hand" ) || bone.Contains( "finger" ) || bone.Contains( "thumb" ) || bone.Contains( "hold" ) ) return "hands";
		if ( bone.Contains( "foot" ) || bone.Contains( "ankle" ) || bone.Contains( "ball" ) || bone.Contains( "toe" ) ) return "feet";
		if ( bone.Contains( "leg" ) || bone.Contains( "thigh" ) || bone.Contains( "calf" ) || bone.Contains( "knee" ) ) return "legs";
		if ( bone.Contains( "arm" ) || bone.Contains( "clavicle" ) || bone.Contains( "shoulder" ) || bone.Contains( "elbow" ) ) return "arms";
		return "torso";
	}
}
