/// <summary>
/// The Workshop, on the right of the screen: what players on this server published, and your own.
/// - Tabs (Home, Browse, Mine) under the title; the search at the top (words and filters with suggestions, chips, the
///   filter sheet: <see cref="PicassoWorkshopFilterBar"/>); Browse adds the kind and the order.
/// - Cards in a grid of two (<see cref="PicassoWorkshopCard"/>); skeletons while the listing is on its way; an empty
///   state that says what to do. Browse pages 24 cards at a time (‹ 1 2 … 9 ›, ←/→); Mine and profiles load more as
///   you scroll near their end.
/// - A click opens the item page beside this one (<see cref="PicassoWorkshopPreview"/>), a right-click its menu; an
///   author's name opens their profile (their shares, totals, Steam and s&box profiles).
/// - Publish (the footer's primary, and Mine's rows) opens the publish wizard (<see cref="PicassoWorkshopPublish"/>).
/// The host's answers show as toasts. Everything you take (Add, Fork) is copied into your own library, so it stays
/// yours whatever becomes of the share.
/// </summary>
public sealed class PicassoWorkshopPage : Sandbox.UI.Panel
{
	public const string PreviewAction = "preview";
	public const string AddAction = "add";
	public const string RemoveAction = "remove";
	public const string ForkAction = "fork";
	public const string UnpublishAction = "unpublish";
	public const string RepublishAction = "republish";
	public const string DeleteAction = "delete";

	const string StyleSheetPath = "/Code/Features/Workshop/PicassoWorkshopPage.scss";
	const string ControlsStyleSheet = "/Code/Core/Controls/PicassoControls.scss";
	const string HomeTab = "home";
	const string BrowseTab = "browse";
	const string MineTab = "mine";
	const string ProfileUrl = "https://sbox.game/u/";
	// Cards a Browse page shows; cards Mine and profiles add each time you scroll near their end
	const int CardsAPage = 24;
	// Cards in each of Home's strips
	const int StripLength = 4;
	// Pixels from a list's end where the next cards load
	const float LoadNearEnd = 200f;

	PicassoWorkshopSystem _workshop;
	PicassoOutfitSystem _outfits;
	PicassoEffectsSystem _effects;
	PicassoWorkshopApply _apply;
	PicassoShareRules _rules;
	PicassoWorkshopTryOn _tryOn;
	PicassoWorkshopMine _mine;
	PicassoWorkshopFilterBar _filters;
	PicassoSegmented _tabs;
	PicassoDropdown _kind;
	PicassoSegmented _order;
	PicassoPager _pager;
	PicassoWorkshopPreview _preview;
	Sandbox.UI.Panel _controls;
	Sandbox.UI.Panel _body;

	string _tab = HomeTab;
	string _author = "";
	string _authorName = "";
	int _page;
	int _shown = CardsAPage;
	int _versionShown = -1;
	int _filtersShown = -1;
	int _answersShown;
	bool _loadingShown;
	bool _moreBelow;
	string _characterShown = "";
	// A share whose item is on the way, and what to do with it then
	PicassoShare _acting;
	string _action = "";

	/// <summary>Opens the code editor on effect <paramref name="index"/> of your effects (set by the menu); null leaves forks in your effects with a note.</summary>
	public System.Action<int> EditEffect { get; set; }

	/// <summary>Opens the skins of a weapon or cosmetic (its key) in Weapons (set by the menu); null leaves forks in your skins with a note.</summary>
	public System.Action<string> EditItem { get; set; }

	/// <summary>Opens the finish editor on a finish (its name) in Weapons (set by the menu); null leaves forks in your finishes with a note.</summary>
	public System.Action<string> EditFinish { get; set; }

	/// <summary>Keys over the page (the menu offers them): ←/→ page a list, Ctrl+F or / search.</summary>
	public PicassoWorldInput World { get; set; } = new PicassoWorldInput();

