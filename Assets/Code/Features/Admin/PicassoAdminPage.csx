/// <summary>
/// The Server window (the menu's "Server" section): a floating <see cref="PicassoWindow"/> over the 3D view, dragged by
/// its title bar (1040 × 680, its place kept in <c>picasso/server-window.json</c>), laid out like the Moderation
/// window: the title bar with a chip (Host, or Player), the tabs with their icons and a search box (Ctrl+F) under it,
/// one help line saying what to do on the tab, and the open tab.
/// - The host gets six tabs: Overview (numbers and quick switches), Players (the list beside the picked player's
///   controls), Models, Rules, History (Held back now, Reports, Log) and On my screen (what you see).
/// - Everyone else gets Overview (what the host holds back from them, and why) and On my screen, opened first.
/// ←/→ turn a list's pages; Escape closes the innermost layer, then the search, then the window (the menu's Go back).
/// Page contract (see the menu's CLAUDE.md): <see cref="MouseOwner"/>, <see cref="World"/>, <see cref="Back"/>.
/// </summary>
public sealed class PicassoAdminPage : Sandbox.UI.Panel
{
	const string StyleSheetPath = "/Code/Features/Admin/PicassoAdminPage.scss";
	const string ControlsPath = "/Code/Core/Controls/PicassoControls.scss";
	const string FramePath = "picasso/server-window.json";
	const float Width = 1040f;
	const float Height = 680f;
	// Lists fed by the workshop (reports) are asked for again this often while shown
	const float PollSeconds = 3f;

	Scene _scene;
	// The tabs a host gets, and everyone else's
	List<string> _hostTabs = new List<string> { "home", "players", "models", "rules", "history", "seeing" };
	List<string> _playerTabs = new List<string> { "home", "seeing" };
	List<string> _tabs = new List<string>();
	PicassoWindow _window;
	PicassoSegmented _tabBar;
	Sandbox.UI.Panel _bar;
	Sandbox.UI.Panel _tabHolder;
	Sandbox.UI.Label _help;
	PicassoTextField _search;
	Sandbox.UI.Panel _body;
	PicassoAdminScreen _screen;
	PicassoContextMenu _menu;
	PicassoAdminNavigator _navigator;
	string _tab = "";
	string _query = "";
	int _seenVersion = -1;
	int _seenPlayers = -1;
	float _polledAt;
	bool _hostShown;

	public PicassoAdminPage( Scene scene )
	{
		_scene = scene;
		StyleSheet.Load( ControlsPath );
		StyleSheet.Load( StyleSheetPath );
		AddClass( "picasso-admin-host" );

		_window = AddChild( new PicassoWindow( "Server", FramePath, Width, Height, Width, Height, false ) );
		_window.AddClass( "server-shell" );
		System.Action close = () =>
		{
			var done = Done;
			if ( done is not null ) done();
		};
		_window.Tools.AddChild( new PicassoIconButton( "close", "Close", "Esc", close ) ).AddClass( "server-close" );
		var root = _window.Body;
		root.AddClass( "server-window" );

		_bar = root.AddChild<Sandbox.UI.Panel>( "server-bar" );
		_tabHolder = _bar.AddChild<Sandbox.UI.Panel>( "server-tab-holder" );
		var field = _bar.AddChild<Sandbox.UI.Panel>( "picasso-search-field server-search" );
		PicassoIcons.Add( field, "search" );
		_search = field.AddChild( new PicassoTextField() );
		_search.AddClass( "picasso-search" );
		_search.Placeholder = "Search (Ctrl+F)";

		_help = root.AddChild( new Sandbox.UI.Label( "" ) );
		_help.AddClass( "server-help" );
		_body = root.AddChild<Sandbox.UI.Panel>( "server-body" );

		World = new PicassoWorldInput();
		System.Action<PicassoKey> key = Key;
		World.Key = key;

		_navigator = new PicassoAdminNavigator( scene );
		System.Action<string> opener = Open;
		_navigator.Opener = opener;
		System.Func<PicassoContextMenu> menu = NewMenu;
		_navigator.MenuMaker = menu;

		ShowRole();
	}

	/// <summary>The window takes the mouse over all of it.</summary>
	public Sandbox.UI.Panel MouseOwner => _window;

