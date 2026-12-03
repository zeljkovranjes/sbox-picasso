/// <summary>
/// What the Picasso menu holds for the cloud workshop's staff and inbox, so the menu's own changes stay a few lines:
/// the Moderation button in the rail's tools (shown only while the server's whoami says admin or moderator; it grants
/// nothing, the server checks every op) with the count of what waits for staff, the moderation window in the menu's
/// window host, and the inbox icon with its badge beside it in the rail's tools, its popover below it. The menu tells it
/// when it opens and closes, asks it each frame which panel owns the mouse and which input owns the keys, and offers it
/// Escape. While the Picasso workshop is offline the Moderation button and the inbox icon stay where they are, greyed
/// with the reason; an open inbox popover closes (the moderation window shows its own offline state).
/// </summary>
public sealed class PicassoModerationMenu
{
	Scene _scene;
	Sandbox.UI.Panel _windowHost;
	PicassoIconButton _button;
	PicassoInboxButton _inbox;
	PicassoModerationWindow _window;
	PicassoWorldInput _input = new PicassoWorldInput();
	System.Action<string> _openShare;
	string _role = "-";
	bool _cloud = true;
	bool _online = true;
	PicassoLayer _inboxLayer;
	// What waits for staff, asked once a minute while the menu is open (the server's light count)
	const float CountSeconds = 60f;
	Sandbox.UI.Label _badge;
	float _countedAt = -1000f;
	bool _counting;
	bool _menuOpen;
	bool _staff;
	int _shownCount = -1;

	public PicassoModerationMenu( Scene scene, Sandbox.UI.Panel tools, Sandbox.UI.Panel viewport, Sandbox.UI.Panel windowHost, System.Action<string> openShare )
	{
		_scene = scene;
		_windowHost = windowHost;
		_openShare = openShare;
		viewport.StyleSheet.Load( "/Code/Features/Moderation/PicassoModeration.scss" );
		viewport.StyleSheet.Load( "/Code/Features/Inbox/PicassoInbox.scss" );
		System.Action toggle = Toggle;
		_button = tools.AddChild( new PicassoIconButton( "moderation", "Moderation", "", toggle ) );
		_button.AddClass( "moderation-button" );
		_button.AddClass( "hidden" );
		_badge = _button.AddChild( new Sandbox.UI.Label( "" ) );
		_badge.AddClass( "mod-badge" );
		_badge.AddClass( "hidden" );
		tools.StyleSheet.Load( "/Code/Features/Moderation/PicassoModeration.scss" );
		var workshop = Workshop();
		_inbox = tools.AddChild( new PicassoInboxButton( workshop ) );
		_inbox.AddClass( "menu-inbox" );
		System.Action openInbox = () => { OpenInbox(); };
		_inbox.Opened = openInbox;
		System.Action<PicassoKey> key = k => { if ( IsOpen ) _window.Key( k ); };
		_input.Key = key;
	}

	public bool IsOpen => _window is not null && _window.IsValid();

	/// <summary>The window open now (probes), or null.</summary>
	public PicassoModerationWindow Window => IsOpen ? _window : null;

	/// <summary>The panel that owns the mouse: the window while the mouse is over it, else null.</summary>
	public Sandbox.UI.Panel MouseOwner => IsOpen && _window.Hovered ? _window.Shell : null;

	/// <summary>The keys' owner: the window while the mouse is over it (J/K/D/X), else null.</summary>
	public PicassoWorldInput World => IsOpen && _window.Hovered ? _input : null;

	/// <summary>The menu opened or closed: the inbox count and what waits for staff are asked again on opening; closing closes the window.</summary>
	public void MenuChanged( bool open )
	{
		var inbox = _scene.GetSystem<PicassoInboxSystem>();
		if ( inbox is not null ) inbox.MenuChanged( open );
		_menuOpen = open;
		if ( open ) _countedAt = -1000f;
		if ( !open && IsOpen ) _window.Close();
	}

