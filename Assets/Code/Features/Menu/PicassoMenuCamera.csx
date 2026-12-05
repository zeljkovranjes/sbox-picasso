/// <summary>
/// Takes the game camera while the menu is open: points it at your character, hides your first-person arms and the
/// weapon's crosshair, and stops mouse look (the game's HUD is <see cref="PicassoMenuHud"/>'s). The weapon in your character's hands stays in view. In the
/// View model section it turns to your view model standing on the stage in your place, or looks through your eyes
/// there (<see cref="Hands"/>). Remembers how each of those was, and puts every one back on release.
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

	bool _hadCameraControls;
	bool _hadLookControls;
	bool _hadThirdPerson;
	bool _hadViewModelHidden;
	bool _hadViewerHidden;
	bool _hadWeaponHudHidden;
	bool _hadCosmeticsHidden;
	// Where your character stands while the menu is open: it doesn't walk or slide on (held horizontally; it can
	// still settle onto the ground)
	Vector3 _heldAt;
	// Your view model on the stage in your place (the View model section, a view model try-on): drawn, the camera
	// round it (its start is home for Home) or in your eyes there (first person in the studio: turning looks round)
	bool _hands;
	bool _eye;
	Vector3 _handsTarget;
	float _handsDistance;
	float _handsYaw;
	float _handsPitch;
	Vector3 _eyeAt;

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
		_heldAt = _player.WorldPosition;
		Hold();

		var tags = _camera.RenderExcludeTags;
		_hadViewModelHidden = tags.Has( ViewModelTag );
		_hadViewerHidden = tags.Has( ViewerTag );
		_hadWeaponHudHidden = tags.Has( WeaponHudTag );
		_hadCosmeticsHidden = tags.Has( CosmeticsTag );
		tags.Add( ViewModelTag );
		tags.Remove( ViewerTag );
		tags.Add( WeaponHudTag );

		// In front of the character, turned round to look back at it, far enough away for all of it to show
		_orbit.Target = HomeTarget();
		_orbit.Yaw = _player.EyeAngles.yaw + 180f + settings.Yaw;
		_orbit.Pitch = settings.Pitch;
		_orbit.Distance = HomeDistance( settings );

		_hands = false;
		_eye = false;
		IsHeld = true;
	}

	/// <summary>Whether the camera looks through your eyes on the stage (<see cref="Hands"/>).</summary>
	public bool IsEye => IsHeld && _eye;

	/// <summary>
	/// Your view model on the stage in your place (<paramref name="on"/>): the camera draws it and flies round it, to
	/// look at <paramref name="pivot"/> from <paramref name="yaw"/> degrees off where your eyes look
	/// (<paramref name="eyeTurn"/>) and <paramref name="pitch"/> down, far enough for a sphere of
	/// <paramref name="radius"/> inches with <paramref name="fit"/> room; Home flies back there. With
	/// <paramref name="eye"/> it flies into your eyes (<paramref name="eyeAt"/>) instead: first person in the studio,
	/// where turning looks round and sliding or zooming do nothing. Off: back to your character as it was before. Call
	/// every frame; it flies only on a change. Release ends it.
	/// </summary>
	public void Hands( bool on, bool eye, Vector3 pivot, float radius, Vector3 eyeAt, Rotation eyeTurn, float yaw, float pitch, float fit, float seconds )
	{
		if ( !IsHeld ) return;
		eye = on && eye;
		var look = eyeTurn.Angles();
		_handsTarget = pivot;
		_handsDistance = HandsDistance( radius, fit );
		_handsYaw = look.yaw + yaw;
		_handsPitch = pitch;
		_eyeAt = eyeAt;
		if ( on == _hands && eye == _eye ) return;

		if ( on != _hands && _camera.IsValid() ) _camera.RenderExcludeTags.Set( ViewModelTag, !on );
		_hands = on;
		_eye = eye;
		if ( !on ) ClearFocus( seconds );
		else if ( eye ) FocusOn( eyeAt, 0f, look.yaw, look.pitch, seconds );
		else FocusOn( _handsTarget, _handsDistance, _handsYaw, _handsPitch, seconds );
	}

	// How far the camera stands from a sphere of radius inches for it to fill 1/fit of the view's height
	float HandsDistance( float radius, float fit )
	{
		return MathF.Max( radius * fit / MathF.Tan( HalfVerticalFov() ), 1f );
	}

	/// <summary>Puts the camera, controls and tags back as they were before <see cref="Take"/>.</summary>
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
		_hands = false;
		_view = 0;
		_freeFlying = false;
		_eye = false;

		_player = null;
		_camera = null;
	}

	/// <summary>The camera taken, or null.</summary>
	public CameraComponent TakenCamera => IsHeld ? _camera : null;

	/// <summary>The local player whose camera is taken, or null.</summary>
	public PlayerController TakenPlayer => IsHeld ? _player : null;

	/// <summary>Flies back to the starting view in front of your character.</summary>
	public void ResetView( PicassoMenuCameraSettings settings )
	{
		if ( !IsHeld || !_player.IsValid() ) return;
		// Your view model on the stage: back to its start, or, through your eyes, looking straight ahead
		if ( _hands && _eye )
		{
			Fly( _eyeAt, 0f, _orbit.Yaw, 0f, settings.FlightSeconds );
			return;
		}
		if ( _hands )
		{
			Fly( _handsTarget, _handsDistance, _handsYaw, _handsPitch, settings.FlightSeconds );
			return;
		}
		_hasHome = false;
		Fly( HomeTarget(), HomeDistance( settings ), _player.EyeAngles.yaw + 180f + settings.Yaw, settings.Pitch, settings.FlightSeconds );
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
		// Through your eyes: turning looks round from them; nothing else moves them
		if ( _eye || _view == 1 )
		{
			if ( drag != PicassoMenuDrag.Turn ) return;
			_orbit.Target = _view == 1 ? _viewAt : _eyeAt;
			_orbit.Distance = 0f;
		}
		if ( drag == PicassoMenuDrag.Turn ) _orbit.Turn( pixels, settings.TurnSpeed );
		else if ( drag == PicassoMenuDrag.Slide ) _orbit.Slide( pixels, InchesPerPixel() );
		// Dragging up comes nearer, as in Blender
		else if ( drag == PicassoMenuDrag.Zoom ) Zoom( pixels.y / settings.ZoomDragPixels, settings );
	}

	/// <summary>How far (inches) the camera may zoom out; 0 keeps the settings' <see cref="PicassoMenuCameraSettings.MaxDistance"/> (Scenes sets a world-size one).</summary>
	public float FarLimit { get; set; }

	/// <summary>Moves nearer or further by wheel notches; negative is nearer.</summary>
	public void Zoom( float notches, PicassoMenuCameraSettings settings )
	{
		if ( _eye || _view == 1 || _freeFlying ) return;
		_flying = false;
		_orbit.Zoom( notches, settings.ZoomStep, settings.MinDistance, FarLimit > 0f ? FarLimit : settings.MaxDistance );
	}

	// A workspace's camera view (0 the orbit, 1 your eyes, 2 over your shoulder) and the eyes it looks from
	int _view;
	Vector3 _viewAt;
	// Over the shoulder: how far behind (inches) and how far to the right of your eyes
	const float ShoulderDistance = 110f;
	const float ShoulderSide = 16f;

	/// <summary>
	/// A workspace's camera (<see cref="PicassoWorkspace.CameraView"/>): 0 the studio orbit, 1 through your character's
	/// eyes, level along where it faces, as in play (first person: your body hidden from this camera, your view model
	/// drawn), 2 behind its shoulder looking where it faces. Call every frame; it flies only on a change, and back to the
	/// orbit from 1 or 2 (third person and the hidden view model come back with it).
	/// </summary>
	public void View( int view, float seconds )
	{
		if ( !IsHeld || !_player.IsValid() ) return;
		if ( view < 0 || view > 2 ) view = 0;
		var eyes = _player.EyePosition;
		if ( view == 1 ) _viewAt = eyes;
		if ( view == _view ) return;
		_view = view;
		var first = view == 1;
		if ( _camera.IsValid() )
		{
			_camera.RenderExcludeTags.Set( ViewerTag, first );
			// The View model section's stage owns the view model tag while it shows hands
			if ( !_hands ) _camera.RenderExcludeTags.Set( ViewModelTag, !first );
		}
		// Sandbox draws the first-person arms and weapon from this
		_player.ThirdPerson = !first;
		if ( view == 0 )
		{
			ClearFocus( seconds );
			return;
		}
		var look = _player.EyeAngles;
		if ( first ) FocusOn( eyes, 0f, look.yaw, 0f, seconds );
		else FocusOn( eyes + look.ToRotation().Right * ShoulderSide, ShoulderDistance, look.yaw, look.pitch, seconds );
	}

	// Free flight (Scenes: the right button held over the 3D view): the camera turns where it stands and moves with
	// W A S D (Q down, E up); released, the orbit's pivot is set ahead of it
	bool _freeFlying;
	// How far ahead of the camera the pivot is set when a free flight ends (inches)
	const float FlyPivotAhead = 200f;
	// Degrees the view turns per pixel of mouse movement in free flight
	const float FlyLookSpeed = 0.2f;

	/// <summary>Whether the camera is in free flight.</summary>
	public bool IsFreeFlying => _freeFlying;

	/// <summary>Starts free flight from where the camera stands (it turns about itself from now on).</summary>
	public void FlyStart()
	{
		if ( !IsHeld || _freeFlying ) return;
		_flying = false;
		_hasHome = false;
		_orbit.Target = _orbit.Position;
		_orbit.Distance = 0f;
		_freeFlying = true;
	}

	/// <summary>Free flight: turns the view by a mouse move of <paramref name="pixels"/> and moves it by <paramref name="move"/> (x forward, y left, z up) at <paramref name="speed"/> inches a second.</summary>
	public void FlyMove( Vector2 pixels, Vector3 move, float speed )
	{
		if ( !_freeFlying ) return;
		_orbit.Yaw -= pixels.x * FlyLookSpeed;
		_orbit.Pitch = Math.Clamp( _orbit.Pitch + pixels.y * FlyLookSpeed, -89f, 89f );
		if ( move.Length < 0.01f ) return;
		var turn = _orbit.Orientation;
		var step = (turn.Forward * move.x + turn.Left * move.y + Vector3.Up * move.z).Normal * (speed * Time.Delta);
		_orbit.Target += step;
	}

	/// <summary>Ends free flight: the orbit's pivot goes ahead of the camera, so turning and sliding carry on from there.</summary>
	public void FlyEnd()
	{
		if ( !_freeFlying ) return;
		_freeFlying = false;
		var at = _orbit.Target;
		_orbit.Target = at + _orbit.Orientation.Forward * FlyPivotAhead;
		_orbit.Distance = FlyPivotAhead;
	}

	/// <summary>
	/// Flies to frame the body you show (the worn model, or your citizen; <see cref="PicassoCharacterWatch.ShownBodyOf"/>)
	/// whole, head to feet and side to side, in a free strip <paramref name="roomPixels"/> wide and the screen's height
	/// with <see cref="PicassoMenuCameraSettings.WindowMargin"/> round it: looking at its middle, at least
	/// <see cref="PicassoMenuCameraSettings.WindowZoomOut"/> times the start away, from the side the camera is on. A
	/// focus: <see cref="ClearFocus"/> flies back.
	/// </summary>
	public void FrameBody( float roomPixels, PicassoMenuCameraSettings settings, float seconds )
	{
		if ( !IsHeld || !_camera.IsValid() || !_player.IsValid() || Screen.Height <= 0f ) return;
		var target = _orbit.Target;
		var height = CharacterHeight();
		var width = 32f;
		// The worn model's own size and middle (a tall model stands well above the citizen's middle): its height and
		// middle height as the character really stands (Customize's proportions and scale, what it wears;
		// PicassoCharacterBounds), its width and side-to-side middle from the body itself
		var body = PicassoCharacterWatch.ShownBodyOf( _player.Renderer );
		if ( body is not null && body.Model is not null )
		{
			var box = body.Bounds;
			var real = PicassoCharacterBounds.Of( body );
			if ( box.Size.z > 1f )
			{
				height = real.Size.z > 1f ? real.Size.z : box.Size.z;
				width = MathF.Max( MathF.Max( box.Size.x, box.Size.y ), 1f );
				target = new Vector3( box.Center.x, box.Center.y, real.Size.z > 1f ? real.Center.z : box.Center.z );
			}
		}
		// Everything your character holds and wears (the weapon in its hands reaches past the body) widens the framing, up
		// to the body's height: the player's bounds also take in things far wider than a weapon. The body's own middle
		// stays the middle
		var all = _player.GameObject.GetBounds();
		var reach = MathF.Max( all.Size.x, all.Size.y );
		if ( all.Size.z > 1f && reach > width ) width = MathF.Min( reach, MathF.Max( height, width ) );
		var tan = MathF.Tan( HalfVerticalFov() );
		var margin = 1f + Math.Clamp( settings.WindowMargin, 0f, 1f );
		var distance = MathF.Min( HomeDistance( settings ) * MathF.Max( settings.WindowZoomOut, 1f ), settings.MaxDistance );
		distance = MathF.Max( distance, height * margin / (2f * tan) );
		if ( roomPixels > 1f ) distance = MathF.Max( distance, width * margin * Screen.Height / (2f * tan * roomPixels) );
		FocusOn( target, distance, float.NaN, float.NaN, seconds );
	}

	/// <summary>
	/// Flies to frame one item <paramref name="box"/> (the weapon in your hands, shown alone) as the View model section
	/// frames your view model: looking at its middle from <paramref name="yaw"/> degrees off where your character looks
	/// and <paramref name="pitch"/> up, near enough that it fills 1/<paramref name="fit"/> of the view's height, and far
	/// enough to fit the free strip <paramref name="roomPixels"/> wide with
	/// <see cref="PicassoMenuCameraSettings.WindowMargin"/> round it. A focus: <see cref="ClearFocus"/> flies back.
	/// </summary>
	public void FrameItem( BBox box, float yaw, float pitch, float fit, float roomPixels, PicassoMenuCameraSettings settings, float seconds )
	{
		if ( !IsHeld || !_camera.IsValid() || !_player.IsValid() || Screen.Height <= 0f ) return;
		var radius = MathF.Max( box.Size.Length * 0.5f, 1f );
		var distance = HandsDistance( radius, fit );
		var margin = 1f + Math.Clamp( settings.WindowMargin, 0f, 1f );
		if ( roomPixels > 1f ) distance = MathF.Max( distance, radius * margin * Screen.Height / (MathF.Tan( HalfVerticalFov() ) * roomPixels) );
		FocusOn( box.Center, distance, _player.EyeAngles.yaw + yaw, pitch, seconds );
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
		if ( !IsHeld ) return;
		Hold();
		if ( !_camera.IsValid() ) return;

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
		return 2f * _orbit.Distance * MathF.Tan( HalfVerticalFov() ) / Screen.Height;
	}

	// Half the camera's vertical field of view, in radians (its field of view can be set on either axis)
	float HalfVerticalFov()
	{
		var half = _camera.FieldOfView * 0.5f * MathF.PI / 180f;
		if ( _camera.FovAxis == CameraComponent.Axis.Horizontal && Screen.Width > 0f )
			half = MathF.Atan( MathF.Tan( half ) * Screen.Height / Screen.Width );
		return half;
	}

	// Your character's height in inches as it really stands (PicassoCharacterBounds: posed bones grown by Customize's
	// proportions and scale, a hat on top); 72 without a body
	float CharacterHeight()
	{
		var body = _player.IsValid() ? PicassoCharacterWatch.ShownBodyOf( _player.Renderer ) : null;
		if ( body is null || !body.IsValid() || body.Model is null ) return 72f;
		var height = PicassoCharacterBounds.Of( body ).Size.z;
		return height > 1f ? height : 72f;
	}

	// Where the start looks: above your feet, at the middle height of your character as it really stands
	Vector3 HomeTarget()
	{
		var feet = _player.WorldPosition;
		var body = PicassoCharacterWatch.ShownBodyOf( _player.Renderer );
		if ( body is null || !body.IsValid() || body.Model is null ) return feet + Vector3.Up * 36f;
		var box = PicassoCharacterBounds.Of( body );
		if ( box.Size.z <= 1f ) return feet + Vector3.Up * (CharacterHeight() * 0.5f);
		return new Vector3( feet.x, feet.y, box.Center.z );
	}

	// How far the start stands from your character's middle so the top of its head is Headroom of the screen's height
	// under the top edge. Seen from above at the start's pitch, the head is the nearer end, so it decides: the head's
	// offset from the middle, half the height h, makes an angle with the view whose tangent is
	// (h/2 · cos pitch) / (d − h/2 · sin pitch), and that must equal (1 − 2 · Headroom) · tan(half the vertical view)
	float HomeDistance( PicassoMenuCameraSettings settings )
	{
		var half = CharacterHeight() * 0.5f;
		var pitch = settings.Pitch * MathF.PI / 180f;
		var reach = (1f - 2f * Math.Clamp( settings.Headroom, 0f, 0.4f )) * MathF.Tan( HalfVerticalFov() );
		return MathF.Max( half * (MathF.Cos( pitch ) / reach + MathF.Sin( pitch )), settings.MinDistance );
	}

	// Stops your character where the menu found it: no walking on, no sliding with the speed it had
	void Hold()
	{
		if ( !_player.IsValid() ) return;
		_player.WishVelocity = Vector3.Zero;
		var body = _player.Body;
		if ( body.IsValid() ) body.Velocity = body.Velocity.WithX( 0f ).WithY( 0f );
		var at = _player.WorldPosition;
		if ( MathF.Abs( at.x - _heldAt.x ) > 0.01f || MathF.Abs( at.y - _heldAt.y ) > 0.01f )
			_player.WorldPosition = new Vector3( _heldAt.x, _heldAt.y, at.z );
	}
}
