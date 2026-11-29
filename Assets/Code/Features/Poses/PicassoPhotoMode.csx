/// <summary>
/// Photo mode (its key in play, F6 until changed, or the Poses page's camera button): the game's other screens are
/// hidden, your character stops taking input, and a small toolbar at the bottom holds the shot:
/// - Camera: Orbit (right-drag turns round your character, the wheel zooms) or Fly (right-drag looks, W A S D Q E
///   move, Shift faster, Alt slower); field of view and roll.
/// - Lens: depth of field (focus distance, blur), exposure.
/// - Look: a mood (Natural, Warm, Cool, Noir, Faded, Vivid, Dream) and its amount, grain, vignette.
/// - Light: the world's, or a preset (key, three point, rim, sunset, neon) turned round you; background: the world or
///   a colour.
/// - Pose: emotes and poses (the Poses page's), the emote's frame (scrub), freeze, hide your character, weapon, others.
/// - Take: now, or after 3 or 10 seconds; saved as PNG to picasso/photos/ without the UI, then shown with Open
///   gallery: view each photo large, delete with Undo.
/// Ctrl+Z / Ctrl+Y undo and redo look and camera changes; H hides the toolbar; Escape (or the key again) leaves, and
/// everything is put back as it was.
/// </summary>
public sealed class PicassoPhotoMode : PanelComponent
{
	const string StyleSheetPath = "/Code/Features/Poses/PicassoPhotoMode.scss";
	const string ControlsPath = "/Code/Core/Controls/PicassoControls.scss";
	public const string PhotoFolder = "picasso/photos";
	const string PhotoTag = "picasso-photo";
	const float LookSpeed = 0.15f;
	const float FlySpeed = 160f;
	const float SnapshotRestSeconds = 0.6f;

	CameraComponent _camera;
	Transform _cameraWas;
	float _fovWas;
	Color _backgroundWas;
	bool _hadTag;
	PlayerController _player;
	List<ScreenPanel> _hidden = new List<ScreenPanel>();
	// Made in OnEnabled: a field initializer here would read GameObject as the component's own
	List<Sandbox.GameObject> _hiddenPlayers;
	GameObject _post;
	DepthOfField _dof;
	Tonemapping _exposure;
	ColorAdjustments _adjust;
	ColorGrading _grading;
	FilmGrain _grain;
	Vignette _vignette;
	GameObject _lights;
	string _lightsBuilt = "";
	PicassoPhotoLook _look = new PicassoPhotoLook();
	PicassoUndoHistory _history = new PicassoUndoHistory();
	string _restBefore = "";
	string _restLabel = "";
	float _restAt;
	bool _fly;
	Angles _view;
	float _orbitDistance = 90f;
	Vector3 _orbitAt;
	float _timeScaleWas = 1f;
	bool _weaponWas;
	float _countdown = -1f;
	bool _capturing;
	int _captureFrames;
	Sandbox.UI.Panel _root;
	Sandbox.UI.Panel _bar;
	Sandbox.UI.Panel _sheet;
	Sandbox.UI.Label _count;
	string _sheetShown = "";
	bool _barHidden;
	float _openedAt;

	/// <summary>Opens photo mode in <paramref name="scene"/> (closing the menu first); its key toggles it.</summary>
	public static void Open( Scene scene )
	{
		foreach ( var menu in scene.GetAllComponents<PicassoMenu>() )
			if ( menu.GameObject.Enabled ) menu.GameObject.Enabled = false;
		var found = Find( scene );
		if ( found is null )
		{
			var go = new GameObject( true, "Picasso Photo Mode" );
			go.Flags = go.Flags | GameObjectFlags.NotSaved | GameObjectFlags.NotNetworked;
			go.NetworkMode = NetworkMode.Never;
			var screen = go.AddComponent<ScreenPanel>();
			screen.ZIndex = 200;
			go.AddComponent<PicassoPhotoMode>();
			return;
		}
		found.GameObject.Enabled = true;
	}

	public static bool IsOpen( Scene scene )
	{
		var found = Find( scene );
		return found is not null && found.GameObject.Enabled;
	}

	public static void Close( Scene scene )
	{
		var found = Find( scene );
		if ( found is not null ) found.GameObject.Enabled = false;
	}

	static PicassoPhotoMode Find( Scene scene )
	{
		foreach ( var mode in scene.GetAllComponents<PicassoPhotoMode>() ) return mode;
		foreach ( var go in scene.GetAllObjects( false ) )
		{
			var mode = go.GetComponent<PicassoPhotoMode>( true );
			if ( mode is not null ) return mode;
		}
		return null;
	}

	PicassoPoseSystem Poses => Scene.GetSystem<PicassoPoseSystem>();

	// ------------------------------------------------------------------ taking over and giving back

