/// <summary>
/// Blocked: everything held back on this server, newest first, 20 a page, each with its undo. On the left which list
/// (and, for Add, what to block, a field that suggests as you type and how long a block lasts); the list on the right.
/// - Things: shares (and every copy, by fingerprint), cosmetics, categories, weapons, props and games' props, for
///   everyone or one player, with their pictures.
/// - Authors: authors whose work is hidden.
/// - Players: players with something turned off, here or not (click for their controls).
/// - Add: forbid a cosmetic, a cosmetic category, custom skins on a weapon, a posing prop or a game's props for
///   everyone: type in the field and pick a suggestion (Undo in its toast), or block from the list, which the search
///   box filters.
/// </summary>
public sealed class PicassoAdminBlocked : PicassoAdminScreen
{
	const string Things = "things";
	const string AuthorsList = "authors";
	const string PlayersList = "players";
	const string AddList = "add";
	const int MostSuggested = 8;

	PicassoAdminSegments _which;
	PicassoAdminSegments _addKind;
	PicassoAdminSegments _duration;
	PicassoSuggestField _find;
	Sandbox.UI.Panel _addBar;
	Sandbox.UI.Panel _list;
	PicassoAdminPager _pager;
	Sandbox.UI.Label _empty;
	int _page;
	string _query = "";
	PicassoAdminRows Kit;

	PicassoAdminNavigator Owner => Kit.Owner;
	PicassoServerRulesSystem Server => Kit.Server;

	public PicassoAdminBlocked( PicassoAdminNavigator owner )
	{
		Kit = new PicassoAdminRows( owner );
		AddClass( "admin-blocked" );
		AddClass( "split" );
		var side = AddChild<Sandbox.UI.Panel>( "server-side" );
		_which = side.AddChild( new PicassoAdminSegments() );
		_which.AddClass( "views" );
		_which.Add( Things, "Things", "Shares, cosmetics, categories and weapons blocked here" );
		_which.Add( AuthorsList, "Authors", "Authors whose work is hidden here" );
		_which.Add( PlayersList, "Players", "Players with something turned off" );
		_which.Add( AddList, "Add", "Block a cosmetic, a category, skins on a weapon, a prop or a game's props" );
		_which.Set( PicassoUiMemory.Get( "server/blocked/view", Things ) );
		System.Action<string> which = value =>
		{
			_page = 0;
			PicassoUiMemory.Set( "server/blocked/view", value );
			Refresh();
		};
		_which.Changed = which;

		_addBar = side.AddChild<Sandbox.UI.Panel>( "admin-add" );
		_addBar.AddChild( new Sandbox.UI.Label( "Block for everyone" ) ).AddClass( "side-title" );
		_addKind = _addBar.AddChild( new PicassoAdminSegments() );
		_addKind.AddClass( "wrap" );
		_addKind.Add( PicassoAdminItemKind.Cosmetic, "Cosmetic", "One cosmetic from the Dresser" );
		_addKind.Add( PicassoAdminItemKind.CosmeticCategory, "Category", "A whole cosmetic category" );
		_addKind.Add( PicassoAdminItemKind.Weapon, "Weapon skins", "Custom skins on one weapon" );
		_addKind.Add( PicassoAdminItemKind.Prop, "Prop", "A posing prop, by its model path" );
		_addKind.Add( PicassoAdminItemKind.Mount, "Game props", "Every posing prop of a mounted game" );
		_addKind.Set( PicassoAdminItemKind.Cosmetic );
		System.Action<string> kind = value =>
		{
			_page = 0;
			_find.Text = "";
			Refresh();
		};
		_addKind.Changed = kind;
		_find = _addBar.AddChild( new PicassoSuggestField( "Type a name to block it" ) );
		_find.Empty = "Nothing of that kind matches";
		System.Action<string> asked = Suggest;
		_find.Asked = asked;
		System.Action<PicassoSuggestion> chosen = item => BlockNow( item.Key, item.Name );
		_find.Picked = chosen;
		System.Action<string> entered = text =>
		{
			var keys = new List<string>();
			var titles = new List<string>();
			Candidates( _addKind.Value, (text ?? "").ToLowerInvariant(), keys, titles );
			if ( keys.Count > 0 ) BlockNow( keys[0], titles[0] );
		};
		_find.Entered = entered;
		_addBar.AddChild( new Sandbox.UI.Label( "Blocks last" ) ).AddClass( "side-title" );
		_duration = _addBar.AddChild( new PicassoAdminSegments() );
		foreach ( var choice in PicassoAdminDuration.Choices() ) _duration.Add( choice, PicassoAdminDuration.Title( choice ), "How long a block lasts" );
		_duration.Set( PicassoAdminDuration.Forever );

		var main = AddChild<Sandbox.UI.Panel>( "server-main picasso-scroll" );
		_list = main.AddChild<Sandbox.UI.Panel>( "admin-list" );
		_empty = Kit.Note( main, "" );
		_pager = main.AddChild( new PicassoAdminPager() );
		System.Action<int> picked = page =>
		{
			_page = page;
			PicassoUiMemory.SetNumber( "server/page/blocked", page );
			Refresh();
		};
		_pager.Picked = picked;
		_page = PicassoUiMemory.GetNumber( "server/page/blocked", 0 );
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
		_addBar.SetClass( "hidden", _which.Value != AddList );
		_list.DeleteChildren( true );
		var count = 0;
		if ( _which.Value == AuthorsList ) count = ShowAuthors();
		else if ( _which.Value == PlayersList ) count = ShowPlayers();
		else if ( _which.Value == AddList ) count = ShowAdd();
		else count = ShowThings();
		_pager.Show( _page, PicassoAdminPaging.Pages( count ) );

		var text = count > 0 ? "" : _query != "" ? "Nothing matches \u201c" + _query + "\u201d." : EmptyText();
		_empty.Text = text;
		_empty.SetClass( "hidden", text == "" );
	}