	public PicassoWorkshopPage( Scene scene )
	{
		_workshop = scene.GetSystem<PicassoWorkshopSystem>();
		_outfits = scene.GetSystem<PicassoOutfitSystem>();
		_effects = scene.GetSystem<PicassoEffectsSystem>();
		_apply = _workshop.Apply;
		_rules = _workshop.Rules;
		_tryOn = new PicassoWorkshopTryOn( _effects, _apply );
		_answersShown = _workshop.Answers;
		StyleSheet.Load( ControlsStyleSheet );
		StyleSheet.Load( StyleSheetPath );
		AddClass( "picasso-workshop" );
		System.Action<PicassoKey> key = OnKey;
		World.Key = key;

		var head = AddChild<Sandbox.UI.Panel>( "ws-head" );
		head.AddChild<Sandbox.UI.Panel>( "ws-badge" );
		var titles = head.AddChild<Sandbox.UI.Panel>( "ws-titles" );
		var title = titles.AddChild( new Sandbox.UI.Label( "Workshop" ) );
		title.AddClass( "ws-title" );
		PicassoMotion.Flicker( title );
		titles.AddChild<Sandbox.UI.Panel>( "ws-hairline" );
		var tools = head.AddChild<Sandbox.UI.Panel>( "ws-tools" );
		System.Action publish = () => OpenPublish( "", "" );
		tools.AddChild( new PicassoIconButton( "upload", "Publish something", "", publish ) );

		_tabs = AddChild( new PicassoSegmented() );
		_tabs.AddClass( "tabs" );
		_tabs.AddClass( "ws-tabs" );
		_tabs.Add( HomeTab, "Home", "", "Popular and new" );
		_tabs.Add( BrowseTab, "Browse", "", "Everything, by kind and order" );
		_tabs.Add( MineTab, "Mine", "", "What you made and published" );
		_tabs.Set( HomeTab, false );
		System.Action<string> openTab = OpenTab;
		_tabs.Changed = openTab;

		_filters = AddChild( new PicassoWorkshopFilterBar( _workshop ) );

		_controls = AddChild<Sandbox.UI.Panel>( "ws-controls" );
		_kind = _controls.AddChild( new PicassoDropdown() );
		_kind.Add( "", "All kinds" );
		foreach ( var kind in Kinds ) _kind.Add( kind, _rules.KindName( kind, true ) );
		_kind.Set( "", false );
		System.Action<string> kindPicked = k => TurnTo( 0 );
		_kind.Changed = kindPicked;
		_order = _controls.AddChild( new PicassoSegmented() );
		_order.Add( PicassoShareRules.Newest, "New", "", "Newest first" );
		_order.Add( PicassoShareRules.Top, "Top", "", "Most votes first" );
		_order.Add( PicassoShareRules.Trending, "Trending", "", "Votes this week, newer counting more" );
		_order.Set( PicassoShareRules.Newest, false );
		System.Action<string> orderPicked = o => TurnTo( 0 );
		_order.Changed = orderPicked;

		_mine = new PicassoWorkshopMine( this, _workshop, _outfits, _effects );
		_body = AddChild<Sandbox.UI.Panel>( "ws-body picasso-scroll" );

		var foot = AddChild<Sandbox.UI.Panel>( "ws-foot" );
		_pager = foot.AddChild( new PicassoPager() );
		System.Action<int> turn = TurnTo;
		_pager.Changed = turn;
		foot.AddChild( new PicassoButton( "Publish", "primary", publish ) );

		_preview = AddChild( new PicassoWorkshopPreview( this, _workshop ) );
		OpenTab( HomeTab );
	}

	/// <summary>The kinds the workshop keeps, in the order they're offered.</summary>
	public static readonly string[] Kinds = new string[] { "outfit", "effect", "skin", "cosmetic-skin", "weapon-effect", "finish" };

	/// <summary>The page takes the mouse over all of it, its item page included.</summary>
	public Sandbox.UI.Panel MouseOwner => this;

	/// <summary>The workshop it shows.</summary>
	public PicassoWorkshopSystem Workshop => _workshop;

