/// <summary>
/// The Picasso menu: the game camera turns round to face your character, alone in the editing studio
/// (<see cref="PicassoMenuStudio"/>), moved with Blender's mouse controls, with a column of sections on the left
/// side of the screen. Picking Customize labels your character's parts with callouts; a section with a page slides it
/// in on the right, and the camera moves your character into the space between. Right-clicking the world opens a
/// context menu for what is under the cursor. Your character stands still while the menu is open. Closing it, with P
/// or Escape, puts the camera, the world, your weapon and the HUD back as they were.
/// Theme: dark (the default) or light by a class on the root (your pick in picasso/settings.json).
/// </summary>
public sealed class PicassoMenu : PanelComponent
{
	const string StyleSheetPath = "/Code/Features/Menu/PicassoMenu.scss";
	const string ControlsStyleSheetPath = "/Code/Core/Controls/PicassoControls.scss";
	// The glass and the section's mood (loaded after the menu's own)
	const string MoodStyleSheetPath = "/Code/Features/Menu/PicassoMenuMood.scss";
	const float PageExitSeconds = 0.2f;
	// How near (inches, at the model's scale) the cursor's ray must pass a bone to count as pointing at that part
	const float BoneReach = 5f;

	/// <summary>Where the camera starts and how the mouse moves it.</summary>
	[Property] public PicassoMenuCameraSettings Camera { get; set; } = new PicassoMenuCameraSettings();

	/// <summary>How Customize's callouts lay out.</summary>
	[Property] public PicassoCalloutSettings Callouts { get; set; } = new PicassoCalloutSettings();

	/// <summary>The studio lights on your character while the menu is open.</summary>
	[Property] public PicassoMenuLightSettings Lights { get; set; } = new PicassoMenuLightSettings();

	/// <summary>The studio's stage, grade, dust, each section's mood and the sounds.</summary>
	[Property] public PicassoMenuAtmosphereSettings Atmosphere { get; set; } = new PicassoMenuAtmosphereSettings();

	PicassoMenuCamera _camera = new PicassoMenuCamera();
	PicassoMenuStudio _studio = new PicassoMenuStudio();
	PicassoMenuPreferences _preferences;
	PicassoMenuViewport _viewport;
	PicassoMenuToolbar _toolbar;
	PicassoIconButton _themeButton;
	Sandbox.UI.Panel _brand;
	// Workspace sections (Customize, Dresser, Paint, Effects, View model, Scenes) fill the screen here, under the rail
	Sandbox.UI.Panel _workspaceHost;
	Sandbox.UI.Panel _goBack;
	// The open window section's page (in WindowHost), its window once found, and the open workspace section's page
	Sandbox.UI.Panel _page;
	PicassoWindow _pageWindow;
	Sandbox.UI.Panel _workspace;
	/// <summary>Where floating windows (the Workshop, moderation, the inbox) stand: the whole screen, mouse-transparent itself; hidden under the code.</summary>
	public Sandbox.UI.Panel WindowHost { get; private set; }
	// Made in OnTreeFirstBuilt: in a PanelComponent, a field initializer naming Sandbox.UI.Panel binds "Panel" to the
	// component's own property
	List<Sandbox.UI.Panel> _leaving;
	List<float> _leftAt = new List<float>();
	PicassoDresserPage _dresser;
	PicassoWorkshopPage _workshop;
	PicassoAdminPage _admin;
	// The cloud workshop's staff window and the inbox (rail button, top-right icon)
	PicassoModerationMenu _staff;
	PicassoWeaponsPage _weapons;
	PicassoViewModelPage _viewModel;
	PicassoLoadoutsPage _loadouts;
	// The History window (the rail tools' History icon, beside the inbox; not a section), its icon, and a request to
	// open it waiting for the tree
	PicassoHistoryPage _history;
	PicassoIconButton _historyButton;
	bool _historyWanted;
	PicassoPosesPage _posesPage;
	PicassoModelsPage _models;
	PicassoPaintPage _paint;
	PicassoEffectsPage _effects;
	PicassoCustomizePage _customize;
	PicassoScenesPage _scenes;
	PicassoWorldInput _weaponClick;
	// The code window over everything else (appearance code or a weapon skin), and a request to open it waiting for
	// the tree
	Sandbox.UI.Panel _codeHost;
	PicassoCodeWindowPanel _code;
	PicassoWorldInput _codeInput;
	bool _codeWanted;
	// Menu settings asked for by Sandbox's C menu (Rebind key…), opened on the next update: the menu may only now
	// be opening, its tree not built (or about to be built again)
	bool _settingsWanted;
	PicassoOutfit _codeOutfit;
	string _codeFocus = "";
	// A weapon skin asked for as code (its item, "" for appearance code, and the skin's index)
	string _codeSkinKey = "";
	int _codeSkin = -1;
	// Another feature's code window waiting to be made (OpenCodePanel), or null
	System.Func<PicassoCodeWindowPanel> _codeMake;
	// A section asked for before the tree was built (or while it is built again), picked on the next update
	string _sectionWanted = "";
	// Whether the real world (no studio) showed last frame: Scenes, or Paint aimed at a prop
	bool _scenesShown;
	// The prop Paint is aimed at (it stands in the real world, so the studio goes), and the one the camera last framed
	ModelRenderer _worldProp;
	ModelRenderer _framedProp;
	// Whether Scenes' studio light is on the prop Paint paints
	bool _propLit;
	bool _darkShown;
	bool _themeKnown;
	// The mood class on the root now (`mood-<name>`), and which side the key light's lit edges are on (1 left, 2 right)
	string _moodShown = "";
	string _moodName = "";
	int _keySide;
	// Whether the code was open last frame: when it closes, the keyboard comes back to the menu (otherwise nothing
	// has it and Escape, P and the number keys do nothing until something is clicked)
	bool _codeWasOpen;
	// The free side's width (pixels) your character was last framed for beside the Models window (0: not framed)
	float _modelsRoom;
	// How much the free side has to change before the camera frames your character again (pixels)
	const float ModelsRoomStep = 24f;
	// The body changes (_bodyChanges) your character was last framed for beside the Models window
	int _modelsBody;
	// The weapon last framed alone beside the Weapons window (null: your character was)
	ModelRenderer _modelsWeapon;
	// The middle of the weapon's bounds when it was last framed, and how far it may drift before it is framed again
	// (inches; a share of its size past that): a weapon just switched to is framed while it still swings up into your
	// hands, and the camera has to follow it there
	Vector3 _framedWeaponAt;
	const float WeaponDrift = 2f;
	const float WeaponDriftShare = 0.1f;
	PicassoTooltip _tip;
	// The notice along the bottom while a service the cloud workshop depends on is in trouble
	PicassoServiceNotice _notice;
	// The watch's switches + respawns last seen (-1: not yet), and a section to make again once the code closes
	int _bodyChanges = -1;
	bool _refitWanted;
	// The host set your character (every section disabled, DISABLED in the middle), and another player's appearance
	// waiting to open as code (the server admin's Customise)
	PicassoAdminForcedNotice _forced;
	PicassoAppearanceCodeTarget _codeTarget;

