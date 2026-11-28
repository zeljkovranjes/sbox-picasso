/// <summary>
/// The pose editor's full body IK: a port of the owner's Bullshido position based solver (itself Unreal's FPBIKSolver
/// in C#). Bones between the solver root and the effectors become rigid bodies joined at their joints; effectors pin
/// their bones to goals; XPBD iterations pull the bodies into a pose. Model space, s&amp;box units (Z up).
/// Add bones (parents first) and effectors, <see cref="Initialize"/>, then per solve set each bone's input and each
/// effector's goal, <see cref="Solve"/>, and read the bones back. A solve allocates nothing once initialised.
/// Engine-free.
/// </summary>
public sealed class PicassoIkSolver
{
	const int MostPolarIterations = 50;

	PicassoIkBone _root;
	List<PicassoIkBone> _bones = new List<PicassoIkBone>();
	List<PicassoIkBody> _bodies = new List<PicassoIkBody>();
	List<PicassoIkPin> _pins = new List<PicassoIkPin>();
	List<PicassoIkJoint> _joints = new List<PicassoIkJoint>();
	List<PicassoIkEffector> _effectors = new List<PicassoIkEffector>();
	bool _hasSubChains;
	bool _ready;
	Vector3[] _initialPoints = new Vector3[0];
	Vector3[] _currentPoints = new Vector3[0];
	Vector3 _initialCentroid;
	Vector3 _currentCentroid;

	/// <summary>Why the last <see cref="Initialize"/> failed, or "".</summary>
	public string InitializeError { get; private set; } = "";

	public bool IsReady => _ready;

	public int BoneCount => _bones.Count;

	public int EffectorCount => _effectors.Count;

	// ---- Setup

	/// <summary>Adds a bone with its reference transform (model space); parents before children. Returns its index.</summary>
	public int AddBone( string name, int parentIndex, Vector3 position, Rotation rotation, bool isSolverRoot )
	{
		_bones.Add( new PicassoIkBone( _bones.Count, name, parentIndex, position, rotation, isSolverRoot ) );
		return _bones.Count - 1;
	}

	/// <summary>Adds an effector on the first bone named <paramref name="boneName"/>; its index, or -1 for no such bone.</summary>
	public int AddEffector( string boneName )
	{
		foreach ( var bone in _bones )
		{
			if ( bone.Name != boneName ) continue;
			_effectors.Add( new PicassoIkEffector( bone ) );
			bone.EffectorIndex = _effectors.Count - 1;
			return bone.EffectorIndex;
		}
		return -1;
	}

	/// <summary>Builds bodies and constraints, once; false with <see cref="InitializeError"/> when it can't be solved.</summary>
	public bool Initialize()
	{
		if ( _ready ) return true;
		if ( !InitBones() || !InitBodies() || !InitConstraints() ) return false;
		InitializeError = "";
		_ready = true;
		return true;
	}

	/// <summary>Takes everything out, so it can be built again.</summary>
	public void Reset()
	{
		_ready = false;
		_root = null;
		_bodies.Clear();
		_bones.Clear();
		_pins.Clear();
		_joints.Clear();
		_effectors.Clear();
	}

	bool Fail( string reason )
	{
		InitializeError = reason;
		return false;
	}

