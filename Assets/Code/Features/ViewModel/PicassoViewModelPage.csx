/// <summary>
/// The View model workspace: the whole screen, your view model (arms and weapon, exactly as the game shows them in
/// first person) on the studio stage in the middle, the camera round it; F (or the bar's camera icon) looks through
/// your eyes in the studio instead. Built for a few big moves first:
/// - Left dock, Looks: the four presets as tiles (Default, Classic, Minimal, Competitive), then your saved skins (click
///   uses with Undo; double-click renames; the row's More icon or a right-click for Rename, Save over, Publish, Delete).
/// - The stage: drag anywhere in the 3D view to move the view model (in the view's own plane), right drag to tilt it,
///   the wheel over it to size it (Shift ten times finer); a callout on it names the weapon and lights while the mouse
///   is over it; a strip at the bottom says so and holds Reset place (with Undo).
/// - Right dock: five plain controls (Field of view, Size, Motion = bob and sway together, Hide arms, My model's arms),
///   then Advanced (folded, remembered): Position, Tilt, Bob, Sway and Trail apart, Hide everything, the arms' colour
///   and finish, hand effects. Its foot: Reset (secondary) and Save as skin (primary, named in place).
/// - The bar: Every weapon | This weapon (whose settings you edit, while a weapon is held), first person, the code.
/// Nothing here is sent to anyone: your view model is yours alone.
/// </summary>
public sealed class PicassoViewModelPage : PicassoWorkspace
{
	const string StyleSheetPath = "/Code/Features/ViewModel/PicassoViewModelPage.scss";
	const string ControlsPath = "/Code/Core/Controls/PicassoControls.scss";
	const string Kind = "viewmodel";
	// First person: a drag's inches per pixel are measured this far (inches) ahead of the eye, about where the weapon is
	const float EyeDepth = 16f;
	// Size per wheel notch (Shift: a tenth)
	const float SizeStep = 0.05f;
	// The wheel sizes the view model within its radius times this; further out it zooms the camera
	const float WheelReach = 1.2f;
	// The callout: the gap round the reticle, the flat tail and the least run of its leader (UI units)
	const float ReticleClear = 8f;
	const float TailLength = 24f;
	const float LeastReach = 64f;
	const float MostReach = 280f;
	// A right drag: degrees per pixel, and how far (pixels) it moves before it tilts rather than opening the menu
	const float TiltPerPixel = 0.25f;
	const float TiltSlop = 6f;

	Scene _scene;
	PicassoViewModelSystem _system;
	string _key = "";
	int _versionShown = -1;
	int _renaming = -1;
	string _armsShown = "";
	bool _eyeShown;

	// Bar
	PicassoSegmented _scope;
	PicassoIconButton _eyeButton;

	// Looks (left dock)
	List<Sandbox.UI.Panel> _lookChips = new List<Sandbox.UI.Panel>();
	List<string> _lookValues = new List<string>();

	// Settings (right dock): the sliders a drag or the wheel moves, set again once it ends
	PicassoSlider _size;
	PicassoSlider _forward;
	PicassoSlider _left;
	PicassoSlider _up;
	PicassoSlider _pitch;
	PicassoSlider _yaw;
	PicassoPropertySection _advanced;

	// Stage: the callout on the view model, the strip of how-to, the empty state
	Sandbox.UI.Panel _callout;
	Sandbox.UI.Panel _reticle;
	Sandbox.UI.Panel _leg;
	Sandbox.UI.Panel _tail;
	Sandbox.UI.Panel _tagAt;
	Sandbox.UI.Label _tagName;
	PicassoButton _resetPlace;
	Sandbox.UI.Panel _strip;
	Sandbox.UI.Panel _empty;
	bool _calloutShown;
	bool _hoverShown;
	bool _onRight;
	Vector2 _anchorShown = new Vector2( -1f, -1f );
	float _reachShown = -1f;

	// A drag in the 3D view moving the view model
	bool _dragging;
	// A right drag tilting it (a right click that doesn't move stays the 3D context menu)
	bool _tilting;
	float _tiltTravel;
	Vector2 _lastMouse;

	public PicassoViewModelPage( Scene scene )
	{
		_scene = scene;
		_system = scene.GetSystem<PicassoViewModelSystem>();
		Title = "View model";
		StyleSheet.Load( ControlsPath );
		StyleSheet.Load( StyleSheetPath );
		AddClass( "picasso-viewmodel" );

		_scope = BarTools.AddChild( new PicassoSegmented() );
		_scope.AddClass( "vm-scope" );
		_scope.Add( "all", "Every weapon", "", "These settings go on every weapon" );
		_scope.Add( "own", "This weapon", "", "Only the weapon you hold keeps these; other weapons take the rest" );
		System.Action<string> flip = Scope;
		_scope.Changed = flip;
		System.Action toggleEye = ToggleEye;
		_eyeButton = BarTools.AddChild( new PicassoIconButton( "camera", "First person", "F", toggleEye ) );
		System.Action openCode = OpenCode;
		BarTools.AddChild( new PicassoIconButton( "code", "Edit as code", "", openCode ) );

		BuildStage();

		World = new PicassoWorldInput();
		System.Action<PicassoKey> key = Key;
		World.Key = key;
		System.Action<string> pressed = Pressed;
		World.Pressed = pressed;
		System.Action<string> released = Released;
		World.Released = released;
		System.Func<float, bool> wheel = Wheel;
		World.Wheel = wheel;
		System.Action<PicassoContextMenu> menu = WorldMenu;
		World.Menu = menu;
		System.Func<bool> busy = () => _tilting && _tiltTravel > TiltSlop;
		World.Busy = busy;
		Rebuild();
	}