	protected override void OnTreeFirstBuilt()
	{
		base.OnTreeFirstBuilt();
		// Built again (the menu reopened on a new root, a reload): the old tree's panels are gone
		if ( _viewport is not null ) ForgetTree();

		_preferences = PicassoMenuPreferences.Load();
		_leaving = new List<Sandbox.UI.Panel>();
		Panel.StyleSheet.Load( ControlsStyleSheetPath );
		Panel.StyleSheet.Load( StyleSheetPath );
		Panel.StyleSheet.Load( MoodStyleSheetPath );
		Panel.StyleSheet.Load( "/Code/Features/Admin/PicassoAdminForced.scss" );
		Panel.AddClass( "picasso-menu" );
		ApplyTheme( false );

		System.Action close = () => Close( "the menu key, typed in the menu" );
		System.Action back = Back;
		_viewport = Panel.AddChild( new PicassoMenuViewport( _camera, Camera, close ) );
		System.Action worldMenu = OpenWorldMenu;
		_viewport.WorldMenu = worldMenu;
		System.Action search = FocusSearch;
		_viewport.Search = search;
		System.Action code = () => OpenCode( null, SectionFocus() );
		_viewport.Code = code;
		System.Action palette = OpenPalette;
		_viewport.Palette = palette;
		// Escape is the root's: it reaches here from popups as well as from the viewport
		Panel.AddEventListener( "onescape", back );
		// Sounds (when on): a tick onto anything you can click, a click when you click it, from anywhere in the menu
		System.Action<Sandbox.UI.PanelEvent> pointed = e => PicassoUiSound.Pointed( e.Target );
		Panel.AddEventListener( "onmouseover", pointed );
		System.Action<Sandbox.UI.PanelEvent> clicked = e => PicassoUiSound.Clicked( e.Target );
		Panel.AddEventListener( "onclick", clicked );

		// Workspaces fill the screen under the wordmark and the buttons (which hide while one is open)
		_workspaceHost = _viewport.AddChild<Sandbox.UI.Panel>( "workspace-host" );
		_brand = _viewport.AddChild<Sandbox.UI.Panel>( "brand" );
		_brand.AddChild( new Sandbox.UI.Label( "Picasso" ) ).AddClass( "brand-name" );
		_brand.AddChild<Sandbox.UI.Panel>( "brand-line" );
		// The one way back on screen, an arrow in its own slot left of the wordmark (Escape does the same): shown while
		// there is somewhere to go back to, a part open or a section picked; hidden, it keeps its slot
		_goBack = _viewport.AddChild( new PicassoIconButton( "arrow-left", "Back", "Esc", back ) );
		_goBack.AddClass( "go-back" );
		System.Action<string> open = Open;
		_toolbar = _viewport.AddChild( new PicassoMenuToolbar( open ) );
		// Popovers opened from the rail (settings, the inbox) stand beside it, never over it or the wordmark
		System.Func<Rect> railArea = RailArea;
		PicassoKeepClear.Set( _toolbar, railArea );
		System.Action<int> number = n => _toolbar.PickNumber( n );
		_viewport.Number = number;

		// With no page of its own taking the world, a left click on the held weapon opens Weapons on it
		_weaponClick = new PicassoWorldInput();
		System.Action<string> weaponPress = button =>
		{
			if ( button != "left" ) return;
			var weapons = Scene.GetSystem<PicassoWeaponSystem>();
			var camera = Scene.Camera;
			if ( weapons is null || !camera.IsValid() || weapons.Held == "" ) return;
			if ( !weapons.HitsHeld( camera.ScreenPixelToRay( Mouse.Position ) ) ) return;
			_toolbar.PickSection( "weapons" );
			var pressed = WeaponsOpen && _weapons.World is not null ? _weapons.World.Pressed : null;
			if ( pressed is not null ) pressed( button );
		};
		_weaponClick.Pressed = weaponPress;

		System.Action flip = FlipTheme;
		_toolbar.Tools.AddChild( new PicassoIconButton( "code", "Appearance code", "C", code ) ).AddClass( "code-button" );
		_themeButton = _toolbar.Tools.AddChild( new PicassoIconButton( "sun", "Light theme", "", flip ) );
		System.Action settings = OpenSettings;
		var settingsButton = _toolbar.Tools.AddChild( new PicassoIconButton( "settings", "Menu settings", "", settings ) );
		settingsButton.AddClass( "settings-button" );
		ShowThemeButton();

		// While the code is open the world's clicks go to no page, and number keys don't leave it by accident
		_codeInput = new PicassoWorldInput();
		System.Action<PicassoKey> codeKey = key =>
		{
			var button = key.Button;
			if ( !key.Ctrl && !key.Alt && button.Length == 1 && button[0] >= '1' && button[0] <= '9' ) key.Used = true;
			if ( button == "c" && !key.Ctrl ) key.Used = true;
		};
		_codeInput.Key = codeKey;

		// Windows draw above the rail, the wordmark and the back arrow (a window dragged over them stays on top); a new
		// one opens right of them
		WindowHost = _viewport.AddChild<Sandbox.UI.Panel>( "window-host" );
		System.Func<float> windowArea = WindowAreaRight;
		PicassoWindowArea.Set( WindowHost, windowArea );
		_codeHost = _viewport.AddChild<Sandbox.UI.Panel>( "code-host" );
		_notice = _viewport.AddChild( new PicassoServiceNotice( Scene ) );
		_forced = _viewport.AddChild( new PicassoAdminForcedNotice( Scene ) );
		System.Action<string> openShare = OpenShare;
		_staff = new PicassoModerationMenu( Scene, _toolbar.Tools, _viewport, WindowHost, openShare );
		System.Action history = ToggleHistory;
		_historyButton = _toolbar.Tools.AddChild( new PicassoIconButton( "paint-history", "History", "", history ) );
		_historyButton.AddClass( "history-button" );
		// Tooltips over everything, in the theme's style and kept on the screen
		_tip = Panel.AddChild( new PicassoTooltip() );
		_viewport.Focus();
	}

	/// <summary>
	/// What closed the menu last ("Escape at the top level", "the menu key, typed in the menu", …), set by whoever
	/// disables its GameObject and logged as it closes; "" while it is open. A close logged without one came from
	/// elsewhere.
	/// </summary>
	public string LastCloseReason { get; set; } = "";

	protected override void OnEnabled()
	{
		base.OnEnabled();
		LastCloseReason = "";
		var shared = Scene.GetSystem<PicassoMenuSystem>();
		if ( shared is not null )
		{
			shared.MenuChanged();
			shared.Hud.Hide( "menu", Scene );
		}
		_camera.Take( Scene, Camera );
		PicassoUiSound.Use( Atmosphere.Sound );

		// Built once and kept: a reopened menu takes the keyboard back, and the mark draws itself in again
		_viewport?.Focus();
		if ( _brand is not null ) PicassoMotion.Flicker( _brand );
		_staff?.MenuChanged( true );
	}

	protected override void OnDisabled()
	{
		base.OnDisabled();
		Log.Info( "Picasso menu closed: " + (LastCloseReason != "" ? LastCloseReason : "not by Picasso's own close (its object was disabled elsewhere, or the scene stopped)") + (CodeOpen ? ", the code window open" : "") );
		LastCloseReason = "";

		// The menu opens on just your character next time; unsaved code goes back
		if ( CodeOpen ) _code.GoBack();
		_codeWanted = false;
		_settingsWanted = false;
		_historyWanted = false;
		_sectionWanted = "";
		_toolbar?.Unpick();
		CloseHistory();
		_viewport?.StopDrag();
		var shared = Scene.GetSystem<PicassoMenuSystem>();
		if ( shared is not null )
		{
			shared.Flying = false;
			shared.MenuChanged();
			shared.Hud.Show( "menu" );
		}
		_modelsRoom = 0f;
		CloseLayers();
		_staff?.MenuChanged( false );
		_notice?.MenuClosed();
		_studio.Remove();
		LightProp( null );
		PicassoUiSound.Room( false );
		PicassoUiMemory.Flush( true );
		_camera.Release();
	}

	protected override void OnDestroy()
	{
		if ( WindowHost is not null ) PicassoWindowArea.Clear( WindowHost );
		if ( _toolbar is not null ) PicassoKeepClear.Clear( _toolbar );
		base.OnDestroy();
	}

	// Drops every panel of a tree made again (a reopened menu's new root, a reload), so the frames before
	// OnTreeFirstBuilt builds the new one see nulls, as the very first frames do, never a deleted panel. A cached
	// panel used after its tree was deleted throws (a deleted PicassoIconButton's SetIcon: "Cannot access a member on
	// null"). What the old tree still has on screen goes with it.
	void ForgetTree()
	{
		if ( WindowHost is not null ) PicassoWindowArea.Clear( WindowHost );
		if ( _toolbar is not null ) PicassoKeepClear.Clear( _toolbar );
		if ( _viewport.IsValid() ) _viewport.Delete( true );
		if ( _tip is not null && _tip.IsValid() ) _tip.Delete( true );
		_viewport = null;
		_toolbar = null;
		_themeButton = null;
		_brand = null;
		_workspaceHost = null;
		_goBack = null;
		_page = null;
		_pageWindow = null;
		_workspace = null;
		WindowHost = null;
		_codeHost = null;
		_code = null;
		_tip = null;
		_notice = null;
		_forced = null;
		_staff = null;
		_dresser = null;
		_workshop = null;
		_admin = null;
		_weapons = null;
		_viewModel = null;
		_loadouts = null;
		_history = null;
		_historyButton = null;
		_posesPage = null;
		_models = null;
		_paint = null;
		_effects = null;
		_customize = null;
		_scenes = null;
	}

	// The gap (UI units) between the menu's left side and a floating window
	const float WindowGap = 24f;

	// The screen's left side the rail, the wordmark and the back arrow stand on (screen pixels), for popovers to keep clear
	Rect RailArea()
	{
		if ( _toolbar is null || Panel is null ) return new Rect( 0f, 0f, 0f, 0f );
		var right = _toolbar.Box.Rect.Right;
		if ( _brand is not null ) right = MathF.Max( right, _brand.Box.Rect.Right );
		return new Rect( 0f, 0f, right, Panel.Box.Rect.Height );
	}

	// The screen-pixel x floating windows stay right of: the back arrow (while shown), the wordmark and the section rail,
	// plus the gap
	float WindowAreaRight()
	{
		var right = 0f;
		if ( _toolbar is not null ) right = MathF.Max( right, _toolbar.Box.Rect.Right );
		if ( _brand is not null ) right = MathF.Max( right, _brand.Box.Rect.Right );
		if ( _goBack is not null && _goBack.HasClass( "shown" ) ) right = MathF.Max( right, _goBack.Box.Rect.Right );
		return right + WindowGap * (Panel is null ? 1f : Panel.ScaleToScreen);
	}

