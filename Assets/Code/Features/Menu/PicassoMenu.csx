/// <summary>
/// The Picasso menu: the game camera turns round to face your character, alone in the editing studio
/// (<see cref="PicassoMenuStudio"/>), moved with Blender's mouse controls, with a column of section badges on the left
/// side of the screen. Picking Customize labels your character's parts with callouts; a section with a page slides it
/// in on the right, and the camera moves your character into the space between. Right-clicking the world opens a
/// context menu for what is under the cursor. Your character stands still while the menu is open. Closing it, with P
/// or Escape, puts the camera, the world, your weapon and the HUD back as they were.
/// Theme: dark or light by a class on the root (your pick in picasso/settings.json, else Sandbox's own theme).
/// </summary>
public sealed class PicassoMenu : PanelComponent
{
	const string StyleSheetPath = "/Code/Features/Menu/PicassoMenu.scss";
	const string ControlsStyleSheetPath = "/Code/Core/Controls/PicassoControls.scss";
	const float PageExitSeconds = 0.2f;
	// How near (inches, at the model's scale) the cursor's ray must pass a bone to count as pointing at that part
	const float BoneReach = 5f;

	/// <summary>Where the camera starts and how the mouse moves it.</summary>
	[Property] public PicassoMenuCameraSettings Camera { get; set; } = new PicassoMenuCameraSettings();

	/// <summary>How Customize's callouts lay out.</summary>
	[Property] public PicassoCalloutSettings Callouts { get; set; } = new PicassoCalloutSettings();

	/// <summary>The studio lights on your character while the menu is open.</summary>
	[Property] public PicassoMenuLightSettings Lights { get; set; } = new PicassoMenuLightSettings();

	PicassoMenuCamera _camera = new PicassoMenuCamera();
	PicassoMenuStudio _studio = new PicassoMenuStudio();
	PicassoMenuPreferences _preferences;
	PicassoMenuViewport _viewport;
	PicassoMenuToolbar _toolbar;
	PicassoIconButton _themeButton;
	Sandbox.UI.Panel _brand;
	Sandbox.UI.Panel _calloutHost;
	Sandbox.UI.Panel _goBack;
	Sandbox.UI.Panel _pageHost;
	Sandbox.UI.Panel _page;
	// Made in OnTreeFirstBuilt: in a PanelComponent, a field initializer naming Sandbox.UI.Panel binds "Panel" to the
	// component's own property
	List<Sandbox.UI.Panel> _leaving;
	List<float> _leftAt = new List<float>();
	PicassoDresserPage _dresser;
	PicassoWorkshopPage _workshop;
	PicassoAdminPage _admin;
	PicassoWeaponsPage _weapons;
	PicassoPaintPage _paint;
	PicassoEffectsPage _effects;
	PicassoCallouts _callouts;
	PicassoWorldInput _weaponClick;
	// Appearance code over everything else (its sheet on the right), and a request to open it waiting for the tree
	Sandbox.UI.Panel _codeHost;
	PicassoAppearanceCodePanel _code;
	PicassoWorldInput _codeInput;
	bool _codeWanted;
	PicassoOutfit _codeOutfit;
	string _codeFocus = "";
	bool _darkShown;
	bool _themeKnown;

	protected override void OnTreeFirstBuilt()
	{
		base.OnTreeFirstBuilt();

		_preferences = PicassoMenuPreferences.Load();
		_leaving = new List<Sandbox.UI.Panel>();
		Panel.StyleSheet.Load( ControlsStyleSheetPath );
		Panel.StyleSheet.Load( StyleSheetPath );
		Panel.AddClass( "picasso-menu" );
		ApplyTheme( false );

		System.Action close = Close;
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

		// Under the logo and the buttons
		_calloutHost = _viewport.AddChild<Sandbox.UI.Panel>( "callout-host" );
		_brand = _viewport.AddChild<Sandbox.UI.Panel>( "brand" );
		_brand.AddChild<Sandbox.UI.Panel>( "brand-logo" );
		_brand.AddChild<Sandbox.UI.Panel>( "brand-line" );
		// The one way back on screen, beside the logo (Escape does the same): shown while there is somewhere to go
		// back to, a part open or a section picked
		_goBack = _viewport.AddChild<Sandbox.UI.Panel>( "go-back" );
		_goBack.AddChild( new Sandbox.UI.Label( "Go back" ) ).AddClass( "go-back-words" );
		_goBack.AddChild<Sandbox.UI.Panel>( "go-back-line" );
		_goBack.AddEventListener( "onclick", back );
		System.Action<string> open = Open;
		_toolbar = _viewport.AddChild( new PicassoMenuToolbar( open ) );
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

		_pageHost = _viewport.AddChild<Sandbox.UI.Panel>( "page-host" );
		_codeHost = _viewport.AddChild<Sandbox.UI.Panel>( "code-host" );
		_viewport.Focus();
	}

