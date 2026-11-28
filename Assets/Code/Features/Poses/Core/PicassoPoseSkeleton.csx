/// <summary>
/// A model's skeleton for posing: bone names, parents and the bind pose in model space (the character's root: feet at
/// 0, facing +X, left +Y). A pose is each bone's turn from its bind rotation in model space; a bone without one keeps
/// its place on its parent. Also mirrors poses across the character's middle (left and right bones swapped, turns
/// reflected) and blends two poses. Engine-free.
/// </summary>
public sealed class PicassoPoseSkeleton
{
	public List<string> Names { get; set; } = new List<string>();
	public List<int> Parents { get; set; } = new List<int>();
	public Vector3[] BindPositions { get; set; } = new Vector3[0];
	public Rotation[] BindRotations { get; set; } = new Rotation[0];
	// Parents first
	int[] _order = new int[0];
	int[] _mirror = new int[0];

	public PicassoPoseSkeleton( List<string> names, List<int> parents, Vector3[] positions, Rotation[] rotations )
	{
		Names = names;
		Parents = parents;
		BindPositions = positions;
		BindRotations = rotations;
		_order = PicassoIkRig.DepthFirst( parents );
		_mirror = new int[names.Count];
		for ( int i = 0; i < names.Count; i++ )
		{
			var other = MirrorName( names[i] );
			_mirror[i] = other == names[i] ? i : names.IndexOf( other );
		}
	}

	public int Count => Names.Count;

	/// <summary>Whether the parents make a tree (the bones can be posed).</summary>
	public bool IsValid => _order.Length == Names.Count && BindPositions.Length == Names.Count && BindRotations.Length == Names.Count;

	public int IndexOf( string name ) => Names.IndexOf( name );

	/// <summary>The bone on the other side (itself for a middle bone, -1 when the other side is missing).</summary>
	public int MirrorOf( int bone ) => bone >= 0 && bone < _mirror.Length ? _mirror[bone] : -1;

	/// <summary>
	/// Model-space transforms of the pose: <paramref name="turns"/> where <paramref name="given"/>, the parent's turn
	/// for the rest (so they ride their parent as in the bind pose); bone <paramref name="rootBone"/> (the pelvis; -1:
	/// the first given bone, parents first) also moves by <paramref name="rootMove"/>, and its children with it. Writes
	/// <paramref name="positions"/> and <paramref name="rotations"/>.
	/// </summary>
	public void Pose( Rotation[] turns, bool[] given, Vector3 rootMove, int rootBone, Vector3[] positions, Rotation[] rotations, Rotation[] used )
	{
		if ( !IsValid ) return;
		var moved = false;
		foreach ( var i in _order )
		{
			var parent = Parents[i];
			var turn = given[i] ? turns[i] : parent >= 0 ? used[parent] : Rotation.Identity;
			used[i] = turn;
			rotations[i] = turn * BindRotations[i];
			positions[i] = parent < 0 ? BindPositions[i] : positions[parent] + used[parent] * (BindPositions[i] - BindPositions[parent]);
			var isRoot = rootBone >= 0 ? i == rootBone : given[i];
			if ( isRoot && !moved )
			{
				moved = true;
				positions[i] += rootMove;
			}
		}
	}

	/// <summary>The bone a pose's pelvis move applies to: "pelvis" (or the bone playing it), else -1 (the first posed bone).</summary>
	public int RootBone( System.Func<string, string> boneForRole )
	{
		var at = IndexOf( "pelvis" );
		if ( at >= 0 || boneForRole is null ) return at;
		var mapped = boneForRole.Invoke( "pelvis" );
		return mapped == "" ? -1 : IndexOf( mapped );
	}

	/// <summary>Bone <paramref name="bone"/>'s turn from the bind pose when it is at <paramref name="rotation"/> (model space).</summary>
	public Rotation TurnOf( int bone, Rotation rotation ) => PicassoIkMath.Normalize( rotation * BindRotations[bone].Inverse );

