/// <summary>
/// What posing needs of one model, read once per model and kept by <see cref="PicassoPoseSystem"/>: its skeleton (names,
/// parents, bind pose in model space) and its armature (which bone plays each citizen part), so poses and recorded
/// emotes made on the citizen reach other rigs by role.
/// </summary>
public sealed class PicassoPoseBody
{
	public Model Model { get; private set; }
	public string Path { get; private set; } = "";
	public PicassoPoseSkeleton Skeleton { get; private set; }
	public PicassoArmature Armature { get; private set; }
	// This model's bone name → the citizen bone it plays
	Dictionary<string, string> _roleOf = new Dictionary<string, string>();

	/// <summary>Bones by citizen role (the model's own name first), for <see cref="PicassoPoseSkeleton.Read"/>.</summary>
	public System.Func<string, string> BoneForRole { get; private set; }

	/// <summary>The citizen bone a bone of this model plays ("" when none), for <see cref="PicassoPoseSkeleton.Write"/>.</summary>
	public System.Func<string, string> RoleOf { get; private set; }

	public static PicassoPoseBody Read( Model model )
	{
		var body = new PicassoPoseBody();
		body.Model = model;
		body.Path = model.ResourcePath ?? "";
		var count = model.BoneCount;
		var names = new List<string>();
		var parents = new List<int>();
		var positions = new Vector3[count];
		var rotations = new Rotation[count];
		var xs = new List<float>();
		var ys = new List<float>();
		var zs = new List<float>();
		var all = model.Bones.AllBones;
		for ( int i = 0; i < count; i++ )
		{
			var bone = all[i];
			names.Add( bone.Name );
			parents.Add( bone.Parent is null ? -1 : bone.Parent.Index );
			var bind = model.GetBoneTransform( i );
			positions[i] = bind.Position;
			rotations[i] = bind.Rotation;
			xs.Add( bind.Position.x );
			ys.Add( bind.Position.y );
			zs.Add( bind.Position.z );
		}
		body.Skeleton = new PicassoPoseSkeleton( names, parents, positions, rotations );
		body.Armature = PicassoArmature.Read( names, parents, xs, ys, zs );
		// By key: scripts can't read a KeyValuePair's Value
		var roles = body.Armature.Roles;
		foreach ( var role in roles.Keys )
			if ( !body._roleOf.ContainsKey( roles[role] ) ) body._roleOf[roles[role]] = role;
		var skeleton = body.Skeleton;
		var armature = body.Armature;
		var roleOf = body._roleOf;
		System.Func<string, string> forRole = role => skeleton.IndexOf( role ) >= 0 ? role : armature.BoneFor( role );
		body.BoneForRole = forRole;
		System.Func<string, string> ofName = name => roleOf.ContainsKey( name ) ? roleOf[name] : "";
		body.RoleOf = ofName;
		return body;
	}

	/// <summary>Whether a pose or recording made on the citizen can drive it: the citizen's own names, or a humanoid by role.</summary>
	public bool TakesPoses => Skeleton.IsValid && (Skeleton.IndexOf( "pelvis" ) >= 0 || Armature.Kind == PicassoModelKind.Human);
}
