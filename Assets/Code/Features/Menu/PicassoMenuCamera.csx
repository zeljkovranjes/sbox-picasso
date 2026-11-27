/// <summary>
/// Takes the game camera while the menu is open: points it at your character, hides your first-person arms, the
/// weapon's crosshair and the HUD, and stops mouse look. The weapon in your character's hands stays in view.
/// Remembers how each of those was, and puts every one back on release.
/// </summary>
public sealed class PicassoMenuCamera
{
	// Sandbox's camera tags: your weapon in first person, and your own body (hidden from your own camera in first
	// person). Your first-person arms follow ThirdPerson: Sandbox's player sets their tag from it every frame.
	const string ViewModelTag = "viewmodel";
	const string ViewerTag = "viewer";

	// A camera that excludes "ui" gets no weapon HUD (the crosshair, which turns into a red dot on your character
	// when the weapon can't fire); nothing else in the engine reads this tag
	const string WeaponHudTag = "ui";

	// The Dresser's clothing and accessories: hidden from this camera only while shaping the face, so nobody else sees
	// a change and nothing on the character has to be put back
	const string CosmeticsTag = "clothing";

	PlayerController _player;
	CameraComponent _camera;
	ScreenPanel _hud;

	bool _hadCameraControls;
	bool _hadLookControls;
	bool _hadThirdPerson;
	bool _hadViewModelHidden;
	bool _hadViewerHidden;
	bool _hadWeaponHudHidden;
	bool _hadCosmeticsHidden;
	float _hudOpacity;

	PicassoMenuOrbit _orbit = new PicassoMenuOrbit();

	/// <summary>Whether the camera is taken.</summary>
	public bool IsHeld { get; private set; }

	/// <summary>
	/// Takes the camera from the local player in <paramref name="scene"/> and starts it in front of the character, as
	/// <paramref name="settings"/> say. Does nothing without a local player.
	/// </summary>
	public void Take( Scene scene, PicassoMenuCameraSettings settings )
	{
		if ( IsHeld ) return;

		_player = scene.GetAllComponents<PlayerController>().FirstOrDefault( x => !x.IsProxy );
		_camera = scene.Camera;
		if ( !_player.IsValid() || !_camera.IsValid() ) return;

		_hadCameraControls = _player.UseCameraControls;
		_hadLookControls = _player.UseLookControls;
		_hadThirdPerson = _player.ThirdPerson;
		_player.UseCameraControls = false;
		_player.UseLookControls = false;
		_player.ThirdPerson = true;

		var tags = _camera.RenderExcludeTags;
		_hadViewModelHidden = tags.Has( ViewModelTag );
		_hadViewerHidden = tags.Has( ViewerTag );
		_hadWeaponHudHidden = tags.Has( WeaponHudTag );
		_hadCosmeticsHidden = tags.Has( CosmeticsTag );
		tags.Add( ViewModelTag );
		tags.Remove( ViewerTag );
		tags.Add( WeaponHudTag );

		_hud = scene.GetAllComponents<HudLayer>().FirstOrDefault()?.GetComponent<ScreenPanel>();
		if ( _hud.IsValid() )
		{
			_hudOpacity = _hud.Opacity;
			_hud.Opacity = 0f;
		}

		// In front of the character, turned round to look back at it
		_orbit.Target = _player.WorldPosition + Vector3.Up * settings.LookHeight;
		_orbit.Yaw = _player.EyeAngles.yaw + 180f + settings.Yaw;
		_orbit.Pitch = settings.Pitch;
		_orbit.Distance = settings.Distance;

		IsHeld = true;
	}