	string EmptyText()
	{
		if ( _which.Value == AuthorsList ) return "No authors are hidden. Hide one from a player's controls or a reported share.";
		if ( _which.Value == PlayersList ) return "Nobody has anything turned off.";
		if ( _which.Value == AddList ) return _addKind.Value == PicassoAdminItemKind.Prop ? "Type a prop's model path in the field, e.g. mount://hl2/models/props_c17/chair01.mdl.vmdl." : "Nothing of this kind is here to block.";
		return "Nothing is blocked. Block a share from Workshop, something a player wears from their controls, or a cosmetic or weapon from Add.";
	}

	// Rows from first to first + PerPage of a list count long: whether row i is on the page
	bool OnPage( int index )
	{
		var first = PicassoAdminPaging.First( _page );
		return index >= first && index < first + PicassoAdminPaging.PerPage;
	}

	int ShowThings()
	{
		var now = Server.Now;
		var found = new List<PicassoAdminBlock>();
		foreach ( var block in Server.Rules.Blocks )
			if ( block.IsActive( now ) && Matches( block.Name + " " + block.Key, _query ) ) found.Add( block );
		_page = PicassoAdminPaging.Clamp( _page, found.Count );

		for ( int i = 0; i < found.Count; i++ )
		{
			if ( !OnPage( i ) ) continue;
			var block = found[i];
			var whom = block.Player == "" ? "everyone" : "one player";
			var via = block.Origin != "" ? ", hidden with its author" : "";
			var detail = PicassoAdminItemKind.Title( block.Kind ) + " for " + whom + via + ", " + PicassoAdminDuration.Left( block.Until, now );
			var row = _list.AddChild( new PicassoAdminListRow( "", PicassoAdminModeration.Glyph( block.Kind ), block.Name == "" ? block.Key : block.Name, detail ) );
			row.ShowPicture( PictureOf( block.Kind, block.Key ) );
			var kind = block.Kind;
			var key = block.Key;
			var player = block.Player;
			var name = block.Name;
			System.Action unblock = () => Server.Edits.UnblockItem( kind, key, player, name );
			// A block an author filter made goes with the filter
			if ( block.Origin == "" ) row.AddAction( "unlock", "Unblock", unblock );
		}
		return found.Count;
	}