	/// <summary>Go back: closes the suggestions or filter sheet, the item page, a profile; false when none was open.</summary>
	public bool Back()
	{
		if ( _filters.Dismiss() ) return true;
		if ( _preview.Showing is not null )
		{
			Pick( null );
			return true;
		}
		if ( _author == "" ) return false;
		ShowAuthor( "", "" );
		return true;
	}

	public override void OnDeleted()
	{
		base.OnDeleted();
		// Nothing tried on outlives the page
		_tryOn.End();
	}

	void OnKey( PicassoKey key )
	{
		if ( key.Button == "left" || key.Button == "right" ) key.Used = _pager.Key( key.Button );
		if ( (key.Button == "f" && key.Ctrl) || key.Button == "/" )
		{
			_filters.FocusSearch();
			key.Used = true;
		}
	}

	void OpenTab( string tab )
	{
		_tab = tab;
		_author = "";
		_page = 0;
		_shown = CardsAPage;
		_tabs.Set( tab, false );
		ShowAgain();
		_body.ScrollOffset = Vector2.Zero;
	}

	void TurnTo( int page )
	{
		_page = page;
		ShowAgain();
		_body.ScrollOffset = Vector2.Zero;
	}

	/// <summary>Opens Browse in <paramref name="order"/> (Home's "See all").</summary>
	void Browse( string order )
	{
		_order.Set( order, false );
		_kind.Set( "", false );
		OpenTab( BrowseTab );
	}

	/// <summary>Shows <paramref name="author"/>'s profile (a Steam id, as text); "" goes back to the lists.</summary>
	public void ShowAuthor( string author, string name )
	{
		_author = author;
		_authorName = name;
		_shown = CardsAPage;
		ShowAgain();
		_body.ScrollOffset = Vector2.Zero;
	}

	public override void Tick()
	{
		base.Tick();
		var character = _outfits.Character;
		if ( _workshop.Version != _versionShown || _filters.Changes != _filtersShown || character != _characterShown || _workshop.Loading != _loadingShown )
		{
			if ( _filters.Changes != _filtersShown ) _page = 0;
			ShowAgain();
		}
		if ( _workshop.Answers != _answersShown )
		{
			_answersShown = _workshop.Answers;
			Toast( _workshop.Answer );
		}
		if ( _acting is not null ) ActWhenHere();

		// Mine and profiles load more cards near their end
		var lazy = _tab == MineTab || _author != "";
		var height = _body.Box.Rect.Height;
		if ( lazy && _moreBelow && _body.ScrollSize.y > height && _body.ScrollOffset.y + height >= _body.ScrollSize.y - LoadNearEnd )
		{
			_shown += CardsAPage;
			ShowAgain();
		}
	}

	// A toast for what the host or an action said: green for what worked, red for what didn't
	void Toast( string message )
	{
		if ( string.IsNullOrEmpty( message ) ) return;
		var kind = message.EndsWith( "…" ) ? "info" : "error";
		foreach ( var good in new string[] { "Published", "Saved", "Wearing", "Took off", "Forked", "Deleted", "Unpublished", "Thanks", "Copied", "Trying", "Kept", "Stopped", "Showing" } )
			if ( message.StartsWith( good ) ) kind = "ok";
		if ( message.IndexOf( "” is in your" ) >= 0 || message.IndexOf( "” is on your" ) >= 0 ) kind = "ok";
		PicassoToasts.Show( this, message, kind, "", null );
	}

	/// <summary>Everything shown, again, keeping where the list was scrolled.</summary>
	public void ShowAgain()
	{
		_versionShown = _workshop.Version;
		_filtersShown = _filters.Changes;
		_characterShown = _outfits.Character;
		_loadingShown = _workshop.Loading;

		var mine = _tab == MineTab && _author == "";
		_filters.SetClass( "hidden", mine );
		_controls.SetClass( "hidden", _author != "" || mine || (_tab == HomeTab && !Searching()) );
		var scroll = _body.ScrollOffset;
		_body.DeleteChildren( true );
		_moreBelow = false;
		_pager.Set( 0, 1 );
		_pager.SetClass( "hidden", true );

		if ( _author != "" ) ShowProfile();
		else if ( mine ) _moreBelow = _mine.Show( _body, _shown );
		else if ( _workshop.Loading ) Skeletons();
		else if ( _tab == HomeTab && !Searching() ) ShowHome();
		else ShowShares();
		_body.ScrollOffset = scroll;
	}