	protected override void OnUpdate()
	{
		// Settings a saved scene left empty (null after a play restart, before anything set them) are made at once
		if ( Camera is null ) Camera = new PicassoMenuCameraSettings();
		if ( Lights is null ) Lights = new PicassoMenuLightSettings();
		if ( Callouts is null ) Callouts = new PicassoCalloutSettings();
		if ( Atmosphere is null ) Atmosphere = new PicassoMenuAtmosphereSettings();
		// The tree was made again under us: until OnTreeFirstBuilt builds the new one, nothing below may reach a
		// deleted panel of the old one (null fields are what the first frames see anyway)
		if ( _viewport is not null && !_viewport.IsValid() ) ForgetTree();

		// Your theme (the settings file can change under the menu)
		ApplyTheme( true );

		// No local player yet when the menu opened (still spawning): take the camera once there is one
		if ( !_camera.IsHeld ) _camera.Take( Scene, Camera );
		// The game's HUD stays hidden in every section, window and workspace (asked every frame: a hotload makes a new
		// system that has to hear it again)
		Scene.GetSystem<PicassoMenuSystem>()?.Hud.Hide( "menu", Scene );

		// Code asked for before the tree was built (the menu was just made)
		if ( _codeWanted && _viewport is not null ) ShowCode();
		if ( _settingsWanted && _toolbar is not null && _toolbar.IsValid() ) ShowSettings();
		if ( _historyWanted && WindowHost is not null ) ShowHistory();
		if ( _sectionWanted != "" && _toolbar is not null && _toolbar.IsValid() )
		{
			var wanted = _sectionWanted;
			_sectionWanted = "";
			_toolbar.PickSection( wanted );
		}
		var codeOpen = CodeOpen;
		if ( _codeWasOpen && !codeOpen ) _viewport?.Focus();
		_codeWasOpen = codeOpen;

		// Another character or a new body under the open menu: what stands on it is made again for it
		// (the watch is a scene system: none in the first frames after a play restart)
		var watch = Scene.GetSystem<PicassoCharacterWatch>();
		if ( watch is not null )
		{
			var bodyChanges = watch.Switches + watch.Respawns;
			if ( bodyChanges != _bodyChanges )
			{
				if ( _bodyChanges >= 0 ) Refit( watch.LastChange == PicassoCharacterChange.Respawn );
				_bodyChanges = bodyChanges;
			}
		}
		if ( _refitWanted && !codeOpen ) Refit( false );

		// Your character stands in the middle of the free side beside an open window, of a workspace's stage, or (Customize)
		// where its page puts it; under the code, beside the code window
		var shift = 0f;
		var width = Panel is null ? 0f : Panel.Box.Rect.Width;
		var window = FramingWindow();
		if ( window is not null ) shift = window.CharacterShift( _toolbar.Box.Rect.Right, width );
		if ( CustomizeOpen ) shift = _customize.FocusShift;
		else if ( _workspace is PicassoWorkspace stageOwner && stageOwner.IsValid() && stageOwner.Stage.Box.Rect.Width > 0f )
			shift = stageOwner.Stage.Box.Rect.Center.x - width * 0.5f;
		if ( CodeOpen ) shift = _code.CharacterShift( _toolbar.Box.Rect.Right, width );
		_camera.ShiftPixels = shift;
		FrameBesideModels();
		// The View model page (or a view model try-on): your view model stands on the stage in your place, the camera
		// round it, or in your eyes there (first person in the studio; the page docks left, clear of the weapon)
		var viewModels = Scene.GetSystem<PicassoViewModelSystem>();
		var staged = viewModels is not null && (ViewModelOpen || viewModels.StageWanted);
		if ( staged ) viewModels.KeepOnStage();
		if ( viewModels is not null )
		{
			var stage = viewModels.Staging;
			_camera.Hands( staged && viewModels.OnStage, viewModels.EyeView, viewModels.StagePivot, viewModels.StageRadius, viewModels.StageEyeAt,
				viewModels.StageEyeTurn, stage.OrbitYaw, stage.OrbitPitch, stage.Fit, Camera.FlightSeconds );
		}
		Panel?.SetClass( "viewmodel-eye", _camera.IsEye );
		// A workspace's own camera (Effects' preview through your eyes or over your shoulder); Scenes zooms out to the world
		_camera.View( _workspace is PicassoWorkspace viewer && viewer.IsValid() ? viewer.CameraView : 0, Camera.FlightSeconds );
		_worldProp = PaintedProp();
		_camera.FarLimit = InWorld ? ScenesFarLimit : 0f;
		_camera.Apply();

		// The mouse over an open panel is the panel's, not the camera's (the viewport exists once the tree is built)
		if ( _viewport is not null )
		{
			_staff?.Update();
			var staffMouse = _staff is null ? null : _staff.MouseOwner;
			_viewport.Page = _notice is not null && _notice.HasHovered ? (Sandbox.UI.Panel)_notice
				: staffMouse is not null ? staffMouse
				: HistoryOpen && _history.Window.HasHovered ? _history.Window
				: CodeOpen ? _code.MouseOwner
				: _page is not null && _page.IsValid() ? _page
				: WorkspaceMouse();
			var staffKeys = _staff is null ? null : _staff.World;
			_viewport.World = staffKeys is not null ? staffKeys : CodeOpen ? _codeInput : SectionWorld();
			_viewport.FlyAllowed = ScenesOpen && !CodeOpen;
		}
		// The host set your character: what is open closes, every section is disabled (Escape and the back arrow still close)
		var forced = Forced;
		if ( forced && (CodeOpen || HistoryOpen || (_toolbar is not null && _toolbar.HasPick)) )
		{
			if ( CodeOpen ) _code.GoBack();
			CloseHistory();
			_toolbar?.Unpick();
		}
		_toolbar?.SetClass( "forced-off", forced );
		_workspaceHost?.SetClass( "forced-off", forced );
		WindowHost?.SetClass( "forced-off", forced );
		_codeHost?.SetClass( "forced-off", forced );
		_goBack?.SetClass( "shown", forced || CodeOpen || HistoryOpen || (CustomizeOpen && _customize.HasOpenPart) || (_toolbar is not null && _toolbar.HasPick) );
		_workspaceHost?.SetClass( "under-code", CodeOpen );
		WindowHost?.SetClass( "under-code", CodeOpen );
		// A workspace has the whole screen: the rail, the wordmark and the back arrow step aside until it closes
		Panel?.SetClass( "in-workspace", _workspace is not null && _workspace.IsValid() && !CodeOpen );

		// The studio round your character while the camera is ours
		var camera = _camera.TakenCamera;
		var player = _camera.TakenPlayer;
		if ( Atmosphere is null ) Atmosphere = new PicassoMenuAtmosphereSettings();
		// Scenes edits the real world, and Paint paints a prop where it stands: no studio then, back once they close
		ShowScenes();
		if ( camera.IsValid() && player.IsValid() && !_studio.IsOn && !InWorld ) _studio.Create( Scene, camera, player, Atmosphere );
		// The picked section's mood: the studio's light, the glass and the accent
		var mood = Scene.GetSystem<PicassoMoodSystem>();
		if ( mood is not null ) mood.Follow( _toolbar is null ? "" : _toolbar.Picked, _darkShown, Atmosphere.Moods );
		_studio.Follow( camera, Lights, Atmosphere, mood, _darkShown, _preferences is null || _preferences.Grid );
		ShowMood( mood );
		// Picasso's shared UI state: its room tone, and what the pages remember (written once it settles)
		var shared = Scene.GetSystem<PicassoMenuSystem>();
		if ( shared is not null )
		{
			shared.UiSound.Keep( true, shared.UiMemory );
			shared.Flying = _viewport is not null && _viewport.Flying;
		}

		// Pages on their way out
		for ( int i = (_leaving is null ? 0 : _leaving.Count) - 1; i >= 0; i-- )
		{
			if ( RealTime.Now - _leftAt[i] < PageExitSeconds ) continue;
			if ( _leaving[i].IsValid() ) _leaving[i].Delete( true );
			_leaving.RemoveAt( i );
			_leftAt.RemoveAt( i );
		}

		_tip?.Follow();
		_notice?.Follow();
		if ( shared is not null ) shared.UiMemory.Save( false );
	}

	// The body under the menu is another model (a switch) or another object (a respawn): the open section that works
	// on the body (Customize's callouts and parts, the Dresser's slots, Paint's targets) is made again for it; a new
	// body also gets the camera and the studio. Under the appearance code (its unsaved edits stay) it waits until the
	// code closes.
	void Refit( bool newBody )
	{
		if ( newBody && _camera.IsHeld )
		{
			_studio.Remove();
			_camera.Release();
			_camera.Take( Scene, Camera );
		}

		if ( CodeOpen )
		{
			_refitWanted = true;
			return;
		}
		_refitWanted = false;
		var picked = _toolbar is null ? "" : _toolbar.Picked;
		if ( picked == "customize" || picked == "dresser" || picked == "paint" ) Open( picked );
	}

