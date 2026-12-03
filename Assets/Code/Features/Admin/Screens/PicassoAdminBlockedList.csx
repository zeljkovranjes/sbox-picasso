/// <summary>
/// One list of what the host holds back on this server, 20 a page, filtered by the window's search, each row with its
/// undo: players with something turned off (click for their page), models turned off (packages, games, organisations,
/// tags, with their pictures), things blocked (shares and every copy, cosmetics, categories, weapon skins, props) and
/// authors whose workshop shares are hidden. With <c>allowed</c>, the models on the allowed list instead (what may be
/// worn while Rules says "Allowed list only").
/// </summary>
public sealed class PicassoAdminBlockedList : PicassoAdminScreen
{
	bool _allowed;
	Sandbox.UI.Panel _list;
	PicassoAdminPager _pager;
	Sandbox.UI.Label _empty;
	int _page;
	string _query = "";
	// The rows matching the search, each made only when its page shows
	List<System.Action> _rows = new List<System.Action>();
	PicassoAdminRows Kit;

	PicassoAdminNavigator Owner => Kit.Owner;
	PicassoServerRulesSystem Server => Kit.Server;

	public PicassoAdminBlockedList( PicassoAdminNavigator owner, bool allowed )
	{
		Kit = new PicassoAdminRows( owner );
		_allowed = allowed;
		AddClass( "admin-blocked-list" );
		AddClass( "column" );
		AddClass( "picasso-scroll" );
		_list = AddChild<Sandbox.UI.Panel>( "admin-list" );
		_empty = Kit.Note( this, "" );
		_pager = AddChild( new PicassoAdminPager() );
		var memory = allowed ? "server/page/allowed" : "server/page/blocked";
		System.Action<int> picked = page =>
		{
			_page = page;
			PicassoUiMemory.SetNumber( memory, page );
			Refresh();
		};
		_pager.Picked = picked;
		_page = PicassoUiMemory.GetNumber( memory, 0 );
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
		_rows.Clear();
		if ( _allowed ) CollectAllowed();
		else
		{
			CollectPlayers();
			CollectModels();
			CollectThings();
			CollectAuthors();
		}

		_page = PicassoAdminPaging.Clamp( _page, _rows.Count );
		_list.DeleteChildren( true );
		var first = PicassoAdminPaging.First( _page );
		for ( int i = first; i < _rows.Count && i < first + PicassoAdminPaging.PerPage; i++ ) _rows[i]();
		_pager.Show( _page, PicassoAdminPaging.Pages( _rows.Count ) );

		var text = _rows.Count > 0 ? (_allowed && Server.Rules.Models.Mode != PicassoAdminModelRules.OnlyListed ? "This list counts only while Rules, Models players can wear, says Allowed list." : "")
			: _query != "" ? "Nothing matches \u201c" + _query + "\u201d."
			: _allowed ? "Nothing is on the allowed list. Use Allow a model, then set Rules, Models players can wear, to Allowed list."
			: "Nothing is held back. Block something here, a model from its card in the Models window, or something a player wears from their page.";
		_empty.Text = text;
		_empty.SetClass( "hidden", text == "" );
	}

	void CollectPlayers()
	{
		var now = Server.Now;
		var players = new List<string>();
		var names = new List<string>();
		var words = new List<string>();
		foreach ( var restriction in Server.Rules.Restrictions )
		{
			if ( !restriction.IsActive( now ) || !Matches( restriction.PlayerName ) ) continue;
			var at = players.IndexOf( restriction.Player );
			var noun = PicassoAdminCapability.Noun( restriction.What );
			if ( at < 0 )
			{
				players.Add( restriction.Player );
				names.Add( restriction.PlayerName );
				words.Add( noun );
			}
			else words[at] = words[at] + ", " + noun;
		}
		for ( int i = 0; i < players.Count; i++ )
		{
			var player = players[i];
			var name = names[i];
			var detail = "Off for them: " + words[i] + (Server.Find( player ) is null ? ", not here now" : "");
			System.Action make = () =>
			{
				var row = _list.AddChild( new PicassoAdminListRow( player, "", name, detail ) );
				System.Action open = () => Owner.OpenPlayer( player, name );
				row.Opened = open;
				System.Action giveBack = () => Server.Edits.LiftAll( player, name );
				row.AddAction( "undo", "Give everything back", giveBack );
			};
			_rows.Add( make );
		}
	}