	/// <summary>The 3D view's mouse and keys: drag moves the view model, the wheel over it sizes it, F looks through your eyes.</summary>
	public PicassoWorldInput World { get; private set; }

	/// <summary>Go back: a rename in progress first, then first person back to the stage; false when there is nothing to go back from.</summary>
	public bool Back()
	{
		if ( _renaming >= 0 )
		{
			_renaming = -1;
			Rebuild();
			return true;
		}
		if ( _system is null || !_system.EyeView ) return false;
		_system.EyeView = false;
		return true;
	}

	public override void Tick()
	{
		base.Tick();
		if ( _system is null ) return;
		// Another weapon in your hands, other arms, or a change from elsewhere (code, the workshop): shown again (the
		// page's own edits keep the version they made: a slider isn't rebuilt under the mouse, nor during a drag)
		if ( _system.HeldKey != _key || _system.ArmsModel != _armsShown || (_system.Version != _versionShown && _renaming < 0 && !_dragging && !_tilting) ) Rebuild();
		if ( _system.EyeView != _eyeShown ) ShowEye();
		Drag();
		PlaceCallout();
	}

	// ------------------------------------------------------------------ the 3D view

	void Key( PicassoKey key )
	{
		if ( key.Button != "f" || key.Ctrl || key.Alt || key.Shift || _system is null || _key == "" ) return;
		key.Used = true;
		_system.EyeView = !_system.EyeView;
	}

	void ToggleEye()
	{
		if ( _system is null || _key == "" ) return;
		_system.EyeView = !_system.EyeView;
	}

	// The camera icon: lit while you look through your eyes
	void ShowEye()
	{
		_eyeShown = _system is not null && _system.EyeView;
		_eyeButton.Active = _eyeShown;
		_eyeButton.Rename( _eyeShown ? "Back to the stage" : "First person" );
	}

	// A left press anywhere in the 3D view starts moving the view model, a right press tilting it
	void Pressed( string button )
	{
		if ( _system is null || _key == "" ) return;
		if ( !_system.EyeView && !_system.OnStage ) return;
		if ( button == "left" ) _dragging = true;
		else if ( button == "right" )
		{
			_tilting = true;
			_tiltTravel = 0f;
		}
		else return;
		_lastMouse = Mouse.Position;
	}

	void Released( string button )
	{
		if ( button == "left" && _dragging ) _dragging = false;
		else if ( button == "right" && _tilting ) _tilting = false;
		else return;
		ShowPlace();
	}

	// The mouse's move since last frame, while a drag runs
	void Drag()
	{
		if ( !_dragging && !_tilting ) return;
		var mouse = Mouse.Position;
		var moved = mouse - _lastMouse;
		_lastMouse = mouse;
		if ( moved.x == 0f && moved.y == 0f ) return;
		if ( _tilting )
		{
			_tiltTravel += moved.Length;
			if ( _tiltTravel <= TiltSlop ) return;
		}
		MoveBy( moved, _tilting, Input.Keyboard.Down( "shift" ) );
	}

	/// <summary>
	/// What a drag of <paramref name="pixels"/> (screen) does, as the mouse does it. Moving: inches in the view's plane
	/// at the view model's depth, then in the eyes' frame the settings are in (forward, left, up). Tilting
	/// (<paramref name="tilt"/>, the right button): across turns it (yaw), up and down pitches it. <paramref name="fine"/>:
	/// a tenth (Shift).
	/// </summary>
	public void MoveBy( Vector2 pixels, bool tilt, bool fine )
	{
		if ( _system is null || _key == "" ) return;
		var share = fine ? 0.1f : 1f;
		var target = Target();
		if ( tilt )
		{
			var most = PicassoViewModelSettings.MostTilt;
			target.Yaw = Math.Clamp( target.Yaw - pixels.x * TiltPerPixel * share, -most, most );
			target.Pitch = Math.Clamp( target.Pitch + pixels.y * TiltPerPixel * share, -most, most );
			Edited();
			return;
		}
		var camera = _scene.Camera;
		if ( camera is null || !camera.IsValid() ) return;
		var eye = _system.EyeView;
		var turn = camera.WorldRotation;
		var at = eye ? camera.WorldPosition + turn.Forward * EyeDepth : _system.StagePivot;
		var perInch = PixelsPerInch( camera, at );
		if ( perInch <= 0.01f ) return;
		var world = (turn.Right * pixels.x - turn.Up * pixels.y) * (share / perInch);
		var frame = eye ? turn : _system.StageEyeTurn;
		var reach = PicassoViewModelSettings.MostOffset;
		target.Forward = Math.Clamp( target.Forward + Vector3.Dot( world, frame.Forward ), -reach, reach );
		target.Left = Math.Clamp( target.Left + Vector3.Dot( world, frame.Left ), -reach, reach );
		target.Up = Math.Clamp( target.Up + Vector3.Dot( world, frame.Up ), -reach, reach );
		Edited();
	}