	protected override void OnEnabled()
	{
		base.OnEnabled();
		_camera = Scene.Camera;
		if ( _camera is null || !_camera.IsValid() )
		{
			GameObject.Enabled = false;
			return;
		}
		_openedAt = RealTime.Now;
		if ( _hiddenPlayers is null ) _hiddenPlayers = new List<Sandbox.GameObject>();
		_cameraWas = _camera.WorldTransform;
		_fovWas = _camera.FieldOfView;
		_backgroundWas = _camera.BackgroundColor;
		_hadTag = _camera.RenderTags.Has( PhotoTag );
		_look.Fov = _fovWas;
		_view = _camera.WorldRotation.Angles();
		_player = Scene.GetSystem<PicassoCharacterWatch>().Player;
		var body = Poses.Body;
		_orbitAt = body is not null && body.IsValid() ? body.WorldPosition + Vector3.Up * 40f : _camera.WorldPosition + _camera.WorldRotation.Forward * 90f;
		_orbitDistance = (_camera.WorldPosition - _orbitAt).Length;
		_timeScaleWas = Scene.TimeScale;
		_weaponWas = Poses.Prefs.HideWeapon;
		_history.Clear();

		// The other screens go (the menu, the HUD, chat); ours stays
		_hidden.Clear();
		foreach ( var screen in Scene.GetAllComponents<ScreenPanel>() )
		{
			if ( screen.GameObject == GameObject || !screen.Enabled ) continue;
			screen.Enabled = false;
			_hidden.Add( screen );
		}

		_post = new GameObject( _camera.GameObject, true, "Picasso Photo Look" );
		_post.Flags = _post.Flags | GameObjectFlags.NotSaved | GameObjectFlags.NotNetworked;
		_post.NetworkMode = NetworkMode.Never;
		_dof = _post.Components.Create<DepthOfField>();
		_exposure = _post.Components.Create<Tonemapping>();
		_adjust = _post.Components.Create<ColorAdjustments>();
		_grading = _post.Components.Create<ColorGrading>();
		_grading.GradingMethod = ColorGrading.GradingType.None;
		_grading.ColorSpace = ColorGrading.ColorSpaceEnum.RGB;
		_grain = _post.Components.Create<FilmGrain>();
		_vignette = _post.Components.Create<Vignette>();
		_vignette.Roundness = 1f;
		_vignette.Center = new Vector2( 0.5f, 0.5f );
		_lightsBuilt = "";
		Apply();
	}

	protected override void OnDisabled()
	{
		base.OnDisabled();
		_countdown = -1f;
		// The panels go with photo mode: so do the gallery's pictures
		ReleaseGallery();
		_capturing = false;
		foreach ( var screen in _hidden )
			if ( screen.IsValid() ) screen.Enabled = true;
		_hidden.Clear();
		ShowOthers( true );
		if ( _post.IsValid() ) _post.Destroy();
		_post = null;
		if ( _lights.IsValid() ) _lights.Destroy();
		_lights = null;
		if ( _camera.IsValid() )
		{
			_camera.WorldTransform = _cameraWas;
			_camera.FieldOfView = _fovWas;
			_camera.BackgroundColor = _backgroundWas;
			if ( !_hadTag ) _camera.RenderTags.Remove( PhotoTag );
		}
		Tag( false );
		Scene.TimeScale = _timeScaleWas;
		var poses = Poses;
		if ( poses.Mine.Active ) poses.Mine.SetFrozen( false );
		poses.SetHideWeapon( _weaponWas );
		var body = poses.Body;
		if ( body is not null && body.IsValid() ) body.Enabled = true;
		if ( _player.IsValid() )
		{
			_player.UseInputControls = true;
			_player.UseLookControls = true;
		}
	}

	// ------------------------------------------------------------------ the toolbar

	protected override void OnTreeFirstBuilt()
	{
		base.OnTreeFirstBuilt();
		Panel.StyleSheet.Load( ControlsPath );
		Panel.StyleSheet.Load( StyleSheetPath );
		var dark = PicassoMenuPreferences.Load().IsDark;
		Panel.SetClass( "theme-dark", dark );
		Panel.SetClass( "theme-light", !dark );
		_root = Panel.AddChild<Sandbox.UI.Panel>( "picasso-photo" );
		_count = _root.AddChild( new Sandbox.UI.Label( "" ) );
		_count.AddClass( "photo-count" );
		_sheet = _root.AddChild<Sandbox.UI.Panel>( "photo-sheet" );
		_bar = _root.AddChild<Sandbox.UI.Panel>( "photo-bar" );
		// Leaving photo mode: the screen's top right corner, as any window's close (Escape does the same)
		System.Action leave = () => GameObject.Enabled = false;
		_root.AddChild( new PicassoIconButton( "close", "Close photo mode", "Esc", leave ) ).AddClass( "photo-close" );
		Bar();
	}

