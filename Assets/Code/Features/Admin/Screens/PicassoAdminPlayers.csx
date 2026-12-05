/// <summary>
/// Players, like the Player Model Selector's list: everyone connected but you (avatar, name, what they wear or what you
/// set on them, what is held back), 20 a page, filtered by the window's search, with "Set everyone's character" and
/// "Give all back" above. Each row shows the model they wear and carries Set character and More (also on right-click:
/// the common actions, until you give them back). Clicking a player opens their page one level deeper
/// (<see cref="PicassoAdminPlayerDetail"/>, with a back arrow); Escape comes back to the list.
/// </summary>
public sealed class PicassoAdminPlayers : PicassoAdminScreen
{
	Sandbox.UI.Panel _listView;
	Sandbox.UI.Panel _list;
	Sandbox.UI.Label _count;
	PicassoAdminPager _pager;
	Sandbox.UI.Label _empty;
	Sandbox.UI.Panel _detailView;
	PicassoAdminPlayerDetail _detail;
	string _detailFor = "-";
	int _page;
	string _query = "";
	PicassoAdminRows Kit;

	PicassoAdminNavigator Owner => Kit.Owner;
	PicassoServerRulesSystem Server => Kit.Server;

	public PicassoAdminPlayers( PicassoAdminNavigator owner )
	{
		Kit = new PicassoAdminRows( owner );
		AddClass( "admin-players" );
		AddClass( "column" );

		_listView = AddChild<Sandbox.UI.Panel>( "players-list picasso-scroll" );
		var head = _listView.AddChild<Sandbox.UI.Panel>( "admin-for" );
		_count = head.AddChild( new Sandbox.UI.Label( "" ) );
		_count.AddClass( "side-title" );
		head.AddChild<Sandbox.UI.Panel>( "admin-spacer" );
		System.Action giveAll = () =>
		{
			Server.Edits.RevertAll();
			Server.Edits.Revert( "", "everyone" );
		};
		head.AddChild( new PicassoButton( "Give all characters back", "ghost", giveAll ) ).Tooltip = "Every character you set goes back to its player";
		System.Action setAll = () => PicassoAdminForceDialog.Open( this, Owner, "", "Everyone" );
		head.AddChild( new PicassoButton( "Set everyone's character", "secondary", setAll ) ).Tooltip = "Set a character on every player but you, and everyone who joins";

		_list = _listView.AddChild<Sandbox.UI.Panel>( "admin-list" );
		_empty = Kit.Note( _listView, "" );
		_pager = _listView.AddChild( new PicassoAdminPager() );
		System.Action<int> picked = page =>
		{
			_page = page;
			PicassoUiMemory.SetNumber( "server/page/players", page );
			Refresh();
		};
		_pager.Picked = picked;
		_page = PicassoUiMemory.GetNumber( "server/page/players", 0 );

		_detailView = AddChild<Sandbox.UI.Panel>( "players-detail picasso-scroll" );
	}

	public override bool Turn( int pages ) => Owner.Player == "" && _pager.Turn( pages );

	// Escape: the player's page closes its own layer first, then goes back to the list
	public override bool Back()
	{
		if ( Owner.Player == "" ) return false;
		if ( _detail is not null && _detail.IsValid() && _detail.Back() ) return true;
		Close();
		return true;
	}

	void Close()
	{
		Owner.Pick( "", "" );
		Refresh();
	}

	public override void Search( string query )
	{
		if ( query == _query ) return;
		_query = query;
		_page = 0;
		Refresh();
	}

	public override void Refresh()
	{
		var picked = Owner.Player;
		_listView.SetClass( "hidden", picked != "" );
		_detailView.SetClass( "hidden", picked == "" );
		if ( picked != "" )
		{
			ShowDetail( picked );
			return;
		}
		ShowDetail( "" );

		var players = new List<Connection>();
		var here = 0;
		foreach ( var connection in Connection.All )
		{
			if ( connection is null || connection.IsHost ) continue;
			here++;
			if ( _query != "" && (connection.DisplayName ?? "").ToLowerInvariant().IndexOf( _query ) < 0 ) continue;
			players.Add( connection );
		}
		_count.Text = here == 0 ? "Nobody else here" : here == 1 ? "1 player here" : here + " players here";

		_page = PicassoAdminPaging.Clamp( _page, players.Count );
		_list.DeleteChildren( true );
		var first = PicassoAdminPaging.First( _page );
		for ( int i = first; i < players.Count && i < first + PicassoAdminPaging.PerPage; i++ ) Row( players[i] );
		_pager.Show( _page, PicassoAdminPaging.Pages( players.Count ) );

		var text = players.Count > 0 ? "" : _query != "" ? "No players match \u201c" + _query + "\u201d." : "Once players join, you can set a character for any of them here, or turn off what they show.";
		_empty.Text = text;
		_empty.SetClass( "hidden", text == "" );
	}

	// The picked player's page, made again only when another is picked
	void ShowDetail( string player )
	{
		if ( player != _detailFor )
		{
			_detailFor = player;
			_detailView.DeleteChildren( true );
			_detail = null;
			if ( player != "" )
			{
				System.Action back = Close;
				_detail = _detailView.AddChild( new PicassoAdminPlayerDetail( Owner, player, Owner.PlayerName, back ) );
			}
		}
		if ( _detail is not null && _detail.IsValid() ) _detail.Refresh();
	}