	// The wheel over the view model sizes it (anywhere in first person); elsewhere it stays the camera's zoom
	bool Wheel( float notches )
	{
		if ( _system is null || _key == "" || !OverViewModel() ) return false;
		var fine = Input.Keyboard.Down( "shift" ) ? 0.1f : 1f;
		var target = Target();
		target.Scale = Math.Clamp( target.Scale - notches * SizeStep * fine, PicassoViewModelSettings.MinScale, PicassoViewModelSettings.MaxScale );
		Edited();
		_size?.Set( target.Scale, false );
		return true;
	}

	// Right-click in the 3D view: the stage's own actions
	void WorldMenu( PicassoContextMenu menu )
	{
		if ( _system is null || _key == "" ) return;
		System.Action reset = ResetPlace;
		menu.Add( "reset", "Reset place", "", Placed(), "It is where the game holds it", reset );
		System.Action eye = ToggleEye;
		menu.Add( "camera", _system.EyeView ? "Back to the stage" : "First person", "F", true, "", eye );
	}

	bool OverViewModel()
	{
		if ( _system.EyeView ) return true;
		if ( !_system.OnStage ) return false;
		var camera = _scene.Camera;
		if ( camera is null || !camera.IsValid() ) return false;
		var pivot = _system.StagePivot;
		if ( Vector3.Dot( camera.WorldRotation.Forward, pivot - camera.WorldPosition ) <= 0f ) return false;
		var at = camera.PointToScreenPixels( pivot );
		var reach = _system.StageRadius * PixelsPerInch( camera, pivot ) * WheelReach;
		return (Mouse.Position - at).Length <= reach;
	}

	static float PixelsPerInch( CameraComponent camera, Vector3 at ) =>
		(camera.PointToScreenPixels( at + camera.WorldRotation.Up ) - camera.PointToScreenPixels( at )).Length;

	// ------------------------------------------------------------------ the stage

	void BuildStage()
	{
		_callout = Stage.AddChild<Sandbox.UI.Panel>( "vm-callout" );
		_leg = _callout.AddChild<Sandbox.UI.Panel>( "vm-leg" );
		_tail = _callout.AddChild<Sandbox.UI.Panel>( "vm-tail" );
		_reticle = _callout.AddChild<Sandbox.UI.Panel>( "vm-reticle" );
		_tagAt = _callout.AddChild<Sandbox.UI.Panel>( "vm-tag-at" );
		var tag = _tagAt.AddChild<Sandbox.UI.Panel>( "vm-tag" );
		tag.AddChild( new Sandbox.UI.Label( "View model" ) ).AddClass( "vm-tag-type" );
		_tagName = tag.AddChild( new Sandbox.UI.Label( "" ) );
		_tagName.AddClass( "vm-tag-name" );
		PicassoText.Clip( _tagName );

		_strip = Stage.AddChild<Sandbox.UI.Panel>( "vm-strip" );
		BottomStrips.Add( _strip );
		var strip = _strip.AddChild<Sandbox.UI.Panel>( "vm-strip-box" );
		strip.AddChild( new Sandbox.UI.Label( "Drag to move" ) ).AddClass( "vm-strip-text" );
		PicassoText.Separator( strip );
		strip.AddChild( new Sandbox.UI.Label( "Right drag to tilt" ) ).AddClass( "vm-strip-text" );
		PicassoText.Separator( strip );
		strip.AddChild( new Sandbox.UI.Label( "Scroll on it to size" ) ).AddClass( "vm-strip-text" );
		PicassoText.Separator( strip );
		strip.AddChild( new Sandbox.UI.Label( "Shift: finer" ) ).AddClass( "vm-strip-text" );
		System.Action reset = ResetPlace;
		_resetPlace = strip.AddChild( new PicassoButton( "Reset place", "ghost", reset ) );

		_empty = Stage.AddChild<Sandbox.UI.Panel>( "vm-empty" );
		_empty.AddChild( new Sandbox.UI.Label( "No weapon in your hands" ) ).AddClass( "vm-empty-title" );
		_empty.AddChild( new Sandbox.UI.Label( "Your view model shows here while you hold a weapon. Looks and settings you pick now still go on every weapon." ) ).AddClass( "vm-empty-text" );
		System.Action leave = Leave;
		_empty.AddChild( new PicassoButton( "Close view model", "secondary", leave ) );
	}