	void Bar()
	{
		_bar.DeleteChildren( true );
		_bar.AddChild( new Sandbox.UI.Label( "PHOTO" ) ).AddClass( "photo-title" );
		Tab( "camera", "camera", "Camera" );
		Tab( "lens", "preview", "Lens" );
		Tab( "look", "colour", "Look" );
		Tab( "light", "sun", "Light" );
		Tab( "pose", "person", "Pose" );
		Tab( "gallery", "frame", "Gallery" );
		_bar.AddChild<Sandbox.UI.Panel>( "photo-gap" );
		System.Action undo = () => Restore( _history.Undo() );
		_bar.AddChild( new PicassoIconButton( "undo", "Undo", "Ctrl+Z", undo ) );
		System.Action redo = () => Restore( _history.Redo() );
		_bar.AddChild( new PicassoIconButton( "redo", "Redo", "Ctrl+Y", redo ) );
		System.Action timer = () => Take( 3f );
		_bar.AddChild( new PicassoIconButton( "timer", "Take in 3 seconds", "", timer ) );
		System.Action timer10 = () => Take( 10f );
		_bar.AddChild( new PicassoIconButton( "timer", "Take in 10 seconds", "", timer10 ) ).AddClass( "photo-timer-long" );
		System.Action take = () => Take( 0f );
		_bar.AddChild( new PicassoButton( "Take photo", "primary", take ) );
	}

	void Tab( string sheet, string icon, string name )
	{
		System.Action open = () =>
		{
			_sheetShown = _sheetShown == sheet ? "" : sheet;
			Sheet();
		};
		var button = _bar.AddChild( new PicassoIconButton( icon, name, "", open ) );
		button.Active = _sheetShown == sheet;
	}

	void Sheet()
	{
		Bar();
		_sheet.DeleteChildren( true );
		_sheet.SetClass( "shown", _sheetShown != "" );
		if ( _sheetShown != "gallery" ) ReleaseGallery();
		if ( _sheetShown == "" ) return;
		var section = _sheet.AddChild( new PicassoPropertySection( "", true ) );
		if ( _sheetShown == "camera" )
		{
			var mode = section.Add( new PicassoPropertyRow( "Camera", "segmented" ) );
			var segments = new PicassoSegmented();
			segments.Add( "orbit", "Orbit", "", "Right-drag turns round your character; the wheel zooms" );
			segments.Add( "fly", "Fly", "", "Right-drag looks; W A S D Q E move" );
			segments.Set( _fly ? "fly" : "orbit", false );
			System.Action<string> moded = value => _fly = value == "fly";
			segments.Changed = moded;
			mode.AddControl( segments );
			Slider( section, "Field of view", 10f, 120f, 60f, "°", _look.Fov, v => _look.Fov = v );
			Slider( section, "Roll", -45f, 45f, 0f, "°", _look.Roll, v => _look.Roll = v );
			System.Action reset = () => Change( "Reset camera", () =>
			{
				_camera.WorldTransform = _cameraWas;
				_view = _cameraWas.Rotation.Angles();
				_look.Fov = _fovWas;
				_look.Roll = 0f;
			} );
			section.Content.AddChild( new PicassoButton( "Put the camera back", "secondary", reset ) );
		}
		else if ( _sheetShown == "lens" )
		{
			Toggle( section, "Depth of field", false, _look.Focus, v => _look.Focus = v );
			Slider( section, "Focus distance", 4f, 2000f, 80f, " in", _look.FocusDistance, v => _look.FocusDistance = v );
			Slider( section, "Blur", 0f, 1f, 0.5f, "%", _look.Blur, v => _look.Blur = v );
			Slider( section, "Exposure", -3f, 3f, 0f, "", _look.Exposure, v => _look.Exposure = v );
			System.Action focus = () => Change( "Focus on you", () =>
			{
				var body = Poses.Body;
				if ( body is not null && body.IsValid() ) _look.FocusDistance = (body.WorldPosition + Vector3.Up * 50f - _camera.WorldPosition).Length;
				_look.Focus = true;
			} );
			section.Content.AddChild( new PicassoButton( "Focus on your character", "secondary", focus ) );
		}
		else if ( _sheetShown == "look" )
		{
			Choice( section, "Mood", PicassoPhotoLook.MoodCount, i => PicassoPhotoLook.MoodAt( i ), i => PicassoPhotoLook.MoodNameAt( i ), _look.Mood, v => _look.Mood = v );
			Slider( section, "Amount", 0f, 1f, 1f, "%", _look.MoodAmount, v => _look.MoodAmount = v );
			Slider( section, "Grain", 0f, 1f, 0f, "%", _look.Grain, v => _look.Grain = v );
			Slider( section, "Vignette", 0f, 1f, 0.2f, "%", _look.Vignette, v => _look.Vignette = v );
		}
		else if ( _sheetShown == "light" )
		{
			Choice( section, "Light", PicassoPhotoLook.LightCount, i => PicassoPhotoLook.LightAt( i ), i => PicassoPhotoLook.LightNameAt( i ), _look.Light, v => _look.Light = v );
			Slider( section, "Turn the light", -180f, 180f, 0f, "°", _look.LightTurn, v => _look.LightTurn = v );
			Choice( section, "Background", PicassoPhotoLook.BackgroundCount, i => PicassoPhotoLook.BackgroundAt( i ), i => PicassoPhotoLook.BackgroundNameAt( i ), _look.Background, v => _look.Background = v );
			var colour = section.Add( new PicassoPropertyRow( "Background colour", "colour" ) );
			var field = new PicassoTextField();
			field.AddClass( "picasso-field" );
			field.Text = _look.BackgroundColour;
			System.Action<Sandbox.UI.PanelEvent> typed = e =>
			{
				var text = (field.Text ?? "").Trim();
				if ( text.Length == 7 && text[0] == '#' ) Change( "Background colour", () => _look.BackgroundColour = text );
			};
			field.AddEventListener( "onsubmit", typed );
			colour.AddControl( field );
		}
		else if ( _sheetShown == "pose" ) PoseSheet( section );
		else if ( _sheetShown == "gallery" ) Gallery();
	}

