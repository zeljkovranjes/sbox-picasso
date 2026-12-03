/// <summary>
/// The admin's link to the Picasso menu: installs <see cref="PicassoServerRulesSystem.ServerOpener"/>, which opens the
/// menu on the Server window (the world prompt over a player asks for that player's page through
/// <see cref="PicassoServerRulesSystem.OpenPlayerControls"/>; the window shows the player it was asked for). Kept apart
/// from the rules system on purpose: a script that names a broken type fails to load, so the rules every feature asks
/// never name the menu's types. The section is picked two frames after the menu opens, once the menu has started.
/// </summary>
public sealed class PicassoAdminMenuLink : GameObjectSystem
{
	const float InstallSeconds = 1f;
	// Frames to wait after opening the menu before picking its section (it starts on the next frame)
	const int SettleFrames = 2;

	float _installedAt = -100f;
	int _waiting = -1;

	public PicassoAdminMenuLink( Scene scene ) : base( scene )
	{
		// Only in a game's scene: a reload in the editor can't carry a script listener across
		if ( scene.IsEditor ) return;
		Listen( GameObjectSystem.Stage.StartUpdate, 5, Update, "PicassoAdminMenuLink" );
	}

	void Update()
	{
		if ( !Game.IsPlaying || Scene != Game.ActiveScene ) return;
		if ( _waiting >= 0 ) Settle();

		var now = RealTime.Now;
		if ( now - _installedAt < InstallSeconds ) return;
		_installedAt = now;
		var rules = Scene.GetSystem<PicassoServerRulesSystem>();
		if ( rules is null || rules.ServerOpener is not null ) return;
		System.Action open = Open;
		rules.ServerOpener = open;
	}

	void Open()
	{
		var menus = Scene.GetSystem<PicassoMenuSystem>();
		if ( menus is null || menus.OpenMenu() is null ) return;
		_waiting = SettleFrames;
	}

	void Settle()
	{
		if ( _waiting-- > 0 ) return;
		var menus = Scene.GetSystem<PicassoMenuSystem>();
		var menu = menus is null ? null : menus.OpenMenu();
		if ( menu is not null ) menu.PickSection( "server" );
	}
}