	// The callout on the view model: a reticle on its middle, a 1px leader out past its edge, a flat tail and the
	// label (type line over the weapon's name). Restyled only when it moved half a unit
	void PlaceCallout()
	{
		var camera = _scene.Camera;
		var shown = _key != "" && !_system.EyeView && _system.OnStage && camera is not null && camera.IsValid();
		if ( shown && Vector3.Dot( camera.WorldRotation.Forward, _system.StagePivot - camera.WorldPosition ) <= 0f ) shown = false;
		if ( shown != _calloutShown )
		{
			_calloutShown = shown;
			_callout.SetClass( "shown", shown );
		}
		var hover = shown && (_dragging || _tilting || (MouseOwner is null && OverViewModel()));
		if ( hover != _hoverShown )
		{
			_hoverShown = hover;
			_callout.SetClass( "hover", hover );
		}
		if ( !shown ) return;

		var rect = Stage.Box.Rect;
		var scale = Stage.ScaleFromScreen;
		var screen = camera.PointToScreenPixels( _system.StagePivot );
		var anchor = new Vector2( (screen.x - rect.Left) * scale, (screen.y - rect.Top) * scale );
		// The label above the view model, clear of the arms and weapon (about half its radius up), never far across the stage
		var reach = Math.Clamp( _system.StageRadius * PixelsPerInch( camera, _system.StagePivot ) * scale * 0.45f, LeastReach, MostReach );
		if ( MathF.Abs( anchor.x - _anchorShown.x ) < 0.5f && MathF.Abs( anchor.y - _anchorShown.y ) < 0.5f && MathF.Abs( reach - _reachShown ) < 0.5f ) return;
		_anchorShown = anchor;
		_reachShown = reach;

		// The leader rises and leans away from the middle: up-left, or up-right when the view model stands in the stage's left third
		var width = rect.Width * scale;
		var onRight = anchor.x < width * 0.35f;
		if ( onRight != _onRight )
		{
			_onRight = onRight;
			_callout.SetClass( "on-right", onRight );
		}
		var side = onRight ? 1f : -1f;
		var elbow = new Vector2( anchor.x + side * reach * 0.3f, MathF.Max( anchor.y - reach, 24f ) );
		var run = elbow - anchor;
		var length = run.Length;
		var direction = length > 0.01f ? run / length : new Vector2( side, 0f );

		_reticle.Style.Left = Sandbox.UI.Length.Pixels( anchor.x );
		_reticle.Style.Top = Sandbox.UI.Length.Pixels( anchor.y );
		var start = anchor + direction * ReticleClear;
		_leg.Style.Left = Sandbox.UI.Length.Pixels( start.x );
		_leg.Style.Top = Sandbox.UI.Length.Pixels( start.y );
		_leg.Style.Width = Sandbox.UI.Length.Pixels( MathF.Max( 0f, length - ReticleClear ) );
		// The leader's angle: a whole degree, so the transform string changes only when the angle does
		var degrees = (int)MathF.Round( MathF.Atan2( run.y, run.x ) * 180f / MathF.PI );
		if ( degrees != _degreesShown )
		{
			_degreesShown = degrees;
			_leg.Style.Set( "transform", "rotate( " + degrees + "deg )" );
		}
		_tail.Style.Left = Sandbox.UI.Length.Pixels( onRight ? elbow.x : elbow.x - TailLength );
		_tail.Style.Top = Sandbox.UI.Length.Pixels( elbow.y );
		_tagAt.Style.Left = Sandbox.UI.Length.Pixels( elbow.x + side * (TailLength + 4f) );
		_tagAt.Style.Top = Sandbox.UI.Length.Pixels( elbow.y );
	}

	int _degreesShown = int.MinValue;

	// The stage's parts for what you hold now
	void ShowStage()
	{
		var held = _key != "";
		_empty.SetClass( "shown", !held );
		_strip.SetClass( "hidden", !held );
		_tagName.Text = held ? NameHeld() : "";
		_resetPlace.SetEnabled( Placed(), "It is where the game holds it" );
	}

	string NameHeld()
	{
		var held = _system.HeldName();
		return held == "" ? "Your weapon" : held;
	}

	// Whether the view model is moved, sized or tilted off where the game holds it
	bool Placed()
	{
		if ( _system is null ) return false;
		var s = Target();
		return s.Forward != 0f || s.Left != 0f || s.Up != 0f || s.Pitch != 0f || s.Yaw != 0f || s.Roll != 0f || s.Scale != 1f;
	}

	/// <summary>Reset place: the view model back where the game holds it (offset, tilt, size), with Undo.</summary>
	public void ResetPlace()
	{
		if ( !Placed() ) return;
		var key = _key;
		var before = Target().Copy();
		var target = Target();
		target.Forward = 0f;
		target.Left = 0f;
		target.Up = 0f;
		target.Pitch = 0f;
		target.Yaw = 0f;
		target.Roll = 0f;
		target.Scale = 1f;
		_system.Changed();
		System.Action undo = () =>
		{
			_system.Look.For( key ).CopyFrom( before );
			_system.Changed();
		};
		PicassoToasts.Show( this, "Back where the game holds it", "ok", "Undo", undo );
		Rebuild();
	}

	// After a drag: the numbers under Advanced show where it went
	void ShowPlace()
	{
		var target = Target();
		_forward?.Set( target.Forward, false );
		_left?.Set( target.Left, false );
		_up?.Set( target.Up, false );
		_pitch?.Set( target.Pitch, false );
		_yaw?.Set( target.Yaw, false );
		_size?.Set( target.Scale, false );
		_resetPlace.SetEnabled( Placed(), "It is where the game holds it" );
	}

