/// <summary>
/// The player model's own body, in the model's space at its bind pose: what auto-fit keeps cosmetics out of, and how
/// big each part is, so an item's size can be bounded by the part it sits on and fitted from one body to another.
/// - The joints pinned items ride (the head, the neck) are measured from the model's own mesh: an ellipsoid round
///   the vertices of that part, found by where they are from the joint along the line the neck runs (scripts can't
///   read vertex skinning): the head everything past a plane just under its joint, within a head's reach; the neck a
///   short cylinder from its joint to the next bone up.
/// - The rest is the model's physics: a capsule or a box per bone.
/// Measured once per model.
/// </summary>
public sealed class PicassoBodyShape
{
	// How far from a joint its part's vertices are looked for, in inches: the head's are within a head's height of its
	// joint and radius of the line, the neck's within a neck's; how far under its joint the head's plane is (the chin
	// hangs a little below it); and at most this many vertices are looked at, evenly spread (a dense mesh would run
	// past the script's budget)
	const float HeadReach = 16f;
	const float HeadRadius = 10f;
	const float HeadBelow = 2.5f;
	const float NeckRadius = 5f;
	// The neck's part reaches this far under its joint: necklaces lie on the collar
	const float NeckBelow = 4f;
	const int MostVertices = 6000;
	// Fewer vertices than this and the mesh says nothing: the physics stands
	const int LeastVertices = 12;
	const float LeastRadius = 0.5f;

	PicassoCosmeticRules _rules;
	string _measuredFor = null;
	List<PicassoBodyVolume> _volumes = new List<PicassoBodyVolume>();
	// Each joint's skin for the body groups shown, made on first need (null: the model has no measured part there), and
	// those still being built, a stage a frame
	Dictionary<string, PicassoBodySurface> _surfaces = new Dictionary<string, PicassoBodySurface>();
	Dictionary<string, PicassoBodySurface> _building = new Dictionary<string, PicassoBodySurface>();

	public PicassoBodyShape( PicassoCosmeticRules rules )
	{
		_rules = rules;
	}

	/// <summary>The body's volumes, measured for <paramref name="model"/>.</summary>
	public List<PicassoBodyVolume> Of( Model model )
	{
		var path = model.ResourcePath ?? "";
		if ( _measuredFor != path ) Measure( model, path );
		return _volumes;
	}

	/// <summary>
	/// How big the part round <paramref name="bone"/> is: its own volume's size, else the nearest volume's, else a sixth
	/// of the body's height.
	/// </summary>
	public float SizeAt( Model model, string bone, Vector3 bonePosition )
	{
		var own = VolumeOf( model, bone );
		if ( own is not null ) return own.Size;

		PicassoBodyVolume nearest = null;
		var best = float.MaxValue;
		foreach ( var volume in Of( model ) )
		{
			var distance = (volume.Middle - bonePosition).LengthSquared;
			if ( distance >= best ) continue;
			best = distance;
			nearest = volume;
		}
		return nearest is not null ? nearest.Size : model.Bounds.Size.z / 6f;
	}

	/// <summary>The volume of <paramref name="bone"/> (its mesh's ellipsoid where it has one), or null.</summary>
	public PicassoBodyVolume VolumeOf( Model model, string bone )
	{
		foreach ( var volume in Of( model ) )
			if ( volume.Bone == bone ) return volume;
		return null;
	}

	/// <summary>Whether the skin round <paramref name="bone"/>, for the body <paramref name="groups"/> shown, has been made (or found missing).</summary>
	public bool HasSurface( Model model, string bone, ulong groups )
	{
		Of( model );
		return _surfaces.ContainsKey( SurfaceKey( bone, groups ) );
	}

	/// <summary>The skin round <paramref name="bone"/> for the body <paramref name="groups"/> shown, or null (not made yet, or no measured part there).</summary>
	public PicassoBodySurface SurfaceOf( Model model, string bone, ulong groups )
	{
		Of( model );
		var key = SurfaceKey( bone, groups );
		return _surfaces.ContainsKey( key ) ? _surfaces[key] : null;
	}

	/// <summary>
	/// Makes the skin round <paramref name="bone"/> for the body <paramref name="groups"/> shown, a stage a call (each a
	/// pass over the model's data, so one a frame), until <see cref="HasSurface"/>.
	/// </summary>
	public void MakeSurface( Model model, string bone, ulong groups )
	{
		var key = SurfaceKey( bone, groups );
		if ( !_building.ContainsKey( key ) )
		{
			var part = VolumeOf( model, bone );
			if ( part is null || !part.IsEllipsoid ) _surfaces[key] = null;
			else _building[key] = new PicassoBodySurface( model, part, groups );
			return;
		}

		var surface = _building[key];
		surface.Build();
		if ( !surface.Ready ) return;
		_building.Remove( key );
		_surfaces[key] = surface;
	}

	static string SurfaceKey( string bone, ulong groups ) => bone + ":" + groups;