	/// <summary>Puts the camera, controls, tags and HUD back as they were before <see cref="Take"/>.</summary>
	public void Release()
	{
		if ( !IsHeld ) return;
		IsHeld = false;
		_flying = false;
		_hasHome = false;

		// Each part goes back on its own: a respawn or scene change can have destroyed any of them meanwhile
		if ( _player.IsValid() )
		{
			_player.UseCameraControls = _hadCameraControls;
			_player.UseLookControls = _hadLookControls;
			_player.ThirdPerson = _hadThirdPerson;
		}

		if ( _camera.IsValid() )
		{
			var tags = _camera.RenderExcludeTags;
			tags.Set( ViewModelTag, _hadViewModelHidden );
			tags.Set( ViewerTag, _hadViewerHidden );
			tags.Set( WeaponHudTag, _hadWeaponHudHidden );
			tags.Set( CosmeticsTag, _hadCosmeticsHidden );
		}

		if ( _hud.IsValid() )
			_hud.Opacity = _hudOpacity;

		_player = null;
		_camera = null;
		_hud = null;
	}

	/// <summary>The camera taken, or null.</summary>
	public CameraComponent TakenCamera => IsHeld ? _camera : null;

	/// <summary>The local player whose camera is taken, or null.</summary>
	public PlayerController TakenPlayer => IsHeld ? _player : null;

	/// <summary>Flies back to the starting view in front of your character.</summary>
	public void ResetView( PicassoMenuCameraSettings settings )
	{
		if ( !IsHeld || !_player.IsValid() ) return;
		_hasHome = false;
		Fly( _player.WorldPosition + Vector3.Up * settings.LookHeight, settings.Distance, _player.EyeAngles.yaw + 180f + settings.Yaw, settings.Pitch, settings.FlightSeconds );
	}

	/// <summary>
	/// Hides your clothing and accessories from the menu's view, or shows them as they were; for a moment's work on
	/// what they cover (the face). Release puts this back too.
	/// </summary>
	public void HideCosmetics( bool hide )
	{
		if ( !IsHeld || !_camera.IsValid() ) return;
		_camera.RenderExcludeTags.Set( CosmeticsTag, hide || _hadCosmeticsHidden );
	}

	/// <summary>Moves the camera by a middle-mouse drag of <paramref name="pixels"/>.</summary>
	public void Drag( PicassoMenuDrag drag, Vector2 pixels, PicassoMenuCameraSettings settings )
	{
		if ( !IsHeld || !_camera.IsValid() ) return;

		// Your hand on the camera ends a flight
		_flying = false;
		if ( drag == PicassoMenuDrag.Turn ) _orbit.Turn( pixels, settings.TurnSpeed );
		else if ( drag == PicassoMenuDrag.Slide ) _orbit.Slide( pixels, InchesPerPixel() );
		// Dragging up comes nearer, as in Blender
		else if ( drag == PicassoMenuDrag.Zoom ) Zoom( pixels.y / settings.ZoomDragPixels, settings );
	}

	/// <summary>Moves nearer or further by wheel notches; negative is nearer.</summary>
	public void Zoom( float notches, PicassoMenuCameraSettings settings )
	{
		_flying = false;
		_orbit.Zoom( notches, settings.ZoomStep, settings.MinDistance, settings.MaxDistance );
	}

	// A flight: the camera gliding from where it is to a part and back, over a set time on an ease-in-out curve so it
	// sets off and arrives gently. Home is where it was before the first focus.
	bool _flying;
	float _flightSeconds;
	float _flown;
	float _flightEase;
	Vector3 _fromTarget;
	float _fromDistance;
	float _fromYaw;
	float _fromPitch;
	float _fromShift;
	float _turn;
	Vector3 _goalTarget;
	float _goalDistance;
	float _goalPitch;
	bool _hasHome;
	Vector3 _homeTarget;
	float _homeDistance;
	float _homeYaw;
	float _homePitch;

	/// <summary>Whether the camera is on a part (or flying there), with home to go back to.</summary>
	public bool IsFocused => _hasHome;

