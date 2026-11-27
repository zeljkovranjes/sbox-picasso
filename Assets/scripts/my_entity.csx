/// <summary>
/// A basic component for a Sandbox Entity that follows the nearest player (rolling around like a ball)
/// </summary>
public class MyEntity : Component
{
	[Property] public float Speed { get; set; } = 70f;

	Rigidbody _body;
	PlayerController _targetPlayer;
	float _nextCheck;

	protected override void OnStart()
	{
		_body = GetComponent<Rigidbody>();
	}

	protected override void OnFixedUpdate()
	{
		if ( _body is null ) return;

		// Once a second, find the closest player
		if ( Time.Now >= _nextCheck )
		{
			_nextCheck = Time.Now + 1f;
			_targetPlayer = null;
			float best = float.MaxValue;
			foreach ( var player in Scene.GetAllComponents<PlayerController>() )
			{
				float d = player.WorldPosition.DistanceSquared( _body.WorldPosition );
				if ( d < best )
				{
					best = d;
					_targetPlayer = player;
				}
			}
		}

		if ( _targetPlayer is null || !_targetPlayer.IsValid ) return;

		var distance = _targetPlayer.WorldPosition - _body.WorldPosition;
		if ( distance.Length < 256f ) return;

		// Move towards the target at our set speed
		_body.Velocity = distance.Normal * Speed;

		// Rotate like a ball in the direction we're moving
		_body.AngularVelocity = new Vector3( distance.Normal.Dot( Vector3.Right ), 0f, distance.Normal.Dot( Vector3.Up ) ) * Speed * 0.25f;
	}
}