	void CollectModels()
	{
		foreach ( var rule in Server.Rules.Models.Bans )
		{
			if ( !Matches( rule.Name + " " + rule.Key + " " + rule.Reason ) ) continue;
			var kind = rule.Kind;
			var key = rule.Key;
			var name = rule.Name;
			var detail = Detail( rule );
			System.Action make = () =>
			{
				var row = _list.AddChild( new PicassoAdminListRow( "", Glyph( kind ), name, detail ) );
				row.ShowPicture( Owner.RuleThumb( kind, key ) );
				System.Action undo = () => Server.Edits.UnbanModel( kind, key, name );
				row.AddAction( "unlock", "Allow it again", undo );
			};
			_rows.Add( make );
		}
	}

	void CollectAllowed()
	{
		foreach ( var rule in Server.Rules.Models.Allowed )
		{
			if ( !Matches( rule.Name + " " + rule.Key ) ) continue;
			var kind = rule.Kind;
			var key = rule.Key;
			var name = rule.Name;
			var detail = Detail( rule );
			System.Action make = () =>
			{
				var row = _list.AddChild( new PicassoAdminListRow( "", Glyph( kind ), name, detail ) );
				row.ShowPicture( Owner.RuleThumb( kind, key ) );
				System.Action undo = () => Server.Edits.UnlistModel( kind, key, name );
				row.AddAction( "remove", "Take it off the allowed list", undo );
			};
			_rows.Add( make );
		}
	}

	string Detail( PicassoAdminModelRule rule )
	{
		var detail = PicassoAdminModelRule.KindTitle( rule.Kind ) + ": " + rule.Key;
		if ( rule.Reason != "" ) detail += ", " + rule.Reason;
		return detail + ", " + PicassoAdminDuration.Ago( rule.Since, Server.Now );
	}

	void CollectThings()
	{
		var now = Server.Now;
		foreach ( var block in Server.Rules.Blocks )
		{
			if ( !block.IsActive( now ) || !Matches( block.Name + " " + block.Key ) ) continue;
			// A block an author filter made goes with the filter (its row below)
			if ( block.Origin != "" ) continue;
			var kind = block.Kind;
			var key = block.Key;
			var player = block.Player;
			var name = block.Name == "" ? block.Key : block.Name;
			var detail = PicassoAdminItemKind.Title( kind ) + " for " + (player == "" ? "everyone" : "one player") + ", " + PicassoAdminDuration.Left( block.Until, now );
			System.Action make = () =>
			{
				var row = _list.AddChild( new PicassoAdminListRow( "", PicassoAdminModeration.Glyph( kind ), name, detail ) );
				row.ShowPicture( PicassoAdminCandidates.PictureOf( Owner, kind, key ) );
				System.Action unblock = () => Server.Edits.UnblockItem( kind, key, player, name );
				row.AddAction( "unlock", "Unblock", unblock );
			};
			_rows.Add( make );
		}
	}

	void CollectAuthors()
	{
		var now = Server.Now;
		foreach ( var filter in Server.Rules.Authors )
		{
			if ( !filter.IsActive( now ) || !Matches( filter.AuthorName ) ) continue;
			var author = filter.Author;
			var name = filter.AuthorName;
			var kinds = filter.Kinds.Count == 0 ? "all their workshop shares" : string.Join( ", ", filter.Kinds );
			var detail = "Hidden: " + kinds + ", " + PicassoAdminDuration.Left( filter.Until, now );
			System.Action make = () =>
			{
				var row = _list.AddChild( new PicassoAdminListRow( author, "", name, detail ) );
				System.Action open = () => Owner.OpenPlayer( author, name );
				row.Opened = open;
				System.Action lift = () => Server.Edits.Unfilter( author, name );
				row.AddAction( "preview", "Show their shares again", lift );
			};
			_rows.Add( make );
		}
	}

	bool Matches( string text ) => _query == "" || (text ?? "").ToLowerInvariant().IndexOf( _query ) >= 0;

	static string Glyph( string kind )
	{
		switch ( kind )
		{
			case "game": return "mounts";
			case "model": return "model-human";
			case "workshop": return "model-workshop";
			case "org": return "filter";
			case "tag": return "marker";
		}
		return "model-human";
	}
}