	bool Searching() => _filters.Text.Trim() != "";

	// The search's filters, Browse's kind and order, the profile's author, with "this", "held" and "worn" made real
	PicassoShareQuery Query()
	{
		var query = new PicassoShareQuery();
		_filters.Fill( query );
		query.Order = _order.Value;
		if ( _tab == BrowseTab && _author == "" ) query.Kind = _kind.Value;
		query.Author = _author;
		if ( query.Character == "this" )
		{
			query.Model = _characterShown;
			query.Character = "";
		}
		query.Character = query.Character.Replace( ' ', '_' );
		if ( query.Weapon == "held" )
		{
			query.Target = _apply.HeldWeapon();
			if ( query.Target == "" ) query.Target = "(none held)";
			query.Weapon = "";
		}
		query.Weapon = query.Weapon.Replace( ' ', '_' );
		if ( query.Cosmetic == "worn" )
		{
			query.Targets = _apply.WornCosmetics();
			if ( query.Targets.Count == 0 ) query.Targets.Add( "(none worn)" );
			query.Cosmetic = "";
		}
		query.Cosmetic = query.Cosmetic.Replace( ' ', '_' );
		var span = _rules.SpanSeconds( query.Within );
		query.Since = span > 0 ? System.DateTime.UtcNow.Ticks - _rules.Ticks( span ) : 0;
		return query;
	}

	void Skeletons()
	{
		var grid = _body.AddChild<Sandbox.UI.Panel>( "ws-grid" );
		for ( int i = 0; i < 4; i++ ) grid.AddChild( PicassoWorkshopCard.Skeleton() );
	}

	void ShowHome()
	{
		var query = Query();
		query.Order = PicassoShareRules.Trending;
		var popular = _workshop.Find( query );
		query.Order = PicassoShareRules.Newest;
		var fresh = _workshop.Find( query );
		if ( fresh.Count == 0 )
		{
			System.Action publish = () => OpenPublish( "", "" );
			Empty( "Nothing here yet", "Publish your first look, effect or skin, and everyone on this server can try it on.", "Publish", publish );
			return;
		}

		System.Action top = () => Browse( PicassoShareRules.Trending );
		var grid = Section( "Popular this week", "See all", top );
		var shown = 0;
		foreach ( var share in popular )
		{
			if ( shown >= StripLength || share.Trend <= 0 ) break;
			Card( grid, share );
			shown++;
		}
		if ( shown == 0 ) Note( grid, "No votes this week yet: vote for what you like." );

		System.Action newest = () => Browse( PicassoShareRules.Newest );
		grid = Section( "New", "See all", newest );
		for ( int i = 0; i < fresh.Count && i < StripLength; i++ ) Card( grid, fresh[i] );
		PicassoMotion.Stagger( grid );
	}

	void ShowShares()
	{
		var found = _workshop.Find( Query() );
		if ( found.Count == 0 )
		{
			if ( Searching() )
			{
				System.Action clear = _filters.Clear;
				Empty( "No matches", "Nothing matches “" + _filters.Text.Trim() + "”. Take a filter away, or clear the search.", "Clear search", clear );
				return;
			}
			System.Action publish = () => OpenPublish( _kind.Value, "" );
			var what = _kind.Value == "" ? "Nothing here yet" : "No " + _rules.KindName( _kind.Value, true ).ToLowerInvariant() + " yet";
			Empty( what, "Publish yours, and everyone on this server can try it on.", "Publish", publish );
			return;
		}

		var pages = (found.Count + CardsAPage - 1) / CardsAPage;
		if ( _page >= pages ) _page = pages - 1;
		var grid = _body.AddChild<Sandbox.UI.Panel>( "ws-grid" );
		for ( int i = _page * CardsAPage; i < found.Count && i < (_page + 1) * CardsAPage; i++ ) Card( grid, found[i] );
		PicassoMotion.Stagger( grid );
		_pager.Set( _page, pages );
		_pager.SetClass( "hidden", pages <= 1 );
	}