	/// <summary>Each frame: the button and the inbox follow the server's role, the cloud and whether it answers (compared, nothing made).</summary>
	public void Update()
	{
		var workshop = Workshop();
		var cloud = workshop is not null && workshop.IsCloud;
		var role = workshop is null ? "" : workshop.CloudRole ?? "";
		var online = workshop is null || workshop.Online;
		if ( _menuOpen && _staff && online && !_counting && RealTime.Now - _countedAt >= CountSeconds ) Count( workshop );
		// The open window's queue knows the count as soon as it is asked (compared, nothing made)
		if ( IsOpen && _window.Waiting >= 0 && _window.Waiting != _shownCount ) ShowCount( _window.Waiting );
		if ( role == _role && cloud == _cloud && online == _online ) return;
		_role = role;
		_cloud = cloud;
		_online = online;
		var staff = cloud && PicassoModerationWords.IsStaff( role );
		_staff = staff;
		_countedAt = -1000f;
		if ( !staff ) ShowCount( 0 );
		_button.SetClass( "hidden", !staff );
		_inbox.SetClass( "hidden", !cloud );
		_button.SetEnabled( online, online ? "" : workshop.OfflineReason + ": moderation comes back by itself" );
		if ( !online && _inboxLayer is not null && _inboxLayer.IsValid() ) _inboxLayer.Close();
		// No longer staff (revoked, another identity): the window goes
		if ( !staff && IsOpen ) _window.Close();
	}

	/// <summary>Opens or closes the moderation window.</summary>
	public void Toggle()
	{
		if ( IsOpen )
		{
			_window.Close();
			return;
		}
		Open();
	}

	/// <summary>Opens the moderation window (only on a cloud workshop; the server decides what it may do).</summary>
	public PicassoModerationWindow Open()
	{
		if ( IsOpen ) return _window;
		var workshop = Workshop();
		if ( workshop is null || !workshop.IsCloud || !workshop.Online || _windowHost is null ) return null;
		_window = PicassoModerationWindow.Open( _windowHost, workshop );
		_window.OpenShare = _openShare;
		_button.Active = true;
		System.Action closed = () =>
		{
			_button.Active = false;
			Recount();
		};
		_window.Closed = closed;
		return _window;
	}

	// Asks how much waits for staff; the Moderation button shows the number (none: no badge)
	void Count( PicassoWorkshopSystem workshop )
	{
		_counting = true;
		_countedAt = RealTime.Now;
		System.Action<PicassoModerationReply> heard = reply =>
		{
			_counting = false;
			if ( reply.Ok ) ShowCount( reply.Waiting );
		};
		new PicassoModerationClient( workshop ).Ask( "count", "", heard );
	}

	void ShowCount( int waiting )
	{
		_shownCount = waiting;
		if ( _badge is null || !_badge.IsValid() ) return;
		_badge.Text = waiting > 99 ? "99+" : waiting.ToString();
		_badge.SetClass( "hidden", waiting <= 0 );
		_button.Rename( waiting <= 0 ? "Moderation" : "Moderation: " + waiting + " waiting for staff" );
	}

	/// <summary>Asks the count again now (after a decision in the window).</summary>
	public void Recount() => _countedAt = -1000f;

	/// <summary>
	/// Opens the inbox popover beside its icon in the rail's tools, in a clear layer: a press outside or Escape closes it.
	/// </summary>
	public PicassoInboxPanel OpenInbox()
	{
		var workshop = Workshop();
		if ( workshop is null || !workshop.IsCloud || !workshop.Online ) return null;
		var popover = PicassoPopover.Below( _inbox );
		popover.AddClass( "inbox-pop" );
		popover.StyleSheet.Load( "/Code/Features/Inbox/PicassoInbox.scss" );
		_inboxLayer = popover.Layer;
		System.Action<string> open = id =>
		{
			popover.Close();
			if ( _openShare is not null ) _openShare.Invoke( id );
		};
		return popover.AddChild( new PicassoInboxPanel( new PicassoInboxClient( workshop ), open ) );
	}

	/// <summary>Escape: the window's (a thread, then the window); true when used.</summary>
	public bool Back() => IsOpen && _window.Back();

	PicassoWorkshopSystem Workshop() => _scene.GetSystem<PicassoWorkshopSystem>();
}
