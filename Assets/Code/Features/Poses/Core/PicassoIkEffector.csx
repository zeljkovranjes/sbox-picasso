/// <summary>
/// A goal for one bone (Unreal PBIK's FEffector) and the chain above it that it pulls: up to the nearest branch, other
/// effector or the solver root, or <see cref="PicassoIkEffectorSettings.ChainDepth"/> bones.
/// </summary>
public sealed class PicassoIkEffector
{
	public Vector3 PositionFinal;
	public Rotation RotationFinal;
	public Vector3 PositionOrig;
	public Rotation RotationOrig;
	public Vector3 PositionGoal;
	public Rotation RotationGoal;
	public PicassoIkEffectorSettings Settings = new PicassoIkEffectorSettings();
	public PicassoIkBone Bone;
	public PicassoIkPin Pin;
	public PicassoIkBody ChainRootBody;
	public int ChainDepthInitializedWith = -1;
	public float DistToChainRootInInputPose;
	/// <summary>Distance along the bones from the effector to each bone up its chain.</summary>
	public List<float> DistancesFromEffector = new List<float>();
	public float DistToChainRootAlongBones;

	public PicassoIkEffector( PicassoIkBone bone )
	{
		Bone = bone;
		PositionGoal = bone.Position;
		RotationGoal = bone.Rotation;
	}

	public void SetGoal( Vector3 position, Rotation rotation, PicassoIkEffectorSettings settings )
	{
		Settings.CopyFrom( settings );
		PositionGoal = position;
		RotationGoal = rotation;
	}

	/// <summary>Finds the chain root and marks the bodies on the way as a sub-chain. Needs the bodies built.</summary>
	public void UpdateChainStates()
	{
		ChainRootBody = null;
		var maxDepth = Settings.ChainDepth;
		var parent = Bone.Parent;
		var child = Bone;
		var depth = 1;
		while ( parent is not null )
		{
			if ( !parent.IsSolved ) break;
			var atAnyRoot = parent.IsSubRoot || parent.IsSolverRoot;
			var atChainRoot = maxDepth > 0 ? depth > maxDepth || atAnyRoot : atAnyRoot;
			if ( atChainRoot )
			{
				ChainRootBody = child.Body;
				break;
			}
			parent.Body.IsPartOfSubChain = true;
			depth++;
			child = parent;
			parent = parent.Parent;
		}
		ChainDepthInitializedWith = Settings.ChainDepth;
	}

	public void UpdateFromInputs( PicassoIkBone solverRoot, bool allowStretch )
	{
		PositionOrig = Bone.Position;
		RotationOrig = Bone.Rotation;
		PositionFinal = PicassoIkMath.Lerp( PositionOrig, PositionGoal, Settings.PositionAlpha );
		RotationFinal = PicassoIkMath.Slerp( RotationOrig, RotationGoal, Settings.RotationAlpha );

		// With the root pinned, a goal out of reach would pull with extreme force: keep it within the chain's length
		if ( PicassoIkMath.NearlyZero( solverRoot.Body.InvMass ) && !allowStretch )
			PositionFinal = solverRoot.Position + PicassoIkMath.ClampLength( PositionFinal - solverRoot.Position, DistanceToSolveRootAlongBones() );

		Pin.SetGoal( PositionFinal, Settings.StrengthAlpha );
		DistToChainRootInInputPose = DistanceToChainRoot();

		if ( ChainRootBody is null ) return;
		DistancesFromEffector.Clear();
		DistToChainRootAlongBones = 0f;
		var bone = Bone;
		while ( true )
		{
			DistancesFromEffector.Add( DistToChainRootAlongBones );
			if ( bone is null || (bone.Body is not null && bone.Body.Bone.Index == ChainRootBody.Bone.Index) ) break;
			DistToChainRootAlongBones += bone.Length;
			bone = bone.Parent;
		}
	}

	float DistanceToChainRoot()
	{
		if ( ChainRootBody is null ) return 0f;
		var parentEffector = ChainRootBody.Effector;
		var at = parentEffector is not null ? parentEffector.PositionOrig : ChainRootBody.Position;
		return (at - Bone.Position).Length;
	}

	float DistanceToSolveRootAlongBones()
	{
		var current = Bone;
		var total = 0f;
		while ( !current.IsSolverRoot )
		{
			total += current.Length;
			current = current.Parent;
		}
		return total;
	}

	/// <summary>Pre-turns the chain's bones towards their preferred angles as much as the chain is squashed.</summary>
	public void ApplyPreferredAngles()
	{
		if ( ChainRootBody is null || DistToChainRootInInputPose <= PicassoIkMath.SmallNumber ) return;

		var parentEffector = ChainRootBody.Effector;
		var subRoot = parentEffector is not null ? parentEffector.PositionFinal : ChainRootBody.Position;
		var now = (subRoot - PositionFinal).Length;
		if ( now >= DistToChainRootInInputPose ) return;

		var squash = PicassoIkMath.CircularEaseOut( (DistToChainRootInInputPose - now) / DistToChainRootInInputPose );
		if ( PicassoIkMath.NearlyZero( squash ) ) return;

		var parent = Bone.Parent;
		while ( parent is not null && parent.IsSolved )
		{
			var body = parent.Body;
			if ( body.J.UsePreferredAngles ) TurnTowardsPreferred( body, squash );
			if ( parent.Index == ChainRootBody.Bone.Index ) return;
			parent = parent.Parent;
		}
	}

	static void TurnTowardsPreferred( PicassoIkBody body, float squash )
	{
		var parent = body.ParentBody;
		var local = parent is not null ? parent.Rotation.Inverse * body.Rotation : body.Rotation;
		var initial = parent is not null ? parent.InitialRotation.Inverse * body.InitialRotation : body.InitialRotation;
		var fromInput = (local * initial.Inverse).Angles();
		var wanted = body.J.PreferredAngles;
		var delta = new Angles( Delta( wanted.pitch * squash, fromInput.pitch ), Delta( wanted.yaw * squash, fromInput.yaw ), Delta( wanted.roll * squash, fromInput.roll ) );
		body.Rotation = PicassoIkMath.Normalize( body.Rotation * Rotation.From( delta ) );
	}

	// Only bends further: nothing for an unset angle or a bone bent past it already
	static float Delta( float preferred, float input )
	{
		if ( MathF.Abs( preferred ) <= PicassoIkMath.SmallNumber ) return 0f;
		return MathF.Abs( preferred ) > MathF.Abs( input ) ? preferred - input : 0f;
	}
}