	bool InitBones()
	{
		if ( _bones.Count == 0 ) return Fail( "No bones." );
		if ( _effectors.Count == 0 ) return Fail( "No effectors." );

		var roots = 0;
		foreach ( var bone in _bones )
		{
			if ( !bone.IsSolverRoot ) continue;
			_root = bone;
			roots++;
		}
		if ( _root is null ) return Fail( "No root bone." );
		if ( roots > 1 ) return Fail( "More than one root bone." );

		foreach ( var bone in _bones )
		{
			if ( bone.ParentIndex == -1 ) continue;
			if ( bone.ParentIndex < 0 || bone.ParentIndex >= _bones.Count || bone.ParentIndex >= bone.Index ) return Fail( "A bone's parent comes after it." );
			bone.Parent = _bones[bone.ParentIndex];
		}

		foreach ( var bone in _bones )
		{
			if ( bone.IsSolverRoot )
			{
				bone.IsPartOfSolvedBranch = true;
				continue;
			}
			for ( var parent = bone.Parent; parent is not null; parent = parent.Parent )
			{
				if ( !parent.IsSolverRoot ) continue;
				bone.IsPartOfSolvedBranch = true;
				break;
			}
		}

		// Every bone from an effector up to the root is solved
		foreach ( var effector in _effectors )
		{
			for ( var current = effector.Bone; current is not null; current = current.Parent )
			{
				current.IsSolved = true;
				if ( current.IsSolverRoot ) break;
			}
		}

		foreach ( var bone in _bones )
			if ( bone.IsSolved && bone.Parent is not null ) bone.Parent.Children.Add( bone );

		foreach ( var bone in _bones )
			bone.IsSubRoot = bone.Children.Count > 1 || bone.IsSolverRoot || bone.EffectorIndex != -1;
		return true;
	}

	bool InitBodies()
	{
		_bodies.Clear();
		foreach ( var effector in _effectors )
		{
			var next = effector.Bone;
			while ( true )
			{
				var bodyBone = next.IsSolverRoot ? next : next.Parent;
				if ( bodyBone is null ) return Fail( "An effector isn't on or below the root bone." );
				AddBody( bodyBone );
				next = bodyBone;
				if ( next.Index == _root.Index ) break;
			}
		}

		foreach ( var body in _bodies ) body.Initialize( _root );

		// Leaf to root: deepest first (stable)
		var sorted = new List<PicassoIkBody>();
		foreach ( var body in _bodies )
		{
			var at = 0;
			while ( at < sorted.Count && sorted[at].NumBonesToRoot >= body.NumBonesToRoot ) at++;
			sorted.Insert( at, body );
		}
		_bodies = sorted;
		foreach ( var body in _bodies ) body.Bone.Body = body;
		return true;
	}

	void AddBody( PicassoIkBone bone )
	{
		foreach ( var body in _bodies )
			if ( body.Bone.Index == bone.Index ) return;
		_bodies.Add( new PicassoIkBody( bone ) );
	}

	bool InitConstraints()
	{
		_pins.Clear();
		_joints.Clear();
		// Pins first: their pull is what the joints then resolve
		foreach ( var effector in _effectors )
		{
			var bodyBone = effector.Bone.IsSolverRoot ? effector.Bone : effector.Bone.Parent;
			if ( bodyBone is null ) return Fail( "An effector's bone has no parent." );
			var body = bodyBone.Body;
			var pin = new PicassoIkPin( body, effector.Bone );
			effector.Pin = pin;
			body.Effector = effector;
			body.Pin = pin;
			_pins.Add( pin );
		}
		// Then every body joined to its parent, leaf to root
		foreach ( var body in _bodies )
		{
			var parent = body.ParentBody;
			if ( parent is not null ) _joints.Add( new PicassoIkJoint( parent, body ) );
		}

		UpdateEffectorDepths( true );
		_initialPoints = new Vector3[_effectors.Count];
		_currentPoints = new Vector3[_effectors.Count];
		return true;
	}

	void UpdateEffectorDepths( bool force )
	{
		var dirty = false;
		_hasSubChains = false;
		foreach ( var effector in _effectors )
		{
			if ( force || effector.ChainDepthInitializedWith != effector.Settings.ChainDepth ) dirty = true;
			if ( effector.Settings.ChainDepth > 0 ) _hasSubChains = true;
		}
		if ( !dirty ) return;

		foreach ( var body in _bodies )
		{
			body.IsPartOfSubChain = false;
			body.IsLockedBySubSolve = false;
		}
		foreach ( var effector in _effectors ) effector.UpdateChainStates();
	}

	// ---- Inputs and outputs