	protected override void OnEnabled()
	{
		base.OnEnabled();
		_camera.Take( Scene, Camera );

		// Built once and kept: a reopened menu takes the keyboard back, and the mark draws itself in again
		_viewport?.Focus();
		if ( _brand is not null ) PicassoMotion.Flicker( _brand );
	}

	protected override void OnDisabled()
	{
		base.OnDisabled();

		// The menu opens on just your character next time; unsaved code goes back
		if ( CodeOpen ) _code.GoBack();
		_codeWanted = false;
		_toolbar?.Unpick();
		CloseLayers();
		_studio.Remove();
		_camera.Release();
	}

	protected override void OnUpdate()
	{
		// Your theme, else Sandbox's: Sandbox's can change while the menu is open
		ApplyTheme( true );

		// No local player yet when the menu opened (still spawning): take the camera once there is one
		if ( !_camera.IsHeld ) _camera.Take( Scene, Camera );

		// Code asked for before the tree was built (the menu was just made)
		if ( _codeWanted && _viewport is not null ) ShowCode();

		// Your character stands in the middle of the space between the buttons and the open page; with a part open,
		// the part and its panel stand in the middle together; the Dresser has your character in the middle
		var shift = 0f;
		if ( _page is not null && _page.IsValid() )
			shift = (_toolbar.Box.Rect.Right + _page.Box.Rect.Left) * 0.5f - Panel.Box.Rect.Width * 0.5f;
		if ( CalloutsOpen && _callouts.HasOpenPart ) shift = _callouts.FocusShift;
		if ( CodeOpen ) shift = (_toolbar.Box.Rect.Right + _code.Sheet.Box.Rect.Left) * 0.5f - Panel.Box.Rect.Width * 0.5f;
		_camera.ShiftPixels = shift;
		_camera.Apply();

		// The mouse over an open panel is the panel's, not the camera's (the viewport exists once the tree is built)
		if ( _viewport is not null )
		{
			_viewport.Page = CodeOpen ? _code.MouseOwner
				: _page is not null && _page.IsValid() ? _page
				: DresserOpen ? _dresser.MouseOwner
				: PaintOpen ? _paint.MouseOwner
				: EffectsOpen ? _effects.MouseOwner
				: CalloutsOpen ? _callouts.OpenPanel : null;
			_viewport.World = CodeOpen ? _codeInput : DresserOpen ? _dresser.World : PaintOpen ? _paint.World : EffectsOpen ? _effects.World
				: WorkshopOpen ? _workshop.World : AdminOpen ? _admin.World : WeaponsOpen ? _weapons.World : _weaponClick;
		}
		_goBack?.SetClass( "shown", CodeOpen || (CalloutsOpen && _callouts.HasOpenPart) || (_toolbar is not null && _toolbar.HasPick) );
		_calloutHost?.SetClass( "under-code", CodeOpen );
		_pageHost?.SetClass( "under-code", CodeOpen );

		// The studio round your character while the camera is ours
		var camera = _camera.TakenCamera;
		var player = _camera.TakenPlayer;
		if ( camera.IsValid() && player.IsValid() && !_studio.IsOn ) _studio.Create( Scene, camera, player.GameObject );
		_studio.Follow( camera, Lights, _darkShown, _preferences is null || _preferences.Grid );

		// Pages on their way out
		for ( int i = (_leaving is null ? 0 : _leaving.Count) - 1; i >= 0; i-- )
		{
			if ( RealTime.Now - _leftAt[i] < PageExitSeconds ) continue;
			if ( _leaving[i].IsValid() ) _leaving[i].Delete( true );
			_leaving.RemoveAt( i );
			_leftAt.RemoveAt( i );
		}
	}

	bool CalloutsOpen => _callouts is not null && _callouts.IsValid();
	bool DresserOpen => _dresser is not null && _dresser.IsValid();
	bool WorkshopOpen => _workshop is not null && _workshop.IsValid();
	bool AdminOpen => _admin is not null && _admin.IsValid();
	bool WeaponsOpen => _weapons is not null && _weapons.IsValid();
	bool PaintOpen => _paint is not null && _paint.IsValid();
	bool EffectsOpen => _effects is not null && _effects.IsValid();
	bool CodeOpen => _code is not null && _code.IsValid();

	/// <summary>Picks a section by its name ("paint", "dresser", "customize", "effects", "weapons", "workshop", "server").</summary>
	public void PickSection( string name ) => _toolbar.PickSection( name );

	/// <summary>Opens the Workshop's publish form on <paramref name="kind"/> and <paramref name="choice"/> (see <see cref="PicassoWorkshopPage.OpenPublish"/>).</summary>
	public void OpenPublish( string kind, string choice )
	{
		_toolbar.PickSection( "workshop" );
		if ( WorkshopOpen ) _workshop.OpenPublish( kind, choice );
	}

