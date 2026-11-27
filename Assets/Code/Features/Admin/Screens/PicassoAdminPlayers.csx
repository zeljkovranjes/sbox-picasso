/// <summary>
/// Players: everyone connected but you, 20 a page, searchable by name. Each row shows what is held back from them and
/// carries the common actions as icons (mute effects, hide skins, hide paint, reset the look others see, block
/// publishing), each pressed again to undo; right-click gives the same actions as a menu; clicking a name opens all
/// their controls. New restrictions last as long as the "For" choice above the list.
/// </summary>
public sealed class PicassoAdminPlayers : PicassoAdminScreen
{
	PicassoAdminSegments _duration;
	Sandbox.UI.Panel _list;
	PicassoAdminPager _pager;
	Sandbox.UI.Label _empty;
	int _page;
	string _query = "";
	PicassoAdminRows Kit;

	PicassoAdminNavigator Owner => Kit.Owner;
	PicassoServerRulesSystem Server => Kit.Server;

	public PicassoAdminPlayers( PicassoAdminNavigator owner )
	{
		Kit = new PicassoAdminRows( owner );
		AddClass( "admin-players" );
		var forRow = AddChild<Sandbox.UI.Panel>( "admin-for" );
		forRow.AddChild( new Sandbox.UI.Label( "For" ) ).AddClass( "for-label" );
		_duration = forRow.AddChild( new PicassoAdminSegments() );
		foreach ( var choice in PicassoAdminDuration.Choices() ) _duration.Add( choice, PicassoAdminDuration.Title( choice ), "How long the next action lasts" );
		_duration.Set( PicassoAdminDuration.Forever );

		_list = AddChild<Sandbox.UI.Panel>( "admin-list" );
		_empty = Kit.Note( this, "" );
		_pager = AddChild( new PicassoAdminPager() );
		System.Action<int> picked = page =>
		{
			_page = page;
			Refresh();
		};
		_pager.Picked = picked;
	}

	public override bool Turn( int pages ) => _pager.Turn( pages );

	public override void Search( string query )
	{
		if ( query == _query ) return;
		_query = query;
		_page = 0;
		Refresh();
	}

	public override void Refresh()
	{
		var players = new List<Connection>();
		foreach ( var connection in Connection.All )
		{
			if ( connection is null || connection.IsHost ) continue;
			if ( _query != "" && (connection.DisplayName ?? "").ToLowerInvariant().IndexOf( _query ) < 0 ) continue;
			players.Add( connection );
		}

		_page = PicassoAdminPaging.Clamp( _page, players.Count );
		_list.DeleteChildren( true );
		var first = PicassoAdminPaging.First( _page );
		for ( int i = first; i < players.Count && i < first + PicassoAdminPaging.PerPage; i++ ) Row( players[i] );
		_pager.Show( _page, PicassoAdminPaging.Pages( players.Count ) );

		var text = players.Count > 0 ? "" : _query != "" ? "No players match \u201c" + _query + "\u201d." : "Nobody else is here. Players who join show up here, with everything you can do for or about them.";
		_empty.Text = text;
		_empty.SetClass( "hidden", text == "" );
	}

	void Row( Connection connection )
	{
		var player = PicassoServerRulesSystem.SteamOf( connection );
		var name = connection.DisplayName ?? "";
		var row = _list.AddChild( new PicassoAdminListRow( player, "", name, Summary( player ) ) );
		System.Action open = () => Owner.OpenPlayer( player, name );
		row.Opened = open;

		var muted = Server.IsMuted( player, PicassoAdminCapability.Effects );
		var skins = Server.IsMuted( player, PicassoAdminCapability.WeaponSkins );
		var paint = Server.IsMuted( player, PicassoAdminCapability.Paint );
		var publish = Server.IsMuted( player, PicassoAdminCapability.Publish );

		System.Action mute = () => Toggle( player, name, PicassoAdminCapability.Effects, !muted );
		row.AddAction( "auto_awesome", "", mute ).SetActive( muted, muted ? "Unmute their effects" : "Mute their effects for everyone here" );
		System.Action hideSkins = () => ToggleSkins( player, name, !skins );
		row.AddAction( "palette", "", hideSkins ).SetActive( skins, skins ? "Show their skins again" : "Hide their weapon skins, finishes and cosmetic colours" );
		System.Action hidePaint = () => Toggle( player, name, PicassoAdminCapability.Paint, !paint );
		row.AddAction( "brush", "", hidePaint ).SetActive( paint, paint ? "Show their paint again" : "Hide their paint" );
		System.Action reset = () => Server.Edits.ResetLook( player, name, _duration.Value );
		row.AddAction( "restart_alt", "Reset the look others see (they keep it; give it back any time)", reset );
		System.Action block = () => Toggle( player, name, PicassoAdminCapability.Publish, !publish );
		row.AddAction( "block", "", block ).SetActive( publish, publish ? "Let them publish again" : "Block them from publishing" );

		System.Action menu = () => Menu( player, name, muted, skins, paint, publish );
		row.MenuRequested = menu;
	}

	void Menu( string player, string name, bool muted, bool skins, bool paint, bool publish )
	{
		var menu = Owner.NewMenu();
		System.Action open = () => Owner.OpenPlayer( player, name );
		menu.Add( "All their controls", true, open );
		System.Action mute = () => Toggle( player, name, PicassoAdminCapability.Effects, !muted );
		menu.Add( muted ? "Unmute effects" : "Mute effects", true, mute );
		System.Action hideSkins = () => ToggleSkins( player, name, !skins );
		menu.Add( skins ? "Show skins" : "Hide skins", true, hideSkins );
		System.Action hidePaint = () => Toggle( player, name, PicassoAdminCapability.Paint, !paint );
		menu.Add( paint ? "Show paint" : "Hide paint", true, hidePaint );
		System.Action reset = () => Server.Edits.ResetLook( player, name, _duration.Value );
		menu.Add( "Reset look shown to others", true, reset );
		System.Action block = () => Toggle( player, name, PicassoAdminCapability.Publish, !publish );
		menu.Add( publish ? "Allow publishing" : "Block publishing", true, block );
		System.Action giveBack = () => Server.Edits.LiftAll( player, name );
		menu.Add( "Give everything back", Server.Rules.RestrictionsOf( player, Server.Now ).Count > 0, giveBack );
	}

	void Toggle( string player, string name, string what, bool take )
	{
		if ( take ) Server.Edits.Restrict( player, name, what, _duration.Value );
		else Server.Edits.Lift( player, name, what );
	}

	// Skins are weapon skins, custom finishes and cosmetic colours together
	void ToggleSkins( string player, string name, bool take )
	{
		Toggle( player, name, PicassoAdminCapability.WeaponSkins, take );
		Toggle( player, name, PicassoAdminCapability.Finishes, take );
		Toggle( player, name, PicassoAdminCapability.CosmeticSkins, take );
	}

	// "Effects, paint off (9 min left)" or "Nothing held back"
	string Summary( string player )
	{
		var now = Server.Now;
		var held = Server.Rules.RestrictionsOf( player, now );
		if ( held.Count == 0 ) return Server.Rules.AuthorOf( player, now ) is not null ? "Their work is hidden as an author" : "Nothing held back";
		var words = "";
		var soonest = held[0].Until;
		foreach ( var restriction in held )
		{
			words += (words == "" ? "" : ", ") + PicassoAdminCapability.Noun( restriction.What );
			if ( restriction.Until != 0 && (soonest == 0 || restriction.Until < soonest) ) soonest = restriction.Until;
		}
		return "Off: " + words + " (" + PicassoAdminDuration.Left( soonest, now ) + ")";
	}
}
