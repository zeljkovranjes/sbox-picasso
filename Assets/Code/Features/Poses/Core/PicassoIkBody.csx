/// <summary>
/// The rigid body of one solved bone (Unreal PBIK's FRigidBody): centred between the bone and its solved children,
/// weighted by their lengths, moved by the constraints with XPBD position and rotation updates.
/// </summary>
public sealed class PicassoIkBody
{
	// Keeps a body without solved children from having no mass
	const float MinMass = 0.5f;

	public PicassoIkBone Bone;
	public PicassoIkBoneSettings J = new PicassoIkBoneSettings();
	public PicassoIkPin Pin;
	public PicassoIkEffector Effector;
	PicassoIkSolverSettings _settings = new PicassoIkSolverSettings();

	public Vector3 Position;
	public Rotation Rotation;
	public Vector3 InputPosition;
	public Rotation InitialRotation;
	public Vector3 BoneLocalPosition;
	public float InvMass;
	public float Mass;
	public bool IsLockedBySubSolve;
	public bool IsPartOfSubChain;
	/// <summary>Bones up to the solver root; bodies are solved deepest first.</summary>
	public int NumBonesToRoot;

	public PicassoIkBody( PicassoIkBone bone )
	{
		Bone = bone;
	}

	public void Initialize( PicassoIkBone solverRoot )
	{
		UpdateTransformAndMassFromBones();
		NumBonesToRoot = 0;
		var parent = Bone;
		while ( parent is not null && parent.Index != solverRoot.Index )
		{
			NumBonesToRoot++;
			parent = parent.Parent;
		}
	}

	public void UpdateFromInputs( PicassoIkSolverSettings settings )
	{
		UpdateTransformAndMassFromBones();
		InvMass = 1f / MathF.Max( MinMass, Mass * settings.MassMultiplier * PicassoIkMath.GlobalUnits );
		_settings = settings;
	}

	public void UpdateTransformAndMassFromBones()
	{
		var centroid = Bone.Position;
		Mass = 0f;
		foreach ( var child in Bone.Children )
		{
			centroid += child.Position;
			Mass += (Bone.Position - child.Position).Length;
		}
		centroid *= 1f / (Bone.Children.Count + 1f);
		Position = centroid;
		InputPosition = centroid;
		Rotation = Bone.Rotation;
		InitialRotation = Bone.Rotation;
		BoneLocalPosition = Bone.Rotation.Inverse * (Bone.Position - centroid);
	}

	public PicassoIkBody ParentBody => Bone.Parent is null ? null : Bone.Parent.Body;

	public bool IsPositionLocked => IsLockedBySubSolve || InvMass <= PicassoIkMath.SmallNumber || PicassoIkMath.NearlyEqual( J.PositionStiffness, 1f );

	public bool IsRotationLocked => IsLockedBySubSolve || InvMass <= PicassoIkMath.SmallNumber || PicassoIkMath.NearlyEqual( J.RotationStiffness, 1f );

	/// <summary>Turns the body as a push at <paramref name="offset"/> from its centre would (XPBD rigid bodies, eq. 8).</summary>
	public void ApplyPushToRotateBody( Vector3 push, Vector3 offset )
	{
		if ( IsRotationLocked ) return;
		var lambda = InvMass * (1f - J.RotationStiffness) * _settings.OverRelaxation;
		var omega = Vector3.Cross( offset, push ) * lambda;
		ApplyRotationDelta( PicassoIkMath.Pure( omega ) );
	}

	public void ApplyPositionDelta( Vector3 delta )
	{
		if ( IsPositionLocked ) return;
		Position += delta * ((1f - J.PositionStiffness) * _settings.OverRelaxation);
	}

	/// <summary>Adds an infinitesimal rotation, clamped to the most per iteration; left unnormalised.</summary>
	public void ApplyRotationDelta( Rotation delta )
	{
		if ( IsRotationLocked ) return;
		var most = PicassoIkMath.Radians( _settings.MaxAngle );
		var phi = PicassoIkMath.Size( delta );
		if ( phi > most ) delta = PicassoIkMath.Scale( delta, most / phi );
		Rotation = PicassoIkMath.Add( Rotation, PicassoIkMath.Scale( delta * Rotation, 0.5f ) );
	}
}