	/// <summary>The appearance code open now (probes), or null.</summary>
	public PicassoAppearanceCodePanel Code => CodeOpen ? _code : null;

	// ------------------------------------------------------------------ appearance code

	/// <summary>
	/// Opens appearance code over the menu: <paramref name="outfit"/>'s, or (null) what you wear, at
	/// <paramref name="focus"/> ("", "look", "cosmetics", "paint", "effects", "weapons"). Code already open goes back
	/// first. Use <see cref="PicassoAppearanceCodeSystem"/> from outside the menu.
	/// </summary>
	public void OpenCode( PicassoOutfit outfit, string focus )
	{
		_codeOutfit = outfit;
		_codeFocus = focus ?? "";
		_codeWanted = true;
		if ( _viewport is not null ) ShowCode();
	}

	void ShowCode()
	{
		_codeWanted = false;
		if ( CodeOpen ) _code.GoBack();
		CloseLayers();

		var session = new PicassoAppearanceCodeSession( Scene, _codeOutfit, _codeFocus );
		_codeOutfit = null;
		_code = _codeHost.AddChild( new PicassoAppearanceCodePanel( session, Scene.GetSystem<PicassoEffectsSystem>() ) );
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
		if ( _themeButton is null ) return;
		_themeButton.SetIcon( _darkShown ? "sun" : "moon" );
		_themeButton.Rename( _darkShown ? "Light theme" : "Dark theme" );
	}

	void FlipTheme()
	{
		_preferences.Theme = _darkShown ? "light" : "dark";
		_preferences.Save();
		ApplyTheme( true );
	}

	/// <summary>Sets the theme: "" follows Sandbox's, "dark" or "light" (saved, as the settings popover does).</summary>
	public void SetTheme( string theme )
	{
		_preferences.Theme = theme ?? "";
		_preferences.Save();
		ApplyTheme( true );
	}

	// The menu's settings: theme (follow Sandbox, dark, light), reduce motion, the studio's grid
	void OpenSettings()
	{
		var anchor = _toolbar.Tools;
		var popover = PicassoPopover.Below( anchor );
		popover.AddClass( "menu-settings" );
		popover.AddChild( new Sandbox.UI.Label( "Menu settings" ) ).AddClass( "popover-title" );

		var themeRow = popover.AddChild( new PicassoPropertyRow( "Theme", "theme" ) );
		themeRow.AddClass( "stacked" );
		var theme = new PicassoSegmented();
		themeRow.AddControl( theme );
		theme.Add( "", "System", "", "Follows Sandbox's own interface theme" );
		theme.Add( "dark", "Dark", "moon", "" );
		theme.Add( "light", "Light", "sun", "" );
		theme.Set( _preferences.Theme, false );
		System.Action<string> pickTheme = value =>
		{
			_preferences.Theme = value;
			_preferences.Save();
			ApplyTheme( true );
		};
		theme.Changed = pickTheme;

		var motionRow = popover.AddChild( new PicassoPropertyRow( "Reduce motion", "motion" ) );
		var motion = motionRow.AddToggle();
		motion.Set( _preferences.ReduceMotion, false );
		motionRow.SetHint( "Fades only: no slides, staggers or flicker" );
		System.Action<bool> setMotion = on =>
		{
			_preferences.ReduceMotion = on;
			_preferences.Save();
		};
		motion.Changed = setMotion;

		var gridRow = popover.AddChild( new PicassoPropertyRow( "Floor grid", "grid" ) );
		var grid = gridRow.AddToggle();
		grid.Default = true;
		grid.Set( _preferences.Grid, false );
		System.Action<bool> setGrid = on =>
		{
			_preferences.Grid = on;
			_preferences.Save();
		};
		grid.Changed = setGrid;
	}

	// ------------------------------------------------------------------ sections