	void PoseSheet( PicassoPropertySection section )
	{
		var poses = Poses;
		var pick = section.Add( new PicassoPropertyRow( "Emote or pose", "dropdown" ) );
		var list = pick.AddDropdown();
		list.Add( "", "None" );
		foreach ( var emote in poses.Catalog.All ) list.Add( emote.Id, emote.Name );
		foreach ( var saved in poses.Library.Poses ) list.Add( PicassoPosePrefs.SavedId( saved.Name ), saved.Name );
		list.Set( poses.State.Emote, false );
		System.Action<string> picked = id =>
		{
			if ( id == "" ) poses.Stop();
			else PicassoEmoteWheelInput.PlaySlot( poses, id );
		};
		list.Changed = picked;
		var frame = section.Add( new PicassoPropertyRow( "Frame", "slider" ) );
		frame.SetHint( "Holds the emote at this moment." );
		var scrub = frame.AddSlider();
		scrub.DisplayScale = 100f;
		scrub.Decimals = 0;
		scrub.Unit = "%";
		scrub.Set( poses.Mine.Frame, false );
		System.Action<float> scrubbed = t =>
		{
			if ( poses.Mine.Active ) poses.Mine.SetFrame( t );
		};
		scrub.Changed = scrubbed;
		Toggle( section, "Freeze", false, _look.Freeze, v => _look.Freeze = v );
		Toggle( section, "Hide your character", false, _look.HideCharacter, v => _look.HideCharacter = v );
		Toggle( section, "Hide your weapon", true, _look.HideWeapon, v => _look.HideWeapon = v );
		Toggle( section, "Hide other players", false, _look.HideOthers, v => _look.HideOthers = v );
	}

	void Slider( PicassoPropertySection section, string title, float min, float max, float byDefault, string unit, float value, System.Action<float> set )
	{
		var row = section.Add( new PicassoPropertyRow( title, "slider" ) );
		var slider = row.AddSlider();
		slider.Min = min;
		slider.Max = max;
		slider.Default = byDefault;
		var percent = unit == "%";
		slider.DisplayScale = percent ? 100f : 1f;
		slider.Decimals = percent || unit == "°" || unit == " in" ? 0 : 1;
		slider.Unit = unit;
		slider.Set( value, false );
		System.Action<float> moved = v => Rest( title, () => set( v ) );
		slider.Changed = moved;
	}

	void Toggle( PicassoPropertySection section, string title, bool byDefault, bool value, System.Action<bool> set )
	{
		var row = section.Add( new PicassoPropertyRow( title, "toggle" ) );
		var toggle = row.AddToggle();
		toggle.Default = byDefault;
		toggle.Set( value, false );
		System.Action<bool> flipped = v => Change( title, () => set( v ) );
		toggle.Changed = flipped;
	}

	void Choice( PicassoPropertySection section, string title, int count, System.Func<int, string> valueAt, System.Func<int, string> nameAt, string value, System.Action<string> set )
	{
		var row = section.Add( new PicassoPropertyRow( title, "dropdown" ) );
		var list = row.AddDropdown();
		for ( int i = 0; i < count; i++ ) list.Add( valueAt( i ), nameAt( i ) );
		list.Default = valueAt( 0 );
		list.Set( value, false );
		System.Action<string> picked = v => Change( title, () => set( v ) );
		list.Changed = picked;
	}

	// ------------------------------------------------------------------ undo

	string Snapshot()
	{
		var t = _camera.WorldTransform;
		return Json.Serialize( _look ) + "\n" + t.Position.x + " " + t.Position.y + " " + t.Position.z + " " + _view.pitch + " " + _view.yaw + " " + _orbitDistance;
	}

	void Change( string label, System.Action change )
	{
		FlushRest();
		var before = Snapshot();
		change();
		Apply();
		_history.Record( label, before, Snapshot() );
		Sheet();
	}

	// A slider: live, one step once it rests
	void Rest( string label, System.Action change )
	{
		if ( _restLabel != label ) FlushRest();
		if ( _restLabel == "" )
		{
			_restLabel = label;
			_restBefore = Snapshot();
		}
		change();
		Apply();
		_restAt = RealTime.Now;
	}

	void FlushRest()
	{
		if ( _restLabel == "" ) return;
		var after = Snapshot();
		if ( after != _restBefore ) _history.Record( _restLabel, _restBefore, after );
		_restLabel = "";
	}

