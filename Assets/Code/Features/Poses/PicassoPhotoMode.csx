/// <summary>
/// Photo mode (its key in play, F6 until changed, or the Poses window's camera icon): the game's other screens go,
/// your character stops taking input, and the screen is the camera's. A workspace (<see cref="PicassoWorkspace"/>)
/// frames it:
/// - The view: left-drag orbits round your character, right- or middle-drag pans, the wheel zooms (Ctrl + wheel the
///   field of view); Shift is finer. Home frames your character again.
/// - The right dock: Camera (field of view, roll), Frame (an aspect's bars, a thirds grid), Look (a filter and its
///   strength, vignette, grain, a picture style from Picasso's post-processing), Lens (depth of field with a focus you
///   click in the world, exposure), Pose (an emote or pose, its frame, an expression, freeze time), Scene (hide you,
///   your weapon, other players; lights, background).
/// - The bottom dock: the newest photos (one opens large: step, delete with Undo), the timer and Take photo (Space).
/// - The bar: hide the tools (H), undo and redo of the look (Ctrl+Z, Ctrl+Y), close.
/// A photo is the frame's part of the screen without the tools, saved as PNG to picasso/photos/. Escape backs out (the
/// open popup, the photo shown large, focus picking, the hidden tools), then leaves: back to the menu when it was
/// opened from there. Its key, and the menu's key (<see cref="Close"/>), leave entirely. Leaving puts everything back
/// as it was at once. The look is remembered. Photo mode is yours alone: nothing in it is sent to other players.
/// </summary>
public sealed class PicassoPhotoMode : PanelComponent
{
	const string StyleSheetPath = "/Code/Features/Poses/PicassoPhotoMode.scss";
	const string ControlsPath = "/Code/Core/Controls/PicassoControls.scss";
	const string PhotoTag = "picasso-photo";
	const string LookMemory = "photo/look";
	const string TimerMemory = "photo/timer";
	// Degrees per pixel of an orbit drag
	const float OrbitSpeed = 0.25f;
	// A pan's inches per pixel, per inch of distance from the pivot
	const float PanSpeed = 0.0016f;
	const float FineScale = 0.25f;
	const float SnapshotRestSeconds = 0.6f;
	// The orbit's pivot over your character's feet (its chest), inches
	const float ChestHeight = 44f;
	// Sandbox's camera tags (as the menu's camera uses them): first-person arms, your own body, the weapon HUD
	const string ViewModelTag = "viewmodel";
	const string ViewerTag = "viewer";
	const string WeaponHudTag = "ui";
	// Editors' helpers (gizmos, joint dots, the menu's studio): never in a photo
	const string StudioTag = PicassoLines.StudioTag;
	// Photo mode's name for its hold on the game's HUD (the menu system's PicassoMenuHud)
	const string HudHolder = "photo";

	CameraComponent _camera;
	Transform _cameraWas;
	float _fovWas;
	Color _backgroundWas;
	bool _hadTag;
	PlayerController _player;
	bool _hadCameraControls;
	bool _hadThirdPerson;
	bool _hadViewModelHidden;
	bool _hadViewerHidden;
	bool _hadWeaponHudHidden;
	bool _hadStudioHidden;
	List<ScreenPanel> _hidden = new List<ScreenPanel>();
	List<PicassoMenu> _menus = new List<PicassoMenu>();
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
	string _gradedMood = "";
	float _gradedAmount = -1f;
	int _taggedFor = -1;
	// The picture style shown through Picasso's post-processing (a preview: never saved), null while none
	PicassoPostFxLook _styleLook;
	PicassoPhotoLook _look = new PicassoPhotoLook();
	PicassoUndoHistory _history = new PicassoUndoHistory();
	string _restBefore = "";
	string _restLabel = "";
	float _restAt;
	Angles _view;
	float _orbitDistance = 120f;
	Vector3 _orbitAt;
	float _timeScaleWas = 1f;
	bool _weaponWas;
	float _countdown = -1f;
	bool _capturing;
	int _captureFrames;
	float _openedAt;
	float _escapeAt = -1f;
	bool _given = true;
	// The expression on the face now, and the morphs it set
	string _expressionShown = "";
	List<string> _expressionMorphs = new List<string>();

	PicassoPhotoRoot _root;
	PicassoPhotoFrame _frame;
	PicassoWorkspace _workspace;
	PicassoPhotoStage _stage;
	PicassoPhotoViewer _viewer;
	PicassoPhotoStrip _strip;
	Sandbox.UI.Label _count;
	Sandbox.UI.Label _note;
	PicassoIconButton _undo;
	PicassoIconButton _redo;
	PicassoSlider _fovSlider;
	PicassoButton _shutter;
	string _timer = "0";
	bool _toolsHidden;
	bool _pickingFocus;
	bool _controlsWanted;
	int _versionShown = -1;