	/// <summary>
	/// Flies the camera to look at <paramref name="target"/> from <paramref name="distance"/>, turned to
	/// <paramref name="yaw"/> and <paramref name="pitch"/> (degrees; NaN keeps the current one), over
	/// <paramref name="seconds"/>. The first focus remembers where the camera was, for <see cref="ClearFocus"/>.
	/// </summary>
	public void FocusOn( Vector3 target, float distance, float yaw, float pitch, float seconds )
	{
		if ( !IsHeld ) return;
		if ( !_hasHome )
		{
			_hasHome = true;
			_homeTarget = _orbit.Target;
			_homeDistance = _orbit.Distance;
			_homeYaw = _orbit.Yaw;
			_homePitch = _orbit.Pitch;
		}

		Fly( target, distance, float.IsNaN( yaw ) ? _orbit.Yaw : yaw, float.IsNaN( pitch ) ? _orbit.Pitch : pitch, seconds );
	}

	/// <summary>Flies the camera back to where it was before the first focus, over <paramref name="seconds"/>.</summary>
	public void ClearFocus( float seconds )
	{
		if ( !_hasHome ) return;
		_hasHome = false;
		if ( IsHeld ) Fly( _homeTarget, _homeDistance, _homeYaw, _homePitch, seconds );
	}

	// Starts a flight from wherever the camera is now
	void Fly( Vector3 target, float distance, float yaw, float pitch, float seconds )
	{
		_fromTarget = _orbit.Target;
		_fromDistance = _orbit.Distance;
		_fromYaw = _orbit.Yaw;
		_fromPitch = _orbit.Pitch;
		_fromShift = _shownShift;
		// The short way round
		_turn = ((yaw - _orbit.Yaw) % 360f + 540f) % 360f - 180f;
		_goalTarget = target;
		_goalDistance = distance;
		_goalPitch = pitch;
		_flightSeconds = MathF.Max( seconds, 0.01f );
		_flown = 0f;
		_flightEase = 0f;
		_flying = true;
	}

	void FlyOn()
	{
		_flown += Time.Delta;
		var t = MathF.Min( _flown / _flightSeconds, 1f );
		// Ease in and out (cubic): gentle start, gentle arrival
		_flightEase = t < 0.5f ? 4f * t * t * t : 1f - MathF.Pow( -2f * t + 2f, 3f ) * 0.5f;

		_orbit.Target = Vector3.Lerp( _fromTarget, _goalTarget, _flightEase );
		_orbit.Distance = _fromDistance + (_goalDistance - _fromDistance) * _flightEase;
		_orbit.Yaw = _fromYaw + _turn * _flightEase;
		_orbit.Pitch = _fromPitch + (_goalPitch - _fromPitch) * _flightEase;

		if ( t >= 1f ) _flying = false;
	}

	/// <summary>
	/// How far, in screen pixels, your character should sit right of the screen's middle: half the width an open page
	/// covers, so the character stands in the middle of what is left. The camera eases there.
	/// </summary>
	public float ShiftPixels { get; set; }

	// The shift the camera has eased to so far, and how fast it eases (per second) outside a flight
	float _shownShift;
	const float ShiftEasing = 12f;

	/// <summary>
	/// Puts the camera where the orbit is, flown towards a focus and eased sideways by <see cref="ShiftPixels"/>. Call
	/// every frame.
	/// </summary>
	public void Apply()
	{
		if ( !IsHeld || !_camera.IsValid() ) return;

		// During a flight the sideways shift rides the same curve, so the whole move is one glide
		if ( _flying )
		{
			FlyOn();
			_shownShift = _fromShift + (ShiftPixels - _fromShift) * _flightEase;
		}
		else _shownShift += (ShiftPixels - _shownShift) * (1f - MathF.Exp( -ShiftEasing * Time.Delta ));

		// Moving the camera left puts the character right of the middle
		_camera.WorldPosition = _orbit.Position - _orbit.Orientation.Right * (_shownShift * InchesPerPixel());
		_camera.WorldRotation = _orbit.Orientation;
	}

	// How far the world at the pivot moves for one pixel, so a slide keeps the pivot under the mouse
	float InchesPerPixel()
	{
		var halfFov = _camera.FieldOfView * 0.5f * MathF.PI / 180f;
		return 2f * _orbit.Distance * MathF.Tan( halfFov ) / Screen.Height;
	}
}