	void Row( Connection connection )
	{
		var player = PicassoServerRulesSystem.SteamOf( connection );
		var name = connection.DisplayName ?? "";
		var wears = Wears( connection );
		var held = Summary( player );
		var row = _list.AddChild( new PicassoAdminListRow( player, "", name, wears == "" ? held : held == "" ? wears : wears + ". " + held ) );
		System.Action open = () =>
		{
			Owner.Pick( player, name );
			Refresh();
		};
		row.Opened = open;

		// The model they wear (or you set), as its card shows it
		var model = ModelOn( connection );
		var thumb = Owner.ThumbOf( model );
		if ( thumb != "" )
		{
			var picture = row.Actions.AddChild<Sandbox.UI.Panel>( "row-model" );
			picture.Style.SetBackgroundImage( thumb );
			picture.Tooltip = model.Name;
		}

		var forced = Server.Forces.Exactly( player ) is not null;
		System.Action set = () => PicassoAdminForceDialog.Open( this, Owner, player, name );
		row.AddAction( "person", "Set their character", set ).SetActive( forced, forced ? "Change the character you set on them" : "Set their character" );
		System.Action menu = () => Menu( player, name );
		row.AddAction( "more", "More: give back, mute, hide, block", menu );
		row.MenuRequested = menu;
	}

	void Menu( string player, string name )
	{
		var muted = Server.IsMuted( player, PicassoAdminCapability.Effects );
		var skins = Server.IsMuted( player, PicassoAdminCapability.WeaponSkins );
		var publish = Server.IsMuted( player, PicassoAdminCapability.Publish );
		var menu = Owner.NewMenu();
		System.Action open = () =>
		{
			Owner.Pick( player, name );
			Refresh();
		};
		menu.Add( "Open their page", true, open );
		System.Action code = () => PicassoAdminForceDialog.Open( this, Owner, player, name ).EditAsCode();
		menu.Add( "Set their look as code", Server.Find( player ) is not null, code );
		System.Action back = () => Server.Edits.Revert( player, name );
		menu.Add( "Give their character back", Server.Forces.Exactly( player ) is not null, back );
		System.Action mute = () => Toggle( player, name, PicassoAdminCapability.Effects, !muted );
		menu.Add( muted ? "Show their effects" : "Hide their effects", true, mute );
		System.Action hideSkins = () => ToggleSkins( player, name, !skins );
		menu.Add( skins ? "Show their skins" : "Hide their skins", true, hideSkins );
		System.Action block = () => Toggle( player, name, PicassoAdminCapability.Publish, !publish );
		menu.Add( publish ? "Let them publish" : "Stop them publishing", true, block );
		System.Action giveBack = () => Server.Edits.LiftAll( player, name );
		menu.Add( "Give everything back", Server.Rules.RestrictionsOf( player, Server.Now ).Count > 0, giveBack );
	}

	// From the menu: until you give it back (a player's page offers how long)
	void Toggle( string player, string name, string what, bool take )
	{
		if ( take ) Server.Edits.Restrict( player, name, what, PicassoAdminDuration.Forever );
		else Server.Edits.Lift( player, name, what );
	}

	// Skins are weapon skins, custom finishes and cosmetic colours together
	void ToggleSkins( string player, string name, bool take )
	{
		Toggle( player, name, PicassoAdminCapability.WeaponSkins, take );
		Toggle( player, name, PicassoAdminCapability.Finishes, take );
		Toggle( player, name, PicassoAdminCapability.CosmeticSkins, take );
	}

	// The model you set on them, else the one they wear (null: their own character)
	PicassoAdminModelPick ModelOn( Connection connection )
	{
		var force = Server.ForceOn( connection );
		if ( force is not null && force.HasModel )
		{
			var set = new PicassoAdminModelPick();
			set.Source = force.ModelSource;
			set.Ident = force.ModelIdent;
			set.Model = force.ModelPath;
			set.Title = force.ModelTitle;
			return set;
		}
		var of = Server.ModelOf;
		var pick = of is null ? null : of( connection );
		return pick is null || pick.Source == PicassoAdminModelRules.SourceDefault || pick.Source == "" ? null : pick;
	}

	// "Set: Model Male 07, paint" when you set their character, "Wears Male 07" (what the model selector knows), or ""
	// while they wear their own
	string Wears( Connection connection )
	{
		var force = Server.ForceOn( connection );
		if ( force is not null ) return "Set: " + force.Summary();
		var of = Server.ModelOf;
		var pick = of is null ? null : of( connection );
		return pick is null ? "" : "Wears " + pick.Name;
	}

	// "Effects, paint off (9 min left)", or "" with nothing held back
	string Summary( string player )
	{
		var now = Server.Now;
		var held = Server.Rules.RestrictionsOf( player, now );
		if ( held.Count == 0 ) return Server.Rules.AuthorOf( player, now ) is not null ? "Their workshop shares are hidden" : "";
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