	// ------------------------------------------------------------------ building

	void Rebuild()
	{
		_key = _system is null ? "" : _system.HeldKey;
		_armsShown = _system is null ? "" : _system.ArmsModel;
		_versionShown = _system is null ? 0 : _system.Version;
		_lookChips.Clear();
		_lookValues.Clear();
		_size = null;
		_forward = null;
		_left = null;
		_up = null;
		_pitch = null;
		_yaw = null;
		_advanced = null;
		LeftDock.DeleteChildren( true );
		RightDock.DeleteChildren( true );
		ShowEye();
		_eyeButton.SetEnabled( _system is not null && _key != "", "Hold a weapon first" );
		if ( _system is null ) return;

		var look = _system.Look;
		_scope.SetClass( "hidden", _key == "" );
		_scope.Set( look.Own( _key ) is not null ? "own" : "all", false );
		_scope.Tooltip = _key == "" ? "" : "Settings for every weapon, or for your " + NameHeld() + " alone";
		ShowStage();

		LooksDock();
		SettingsDock( look );
		ShowPicked();
	}

	// Left: the presets as tiles, then your skins
	void LooksDock()
	{
		var column = LeftDock.AddChild<Sandbox.UI.Panel>( "vm-looks-dock" );
		column.AddChild( new Sandbox.UI.Label( "Looks" ) ).AddClass( "vm-heading" );
		var tiles = column.AddChild<Sandbox.UI.Panel>( "vm-presets" );
		foreach ( var preset in _system.Presets.All )
		{
			var tile = tiles.AddChild<Sandbox.UI.Panel>( "vm-preset" );
			tile.AddChild( new Sandbox.UI.Label( preset.Name ) ).AddClass( "vm-preset-name" );
			tile.AddChild( new Sandbox.UI.Label( preset.Summary ) ).AddClass( "vm-preset-text" );
			Track( tile, "preset:" + preset.Name );
			string name = preset.Name;
			System.Action pick = () => PickPreset( name );
			tile.AddEventListener( "onclick", pick );
		}

		column.AddChild( new Sandbox.UI.Label( "Your skins" ) ).AddClass( "vm-heading" );
		var skins = column.AddChild<Sandbox.UI.Panel>( "vm-skins" );
		var count = _system.SkinCount();
		for ( int i = 0; i < count; i++ ) SkinRow( skins, i, _system.SkinName( i ) );
		if ( count == 0 ) column.AddChild( new Sandbox.UI.Label( "None yet. Save as skin keeps your settings to wear again or publish." ) ).AddClass( "vm-note" );
	}

	void Track( Sandbox.UI.Panel chip, string value )
	{
		_lookChips.Add( chip );
		_lookValues.Add( value );
	}

	void SkinRow( Sandbox.UI.Panel list, int index, string name )
	{
		if ( index == _renaming )
		{
			var field = list.AddChild<Sandbox.UI.Panel>( "vm-skin renaming" );
			var entry = field.AddChild( new Sandbox.UI.TextEntry() );
			entry.AddClass( "picasso-field" );
			entry.Text = name;
			System.Action<Sandbox.UI.PanelEvent> done = e =>
			{
				if ( _renaming != index ) return;
				_renaming = -1;
				_system.RenameSkin( index, entry.Text );
				Rebuild();
			};
			entry.AddEventListener( "onsubmit", done );
			entry.AddEventListener( "onblur", done );
			entry.Focus();
			return;
		}

		var row = list.AddChild<Sandbox.UI.Panel>( "vm-skin" );
		Track( row, "skin:" + name );
		var label = row.AddChild( new Sandbox.UI.Label( name ) );
		label.AddClass( "vm-skin-name" );
		PicassoText.Clip( label );
		System.Action more = () => SkinMenu( index );
		row.AddChild( new PicassoIconButton( "more", "More", "Right-click", more ) ).AddClass( "vm-skin-more" );
		System.Action use = () => UseSkin( index );
		row.AddEventListener( "onclick", use );
		System.Action rename = () =>
		{
			_renaming = index;
			Rebuild();
		};
		row.AddEventListener( "ondoubleclick", rename );
		System.Action<Sandbox.UI.PanelEvent> right = e => SkinMenu( index );
		row.AddEventListener( "onrightclick", right );
	}

	// Lights the skin you wear, else the preset your settings match
	void ShowPicked()
	{
		var skin = _system.Library.IndexOf( _system.Using ) >= 0 ? _system.Using : "";
		var preset = skin == "" ? _system.Presets.Matching( Target() ) : null;
		var picked = skin != "" ? "skin:" + skin : (preset is null ? "" : "preset:" + preset.Name);
		for ( int i = 0; i < _lookChips.Count; i++ ) _lookChips[i].SetClass( "active", _lookValues[i] == picked );
	}