	// Shows what the picked section has: Paint its tools, the Dresser its badges and worn row, Customize its callouts,
	// Effects its library and editor, the Workshop, Weapons and Server their pages; "" shows nothing
	void Open( string section )
	{
		// Another section leaves the code: unsaved edits go back
		if ( CodeOpen ) _code.GoBack();
		CloseLayers();
		if ( _page is not null && _page.IsValid() ) Leave( _page );
		_page = null;
		_workshop = null;
		_admin = null;
		_weapons = null;
		if ( CalloutsOpen )
		{
			_callouts.ClosePart();
			_callouts.Delete( true );
		}
		_callouts = null;
		// Closing the Dresser lets your character go from its pose
		if ( DresserOpen ) _dresser.Delete( true );
		_dresser = null;
		if ( PaintOpen ) _paint.Delete( true );
		_paint = null;
		if ( EffectsOpen ) _effects.Delete( true );
		_effects = null;

		if ( section == "paint" )
		{
			_paint = _calloutHost.AddChild( new PicassoPaintPage( Scene ) );
		}
		else if ( section == "effects" )
		{
			_effects = _calloutHost.AddChild( new PicassoEffectsPage( Scene ) );
		}
		else if ( section == "dresser" )
		{
			_dresser = _calloutHost.AddChild( new PicassoDresserPage( Scene.GetSystem<PicassoDresserSystem>(), Scene, Callouts, Scene.GetSystem<PicassoLookSystem>() ) );
		}
		else if ( section == "workshop" )
		{
			_workshop = _pageHost.AddChild( new PicassoWorkshopPage( Scene ) );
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
			_weapons = _pageHost.AddChild( new PicassoWeaponsPage( Scene ) );
			_page = _weapons;
		}
		else if ( section == "server" )
		{
			_admin = _pageHost.AddChild( new PicassoAdminPage( Scene ) );
			_page = _admin;
		}
		else if ( section == "customize" )
		{
			System.Action<PicassoCalloutFocus> focus = shot => _camera.FocusOn( shot.Target, shot.Distance, shot.Yaw, shot.Pitch, Camera.FlightSeconds );
			System.Action unfocus = () => _camera.ClearFocus( Camera.FlightSeconds );
			System.Action<bool> hideCosmetics = hide => _camera.HideCosmetics( hide );
			_callouts = _calloutHost.AddChild( new PicassoCallouts( Scene, Callouts, Scene.GetSystem<PicassoLookSystem>(), new PicassoCalloutParts(), null, focus, unfocus, hideCosmetics ) );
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
	// comes back), then an open part or the page's innermost popup (the Dresser's picker, an author's view, a paint
	// tool …), then folds the picked section, then closes the menu
	void Back()
	{
		_viewport?.StopDrag();
		if ( PicassoLayer.CloseTop( Panel ) ) return;
		if ( CodeOpen && _code.Back() ) return;
		if ( _viewport is not null && _viewport.Offer( "escape", false, false, false ) ) return;

		if ( CalloutsOpen && _callouts.HasOpenPart ) _callouts.ClosePart();
		else if ( DresserOpen && _dresser.Back() ) return;
		else if ( WorkshopOpen && _workshop.Back() ) return;
		else if ( AdminOpen && _admin.Back() ) return;
		else if ( WeaponsOpen && _weapons.Back() ) return;
		else if ( PaintOpen && _paint.Back() ) return;
		else if ( EffectsOpen && _effects.Back() ) return;
		else if ( _toolbar.HasPick ) _toolbar.Unpick();
		else Close();
	}

	void CloseLayers()
	{
		if ( Panel is null ) return;
		while ( PicassoLayer.CloseTop( Panel ) ) { }
	}

	// Ctrl+F or /: the open page's search field
	void FocusSearch()
	{
		if ( _page is null || !_page.IsValid() ) return;
		foreach ( var child in _page.Descendants )
		{
			if ( child is PicassoPageFrame frame && frame.FocusSearch() ) return;
			if ( child is Sandbox.UI.TextEntry entry && entry.HasClass( "picasso-search" ) )
			{
				entry.Focus();
				return;
			}
		}
	}

	void Close()
	{
		GameObject.Enabled = false;
	}

	// ------------------------------------------------------------------ the 3D context menu

	// Right-click over the world: the weapon, a cosmetic, a body part, or empty space, each with its own actions; the
	// open page may add its own after them
	void OpenWorldMenu()
	{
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
		if ( CalloutsOpen ) _callouts.OpenPartNamed( part );
	}

	// ------------------------------------------------------------------ the command palette (Ctrl+K)

	void OpenPalette()
	{
		Palette();
	}

	// Every place and action the palette offers, each with its key
	List<PicassoMenuCommand> Commands()
	{
		var commands = new List<PicassoMenuCommand>();
		string[] sections = new string[] { "paint", "dresser", "customize", "effects", "weapons", "workshop", "server" };
		string[] titles = new string[] { "Paint", "Dresser", "Customize", "Effects", "Weapons", "Workshop", "Server" };
		for ( int i = 0; i < sections.Length; i++ )
		{
			var section = sections[i];
			System.Action pick = () => _toolbar.PickSection( section );
			Command( commands, "Section", titles[i], (i + 1).ToString(), "", pick );
		}

		string[] parts = new string[] { "Head", "Face", "Torso", "Arms", "Hands", "Legs", "Feet" };
		foreach ( var name in parts )
		{
			var part = name;
			System.Action open = () => OpenPart( part );
			Command( commands, "Customize", part, "", "colour", open );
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
		System.Action close = Close;
		Command( commands, "Menu", "Close the menu", "P", "", close );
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
