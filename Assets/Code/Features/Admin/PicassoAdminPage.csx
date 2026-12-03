/// <summary>
/// The Server window (the menu's "Server" section): a floating <see cref="PicassoWindow"/> over the 3D view, dragged by
/// its title bar (its place kept in <c>picasso/server-window.json</c>), modelled on the Player Model Selector's server
/// page: few tabs, plain switches, the rest folded under Advanced.
/// - The host gets three tabs: Rules (what players can do, models, effects, the world editor; Advanced folded),
///   Players (the list, then one player's page with a back arrow) and Blocked (Blocked, Allowed models, Reports, Log;
///   "Block something" bottom right). The search box filters the open tab (Ctrl+F).
/// - Everyone else gets one view without tabs: what the host holds back from them and why, and On my screen.
/// The world prompt over a player opens the window on that player's page
/// (<see cref="PicassoServerRulesSystem.OpenPlayerControls"/>). ←/→ turn a list's pages; Escape closes the innermost
/// layer, then the search, then the window (the menu's Go back).
/// Page contract (see the menu's CLAUDE.md): <see cref="MouseOwner"/>, <see cref="World"/>, <see cref="Back"/>.
/// </summary>
public sealed class PicassoAdminPage : Sandbox.UI.Panel
{
	const string StyleSheetPath = "/Code/Features/Admin/PicassoAdminPage.scss";
	const string ControlsPath = "/Code/Core/Controls/PicassoControls.scss";
	const string FramePath = "picasso/server-window.json";
	const float Width = 760f;
	const float Height = 680f;
	// Lists fed by the workshop (reports) are asked for again this often while shown
	const float PollSeconds = 3f;

	Scene _scene;
	List<string> _hostTabs = new List<string> { "rules", "players", "blocked" };
	PicassoWindow _window;
	PicassoSegmented _tabBar;
	Sandbox.UI.Panel _bar;
	Sandbox.UI.Panel _tabHolder;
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

		_window = AddChild( new PicassoWindow( "Server", FramePath, Width, Height, Width, Height, true ) );
		_window.AddClass( "server-shell" );
		System.Action close = () =>
		{
			var done = Done;
			if ( done is not null ) done();
		};
		_window.AddClose( close );
		var root = _window.Body;
		root.AddClass( "server-window" );
		root.AddClass( "flush" );

		// The tabs at the strip's left, the search as its last child (pushed right)
		_bar = _window.Strip;
		_bar.AddClass( "server-bar" );
		_tabHolder = _bar.AddChild<Sandbox.UI.Panel>( "server-tab-holder" );
		var field = _bar.AddChild<Sandbox.UI.Panel>( "picasso-search-field server-search" );
		PicassoIcons.Add( field, "search" );
		_search = field.AddChild( new PicassoTextField() );
		_search.AddClass( "picasso-search" );
		_search.Placeholder = "Search (Ctrl+F)";
		_body = root.AddChild<Sandbox.UI.Panel>( "server-body" );

		World = new PicassoWorldInput();
		System.Action<PicassoKey> key = Key;
		World.Key = key;

		_navigator = new PicassoAdminNavigator( scene );
		System.Action<string> opener = Open;
		_navigator.Opener = opener;
		System.Func<PicassoContextMenu> menu = NewMenu;
		_navigator.MenuMaker = menu;
		_navigator.Footer = _window.Footer;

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

	/// <summary>The tab shown ("rules", "players", "blocked"; "mine" for a player who isn't hosting).</summary>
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
	/// Shows tab <paramref name="tab"/> ("rules", "players", "blocked"); older names still land: "player" is Players,
	/// "models" and "home" Rules, "reports" (or "workshop"), "log" and "history" open Blocked on that filter. A player who
	/// isn't hosting always sees their one view.
	/// </summary>
	public void Open( string tab )
	{
		if ( tab == "player" ) tab = "players";
		if ( tab == "models" || tab == "home" ) tab = "rules";
		var view = tab == "reports" || tab == "workshop" ? PicassoAdminBlocked.ReportsView
			: tab == "log" ? PicassoAdminBlocked.LogView
			: tab == "history" ? PicassoAdminBlocked.BlockedView : "";
		if ( view != "" )
		{
			PicassoUiMemory.Set( PicassoAdminBlocked.MemoryKey, view );
			tab = "blocked";
		}
		if ( !_hostShown ) tab = "mine";
		else if ( !_hostTabs.Contains( tab ) ) tab = "rules";
		_tab = tab;
		if ( _hostShown )
		{
			PicassoUiMemory.Set( "server/tab", tab );
			_tabBar.Set( tab, false );
		}

		// The old tab's primary action goes with it
		_window.Footer.DeleteChildren( true );
		PicassoAdminScreen screen = null;
		if ( tab == "players" ) screen = new PicassoAdminPlayers( _navigator );
		else if ( tab == "blocked" ) screen = new PicassoAdminBlocked( _navigator );
		else if ( tab == "mine" ) screen = new PicassoAdminMine( _navigator );
		else screen = new PicassoAdminRulesScreen( _navigator );
		Show( screen );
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
		// The world prompt's request: only a window on screen takes it; one going away (the menu's page-leaving, while it
		// animates out), being deleted or hidden leaves it for the next
		if ( _hostShown && rules.PlayerAsked != "" && !IsDeleting && !HasClass( "page-leaving" ) && _window.IsVisible ) ShowAsked( rules.TakePlayerAsked() );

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

	// The world prompt asked for one player's page
	void ShowAsked( string steamId )
	{
		var connection = Rules.Find( steamId );
		_navigator.Pick( steamId, connection is not null ? connection.DisplayName ?? "" : KnownName( steamId ) );
		_search.Text = "";
		Open( "players" );
	}

	// A player who isn't here: the name the rules last kept for them, else their Steam id
	string KnownName( string steamId )
	{
		var rules = Rules.Rules;
		foreach ( var restriction in rules.Restrictions ) if ( restriction.Player == steamId && restriction.PlayerName != "" ) return restriction.PlayerName;
		var own = rules.SceneOverrideOf( steamId );
		if ( own is not null && own.PlayerName != "" ) return own.PlayerName;
		return steamId;
	}

	// The host gets the rules, players and blocked; everyone else what is held back from them and what they see
	void ShowRole()
	{
		_hostShown = Rules.IsHost;
		_window.SetClass( "host", _hostShown );
		_window.Title = "Server";
		BuildTabs();
		ShowChip();
		Open( _hostShown ? PicassoUiMemory.Get( "server/tab", "rules" ) : "mine" );
	}

	// The tab bar for the host; none for a player (one view)
	void BuildTabs()
	{
		_tabHolder.DeleteChildren( true );
		_tabBar = null;
		_bar.SetClass( "player", !_hostShown );
		if ( !_hostShown ) return;
		_tabBar = _tabHolder.AddChild( new PicassoSegmented() );
		_tabBar.AddClass( "tabs" );
		_tabBar.AddClass( "server-tabs" );
		_tabBar.Add( "rules", "Rules", "settings", "What every player but you can do and show here" );
		_tabBar.Add( "players", "Players", "person", "Everyone here: set their character, their limits, what they show" );
		_tabBar.Add( "blocked", "Blocked", "ban", "What is held back here, the allowed models, reports and the log" );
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