	void ShowProfile()
	{
		var query = Query();
		query.Kind = "";
		query.WithUnlisted = _author == _workshop.Me;
		var found = _workshop.Find( query );
		var net = 0;
		foreach ( var share in found ) net += share.Score();

		var back = _body.AddChild<Sandbox.UI.Panel>( "ws-back" );
		System.Action goBack = () => ShowAuthor( "", "" );
		back.AddChild( new PicassoButton( "Go back", "ghost", goBack ) );

		var head = _body.AddChild<Sandbox.UI.Panel>( "ws-profile" );
		head.AddChild( new PicassoWorkshopAvatar( _author, _authorName, "large" ) );
		var text = head.AddChild<Sandbox.UI.Panel>( "profile-text" );
		var title = text.AddChild<Sandbox.UI.Panel>( "profile-title" );
		PicassoWorkshopAvatar.AddName( title, _author, _authorName, "profile-name" );
		text.AddChild( new Sandbox.UI.Label( found.Count + (found.Count == 1 ? " share" : " shares") + " · " + (net > 0 ? "+" : "") + net + " net votes" ) ).AddClass( "profile-totals" );
		var links = text.AddChild<Sandbox.UI.Panel>( "profile-links" );
		System.Action steam = OpenSteamProfile;
		System.Action sbox = OpenSboxProfile;
		System.Action copy = CopyProfileLink;
		var steamButton = links.AddChild( new PicassoIconButton( "person", "Steam profile", "", steam ) );
		steamButton.SetEnabled( AuthorHere(), "They aren't on this server now" );
		links.AddChild( new PicassoButton( "s&box profile", "ghost", sbox ) );
		links.AddChild( new PicassoIconButton( "copy", "Copy profile link", "", copy ) );

		if ( found.Count == 0 )
		{
			Note( _body, "Nothing published here yet." );
			return;
		}
		var left = _shown;
		foreach ( var kind in Kinds )
		{
			Sandbox.UI.Panel grid = null;
			foreach ( var share in found )
			{
				if ( share.Kind != kind ) continue;
				if ( left <= 0 )
				{
					_moreBelow = true;
					return;
				}
				if ( grid is null ) grid = Section( _rules.KindName( kind, true ), "", null );
				Card( grid, share );
				left--;
			}
		}
	}

	void OpenSteamProfile()
	{
		foreach ( var connection in Connection.All )
		{
			if ( connection.SteamId.ToString() != _author ) continue;
			Game.Overlay.ShowPlayer( connection.SteamId, "workshop" );
			return;
		}
	}

	void OpenSboxProfile() => Game.Overlay.OpenUrl( ProfileUrl + _author );

	void CopyProfileLink()
	{
		Sandbox.UI.Clipboard.SetText( ProfileUrl + _author );
		_workshop.Tell( "Copied " + ProfileUrl + _author );
	}

	bool AuthorHere()
	{
		foreach ( var connection in Connection.All )
			if ( connection.SteamId.ToString() == _author ) return true;
		return false;
	}

	// A section title (with an optional link on its right) and the grid under it
	Sandbox.UI.Panel Section( string title, string link, System.Action click )
	{
		var row = _body.AddChild<Sandbox.UI.Panel>( "ws-section-title" );
		row.AddChild( new Sandbox.UI.Label( title ) ).AddClass( "label" );
		if ( link != "" )
		{
			var see = row.AddChild( new Sandbox.UI.Label( link ) );
			see.AddClass( "see-all" );
			see.AddEventListener( "onclick", click );
		}
		return _body.AddChild<Sandbox.UI.Panel>( "ws-grid" );
	}

	/// <summary>A card for <paramref name="share"/> in <paramref name="grid"/>.</summary>
	public void Card( Sandbox.UI.Panel grid, PicassoShare share )
	{
		var picked = _preview.Showing is not null && _preview.Showing.Id == share.Id;
		grid.AddChild( new PicassoWorkshopCard( this, share, TagOf( share ), picked ) );
	}