	/// <summary>Sets a bone's input for the next solve (model space).</summary>
	public void SetBone( int index, Vector3 position, Rotation rotation )
	{
		var bone = _bones[index];
		bone.Position = position;
		bone.Rotation = rotation;
	}

	public Vector3 BonePosition( int index ) => _bones[index].Position;

	public Rotation BoneRotation( int index ) => _bones[index].Rotation;

	public string BoneName( int index ) => _bones[index].Name;

	/// <summary>The solver index of the first bone named <paramref name="name"/>, or -1.</summary>
	public int BoneIndex( string name )
	{
		for ( int i = 0; i < _bones.Count; i++ )
			if ( _bones[i].Name == name ) return i;
		return -1;
	}

	/// <summary>The live settings of a solved bone; null for a bone outside the solve or before <see cref="Initialize"/>.</summary>
	public PicassoIkBoneSettings BoneSettings( int index )
	{
		if ( !_ready || index < 0 || index >= _bones.Count ) return null;
		var body = _bones[index].Body;
		return body is null ? null : body.J;
	}

	/// <summary>Sets an effector's goal (model space) and settings (copied) for the next solve.</summary>
	public void SetGoal( int index, Vector3 position, Rotation rotation, PicassoIkEffectorSettings settings )
	{
		_effectors[index].SetGoal( position, rotation, settings );
	}

	// ---- Solving

	/// <summary>Solves from the bones' inputs and the effectors' goals (initialising first; nothing if that fails).</summary>
	public void Solve( PicassoIkSolverSettings settings )
	{
		if ( !Initialize() ) return;

		foreach ( var bone in _bones ) bone.UpdateFromInputs();
		foreach ( var body in _bodies ) body.UpdateFromInputs( settings );
		if ( settings.RootMode == PicassoIkRootMode.PinToInput ) _root.Body.InvMass = 0f;

		UpdateEffectorDepths( false );
		foreach ( var effector in _effectors ) effector.UpdateFromInputs( _root, settings.AllowStretch );
		foreach ( var pin in _pins ) pin.UpdateFromInputs();
		foreach ( var joint in _joints ) joint.UpdateFromInputs();

		// Gross motion first gives the constraints a better start
		PrePull( settings );
		PreferredAngles();
		PullChains( settings.GlobalPullChainAlpha );
		SolveConstraints( settings );
		BonesFromBodies();
	}

	void BonesFromBodies()
	{
		// Root to leaf, so parents are done first
		foreach ( var bone in _bones )
		{
			if ( !bone.IsPartOfSolvedBranch ) continue;
			// Unsolved children of solved bones follow their parent rigidly
			if ( !bone.IsSolved && bone.Parent is not null )
			{
				bone.Position = bone.Parent.Position + bone.Parent.Rotation * bone.LocalPositionFromInput;
				bone.Rotation = bone.Parent.Rotation * bone.LocalRotationFromInput;
				continue;
			}
			if ( bone.Body is not null )
			{
				bone.Position = bone.Body.Position + bone.Body.Rotation * bone.Body.BoneLocalPosition;
				bone.Rotation = bone.Body.Rotation;
			}
			if ( bone.EffectorIndex != -1 ) EffectorToBone( bone, _effectors[bone.EffectorIndex] );
		}
	}

	static void EffectorToBone( PicassoIkBone bone, PicassoIkEffector effector )
	{
		// A leaf effector snaps back to its place on its parent; one between others stays where it was solved
		if ( bone.Body is null )
			bone.Position = bone.Parent is not null ? bone.Parent.Position + bone.Parent.Rotation * bone.LocalPositionFromInput : effector.PositionFinal;

		if ( PicassoIkMath.NearlyEqual( effector.Settings.PinRotation, 1f ) )
		{
			bone.Rotation = effector.RotationFinal;
			return;
		}
		var without = bone.Parent is not null ? bone.Parent.Rotation * bone.LocalRotationFromInput : bone.Rotation;
		var amount = Math.Clamp( effector.Settings.PinRotation, 0f, 1f );
		bone.Rotation = PicassoIkMath.Normalize( PicassoIkMath.FastLerp( without, effector.RotationFinal, amount ) );
	}