	bool CustomizeOpen => _customize is not null && _customize.IsValid();
	bool DresserOpen => _dresser is not null && _dresser.IsValid();
	bool WorkshopOpen => _workshop is not null && _workshop.IsValid();
	bool AdminOpen => _admin is not null && _admin.IsValid();
	bool WeaponsOpen => _weapons is not null && _weapons.IsValid();
	bool ViewModelOpen => _viewModel is not null && _viewModel.IsValid();
	bool LoadoutsOpen => _loadouts is not null && _loadouts.IsValid();
	bool HistoryOpen => _history is not null && _history.IsValid();
	bool PosesOpen => _posesPage is not null && _posesPage.IsValid();
	bool PaintOpen => _paint is not null && _paint.IsValid();
	bool EffectsOpen => _effects is not null && _effects.IsValid();
	bool ScenesOpen => _scenes is not null && _scenes.IsValid();
	bool InWorld => ScenesOpen || _worldProp is not null;
	bool CodeOpen => _code is not null && _code.IsValid();
	bool ModelsOpen => _models is not null && _models.IsValid();

	// How far (inches) the camera may zoom out while Scenes is open: across a map
	const float ScenesFarLimit = 4000f;

	// The open window section's window (a page holds one PicassoWindow); looked up until it is built, then kept
	PicassoWindow PageWindow()
	{
		if ( _page is null || !_page.IsValid() ) return null;
		if ( _pageWindow is not null && _pageWindow.IsValid() ) return _pageWindow;
		foreach ( var child in _page.Descendants )
		{
			if ( child is PicassoWindow found )
			{
				_pageWindow = found;
				return found;
			}
		}
		return null;
	}

	// The window your character stands beside: the open window section's, else the History window while no section's
	// page or workspace is open (a workspace keeps its own stage)
	PicassoWindow FramingWindow()
	{
		var page = PageWindow();
		if ( page is not null ) return page;
		if ( !HistoryOpen || (_workspace is not null && _workspace.IsValid()) ) return null;
		return _history.Window;
	}

	// The open workspace's panel under the mouse (a dock, its bar, a stage child that takes the mouse), or null
	Sandbox.UI.Panel WorkspaceMouse()
	{
		if ( CustomizeOpen ) return _customize.MouseOwner;
		if ( DresserOpen ) return _dresser.MouseOwner;
		if ( PaintOpen ) return _paint.MouseOwner;
		if ( EffectsOpen ) return _effects.MouseOwner;
		if ( ViewModelOpen ) return _viewModel.MouseOwner;
		if ( ScenesOpen ) return _scenes.MouseOwner;
		return null;
	}

	// The open section's mouse and keys over the world; with none, a click on the held weapon opens Weapons
	PicassoWorldInput SectionWorld()
	{
		if ( CustomizeOpen && _customize.World is not null ) return _customize.World;
		if ( DresserOpen ) return _dresser.World;
		if ( PaintOpen ) return _paint.World;
		if ( EffectsOpen ) return _effects.World;
		if ( ViewModelOpen ) return _viewModel.World;
		if ( ScenesOpen ) return _scenes.World;
		if ( WorkshopOpen ) return _workshop.World;
		if ( ModelsOpen ) return _models.World;
		if ( AdminOpen ) return _admin.World;
		if ( WeaponsOpen ) return _weapons.World;
		if ( LoadoutsOpen ) return _loadouts.World;
		if ( PosesOpen ) return _posesPage.World;
		return _weaponClick;
	}

	// Paint aimed at a prop (Scenes' Paint it): the prop's renderer, or null
	ModelRenderer PaintedProp()
	{
		if ( !PaintOpen ) return null;
		var painter = Scene.GetSystem<PicassoBodyPaintSystem>();
		return painter is null ? null : painter.IsolatedObject;
	}

	// The real world opened (Scenes, or Paint on a prop): the studio goes and the camera flies to a painted prop, lit by
	// Scenes' studio light as Scenes lights what is picked (a map's shaded side would leave it black); closed: the camera
	// flies back to your character (the update makes the studio again)
	void ShowScenes()
	{
		var prop = _worldProp;
		if ( prop is not null && prop != _framedProp )
			FrameWorld( prop.Bounds.Center, MathF.Max( prop.Bounds.Size.Length * 1.6f, 64f ) );
		_framedProp = prop;
		LightProp( prop );
		var open = InWorld;
		if ( open == _scenesShown ) return;
		_scenesShown = open;
		if ( open ) _studio.Remove();
		else if ( _camera.IsHeld ) _camera.ResetView( Camera );
	}

	// Scenes' studio light on the prop Paint paints (null: taken away once it lit one; Scenes lights its own picks)
	void LightProp( ModelRenderer prop )
	{
		if ( prop is null && !_propLit ) return;
		var scenes = Scene.GetSystem<PicassoScenesSystem>();
		if ( scenes is null ) return;
		if ( prop is not null ) scenes.Studio.Follow( prop.GameObject, Scene.Camera );
		else if ( !ScenesOpen ) scenes.Studio.Remove();
		_propLit = prop is not null;
	}

	/// <summary>Picks a section by its name ("models", "customize", "dresser", "paint", "effects", "weapons", "viewmodel", "poses", "scenes", "loadouts", "workshop", "server"), or opens the History window ("history"). Asked for before the menu's tree is built (a menu opened this frame), it opens on the next update.</summary>
	public void PickSection( string name )
	{
		if ( name == "history" )
		{
			_historyWanted = true;
			if ( WindowHost is not null ) ShowHistory();
			return;
		}
		// Kept for the next update as well: a menu opened this frame may still build its tree again
		_sectionWanted = name ?? "";
		if ( _toolbar is not null && _toolbar.IsValid() ) _toolbar.PickSection( _sectionWanted );
	}

	/// <summary>The History window open now (probes), or null.</summary>
	public PicassoHistoryPage History => HistoryOpen ? _history : null;

	/// <summary>Opens the History window, or closes it when it is open (the History icon).</summary>
	public void ToggleHistory()
	{
		if ( HistoryOpen ) CloseHistory();
		else ShowHistory();
	}

	// The History window beside whatever is open (in front if it already is), its icon marked
	void ShowHistory()
	{
		_historyWanted = false;
		if ( Forced || WindowHost is null ) return;
		if ( !HistoryOpen )
		{
			_history = WindowHost.AddChild( new PicassoHistoryPage( Scene ) );
			System.Action closed = CloseHistory;
			_history.Closed = closed;
		}
		else PicassoWindowArea.Raise( _history.Window );
		if ( _historyButton is not null && _historyButton.IsValid() ) _historyButton.Active = true;
	}

	void CloseHistory()
	{
		if ( HistoryOpen ) _history.Delete( true );
		_history = null;
		if ( _historyButton is not null && _historyButton.IsValid() ) _historyButton.Active = false;
	}

	/// <summary>Flies the camera to look at <paramref name="target"/> from <paramref name="distance"/> inches, turned as it is (Scenes: frame the picked object).</summary>
	public void FrameWorld( Vector3 target, float distance )
	{
		_camera.FocusOn( target, distance, float.NaN, float.NaN, Camera.FlightSeconds );
	}

	/// <summary>Opens the Models section and returns its window (null when it didn't open).</summary>
	public PicassoModelsPage OpenModels()
	{
		if ( !ModelsOpen ) _toolbar.PickSection( "models" );
		return ModelsOpen ? _models : null;
	}

	/// <summary>Opens the Workshop's publish form on <paramref name="kind"/> and <paramref name="choice"/> (see <see cref="PicassoWorkshopPage.OpenPublish"/>); while the workshop is offline it only says so, where you are.</summary>
	public void OpenPublish( string kind, string choice )
	{
		var offline = PicassoWorkshopSystem.OfflineWhy();
		if ( offline != "" )
		{
			PicassoToasts.Show( WindowHost, offline + ": publish once it's back.", "info", "", null );
			return;
		}
		_toolbar.PickSection( "workshop" );
		if ( WorkshopOpen ) _workshop.OpenPublish( kind, choice );
	}

	/// <summary>Opens a share in the Workshop (inbox notices, the moderation window).</summary>
	public void OpenShare( string id )
	{
		_toolbar.PickSection( "workshop" );
		if ( WorkshopOpen ) _workshop.OpenShare( id );
	}

	/// <summary>The staff window and inbox (probes): <c>Staff.Open()</c>, <c>Staff.OpenInbox()</c>.</summary>
	public PicassoModerationMenu Staff => _staff;

	/// <summary>The appearance code open now (probes), or null.</summary>
	public PicassoAppearanceCodePanel Code => CodeOpen ? _code as PicassoAppearanceCodePanel : null;

