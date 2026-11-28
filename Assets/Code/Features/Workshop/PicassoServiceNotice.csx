/// <summary>
/// The slim notice pinned to the bottom of the Picasso menu while a service the cloud workshop depends on is in trouble:
/// Steam, the automated review (TypeSafe Jev), Cloudflare (the Workers and D1 that host the workshop), or the
/// workshop's server itself when it can't be reached. One line per service (at most two, then "and 1 more"), muted amber
/// when degraded, red when down, a hairline on top; the eye button hides it until what it says changes; it goes by
/// itself on recovery. What it says and when it asks is <see cref="PicassoServiceBoard"/>'s.
/// - Asks the workshop's <c>status</c> op (unsigned, through its own <see cref="PicassoCloudLink"/>) when the menu
///   opens and every two minutes while it stays open; never while it is closed, and never for a workshop kept by the
///   game server (no cloud URL). What each ask got counts towards the workshop's shared offline state
///   (<see cref="PicassoWorkshopSystem.Online"/>); while that is offline it shows the unreachable line at once and asks
///   nothing itself (the workshop's own backed-off checks do), and asks again the moment it is back.
/// - While shown it puts <c>service-notice-1</c> or <c>service-notice-2</c> on the menu's root: the docks along the
///   bottom (the worn bar, toasts, pages) move up by its height.
/// The menu calls <see cref="Follow"/> every frame it is open and <see cref="MenuClosed"/> when it closes.
/// </summary>
public sealed class PicassoServiceNotice : Sandbox.UI.Panel
{
	const string StyleSheetPath = "/Code/Features/Workshop/PicassoServiceNotice.scss";

	PicassoServiceBoard _board = new PicassoServiceBoard();
	PicassoCloudLink _link;
	Scene _scene;
	Sandbox.UI.Panel _lines;
	int _shownVersion = -1;
	// Clearing the link answers what was on its way with "": those aren't misses
	bool _clearing;

	public PicassoServiceNotice( Scene scene )
	{
		_scene = scene;
		AddClass( "picasso-service-notice" );
		_lines = AddChild<Sandbox.UI.Panel>( "notice-lines" );
		System.Action dismiss = Dismiss;
		AddChild( new PicassoIconButton( "preview-off", "Hide until something changes", "", dismiss ) ).AddClass( "notice-hide" );
	}

	/// <summary>What it shows and when it asks (probes read it).</summary>
	public PicassoServiceBoard Board => _board;

	/// <summary>Its line to the workshop (probes set its fault injection, as on <see cref="PicassoWorkshopCloud.Link"/>); null until the menu first follows a cloud workshop.</summary>
	public PicassoCloudLink Link => _link;

	/// <summary>For probes: a workshop URL to ask instead of the one in use ("" follows the workshop).</summary>
	public string UrlOverride { get; set; } = "";

	/// <summary>The workshop asked: the override, else the cloud workshop's URL; "" when the game server keeps the workshop.</summary>
	public string Url
	{
		get
		{
			if ( !string.IsNullOrEmpty( UrlOverride ) ) return UrlOverride;
			var workshop = Workshop();
			return workshop is not null && workshop.Cloud is not null ? workshop.Cloud.Url : "";
		}
	}

	PicassoWorkshopSystem Workshop() => _scene is not null && _scene.IsValid() ? _scene.GetSystem<PicassoWorkshopSystem>() : null;

	/// <summary>Every frame the menu is open: asks when due, reads answers, shows what the board says.</summary>
	public void Follow()
	{
		var now = RealTime.Now;
		var url = Url;
		if ( url == "" )
		{
			Present( false );
			return;
		}
		if ( _link is null || _link.Url != url )
		{
			Drop();
			_link = new PicassoCloudLink( url );
			System.Action<bool> outcome = Outcome;
			_link.Outcome = outcome;
			_board.Closed();
		}
		if ( !_board.Open ) _board.Opened( now );
		// The workshop's shared state: offline shows at once, and this asks nothing until it is back
		var workshop = Workshop();
		_board.Offline( UrlOverride == "" && workshop is not null && !workshop.Online, now );
		_link.Tick( now );
		if ( _board.Due( now ) )
		{
			_board.Asked();
			System.Action<string> heard = Heard;
			_link.Send( "status", "", null, heard );
		}
		if ( _board.Version != _shownVersion ) Rebuild();
		Present( _board.Shown );
	}

	/// <summary>The menu closed: nothing more is asked until it opens again.</summary>
	public void MenuClosed()
	{
		_board.Closed();
		Drop();
		Present( false );
	}

	void Drop()
	{
		if ( _link is null ) return;
		_clearing = true;
		_link.Clear();
		_clearing = false;
	}

	// What an ask got counts for the workshop in use (not for a probe's override)
	void Outcome( bool answered )
	{
		if ( _clearing || UrlOverride != "" ) return;
		Workshop()?.CloudOutcome( answered );
	}

	void Heard( string text )
	{
		if ( _clearing ) return;
		PicassoServiceStatusReply reply = null;
		if ( !string.IsNullOrEmpty( text ) )
		{
			try
			{
				reply = Json.Deserialize<PicassoServiceStatusReply>( text );
			}
			catch ( Exception e )
			{
				Log.Warning( $"Picasso service status: an answer couldn't be read: {e.Message}" );
			}
		}
		_board.Heard( reply, RealTime.Now );
	}

	void Dismiss() => _board.Dismiss();

	void Rebuild()
	{
		_shownVersion = _board.Version;
		_lines.DeleteChildren( true );
		var lines = _board.Lines;
		for ( int i = 0; i < lines.Count; i++ )
		{
			var service = lines[i];
			var line = _lines.AddChild<Sandbox.UI.Panel>( "notice-line" );
			line.AddClass( service.State == "down" ? "down" : "degraded" );
			PicassoIcons.Add( line, "warning" ).AddClass( "notice-icon" );
			line.AddChild( new Sandbox.UI.Label( service.State == "down" ? "Down" : "Degraded" ) ).AddClass( "notice-state" );
			line.AddChild( new Sandbox.UI.Label( service.Message ) ).AddClass( "notice-words" );
			if ( i == lines.Count - 1 && _board.MoreText != "" ) line.AddChild( new Sandbox.UI.Label( _board.MoreText ) ).AddClass( "notice-more" );
		}
		SetClass( "down", _board.Worst == "down" );
	}

	// Shown or not, and the menu's root told how many lines high it is (the bottom docks move up by it)
	void Present( bool shown )
	{
		SetClass( "shown", shown );
		var root = PicassoLayer.Host( this );
		if ( root is null ) return;
		// The stylesheet goes on the root (it moves the root's other docks); a reload makes a new root
		if ( !root.HasClass( "service-notice-styled" ) )
		{
			root.StyleSheet.Load( StyleSheetPath );
			root.AddClass( "service-notice-styled" );
		}
		var count = shown ? _board.Lines.Count : 0;
		root.SetClass( "service-notice-1", count == 1 );
		root.SetClass( "service-notice-2", count >= 2 );
	}
}
