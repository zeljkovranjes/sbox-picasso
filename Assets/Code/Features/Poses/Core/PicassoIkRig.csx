/// <summary>
/// A full body IK rig over a plain skeleton (the Bullshido port of Unreal's FRigUnit_PBIK): built once from the bone
/// names, parents and reference pose (model space), a root bone and effector bones; then each <see cref="Solve"/>
/// takes the pose now (model space, the skeleton's bone order) and the effectors' goals and writes the solved pose back
/// into the same arrays. Bones above the root are left alone; a name the skeleton lacks is skipped. Engine-free.
/// </summary>
public sealed class PicassoIkRig
{
	PicassoIkSolver _solver = new PicassoIkSolver();
	List<string> _effectorBones = new List<string>();
	List<int> _effectorSolver = new List<int>();
	List<Vector3> _goalPositions = new List<Vector3>();
	List<Rotation> _goalRotations = new List<Rotation>();
	List<PicassoIkEffectorSettings> _effectorSettings = new List<PicassoIkEffectorSettings>();
	// The solver's bone i is the skeleton's bone _order[i]
	int[] _order = new int[0];
	string _notSetUp = "";

	/// <summary>Global settings, read live by every solve.</summary>
	public PicassoIkSolverSettings Settings { get; set; } = new PicassoIkSolverSettings();

	/// <summary>
	/// Builds the rig. <paramref name="names"/>, <paramref name="parents"/> (-1 for a root), <paramref name="positions"/>
	/// and <paramref name="rotations"/> describe the skeleton in its reference pose (joint limit axes come from it).
	/// </summary>
	public PicassoIkRig( List<string> names, List<int> parents, Vector3[] positions, Rotation[] rotations, string rootBone, List<string> effectorBones )
	{
		var count = names.Count;
		if ( parents.Count != count || positions.Length != count || rotations.Length != count )
		{
			_notSetUp = "The skeleton's lists differ in length.";
			return;
		}
		var onBones = 0;
		foreach ( var bone in effectorBones )
		{
			_effectorBones.Add( bone );
			_effectorSolver.Add( -1 );
			_goalPositions.Add( Vector3.Zero );
			_goalRotations.Add( Rotation.Identity );
			_effectorSettings.Add( new PicassoIkEffectorSettings() );
			if ( names.Contains( bone ) ) onBones++;
		}
		if ( onBones == 0 || string.IsNullOrEmpty( rootBone ) || !names.Contains( rootBone ) )
		{
			_notSetUp = onBones == 0 ? "No effector is on a bone of the skeleton." : "The root bone isn't in the skeleton.";
			return;
		}

		_order = DepthFirst( parents );
		if ( _order.Length != count )
		{
			_notSetUp = "The skeleton's parents form a loop.";
			return;
		}
		var toSolver = new int[count];
		for ( int i = 0; i < _order.Length; i++ ) toSolver[_order[i]] = i;
		foreach ( var element in _order )
		{
			var parent = parents[element];
			_solver.AddBone( names[element], parent == -1 ? -1 : toSolver[parent], positions[element], rotations[element], names[element] == rootBone );
		}
		for ( int i = 0; i < _effectorBones.Count; i++ ) _effectorSolver[i] = _solver.AddEffector( _effectorBones[i] );
		_solver.Initialize();
	}

	/// <summary>Whether it solves; when not, <see cref="Solve"/> leaves the pose alone (see <see cref="Error"/>).</summary>
	public bool IsReady => _notSetUp == "" && _solver.IsReady;

	/// <summary>Why it doesn't solve, or "".</summary>
	public string Error => _notSetUp != "" ? _notSetUp : _solver.InitializeError;

	/// <summary>The index of the effector on <paramref name="bone"/>, or -1.</summary>
	public int EffectorOf( string bone ) => _effectorBones.IndexOf( bone );

	/// <summary>Effector <paramref name="index"/>'s settings, kept and copied in on every solve.</summary>
	public PicassoIkEffectorSettings EffectorSettings( int index ) => _effectorSettings[index];

	/// <summary>Sets effector <paramref name="index"/>'s goal (model space).</summary>
	public void SetGoal( int index, Vector3 position, Rotation rotation )
	{
		_goalPositions[index] = position;
		_goalRotations[index] = rotation;
	}

	/// <summary>The live settings of the solved bone named <paramref name="bone"/>, or null.</summary>
	public PicassoIkBoneSettings BoneSettings( string bone ) => _solver.BoneSettings( _solver.BoneIndex( bone ) );

	/// <summary>
	/// Solves in place: <paramref name="positions"/> and <paramref name="rotations"/> hold every bone's model-space
	/// transform now (the constructor's order) and get the solved ones. Allocates nothing.
	/// </summary>
	public void Solve( Vector3[] positions, Rotation[] rotations )
	{
		if ( !IsReady || positions.Length != _order.Length || rotations.Length != _order.Length ) return;
		for ( int i = 0; i < _order.Length; i++ ) _solver.SetBone( i, positions[_order[i]], rotations[_order[i]] );
		for ( int i = 0; i < _effectorSolver.Count; i++ )
		{
			if ( _effectorSolver[i] < 0 ) continue;
			_solver.SetGoal( _effectorSolver[i], _goalPositions[i], _goalRotations[i], _effectorSettings[i] );
		}
		_solver.Solve( Settings );
		for ( int i = 0; i < _order.Length; i++ )
		{
			positions[_order[i]] = _solver.BonePosition( i );
			rotations[_order[i]] = _solver.BoneRotation( i );
		}
	}

	/// <summary>
	/// Bone indices depth first: each root in index order, then its children in index order before their siblings
	/// (parents before children). Shorter than the list when the parents form a loop or point outside it.
	/// </summary>
	public static int[] DepthFirst( List<int> parents )
	{
		var count = parents.Count;
		var firstChild = new int[count];
		var nextSibling = new int[count];
		for ( int i = 0; i < count; i++ )
		{
			firstChild[i] = -1;
			nextSibling[i] = -1;
		}
		var roots = new List<int>();
		// Children linked in index order (walk backwards, push to front)
		for ( int bone = count - 1; bone >= 0; bone-- )
		{
			var parent = parents[bone];
			if ( parent == -1 )
			{
				roots.Insert( 0, bone );
				continue;
			}
			if ( parent < 0 || parent >= count || parent == bone ) return new int[0];
			nextSibling[bone] = firstChild[parent];
			firstChild[parent] = bone;
		}

		var order = new List<int>();
		var stack = new List<int>();
		for ( int r = roots.Count - 1; r >= 0; r-- ) stack.Add( roots[r] );
		while ( stack.Count > 0 && order.Count <= count )
		{
			var bone = stack[stack.Count - 1];
			stack.RemoveAt( stack.Count - 1 );
			order.Add( bone );
			var children = new List<int>();
			for ( var c = firstChild[bone]; c != -1; c = nextSibling[c] ) children.Add( c );
			for ( int c = children.Count - 1; c >= 0; c-- ) stack.Add( children[c] );
		}
		if ( order.Count != count ) return new int[0];
		return order.ToArray();
	}
}
