/// <summary>
/// The workshop moderation window, for the staff the cloud server names (its whoami role): the body of a shared
/// <see cref="PicassoWindow"/> over the menu, dragged by its title bar and never sized (1100 × 700, the screen when
/// smaller; its place kept in <c>picasso/moderation-window.json</c>). The title bar holds "MODERATION", the server chip
/// when the workshop isn't the official one (<see cref="PicassoWorkshopSystem.ServerChip"/>) and the role chip; the
/// window's strip the tabs (Queue, Shares, Users, Moderators for the admin, Inbox, Audit, Stats); the body the open tab.
/// The Queue holds everything that waits for a person (publishes, reviews, names, replies, reports) and what was denied.
/// Escape closes what is open inside, then the window. Everything it shows comes from the server and every action is a
/// signed op the server may refuse; the role decides only which tabs are shown.
/// </summary>
public sealed class PicassoModerationWindow : Sandbox.UI.Panel
{
	const string StyleSheetPath = "/Code/Features/Moderation/PicassoModeration.scss";
	const string FramePath = "picasso/moderation-window.json";
	const float Width = 1100f;
	const float Height = 700f;

	PicassoWindow _shell;
	PicassoSegmented _tabs;
	Sandbox.UI.Panel _tabBar;
	Sandbox.UI.Panel _body;
	Sandbox.UI.Label _roleChip;
	string _shownRole = "-";
	string _tab = "";
	PicassoWorkshopSystem _workshop;
	string _chipShown;

	PicassoModerationQueueTab _queue;
	PicassoModerationSharesTab _shares;
	PicassoModerationUsersTab _users;
	PicassoModerationStaffTab _staff;
	PicassoModerationInboxTab _inbox;
	PicassoModerationAuditTab _audit;
	PicassoModerationStatsTab _stats;

	/// <summary>The line to the server.</summary>
	public PicassoModerationClient Client { get; private set; }

	/// <summary>Told when the window closes itself (Escape).</summary>
	public System.Action Closed { get; set; }

	/// <summary>Opens a share in the Workshop (the menu's), or null.</summary>
	public System.Action<string> OpenShare { get; set; }

	/// <summary>The floating window it fills (its place, drags).</summary>
	public PicassoWindow Shell => _shell;

	/// <summary>Whether the mouse is over the window.</summary>
	public bool Hovered => _shell is not null && _shell.IsValid() && _shell.HasHovered;

	/// <summary>Opens the window in <paramref name="host"/> (a full-screen parent: the menu's WindowHost).</summary>
	public static PicassoModerationWindow Open( Sandbox.UI.Panel host, PicassoWorkshopSystem workshop )
	{
		var shell = host.AddChild( new PicassoWindow( "Moderation", FramePath, Width, Height, Width, Height, false ) );
		shell.AddClass( "moderation-shell" );
		return shell.Body.AddChild( new PicassoModerationWindow( workshop, shell ) );
	}

	/// <summary>How many things wait for staff, from the Queue's last answer (-1 before one came).</summary>
	public int Waiting => _queue is null ? -1 : _queue.Waiting;

	/// <summary>The tab shown ("queue", "shares", "users", "staff", "inbox", "audit", "stats").</summary>
	public string Tab => _tab;

	public PicassoModerationWindow( PicassoWorkshopSystem workshop, PicassoWindow shell )
	{
		Client = new PicassoModerationClient( workshop );
		_workshop = workshop;
		_shell = shell;
		AddClass( "moderation-window" );
		StyleSheet.Load( StyleSheetPath );
		_roleChip = PicassoModerationUi.Chip( shell.Tools, "", "" );
		_roleChip.AddClass( "role-chip" );
		System.Action close = Close;
		shell.AddClose( close );

		shell.Body.AddClass( "flush" );
		_tabBar = shell.Strip.AddChild<Sandbox.UI.Panel>( "mod-tab-bar" );
		_body = AddChild<Sandbox.UI.Panel>( "mod-body" );
		ShowRole();
		ShowTab( "queue" );
	}

	/// <summary>Shows a tab, made the first time it is shown and kept (its list, page and filters stay).</summary>
	public void ShowTab( string tab )
	{
		if ( tab == "reports" ) tab = "queue";
		if ( tab == "staff" && !Client.IsAdmin ) tab = "queue";
		_tab = tab;
		_tabs.Set( tab, false );
		if ( tab == "queue" && _queue is null ) _queue = _body.AddChild( new PicassoModerationQueueTab( this ) );
		if ( tab == "shares" && _shares is null ) _shares = _body.AddChild( new PicassoModerationSharesTab( this ) );
		if ( tab == "users" && _users is null ) _users = _body.AddChild( new PicassoModerationUsersTab( this ) );
		if ( tab == "staff" && _staff is null ) _staff = _body.AddChild( new PicassoModerationStaffTab( this ) );
		if ( tab == "inbox" && _inbox is null ) _inbox = _body.AddChild( new PicassoModerationInboxTab( this ) );
		if ( tab == "audit" && _audit is null ) _audit = _body.AddChild( new PicassoModerationAuditTab( this ) );
		if ( tab == "stats" && _stats is null ) _stats = _body.AddChild( new PicassoModerationStatsTab( this ) );
		_queue?.SetClass( "hidden", tab != "queue" );
		if ( tab != "queue" ) _queue?.EndTryOn();
		_shares?.SetClass( "hidden", tab != "shares" );
		_users?.SetClass( "hidden", tab != "users" );
		_staff?.SetClass( "hidden", tab != "staff" );
		_inbox?.SetClass( "hidden", tab != "inbox" );
		_audit?.SetClass( "hidden", tab != "audit" );
		_stats?.SetClass( "hidden", tab != "stats" );
		if ( tab == "stats" ) _stats.Refresh();
	}