	/// <summary>Told when the window's close button is pressed (the menu folds the Server section).</summary>
	public System.Action Done { get; set; }

	/// <summary>Keys while the menu has the keyboard: Ctrl+F searches, ←/→ turn the pages of the tab's list.</summary>
	public PicassoWorldInput World { get; private set; }

	/// <summary>The game scene the window works on.</summary>
	public Scene GameScene => _scene;

	/// <summary>The server rules (and what you see).</summary>
	public PicassoServerRulesSystem Rules => _scene.GetSystem<PicassoServerRulesSystem>();

	/// <summary>The search box's text, lower case and trimmed.</summary>
	public string Query => _query;

	/// <summary>The tab shown.</summary>
	public string Tab => _tab;

	/// <summary>How far (pixels) the camera moves your character to stand beside the window (see <see cref="PicassoWindow.CharacterShift"/>).</summary>
	public float CharacterShift( float from, float width ) => _window.CharacterShift( from, width );

	/// <summary>Go back: closes a right-click menu, the tab's innermost layer, the search, in that order; false when there was nothing.</summary>
	public bool Back()
	{
		if ( CloseMenu() ) return true;
		if ( _screen is not null && _screen.Back() ) return true;
		if ( (_search.Text ?? "") != "" )
		{
			_search.Text = "";
			return true;
		}
		return false;
	}

	/// <summary>
	/// Shows tab <paramref name="tab"/> (see the tabs; "player" is Players; "blocked", "reports" (or "workshop") and
	/// "log" open History on that list); a tab the role hasn't falls back to its first.
	/// </summary>
	public void Open( string tab )
	{
		if ( tab == "player" ) tab = "players";
		var history = tab == "blocked" ? PicassoAdminHistory.HeldView
			: tab == "reports" || tab == "workshop" ? PicassoAdminHistory.ReportsView
			: tab == "log" ? PicassoAdminHistory.LogView : "";
		if ( history != "" )
		{
			PicassoUiMemory.Set( PicassoAdminHistory.MemoryKey, history );
			tab = "history";
		}
		if ( !_tabs.Contains( tab ) ) tab = _hostShown ? "home" : "seeing";
		_tab = tab;
		PicassoUiMemory.Set( _hostShown ? "server/tab" : "server/tab/player", tab );
		_tabBar.Set( tab, false );
		ShowHelp();

		PicassoAdminScreen screen = null;
		if ( tab == "players" ) screen = new PicassoAdminPlayers( _navigator );
		else if ( tab == "models" ) screen = new PicassoAdminModelsScreen( _navigator );
		else if ( tab == "rules" ) screen = new PicassoAdminRulesScreen( _navigator );
		else if ( tab == "history" ) screen = new PicassoAdminHistory( _navigator );
		else if ( tab == "seeing" ) screen = new PicassoAdminMine( _navigator );
		else screen = new PicassoAdminHome( _navigator );
		Show( screen );
	}

	// The help line: what to do on the open tab, one sentence
	void ShowHelp()
	{
		var text = "";
		if ( _tab == "players" ) text = "Pick a player to see their controls, or right-click one for the common actions.";
		else if ( _tab == "models" ) text = "Choose where player models may come from, then turn off or list single ones.";
		else if ( _tab == "rules" ) text = "Turn on or off what every player but you may do and show; it applies at once.";
		else if ( _tab == "history" ) text = "See what is held back now, the reports waiting for you and what you changed.";
		else if ( _tab == "seeing" ) text = "Choose how much of the others you see; this is only on your screen, on every server.";
		else if ( _hostShown ) text = "Check who is here and the reports waiting, or flip a quick switch.";
		else text = "The host decides what players can do here; this is what they hold back from you, and why.";
		_help.Text = text;
	}

	void Show( PicassoAdminScreen screen )
	{
		CloseMenu();
		if ( _screen is not null && _screen.IsValid() ) _screen.Delete( true );
		_screen = _body.AddChild( screen );
		_screen.Refresh();
		_screen.Search( _query );
		_seenVersion = Rules.Version;
		_polledAt = RealTime.Now;
	}

	/// <summary>A fresh right-click menu at the mouse (in its own layer, kept on screen); add its actions.</summary>
	public PicassoContextMenu NewMenu()
	{
		CloseMenu();
		_menu = PicassoContextMenu.OpenAt( this, Mouse.Position );
		return _menu;
	}