	bool Restore( string snapshot )
	{
		if ( snapshot is null ) return false;
		var cut = snapshot.IndexOf( '\n' );
		var look = Json.Deserialize<PicassoPhotoLook>( snapshot.Substring( 0, cut ) );
		if ( look is null ) return false;
		look.Tidy();
		_look = look;
		var numbers = snapshot.Substring( cut + 1 ).Split( ' ' );
		if ( numbers.Length == 6 )
		{
			_camera.WorldPosition = new Vector3( numbers[0].ToFloat( 0f ), numbers[1].ToFloat( 0f ), numbers[2].ToFloat( 0f ) );
			_view = new Angles( numbers[3].ToFloat( 0f ), numbers[4].ToFloat( 0f ), 0f );
			_orbitDistance = numbers[5].ToFloat( 90f );
		}
		Apply();
		Sheet();
		return true;
	}

	// ------------------------------------------------------------------ each frame

	protected override void OnUpdate()
	{
		base.OnUpdate();
		if ( _camera is null || !_camera.IsValid() ) return;
		if ( _player.IsValid() )
		{
			_player.UseInputControls = false;
			_player.UseLookControls = false;
		}
		Keys();
		if ( _restLabel != "" && RealTime.Now - _restAt > SnapshotRestSeconds && !Input.Down( "attack1" ) ) FlushRest();
		if ( _countdown >= 0f ) Countdown();
		if ( _capturing ) Capture();
		Move();
		// Hidden things stay hidden (a weapon drawn, a player joining)
		if ( _look.HideOthers ) ShowOthers( false );
		var body = Poses.Body;
		if ( body is not null && body.IsValid() && body.Enabled == _look.HideCharacter ) body.Enabled = !_look.HideCharacter;
	}

	void Keys()
	{
		var ctrl = Input.Keyboard.Down( "ctrl" );
		if ( Input.Keyboard.Pressed( "escape" ) || (Input.Keyboard.Pressed( Poses.Prefs.PhotoKey ) && Poses.Prefs.PhotoKey != "" && RealTime.Now - _openedAt > 0.25f) )
		{
			if ( _sheetShown != "" && Input.Keyboard.Pressed( "escape" ) )
			{
				_sheetShown = "";
				Sheet();
				return;
			}
			GameObject.Enabled = false;
			return;
		}
		if ( ctrl && Input.Keyboard.Pressed( "z" ) ) Restore( _history.Undo() );
		if ( ctrl && Input.Keyboard.Pressed( "y" ) ) Restore( _history.Redo() );
		if ( !ctrl && Input.Keyboard.Pressed( "h" ) )
		{
			_barHidden = !_barHidden;
			_root.SetClass( "bar-hidden", _barHidden );
		}
	}

	// The camera: orbit or fly, by real time (a frozen scene still moves the camera)
	void Move()
	{
		var delta = RealTime.Delta;
		var looking = Input.Down( "attack2" );
		if ( looking )
		{
			var mouse = Input.MouseDelta;
			_view.pitch = Math.Clamp( _view.pitch + mouse.y * LookSpeed, -89f, 89f );
			_view.yaw -= mouse.x * LookSpeed;
		}
		if ( _fly )
		{
			var speed = FlySpeed * (Input.Keyboard.Down( "shift" ) ? 3f : 1f) * (Input.Keyboard.Down( "alt" ) ? 0.25f : 1f) * delta;
			var turn = Rotation.From( _view );
			var move = Vector3.Zero;
			if ( Input.Keyboard.Down( "w" ) ) move += turn.Forward;
			if ( Input.Keyboard.Down( "s" ) ) move -= turn.Forward;
			if ( Input.Keyboard.Down( "d" ) ) move += turn.Right;
			if ( Input.Keyboard.Down( "a" ) ) move -= turn.Right;
			if ( Input.Keyboard.Down( "e" ) ) move += Vector3.Up;
			if ( Input.Keyboard.Down( "q" ) ) move -= Vector3.Up;
			_camera.WorldPosition += move * speed;
			_camera.WorldRotation = Rotation.From( new Angles( _view.pitch, _view.yaw, _look.Roll ) );
			return;
		}
		var wheel = Input.MouseWheel.y;
		if ( wheel != 0f ) _orbitDistance = Math.Clamp( _orbitDistance * (wheel > 0f ? 0.9f : 1.1f), 12f, 1200f );
		var facing = Rotation.From( new Angles( _view.pitch, _view.yaw, 0f ) );
		_camera.WorldPosition = _orbitAt - facing.Forward * _orbitDistance;
		_camera.WorldRotation = Rotation.From( new Angles( _view.pitch, _view.yaw, _look.Roll ) );
	}

