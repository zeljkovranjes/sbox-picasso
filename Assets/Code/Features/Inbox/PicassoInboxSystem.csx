/// <summary>
/// The inbox's link to the menu: the inbox shows only inside the Picasso menu (its icon in the menu's corner), never
/// on the game's screen. Opening the menu asks the unread count again, at most once every 30 s; otherwise the cloud
/// client's 2-minute timer keeps it. Nothing runs per frame.
/// </summary>
public sealed class PicassoInboxSystem : GameObjectSystem
{
	double _refreshedAt = -1.0;

	public PicassoInboxSystem( Scene scene ) : base( scene )
	{
	}

	/// <summary>The menu opened or closed; opening asks the unread count again (throttled).</summary>
	public void MenuChanged( bool open )
	{
		if ( !open ) return;
		var now = RealTime.Now;
		if ( !PicassoInboxWords.OpenRefreshDue( now, _refreshedAt ) ) return;
		var workshop = Scene.GetSystem<PicassoWorkshopSystem>();
		if ( workshop is null || !workshop.IsCloud ) return;
		_refreshedAt = now;
		workshop.InboxRefresh();
	}
}
