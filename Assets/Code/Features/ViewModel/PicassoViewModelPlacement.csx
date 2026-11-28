/// <summary>
/// Moves the view model where your settings put it, once a frame, after the game has placed it (the camera stage)
/// and before it renders: from the game's own placement, in the camera's frame — your bob (when it replaces the
/// game's), lag behind turns, tilt, size, field of view, then offset — written back in one transform. The game places
/// it again from scratch next frame, so nothing builds up. On the menu's stage the same placement is put round your
/// eyes on the stage in place of the camera (see <see cref="PicassoViewModelStage"/>). Allocation-free.
/// </summary>
public sealed class PicassoViewModelPlacement
{
	PicassoViewModelStride _stride = new PicassoViewModelStride();
	Rotation _trail = Rotation.Identity;
	bool _trailing;
	GameObject _trailFor;

	/// <summary>Walks the bob on at <paramref name="speed"/> (inches a second along the ground). Once a frame.</summary>
	public void Walk( float speed ) => _stride.Step( speed, Time.Delta );

	/// <summary>
	/// Places <paramref name="view"/>, which the game placed for <paramref name="camera"/>, as <paramref name="settings"/>
	/// say, round an eye at <paramref name="eyeAt"/> looking along <paramref name="eye"/> (the camera's own in play; your
	/// eyes on the menu's stage, where <paramref name="always"/> moves it there even with nothing else to change). Tilt
	/// and size turn and shrink it round the middle of <paramref name="weapon"/> (its renderer; null: round the eye).
	/// </summary>
	public void Place( GameObject view, CameraComponent camera, Vector3 eyeAt, Rotation eye, bool always, SkinnedModelRenderer weapon, PicassoViewModelSettings settings, float gameFov, bool ownBob, PicassoViewModelFeelSettings feel )
	{
		if ( settings.Lag <= 0f ) _trailing = false;
		if ( !always && !ownBob && !settings.Places() ) return;

		// In the camera's frame (Transform.ToLocal / ToWorld take their argument by reference: out of a script's reach)
		var placed = view.WorldTransform;
		var back = camera.WorldRotation.Inverse;
		var position = back * (placed.Position - camera.WorldPosition);
		var rotation = back * placed.Rotation;
		var scale = placed.Scale;

		// The weapon's middle, from the view model's origin in its own turn: turning or sizing round the eye would only
		// slide it across the screen (seen from the eye, a model scaled round the eye looks the same)
		var toMiddle = Vector3.Zero;
		if ( weapon is not null && weapon.IsValid() && weapon.Model is not null )
		{
			var drawn = weapon.WorldTransform;
			var middle = drawn.Position + drawn.Rotation * (weapon.Model.Bounds.Center * drawn.Scale);
			toMiddle = placed.Rotation.Inverse * (middle - placed.Position);
		}

		// Your bob in place of the game's, as the game works it out, times your amount
		if ( ownBob && settings.Bob > 0f )
		{
			var rise = _stride.Vertical * settings.Bob;
			var side = _stride.Lateral * settings.Bob;
			var up = eye.Inverse * Vector3.Up;
			position += (Vector3.Forward + up) * (rise * feel.BobRise);
			position += Vector3.Right * (side * feel.BobSide);
			rotation = Rotation.From( -rise * feel.BobTilt, -side * feel.BobTilt * 0.75f, rise * feel.BobTilt * 1.25f ) * rotation;
		}

		// Lag: it trails the way you were facing, catching up
		if ( settings.Lag > 0f )
		{
			if ( !_trailing || _trailFor != view )
			{
				_trail = eye;
				_trailFor = view;
				_trailing = true;
			}
			_trail = Rotation.Slerp( _trail, eye, PicassoViewModelStride.Follow( settings.Lag, Time.Delta, feel.LagRate ), true );
			var behind = eye.Inverse * _trail;
			rotation = behind * rotation;
			position = behind * position;
		}

		if ( settings.Pitch != 0f || settings.Yaw != 0f || settings.Roll != 0f )
		{
			var turn = Rotation.From( settings.Pitch, settings.Yaw, settings.Roll );
			var middle = position + rotation * toMiddle;
			position = middle + turn * (position - middle);
			rotation = turn * rotation;
		}

		if ( settings.Scale != 1f )
		{
			var middle = position + rotation * toMiddle;
			position = middle + (position - middle) * settings.Scale;
			scale *= settings.Scale;
		}

		// The game stretches it along the view to frame it at its own field of view: stretch it to yours instead
		if ( settings.Fov != 0f && gameFov > 0f )
		{
			var stretch = MathF.Tan( settings.Fov * MathF.PI / 360f ) / MathF.Tan( gameFov * MathF.PI / 360f );
			position = position.WithX( position.x * stretch );
			scale = scale.WithX( scale.x * stretch );
		}

		position += new Vector3( settings.Forward, settings.Left, settings.Up );
		view.WorldTransform = new Transform( eyeAt + eye * position, eye * rotation, scale );
	}
}
