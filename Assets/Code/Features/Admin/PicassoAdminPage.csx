/// <summary>
/// The Server page, in the menu's page slot on the right.
/// - The host gets the admin: Home (players here, reports waiting, quick switches, what you see), Players (each opens
///   their own controls; right-click for the common actions), Rules (grouped, advanced ones behind "More"), Workshop
///   (reported and held shares), Blocked (shares, authors, cosmetics, weapons) and Log.
/// - Everyone else gets what they see (only on their screen) and what the host holds back from them, and why.
/// A search box at the top filters the screen (Ctrl+F); ←/→ turn a list's pages; Escape closes the innermost layer.
/// Page contract (see the menu's CLAUDE.md): <see cref="MouseOwner"/>, <see cref="World"/>, <see cref="Back"/>.
/// </summary>
public sealed class PicassoAdminPage : Sandbox.UI.Panel
{
	const string StyleSheetPath = "/Code/Features/Admin/PicassoAdminPage.scss";
	const string ControlsPath = "/Code/Core/Controls/PicassoControls.scss";
	// Lists fed by the workshop (reports) are asked for again this often while shown
	const float PollSeconds = 3f;

	Scene _scene;
	List<string> _tabs = new List<string> { "home", "players", "models", "rules", "workshop", "blocked", "log" };
	List<string> _tabTitles = new List<string> { "Home", "Players", "Models", "Rules", "Workshop", "Blocked", "Log" };
	List<Sandbox.UI.Label> _tabLabels = new List<Sandbox.UI.Label>();
	Sandbox.UI.Panel _nav;
	Sandbox.UI.Label _title;
	Sandbox.UI.Label _sub;
	Sandbox.UI.TextEntry _search;
	Sandbox.UI.Panel _body;
	Sandbox.UI.Label _foot;
	PicassoAdminScreen _screen;
	PicassoContextMenu _menu;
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
		AddClass( "picasso-admin" );

		var head = AddChild<Sandbox.UI.Panel>( "admin-head" );
		head.AddChild<Sandbox.UI.Panel>( "admin-badge" );
		var words = head.AddChild<Sandbox.UI.Panel>( "admin-words" );
		_title = words.AddChild( new Sandbox.UI.Label( "" ) );
		_title.AddClass( "admin-title" );
		_sub = words.AddChild( new Sandbox.UI.Label( "" ) );
		_sub.AddClass( "admin-sub" );
		AddChild<Sandbox.UI.Panel>( "admin-hairline" );

		_nav = AddChild<Sandbox.UI.Panel>( "admin-nav" );
		for ( int i = 0; i < _tabs.Count; i++ )
		{
			var tab = _tabs[i];
			var label = _nav.AddChild( new Sandbox.UI.Label( _tabTitles[i] ) );
			label.AddClass( "admin-tab" );
			System.Action open = () => Open( tab );
			label.AddEventListener( "onclick", open );
			_tabLabels.Add( label );
		}

		_search = AddChild( new Sandbox.UI.TextEntry() );
		_search.AddClass( "picasso-search" );
		_search.AddClass( "admin-search" );
		_search.Placeholder = "Search (Ctrl+F)";
		System.Action<Sandbox.UI.PanelEvent> escape = e =>
		{
			if ( _search.Text == "" ) return;
			_search.Text = "";
			e.StopPropagation();
		};
		_search.AddEventListener( "onescape", escape );

		_body = AddChild<Sandbox.UI.Panel>( "admin-body" );
		_foot = AddChild( new Sandbox.UI.Label( "" ) );
		_foot.AddClass( "admin-foot" );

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

	/// <summary>The page takes the mouse over all of it.</summary>
	public Sandbox.UI.Panel MouseOwner => this;

	/// <summary>Keys while the menu has the keyboard: Ctrl+F searches, ←/→ turn the pages of the screen's list.</summary>
	public PicassoWorldInput World { get; private set; }

	/// <summary>The game scene the page works on.</summary>
	public Scene GameScene => _scene;

	PicassoAdminNavigator _navigator;

	/// <summary>The server rules (and what you see).</summary>
	public PicassoServerRulesSystem Rules => _scene.GetSystem<PicassoServerRulesSystem>();

	/// <summary>The search box's text, lower case and trimmed.</summary>
	public string Query => _query;

	/// <summary>Go back: closes a right-click menu, the screen's innermost layer, the search, in that order; false when there was nothing.</summary>
	public bool Back()
	{
		if ( CloseMenu() ) return true;
		if ( _screen is not null && _screen.Back() ) return true;
		if ( _search.Text != "" )
		{
			_search.Text = "";
			return true;
		}
		return false;
	}

	/// <summary>
	/// Shows screen <paramref name="tab"/> (see the tabs; "player" for the navigator's player); only Home for a player
	/// who isn't hosting.
	/// </summary>
	public void Open( string tab )
	{
		if ( !Rules.IsHost ) tab = "home";
		_tab = tab;
		if ( Rules.IsHost && _tabs.Contains( tab ) ) PicassoUiMemory.Set( "server/tab", tab );
		var picked = tab == "player" ? "players" : tab;
		for ( int i = 0; i < _tabs.Count; i++ ) _tabLabels[i].SetClass( "on", _tabs[i] == picked );

		PicassoAdminScreen screen = null;
		if ( tab == "players" ) screen = new PicassoAdminPlayers( _navigator );
		else if ( tab == "player" ) screen = new PicassoAdminPlayerDetail( _navigator, _navigator.Player, _navigator.PlayerName );
		else if ( tab == "models" ) screen = new PicassoAdminModelsScreen( _navigator );
		else if ( tab == "rules" ) screen = new PicassoAdminRulesScreen( _navigator );
		else if ( tab == "workshop" ) screen = new PicassoAdminModeration( _navigator );
		else if ( tab == "blocked" ) screen = new PicassoAdminBlocked( _navigator );
		else if ( tab == "log" ) screen = new PicassoAdminLogScreen( _navigator );
		else screen = new PicassoAdminHome( _navigator );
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
		ShowHeadline();
		if ( _screen is not null )
		{
			_screen.Refresh();
			_screen.Search( _query );
		}
	}

	// The host gets the admin; everyone else what they see
	void ShowRole()
	{
		_hostShown = Rules.IsHost;
		SetClass( "host", _hostShown );
		_nav.SetClass( "hidden", !_hostShown );
		_title.Text = _hostShown ? "Server" : "What you see";
		_foot.Text = _hostShown
			? "Applied whenever you host. Nothing here changes a player's own saves."
			: "Only on your screen, on every server.";
		ShowHeadline();
		// The tab you left (the host's; Home for everyone else)
		var kept = PicassoUiMemory.Get( "server/tab", "home" );
		Open( _tabs.Contains( kept ) ? kept : "home" );
	}

	void ShowHeadline()
	{
		var others = Connection.All.Count - 1;
		_sub.Text = _hostShown
			? "You host, " + (others <= 0 ? "nobody else here" : others == 1 ? "1 other player" : others + " other players")
			: "The host decides what players can do here";
	}
}