	/// <summary>Whether it was opened from the menu (Escape goes back there).</summary>
	public bool FromMenu { get; set; }

	/// <summary>Whether it is on its way out (everything given back, its object going this frame).</summary>
	public bool Leaving { get; private set; }

	const string ObjectName = "Picasso Photo Mode";

	/// <summary>Opens photo mode in <paramref name="scene"/>, closing the menu first.</summary>
	public static void Open( Scene scene )
	{
		var fromMenu = false;
		foreach ( var menu in scene.GetAllComponents<PicassoMenu>() )
		{
			if ( !menu.GameObject.Enabled ) continue;
			fromMenu = true;
			menu.LastCloseReason = "photo mode opened";
			menu.GameObject.Enabled = false;
		}
		var found = Find( scene );
		if ( found is not null )
		{
			if ( found.GameObject.Enabled ) return;
			found.GameObject.Destroy();
		}
		ClearStray( scene );
		var go = new GameObject( true, ObjectName );
		go.Flags = go.Flags | GameObjectFlags.NotSaved | GameObjectFlags.NotNetworked;
		go.NetworkMode = NetworkMode.Never;
		var screen = go.AddComponent<ScreenPanel>();
		screen.ZIndex = 200;
		var mode = go.AddComponent<PicassoPhotoMode>();
		mode.FromMenu = fromMenu;
	}

	/// <summary>Whether photo mode is open in <paramref name="scene"/> (false from the moment it starts leaving).</summary>
	public static bool IsOpen( Scene scene )
	{
		var found = Find( scene );
		return found is not null && found.GameObject.Enabled;
	}

	/// <summary>
	/// Leaves photo mode entirely (the menu's key): the camera, post-processing, lights, hidden screens, players and
	/// body, the face, time and your weapon go back at once, and every photo-mode panel goes with its object.
	/// </summary>
	public static void Close( Scene scene )
	{
		var found = Find( scene );
		if ( found is not null ) found.Leave( false );
		ClearStray( scene );
	}

	// The open one (not one on its way out), enabled or not
	static PicassoPhotoMode Find( Scene scene )
	{
		foreach ( var go in scene.GetAllObjects( false ) )
		{
			var mode = go.GetComponent<PicassoPhotoMode>( true );
			if ( mode is not null && !mode.Leaving ) return mode;
		}
		return null;
	}

	// Photo mode's objects without photo mode on them (a screen left when it couldn't start)
	static void ClearStray( Scene scene )
	{
		foreach ( var go in scene.GetAllObjects( false ) )
			if ( go.Name == ObjectName && go.GetComponent<PicassoPhotoMode>( true ) is null ) go.Destroy();
	}

	/// <summary>Leaves: everything put back now, the object destroyed; back to the menu when asked and it came from there.</summary>
	public void Leave( bool toMenu )
	{
		if ( Leaving ) return;
		Leaving = true;
		GiveBack();
		var scene = Scene;
		var back = toMenu && FromMenu;
		GameObject.Destroy();
		if ( !back ) return;
		var menus = scene.GetSystem<PicassoMenuSystem>();
		if ( menus is not null ) menus.OpenMenu();
	}

	PicassoPoseSystem Poses => Scene.GetSystem<PicassoPoseSystem>();

	// ------------------------------------------------------------------ taking over and giving back