	/// <summary>Closes the right-click menu; false when none was open.</summary>
	public bool CloseMenu()
	{
		if ( _menu is null || !_menu.IsValid() )
		{
			_menu = null;
			return false;
		}
		_menu.Close();
		_menu = null;
		return true;
	}

	protected override void OnMouseDown( Sandbox.UI.MousePanelEvent e )
	{
		base.OnMouseDown( e );
		// A press anywhere but on the menu closes it
		if ( _menu is not null && _menu.IsValid() && !_menu.HasHovered ) CloseMenu();
	}

	void Key( PicassoKey key )
	{
		if ( key.Ctrl && key.Button == "f" )
		{
			_search.Focus();
			key.Used = true;
			return;
		}
		if ( _screen is null ) return;
		if ( key.Button == "left" || key.Button == "leftarrow" ) key.Used = _screen.Turn( -1 );
		else if ( key.Button == "right" || key.Button == "rightarrow" ) key.Used = _screen.Turn( 1 );
	}

	public override void Tick()
	{
		base.Tick();
		var rules = Rules;
		if ( rules is null ) return;

		if ( rules.IsHost != _hostShown ) ShowRole();

		var query = (_search.Text ?? "").Trim().ToLowerInvariant();
		if ( query != _query )
		{
			_query = query;
			if ( _screen is not null ) _screen.Search( _query );
		}

		var players = Connection.All.Count;
		var poll = _screen is not null && _screen.Polls && RealTime.Now - _polledAt >= PollSeconds;
		if ( rules.Version == _seenVersion && players == _seenPlayers && !poll ) return;
		_seenVersion = rules.Version;
		_seenPlayers = players;
		_polledAt = RealTime.Now;
		ShowChip();
		if ( _screen is not null )
		{
			_screen.Refresh();
			_screen.Search( _query );
		}
	}

	// The host gets the admin and what they see; everyone else what is held back from them and what they see
	void ShowRole()
	{
		_hostShown = Rules.IsHost;
		_window.SetClass( "host", _hostShown );
		_window.Title = "Server";
		BuildTabs();
		ShowChip();
		// The tab you left (On my screen the first time for a player who isn't hosting)
		var kept = _hostShown ? PicassoUiMemory.Get( "server/tab", "home" ) : PicassoUiMemory.Get( "server/tab/player", "seeing" );
		Open( kept );
	}

	// The tab bar for the role: made again when it changes, so the picked line is sized for its tabs
	void BuildTabs()
	{
		_tabHolder.DeleteChildren( true );
		_tabs = _hostShown ? _hostTabs : _playerTabs;
		_tabBar = _tabHolder.AddChild( new PicassoSegmented() );
		_tabBar.AddClass( "tabs" );
		_tabBar.AddClass( "server-tabs" );
		if ( _hostShown )
		{
			_tabBar.Add( "home", "Overview", "grid", "Players here, reports waiting and quick switches" );
			_tabBar.Add( "players", "Players", "person", "Everyone here: set their character, mute or hide what they show" );
			_tabBar.Add( "models", "Models", "model-human", "Which player models may be worn here" );
			_tabBar.Add( "rules", "Rules", "settings", "What every player but you may do and show" );
			_tabBar.Add( "history", "History", "timer", "Held back now, reports and the log of what you changed" );
		}
		else _tabBar.Add( "home", "Overview", "grid", "What the host holds back from you here, and why" );
		_tabBar.Add( "seeing", "On my screen", "preview", "What you see: only on your screen, on every server" );
		System.Action<string> picked = Open;
		_tabBar.Changed = picked;
	}

	// The title's chip: who you are here, the headline as its tooltip
	void ShowChip()
	{
		var others = Connection.All.Count - 1;
		if ( _hostShown ) _window.SetChip( "Host", false, "You host, " + (others <= 0 ? "nobody else is here" : others == 1 ? "1 other player is here" : others + " other players are here")
			+ ". What you set applies whenever you host; nothing here changes a player's own saves." );
		else _window.SetChip( "Player", false, "The host decides what players can do here. On my screen is only yours, on every server." );
	}
}