	// Right: the five things most players want, then Advanced, then Reset and Save as skin
	void SettingsDock( PicassoViewModelLook look )
	{
		var column = RightDock.AddChild<Sandbox.UI.Panel>( "vm-settings" );
		var settings = look.For( _key );
		var basic = column.AddChild<Sandbox.UI.Panel>( "vm-basic" );

		var game = _system.GameFov > 0f ? _system.GameFov : 90f;
		var fov = SliderRow( basic, "Field of view", "°", PicassoViewModelSettings.MinFov, PicassoViewModelSettings.MaxFov, 1f, 0,
			game, settings.Fov == 0f ? game : settings.Fov, "How wide the view model is drawn, apart from your view's. Double-click: the weapon's own" );
		System.Action<float> setFov = v =>
		{
			var gameFov = _system.GameFov > 0f ? _system.GameFov : 90f;
			Target().Fov = MathF.Abs( v - gameFov ) < 0.01f ? 0f : v;
			Edited();
		};
		fov.Changed = setFov;
		_size = SliderRow( basic, "Size", "", PicassoViewModelSettings.MinScale, PicassoViewModelSettings.MaxScale, 0.01f, 2, 1f, settings.Scale,
			"1 is the original size. The wheel over the view model sizes it too" );
		System.Action<float> setScale = v => { Target().Scale = v; Edited(); };
		_size.Changed = setScale;
		var motion = SliderRow( basic, "Motion", "", 0f, PicassoViewModelSettings.MostMotion, 0.05f, 2, 1f, (settings.Bob + settings.Sway) * 0.5f,
			"How much it bobs as you walk and sways as you turn: 1 the game's own, 0 still" );
		System.Action<float> setMotion = v =>
		{
			var target = Target();
			target.Bob = v;
			target.Sway = v;
			Edited();
		};
		motion.Changed = setMotion;
		System.Action<bool> setHideArms = on => { Target().HideArms = on; Edited(); };
		ToggleRow( basic, "Hide arms", settings.HideArms, "The weapon only, no hands" ).Changed = setHideArms;
		System.Action<bool> setOwnArms = on => { _system.Look.ModelArms = on; Edited(); };
		ToggleRow( basic, "My model's arms", look.ModelArms, "Your picked model's own arms where it has them; off: the stock hands" ).Changed = setOwnArms;

		_advanced = column.AddChild( new PicassoPropertySection( "Advanced", false ) );
		AdvancedRows( _advanced, look, settings );

		var actions = column.AddChild<Sandbox.UI.Panel>( "vm-actions" );
		System.Action reset = ResetToOriginal;
		var resetButton = actions.AddChild( new PicassoButton( "Reset", "secondary", reset ) );
		resetButton.SetEnabled( !_system.Look.IsOriginal(), "It is the game's own already" );
		resetButton.Tooltip = "Everything back to the game's own view model";
		System.Action saveAs = StartSaveAs;
		actions.AddChild( new PicassoButton( "Save as skin", "primary", saveAs ) );
	}

	void AdvancedRows( PicassoPropertySection section, PicassoViewModelLook look, PicassoViewModelSettings settings )
	{
		Subhead( section, "Position" );
		var most = PicassoViewModelSettings.MostOffset;
		System.Action<float> setForward = v => { Target().Forward = v; Edited(); };
		_forward = SliderRow( section.Content, "Forward", " in", -most, most, 0.05f, 2, 0f, settings.Forward, "Inches towards where you look; negative is nearer" );
		_forward.Changed = setForward;
		System.Action<float> setLeft = v => { Target().Left = v; Edited(); };
		_left = SliderRow( section.Content, "Left", " in", -most, most, 0.05f, 2, 0f, settings.Left, "Inches to the left; negative is right" );
		_left.Changed = setLeft;
		System.Action<float> setUp = v => { Target().Up = v; Edited(); };
		_up = SliderRow( section.Content, "Up", " in", -most, most, 0.05f, 2, 0f, settings.Up, "Inches up; negative is down" );
		_up.Changed = setUp;

		Subhead( section, "Tilt" );
		var turn = PicassoViewModelSettings.MostTilt;
		System.Action<float> setPitch = v => { Target().Pitch = v; Edited(); };
		_pitch = SliderRow( section.Content, "Pitch", "°", -turn, turn, 0.5f, 1, 0f, settings.Pitch, "Muzzle down (positive) or up. Right drag in the view tilts it too" );
		_pitch.Changed = setPitch;
		System.Action<float> setYaw = v => { Target().Yaw = v; Edited(); };
		_yaw = SliderRow( section.Content, "Yaw", "°", -turn, turn, 0.5f, 1, 0f, settings.Yaw, "Turned left (positive) or right" );
		_yaw.Changed = setYaw;
		System.Action<float> setRoll = v => { Target().Roll = v; Edited(); };
		SliderRow( section.Content, "Roll", "°", -turn, turn, 0.5f, 1, 0f, settings.Roll, "Canted to the side" ).Changed = setRoll;

		Subhead( section, "Motion" );
		var motionMost = PicassoViewModelSettings.MostMotion;
		System.Action<float> setBob = v => { Target().Bob = v; Edited(); };
		SliderRow( section.Content, "Bob", "", 0f, motionMost, 0.05f, 2, 1f, settings.Bob, "With your stride: 1 the game's own, 0 none" ).Changed = setBob;
		System.Action<float> setSway = v => { Target().Sway = v; Edited(); };
		SliderRow( section.Content, "Sway", "", 0f, motionMost, 0.05f, 2, 1f, settings.Sway, "As you turn: 1 the game's own, 0 none" ).Changed = setSway;
		System.Action<float> setLag = v => { Target().Lag = v; Edited(); };
		SliderRow( section.Content, "Trail", "", 0f, 1f, 0.01f, 2, 0f, settings.Lag, "How far it trails behind a turn: 0 none" ).Changed = setLag;
		System.Action<bool> setHide = on => { Target().Hide = on; Edited(); };
		ToggleRow( section.Content, "Hide everything", settings.Hide, "Nothing in your hands; the crosshair stays" ).Changed = setHide;

		ArmsRows( section, look );
		EffectsRows( section, look );
	}

