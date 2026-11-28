/// <summary>
/// The menu's inbox icon with its unread badge (the cloud client's count: asked on menu open and every 2 minutes at
/// most); a click opens the inbox (<see cref="Opened"/>). The inbox shows only in the menu, never on the game's screen.
/// The badge is rebuilt only when the count changes. While the Picasso workshop is offline
/// (<see cref="PicassoWorkshopSystem.Online"/>) the icon is greyed, says why in its tooltip, opens nothing and shows no
/// badge; it comes back by itself.
/// </summary>
public sealed class PicassoInboxButton : Sandbox.UI.Panel
{
	PicassoWorkshopSystem _workshop;
	PicassoIconButton _icon;
	Sandbox.UI.Label _badge;
	int _shown = -1;
	bool _onlineShown = true;

	/// <summary>Told when the icon is clicked.</summary>
	public System.Action Opened { get; set; }

	public PicassoInboxButton( PicassoWorkshopSystem workshop )
	{
		_workshop = workshop;
		AddClass( "picasso-inbox-button" );
		System.Action open = () => { var o = Opened; if ( o is not null ) o.Invoke(); };
		_icon = AddChild( new PicassoIconButton( "inbox", "Inbox", "", open ) );
		_badge = AddChild( new Sandbox.UI.Label( "" ) );
		_badge.AddClass( "inbox-badge" );
		_badge.AddClass( "hidden" );
	}

	/// <summary>The count shown now.</summary>
	public int Shown => _shown;

	public override void Tick()
	{
		base.Tick();
		var online = _workshop is null || _workshop.Online;
		var unread = _workshop is null || !online ? 0 : _workshop.InboxUnread;
		if ( online != _onlineShown )
		{
			_onlineShown = online;
			_icon.SetEnabled( online, online ? "" : _workshop.OfflineReason + ": your inbox comes back by itself" );
			SetClass( "offline", !online );
		}
		if ( unread == _shown ) return;
		_shown = unread;
		_badge.Text = PicassoInboxWords.Badge( unread );
		_badge.SetClass( "hidden", unread <= 0 );
		SetClass( "has-unread", unread > 0 );
	}
}