	// The look onto the camera, lights and scene
	void Apply()
	{
		_look.Tidy();
		if ( _camera is null || !_post.IsValid() ) return;
		_camera.FieldOfView = _look.Fov;
		_dof.Enabled = _look.Focus;
		_dof.FocalDistance = _look.FocusDistance;
		_dof.BlurSize = 4f + _look.Blur * 60f;
		_dof.FrontBlur = true;
		_dof.BackBlur = true;
		_exposure.Enabled = _look.Exposure != 0f;
		var stops = MathF.Pow( 2f, -_look.Exposure );
		_exposure.MinimumExposure = stops;
		_exposure.MaximumExposure = stops;
		var grade = PicassoPhotoLook.Grade( _look.Mood );
		var amount = _look.MoodAmount;
		_adjust.Saturation = 1f + (grade[0] - 1f) * amount;
		_adjust.Contrast = 1f + (grade[1] - 1f) * amount;
		_adjust.Brightness = 1f + (grade[2] - 1f) * amount;
		var warmth = grade[3] * amount * 0.08f;
		_grading.RedCurve = new Curve( new Curve.Frame[] { new Curve.Frame( 0f, 0f, -1f, 1f ), new Curve.Frame( 0.5f, 0.5f + warmth, -1f, 1f ), new Curve.Frame( 1f, 1f, -1f, 1f ) } );
		_grading.GreenCurve = new Curve( new Curve.Frame[] { new Curve.Frame( 0f, 0f, -1f, 1f ), new Curve.Frame( 1f, 1f, -1f, 1f ) } );
		_grading.BlueCurve = new Curve( new Curve.Frame[] { new Curve.Frame( 0f, 0f, -1f, 1f ), new Curve.Frame( 0.5f, 0.5f - warmth, -1f, 1f ), new Curve.Frame( 1f, 1f, -1f, 1f ) } );
		_grading.BlendFactor = 1f;
		_grain.Intensity = _look.Grain * 0.5f;
		_vignette.Intensity = _look.Vignette;
		_vignette.Smoothness = 0.6f;
		_vignette.Color = Color.Black;

		var poses = Poses;
		poses.SetHideWeapon( _look.HideWeapon );
		if ( poses.Mine.Active ) poses.Mine.SetFrozen( _look.Freeze );
		// Time stops only where it is yours alone
		Scene.TimeScale = _look.Freeze && !Networking.IsActive ? 0f : _timeScaleWas;
		if ( !_look.HideOthers ) ShowOthers( true );

		// Background: the world, or only you, your props and the lights before a colour
		var colour = _look.Background == "colour";
		Tag( colour );
		if ( colour )
		{
			_camera.RenderTags.Add( PhotoTag );
			_camera.BackgroundColor = Color.Parse( _look.BackgroundColour ) ?? new Color( 0.06f, 0.08f, 0.09f );
		}
		else
		{
			if ( !_hadTag ) _camera.RenderTags.Remove( PhotoTag );
			_camera.BackgroundColor = _backgroundWas;
		}
		Lights();
	}

	// Your player, props and the lights carry the tag the colour background's camera draws
	void Tag( bool on )
	{
		var body = Poses.Body;
		var root = body is not null && body.IsValid() ? body.GameObject.Root : null;
		var things = new List<GameObject>();
		if ( root is not null ) things.Add( root );
		foreach ( var go in Scene.GetAllObjects( true ) )
			if ( go.Tags.Has( PicassoPoseProps.Tag ) ) things.Add( go );
		if ( _lights.IsValid() ) things.Add( _lights );
		foreach ( var go in things )
		{
			if ( on ) go.Tags.Add( PhotoTag );
			else go.Tags.Remove( PhotoTag );
		}
	}

	void Lights()
	{
		var key = _look.Light + "|" + _look.LightTurn;
		if ( key == _lightsBuilt ) return;
		_lightsBuilt = key;
		if ( _lights.IsValid() ) _lights.Destroy();
		_lights = null;
		if ( _look.Light == "world" ) return;
		var body = Poses.Body;
		if ( body is null || !body.IsValid() ) return;
		_lights = new GameObject( true, "Picasso Photo Lights" );
		_lights.Flags = _lights.Flags | GameObjectFlags.NotSaved | GameObjectFlags.NotNetworked;
		_lights.NetworkMode = NetworkMode.Never;
		_lights.Tags.Add( PhotoTag );
		_lights.WorldPosition = body.WorldPosition;
		_lights.WorldRotation = body.WorldRotation * Rotation.FromYaw( _look.LightTurn );
		var warm = new Color( 1f, 0.86f, 0.7f );
		var cool = new Color( 0.7f, 0.8f, 1f );
		if ( _look.Light == "key" ) Spot( new Vector3( 70f, 50f, 90f ), warm, 6f );
		else if ( _look.Light == "three-point" )
		{
			Spot( new Vector3( 70f, 50f, 90f ), warm, 6f );
			Spot( new Vector3( 60f, -70f, 50f ), cool, 2f );
			Spot( new Vector3( -70f, 10f, 100f ), new Color( 1f, 1f, 1f ), 5f );
		}
		else if ( _look.Light == "rim" )
		{
			Spot( new Vector3( -60f, 50f, 90f ), cool, 7f );
			Spot( new Vector3( -60f, -50f, 90f ), cool, 7f );
		}
		else if ( _look.Light == "sunset" ) Spot( new Vector3( 120f, 80f, 30f ), new Color( 1f, 0.55f, 0.3f ), 8f );
		else if ( _look.Light == "neon" )
		{
			Spot( new Vector3( 50f, 60f, 60f ), new Color( 1f, 0.2f, 0.7f ), 6f );
			Spot( new Vector3( 50f, -60f, 60f ), new Color( 0.2f, 0.7f, 1f ), 6f );
		}
		if ( _look.Background == "colour" ) _lights.Tags.Add( PhotoTag );
	}