	int ShowAuthors()
	{
		var now = Server.Now;
		var found = new List<PicassoAdminAuthorFilter>();
		foreach ( var filter in Server.Rules.Authors )
			if ( filter.IsActive( now ) && Matches( filter.AuthorName, _query ) ) found.Add( filter );
		_page = PicassoAdminPaging.Clamp( _page, found.Count );

		for ( int i = 0; i < found.Count; i++ )
		{
			if ( !OnPage( i ) ) continue;
			var filter = found[i];
			var kinds = filter.Kinds.Count == 0 ? "everything" : string.Join( ", ", filter.Kinds );
			var row = _list.AddChild( new PicassoAdminListRow( filter.Author, "", filter.AuthorName, "Hidden: " + kinds + ", " + PicassoAdminDuration.Left( filter.Until, now ) ) );
			var author = filter.Author;
			var name = filter.AuthorName;
			System.Action open = () => Owner.OpenPlayer( author, name );
			row.Opened = open;
			System.Action lift = () => Server.Edits.Unfilter( author, name );
			row.AddAction( "preview", "Show their work again", lift );
		}
		return found.Count;
	}

	int ShowPlayers()
	{
		var now = Server.Now;
		var players = new List<string>();
		var names = new Dictionary<string, string>();
		var counts = new Dictionary<string, int>();
		foreach ( var restriction in Server.Rules.Restrictions )
		{
			if ( !restriction.IsActive( now ) || !Matches( restriction.PlayerName, _query ) ) continue;
			if ( !counts.ContainsKey( restriction.Player ) )
			{
				players.Add( restriction.Player );
				counts[restriction.Player] = 0;
				names[restriction.Player] = restriction.PlayerName;
			}
			counts[restriction.Player] = counts[restriction.Player] + 1;
		}
		_page = PicassoAdminPaging.Clamp( _page, players.Count );

		for ( int i = 0; i < players.Count; i++ )
		{
			if ( !OnPage( i ) ) continue;
			var player = players[i];
			var name = names[player];
			var here = Server.Find( player ) is not null ? "here" : "not here";
			var row = _list.AddChild( new PicassoAdminListRow( player, "", name, counts[player] + " turned off, " + here ) );
			System.Action open = () => Owner.OpenPlayer( player, name );
			row.Opened = open;
			System.Action giveBack = () => Server.Edits.LiftAll( player, name );
			row.AddAction( "undo", "Give everything back", giveBack );
		}
		return players.Count;
	}

	// What the kind picked offers, filtered by the search box, each with its picture and a block switch
	int ShowAdd()
	{
		var kind = _addKind.Value;
		var keys = new List<string>();
		var titles = new List<string>();
		Candidates( kind, kind == PicassoAdminItemKind.Prop ? (_find.Text ?? "").Trim() : _query, keys, titles );
		_page = PicassoAdminPaging.Clamp( _page, keys.Count );

		var now = Server.Now;
		for ( int i = 0; i < keys.Count; i++ )
		{
			if ( !OnPage( i ) ) continue;
			var key = keys[i];
			var title = titles[i];
			var blocked = Server.Rules.BlocksItem( kind, key, "", false, now );
			var row = _list.AddChild( new PicassoAdminListRow( "", PicassoAdminModeration.Glyph( kind ), title, blocked ? "Blocked for everyone" : key ) );
			row.ShowPicture( PictureOf( kind, key ) );
			System.Action block = () =>
			{
				if ( blocked ) Server.Edits.UnblockItem( kind, key, "", title );
				else Server.Edits.BlockItem( kind, key, title, "", "", "", _duration.Value );
			};
			row.AddAction( blocked ? "unlock" : "ban", blocked ? "Unblock" : "Block for everyone", block ).SetActive( blocked, blocked ? "Unblock" : "Block for everyone" );
		}
		return keys.Count;
	}

	// The field's suggestions: what the kind offers matching the text, with pictures
	void Suggest( string text )
	{
		var kind = _addKind.Value;
		var keys = new List<string>();
		var titles = new List<string>();
		Candidates( kind, (text ?? "").ToLowerInvariant(), keys, titles );
		var items = new List<PicassoSuggestion>();
		var now = Server.Now;
		for ( int i = 0; i < keys.Count && items.Count < MostSuggested; i++ )
		{
			var item = new PicassoSuggestion();
			item.Key = keys[i];
			item.Kind = kind;
			item.Name = titles[i];
			item.Sub = Server.Rules.BlocksItem( kind, keys[i], "", false, now ) ? "Blocked already" : PicassoAdminItemKind.Title( kind );
			item.Picture = PictureOf( kind, keys[i] );
			item.Icon = PicassoAdminModeration.Glyph( kind );
			items.Add( item );
		}
		_find.Show( text, items );
	}