	protected override void OnEnabled()
	{
		base.OnEnabled();
		_camera = Scene.Camera;
		if ( _camera is null || !_camera.IsValid() )
		{
			Leaving = true;
			GameObject.Destroy();
			return;
		}
		_given = false;
		_openedAt = RealTime.Now;
		if ( _hiddenPlayers is null ) _hiddenPlayers = new List<Sandbox.GameObject>();
		_cameraWas = _camera.WorldTransform;
		_fovWas = _camera.FieldOfView;
		_backgroundWas = _camera.BackgroundColor;
		_hadTag = _camera.RenderTags.Has( PhotoTag );
		_player = Scene.GetSystem<PicassoCharacterWatch>().Player;
		_timeScaleWas = Scene.TimeScale;
		_weaponWas = Poses.Prefs.HideWeapon;
		_history.Clear();
		_look = KeptLook();
		_timer = PicassoUiMemory.Get( TimerMemory, "0" );
		StartView();

		// The camera is ours: the player's own camera control off, third person (your body shown, no first-person arms or
		// weapon HUD), as the menu's camera does
		if ( _player.IsValid() )
		{
			_hadCameraControls = _player.UseCameraControls;
			_hadThirdPerson = _player.ThirdPerson;
			_player.UseCameraControls = false;
			_player.ThirdPerson = true;
		}
		var excluded = _camera.RenderExcludeTags;
		_hadViewModelHidden = excluded.Has( ViewModelTag );
		_hadViewerHidden = excluded.Has( ViewerTag );
		_hadWeaponHudHidden = excluded.Has( WeaponHudTag );
		_hadStudioHidden = excluded.Has( StudioTag );
		excluded.Add( ViewModelTag );
		excluded.Remove( ViewerTag );
		excluded.Add( WeaponHudTag );
		// (unless your character carries the tag itself: you always show)
		var you = _player.IsValid() && _player.GameObject.Root.Tags.Has( StudioTag );
		if ( !you ) excluded.Add( StudioTag );

		// The other screens go (chat, other addons'); ours stays. The game's HUD is the menu system's to hide, so its
		// screen is never switched here
		_hidden.Clear();
		foreach ( var screen in Scene.GetAllComponents<ScreenPanel>() )
		{
			if ( screen.GameObject == GameObject || !screen.Enabled ) continue;
			if ( screen.GetComponent<HudLayer>() is not null ) continue;
			screen.Enabled = false;
			_hidden.Add( screen );
		}
		HideHud( true );
		// The menus there are (photo mode gives way the moment one opens)
		_menus.Clear();
		foreach ( var go in Scene.GetAllObjects( false ) )
		{
			var menu = go.GetComponent<PicassoMenu>( true );
			if ( menu is not null ) _menus.Add( menu );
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
		_gradedMood = "";
		_gradedAmount = -1f;
		_taggedFor = -1;
		Apply();
	}

	protected override void OnDisabled()
	{
		base.OnDisabled();
		GiveBack();
	}

	// The look kept from last time (a fresh one when there is none or it can't be read)
	static PicassoPhotoLook KeptLook()
	{
		var kept = PicassoUiMemory.Get( LookMemory, "" );
		PicassoPhotoLook look = null;
		if ( kept != "" )
		{
			try
			{
				look = Json.Deserialize<PicassoPhotoLook>( kept );
			}
			catch ( Exception )
			{
				look = null;
			}
		}
		if ( look is null ) look = new PicassoPhotoLook();
		// What hides or stops the scene starts off each time: a folded section shouldn't hide you unseen
		look.HideCharacter = false;
		look.HideOthers = false;
		look.Freeze = false;
		look.Tidy();
		return look;
	}

	// The orbit starts where the camera is, round your chest; a camera in your head (first person) steps back first
	void StartView()
	{
		var body = Poses.Body;
		if ( body is null || !body.IsValid() )
		{
			_orbitAt = _camera.WorldPosition + _camera.WorldRotation.Forward * 120f;
			_orbitDistance = 120f;
			_view = _camera.WorldRotation.Angles();
			return;
		}
		_orbitAt = body.WorldPosition + Vector3.Up * ChestHeight;
		var offset = _camera.WorldPosition - _orbitAt;
		if ( offset.Length < 48f )
		{
			FrameCharacter();
			return;
		}
		_orbitDistance = offset.Length;
		_view = Rotation.LookAt( -offset, Vector3.Up ).Angles();
	}

	// Your character from the front, a little to its right, the whole body in view
	void FrameCharacter()
	{
		var body = Poses.Body;
		if ( body is null || !body.IsValid() ) return;
		_orbitAt = body.WorldPosition + Vector3.Up * ChestHeight;
		_orbitDistance = 130f;
		_view = new Angles( 8f, body.WorldRotation.Yaw() + 180f - 20f, 0f );
	}

	// The game's HUD: hidden through the menu system, which owns its state (asked each frame; let go when leaving)
	void HideHud( bool hide )
	{
		var menus = Scene.GetSystem<PicassoMenuSystem>();
		if ( menus is null ) return;
		if ( hide ) menus.Hud.Hide( HudHolder, Scene );
		else menus.Hud.Show( HudHolder );
	}

	// Everything as it was; once (leaving and then the object's own disable)
	void GiveBack()
	{
		if ( _given ) return;
		_given = true;
		_countdown = -1f;
		_capturing = false;
		FlushRest();
		PicassoUiMemory.Set( LookMemory, Json.Serialize( _look ) );
		PicassoUiMemory.Flush( true );
		if ( _viewer is not null && _viewer.IsValid() )
		{
			_viewer.Close();
			_viewer.Commit();
		}
		foreach ( var screen in _hidden )
			if ( screen.IsValid() ) screen.Enabled = true;
		_hidden.Clear();
		HideHud( false );
		ShowOthers( true );
		ShowExpression( "" );
		ShowStyle( false );
		Tag( false );
		_taggedFor = -1;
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
			var excluded = _camera.RenderExcludeTags;
			excluded.Set( ViewModelTag, _hadViewModelHidden );
			excluded.Set( ViewerTag, _hadViewerHidden );
			excluded.Set( WeaponHudTag, _hadWeaponHudHidden );
			excluded.Set( StudioTag, _hadStudioHidden );
		}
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
			_player.UseCameraControls = _hadCameraControls;
			_player.ThirdPerson = _hadThirdPerson;
		}
		if ( Panel is not null ) Panel.DeleteChildren( true );
	}

	// ------------------------------------------------------------------ the tools

	protected override void OnTreeFirstBuilt()
	{
		base.OnTreeFirstBuilt();
		Panel.StyleSheet.Load( ControlsPath );
		Panel.StyleSheet.Load( StyleSheetPath );
		var dark = PicassoMenuPreferences.Load().IsDark;
		Panel.SetClass( "theme-dark", dark );
		Panel.SetClass( "theme-light", !dark );

		_root = Panel.AddChild( new PicassoPhotoRoot() );
		System.Action<PicassoPhotoGesture> typed = gesture => Key( gesture.Button, gesture.Ctrl, true );
		_root.Typed = typed;
		System.Action<Sandbox.UI.PanelEvent> escaped = e => Escape();
		Panel.AddEventListener( "onescape", escaped );

		// Under the tools: the frame's bars and grid (they stay while the tools hide; they go for the photo)
		_frame = _root.AddChild( new PicassoPhotoFrame() );

		_workspace = _root.AddChild( new PicassoWorkspace() );
		_workspace.Title = "Photo";
		System.Action leave = () => Leave( true );
		_workspace.Closing = leave;

		_stage = _workspace.Stage.AddChild( new PicassoPhotoStage() );
		System.Action<PicassoPhotoGesture> dragged = Dragged;
		_stage.Dragged = dragged;
		System.Action<PicassoPhotoGesture> wheeled = Wheeled;
		_stage.Wheeled = wheeled;
		System.Func<bool> clicked = PickFocus;
		_stage.Clicked = clicked;
		_viewer = _workspace.Stage.AddChild( new PicassoPhotoViewer() );
		System.Action viewerClosed = () => _root.SetClass( "viewing", false );
		_viewer.Closed = viewerClosed;
		System.Action photosChanged = () =>
		{
			_strip.Hidden = _viewer.Deleting;
			_strip.Refresh();
		};
		_viewer.PhotosChanged = photosChanged;

		// The bar: hide the tools, undo, redo (the workspace's close after them)
		System.Action hide = ToggleTools;
		_workspace.BarTools.AddChild( new PicassoIconButton( "preview-off", "Hide the tools", "H", hide ) );
		System.Action undo = () => Restore( _history.Undo() );
		_undo = _workspace.BarTools.AddChild( new PicassoIconButton( "undo", "Undo", "Ctrl+Z", undo ) );
		System.Action redo = () => Restore( _history.Redo() );
		_redo = _workspace.BarTools.AddChild( new PicassoIconButton( "redo", "Redo", "Ctrl+Y", redo ) );

		// The bottom: the newest photos, then the timer and the shutter at the right
		var bottom = _workspace.BottomDock.AddChild<Sandbox.UI.Panel>( "photo-bottom" );
		_strip = bottom.AddChild( new PicassoPhotoStrip() );
		System.Action<string> opened = file =>
		{
			_viewer.Open( file );
			_root.SetClass( "viewing", true );
		};
		_strip.Opened = opened;
		bottom.AddChild<Sandbox.UI.Panel>( "photo-spacer" );
		var timer = bottom.AddChild( new PicassoSegmented() );
		timer.AddClass( "photo-timer" );
		timer.Add( "0", "Now", "", "Takes the photo at once" );
		timer.Add( "3", "3 s", "timer", "Takes the photo after 3 seconds" );
		timer.Add( "10", "10 s", "timer", "Takes the photo after 10 seconds" );
		timer.Set( _timer, false );
		System.Action<string> timed = value =>
		{
			_timer = value;
			PicassoUiMemory.Set( TimerMemory, value );
		};
		timer.Changed = timed;
		System.Action take = TakePhoto;
		_shutter = bottom.AddChild( new PicassoButton( "Take photo", "primary", take ) );
		_shutter.AddClass( "photo-shutter" );
		_shutter.Tooltip = "Take photo (Space)";

		// Over everything: the countdown, a line saying what a click does now, and the way back to hidden tools
		_count = _root.AddChild( new Sandbox.UI.Label( "" ) );
		_count.AddClass( "photo-count" );
		_note = _root.AddChild( new Sandbox.UI.Label( "" ) );
		_note.AddClass( "photo-note" );
		System.Action show = ToggleTools;
		_root.AddChild( new PicassoIconButton( "preview", "Show the tools", "H", show ) ).AddClass( "photo-show-tools" );

		Controls();
	}

	// The right dock's sections. Never made again from inside one of its own controls' callbacks (that deleted the
	// control being used): a change that needs them again asks, and the next frame makes them
	void Controls()
	{
		_controlsWanted = false;
		var dock = _workspace.RightDock;
		dock.DeleteChildren( true );
		_fovSlider = null;
		var help = dock.AddChild( new Sandbox.UI.Label( "Drag to orbit, right-drag to pan, wheel to zoom. Shift is finer." ) );
		help.AddClass( "photo-help" );

		var camera = dock.AddChild( new PicassoPropertySection( "Camera", true ) );
		_fovSlider = Slider( camera, "Angle", 10f, 120f, 60f, "°", _look.Fov, v => _look.Fov = v );
		camera.Rows[camera.Rows.Count - 1].SetTip( "Field of view: how wide the camera sees (Ctrl + wheel)" );
		Slider( camera, "Roll", -45f, 45f, 0f, "°", _look.Roll, v => _look.Roll = v );
		System.Action frame = FrameCharacter;
		var framing = camera.Content.AddChild( new PicassoButton( "Frame your character", "secondary", frame ) );
		framing.Tooltip = "Puts the camera in front of you (Home)";

		var cut = dock.AddChild( new PicassoPropertySection( "Frame", true ) );
		Choice( cut, "Aspect", PicassoPhotoLook.AspectCount, i => PicassoPhotoLook.AspectAt( i ), i => PicassoPhotoLook.AspectNameAt( i ), _look.Aspect, v => _look.Aspect = v );
		Toggle( cut, "Thirds grid", false, _look.Grid, v => _look.Grid = v ).SetTip( "Lines to place things on; never in the photo" );

		var look = dock.AddChild( new PicassoPropertySection( "Look", true ) );
		Choice( look, "Filter", PicassoPhotoLook.MoodCount, i => PicassoPhotoLook.MoodAt( i ), i => PicassoPhotoLook.MoodNameAt( i ), _look.Mood, v => _look.Mood = v );
		Slider( look, "Strength", 0f, 1f, 1f, "%", _look.MoodAmount, v => _look.MoodAmount = v );
		Slider( look, "Vignette", 0f, 1f, 0.2f, "%", _look.Vignette, v => _look.Vignette = v );
		Slider( look, "Grain", 0f, 1f, 0f, "%", _look.Grain, v => _look.Grain = v );
		var styles = PicassoPostFxStyles.Names();
		Choice( look, "Style", styles.Count, i => i.ToString(), i => styles[i], _look.Style.ToString(), v => _look.Style = v.ToInt( 0 ) );
		Slider( look, "Style strength", 0f, 1f, 1f, "%", _look.StyleAmount, v => _look.StyleAmount = v );

		var lens = dock.AddChild( new PicassoPropertySection( "Lens", false ) );
		Toggle( lens, "Depth of field", false, _look.Focus, v => _look.Focus = v );
		Slider( lens, "Focus distance", 4f, 2000f, 80f, " in", _look.FocusDistance, v => _look.FocusDistance = v );
		Slider( lens, "Blur", 0f, 1f, 0.5f, "%", _look.Blur, v => _look.Blur = v );
		System.Action pick = () =>
		{
			_pickingFocus = !_pickingFocus;
			ShowNote();
		};
		var picking = lens.Content.AddChild( new PicassoButton( "Pick focus in the view", "secondary", pick ) );
		picking.Tooltip = "Then click what should be sharp; depth of field turns on";
		Slider( lens, "Exposure", -3f, 3f, 0f, "", _look.Exposure, v => _look.Exposure = v );

		PoseControls( dock.AddChild( new PicassoPropertySection( "Pose", false ) ) );

		var scene = dock.AddChild( new PicassoPropertySection( "Scene", false ) );
		Toggle( scene, "Hide your character", false, _look.HideCharacter, v => _look.HideCharacter = v );
		Toggle( scene, "Hide your weapon", true, _look.HideWeapon, v => _look.HideWeapon = v );
		Toggle( scene, "Hide other players", false, _look.HideOthers, v => _look.HideOthers = v );
		Choice( scene, "Light", PicassoPhotoLook.LightCount, i => PicassoPhotoLook.LightAt( i ), i => PicassoPhotoLook.LightNameAt( i ), _look.Light, v => _look.Light = v );
		Slider( scene, "Turn the light", -180f, 180f, 0f, "°", _look.LightTurn, v => _look.LightTurn = v );
		Choice( scene, "Background", PicassoPhotoLook.BackgroundCount, i => PicassoPhotoLook.BackgroundAt( i ), i => PicassoPhotoLook.BackgroundNameAt( i ), _look.Background, v => _look.Background = v );
		var colour = scene.Add( new PicassoPropertyRow( "Background colour", "colour" ) );
		colour.SetTip( "A colour as #RRGGBB, then Enter; shown with the A colour background" );
		var field = new PicassoTextField();
		field.AddClass( "picasso-field" );
		field.Text = _look.BackgroundColour;
		System.Action<Sandbox.UI.PanelEvent> typed = e =>
		{
			var text = (field.Text ?? "").Trim();
			if ( text.Length == 7 && text[0] == '#' && Color.Parse( text ) is not null ) Change( "Background colour", () => _look.BackgroundColour = text );
		};
		field.AddEventListener( "onsubmit", typed );
		colour.AddControl( field );
	}

	void PoseControls( PicassoPropertySection section )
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
			// Its frame and freeze start again with it
			_controlsWanted = true;
		};
		list.Changed = picked;
		var frame = section.Add( new PicassoPropertyRow( "Frame", "slider" ) );
		frame.SetTip( "Holds the emote at this moment" );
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
		Choice( section, "Expression", PicassoPhotoExpression.Count, i => PicassoPhotoExpression.IdAt( i ), i => PicassoPhotoExpression.NameAt( i ), _look.Expression, v => _look.Expression = v );
		var freeze = Toggle( section, "Freeze time", false, _look.Freeze, v => _look.Freeze = v );
		freeze.SetTip( Networking.IsActive ? "Stops your emote; others keep moving on a server" : "Stops your emote and the world" );
	}

	PicassoSlider Slider( PicassoPropertySection section, string title, float min, float max, float byDefault, string unit, float value, System.Action<float> set )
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
		return slider;
	}

	PicassoPropertyRow Toggle( PicassoPropertySection section, string title, bool byDefault, bool value, System.Action<bool> set )
	{
		var row = section.Add( new PicassoPropertyRow( title, "toggle" ) );
		var toggle = row.AddToggle();
		toggle.Default = byDefault;
		toggle.Set( value, false );
		System.Action<bool> flipped = v => Change( title, () => set( v ) );
		toggle.Changed = flipped;
		return row;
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

	void ToggleTools()
	{
		_toolsHidden = !_toolsHidden;
		_root.SetClass( "tools-hidden", _toolsHidden );
	}

	// What a click in the view does now, when it isn't the camera's
	void ShowNote()
	{
		_note.Text = _pickingFocus ? "Click what should be sharp (Esc cancels)" : "";
		_root.SetClass( "picking", _pickingFocus );
	}

	// ------------------------------------------------------------------ the camera, by mouse

	void Dragged( PicassoPhotoGesture gesture )
	{
		var k = gesture.Shift ? FineScale : 1f;
		var orbit = gesture.Orbit;
		var delta = gesture.Delta;
		if ( orbit )
		{
			_view.yaw -= delta.x * OrbitSpeed * k;
			_view.pitch = Math.Clamp( _view.pitch + delta.y * OrbitSpeed * k, -89f, 89f );
			return;
		}
		var facing = Rotation.From( new Angles( _view.pitch, _view.yaw, 0f ) );
		var step = _orbitDistance * PanSpeed * k;
		_orbitAt += (facing.Right * -delta.x + facing.Up * delta.y) * step;
	}

	void Wheeled( PicassoPhotoGesture gesture )
	{
		var k = gesture.Shift ? FineScale : 1f;
		var amount = gesture.Amount;
		if ( gesture.Ctrl )
		{
			var fov = Math.Clamp( _look.Fov - amount * 3f * k, 10f, 120f );
			Rest( "Angle", () => _look.Fov = fov );
			if ( _fovSlider is not null && _fovSlider.IsValid() ) _fovSlider.Set( fov, false );
			return;
		}
		_orbitDistance = Math.Clamp( _orbitDistance * (amount > 0f ? 1f - 0.1f * k : 1f + 0.1f * k), 8f, 3000f );
	}

	// A click in the view while picking the focus: what is under it becomes sharp
	bool PickFocus()
	{
		if ( !_pickingFocus || !_camera.IsValid() ) return false;
		var ray = _camera.ScreenPixelToRay( Mouse.Position );
		var trace = Scene.Trace.Ray( ray, 20000f ).UseHitboxes().Run();
		var at = trace.Hit ? trace.HitPosition : _orbitAt;
		var distance = MathF.Max( 4f, Vector3.Dot( at - _camera.WorldPosition, _camera.WorldRotation.Forward ) );
		_pickingFocus = false;
		ShowNote();
		Change( "Focus", () =>
		{
			_look.Focus = true;
			_look.FocusDistance = distance;
		} );
		_controlsWanted = true;
		return true;
	}

	// ------------------------------------------------------------------ undo

	string Snapshot() => Json.Serialize( _look );

	void Change( string label, System.Action change )
	{
		FlushRest();
		var before = Snapshot();
		change();
		Apply();
		_history.Record( label, before, Snapshot() );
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
		PicassoPhotoLook look = null;
		try
		{
			look = Json.Deserialize<PicassoPhotoLook>( snapshot );
		}
		catch ( Exception )
		{
			look = null;
		}
		if ( look is null ) return false;
		look.Tidy();
		_look = look;
		Apply();
		// The controls show it from the next frame (this may be one of them being clicked)
		_controlsWanted = true;
		return true;
	}

	// ------------------------------------------------------------------ each frame

	protected override void OnUpdate()
	{
		base.OnUpdate();
		if ( _given || _camera is null || !_camera.IsValid() ) return;
		if ( _player.IsValid() )
		{
			_player.UseInputControls = false;
			_player.UseLookControls = false;
			_player.UseCameraControls = false;
			_player.ThirdPerson = true;
		}
		// A menu opened over photo mode (Sandbox's C menu, the menu key's system): photo mode gives way
		foreach ( var menu in _menus )
		{
			if ( !menu.IsValid() || !menu.GameObject.Enabled ) continue;
			Leave( false );
			return;
		}
		HideHud( true );
		Keys();
		if ( Leaving ) return;
		if ( _controlsWanted && _workspace is not null ) Controls();
		if ( _restLabel != "" && RealTime.Now - _restAt > SnapshotRestSeconds && (_stage is null || !_stage.Dragging) ) FlushRest();
		if ( _undo is not null && _history.Version != _versionShown )
		{
			_versionShown = _history.Version;
			_undo.SetEnabled( _history.CanUndo, "Nothing to undo" );
			_redo.SetEnabled( _history.CanRedo, "Nothing to redo" );
		}
		if ( _countdown >= 0f ) Countdown();
		if ( _capturing ) Capture();
		Move();
		if ( _frame is not null ) _frame.Show( _look.Aspect, _look.Grid );
		// Hidden things stay hidden (a weapon drawn, a player joining)
		if ( _look.HideOthers ) ShowOthers( false );
		var body = Poses.Body;
		if ( body is not null && body.IsValid() && body.Enabled == _look.HideCharacter ) body.Enabled = !_look.HideCharacter;
	}

	// Keys while nothing in photo mode has the keyboard (else they come typed, through the root). Photo mode's key is
	// the pose system's and the menu's key the menu system's: each closes photo mode itself, so neither reopens it
	void Keys()
	{
		if ( Input.Keyboard.Pressed( "escape" ) )
		{
			Escape();
			return;
		}
		var ctrl = Input.Keyboard.Down( "ctrl" );
		if ( Input.Keyboard.Pressed( "z" ) ) Key( "z", ctrl, false );
		if ( Input.Keyboard.Pressed( "y" ) ) Key( "y", ctrl, false );
		if ( Input.Keyboard.Pressed( "h" ) ) Key( "h", ctrl, false );
		if ( Input.Keyboard.Pressed( "space" ) ) Key( "space", ctrl, false );
		if ( Input.Keyboard.Pressed( "home" ) ) Key( "home", ctrl, false );
		if ( Input.Keyboard.Pressed( "left" ) ) Key( "left", ctrl, false );
		if ( Input.Keyboard.Pressed( "right" ) ) Key( "right", ctrl, false );
		if ( Input.Keyboard.Pressed( "delete" ) ) Key( "delete", ctrl, false );
	}

	// A key, from the game's keyboard or typed (only typed are photo mode's and the menu's keys ours: the game's
	// keyboard is quiet then, so their systems don't see them)
	void Key( string button, bool ctrl, bool typed )
	{
		if ( Leaving ) return;
		var photoKey = Poses.Prefs.PhotoKey;
		if ( typed && !ctrl && RealTime.Now - _openedAt > 0.25f && ((photoKey != "" && button == photoKey) || button == PicassoMenuKeyBinding.Key()) )
		{
			Leave( false );
			return;
		}
		if ( _viewer is not null && _viewer.Key( button ) ) return;
		if ( ctrl && button == "z" ) Restore( _history.Undo() );
		else if ( ctrl && button == "y" ) Restore( _history.Redo() );
		else if ( ctrl ) return;
		else if ( button == "h" ) ToggleTools();
		else if ( button == "space" || button == "enter" ) TakePhoto();
		else if ( button == "home" ) FrameCharacter();
	}

	// Escape backs out one thing at a time, then leaves (to the menu when it came from there)
	void Escape()
	{
		// The game's keyboard and the panel's event can both bring one press
		if ( RealTime.Now - _escapeAt < 0.1f ) return;
		_escapeAt = RealTime.Now;
		if ( Leaving || Panel is null ) return;
		if ( PicassoLayer.CloseTop( Panel ) ) return;
		if ( _countdown >= 0f )
		{
			_countdown = -1f;
			_count.Text = "";
			return;
		}
		if ( _viewer is not null && _viewer.Key( "escape" ) ) return;
		if ( _pickingFocus )
		{
			_pickingFocus = false;
			ShowNote();
			return;
		}
		if ( _toolsHidden )
		{
			ToggleTools();
			return;
		}
		Leave( true );
	}

	// The camera round its pivot, by real time (a frozen scene still moves the camera)
	void Move()
	{
		var facing = Rotation.From( new Angles( _view.pitch, _view.yaw, 0f ) );
		_camera.WorldPosition = _orbitAt - facing.Forward * _orbitDistance;
		_camera.WorldRotation = Rotation.From( new Angles( _view.pitch, _view.yaw, _look.Roll ) );
	}

	// The look onto the camera, lights, face and scene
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
		Grade();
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
		ShowExpression( _look.Expression );
		ShowStyle( true );

		// Background: the world, or only you, your props and the lights before a colour
		var colour = _look.Background == "colour";
		var tagged = colour ? 1 : 0;
		if ( tagged != _taggedFor )
		{
			_taggedFor = tagged;
			Tag( colour );
		}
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

	// The filter's grade, made again only when the filter or its strength changed
	void Grade()
	{
		if ( _look.Mood == _gradedMood && _look.MoodAmount == _gradedAmount ) return;
		_gradedMood = _look.Mood;
		_gradedAmount = _look.MoodAmount;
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
	}

	// The face: the expression's morphs on your body (the one a pose drives); "" gives the face back to the pose
	void ShowExpression( string id )
	{
		if ( id == _expressionShown ) return;
		_expressionShown = id;
		var poses = Poses;
		var shown = poses.Body;
		var body = shown is not null && shown.IsValid() ? PicassoPoseSystem.Driven( shown ) : null;
		if ( body is not null && body.IsValid() )
			foreach ( var name in _expressionMorphs ) body.Morphs.Clear( name );
		_expressionMorphs.Clear();
		// A held pose's own face comes back under it
		if ( poses.Mine.Active && poses.Mine.Pose is not null ) poses.Mine.Face( poses.Mine.Pose.Face );
		if ( id == "" || body is null || !body.IsValid() ) return;
		var names = body.Morphs.Names;
		var morphs = PicassoPhotoExpression.MorphsOf( id );
		var weights = PicassoPhotoExpression.WeightsOf( id );
		for ( int i = 0; i < morphs.Length; i++ )
		{
			if ( !names.Contains( morphs[i] ) ) continue;
			body.Morphs.Set( morphs[i], weights[i] );
			_expressionMorphs.Add( morphs[i] );
		}
	}

	// The picture style through Picasso's post-processing: the look you have in play with the style on top, shown as a
	// preview (never saved); none gives your own look back
	void ShowStyle( bool on )
	{
		var fx = Scene.GetSystem<PicassoPostFxSystem>();
		if ( fx is null ) return;
		if ( !on || _look.Style <= 0 )
		{
			if ( _styleLook is not null ) fx.EndPreview();
			_styleLook = null;
			return;
		}
		if ( _styleLook is null )
		{
			_styleLook = new PicassoPostFxLook();
			var showing = fx.Showing;
			if ( showing is not null ) _styleLook.CopyFrom( showing );
		}
		_styleLook.Style = _look.Style;
		_styleLook.StyleAmount = _look.StyleAmount;
		_styleLook.Clamp();
		fx.Preview( _styleLook );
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

	/// <summary>The shutter (Take photo, Space): now, or after the timer.</summary>
	public void TakePhoto()
	{
		if ( _capturing || _countdown >= 0f ) return;
		FlushRest();
		var seconds = _timer.ToFloat( 0f );
		if ( seconds > 0f )
		{
			_countdown = seconds;
			return;
		}
		Shoot();
	}

	void Shoot()
	{
		if ( _stage is not null ) _stage.Stop();
		_capturing = true;
		_captureFrames = 0;
		if ( Panel is not null ) Panel.SetClass( "photo-capturing", true );
	}

	void Countdown()
	{
		_countdown -= RealTime.Delta;
		var left = (int)MathF.Ceiling( _countdown );
		var text = left > 0 ? left.ToString() : "";
		if ( _count.Text != text ) _count.Text = text;
		if ( _countdown > 0f ) return;
		_countdown = -1f;
		_count.Text = "";
		Shoot();
	}

	// A frame with the tools gone, then the camera drawn without the UI and cut to the frame
	void Capture()
	{
		if ( _captureFrames++ < 1 ) return;
		_capturing = false;
		if ( Panel is not null ) Panel.SetClass( "photo-capturing", false );
		var width = (int)Screen.Width;
		var height = (int)Screen.Height;
		if ( width <= 0 || height <= 0 || !_camera.IsValid() ) return;
		var bitmap = new Bitmap( width, height );
		_camera.RenderToBitmap( bitmap, false );
		var frame = PicassoPhotoLook.FrameOf( _look.Aspect, width, height );
		if ( frame[2] != width || frame[3] != height )
		{
			var cut = bitmap.Crop( new Rect( frame[0], frame[1], frame[2], frame[3] ) );
			bitmap.Dispose();
			bitmap = cut;
		}
		var png = bitmap.ToPng();
		bitmap.Dispose();
		PicassoPhotos.Write( png, System.DateTime.Now );
		PicassoUiSound.Confirm();
		if ( _strip is not null && _strip.IsValid() ) _strip.Refresh();
		if ( _root is not null ) PicassoMotion.Sweep( _workspace.BottomDock );
	}
}
