/// <summary>
/// Holds a child body to its parent at the child bone's joint and keeps the child's rotation limits (Unreal PBIK's
/// FJointConstraint). Limits are the child's angles relative to the parent from the input pose, about the child's
/// reference-pose axes.
/// </summary>
public sealed class PicassoIkJoint
{
	// Limited axes with less range than this (degrees) count as locked
	const float LockThreshold = 2f;

	PicassoIkBody _a;
	PicassoIkBody _b;
	Vector3 _pinA;
	Vector3 _pinB;
	Vector3 _xOrig;
	Vector3 _yOrig;
	Vector3 _zOrig;
	Vector3 _xA;
	Vector3 _yA;
	Vector3 _zA;
	Vector3 _xB;
	Vector3 _yB;
	Vector3 _zB;
	Vector3 _zBOnX;
	Vector3 _zBOnY;
	Vector3 _yBOnZ;
	float _angleX;
	float _angleY;
	float _angleZ;
	bool _final;

	public PicassoIkJoint( PicassoIkBody a, PicassoIkBody b )
	{
		_a = a;
		_b = b;
		UpdateFromInputs();
		_xOrig = b.InitialRotation * new Vector3( 1f, 0f, 0f );
		_yOrig = b.InitialRotation * new Vector3( 0f, 1f, 0f );
		_zOrig = b.InitialRotation * new Vector3( 0f, 0f, 1f );
	}

	public void Solve( PicassoIkSolverSettings settings )
	{
		if ( _a.IsLockedBySubSolve && _b.IsLockedBySubSolve ) return;
		var w = _a.InvMass + _b.InvMass;
		if ( PicassoIkMath.NearlyZero( w ) ) return;

		var offsetA = _a.Rotation * _pinA;
		var offsetB = _b.Rotation * _pinB;
		var correction = _b.Position + offsetB - (_a.Position + offsetA);
		var length = correction.Length;
		var direction = length > PicassoIkMath.SmallNumber ? correction * (1f / length) : Vector3.Zero;
		var correct = direction * (length / w);
		var correctA = correct * _a.InvMass;
		var correctB = correct * -_b.InvMass;

		// Turn both by the correction pushing at the joint, keep the limits, then move them
		_a.ApplyPushToRotateBody( correctA, offsetA );
		_b.ApplyPushToRotateBody( correctB, offsetB );
		UpdateJointLimits();
		_a.ApplyPositionDelta( correctA );
		_b.ApplyPositionDelta( correctB );
		_a.Rotation = PicassoIkMath.Normalize( _a.Rotation );
		_b.Rotation = PicassoIkMath.Normalize( _b.Rotation );
	}

	/// <summary>Pulls the child back towards its joint by <paramref name="percent"/> of the gap.</summary>
	public void RemoveStretch( float percent )
	{
		var onA = _a.Position + _a.Rotation * _pinA;
		var onB = _b.Position + _b.Rotation * _pinB;
		_b.Position -= (onB - onA) * percent;
	}

	/// <summary>Keeps the rotation limits exactly, after the last iteration.</summary>
	public void FinalPass()
	{
		if ( _b.IsLockedBySubSolve ) return;
		_final = true;
		UpdateJointLimits();
		_final = false;
	}

	public void UpdateFromInputs()
	{
		var pin = _b.Bone.Position;
		_pinA = _a.Rotation.Inverse * (pin - _a.Position);
		_pinB = _b.Rotation.Inverse * (pin - _b.Position);
	}

	void Correct( Rotation delta )
	{
		_a.ApplyRotationDelta( PicassoIkMath.Scale( delta, 1f - _a.J.RotationStiffness ) );
		_b.ApplyRotationDelta( PicassoIkMath.Scale( delta, -(1f - _b.J.RotationStiffness) ) );
	}