	/// <summary>The Users tab on this player.</summary>
	public void ShowUser( string steamId )
	{
		ShowTab( "users" );
		_users.Look( steamId );
	}

	/// <summary>The Shares tab on this author's shares.</summary>
	public void ShowSharesBy( string author )
	{
		ShowTab( "shares" );
		_shares.ByAuthor( author );
	}

	/// <summary>The Shares tab on a status ("autodenied", "held", …).</summary>
	public void ShowSharesWith( string status )
	{
		ShowTab( "shares" );
		_shares.WithStatus( status );
	}

	/// <summary>The Inbox tab writing to this player (a new thread).</summary>
	public void MessageUser( string steamId, string name )
	{
		ShowTab( "inbox" );
		_inbox.Write( steamId, name );
	}

	/// <summary>A key over the menu: the open tab's (J/K/A/D in Queue).</summary>
	public void Key( PicassoKey key )
	{
		if ( key.Ctrl || key.Alt ) return;
		if ( _tab == "queue" && _queue is not null && _queue.Key( key.Button ) ) key.Used = true;
	}

	/// <summary>Escape: closes what is open inside the window (a thread, a user), else the window. Always true.</summary>
	public bool Back()
	{
		if ( _tab == "inbox" && _inbox is not null && _inbox.Back() ) return true;
		if ( _tab == "users" && _users is not null && _users.Back() ) return true;
		Close();
		return true;
	}

	public void Close()
	{
		var closed = Closed;
		_queue?.EndTryOn();
		if ( _shell is not null && _shell.IsValid() ) _shell.Delete( true );
		if ( closed is not null ) closed.Invoke();
	}

	public override void Tick()
	{
		base.Tick();
		ShowRole();
		ShowServer();
		ShowOnline();
	}

	bool _onlineShown = true;
	Sandbox.UI.Panel _offline;

	// The workshop server offline: a calm state in place of the tabs, with Try again (the back-off decides); back
	// online, the tabs are made afresh so everything is asked again
	void ShowOnline()
	{
		var online = _workshop.Online;
		if ( online == _onlineShown ) return;
		_onlineShown = online;
		_tabBar.SetClass( "hidden", !online );
		_body.SetClass( "hidden", !online );
		if ( !online )
		{
			_offline = AddChild<Sandbox.UI.Panel>( "picasso-empty" );
			_offline.AddClass( "mod-offline" );
			_offline.AddChild( new Sandbox.UI.Label( "The workshop is offline" ) ).AddClass( "empty-title" );
			_offline.AddChild( new Sandbox.UI.Label( _workshop.OfflineReason + ". The queue, shares, users and threads come back here by themselves when it answers." ) ).AddClass( "empty-text" );
			System.Action again = _workshop.TryAgain;
			_offline.AddChild( new PicassoButton( "Try again", "secondary", again ) ).Tooltip = "Checks now, unless it checked a moment ago";
			return;
		}
		_offline?.Delete( true );
		_offline = null;
		_body.DeleteChildren( true );
		_queue = null;
		_shares = null;
		_users = null;
		_staff = null;
		_inbox = null;
		_audit = null;
		_stats = null;
		ShowTab( _tab );
	}

	// Which workshop is moderated, when it isn't the official one (a local or another server, or the host-kept one);
	// "Offline" while its server doesn't answer
	void ShowServer()
	{
		var chip = _workshop.Online ? _workshop.ServerChip() : "Offline";
		if ( chip == _chipShown ) return;
		_chipShown = chip;
		var cloud = _workshop.Cloud;
		if ( !_workshop.Online ) _shell.SetChip( chip, true, _workshop.OfflineReason + ": it comes back by itself" );
		else _shell.SetChip( chip, cloud is not null, cloud is null
			? "This server keeps its own workshop: moderation here is for this server only"
			: "Not the official workshop: you moderate " + cloud.Url );
	}

	// The chip follows the server's role (whoami can be asked again while the window is open)
	void ShowRole()
	{
		var role = Client.Role;
		if ( role == _shownRole ) return;
		_shownRole = role;
		_roleChip.Text = PicassoModerationWords.RoleLabel( role );
		_roleChip.SetClass( "role-admin", role == PicassoModerationWords.Admin );
		_roleChip.SetClass( "role-mod", role == PicassoModerationWords.Moderator );
		_roleChip.SetClass( "hidden", role == "" );
		// The tabs again: Moderators only for the admin
		_tabBar.DeleteChildren( true );
		_tabs = _tabBar.AddChild( new PicassoSegmented() );
		_tabs.AddClass( "tabs" );
		_tabs.AddClass( "mod-tabs" );
		_tabs.Add( "queue", "Queue", "report", "Everything that waits for a person: publishes, reviews, names, replies, reports. J/K move, A approve, D deny" );
		_tabs.Add( "shares", "Shares", "search", "Find shares by name, author, kind or status" );
		_tabs.Add( "users", "Users", "person", "Look up a player by Steam id or name" );
		if ( role == PicassoModerationWords.Admin ) _tabs.Add( "staff", "Moderators", "moderation", "Grant and revoke moderators; device links" );
		_tabs.Add( "inbox", "Inbox", "inbox", "Threads with players" );
		_tabs.Add( "audit", "Audit", "lock", "Every moderation action" );
		_tabs.Add( "stats", "Stats", "sort", "The workshop's numbers and automated review use today" );
		System.Action<string> picked = ShowTab;
		_tabs.Changed = picked;
		if ( _tab != "" ) ShowTab( _tab );
		else _tabs.Set( "queue", false );
	}
}