	// A spot light at a place round the character (forward, left, up), aimed at its chest
	void Spot( Vector3 at, Color colour, float brightness )
	{
		var go = new GameObject( _lights, true, "Light" );
		go.LocalPosition = at;
		var chest = new Vector3( 0f, 0f, 45f );
		go.LocalRotation = Rotation.LookAt( chest - at, Vector3.Up );
		var light = go.Components.Create<SpotLight>();
		light.LightColor = colour * brightness;
		light.Radius = 400f;
		light.ConeOuter = 45f;
		light.ConeInner = 25f;
		light.Shadows = true;
	}

	void ShowOthers( bool show )
	{
		if ( _hiddenPlayers is null ) return;
		if ( show )
		{
			foreach ( var go in _hiddenPlayers )
				if ( go.IsValid() ) go.Enabled = true;
			_hiddenPlayers.Clear();
			return;
		}
		var mine = Poses.Body;
		var myRoot = mine is not null && mine.IsValid() ? mine.GameObject.Root : null;
		foreach ( var player in Scene.GetAllComponents<PlayerController>() )
		{
			var root = player.GameObject.Root;
			if ( root == myRoot || !root.Enabled || _hiddenPlayers.Contains( root ) ) continue;
			root.Enabled = false;
			_hiddenPlayers.Add( root );
		}
	}

	// ------------------------------------------------------------------ taking the photo

	void Take( float seconds )
	{
		FlushRest();
		if ( seconds <= 0f )
		{
			_capturing = true;
			_captureFrames = 0;
			_root.SetClass( "capturing", true );
			return;
		}
		_countdown = seconds;
	}

	void Countdown()
	{
		_countdown -= RealTime.Delta;
		var left = (int)MathF.Ceiling( _countdown );
		_count.Text = left > 0 ? left.ToString() : "";
		if ( _countdown > 0f ) return;
		_countdown = -1f;
		_count.Text = "";
		Take( 0f );
	}

	// A frame with the toolbar gone, then drawn without the UI
	void Capture()
	{
		if ( _captureFrames++ < 1 ) return;
		_capturing = false;
		_root.SetClass( "capturing", false );
		var width = (int)Screen.Width;
		var height = (int)Screen.Height;
		var bitmap = new Bitmap( width, height );
		_camera.RenderToBitmap( bitmap, false );
		var png = bitmap.ToPng();
		bitmap.Dispose();
		FileSystem.Data.CreateDirectory( PhotoFolder );
		var now = System.DateTime.Now;
		var extra = 0;
		var name = PicassoPhotoLook.FileName( now.Year, now.Month, now.Day, now.Hour, now.Minute, now.Second, 0 );
		while ( FileSystem.Data.FileExists( PhotoFolder + "/" + name ) && extra < 50 ) name = PicassoPhotoLook.FileName( now.Year, now.Month, now.Day, now.Hour, now.Minute, now.Second, ++extra );
		FileSystem.Data.WriteAllBytes( PhotoFolder + "/" + name, png );
		PicassoUiSound.Confirm();
		System.Action open = () =>
		{
			_sheetShown = "gallery";
			Sheet();
		};
		PicassoToasts.Show( _root, "Photo saved", "ok", "Open gallery", open );
	}

	// ------------------------------------------------------------------ the gallery

	int _galleryPage;
	string _viewing = "";
	byte[] _deleted;
	string _deletedName = "";
	// The gallery's pictures, each a texture of its own: this page's cards by file (kept while the big view shows one,
	// freed when the page turns or the gallery closes) and the big view's photo
	const int PhotosPerPage = 9;
	// A card's size in PicassoPhotoMode.scss (.photo-card), px at 1080p
	const float CardWidth = 152f;
	const float CardHeight = 86f;
	Dictionary<string, Texture> _cards = new Dictionary<string, Texture>();
	List<string> _leaving = new List<string>();
	Texture _big;
	string _bigFile = "";

	public static List<string> Photos()
	{
		var found = new List<string>();
		if ( !FileSystem.Data.DirectoryExists( PhotoFolder ) ) return found;
		foreach ( var file in FileSystem.Data.FindFile( PhotoFolder, "*.png", false ) ) found.Add( file );
		found.Sort( string.CompareOrdinal );
		found.Reverse();
		return found;
	}