	/// <summary>An empty state in <paramref name="parent"/>: the workshop's badge, a title, what to do, and its action.</summary>
	public void Empty( string title, string text, string action, System.Action click )
	{
		var empty = _body.AddChild<Sandbox.UI.Panel>( "picasso-empty" );
		var badge = empty.AddChild<Sandbox.UI.Panel>( "ws-badge" );
		badge.Style.Width = Sandbox.UI.Length.Pixels( 64 );
		badge.Style.Height = Sandbox.UI.Length.Pixels( 64 );
		empty.AddChild( new Sandbox.UI.Label( title ) ).AddClass( "empty-title" );
		empty.AddChild( new Sandbox.UI.Label( text ) ).AddClass( "empty-text" );
		if ( action != "" ) empty.AddChild( new PicassoButton( action, "primary", click ) );
	}

	static void Note( Sandbox.UI.Panel parent, string text ) => parent.AddChild( new Sandbox.UI.Label( text ) ).AddClass( "ws-note" );

	/// <summary>What <paramref name="share"/> is for, in words: its body part, character, weapon or cosmetic.</summary>
	public string TagOf( PicassoShare share )
	{
		if ( share.Kind == PicassoShareRules.OutfitKind ) return share.Model == _characterShown ? "This character" : _rules.NameOfPath( share.Model );
		if ( share.Target != "" ) return _apply.TargetName( share.Target );
		return share.Part;
	}

	/// <summary>Opens <paramref name="share"/>'s item page (null closes it); trying on stops when another is picked.</summary>
	public void Pick( PicassoShare share )
	{
		if ( share is null || _tryOn.Showing != share.Id ) _tryOn.End();
		_preview.ShowShare( share, false );
		ShowAgain();
	}

	/// <summary>Whether share <paramref name="id"/> is being tried on.</summary>
	public bool IsTrying( string id ) => _tryOn.Showing == id;

	/// <summary>Opens the publish wizard on <paramref name="kind"/> ("" to pick) and one of your things of it (<paramref name="choice"/>, "" for the first).</summary>
	public void OpenPublish( string kind, string choice ) => PicassoWorkshopPublish.Open( this, kind, choice );

	/// <summary>Opens <paramref name="share"/>'s menu at the mouse.</summary>
	public void ShowMenu( PicassoShare share )
	{
		var menu = PicassoContextMenu.OpenAt( this, Mouse.Position );
		var mine = share.Author == _workshop.Me;
		System.Action open = () => Pick( share );
		System.Action preview = () => Act( share, PreviewAction );
		System.Action add = () => Act( share, AddAction );
		System.Action remove = () => Act( share, RemoveAction );
		System.Action fork = () => Act( share, ForkAction );
		System.Action code = () =>
		{
			Pick( share );
			_preview.ShowShare( share, true );
		};
		System.Action profile = () => ShowAuthor( share.Author, share.AuthorName );
		menu.Add( "preview", "Open", "", true, "", open );
		menu.Add( IsTrying( share.Id ) ? "preview-off" : "preview", IsTrying( share.Id ) ? "Stop trying on" : "Try on", "", true, "", preview );
		menu.Add( "add", "Add to my character", "", true, "", add );
		menu.Add( "take-off", "Take off", "", true, "", remove );
		menu.Add( "fork", "Fork", "", true, "", fork );
		menu.Add( "code", "View code", "", true, "", code );
		menu.Add( "person", "Author profile", "", true, "", profile );
		menu.AddSeparator();
		if ( mine )
		{
			System.Action edit = () => PicassoWorkshopPublish.Edit( this, share );
			System.Action listing = () => Act( share, share.Hidden ? RepublishAction : UnpublishAction );
			System.Action delete = () => ConfirmDelete( share );
			menu.Add( "edit", "Edit name and description", "", true, "", edit );
			menu.Add( share.Hidden ? "upload" : "preview-off", share.Hidden ? "Publish again" : "Unpublish", "", true, "", listing );
			menu.Add( "delete", "Delete", "", true, "", delete );
			return;
		}
		System.Action<PicassoContextMenu> reasons = sub => AddReasons( sub, share );
		menu.AddSubmenu( "report", "Report", reasons );
	}