	/// <summary>The weapon skin open as code now (probes), or null.</summary>
	public PicassoSkinCodePanel SkinCode => CodeOpen ? _code as PicassoSkinCodePanel : null;

	// ------------------------------------------------------------------ code windows

	/// <summary>
	/// Opens appearance code over the menu: <paramref name="outfit"/>'s, or (null) what you wear, at
	/// <paramref name="focus"/> ("", "look", "cosmetics", "paint", "effects", "weapons"). Code already open goes back
	/// first. Use <see cref="PicassoAppearanceCodeSystem"/> from outside the menu.
	/// </summary>
	public void OpenCode( PicassoOutfit outfit, string focus )
	{
		if ( Forced ) return;
		_codeOutfit = outfit;
		_codeFocus = focus ?? "";
		_codeTarget = null;
		_codeMake = null;
		_codeSkinKey = "";
		_codeWanted = true;
		if ( _viewport is not null ) ShowCode();
	}

	/// <summary>
	/// Opens skin <paramref name="skin"/> of item <paramref name="key"/> as code over the menu (the effects IDE). Code
	/// already open goes back first. Use <see cref="PicassoSkinCodeSystem"/> from outside the menu.
	/// </summary>
	public void OpenSkinCode( string key, int skin )
	{
		if ( Forced || string.IsNullOrEmpty( key ) || skin < 0 ) return;
		_codeOutfit = null;
		_codeFocus = "";
		_codeTarget = null;
		_codeMake = null;
		_codeSkinKey = key;
		_codeSkin = skin;
		_codeWanted = true;
		if ( _viewport is not null ) ShowCode();
	}

	/// <summary>
	/// Opens another player's appearance as code over the menu (the server admin's Customise, see
	/// <see cref="PicassoAppearanceCodeTarget"/>). Use <see cref="PicassoAppearanceCodeSystem.OpenFor"/> from outside the menu.
	/// </summary>
	public void OpenCodeFor( PicassoAppearanceCodeTarget target )
	{
		if ( target is null ) return;
		_codeOutfit = null;
		_codeFocus = "";
		_codeTarget = target;
		_codeMake = null;
		_codeSkinKey = "";
		_codeWanted = true;
		if ( _viewport is not null ) ShowCode();
	}

	/// <summary>
	/// Opens another feature's code window over the menu, made by <paramref name="make"/> (a <see cref="PicassoCodeWindowPanel"/>
	/// hosting the shared IDE: an animation, a scene prop). Code already open goes back first; asked for before the
	/// menu's tree is built, it opens on the next update.
	/// </summary>
	public void OpenCodePanel( System.Func<PicassoCodeWindowPanel> make )
	{
		if ( Forced || make is null ) return;
		_codeOutfit = null;
		_codeFocus = "";
		_codeTarget = null;
		_codeSkinKey = "";
		_codeMake = make;
		_codeWanted = true;
		if ( _viewport is not null ) ShowCode();
	}

	// Every window section: the body you show (the worn model, or your citizen) whole, head to feet and side to side, in
	// the free side beside its window (never over the rail) and a little further off than the start; framed again once
	// the window stops moving or sizing, when it changes size or state, and when you change body; flown back when the
	// window section closes. The Weapons window on the weapon in your hands shows it alone: framed as the View model
	// section frames your view model (its stage's orbit and fit), in the middle of the free side wherever the window
	// is, and again when the weapon moves off where it was framed (a weapon swinging up into your hands as you switch
	// to it). The wheel and a middle drag still move the camera as anywhere else.
	void FrameBesideModels()
	{
		var window = CodeOpen ? null : FramingWindow();
		if ( window is null )
		{
			if ( _modelsRoom <= 0f ) return;
			_modelsRoom = 0f;
			_modelsWeapon = null;
			_camera.ClearFocus( Camera.FlightSeconds );
			return;
		}
		if ( window.Dragging ) return;
		var room = window.FreeRoom( _toolbar.Box.Rect.Right );
		if ( room <= 0f ) return;
		var weapon = WeaponsOpen ? _weapons.Alone : null;
		// The weapon you put away is gone this frame: frame the next one once it is there
		if ( weapon is not null && !weapon.IsValid() ) return;
		var box = weapon is null ? new BBox( Vector3.Zero, Vector3.Zero ) : weapon.Bounds;
		var drifted = weapon is not null && (box.Center - _framedWeaponAt).Length > MathF.Max( WeaponDrift, box.Size.Length * WeaponDriftShare );
		if ( !drifted && MathF.Abs( room - _modelsRoom ) < ModelsRoomStep && _bodyChanges == _modelsBody && weapon == _modelsWeapon ) return;
		_modelsRoom = room;
		_modelsBody = _bodyChanges;
		_modelsWeapon = weapon;
		_framedWeaponAt = box.Center;
		var stage = weapon is null ? null : Scene.GetSystem<PicassoViewModelSystem>();
		if ( stage is not null ) _camera.FrameItem( box, stage.Staging.OrbitYaw, stage.Staging.OrbitPitch, stage.Staging.Fit, room, Camera, Camera.FlightSeconds );
		else _camera.FrameBody( room, Camera, Camera.FlightSeconds );
	}

	// Whether the host set your character (the menu is disabled while it is)
	bool Forced => _forced is not null && _forced.Follow();

	void ShowCode()
	{
		_codeWanted = false;
		if ( CodeOpen ) _code.GoBack();
		CloseLayers();

		if ( _codeMake is not null )
		{
			var make = _codeMake;
			_codeMake = null;
			_code = _codeHost.AddChild( make.Invoke() );
		}
		else if ( _codeSkinKey != "" )
		{
			var key = _codeSkinKey;
			_codeSkinKey = "";
			_code = _codeHost.AddChild( new PicassoSkinCodePanel( Scene, key, _codeSkin ) );
		}
		else
		{
			var session = new PicassoAppearanceCodeSession( Scene, _codeOutfit, _codeFocus );
			if ( _codeTarget is not null ) session.ForPlayer( _codeTarget );
			_codeTarget = null;
			_codeOutfit = null;
			_code = _codeHost.AddChild( new PicassoAppearanceCodePanel( session, Scene.GetSystem<PicassoEffectsSystem>() ) );
		}
		System.Action finished = () =>
		{
			_code = null;
			_viewport?.Focus();
		};
		_code.Finished = finished;
	}

	// The part of the code the picked section is about
	string SectionFocus()
	{
		string picked = _toolbar is null ? "" : _toolbar.Picked;
		switch ( picked )
		{
			case "customize": return "look";
			case "dresser": return "cosmetics";
			case "paint": return "paint";
			case "effects": return "effects";
			case "weapons": return "weapons";
			case "viewmodel": return "viewmodel";
		}
		return "";
	}

	// ------------------------------------------------------------------ theme

	// Puts the theme's class on the root; a change cross-fades (200ms)
	void ApplyTheme( bool fade )
	{
		if ( _preferences is null || Panel is null ) return;

		var dark = _preferences.IsDark;
		Panel.SetClass( "reduce-motion", _preferences.ReduceMotion );
		// The root panel can be made again under us (a reload rebuilds the tree): its theme class goes with it
		if ( _themeKnown && dark == _darkShown && Panel.HasClass( dark ? "theme-dark" : "theme-light" ) ) return;

		var changed = _themeKnown && dark != _darkShown;
		_themeKnown = true;
		_darkShown = dark;
		Panel.SetClass( "theme-dark", dark );
		Panel.SetClass( "theme-light", !dark );
		if ( fade && changed )
		{
			var a = Panel.HasClass( "theme-fade-a" );
			Panel.SetClass( "theme-fade-a", !a );
			Panel.SetClass( "theme-fade-b", a );
		}
		ShowThemeButton();
	}

	void ShowThemeButton()
	{
		// A rebuilt tree (the menu reopened) leaves the old button deleted until OnTreeFirstBuilt makes the new one
		if ( _themeButton is null || !_themeButton.IsValid() ) return;
		_themeButton.SetIcon( _darkShown ? "sun" : "moon" );
		_themeButton.Rename( _darkShown ? "Light theme" : "Dark theme" );
	}

	// The mood's class on the root (`mood-<name>`), and the key light's side for the glass's lit edges
	void ShowMood( PicassoMoodSystem mood )
	{
		if ( mood is null || Panel is null ) return;
		// Only on a change (no string made per frame); a reload can rebuild the root panel, so the class itself is checked
		if ( mood.Name != _moodName || _moodShown == "" || !Panel.HasClass( _moodShown ) )
		{
			if ( _moodShown != "" ) Panel.RemoveClass( _moodShown );
			_moodName = mood.Name;
			_moodShown = "mood-" + _moodName;
			Panel.AddClass( _moodShown );
		}
		var side = mood.KeyDirection.x <= 0f ? 1 : 2;
		if ( side != _keySide || !Panel.HasClass( side == 1 ? "key-left" : "key-right" ) )
		{
			_keySide = side;
			Panel.SetClass( "key-left", side == 1 );
			Panel.SetClass( "key-right", side == 2 );
		}
	}

