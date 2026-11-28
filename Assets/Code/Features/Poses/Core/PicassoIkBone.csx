/// <summary>One skeleton bone in the pose editor's IK solver (Unreal PBIK's FBone): its model-space transform in and out of the solve.</summary>
public sealed class PicassoIkBone
{
	public string Name;
	/// <summary>Its index in the solver (script objects can't be compared by reference).</summary>
	public int Index;
	/// <summary>The parent's solver index, -1 for a root of the skeleton.</summary>
	public int ParentIndex;
	public bool IsSolverRoot;

	public Vector3 Position;
	public Rotation Rotation;
	public Vector3 LocalPositionFromInput;
	public Rotation LocalRotationFromInput;

	public PicassoIkBody Body;
	public PicassoIkBone Parent;
	/// <summary>The solved children only.</summary>
	public List<PicassoIkBone> Children = new List<PicassoIkBone>();

	public int EffectorIndex = -1;
	public bool IsSolved;
	public bool IsSubRoot;
	public bool IsPartOfSolvedBranch;
	public float Length;

	public PicassoIkBone( int index, string name, int parentIndex, Vector3 position, Rotation rotation, bool isSolverRoot )
	{
		Index = index;
		Name = name;
		ParentIndex = parentIndex;
		Position = position;
		Rotation = rotation;
		IsSolverRoot = isSolverRoot;
	}

	/// <summary>Records the offset from the parent in the input pose, which unsolved children keep.</summary>
	public void UpdateFromInputs()
	{
		if ( !IsPartOfSolvedBranch || Parent is null ) return;
		var inverse = Parent.Rotation.Inverse;
		LocalPositionFromInput = inverse * (Position - Parent.Position);
		LocalRotationFromInput = inverse * Rotation;
		Length = LocalPositionFromInput.Length;
	}
}