	void ArmsRows( PicassoPropertySection section, PicassoViewModelLook look )
	{
		Subhead( section, "Arms" );
		var arms = look.Arms;
		var model = _system.ArmsModel;
		var note = "";
		if ( model == "" ) note = "No arms in view: hold a weapon to colour them";
		else if ( _system.ArmsElsewhere ) note = "Arms made for " + PicassoCharacterName.Of( arms.Model ) + ": settings still apply";
		if ( note != "" ) Note( section.Content, note ).AddClass( "warning" );

		var colourRow = section.Add( new PicassoPropertyRow( "Colour", Kind ) );
		var colour = new PicassoWeaponColour( true );
		colourRow.AddControl( colour );
		colour.Set( arms.Fits( model ) ? arms.Colour : "" );
		colourRow.SetTip( _system.ModelArmsShown
			? "Over your model's own arms (" + PicassoCharacterName.Of( model ) + "); kept for this model"
			: "Over the arms' own colours; kept for these arms. Body paint stays on your body: the arms are their own model" );
		System.Action<string> setColour = hex =>
		{
			ArmsFor( model ).Colour = hex ?? "";
			Edited();
		};
		colour.Changed = setColour;

		var finishRow = section.Add( new PicassoPropertyRow( "Finish", Kind ) );
		var finish = finishRow.AddDropdown();
		finish.Add( "", "None" );
		foreach ( var each in new PicassoFinishes().All ) finish.Add( each.Name, each.Name );
		finish.Set( arms.Fits( model ) ? arms.Finish : "", false );
		var inert = _system.ArmsInert;
		finishRow.SetTip( inert != "" ? inert : "Made from the arms' own material, keeping its detail" );
		if ( inert != "" ) finishRow.AddClass( "inert" );
		System.Action<string> setFinish = name =>
		{
			ArmsFor( model ).Finish = name ?? "";
			Edited();
		};
		finish.Changed = setFinish;
	}

	// The arms look, made for the arms shown now (another model's is replaced: it couldn't show here)
	PicassoViewModelArms ArmsFor( string model )
	{
		var arms = _system.Look.Arms;
		if ( !arms.Fits( model ) )
		{
			arms.Colour = "";
			arms.Finish = "";
		}
		arms.Model = model ?? "";
		return arms;
	}

	void EffectsRows( PicassoPropertySection section, PicassoViewModelLook look )
	{
		var effects = _scene.GetSystem<PicassoEffectsSystem>();
		if ( effects is null ) return;
		Subhead( section, "Hand effects" );
		var parts = new PicassoEffectParts();
		var shown = 0;
		for ( int i = 0; i < effects.EffectCount; i++ )
		{
			var name = effects.EffectName( i );
			var part = parts.Of( effects.EffectSource( i ) );
			var on = look.Effects.Contains( name );
			if ( !on && part != "hands" && part != "arms" ) continue;
			shown++;
			var why = on ? _system.EffectNote( name ) : "";
			var toggle = ToggleRow( section.Content, name, on, why != "" ? why : $"On the {part}; only you see it, at most {PicassoViewModelLook.MostEffects}" );
			string effectName = name;
			System.Action<bool> flip = wear =>
			{
				var names = _system.Look.Effects;
				if ( wear && !names.Contains( effectName ) )
				{
					if ( names.Count >= PicassoViewModelLook.MostEffects )
					{
						PicassoToasts.Show( this, $"At most {PicassoViewModelLook.MostEffects} effects on the arms", "error", "", null );
						Rebuild();
						return;
					}
					names.Add( effectName );
				}
				if ( !wear ) names.Remove( effectName );
				_system.Changed();
			};
			toggle.Changed = flip;
		}
		if ( shown == 0 ) Note( section.Content, "None of your effects is on the hands: make one in Effects on a hand joint." );
	}

	// ------------------------------------------------------------------ looks and skins

	void Scope( string value )
	{
		if ( _system is null || _key == "" ) return;
		_system.Look.SetOwn( _key, value == "own" );
		_system.Changed();
		Rebuild();
	}

	/// <summary>Puts preset <paramref name="name"/> on (a look tile's click), with Undo.</summary>
	public void PickPreset( string name )
	{
		var preset = _system.Presets.Find( name );
		if ( preset is null ) return;
		var before = _system.CurrentCode();
		var usingBefore = _system.Using;
		// A weapon with its own settings takes the preset alone; else every weapon does
		if ( _system.Look.Own( _key ) is not null ) _system.Look.Own( _key ).Settings = preset.Settings.Copy();
		else _system.UsePreset( name );
		_system.Changed();
		System.Action undo = () =>
		{
			_system.SetCode( before );
			_system.Library.Using = usingBefore;
		};
		PicassoToasts.Show( this, name + " is on", "ok", "Undo", undo );
		Rebuild();
	}