	// Moves and turns every body with the root by the best fit of the effectors' motion
	void PrePull( PicassoIkSolverSettings settings )
	{
		if ( settings.RootMode != PicassoIkRootMode.PrePull ) return;

		for ( int i = 0; i < _effectors.Count; i++ )
		{
			_initialPoints[i] = _effectors[i].PositionOrig;
			_currentPoints[i] = _effectors[i].PositionFinal;
		}
		var turn = RotationFromDeformedPoints();
		var move = _currentCentroid - _initialCentroid;
		move = new Vector3( move.x * settings.PrePullPositionX, move.y * settings.PrePullPositionY, move.z * settings.PrePullPositionZ ) * settings.PrePullPositionAlpha;

		var finalTurn = Rotation.Identity;
		if ( settings.PrePullRotationAlpha > PicassoIkMath.SmallNumber )
		{
			var angles = turn.Angles();
			var scaled = Rotation.From( new Angles( angles.pitch * settings.PrePullRotationY, angles.yaw * settings.PrePullRotationZ, angles.roll * settings.PrePullRotationX ) );
			finalTurn = PicassoIkMath.Normalize( PicassoIkMath.FastLerp( Rotation.Identity, scaled, settings.PrePullRotationAlpha ) );
		}

		var rootBody = _root.Body;
		var rootPosition = rootBody.Position;
		var rootInverse = rootBody.Rotation.Inverse;
		var newRootPosition = rootPosition + move;
		var newRootRotation = finalTurn * rootBody.Rotation;
		foreach ( var body in _bodies )
		{
			var local = rootInverse * (body.Position - rootPosition);
			var localRotation = rootInverse * body.Rotation;
			body.Position = newRootPosition + newRootRotation * local;
			body.Rotation = newRootRotation * localRotation;
		}
	}

	// Turns and stretches each effector's chain as a whole towards its goal
	void PullChains( float globalAlpha )
	{
		if ( PicassoIkMath.NearlyZero( globalAlpha ) ) return;

		foreach ( var effector in _effectors )
		{
			if ( effector.ChainRootBody is null || effector.DistToChainRootAlongBones < PicassoIkMath.SmallNumber || effector.Settings.PullChainAlpha < PicassoIkMath.SmallNumber ) continue;

			var rootBody = effector.ChainRootBody;
			var start = rootBody.Position + rootBody.Rotation * rootBody.BoneLocalPosition;
			if ( rootBody.Effector is not null ) start += rootBody.Effector.PositionFinal - rootBody.Effector.PositionOrig;

			var nowVector = effector.Pin.CurrentPinPoint() - start;
			var nowLength = nowVector.Length;
			var nowDirection = nowLength > PicassoIkMath.SmallNumber ? nowVector * (1f / nowLength) : Vector3.Zero;
			var newVector = effector.PositionFinal - start;
			var newLength = newVector.Length;
			var newDirection = newLength > PicassoIkMath.SmallNumber ? newVector * (1f / newLength) : Vector3.Zero;

			var alpha = effector.Settings.PullChainAlpha * effector.Settings.StrengthAlpha * globalAlpha;
			var turn = PicassoIkMath.Normalize( PicassoIkMath.FastLerp( Rotation.Identity, PicassoIkMath.Between( nowDirection, newDirection ), alpha ) );
			var stretch = newDirection * ((newLength - nowLength) * alpha);

			var bone = effector.Bone.Parent;
			var chainIndex = 0;
			var inverseLength = 1f / effector.DistToChainRootAlongBones;
			while ( bone is not null )
			{
				var body = bone.Body;
				if ( !body.IsPositionLocked )
				{
					body.Position = start + turn * (body.Position - start);
					// Stretched as far along the chain from its root as it is
					var strength = 1f - effector.DistancesFromEffector[chainIndex] * inverseLength;
					body.Position += stretch * strength;
				}
				if ( !body.IsRotationLocked ) body.Rotation = turn * body.Rotation;
				if ( body.Bone.Index == rootBody.Bone.Index ) break;
				bone = bone.Parent;
				chainIndex++;
			}
		}
	}

