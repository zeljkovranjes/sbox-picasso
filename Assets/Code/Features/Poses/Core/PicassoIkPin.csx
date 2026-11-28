/// <summary>Pulls an effector's bone, as a point on its parent's body, to the effector's goal (Unreal PBIK's FPinConstraint).</summary>
public sealed class PicassoIkPin
{
	PicassoIkBody _body;
	PicassoIkBone _pinBone;
	Vector3 _goal;
	float _alpha = 1f;
	Vector3 _pinLocal;

	public PicassoIkPin( PicassoIkBody body, PicassoIkBone pinBone )
	{
		_body = body;
		_pinBone = pinBone;
		_pinLocal = body.Rotation.Inverse * (pinBone.Position - body.Position);
		_goal = pinBone.Position;
	}

	public void Solve( PicassoIkSolverSettings settings )
	{
		if ( _alpha <= PicassoIkMath.KindaSmallNumber ) return;
		// Turn the body to line its pin point up with the goal, then move it the rest of the way
		var toPin = _body.Rotation * _pinLocal;
		var correction = (_goal - (_body.Position + toPin)) * _alpha;
		_body.ApplyPushToRotateBody( correction, toPin );
		// Without the position stiffness: a pin has to pull its body exactly to converge
		toPin = _body.Rotation * _pinLocal;
		correction = (_goal - (_body.Position + toPin)) * _alpha;
		_body.Position += correction * settings.OverRelaxation;
	}

	public void UpdateFromInputs()
	{
		_pinLocal = _body.Rotation.Inverse * (_pinBone.Position - _body.Position);
	}

	public void SetGoal( Vector3 position, float strength )
	{
		_goal = position;
		_alpha = strength;
	}

	public Vector3 CurrentPinPoint() => _body.Position + _body.Rotation * _pinLocal;
}