	void Measure( Model model, string path )
	{
		_measuredFor = path;
		_volumes = new List<PicassoBodyVolume>();
		_surfaces.Clear();
		_building.Clear();

		// The pinned joints from the mesh first: those bones' rough physics is left out
		var measured = new List<string>();
		foreach ( var joint in _rules.Joints )
		{
			var bone = FirstBone( model, _rules.BonesOf( joint ) );
			if ( bone == "" ) continue;

			var part = MeshPart( model, bone, _rules.TakesItsBranch( joint ) );
			if ( part is null ) continue;
			_volumes.Add( part );
			measured.Add( bone );
		}

		if ( model.Physics is null ) return;
		foreach ( var part in model.Physics.Parts )
		{
			if ( measured.Contains( part.BoneName ) ) continue;

			var at = part.Transform;
			foreach ( var capsule in part.Capsules )
			{
				var volume = new PicassoBodyVolume();
				volume.Bone = part.BoneName;
				volume.A = at.PointToWorld( capsule.Capsule.CenterA );
				volume.B = at.PointToWorld( capsule.Capsule.CenterB );
				volume.Radius = capsule.Capsule.Radius;
				_volumes.Add( volume );
			}
			foreach ( var sphere in part.Spheres )
			{
				var volume = new PicassoBodyVolume();
				volume.Bone = part.BoneName;
				volume.A = at.PointToWorld( sphere.Sphere.Center );
				volume.B = volume.A;
				volume.Radius = sphere.Sphere.Radius;
				_volumes.Add( volume );
			}
			foreach ( var hull in part.Hulls )
			{
				var volume = new PicassoBodyVolume();
				volume.Bone = part.BoneName;
				volume.IsBox = true;
				volume.Centre = at.PointToWorld( hull.Bounds.Center );
				volume.Half = hull.Bounds.Size * 0.5f;
				volume.Turn = at.Rotation;
				_volumes.Add( volume );
			}
		}
	}

	// The first of <paramref name="names"/> the model has as a bone, or ""
	static string FirstBone( Model model, string[] names )
	{
		foreach ( var name in names )
			if ( model.Bones.GetBone( name ) is not null ) return name;
		return "";
	}

	// The ellipsoid round the part's vertices, in the joint's own directions; null when too few are found. The part runs
	// along the line from the joint's parent to it: <paramref name="open"/> (the head) everything past a plane just
	// under the joint, else (the neck) up to the next bone
	PicassoBodyVolume MeshPart( Model model, string name, bool open )
	{
		var bone = model.Bones.GetBone( name );
		var at = bone.LocalTransform;
		var parent = model.GetBoneParent( bone.Index );
		if ( parent < 0 ) return null;

		var from = model.Bones.GetBone( model.GetBoneName( parent ) ).LocalTransform.Position;
		var along = (at.Position - from).Normal;
		var length = open ? HeadReach : NextBoneUp( model, bone.Index, at.Position, along );
		var below = open ? -HeadBelow : -NeckBelow;
		var radius = open ? HeadRadius : NeckRadius;

		var vertices = model.GetVertices();
		var step = Math.Max( 1, vertices.Length / MostVertices );
		var low = new Vector3( float.MaxValue, float.MaxValue, float.MaxValue );
		var high = new Vector3( float.MinValue, float.MinValue, float.MinValue );
		var found = 0;
		for ( int v = 0; v < vertices.Length; v += step )
		{
			var offset = vertices[v].Position - at.Position;
			var up = Vector3.Dot( offset, along );
			if ( up < below || up > length ) continue;
			if ( (offset - along * up).LengthSquared > radius * radius ) continue;

			var local = at.Rotation.Inverse * offset;
			low = Vector3.Min( low, local );
			high = Vector3.Max( high, local );
			found++;
		}
		if ( found < LeastVertices ) return null;

		var half = (high - low) * 0.5f;
		var volume = new PicassoBodyVolume();
		volume.Bone = name;
		volume.IsEllipsoid = true;
		volume.Centre = at.Position + at.Rotation * ((low + high) * 0.5f);
		volume.Half = new Vector3( MathF.Max( half.x, LeastRadius ), MathF.Max( half.y, LeastRadius ), MathF.Max( half.z, LeastRadius ) );
		volume.Turn = at.Rotation;
		return volume;
	}

	// How far along <paramref name="along"/> the next bone up from bone <paramref name="index"/> is (its first child
	// ahead of it), or a neck's usual length when there is none
	static float NextBoneUp( Model model, int index, Vector3 at, Vector3 along )
	{
		for ( int b = 0; b < model.BoneCount; b++ )
		{
			if ( model.GetBoneParent( b ) != index ) continue;
			var ahead = Vector3.Dot( model.Bones.GetBone( model.GetBoneName( b ) ).LocalTransform.Position - at, along );
			if ( ahead > 0.5f ) return ahead;
		}
		return 4f;
	}
}