	void SkinMenu( int index )
	{
		var menu = PicassoContextMenu.OpenAt( this, Mouse.Position );
		System.Action use = () => UseSkin( index );
		menu.Add( "check", "Use", "Click", true, "", use );
		System.Action rename = () =>
		{
			_renaming = index;
			Rebuild();
		};
		menu.Add( "edit", "Rename", "Double-click", true, "", rename );
		System.Action update = () =>
		{
			_system.UpdateSkin( index );
			PicassoToasts.Show( this, "Saved over " + _system.SkinName( index ), "ok", "", null );
		};
		menu.Add( "save", "Save what you wear over it", "", true, "", update );
		System.Action publish = () => Publish( "viewmodel", index.ToString() );
		var offline = PicassoWorkshopSystem.OfflineWhy();
		menu.Add( "upload", "Publish to the workshop", "", offline == "", offline, publish );
		menu.AddSeparator();
		System.Action remove = () => DeleteSkin( index );
		menu.Add( "delete", "Delete", "", true, "", remove );
	}

	void UseSkin( int index )
	{
		var before = _system.CurrentCode();
		var usingBefore = _system.Using;
		_system.UseSkin( index );
		System.Action undo = () =>
		{
			_system.SetCode( before );
			_system.Library.Using = usingBefore;
		};
		PicassoToasts.Show( this, _system.SkinName( index ) + " is on", "ok", "Undo", undo );
		Rebuild();
	}

	void DeleteSkin( int index )
	{
		var gone = _system.DeleteSkin( index );
		if ( gone is null ) return;
		System.Action undo = () => _system.RestoreSkin( gone, index );
		PicassoToasts.Show( this, "Deleted " + gone.Name, "ok", "Undo", undo );
		Rebuild();
	}

	void StartSaveAs()
	{
		var index = _system.SaveAs( "View model " + (_system.SkinCount() + 1) );
		if ( index < 0 )
		{
			PicassoToasts.Show( this, $"You have {PicassoViewModelLibrary.MostSkins} skins: delete one first", "error", "", null );
			return;
		}
		PicassoUiSound.Confirm();
		// Named in place: the new skin's row opens as a field
		_renaming = index;
		Rebuild();
	}

	void ResetToOriginal()
	{
		var before = _system.CurrentCode();
		_system.UseOriginal();
		System.Action undo = () => _system.SetCode( before );
		PicassoToasts.Show( this, "Back to the game's own view model", "ok", "Undo", undo );
		Rebuild();
	}

	void OpenCode()
	{
		var code = _scene.GetSystem<PicassoAppearanceCodeSystem>();
		if ( code is not null ) code.Open( "viewmodel" );
	}

	void Publish( string kind, string choice )
	{
		var menu = _scene.GetAllComponents<PicassoMenu>().FirstOrDefault();
		if ( menu is null ) return;
		menu.OpenPublish( kind, choice );
	}

	// ------------------------------------------------------------------ helpers

	// The settings being edited: the held weapon's own when it has them, else every weapon's
	PicassoViewModelSettings Target() => _system.Look.For( _key );

	// A change from a control, a drag or the wheel: shown at once, saved soon; the docks aren't rebuilt under it
	void Edited()
	{
		_system.Changed();
		_versionShown = _system.Version;
		ShowPicked();
	}

	// A small heading inside Advanced (one flat fold; no folds inside it)
	void Subhead( PicassoPropertySection section, string text )
	{
		section.Content.AddChild( new Sandbox.UI.Label( text ) ).AddClass( "vm-subhead" );
	}

	// A row in Advanced goes through the section (its count, its reset); elsewhere straight into its panel
	PicassoPropertyRow AddRow( Sandbox.UI.Panel into, string title )
	{
		var row = new PicassoPropertyRow( title, Kind );
		if ( _advanced is not null && into == _advanced.Content ) return _advanced.Add( row );
		return into.AddChild( row );
	}

	PicassoSlider SliderRow( Sandbox.UI.Panel into, string title, string unit, float min, float max, float step, int decimals, float start, float value, string tip )
	{
		var row = AddRow( into, title );
		var slider = row.AddSlider();
		slider.Min = min;
		slider.Max = max;
		slider.Step = step;
		slider.Decimals = decimals;
		slider.Unit = unit;
		slider.Default = start;
		slider.Set( value, false );
		row.SetTip( tip );
		return slider;
	}

	PicassoToggle ToggleRow( Sandbox.UI.Panel into, string title, bool on, string tip )
	{
		var row = AddRow( into, title );
		var toggle = row.AddToggle();
		toggle.Set( on, false );
		row.SetTip( tip );
		return toggle;
	}

	Sandbox.UI.Label Note( Sandbox.UI.Panel into, string text )
	{
		var label = into.AddChild( new Sandbox.UI.Label( text ) );
		label.AddClass( "vm-note" );
		return label;
	}
}
