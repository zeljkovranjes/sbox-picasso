/// <summary>
/// Players, like the Moderation window's lists: on the left everyone connected but you (avatar, name, what they wear
/// or what you set on them, what is held back), 20 a page, searchable by name, with "Set everyone's character" and
/// "Give everyone back" above; each row shows the model they wear and carries Set character and a menu (also on
/// right-click: the common actions, until you give them back). Clicking a player shows all their controls on the
/// right (<see cref="PicassoAdminPlayerDetail"/>); Escape there goes back to nobody picked.
/// </summary>
public sealed class PicassoAdminPlayers : PicassoAdminScreen
{
	Sandbox.UI.Panel _list;
	Sandbox.UI.Label _count;
	PicassoAdminPager _pager;
	Sandbox.UI.Label _empty;
	Sandbox.UI.Panel _main;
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
		AddClass( "split" );
		var side = AddChild<Sandbox.UI.Panel>( "server-side" );
		_count = side.AddChild( new Sandbox.UI.Label( "" ) );
		_count.AddClass( "side-title" );

		var everyone = side.AddChild<Sandbox.UI.Panel>( "admin-for" );
		System.Action setAll = () => PicassoAdminForceDialog.Open( this, Owner, "", "Everyone" );
		everyone.AddChild( new PicassoButton( "Set everyone", "secondary", setAll ) ).Tooltip = "Set a character on every player but you, and everyone who joins";
		System.Action giveAll = () =>
		{
			Server.Edits.RevertAll();
			Server.Edits.Revert( "", "everyone" );
		};
		everyone.AddChild( new PicassoButton( "Give all back", "ghost", giveAll ) ).Tooltip = "Every character you set goes back to its player";

		_list = side.AddChild<Sandbox.UI.Panel>( "admin-list side-list picasso-scroll" );
		_empty = Kit.Note( side, "" );
		_pager = side.AddChild( new PicassoAdminPager() );
		System.Action<int> picked = page =>
		{
			_page = page;
			PicassoUiMemory.SetNumber( "server/page/players", page );
			Refresh();
		};
		_pager.Picked = picked;
		_page = PicassoUiMemory.GetNumber( "server/page/players", 0 );

		_main = AddChild<Sandbox.UI.Panel>( "server-main picasso-scroll" );
	}

	public override bool Turn( int pages ) => _pager.Turn( pages );

	public override bool Back() => _detail is not null && _detail.IsValid() && _detail.Back();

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

		var text = players.Count > 0 ? "" : _query != "" ? "No players match \u201c" + _query + "\u201d." : "Players who join show up here, with everything you can do for or about them.";
		_empty.Text = text;
		_empty.SetClass( "hidden", text == "" );
		ShowDetail();
	}

	// The picked player's controls on the right, made again only when another is picked
	void ShowDetail()
	{
		var player = Owner.Player;
		if ( player != _detailFor )
		{
			_detailFor = player;
			_main.DeleteChildren( true );
			_detail = null;
			if ( player == "" )
			{
				var state = _main.AddChild<Sandbox.UI.Panel>( "picasso-empty" );
				state.AddChild( new Sandbox.UI.Label( "Pick a player" ) ).AddClass( "empty-title" );
				state.AddChild( new Sandbox.UI.Label( "Their controls show here: set their character, turn off what they show or do, block what they wear. Right-click a player for the common actions." ) ).AddClass( "empty-text" );
			}
			else _detail = _main.AddChild( new PicassoAdminPlayerDetail( Owner, player, Owner.PlayerName ) );
		}
		if ( _detail is not null && _detail.IsValid() ) _detail.Refresh();
	}

	void Row( Connection connection )
	{
		var player = PicassoServerRulesSystem.SteamOf( connection );
		var name = connection.DisplayName ?? "";
		var row = _list.AddChild( new PicassoAdminListRow( player, "", name, Wears( connection ) + ". " + Summary( player ) ) );
		row.SetClass( "picked", player == Owner.Player );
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
		row.AddAction( "more", "More: mute, hide, reset, block", menu );
		row.MenuRequested = menu;
	}

	void Menu( string player, string name )
	{
		var muted = Server.IsMuted( player, PicassoAdminCapability.Effects );
		var skins = Server.IsMuted( player, PicassoAdminCapability.WeaponSkins );
		var paint = Server.IsMuted( player, PicassoAdminCapability.Paint );
		var publish = Server.IsMuted( player, PicassoAdminCapability.Publish );
		var menu = Owner.NewMenu();
		System.Action open = () =>
		{
			Owner.Pick( player, name );
			Refresh();
		};
		menu.Add( "All their controls", true, open );
		System.Action set = () => PicassoAdminForceDialog.Open( this, Owner, player, name );
		menu.Add( "Set character", true, set );
		System.Action code = () => PicassoAdminForceDialog.Open( this, Owner, player, name ).EditAsCode();
		menu.Add( "Edit as code", true, code );
		System.Action back = () => Server.Edits.Revert( player, name );
		menu.Add( "Give character back", Server.Forces.Exactly( player ) is not null, back );
		System.Action mute = () => Toggle( player, name, PicassoAdminCapability.Effects, !muted );
		menu.Add( muted ? "Unmute effects" : "Mute effects", true, mute );
		System.Action hideSkins = () => ToggleSkins( player, name, !skins );
		menu.Add( skins ? "Show skins" : "Hide skins", true, hideSkins );
		System.Action hidePaint = () => Toggle( player, name, PicassoAdminCapability.Paint, !paint );
		menu.Add( paint ? "Show paint" : "Hide paint", true, hidePaint );
		System.Action reset = () => Server.Edits.ResetLook( player, name, PicassoAdminDuration.Forever );
		menu.Add( "Reset look shown to others", true, reset );
		System.Action block = () => Toggle( player, name, PicassoAdminCapability.Publish, !publish );
		menu.Add( publish ? "Allow publishing" : "Block publishing", true, block );
		System.Action giveBack = () => Server.Edits.LiftAll( player, name );
		menu.Add( "Give everything back", Server.Rules.RestrictionsOf( player, Server.Now ).Count > 0, giveBack );
	}

	// From the menu: until you give it back (a player's controls offer how long)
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

	// "Set: Model Male 07, paint" when you set their character, else "Wears Male 07" (what the model selector knows)
	string Wears( Connection connection )
	{
		var force = Server.ForceOn( connection );
		if ( force is not null ) return "Set: " + force.Summary();
		var of = Server.ModelOf;
		var pick = of is null ? null : of( connection );
		return pick is null ? "Wears their own character" : "Wears " + pick.Name;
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