	void FlipTheme()
	{
		_preferences.Theme = _darkShown ? "light" : "";
		_preferences.Save();
		ApplyTheme( true );
	}

	/// <summary>Sets the theme: "" (or "dark") for dark, "light" for light (saved, as the settings popover does).</summary>
	public void SetTheme( string theme )
	{
		_preferences.Theme = theme ?? "";
		_preferences.Save();
		ApplyTheme( true );
	}

	/// <summary>Opens Menu settings (theme, motion, the menu key, sound) on the menu's next update.</summary>
	public void OpenMenuSettings() => _settingsWanted = true;

	void ShowSettings()
	{
		_settingsWanted = false;
		OpenSettings();
	}

	// The menu's settings: theme (dark, light), reduce motion, the studio's grid, the menu key, sound
	void OpenSettings()
	{
		var anchor = _toolbar.Tools;
		var popover = PicassoPopover.Below( anchor );
		popover.AddClass( "menu-settings" );
		// Two columns, so it fits a 1080p screen without scrolling: the menu and sound on the left, your look on the right
		var column = popover.AddChild<Sandbox.UI.Panel>( "settings-column" );
		var lookColumn = popover.AddChild<Sandbox.UI.Panel>( "settings-column" );
		column.AddChild( new Sandbox.UI.Label( "Menu settings" ) ).AddClass( "popover-title" );

		var themeRow = column.AddChild( new PicassoPropertyRow( "Theme", "theme" ) );
		themeRow.AddClass( "stacked" );
		var theme = new PicassoSegmented();
		themeRow.AddControl( theme );
		theme.Add( "", "Dark", "moon", "" );
		theme.Add( "light", "Light", "sun", "" );
		theme.Set( _preferences.Theme == "light" ? "light" : "", false );
		System.Action<string> pickTheme = value =>
		{
			_preferences.Theme = value;
			_preferences.Save();
			ApplyTheme( true );
		};
		theme.Changed = pickTheme;

		var motionRow = column.AddChild( new PicassoPropertyRow( "Reduce motion", "motion" ) );
		var motion = motionRow.AddToggle();
		motion.Set( _preferences.ReduceMotion, false );
		motionRow.SetTip( "Fades only: no slides, staggers or flicker" );
		System.Action<bool> setMotion = on =>
		{
			_preferences.ReduceMotion = on;
			_preferences.Save();
		};
		motion.Changed = setMotion;

		var gridRow = column.AddChild( new PicassoPropertyRow( "Floor grid", "grid" ) );
		var grid = gridRow.AddToggle();
		grid.Default = true;
		grid.Set( _preferences.Grid, false );
		System.Action<bool> setGrid = on =>
		{
			_preferences.Grid = on;
			_preferences.Save();
		};
		grid.Changed = setGrid;

		// The key that opens and closes the menu (picasso/ui.json): Change waits for a key; there is always one
		var keyRow = column.AddChild( new PicassoPropertyRow( "Menu key", "menu-key" ) );
		keyRow.AddClass( "stacked" );
		keyRow.AddControl( new PicassoMenuKeyControls( keyRow ) );

		// Sound: off by default; your volume is kept in picasso/ui.json
		column.AddChild( new Sandbox.UI.Label( "Sound" ) ).AddClass( "popover-title" );
		var soundRow = column.AddChild( new PicassoPropertyRow( "Sound", "sound" ) );
		var sound = soundRow.AddToggle();
		sound.Default = false;
		sound.Set( PicassoUiSound.IsOn(), false );
		soundRow.SetTip( "A quiet room tone and soft clicks" );
		var volumeRow = column.AddChild( new PicassoPropertyRow( "Volume", "volume" ) );
		var volume = volumeRow.AddSlider();
		volume.Min = 0f;
		volume.Max = 100f;
		volume.Step = 1f;
		volume.Decimals = 0;
		volume.Unit = "%";
		volume.Default = 60f;
		volume.Set( PicassoUiSound.Volume() * 100f, false );
		volumeRow.SetClass( "disabled", !PicassoUiSound.IsOn() );
		System.Action<float> setVolume = value => PicassoUiSound.SetVolume( value / 100f );
		volume.Changed = setVolume;
		System.Action<bool> setSound = on =>
		{
			PicassoUiSound.SetOn( on );
			volumeRow.SetClass( "disabled", !on );
			if ( on ) PicassoUiSound.Select();
		};
		sound.Changed = setSound;
		column.AddChild( new PicassoEffectsSoundSettings() );

		// Your own picture look (post-processing only you see)
		new PicassoMenuLook( lookColumn, Scene.GetSystem<PicassoPostFxSystem>() );
	}

	// ------------------------------------------------------------------ sections

	// Shows what the picked section has: a window section (Models, Weapons, Poses, Loadouts, Workshop, Server) as a
	// window above the rail, a workspace section (Customize, Dresser, Paint, Effects, View model, Scenes) over the whole
	// screen with the rail hidden; "" shows nothing
	void Open( string section )
	{
		// The host set your character: nothing opens
		if ( Forced ) section = "";
		// Another section leaves the code: unsaved edits go back
		if ( CodeOpen ) _code.GoBack();
		CloseLayers();
		if ( _page is not null && _page.IsValid() ) Leave( _page );
		_page = null;
		_pageWindow = null;
		_workshop = null;
		_admin = null;
		_weapons = null;
		_loadouts = null;
		_posesPage = null;
		_models = null;
		if ( CustomizeOpen ) _customize.ClosePart();
		// Closing the Dresser lets your character go from its pose
		if ( _workspace is not null && _workspace.IsValid() ) _workspace.Delete( true );
		_workspace = null;
		_customize = null;
		_dresser = null;
		_paint = null;
		_effects = null;
		_viewModel = null;
		_scenes = null;

		if ( section == "paint" )
		{
			_paint = _workspaceHost.AddChild( new PicassoPaintPage( Scene ) );
			_workspace = _paint;
		}
		else if ( section == "effects" )
		{
			_effects = _workspaceHost.AddChild( new PicassoEffectsPage( Scene ) );
			System.Action<int> publishEffect = index => OpenPublish( "effect", index.ToString() );
			_effects.Publish = publishEffect;
			_workspace = _effects;
		}
		else if ( section == "dresser" )
		{
			_dresser = _workspaceHost.AddChild( new PicassoDresserPage( Scene.GetSystem<PicassoDresserSystem>(), Scene, Callouts, Scene.GetSystem<PicassoLookSystem>() ) );
			_workspace = _dresser;
		}
		else if ( section == "viewmodel" )
		{
			_viewModel = _workspaceHost.AddChild( new PicassoViewModelPage( Scene ) );
			_workspace = _viewModel;
		}
		else if ( section == "scenes" )
		{
			_scenes = _workspaceHost.AddChild( new PicassoScenesPage( Scene ) );
			_workspace = _scenes;
		}
		else if ( section == "customize" )
		{
			System.Action<PicassoCalloutFocus> focus = shot => _camera.FocusOn( shot.Target, shot.Distance, shot.Yaw, shot.Pitch, Camera.FlightSeconds );
			System.Action unfocus = () => _camera.ClearFocus( Camera.FlightSeconds );
			System.Action<bool> hideCosmetics = hide => _camera.HideCosmetics( hide );
			_customize = _workspaceHost.AddChild( new PicassoCustomizePage( Scene, Callouts, Scene.GetSystem<PicassoLookSystem>(), focus, unfocus, hideCosmetics ) );
			_workspace = _customize;
		}
		else if ( section == "workshop" )
		{
			_workshop = WindowHost.AddChild( new PicassoWorkshopPage( Scene ) );
			System.Action<int> edit = i =>
			{
				_toolbar.PickSection( "effects" );
				if ( EffectsOpen ) _effects.EditEffect( i );
			};
			_workshop.EditEffect = edit;
			System.Action<string> editItem = key =>
			{
				_toolbar.PickSection( "weapons" );
				if ( WeaponsOpen ) _weapons.OpenSkins( key );
			};
			_workshop.EditItem = editItem;
			System.Action<string> editFinish = name =>
			{
				_toolbar.PickSection( "weapons" );
				if ( WeaponsOpen ) _weapons.OpenFinish( name );
			};
			_workshop.EditFinish = editFinish;
			_page = _workshop;
		}
		else if ( section == "weapons" )
		{
			_weapons = WindowHost.AddChild( new PicassoWeaponsPage( Scene ) );
			_page = _weapons;
		}
		else if ( section == "models" )
		{
			_models = WindowHost.AddChild( new PicassoModelsPage( Scene ) );
			System.Action done = () => _toolbar.Unpick();
			_models.Done = done;
			_page = _models;
		}
		else if ( section == "poses" )
		{
			_posesPage = WindowHost.AddChild( new PicassoPosesPage( Scene ) );
			System.Action<int> publish = index => OpenPublish( "pose", index.ToString() );
			_posesPage.Publish = publish;
			_page = _posesPage;
		}
		else if ( section == "loadouts" )
		{
			_loadouts = WindowHost.AddChild( new PicassoLoadoutsPage( Scene ) );
			_page = _loadouts;
		}
		else if ( section == "server" )
		{
			_admin = WindowHost.AddChild( new PicassoAdminPage( Scene ) );
			System.Action adminDone = () => _toolbar.Unpick();
			_admin.Done = adminDone;
			_page = _admin;
		}
	}