	/// <summary>Fills a menu with the reasons a share can be reported for.</summary>
	public void AddReasons( PicassoContextMenu menu, PicassoShare share )
	{
		foreach ( var reason in _rules.ReportReasons )
		{
			var because = reason;
			System.Action report = () => _workshop.Report( share.Id, because );
			menu.Add( "", char.ToUpperInvariant( because[0] ) + because.Substring( 1 ), "", true, "", report );
		}
	}

	/// <summary>Asks before deleting your share for good (it can't be undone).</summary>
	public void ConfirmDelete( PicassoShare share )
	{
		System.Action delete = () => Act( share, DeleteAction );
		PicassoModal.Confirm( this, "Delete “" + share.Name + "”?", "It leaves the workshop for good, with its votes. Copies players took stay theirs.", "Delete", delete );
	}

	/// <summary>
	/// Does <paramref name="action"/> with <paramref name="share"/>: preview, add, remove or fork (its item fetched first),
	/// or, for your own, unpublish, publish again or delete (the host checks it is yours).
	/// </summary>
	public void Act( PicassoShare share, string action )
	{
		if ( action == UnpublishAction ) _workshop.Unpublish( share.Id );
		if ( action == RepublishAction ) _workshop.Republish( share.Id );
		if ( action == DeleteAction )
		{
			_workshop.DeleteShare( share.Id );
			Pick( null );
		}
		if ( action == PreviewAction && IsTrying( share.Id ) )
		{
			_tryOn.End();
			_workshop.Tell( "Stopped trying on “" + share.Name + "”." );
			return;
		}
		if ( action != PreviewAction && action != AddAction && action != RemoveAction && action != ForkAction ) return;

		_acting = share;
		_action = action;
		var item = _workshop.ItemOf( share.Id );
		if ( item is not null ) Finish( share, action, item );
		else _workshop.Tell( "Fetching “" + share.Name + "”…" );
	}

	// Finishes the action waiting for its item once the host has sent it (or said there's none)
	void ActWhenHere()
	{
		var share = _acting;
		if ( _workshop.IsFetching( share.Id ) ) return;

		var item = _workshop.Fetched( share.Id );
		if ( item is null )
		{
			_acting = null;
			_workshop.Tell( "“" + share.Name + "” couldn't be fetched: it may have been taken down." );
			return;
		}
		Finish( share, _action, item );
	}

	void Finish( PicassoShare share, string action, string item )
	{
		_acting = null;
		if ( action == PreviewAction )
		{
			if ( _preview.Showing is null || _preview.Showing.Id != share.Id ) _preview.ShowShare( share, false );
			_workshop.Tell( _tryOn.Start( share, item ) );
			ShowAgain();
		}
		else if ( action == AddAction ) _workshop.Tell( PutOn( share, item ) );
		else if ( action == RemoveAction ) _workshop.Tell( Remove( share, item ) );
		else if ( action == ForkAction ) _workshop.Tell( Fork( share, item ) );
	}

	// Puts it on and keeps a copy: every copy is your own, whatever becomes of the share
	string PutOn( PicassoShare share, string item )
	{
		_tryOn.End();
		var kind = share.Kind;
		if ( kind == PicassoShareRules.OutfitKind )
		{
			var outfit = ReadOutfit( item );
			if ( outfit is null ) return "“" + share.Name + "” couldn't be read.";
			if ( _workshop.Before( share.Id ) is null ) _workshop.RememberBefore( share.Id, _outfits.Capture( "" ) );
			_outfits.Wear( outfit );
			return _outfits.KeepCopy( outfit ) ? "Wearing “" + share.Name + "”, kept in Mine." : "Wearing “" + share.Name + "” (no room to keep it in Mine).";
		}
		if ( _rules.IsEffect( kind ) )
		{
			var index = _effects.ImportEffect( item );
			if ( index < 0 ) return "“" + share.Name + "” couldn't be added to your effects (is your library full?).";
			if ( kind == PicassoShareRules.WeaponEffectKind ) return _apply.AttachEffect( index );
			var why = _effects.Wear( index );
			return why ?? "Wearing “" + share.Name + "”, kept in your effects.";
		}
		if ( kind == PicassoShareRules.SkinKind ) return _apply.WearSkin( item );
		if ( kind == PicassoShareRules.CosmeticSkinKind ) return _apply.WearCosmeticSkin( item );
		return _apply.ApplyFinish( item );
	}