	void Gallery()
	{
		var photos = Photos();
		var holder = _sheet.AddChild<Sandbox.UI.Panel>( "photo-gallery" );
		if ( _viewing != "" )
		{
			var big = holder.AddChild<Sandbox.UI.Panel>( "photo-big" );
			if ( _bigFile != _viewing )
			{
				ReleaseBig();
				_bigFile = _viewing;
				_big = LoadPhoto( PhotoFolder + "/" + _viewing, false );
			}
			if ( _big is not null ) big.Style.SetBackgroundImage( _big );
			var row = holder.AddChild<Sandbox.UI.Panel>( "photo-row" );
			System.Action back = () =>
			{
				_viewing = "";
				Sheet();
			};
			row.AddChild( new PicassoIconButton( "arrow-left", "Back to the gallery", "", back ) );
			row.AddChild( new Sandbox.UI.Label( _viewing ) ).AddClass( "photo-name" );
			var name = _viewing;
			System.Action delete = () => DeletePhoto( name );
			row.AddChild( new PicassoButton( "Delete", "destructive", delete ) );
			return;
		}
		ReleaseBig();
		if ( photos.Count == 0 )
		{
			ReleaseCards( null );
			holder.AddChild( new Sandbox.UI.Label( "No photos yet." ) ).AddClass( "picasso-hint" );
			return;
		}
		var pages = (photos.Count + PhotosPerPage - 1) / PhotosPerPage;
		_galleryPage = Math.Clamp( _galleryPage, 0, pages - 1 );
		var grid = holder.AddChild<Sandbox.UI.Panel>( "photo-grid" );
		// Only this page's pictures are loaded; the last page's others are freed
		var first = _galleryPage * PhotosPerPage;
		var end = Math.Min( photos.Count, first + PhotosPerPage );
		ReleaseCards( photos.GetRange( first, end - first ) );
		for ( int i = first; i < end; i++ )
		{
			var file = photos[i];
			var card = grid.AddChild<Sandbox.UI.Panel>( "photo-card" );
			var texture = CardPicture( file );
			if ( texture is not null ) card.Style.SetBackgroundImage( texture );
			card.Tooltip = file;
			System.Action view = () =>
			{
				_viewing = file;
				Sheet();
			};
			card.AddEventListener( "onclick", view );
		}
		if ( pages > 1 )
		{
			var pager = holder.AddChild( new PicassoPager() );
			pager.Set( _galleryPage, pages );
			System.Action<int> turned = page =>
			{
				_galleryPage = page;
				Sheet();
			};
			pager.Changed = turned;
		}
	}

	// Photo `file`'s card picture, made once while its page shows
	Texture CardPicture( string file )
	{
		if ( _cards.ContainsKey( file ) ) return _cards[file];
		var made = LoadPhoto( PhotoFolder + "/" + file, true );
		_cards[file] = made;
		return made;
	}

	// A photo as a texture of its own (with mips, as Texture.Load makes it; the engine's copy kept by path couldn't be
	// freed), null when it can't be read. For a card it is decoded down to twice the card's size on this screen, so the
	// card still draws it smaller than it is, as it drew the full photo; the big view keeps every pixel
	static Texture LoadPhoto( string path, bool card )
	{
		try
		{
			var bitmap = Bitmap.CreateFromBytes( FileSystem.Data.ReadAllBytes( path ).ToArray() );
			if ( bitmap is null ) return null;
			if ( card )
			{
				var scale = 2f * MathF.Max( 1f, Screen.Height / 1080f );
				var k = MathF.Max( CardWidth * scale / bitmap.Width, CardHeight * scale / bitmap.Height );
				if ( k < 1f )
				{
					var small = bitmap.Resize( Math.Max( 1, (int)MathF.Ceiling( bitmap.Width * k ) ), Math.Max( 1, (int)MathF.Ceiling( bitmap.Height * k ) ), true );
					bitmap.Dispose();
					bitmap = small;
				}
			}
			var texture = bitmap.ToTexture( true );
			bitmap.Dispose();
			return texture;
		}
		catch ( Exception )
		{
			return null;
		}
	}

	// Frees the card pictures of files not in `keep` (null: every one)
	void ReleaseCards( List<string> keep )
	{
		_leaving.Clear();
		foreach ( var kept in _cards.Keys )
			if ( keep is null || !keep.Contains( kept ) ) _leaving.Add( kept );
		foreach ( var gone in _leaving )
		{
			var picture = _cards[gone];
			if ( picture is not null ) picture.Dispose();
			_cards.Remove( gone );
		}
		_leaving.Clear();
	}

	void ReleaseBig()
	{
		if ( _big is not null ) _big.Dispose();
		_big = null;
		_bigFile = "";
	}

	void ReleaseGallery()
	{
		ReleaseCards( null );
		ReleaseBig();
	}

	void DeletePhoto( string name )
	{
		var path = PhotoFolder + "/" + name;
		if ( !FileSystem.Data.FileExists( path ) ) return;
		_deleted = FileSystem.Data.ReadAllBytes( path ).ToArray();
		_deletedName = name;
		FileSystem.Data.DeleteFile( path );
		_viewing = "";
		Sheet();
		System.Action undo = () =>
		{
			if ( _deleted is null ) return;
			FileSystem.Data.WriteAllBytes( PhotoFolder + "/" + _deletedName, _deleted );
			_deleted = null;
			Sheet();
		};
		PicassoToasts.Show( _root, "Deleted " + name, "ok", "Undo", undo );
	}
}