	// Blocks one thing for everyone now; its toast undoes it
	void BlockNow( string key, string title )
	{
		var kind = _addKind.Value;
		if ( (key ?? "") == "" ) return;
		Server.Edits.BlockItem( kind, key, title, "", "", "", _duration.Value );
		System.Action undo = () => Server.Edits.UnblockItem( kind, key, "", title );
		PicassoToasts.Show( this, "Blocked " + title + " for everyone", "ok", "Undo", undo );
	}

	// Cosmetics from the Dresser's catalog, their categories, the weapons the weapons feature knows, a prop's path or
	// the mounted games, those matching filter (lower case, "" for all)
	void Candidates( string kind, string filter, List<string> keys, List<string> titles )
	{
		if ( kind == PicassoAdminItemKind.Weapon ) AddWeapons( filter, keys, titles );
		else if ( kind == PicassoAdminItemKind.Prop ) AddProp( filter, keys, titles );
		else if ( kind == PicassoAdminItemKind.Mount ) AddMounts( filter, keys, titles );
		else AddCosmetics( kind == PicassoAdminItemKind.CosmeticCategory, filter, keys, titles );
	}

	void AddCosmetics( bool categories, string filter, List<string> keys, List<string> titles )
	{
		var dresser = Owner.GameScene.GetSystem<PicassoDresserSystem>();
		if ( dresser is null || dresser.Catalog is null ) return;
		foreach ( var item in dresser.Catalog.Items )
		{
			if ( item is null ) continue;
			var key = categories ? PicassoAdminItemKind.CategoryOf( item.Path ) : item.Path;
			if ( key == "" || keys.Contains( key ) ) continue;
			var title = categories ? key : item.Title;
			if ( !Matches( title + " " + key, filter ) ) continue;
			keys.Add( key );
			titles.Add( title );
		}
	}

	void AddWeapons( string filter, List<string> keys, List<string> titles )
	{
		var weapons = Owner.GameScene.GetSystem<PicassoWeaponSystem>();
		if ( weapons is null ) return;
		foreach ( var key in weapons.KnownWeapons() )
		{
			var title = weapons.WeaponName( key );
			if ( !Matches( title + " " + key, filter ) ) continue;
			keys.Add( key );
			titles.Add( title );
		}
	}

	// A prop is typed by its model path
	void AddProp( string typed, List<string> keys, List<string> titles )
	{
		var path = (typed ?? "").Trim();
		if ( !PicassoAdminModelRule.IsModelPath( path.ToLowerInvariant() ) ) return;
		keys.Add( path );
		titles.Add( PicassoCharacterName.Of( path ) );
	}

	// The mounted games known (the model selector's list), or one typed by its ident
	void AddMounts( string filter, List<string> keys, List<string> titles )
	{
		foreach ( var game in Server.Games )
		{
			if ( game is null || !PicassoAdminModelRule.IsWord( game.Ident ) || !Matches( game.Title + " " + game.Ident, filter ) ) continue;
			keys.Add( game.Ident );
			titles.Add( (game.Title ?? "") != "" ? game.Title : game.Ident );
		}
		var typed = (filter ?? "").Trim();
		if ( PicassoAdminModelRule.IsWord( typed ) && !keys.Contains( typed ) )
		{
			keys.Add( typed );
			titles.Add( typed );
		}
	}

	// A thing's picture: a cosmetic's icon, a prop's model, a game's logo; "" keeps the glyph
	string PictureOf( string kind, string key )
	{
		if ( kind == PicassoAdminItemKind.Cosmetic )
		{
			var dresser = Owner.GameScene.GetSystem<PicassoDresserSystem>();
			if ( dresser is null || dresser.Catalog is null ) return "";
			foreach ( var item in dresser.Catalog.Items )
				if ( item is not null && item.Path == key ) return item.Icon ?? "";
			return "";
		}
		if ( kind == PicassoAdminItemKind.Prop ) return "thumb:" + key;
		if ( kind == PicassoAdminItemKind.Mount ) return Owner.RuleThumb( PicassoAdminModelRule.Game, key );
		return "";
	}

	static bool Matches( string text, string filter ) => (filter ?? "") == "" || (text ?? "").ToLowerInvariant().IndexOf( filter ) >= 0;
}