	// Takes off what Add put on; the copy stays in your library
	string Remove( PicassoShare share, string item )
	{
		var kind = share.Kind;
		if ( kind == PicassoShareRules.OutfitKind )
		{
			var before = _workshop.Before( share.Id );
			if ( before is null ) return "Nothing to take off: you didn't add “" + share.Name + "” since the game started.";
			_outfits.Wear( before );
			_workshop.ForgetBefore( share.Id );
			return "Took off “" + share.Name + "”; it stays in Mine.";
		}
		if ( _rules.IsEffect( kind ) )
		{
			var index = _effects.ImportEffect( item );
			if ( kind == PicassoShareRules.WeaponEffectKind ) return _apply.DetachEffect( index );
			if ( index < 0 || !_effects.IsWorn( index ) ) return "“" + share.Name + "” isn't on you.";
			_effects.TakeOff( index );
			return "Took off “" + share.Name + "”; it stays in your effects.";
		}
		return _apply.TakeOff( kind, item );
	}

	// A copy in your library to edit, opened in its own editor
	string Fork( PicassoShare share, string item )
	{
		_tryOn.End();
		var kind = share.Kind;
		if ( kind == PicassoShareRules.SkinKind || kind == PicassoShareRules.CosmeticSkinKind )
		{
			var key = _apply.ForkSkin( item );
			if ( key == "" ) return "That skin can't be added: it's unreadable or that item has the most skins.";
			var editItem = EditItem;
			if ( editItem is null ) return "Forked “" + share.Name + "” into your skins for the " + _apply.TargetName( key ) + ".";
			editItem.Invoke( key );
			return "Forked “" + share.Name + "”: change anything, its code too.";
		}
		if ( kind == PicassoShareRules.FinishKind )
		{
			var name = _apply.ForkFinish( item );
			if ( name == "" ) return "That finish can't be added: it's unreadable or you have the most finishes.";
			var editFinish = EditFinish;
			if ( editFinish is null ) return "Forked “" + share.Name + "” into your finishes as “" + name + "”.";
			editFinish.Invoke( name );
			return "Forked “" + share.Name + "”: change anything, its code too.";
		}

		if ( kind == PicassoShareRules.OutfitKind )
		{
			var outfit = ReadOutfit( item );
			if ( outfit is null ) return "“" + share.Name + "” couldn't be read.";
			var code = Game.ActiveScene.GetSystem<PicassoAppearanceCodeSystem>();
			if ( code is null )
			{
				_outfits.KeepCopy( outfit );
				return "Forked “" + share.Name + "”: kept in Mine.";
			}
			// The code editor keeps it among your outfits when you save
			code.OpenOutfit( outfit );
			return "Forked “" + share.Name + "”: change anything, then save it as yours.";
		}
		var index = _effects.ImportEffect( item );

		if ( index < 0 ) return "“" + share.Name + "” couldn't be added to your effects (is your library full?).";
		var edit = EditEffect;
		if ( edit is null ) return "Forked “" + share.Name + "” into your effects.";
		edit.Invoke( index );
		return "Forked “" + share.Name + "” into your effects.";
	}

	static PicassoOutfit ReadOutfit( string item )
	{
		try
		{
			return Json.Deserialize<PicassoOutfit>( item );
		}
		catch ( Exception e )
		{
			Log.Warning( $"Picasso workshop: couldn't read an outfit ({item.Length} characters): {e.Message}" );
			return null;
		}
	}
}