	/// <summary>The other side's name: "_L"/"_R", "_l"/"_r", ".L"/".R", "Left"/"Right", "left"/"right", "l_"/"r_" swapped; the name itself when none.</summary>
	public static string MirrorName( string name )
	{
		if ( string.IsNullOrEmpty( name ) ) return "";
		string[] ends = new string[] { "_L", "_R", "_l", "_r", ".L", ".R", ".l", ".r" };
		string[] swaps = new string[] { "_R", "_L", "_r", "_l", ".R", ".L", ".r", ".l" };
		for ( int i = 0; i < ends.Length; i++ )
			if ( name.EndsWith( ends[i] ) ) return name.Substring( 0, name.Length - 2 ) + swaps[i];
		// "_L_" / "_R_" in the middle (hand_L_finger), "l_"/"r_" at the start
		if ( name.Contains( "_L_" ) ) return name.Replace( "_L_", "_R_" );
		if ( name.Contains( "_R_" ) ) return name.Replace( "_R_", "_L_" );
		if ( name.StartsWith( "l_" ) ) return "r_" + name.Substring( 2 );
		if ( name.StartsWith( "r_" ) ) return "l_" + name.Substring( 2 );
		if ( name.Contains( "Left" ) ) return name.Replace( "Left", "Right" );
		if ( name.Contains( "Right" ) ) return name.Replace( "Right", "Left" );
		if ( name.Contains( "left" ) ) return name.Replace( "left", "right" );
		if ( name.Contains( "right" ) ) return name.Replace( "right", "left" );
		return name;
	}

	/// <summary>A model-space turn reflected across the character's middle (the XZ plane: left and right swap).</summary>
	public static Rotation MirrorTurn( Rotation q ) => new Rotation( -q.x, q.y, -q.z, q.w );

	/// <summary>A model-space move reflected across the character's middle.</summary>
	public static Vector3 MirrorMove( Vector3 v ) => new Vector3( v.x, -v.y, v.z );

	/// <summary>
	/// The whole pose mirrored: each bone takes its other side's turn reflected (middle bones their own reflected);
	/// a bone whose other side is missing keeps its own. In place.
	/// </summary>
	public void Mirror( Rotation[] turns, bool[] given )
	{
		var count = Names.Count;
		var copy = new Rotation[count];
		var had = new bool[count];
		for ( int i = 0; i < count; i++ )
		{
			copy[i] = turns[i];
			had[i] = given[i];
		}
		for ( int i = 0; i < count; i++ )
		{
			var other = _mirror[i];
			if ( other < 0 ) continue;
			given[i] = had[other];
			turns[i] = had[other] ? MirrorTurn( copy[other] ) : Rotation.Identity;
		}
	}

	/// <summary>Per bone, from <paramref name="a"/> (0) to <paramref name="b"/> (1); a bone given in only one blends from the bind pose. In <paramref name="into"/>.</summary>
	public static void Blend( Rotation[] a, bool[] givenA, Rotation[] b, bool[] givenB, float t, Rotation[] into, bool[] givenInto )
	{
		for ( int i = 0; i < into.Length; i++ )
		{
			givenInto[i] = givenA[i] || givenB[i];
			var from = givenA[i] ? a[i] : Rotation.Identity;
			var to = givenB[i] ? b[i] : Rotation.Identity;
			into[i] = PicassoIkMath.Normalize( PicassoIkMath.Slerp( from, to, t ) );
		}
	}

	/// <summary>
	/// Reads <paramref name="pose"/> into <paramref name="turns"/>/<paramref name="given"/>: each saved bone by its
	/// name, else by its citizen role through <paramref name="boneForRole"/> (this skeleton's bone playing it, "" for
	/// none). Returns how many bones were found.
	/// </summary>
	public int Read( PicassoPoseFile pose, System.Func<string, string> boneForRole, Rotation[] turns, bool[] given )
	{
		for ( int i = 0; i < given.Length; i++ )
		{
			given[i] = false;
			turns[i] = Rotation.Identity;
		}
		var found = 0;
		foreach ( var bone in pose.Bones )
		{
			var at = Names.IndexOf( bone.B );
			if ( at < 0 && bone.R != "" && boneForRole is not null )
			{
				var mapped = boneForRole.Invoke( bone.R );
				if ( mapped != "" ) at = Names.IndexOf( mapped );
			}
			if ( at < 0 || given[at] ) continue;
			given[at] = true;
			turns[at] = PicassoIkMath.Normalize( bone.Turn() );
			found++;
		}
		return found;
	}

	/// <summary>Writes the given bones' turns into <paramref name="pose"/> (parents first), each with its citizen role from <paramref name="roleOf"/> ("" when none).</summary>
	public void Write( PicassoPoseFile pose, Rotation[] turns, bool[] given, System.Func<string, string> roleOf )
	{
		pose.Bones = new List<PicassoPoseBone>();
		foreach ( var i in _order )
		{
			if ( !given[i] ) continue;
			var bone = new PicassoPoseBone();
			bone.B = Names[i];
			bone.R = roleOf is null ? "" : roleOf.Invoke( Names[i] ) ?? "";
			bone.SetTurn( turns[i] );
			pose.Bones.Add( bone );
		}
	}
}