	// A page leaving the right side: it fades and moves 16px right (200ms), then goes
	void Leave( Sandbox.UI.Panel page )
	{
		page.AddClass( "page-leaving" );
		_leaving.Add( page );
		_leftAt.Add( RealTime.Now );
	}

	// Escape: closes the topmost popup first, then the appearance code (its reference, then the code: what you wore
	// comes back), then the page's innermost level (an open part, the Dresser's picker, an author's view, a paint
	// tool …), then folds the picked section (a workspace closes), then closes the menu. Escape in a text field at the top
	// level only leaves the field, and Escapes that come together (a key repeating through a long frame) stop there: the
	// menu closes only on an Escape of its own
	void Back()
	{
		var now = RealTime.Now;
		var together = now - _backAt < EscapeRepeatSeconds;
		_backAt = now;
		_viewport?.StopDrag();
		if ( PicassoLayer.CloseTop( Panel ) ) return;
		if ( CodeOpen && _code.Back() ) return;
		if ( _staff is not null && _staff.Back() ) return;
		// The History window floats over every section: Escape closes it first
		if ( HistoryOpen )
		{
			CloseHistory();
			return;
		}
		if ( _viewport is not null && _viewport.Offer( "escape", false, false, false ) ) return;
		if ( PageBack() ) return;
		if ( _toolbar.HasPick ) _toolbar.Unpick();
		else if ( LeaveTextField() ) return;
		else if ( !together ) Close( "Escape at the top level" );
	}

	// Escapes closer together than this are one held or repeated key (seconds)
	const float EscapeRepeatSeconds = 0.35f;
	float _backAt = -1f;

	// Takes the keyboard from a text field in the menu that has it; false when none has
	bool LeaveTextField()
	{
		foreach ( var child in Panel.Descendants )
		{
			if ( child is Sandbox.UI.TextEntry entry && entry.HasFocus )
			{
				// Focus on the viewport takes it from the field
				_viewport?.Focus();
				return true;
			}
		}
		return false;
	}

	// The open page's own Escape: true when it went back one level inside
	bool PageBack()
	{
		if ( CustomizeOpen ) return _customize.Back();
		if ( DresserOpen ) return _dresser.Back();
		if ( PaintOpen ) return _paint.Back();
		if ( EffectsOpen ) return _effects.Back();
		if ( ViewModelOpen ) return _viewModel.Back();
		if ( ScenesOpen ) return _scenes.Back();
		if ( WorkshopOpen ) return _workshop.Back();
		if ( AdminOpen ) return _admin.Back();
		if ( WeaponsOpen ) return _weapons.Back();
		if ( LoadoutsOpen ) return _loadouts.Back();
		if ( PosesOpen ) return _posesPage.Back();
		if ( ModelsOpen ) return _models.Back();
		return false;
	}

	void CloseLayers()
	{
		if ( Panel is null ) return;
		while ( PicassoLayer.CloseTop( Panel ) ) { }
	}

	// Ctrl+F or /: the open page's search field
	void FocusSearch()
	{
		var page = _page is not null && _page.IsValid() ? _page : _workspace;
		if ( page is null || !page.IsValid() ) return;
		foreach ( var child in page.Descendants )
		{
			if ( child is PicassoPageFrame frame && frame.FocusSearch() ) return;
			if ( child is Sandbox.UI.TextEntry entry && entry.HasClass( "picasso-search" ) )
			{
				entry.Focus();
				return;
			}
		}
	}

	void Close( string reason )
	{
		LastCloseReason = reason;
		GameObject.Enabled = false;
	}

	// ------------------------------------------------------------------ the 3D context menu

	// Right-click over the world: the weapon, a cosmetic, a body part, or empty space, each with its own actions; the
	// open page may add its own after them
	void OpenWorldMenu()
	{
		if ( Forced ) return;
		var camera = _camera.TakenCamera;
		var player = _camera.TakenPlayer;
		if ( !camera.IsValid() ) return;

		var ray = camera.ScreenPixelToRay( Mouse.Position );
		var menu = PicassoContextMenu.OpenAt( Panel, Mouse.Position );

		var weapons = Scene.GetSystem<PicassoWeaponSystem>();
		var dresser = Scene.GetSystem<PicassoDresserSystem>();
		var cosmetic = dresser is not null ? dresser.CosmeticAt( ray ) : -1;
		var part = player.IsValid() ? PartUnder( player.Renderer, ray ) : "";

		// Over the code, only the view's own actions: the rest would leave it
		if ( CodeOpen ) EmptyMenu( menu );
		else if ( weapons is not null && weapons.Held != "" && weapons.HitsHeld( ray ) ) WeaponMenu( menu, weapons );
		else if ( cosmetic >= 0 ) CosmeticMenu( menu, dresser, cosmetic );
		else if ( part != "" ) PartMenu( menu, part );
		else EmptyMenu( menu );

		var page = _viewport.World is not null ? _viewport.World.Menu : null;
		if ( page is not null )
		{
			menu.AddSeparator();
			page( menu );
		}
	}

	// The part whose bone the cursor's ray passes nearest, within reach; "" for none
	string PartUnder( SkinnedModelRenderer body, Ray ray )
	{
		if ( !body.IsValid() || body.Model is null || body.SceneModel is null ) return "";

		var scale = body.Model.Bounds.Size.z > 0f ? body.Model.Bounds.Size.z / 72f : 1f;
		var best = BoneReach * scale;
		var found = "";
		for ( int i = 0; i < body.Model.BoneCount; i++ )
		{
			var at = body.SceneModel.GetBoneWorldTransform( i ).Position;
			var along = Vector3.Dot( at - ray.Position, ray.Forward );
			if ( along <= 0f ) continue;
			var miss = (ray.Position + ray.Forward * along - at).Length;
			if ( miss >= best ) continue;

			var part = PicassoMenuTargets.PartOfBone( body.Model.GetBoneName( i ) );
			if ( part == "" ) continue;
			best = miss;
			found = part;
		}
		return found;
	}

	void PartMenu( PicassoContextMenu menu, string part )
	{
		menu.AddHeading( part );
		System.Action colour = () => OpenPart( part );
		menu.Add( "colour", "Colour and shape…", "", true, "", colour );
		var piece = PicassoMenuTargets.PaintPiece( part );
		var looks = Scene.GetSystem<PicassoLookSystem>();
		System.Action<PicassoContextMenu> finishes = sub =>
		{
			foreach ( var finish in new PicassoFinishes().All )
			{
				var name = finish.Name;
				System.Action use = () =>
				{
					looks.Look.Paint( piece ).Finish = name;
					looks.Save();
				};
				sub.Add( "", name == "" ? "Skin" : name, "", true, "", use );
			}
		};
		if ( piece != "" && looks is not null ) menu.AddSubmenu( "finish", "Finish", finishes );
		System.Action paint = () => _toolbar.PickSection( "paint" );
		menu.Add( "brush", "Paint here", "B", true, "", paint );
		System.Action effects = () => _toolbar.PickSection( "effects" );
		menu.Add( "effects", "Effects on this part", "", true, "", effects );
		System.Action code = () => OpenCode( null, "look" );
		menu.Add( "code", "Edit as code", "", true, "", code );
		menu.AddSeparator();
		var painted = looks is not null && looks.Look.FindPaint( piece ) is not null && looks.Look.FindPaint( piece ).IsSet();
		System.Action reset = () =>
		{
			var was = new PicassoPaint();
			was.CopyFrom( looks.Look.FindPaint( piece ) );
			looks.Look.FindPaint( piece ).Clear();
			looks.Save();
			System.Action undo = () =>
			{
				looks.Look.Paint( piece ).CopyFrom( was );
				looks.Save();
			};
			PicassoToasts.Show( Panel, part + " colour reset", "info", "Undo", undo );
		};
		menu.Add( "reset", "Reset colour", "R", painted, "Nothing to reset: this part has its own colour", reset );
	}

