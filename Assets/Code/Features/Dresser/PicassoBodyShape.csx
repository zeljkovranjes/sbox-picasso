/// <summary>
/// The player model's own body, in the model's space at its bind pose: what auto-fit keeps cosmetics out of, and how
/// big each part is, so an item's size can be bounded by the part it sits on and fitted from one body to another.
/// - The joints pinned items ride (the head, the neck) are measured from the model's own mesh: an ellipsoid round
///   the vertices of that part, found by where they are from the joint along the line the neck runs (scripts can't
///   read vertex skinning): the head everything past a plane just under its joint, within a head's reach; the neck a
///   short cylinder from its joint to the next bone up.
/// - The rest is the model's physics: a capsule or a box per bone.
/// Measured once per model, and kept per model (see <see cref="PicassoBodyMeasure"/>): one shape serves every rack
/// (yours, other players', the citizen items are carried from), so players on different bodies don't wipe each other's
/// skins. Bodies in use are kept, and a few recent ones besides.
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
	// A body used within this many seconds is in use (a rack touches its body every frame it shows); at most this many
	// bodies not in use are kept, none unused for longer than this
	const float InUseSeconds = 2f;
	const int MostIdle = 4;
	const float ForgetSeconds = 30f;

	PicassoCosmeticRules _rules;
	// Each body model measured, by path, with its skins; and the last one asked about (racks ask about one body many
	// times running)
	Dictionary<string, PicassoBodyMeasure> _measures = new Dictionary<string, PicassoBodyMeasure>();
	Model _lastModel;
	PicassoBodyMeasure _last;
	// Reused when letting go of bodies
	List<string> _keys = new List<string>();
	List<float> _used = new List<float>();

	public PicassoBodyShape( PicassoCosmeticRules rules )
	{
		_rules = rules;
	}

	/// <summary>The body's volumes, measured for <paramref name="model"/>.</summary>
	public List<PicassoBodyVolume> Of( Model model ) => MeasureOf( model ).Volumes;

	/// <summary>Whether <paramref name="model"/> is measured (and kept): measuring one is a pass over its mesh, a frame's heavy job.</summary>
	public bool Has( Model model )
	{
		if ( model == _lastModel && _last is not null ) return true;
		return _measures.ContainsKey( model.ResourcePath ?? "" );
	}

	/// <summary>Notes that <paramref name="model"/> is worn and shown now (kept while it is); nothing is measured.</summary>
	public void Touch( Model model )
	{
		if ( model is null ) return;
		if ( model == _lastModel && _last is not null )
		{
			_last.Used = RealTime.Now;
			return;
		}
		var path = model.ResourcePath ?? "";
		if ( _measures.ContainsKey( path ) ) _measures[path].Used = RealTime.Now;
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
		return MeasureOf( model ).Surfaces.ContainsKey( SurfaceKey( bone, groups ) );
	}

	/// <summary>The skin round <paramref name="bone"/> for the body <paramref name="groups"/> shown, or null (not made yet, or no measured part there).</summary>
	public PicassoBodySurface SurfaceOf( Model model, string bone, ulong groups )
	{
		var surfaces = MeasureOf( model ).Surfaces;
		var key = SurfaceKey( bone, groups );
		return surfaces.ContainsKey( key ) ? surfaces[key] : null;
	}

	/// <summary>
	/// Makes the skin round <paramref name="bone"/> for the body <paramref name="groups"/> shown, a stage a call (each a
	/// pass over the model's data, so one a frame), until <see cref="HasSurface"/>.
	/// </summary>
	public void MakeSurface( Model model, string bone, ulong groups )
	{
		var measure = MeasureOf( model );
		var key = SurfaceKey( bone, groups );
		if ( !measure.Building.ContainsKey( key ) )
		{
			var part = VolumeOf( model, bone );
			if ( part is null || !part.IsEllipsoid ) measure.Surfaces[key] = null;
			else measure.Building[key] = new PicassoBodySurface( model, part, groups );
			return;
		}

		var surface = measure.Building[key];
		surface.Build();
		if ( !surface.Ready ) return;
		measure.Building.Remove( key );
		measure.Surfaces[key] = surface;
	}

	static string SurfaceKey( string bone, ulong groups ) => bone + ":" + groups;

	// The model's measure, made on first ask (after letting go of bodies no one has worn for a while)
	PicassoBodyMeasure MeasureOf( Model model )
	{
		if ( model == _lastModel && _last is not null )
		{
			_last.Used = RealTime.Now;
			return _last;
		}

		var path = model.ResourcePath ?? "";
		PicassoBodyMeasure measure = null;
		if ( _measures.ContainsKey( path ) ) measure = _measures[path];
		else
		{
			Trim();
			measure = Measure( model, path );
			_measures[path] = measure;
		}
		measure.Used = RealTime.Now;
		_lastModel = model;
		_last = measure;
		return measure;
	}

	// Lets go of the bodies not worn for a while, keeping the few most recent (see PicassoDresserCacheTrim)
	void Trim()
	{
		if ( _measures.Count <= MostIdle ) return;
		_keys.Clear();
		_used.Clear();
		// By key: Breen can't read a KeyValuePair's Value
		foreach ( var key in _measures.Keys )
		{
			_keys.Add( key );
			_used.Add( _measures[key].Used );
		}
		foreach ( var index in PicassoDresserCacheTrim.Drop( _used, RealTime.Now, InUseSeconds, ForgetSeconds, MostIdle ) )
		{
			if ( _last is not null && _last.Path == _keys[index] )
			{
				_last = null;
				_lastModel = null;
			}
			_measures.Remove( _keys[index] );
		}
	}

	PicassoBodyMeasure Measure( Model model, string path )
	{
		var measure = new PicassoBodyMeasure();
		measure.Path = path;
		var volumes = measure.Volumes;

		// The pinned joints from the mesh first (its vertices copied once for all of them): those bones' rough physics is
		// left out
		var measured = new List<string>();
		Vertex[] vertices = null;
		foreach ( var joint in _rules.Joints )
		{
			var bone = FirstBone( model, _rules.BonesOf( joint ) );
			if ( bone == "" ) continue;

			if ( vertices is null ) vertices = model.GetVertices();
			var part = MeshPart( model, vertices, bone, _rules.TakesItsBranch( joint ) );
			if ( part is null ) continue;
			volumes.Add( part );
			measured.Add( bone );
		}

		if ( model.Physics is null ) return measure;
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
				volumes.Add( volume );
			}
			foreach ( var sphere in part.Spheres )
			{
				var volume = new PicassoBodyVolume();
				volume.Bone = part.BoneName;
				volume.A = at.PointToWorld( sphere.Sphere.Center );
				volume.B = volume.A;
				volume.Radius = sphere.Sphere.Radius;
				volumes.Add( volume );
			}
			foreach ( var hull in part.Hulls )
			{
				var volume = new PicassoBodyVolume();
				volume.Bone = part.BoneName;
				volume.IsBox = true;
				volume.Centre = at.PointToWorld( hull.Bounds.Center );
				volume.Half = hull.Bounds.Size * 0.5f;
				volume.Turn = at.Rotation;
				volumes.Add( volume );
			}
		}
		return measure;
	}

	// The first of <paramref name="names"/> the model has as a bone, or ""
	static string FirstBone( Model model, string[] names )
	{
		foreach ( var name in names )
			if ( model.Bones.GetBone( name ) is not null ) return name;
		return "";
	}

	// The ellipsoid round the part's vertices (the model's, <paramref name="vertices"/>), in the joint's own directions;
	// null when too few are found. The part runs along the line from the joint's parent to it: <paramref name="open"/>
	// (the head) everything past a plane just under the joint, else (the neck) up to the next bone
	PicassoBodyVolume MeshPart( Model model, Vertex[] vertices, string name, bool open )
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

		var back = at.Rotation.Inverse;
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

			var local = back * offset;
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