	void PreferredAngles()
	{
		foreach ( var effector in _effectors ) effector.ApplyPreferredAngles();
		// Closing the joints the preferred angles opened keeps the first iteration from being biased by that stretch
		for ( int i = _joints.Count - 1; i >= 0; i-- ) _joints[i].RemoveStretch( 1f );
	}

	void SolveConstraints( PicassoIkSolverSettings settings )
	{
		// Sub-chains first, with every body outside them locked
		if ( _hasSubChains && settings.SubIterations > 0 )
		{
			foreach ( var body in _bodies ) body.IsLockedBySubSolve = !body.IsPartOfSubChain;
			for ( int i = 0; i < settings.SubIterations; i++ ) Pass( settings, i, settings.SubIterations );
			foreach ( var body in _bodies ) body.IsLockedBySubSolve = false;
		}
		for ( int i = 0; i < settings.Iterations; i++ ) Pass( settings, i, settings.Iterations );
	}

	void Pass( PicassoIkSolverSettings settings, int iteration, int iterations )
	{
		foreach ( var pin in _pins ) pin.Solve( settings );
		foreach ( var joint in _joints ) joint.Solve( settings );

		// Root to leaf, as exact limits need
		if ( iteration == iterations - 1 )
			for ( int i = _joints.Count - 1; i >= 0; i-- ) _joints[i].FinalPass();

		if ( settings.AllowStretch ) return;
		var amount = MathF.Min( 1f, (iteration + 1) / (iterations / 2f) );
		for ( int i = _joints.Count - 1; i >= 0; i-- ) _joints[i].RemoveStretch( amount );
	}

	// The best-fit rotation taking the initial effector points to the current ones (shape matching, then the rotation
	// part extracted iteratively); sets the centroids. Identity with fewer than two points.
	Rotation RotationFromDeformedPoints()
	{
		var count = _initialPoints.Length;
		_initialCentroid = Vector3.Zero;
		_currentCentroid = Vector3.Zero;
		for ( int i = 0; i < count; i++ )
		{
			_initialCentroid += _initialPoints[i];
			_currentCentroid += _currentPoints[i];
		}
		if ( count == 0 ) return Rotation.Identity;
		_initialCentroid *= 1f / count;
		_currentCentroid *= 1f / count;
		if ( count <= 1 ) return Rotation.Identity;

		var dx = Vector3.Zero;
		var dy = Vector3.Zero;
		var dz = Vector3.Zero;
		for ( int i = 0; i < count; i++ )
		{
			var p = PicassoIkMath.SafeNormal( _initialPoints[i] - _initialCentroid );
			var q = PicassoIkMath.SafeNormal( _currentPoints[i] - _currentCentroid );
			dx += q * p.x;
			dy += q * p.y;
			dz += q * p.z;
		}

		var rotation = Rotation.Identity;
		for ( int i = 0; i < MostPolarIterations; i++ )
		{
			var c0 = rotation * new Vector3( 1f, 0f, 0f );
			var c1 = rotation * new Vector3( 0f, 1f, 0f );
			var c2 = rotation * new Vector3( 0f, 0f, 1f );
			var omega = Vector3.Cross( c0, dx ) + Vector3.Cross( c1, dy ) + Vector3.Cross( c2, dz );
			omega *= 1f / (MathF.Abs( Vector3.Dot( c0, dx ) + Vector3.Dot( c1, dy ) + Vector3.Dot( c2, dz ) ) + PicassoIkMath.SmallNumber);
			var w = omega.Length;
			if ( w < PicassoIkMath.SmallNumber ) break;
			rotation = PicassoIkMath.Normalize( PicassoIkMath.AxisAngle( omega * (1f / w), w ) * rotation );
		}
		return rotation;
	}
}