	void CosmeticMenu( PicassoContextMenu menu, PicassoDresserSystem dresser, int index )
	{
		var worn = dresser.WornAt( index );
		menu.AddHeading( worn is not null && worn.Item is not null ? worn.Item.Title : "Cosmetic" );
		System.Action edit = () =>
		{
			_toolbar.PickSection( "dresser" );
			if ( DresserOpen ) _dresser.EditCosmetic( index, false );
		};
		menu.Add( "edit", "Move, turn, size", "G", true, "", edit );
		var free = index >= 0 && index < dresser.Cosmetics.Worn.Count && dresser.Cosmetics.Worn[index].Free;
		System.Action placement = () =>
		{
			// Undo puts its settings back exactly (switching back would keep where it shows, not what it was set to)
			var was = Json.Serialize( dresser.Cosmetics.Worn[index] );
			if ( !dresser.SetFree( index, !free ) ) return;
			System.Action undo = () =>
			{
				if ( index >= dresser.Cosmetics.Worn.Count ) return;
				dresser.Cosmetics.Worn[index] = Json.Deserialize<PicassoCosmetic>( was );
				dresser.Save();
			};
			PicassoToasts.Show( Panel, free ? "Fits your body again" : "Placed freely: it stays where you put it", "info", "Undo", undo );
		};
		menu.Add( free ? "pin" : "unlock", free ? "Fit to body" : "Free placement", "F", dresser.CanPlaceFreely( index ), "This item isn't loaded here", placement );
		System.Action colour = () =>
		{
			_toolbar.PickSection( "dresser" );
			if ( DresserOpen ) _dresser.EditCosmetic( index, true );
		};
		menu.Add( "colour", "Colour…", "", true, "", colour );
		System.Action code = () => OpenCode( null, "cosmetics" );
		menu.Add( "code", "Edit as code", "", true, "", code );
		System.Action duplicate = () =>
		{
			var copy = Json.Deserialize<PicassoCosmetic>( Json.Serialize( dresser.Cosmetics.Worn[index] ) );
			dresser.Cosmetics.Worn.Add( copy );
			dresser.Save();
		};
		menu.Add( "duplicate", "Duplicate", "Shift+D", dresser.CanWear, "You're wearing as many as you can", duplicate );
		menu.AddSeparator();
		System.Action takeOff = () =>
		{
			var was = dresser.Cosmetics.Worn[index];
			dresser.TakeOff( index );
			System.Action undo = () =>
			{
				dresser.Cosmetics.Worn.Insert( Math.Min( index, dresser.Cosmetics.Worn.Count ), was );
				dresser.Save();
			};
			PicassoToasts.Show( Panel, "Taken off", "info", "Undo", undo );
		};
		menu.Add( "take-off", "Take off", "Del", true, "", takeOff );
	}

	void WeaponMenu( PicassoContextMenu menu, PicassoWeaponSystem weapons )
	{
		var key = weapons.Held;
		menu.AddHeading( weapons.WeaponName( key ) );
		System.Action edit = () => _toolbar.PickSection( "weapons" );
		menu.Add( "edit", "Customize weapon", "", true, "", edit );
		menu.Add( "finish", "Presets", "", true, "", edit );
		System.Action<PicassoContextMenu> skins = sub =>
		{
			var count = weapons.SkinCount( key );
			System.Action none = null;
			if ( count == 0 ) sub.Add( "", "No skins yet", "", false, "Make one in Weapons", none );
			for ( int i = 0; i < count; i++ )
			{
				var skin = i;
				System.Action use = () => weapons.UseSkin( key, skin );
				sub.Add( weapons.ActiveSkin( key ) == i ? "check" : "", weapons.SkinName( key, i ), "", true, "", use );
			}
		};
		menu.AddSubmenu( "skins", "Skins", skins );
		System.Action<PicassoContextMenu> effects = sub =>
		{
			var active = weapons.ActiveEffects( key );
			System.Action none = null;
			if ( active.Count == 0 ) sub.Add( "", "No effects on this skin", "", false, "Attach one in Weapons", none );
			foreach ( var effect in active ) sub.Add( "effects", effect, "", false, "", none );
			sub.AddSeparator();
			System.Action open = () => _toolbar.PickSection( "effects" );
			sub.Add( "add", "Open Effects", "", true, "", open );
		};
		menu.AddSubmenu( "effects", "Effects", effects );
		System.Action code = () => OpenCode( null, "weapons" );
		menu.Add( "code", "Edit as code", "", true, "", code );
	}

	void EmptyMenu( PicassoContextMenu menu )
	{
		System.Action reset = () => _camera.ResetView( Camera );
		menu.Add( "camera-reset", "Reset camera", "Home", true, "", reset );
		System.Action grid = () =>
		{
			_preferences.Grid = !_preferences.Grid;
			_preferences.Save();
		};
		menu.Add( "grid", _preferences.Grid ? "Hide floor grid" : "Show floor grid", "", true, "", grid );
		System.Action theme = FlipTheme;
		menu.Add( _darkShown ? "sun" : "moon", _darkShown ? "Light theme" : "Dark theme", "", true, "", theme );
	}

	// Customize, opened on a part
	void OpenPart( string part )
	{
		_toolbar.PickSection( "customize" );
		if ( CustomizeOpen ) _customize.OpenPartNamed( part );
	}

	// ------------------------------------------------------------------ the command palette (Ctrl+K)

	void OpenPalette()
	{
		if ( Forced ) return;
		Palette();
	}

	// Every place and action the palette offers, each with its key
	List<PicassoMenuCommand> Commands()
	{
		var commands = new List<PicassoMenuCommand>();
		// The sections in the rail's order, each with its number key
		for ( int i = 0; i < _toolbar.Count; i++ )
		{
			var section = _toolbar.SectionAt( i );
			System.Action pick = () => _toolbar.PickSection( section );
			Command( commands, "Section", _toolbar.TitleAt( i ), PicassoMenuToolbar.KeyOf( i ), "", pick );
		}
		System.Action history = ShowHistory;
		Command( commands, "Section", "History", "", "paint-history", history );

		string[] parts = new string[] { "Head", "Face", "Torso", "Arms", "Hands", "Legs", "Feet" };
		foreach ( var name in parts )
		{
			var part = name;
			System.Action open = () => OpenPart( part );
			Command( commands, "Customize", part, "", "colour", open );
		}

		// Your first loadouts, to put on from anywhere in the menu
		var loadouts = Scene.GetSystem<PicassoLoadoutSystem>();
		if ( loadouts is not null )
		{
			var list = loadouts.Loadouts;
			for ( int i = 0; i < Math.Min( list.Count, 9 ); i++ )
			{
				var id = list[i].Id;
				System.Action wear = () =>
				{
					if ( !loadouts.Apply( id ) ) PicassoToasts.Show( Panel, loadouts.LastError, "error", "", null );
				};
				Command( commands, "Loadouts", "Put on " + list[i].Name, "", "loadout-apply", wear );
			}
		}

		System.Action code = () => OpenCode( null, "" );
		Command( commands, "Code", "Appearance code", "C", "code", code );
		string[] focuses = new string[] { "look", "cosmetics", "paint", "effects", "weapons" };
		string[] focusTitles = new string[] { "Look as code", "Cosmetics as code", "Paint as code", "Effects as code", "Weapon skins as code" };
		for ( int i = 0; i < focuses.Length; i++ )
		{
			var focus = focuses[i];
			System.Action open = () => OpenCode( null, focus );
			Command( commands, "Code", focusTitles[i], "", "code", open );
		}

		System.Action theme = FlipTheme;
		Command( commands, "Menu", _darkShown ? "Light theme" : "Dark theme", "", _darkShown ? "sun" : "moon", theme );
		System.Action settings = OpenSettings;
		Command( commands, "Menu", "Menu settings", "", "settings", settings );
		System.Action reset = () => _camera.ResetView( Camera );
		Command( commands, "Menu", "Reset camera", "Home", "camera-reset", reset );
		System.Action grid = () =>
		{
			_preferences.Grid = !_preferences.Grid;
			_preferences.Save();
		};
		Command( commands, "Menu", _preferences.Grid ? "Hide floor grid" : "Show floor grid", "", "grid", grid );
		System.Action motion = () =>
		{
			_preferences.ReduceMotion = !_preferences.ReduceMotion;
			_preferences.Save();
		};
		Command( commands, "Menu", _preferences.ReduceMotion ? "Full motion" : "Reduce motion", "", "", motion );
		System.Action close = () => Close( "Close the menu, in the command palette" );
		Command( commands, "Menu", "Close the menu", PicassoMenuKeyBinding.Label(), "", close );
		return commands;
	}

	static void Command( List<PicassoMenuCommand> commands, string group, string title, string keys, string icon, System.Action run )
	{
		var command = new PicassoMenuCommand();
		command.Group = group;
		command.Title = title;
		command.Keys = keys;
		command.Icon = icon;
		command.Run = run;
		commands.Add( command );
	}

	/// <summary>Opens the command palette (Ctrl+K; probes).</summary>
	public PicassoMenuPalette Palette()
	{
		CloseLayers();
		return PicassoMenuPalette.Open( Panel, Commands() );
	}
}