	void UpdateJointLimits()
	{
		var j = _b.J;
		if ( j.X == PicassoIkLimit.Free && j.Y == PicassoIkLimit.Free && j.Z == PicassoIkLimit.Free ) return;

		if ( j.MaxX < j.MinX ) j.MaxX = j.MinX + 1f;
		if ( j.MaxY < j.MinY ) j.MaxY = j.MinY + 1f;
		if ( j.MaxZ < j.MinZ ) j.MaxZ = j.MinZ + 1f;
		var lockX = j.X == PicassoIkLimit.Locked || (j.X == PicassoIkLimit.Limited && j.MaxX - j.MinX < LockThreshold);
		var lockY = j.Y == PicassoIkLimit.Locked || (j.Y == PicassoIkLimit.Limited && j.MaxY - j.MinY < LockThreshold);
		var lockZ = j.Z == PicassoIkLimit.Locked || (j.Z == PicassoIkLimit.Limited && j.MaxZ - j.MinZ < LockThreshold);

		// Locked on all three: the bone keeps its input rotation under its parent
		if ( lockX && lockY && lockZ )
		{
			var orig = _a.InitialRotation * _b.InitialRotation.Inverse;
			var current = _a.Rotation * _b.Rotation.Inverse;
			var delta = orig * current.Inverse;
			if ( _final )
			{
				_b.Rotation = delta.Inverse * _b.Rotation;
				return;
			}
			Correct( new Rotation( delta.x, delta.y, delta.z, 0f ) );
			return;
		}

		// Locked on two: a hinge about the third
		if ( !lockX && lockY && lockZ )
		{
			Axes( true, false, false );
			Align( _xA, _xB );
		}
		else if ( lockX && !lockY && lockZ )
		{
			Axes( false, true, false );
			Align( _yA, _yB );
		}
		else if ( lockX && lockY && !lockZ )
		{
			Axes( false, false, true );
			Align( _zA, _zB );
		}

		var limitX = j.X == PicassoIkLimit.Limited && !lockX;
		var limitY = j.Y == PicassoIkLimit.Limited && !lockY;
		var limitZ = j.Z == PicassoIkLimit.Limited && !lockZ;
		if ( limitX || limitY || limitZ ) Decompose();
		if ( limitX ) WithinLimits( j.MinX, j.MaxX, _angleX, _xA, _zBOnX, _zA );
		if ( limitY ) WithinLimits( j.MinY, j.MaxY, _angleY, _yA * -1f, _zBOnY, _zA );
		if ( limitZ ) WithinLimits( j.MinZ, j.MaxZ, _angleZ, _zA, _yBOnZ, _yA );
	}

	void Align( Vector3 axisA, Vector3 axisB )
	{
		if ( _final )
		{
			_b.Rotation = PicassoIkMath.BetweenVectors( axisB, axisA ) * _b.Rotation;
			return;
		}
		var cross = Vector3.Cross( axisA, axisB );
		var magnitude = cross.Length;
		var axis = magnitude > PicassoIkMath.SmallNumber ? cross * (1f / magnitude) : Vector3.Zero;
		var inverseMass = Vector3.Dot( axis, axis );
		if ( inverseMass < PicassoIkMath.KindaSmallNumber ) return;
		Correct( PicassoIkMath.Pure( axis * (magnitude / inverseMass) ) );
	}

	void WithinLimits( float min, float max, float angle, Vector3 axis, Vector3 current, Vector3 reference )
	{
		var belowMin = angle < min;
		if ( !belowMin && angle <= max ) return;
		var target = PicassoIkMath.AxisAngle( axis, PicassoIkMath.Radians( belowMin ? min : max ) );
		Align( target * reference, current );
	}

	void Axes( bool x, bool y, bool z )
	{
		var turnA = _a.Rotation * _a.InitialRotation.Inverse;
		var turnB = _b.Rotation * _b.InitialRotation.Inverse;
		if ( x )
		{
			_xA = turnA * _xOrig;
			_xB = turnB * _xOrig;
		}
		if ( y )
		{
			_yA = turnA * _yOrig;
			_yB = turnB * _yOrig;
		}
		if ( z )
		{
			_zA = turnA * _zOrig;
			_zB = turnB * _zOrig;
		}
	}

	void Decompose()
	{
		Axes( true, true, true );
		_zBOnX = PicassoIkMath.SafeNormal( PicassoIkMath.PlaneProject( _zB, _xA ) );
		_zBOnY = PicassoIkMath.SafeNormal( PicassoIkMath.PlaneProject( _zB, _yA ) );
		_yBOnZ = PicassoIkMath.SafeNormal( PicassoIkMath.PlaneProject( _yB, _zA ) );
		_angleX = SignedAngle( _zA, _zBOnX, _xA );
		_angleY = -SignedAngle( _zA, _zBOnY, _yA );
		_angleZ = SignedAngle( _yA, _yBOnZ, _zA );
	}

	static float SignedAngle( Vector3 from, Vector3 to, Vector3 axis )
	{
		var angle = PicassoIkMath.Degrees( PicassoIkMath.Acos( Vector3.Dot( from, to ) ) );
		return Vector3.Dot( Vector3.Cross( from, to ), axis ) >= 0f ? angle : -angle;
	}
}
