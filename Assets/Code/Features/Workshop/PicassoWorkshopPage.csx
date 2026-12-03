/// <summary>
/// The Workshop, laid out like the Steam Workshop in a floating window over the 3D view (<see cref="PicassoWindow"/>,
/// title "Workshop", kept in <c>picasso/workshop-window.json</c>), so your character stays in sight beside it.
/// - The window's strip: Browse and Your items at the left, the search at the right (words and filters,
///   <see cref="PicassoWorkshopFilterBar"/>; / or Ctrl+F focuses it).
/// - Browse: a kind column at the left (All, Outfits, Effects, Skins, Finishes, View models, Poses, Stickers,
///   Animations, each with how many there are, and the "Fits my character" switch); over the grid the sort tabs (Most
///   popular, Most recent, Top rated, Trending, Trending with This week / This month / All time) and the active filters;
///   on the first page with no search, a Featured strip of the three trending most; then a grid of tiles
///   (<see cref="PicassoWorkshopCard"/>: picture, title, author, stars, users), 24 a page. The footer counts them, pages
///   them and holds Publish, the primary, bottom right. Arrows move through the grid, Enter opens, Page Up/Down turn pages.
/// - Your items: the same column lists Published, Favourites, Used, Ready to publish and (while the server links
///   computers) Linked computers.
/// - A tile opens its item page in the window, one level deeper (<see cref="PicassoWorkshopPreview"/>): big live
///   preview, Wear or Use (the Steam Workshop's subscribe), Favourite, votes, rating, file info, reviews; the back arrow
///   (or Escape) returns. An author's profile opens the same way.
/// - Loading shows skeleton tiles; an empty or unreachable workshop says what to do. Answers show as toasts.
/// - Offline (<see cref="PicassoWorkshopSystem.Online"/>): the grid shows a calm offline state with a small Try again,
///   the title bar's chip says "Offline", and everything that needs the server is off with the reason; Your items and
///   everything kept stays usable. It comes back by itself, without reopening.
/// Everything you take (Wear, Use, Keep a copy) is copied into your own library, so it stays yours whatever becomes of
/// the share, and noted in Your items, Used.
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
	const string WindowPath = "picasso/workshop-window.json";
	const string GridView = "grid";
	const string MineView = "mine";
	const string ProfileView = "profile";
	const string CreatorView = "creator";
	// Your items' lists
	const string PublishedList = "published";
	const string FavouritesList = "favourites";
	const string UsedList = "used";
	const string ReadyList = "ready";
	const string ComputersList = "computers";
	const string ProfileUrl = "https://sbox.game/u/";
	// Tiles a page shows; Your items and profiles add this many each time you scroll near their end
	const int CardsAPage = 24;
	// Pixels from a list's end where the next tiles load
	const float LoadNearEnd = 200f;
	// The Featured strip: this many tiles, shown once a kind has at least FeaturedLeast shares
	const int FeaturedCount = 3;
	const int FeaturedLeast = 8;

	PicassoWorkshopSystem _workshop;
	PicassoOutfitSystem _outfits;
	PicassoEffectsSystem _effects;
	PicassoWorkshopApply _apply;
	PicassoShareRules _rules;
	PicassoWorkshopTryOn _tryOn;
	PicassoWorkshopMine _mine;
	PicassoWindow _window;
	PicassoSegmented _tabs;
	// The creator page (Creator stats)
	PicassoWorkshopCreator _creator;
	PicassoWorkshopFilterBar _filters;
	PicassoCharacterWatch _watch;
	PicassoViewModelSystem _viewModels;
	int _watchShown = -1;
	// The kind picked in the column: "" (all) or a group (GroupOf)
	string _group = "";
	// Your items' list picked in the column
	string _list = PublishedList;
	// The order (PicassoShareRules: Popular, Newest, Rated, Trending) and Trending's span ("week", "month", "all")
	string _order = PicassoShareRules.Popular;
	string _period = "week";
	PicassoSegmented _sorts;
	PicassoSegmented _periods;
	PicassoPager _pager;
	PicassoWorkshopPreview _preview;
	Sandbox.UI.Panel _browse;
	Sandbox.UI.Panel _side;
	Sandbox.UI.Panel _content;
	Sandbox.UI.Panel _head;
	Sandbox.UI.Panel _body;
	Sandbox.UI.Panel _foot;
	Sandbox.UI.Label _count;
	PicassoButton _publish;
	// What the offline state showed: online, checking, may try again, or waiting for the back-off
	string _reachShown = "";
	int _pendingShown = -1;
	int _linkingShown = -1;
	// The other workshop this server names, once asked about in this window
	string _consentAsked = "";
	List<PicassoWorkshopCard> _cards = new List<PicassoWorkshopCard>();
	// The title bar's server chip as shown
	string _chipShown;
	// Each share's score as last shown (the item page counts from it to the new one), and the tiles' 3D previews kept
	// across rebuilds (by share and model)
	Dictionary<string, int> _scores = new Dictionary<string, int>();
	PicassoTurntableShelf _turntables = new PicassoTurntableShelf();
	// The tiles' made pictures (skins on their item), rendered once and kept on disk
	PicassoWorkshopStills _stills;

	string _view = GridView;
	string _author = "";
	string _authorName = "";
	string _authorRole = "";
	int _page;
	int _cursor = -1;
	int _shown = CardsAPage;
	int _versionShown = -1;
	int _filtersShown = -1;
	int _answersShown;
	bool _loadingShown;
	string _errorShown = "";
	bool _moreBelow;
	string _characterShown = "";
	// A share asked for by id (an inbox notice) that isn't in the listing yet
	string _opening = "";
	// A share whose item is on the way, and what to do with it then
	PicassoShare _acting;
	string _action = "";
	PicassoProfanity _profanity;

	/// <summary>Opens the code editor on effect <paramref name="index"/> of your effects (set by the menu); null leaves forks in your effects with a note.</summary>
	public System.Action<int> EditEffect { get; set; }

	/// <summary>Opens the skins of a weapon or cosmetic (its key) in Weapons (set by the menu); null leaves forks in your skins with a note.</summary>
	public System.Action<string> EditItem { get; set; }

	/// <summary>Opens the finish editor on a finish (its name) in Weapons (set by the menu); null leaves forks in your finishes with a note.</summary>
	public System.Action<string> EditFinish { get; set; }

	/// <summary>Keys over the window (the menu offers them): arrows move in the grid, Enter opens, Page Up/Down turn pages, Ctrl+F or / search.</summary>
	public PicassoWorldInput World { get; set; } = new PicassoWorldInput();

	public PicassoWorkshopPage( Scene scene )
	{
		_workshop = scene.GetSystem<PicassoWorkshopSystem>();
		_outfits = scene.GetSystem<PicassoOutfitSystem>();
		_effects = scene.GetSystem<PicassoEffectsSystem>();
		_apply = _workshop.Apply;
		_rules = _workshop.Rules;
		_tryOn = new PicassoWorkshopTryOn( _effects, _apply );
		_creator = new PicassoWorkshopCreator( this, _workshop );
		_stills = new PicassoWorkshopStills( _workshop, scene );
		System.Func<string> mine = MyModel;
		_stills.MyModel = mine;
		_watch = scene.GetSystem<PicassoCharacterWatch>();
		_viewModels = scene.GetSystem<PicassoViewModelSystem>();
		_answersShown = _workshop.Answers;
		StyleSheet.Load( ControlsStyleSheet );
		StyleSheet.Load( StyleSheetPath );
		AddClass( "picasso-workshop-host" );
		System.Action<PicassoKey> key = OnKey;
		World.Key = key;

		_window = AddChild( new PicassoWindow( "Workshop", WindowPath, 880f, 560f, 1200f, 820f, true ) );
		_window.AddClass( "picasso-workshop-window" );
		System.Action fold = () => PicassoMenuSection.Fold( this );
		_window.AddClose( fold );

		// The strip: Browse and Your items at the left, the search last (pushed right)
		_tabs = _window.Strip.AddChild( new PicassoSegmented() );
		_tabs.AddClass( "ws-tabs" );
		_tabs.Add( GridView, "Browse", "", "Everything published: try it on, use it, rate it" );
		_tabs.Add( MineView, "Your items", "", "What you published, your favourites, what you used and your things to publish" );
		_tabs.Add( CreatorView, "Creator stats", "", "How your items do: uses, favourites and where they're worn, over 30 or 90 days" );
		_tabs.Set( GridView, false );
		System.Action<string> tab = ShowView;
		_tabs.Changed = tab;
		_filters = _window.Strip.AddChild( new PicassoWorkshopFilterBar( _workshop ) );
		_filters.AddClass( "ws-search" );

		var root = _window.Body;
		// Edge to edge: the kind column's hairline runs the window's height; the parts pad themselves (16)
		root.AddClass( "flush" );
		root.AddClass( "picasso-workshop" );
		_browse = root.AddChild<Sandbox.UI.Panel>( "ws-browse" );
		_side = _browse.AddChild<Sandbox.UI.Panel>( "ws-side picasso-scroll" );
		_content = _browse.AddChild<Sandbox.UI.Panel>( "ws-content" );
		_head = _content.AddChild<Sandbox.UI.Panel>( "ws-head" );
		_sorts = _head.AddChild( new PicassoSegmented() );
		_sorts.AddClass( "ws-sorts" );
		_sorts.Add( PicassoShareRules.Popular, "Most popular", "", "Used by the most players" );
		_sorts.Add( PicassoShareRules.Newest, "Most recent", "", "Newest first" );
		_sorts.Add( PicassoShareRules.Rated, "Top rated", "", "The best review stars, weighed by how many reviewed it" );
		_sorts.Add( PicassoShareRules.Trending, "Trending", "", "The most votes and uses lately" );
		var keptOrder = PicassoUiMemory.Get( "workshop/order", PicassoShareRules.Popular );
		_order = keptOrder == PicassoShareRules.Newest || keptOrder == PicassoShareRules.Rated || keptOrder == PicassoShareRules.Trending ? keptOrder : PicassoShareRules.Popular;
		_sorts.Set( _order, false );
		System.Action<string> sorted = SetOrder;
		_sorts.Changed = sorted;
		_head.AddChild<Sandbox.UI.Panel>( "ws-spacer" );
		_periods = _head.AddChild( new PicassoSegmented() );
		_periods.AddClass( "ws-periods" );
		_periods.Add( "week", "This week", "", "Published in the last 7 days" );
		_periods.Add( "month", "This month", "", "Published in the last 30 days" );
		_periods.Add( "all", "All time", "", "Published at any time" );
		var keptPeriod = PicassoUiMemory.Get( "workshop/period", "week" );
		_period = keptPeriod == "month" || keptPeriod == "all" ? keptPeriod : "week";
		_periods.Set( _period, false );
		System.Action<string> period = p =>
		{
			_period = p;
			PicassoUiMemory.Set( "workshop/period", p );
			TurnTo( 0 );
		};
		_periods.Changed = period;
		// The active filters sit over the grid
		_filters.Chips.Parent = _content;
		_body = _content.AddChild<Sandbox.UI.Panel>( "ws-body picasso-scroll" );

		var keptGroup = PicassoUiMemory.Get( "workshop/group", "" );
		_group = GroupIndex( keptGroup ) >= 0 ? keptGroup : "";
		var keptList = PicassoUiMemory.Get( "workshop/mine", PublishedList );
		_list = keptList == FavouritesList || keptList == UsedList || keptList == ReadyList ? keptList : PublishedList;
		_mine = new PicassoWorkshopMine( this, _workshop, _outfits, _effects );

		// The footer: how many and which, the pager, then Publish (the primary, bottom right)
		_foot = _window.Footer.AddChild<Sandbox.UI.Panel>( "ws-foot" );
		_count = _foot.AddChild( new Sandbox.UI.Label( "" ) );
		_count.AddClass( "ws-count" );
		_pager = _foot.AddChild( new PicassoPager() );
		System.Action<int> turn = TurnTo;
		_pager.Changed = turn;
		_foot.AddChild<Sandbox.UI.Panel>( "ws-spacer" );
		System.Action publish = () => OpenPublish( "", "" );
		_publish = _foot.AddChild( new PicassoButton( "Publish", "primary", publish ) );

		_preview = root.AddChild( new PicassoWorkshopPreview( this, _workshop ) );
		_window.Footer.AddChild( _preview.Foot );
		// The list page you left
		_page = PicassoUiMemory.GetNumber( "workshop/page", 0 );
		_workshop.Refresh();
		ShowAgain();
	}

	/// <summary>Orders Browse by <paramref name="order"/> (<see cref="PicassoShareRules"/>: Popular, Newest, Rated, Trending), as its sort tabs do.</summary>
	public void SetOrder( string order )
	{
		if ( order == _order ) return;
		_sorts.Set( order, false );
		_order = order;
		PicassoUiMemory.Set( "workshop/order", order );
		TurnTo( 0 );
	}

	/// <summary>How many kind groups the column offers, All included.</summary>
	public const int GroupCount = 10;

	/// <summary>The kind group at <paramref name="i"/> in the column ("" is All).</summary>
	public static string GroupAt( int i )
	{
		switch ( i )
		{
			case 1: return "outfits";
			case 2: return "effects";
			case 3: return "skins";
			case 4: return "finishes";
			case 5: return "viewmodels";
			case 6: return "poses";
			case 7: return "stickers";
			case 8: return "animations";
			case 9: return "eyes";
		}
		return "";
	}

	// Where group <paramref name="group"/> is in the column; -1 for none
	static int GroupIndex( string group )
	{
		for ( int i = 0; i < GroupCount; i++ )
			if ( GroupAt( i ) == group ) return i;
		return -1;
	}

	// A group's name in the column, and its hint
	static string GroupName( string group )
	{
		if ( group == "" ) return "All";
		if ( group == "viewmodels" ) return "View models";
		return char.ToUpperInvariant( group[0] ) + group.Substring( 1 );
	}

	static string GroupHint( string group )
	{
		switch ( group )
		{
			case "outfits": return "Whole looks for a character";
			case "effects": return "Effects for your body and for weapons";
			case "skins": return "Weapon and cosmetic skins";
			case "finishes": return "Weapon finishes";
			case "viewmodels": return "First-person arms skins and effects";
			case "poses": return "Poses made joint by joint, with their props";
			case "stickers": return "Sticker designs to place on anything";
			case "animations": return "Animations for your character";
			case "eyes": return "Eye colours and patterns for your look";
		}
		return "Everything";
	}

	/// <summary>Opens your linked computers (Your items).</summary>
	public void OpenDevices()
	{
		_workshop.CloudDevicesRefresh();
		ShowList( ComputersList );
	}

	// Your eyes as they were before you wore a shared pair, by share (Remove puts them back)
	Dictionary<string, string> _eyesBefore = new Dictionary<string, string>();

	/// <summary>How many kinds the workshop keeps.</summary>
	public const int KindCount = 12;

	/// <summary>The kind at <paramref name="i"/>, in the order they're offered.</summary>
	public static string KindAt( int i )
	{
		switch ( i )
		{
			case 0: return "outfit";
			case 1: return "effect";
			case 2: return "skin";
			case 3: return "cosmetic-skin";
			case 4: return "weapon-effect";
			case 5: return "finish";
			case 6: return "viewmodel";
			case 7: return "viewmodel-effect";
			case 8: return "pose";
			case 9: return "sticker";
			case 10: return "animation";
			case 11: return "eyes";
		}
		return "";
	}

	/// <summary>The creator page (Creator stats: probes read its range and item).</summary>
	public PicassoWorkshopCreator Creator => _creator;

	/// <summary>The last 30 days of uses of your share <paramref name="share"/> for its tile's sparkline; null for none (not yours, no stats).</summary>
	public int[] Spark( PicassoShare share ) => share is null || share.Author != _workshop.Me || share.Author == "" ? null : _creator.Spark( share.Id );

	/// <summary>The window takes the mouse over all of it.</summary>
	public Sandbox.UI.Panel MouseOwner => _window;

	/// <summary>The floating window (probes move and size it).</summary>
	public PicassoWindow Window => _window;

	/// <summary>The workshop it shows.</summary>
	public PicassoWorkshopSystem Workshop => _workshop;

	/// <summary>
	/// The courtesy word check every text field here uses (made once per window): it lets through the words workshop
	/// staff allowed (Tick keeps that current).
	/// </summary>
	public PicassoProfanity Profanity
	{
		get
		{
			if ( _profanity is null )
			{
				_profanity = _workshop.NewProfanity();
				_allowShown = _workshop.CloudAllowVersion;
			}
			return _profanity;
		}
	}

	int _allowShown = -1;

	/// <summary>The courtesy link check for what is published from here (the workshop's one, made on first use).</summary>
	public PicassoLinks Links => _workshop.Links;

	/// <summary>How far (pixels) the camera moves your character from the middle of a <paramref name="width"/> screen, to stand beside the window.</summary>
	public float CharacterShift( float from, float width ) => _window.CharacterShift( from, width );

	/// <summary>Go back: closes the search's suggestions or filters, the item page, or a profile; false when none was open (the window closes).</summary>
	public bool Back()
	{
		if ( _filters.Dismiss() ) return true;
		if ( _preview.Showing is not null )
		{
			Pick( null );
			return true;
		}
		if ( _view == CreatorView && _creator.Item != "" )
		{
			_creator.ShowItem( "" );
			return true;
		}
		if ( _view != ProfileView ) return false;
		ShowView( GridView );
		return true;
	}

	/// <summary>Opens share <paramref name="id"/>'s page (an inbox notice); asks the workshop for it when it isn't listed, and says so when it's gone.</summary>
	public void OpenShare( string id )
	{
		if ( string.IsNullOrEmpty( id ) ) return;
		var share = _workshop.Share( id );
		if ( share is not null )
		{
			_opening = "";
			Pick( share );
			return;
		}
		_opening = id;
		_workshop.RequestShare( id );
	}

	public override void OnDeleted()
	{
		base.OnDeleted();
		// Nothing tried on outlives the window; the kept previews go with it
		_tryOn.End();
		_turntables.Clear();
		_stills.Destroy();
		PicassoWorkshopCard.ReleasePosePictures( null );
	}

	/// <summary>
	/// The score last shown for share <paramref name="id"/> (<paramref name="now"/> the first time), and
	/// <paramref name="now"/> remembered as shown: a page made again counts from the old score to the new.
	/// </summary>
	public float ScoreShown( string id, int now )
	{
		var before = _scores.ContainsKey( id ) ? _scores[id] : now;
		_scores[id] = now;
		return before;
	}

	/// <summary>
	/// The 3D preview for <paramref name="share"/>'s tile (<see cref="PicassoWorkshopApply.PreviewModel"/>), kept across
	/// rebuilds; null when it has no model this game knows or the model doesn't load.
	/// </summary>
	public PicassoTurntable Turntable( PicassoShare share ) => _stills.Makes( share ) ? null : _turntables.Take( share.Id, _apply.PreviewModel( share ) );

	/// <summary>The made pictures of shares (skins on their item) the tiles and the item page show.</summary>
	public PicassoWorkshopStills Stills => _stills;

	void OnKey( PicassoKey key )
	{
		var button = key.Button;
		if ( (button == "f" && key.Ctrl) || button == "/" )
		{
			if ( _view != GridView ) ShowView( GridView );
			_filters.FocusSearch();
			key.Used = true;
			return;
		}
		if ( _preview.Showing is not null || key.Ctrl || key.Alt ) return;
		if ( button == "pageup" || button == "pagedown" )
		{
			key.Used = _pager.Key( button == "pageup" ? "left" : "right" );
			return;
		}
		if ( button == "enter" && _cursor >= 0 && _cursor < _cards.Count )
		{
			Pick( _cards[_cursor].Share );
			key.Used = true;
			return;
		}
		var step = button == "left" ? -1 : button == "right" ? 1 : button == "up" ? -Columns() : button == "down" ? Columns() : 0;
		if ( step == 0 || _cards.Count == 0 ) return;
		key.Used = true;
		MoveCursor( _cursor < 0 ? 0 : Math.Clamp( _cursor + step, 0, _cards.Count - 1 ) );
	}

	// Tiles in the grid's first row: as many as share the first tile's top
	int Columns()
	{
		if ( _cards.Count == 0 ) return 1;
		var top = _cards[0].Box.Rect.Top;
		var columns = 0;
		while ( columns < _cards.Count && MathF.Abs( _cards[columns].Box.Rect.Top - top ) < 2f ) columns++;
		return Math.Max( columns, 1 );
	}

	void MoveCursor( int index )
	{
		if ( _cursor >= 0 && _cursor < _cards.Count ) _cards[_cursor].SetClass( "cursor", false );
		_cursor = index;
		if ( _cursor < 0 || _cursor >= _cards.Count ) return;
		var card = _cards[_cursor];
		card.SetClass( "cursor", true );
		// Kept in sight in the scrolled list
		var scale = MathF.Max( _body.ScaleToScreen, 0.01f );
		var top = (card.Box.Rect.Top - _body.Box.Rect.Top) / scale + _body.ScrollOffset.y;
		var bottom = top + card.Box.Rect.Height / scale;
		var height = _body.Box.Rect.Height / scale;
		if ( top < _body.ScrollOffset.y ) _body.ScrollOffset = new Vector2( 0f, top );
		else if ( bottom > _body.ScrollOffset.y + height ) _body.ScrollOffset = new Vector2( 0f, bottom - height );
	}

	/// <summary>Shows Browse ("grid") or Your items ("mine"), as the strip's tabs do.</summary>
	public void ShowView( string view )
	{
		_view = view;
		if ( view != ProfileView ) _author = "";
		_shown = CardsAPage;
		if ( _preview.Showing is not null ) Pick( null );
		ShowAgain();
		_body.ScrollOffset = Vector2.Zero;
	}

	/// <summary>Shows one of Your items' lists: "published", "favourites", "used", "ready" (or "computers").</summary>
	public void ShowList( string list )
	{
		_list = list;
		if ( list != ComputersList ) PicassoUiMemory.Set( "workshop/mine", list );
		ShowView( MineView );
	}

	/// <summary>Shows Browse's kind group <paramref name="group"/> ("" for All; <see cref="GroupAt"/>), as the kind column does.</summary>
	public void ShowGroup( string group )
	{
		_group = group;
		PicassoUiMemory.Set( "workshop/group", group );
		if ( _view != GridView ) _view = GridView;
		TurnTo( 0 );
	}

	void TurnTo( int page )
	{
		_page = page;
		PicassoUiMemory.SetNumber( "workshop/page", page );
		ShowAgain();
		_body.ScrollOffset = Vector2.Zero;
	}

	/// <summary>Shows <paramref name="author"/>'s profile (a Steam id, as text); "" goes back to the grid.</summary>
	public void ShowAuthor( string author, string name, string role )
	{
		_author = author;
		_authorName = name;
		_authorRole = role ?? "";
		ShowView( author == "" ? GridView : ProfileView );
	}

	public override void Tick()
	{
		base.Tick();
		var character = _outfits.Character;
		var watched = _watch is null ? 0 : _watch.Version;
		if ( watched != _watchShown )
		{
			_watchShown = watched;
			_versionShown = -1;
		}
		if ( _workshop.Version != _versionShown || _filters.Changes != _filtersShown || character != _characterShown
			|| _workshop.Loading != _loadingShown || _workshop.ListingError != _errorShown || MyArms() != _armsShown )
		{
			if ( _filters.Changes != _filtersShown )
			{
				_page = 0;
				// Typing a search goes to Browse
				if ( _view != GridView && _filters.Text.Trim() != "" ) _view = GridView;
			}
			ShowAgain();
		}
		var linking = _workshop.CloudLinking ? 1 : 0;
		if ( _workshop.CloudPendingDevices != _pendingShown || linking != _linkingShown )
		{
			_pendingShown = _workshop.CloudPendingDevices;
			_linkingShown = linking;
			// With device linking off the server lets a new computer in at once: nothing to approve, so no Linked computers
			if ( linking == 0 && _list == ComputersList ) _list = PublishedList;
			if ( _view == MineView ) ShowAgain();
		}
		if ( _workshop.Answers != _answersShown )
		{
			_answersShown = _workshop.Answers;
			Toast( _workshop.Answer );
		}
		// Which workshop this is, when it isn't the official one; "Offline" while its server doesn't answer
		var chip = _workshop.Online ? _workshop.ServerChip() : "Offline";
		if ( chip != _chipShown )
		{
			_chipShown = chip;
			var cloud = _workshop.Cloud;
			if ( !_workshop.Online ) _window.SetChip( chip, true, _workshop.OfflineReason + ": it comes back by itself" );
			else _window.SetChip( chip, cloud is not null, cloud is null
				? "This server keeps its own workshop: shares, votes and copies stay on this server"
				: "Not the official workshop: shares and votes go to " + cloud.Url );
		}
		// Offline or back, a check on its way, Try again allowed again: what needs the server follows
		var reach = ReachShown();
		if ( reach != _reachShown ) ShowAgain();
		var consent = _workshop.CloudConsentHost;
		if ( consent != "" && consent != _consentAsked ) AskConsent( consent );
		// The words staff allowed came again: the word check every field here holds lets them through
		if ( _profanity is not null && _allowShown != _workshop.CloudAllowVersion )
		{
			_allowShown = _workshop.CloudAllowVersion;
			_profanity.Allow( _workshop.CloudAllow );
		}
		// An outfit tried on ends once you switch character
		_tryOn.Follow();
		if ( _acting is not null ) ActWhenHere();
		if ( _opening != "" ) OpenWhenHere();

		// Your items and profiles load more tiles near their end
		var height = _body.Box.Rect.Height;
		if ( _view != GridView && _moreBelow && _body.ScrollSize.y > height && _body.ScrollOffset.y + height >= _body.ScrollSize.y - LoadNearEnd )
		{
			_shown += CardsAPage;
			ShowAgain();
		}
		FitCards();
		_stills.Step();
		if ( _view == CreatorView ) _creator.Tick();
	}

	// The tiles share the body's width evenly, so no strip is left empty on the right: as many columns of at least
	// CardWidth as fit, each widened to fill. Walks body, grids (or sections holding grids) and tiles without allocating,
	// and only restyles when the width or the number of tiles changes. Featured tiles size themselves.
	const float CardWidth = 200f;
	const float CardGap = 16f;
	float _fitWidth;
	int _fitCount;
	Sandbox.UI.Panel _fitFirst;

	void FitCards()
	{
		// The body's stable scroll bar gutter (4px bar, 5px with its edge) is inside its inner box
		var inner = _body.Box.RectInner.Width * _body.ScaleFromScreen - 5f;
		if ( inner <= 0f ) return;
		var columns = Math.Max( 1, (int)((inner + CardGap) / (CardWidth + CardGap)) );
		var width = MathF.Floor( (inner - CardGap * (columns - 1)) / columns );
		var count = CountCards( _body, 0 );
		// A rebuilt grid has new tile panels even when it holds as many
		var first = FirstCard( _body, 0 );
		if ( width == _fitWidth && count == _fitCount && first == _fitFirst ) return;
		_fitWidth = width;
		_fitCount = count;
		_fitFirst = first;
		// A tile's 1px hairline sits outside its width, so the width set leaves room for it
		SizeCards( _body, 0, width - 2f );
	}

	static bool IsGridCard( Sandbox.UI.Panel panel ) => panel.HasClass( "ws-card" ) && !panel.HasClass( "featured" );

	static Sandbox.UI.Panel FirstCard( Sandbox.UI.Panel at, int depth )
	{
		for ( int i = 0; i < at.ChildrenCount; i++ )
		{
			var child = at.GetChild( i, false );
			if ( IsGridCard( child ) ) return child;
			if ( depth < 2 )
			{
				var found = FirstCard( child, depth + 1 );
				if ( found is not null ) return found;
			}
		}
		return null;
	}

	static int CountCards( Sandbox.UI.Panel at, int depth )
	{
		var count = 0;
		for ( int i = 0; i < at.ChildrenCount; i++ )
		{
			var child = at.GetChild( i, false );
			if ( IsGridCard( child ) ) count++;
			else if ( depth < 2 ) count += CountCards( child, depth + 1 );
		}
		return count;
	}

	static void SizeCards( Sandbox.UI.Panel at, int depth, float width )
	{
		for ( int i = 0; i < at.ChildrenCount; i++ )
		{
			var child = at.GetChild( i, false );
			if ( IsGridCard( child ) ) child.Style.Width = Sandbox.UI.Length.Pixels( width );
			else if ( depth < 2 ) SizeCards( child, depth + 1, width );
		}
	}

	// Once: this server names another workshop; your Steam ID goes there only if you allow it
	void AskConsent( string host )
	{
		_consentAsked = host;
		var modal = PicassoModal.Open( this, "m", "Another workshop", host );
		modal.Layer.ScrimCloses = false;
		modal.AddClass( "confirm" );
		modal.Body.AddChild( new Sandbox.UI.Label( "This server uses another workshop: " + host + ". Send your Steam ID to it?" ) ).AddClass( "modal-text" );
		System.Action official = () =>
		{
			_workshop.AnswerCloudConsent( false );
			modal.Close();
		};
		System.Action allow = () =>
		{
			_workshop.AnswerCloudConsent( true );
			modal.Close();
		};
		modal.AddAction( "Use the official workshop", "secondary", official );
		modal.AddAction( "Allow", "primary", allow );
	}

	void OpenWhenHere()
	{
		var share = _workshop.Share( _opening );
		if ( share is not null )
		{
			_opening = "";
			Pick( share );
			return;
		}
		if ( !_workshop.ShareMissing( _opening ) && _workshop.IsAsking( _opening ) ) return;
		var missing = _workshop.ShareMissing( _opening );
		_opening = "";
		// Not asked (offline, or the download gate said no): that was said already
		if ( missing ) Toast( "That share isn't in the workshop any more." );
	}

	// The offline state as shown: "on", or offline and checking, able to try again, or waiting
	string ReachShown()
	{
		if ( _workshop.Online ) return "on";
		return _workshop.CheckingOnline ? "checking" : _workshop.CanTryAgain ? "can" : "wait";
	}

	// The grid while the workshop server doesn't answer: a calm state, a small Try again, Your items still there
	void ShowOffline()
	{
		_count.Text = "Offline";
		var empty = _body.AddChild<Sandbox.UI.Panel>( "picasso-empty" );
		empty.AddClass( "ws-offline" );
		empty.AddChild<Sandbox.UI.Panel>( "ws-badge" );
		empty.AddChild( new Sandbox.UI.Label( "The workshop is offline" ) ).AddClass( "empty-title" );
		empty.AddChild( new Sandbox.UI.Label( "The Picasso workshop server isn't answering right now. Everything you kept still works, and this comes back by itself." ) ).AddClass( "empty-text" );
		var actions = empty.AddChild<Sandbox.UI.Panel>( "ws-offline-actions" );
		var checking = _workshop.CheckingOnline;
		System.Action again = _workshop.TryAgain;
		var retry = actions.AddChild( new PicassoButton( checking ? "Checking…" : "Try again", "secondary", again ) );
		retry.SetEnabled( _workshop.CanTryAgain, checking ? "Checking whether it's back" : "Checked a moment ago: it checks again by itself" );
		System.Action mine = () => ShowView( MineView );
		actions.AddChild( new PicassoButton( "Your items", "ghost", mine ) );
	}

	/// <summary>Whether <paramref name="message"/> (an action's or the workshop's answer) says it worked.</summary>
	public static bool IsGood( string message )
	{
		if ( string.IsNullOrEmpty( message ) ) return false;
		foreach ( var good in new string[] { "Published", "Saved", "Wearing", "Using", "Holding", "Playing", "Took off", "Forked", "Copied", "Deleted", "Unpublished", "Thanks", "Trying", "Kept", "Stopped", "Showing", "Voted", "Review", "Your review" } )
			if ( message.StartsWith( good ) ) return true;
		return message.IndexOf( "” is in your" ) >= 0 || message.IndexOf( "” is on your" ) >= 0 || PicassoWorkshopPublish.Succeeded( message );
	}

	// A toast for what the workshop or an action said: green for what worked, red for what didn't
	void Toast( string message )
	{
		if ( string.IsNullOrEmpty( message ) ) return;
		var kind = message.EndsWith( "…" ) || message.StartsWith( PicassoCloudReach.Reason ) ? "info" : "error";
		if ( IsGood( message ) ) kind = "ok";
		PicassoToasts.Show( this, message, kind, "", null );
	}

	/// <summary>Everything shown, again, keeping where the list was scrolled.</summary>
	public void ShowAgain()
	{
		_versionShown = _workshop.Version;
		_filtersShown = _filters.Changes;
		_characterShown = _outfits.Character;
		_loadingShown = _workshop.Loading;
		_errorShown = _workshop.ListingError;
		_reachShown = ReachShown();
		_publish.SetEnabled( _workshop.Online, _workshop.OfflineReason );
		_armsShown = MyArms();

		var sharing = _preview.Showing is not null;
		_browse.SetClass( "hidden", sharing );
		_foot.SetClass( "hidden", sharing );
		_preview.Foot.SetClass( "hidden", !sharing );
		_window.Strip.SetClass( "ws-hide", sharing );
		var grid = _view == GridView;
		_tabs.Set( _view == MineView || _view == CreatorView ? _view : GridView, false );
		_head.SetClass( "hidden", !grid );
		_periods.SetClass( "hidden", _order != PicassoShareRules.Trending );
		_filters.Chips.SetClass( "off", !grid );
		_side.SetClass( "hidden", _view == ProfileView || _view == CreatorView );
		var scroll = _body.ScrollOffset;
		_turntables.Hold();
		_stills.Hold();
		// Items the last showing didn't read may go (a few recent ones stay): the tiles below read what they show
		_workshop.SweepItems();
		_body.DeleteChildren( true );
		_side.DeleteChildren( true );
		_cards.Clear();
		var cursor = _cursor;
		_cursor = -1;
		_moreBelow = false;
		_count.Text = "";
		_pager.Set( 0, 1 );
		_pager.SetClass( "hidden", true );

		if ( _view == CreatorView ) _creator.Build( _body );
		else if ( _view == ProfileView ) ShowProfile();
		else if ( _view == MineView ) ShowMine();
		else if ( !_workshop.Online )
		{
			KindColumn( null );
			ShowOffline();
		}
		else if ( _workshop.Loading )
		{
			KindColumn( null );
			Skeletons();
		}
		else if ( _workshop.ListingError != "" && _workshop.Find( new PicassoShareQuery() ).Count == 0 )
		{
			KindColumn( null );
			System.Action retry = _workshop.Refresh;
			var code = _workshop.CloudDeviceCode;
			Empty( "Couldn't load the workshop", _workshop.ListingError + (code == "" ? "" : " This computer's code: " + code + "."), "Try again", retry );
		}
		else ShowShares();
		_body.ScrollOffset = scroll;
		if ( cursor >= 0 && _cards.Count > 0 ) MoveCursor( Math.Min( cursor, _cards.Count - 1 ) );
		_turntables.Sweep();
		_stills.Sweep();
		// Pose pictures of shares no longer shown (the old tiles are gone) are freed; the open item page keeps its own
		var shown = new HashSet<string>();
		foreach ( var card in _cards ) shown.Add( card.Share.Id );
		foreach ( var id in _featuredShown ) shown.Add( id );
		if ( _preview.Showing is not null ) shown.Add( _preview.Showing.Id );
		PicassoWorkshopCard.ReleasePosePictures( shown );
	}

	// The featured tiles' shares as last shown (their pose pictures are kept)
	List<string> _featuredShown = new List<string>();

	// Browse's column: every kind group with how many of it the search finds (null: no counts yet), the one picked
	// marked; then the "Fits my character" switch
	void KindColumn( int[] counts )
	{
		_side.AddChild( new Sandbox.UI.Label( "Kind" ) ).AddClass( "side-heading" );
		for ( int i = 0; i < GroupCount; i++ )
		{
			var group = GroupAt( i );
			System.Action pick = () => ShowGroup( group );
			SideRow( GroupName( group ), counts is null ? "" : counts[i].ToString(), GroupHint( group ), group == _group, pick );
		}
		_side.AddChild<Sandbox.UI.Panel>( "side-divider" );
		var fits = _side.AddChild<Sandbox.UI.Panel>( "side-switch" );
		fits.AddChild( new Sandbox.UI.Label( "Fits my character" ) ).AddClass( "side-label" );
		var toggle = fits.AddChild( new PicassoToggle() );
		toggle.Default = true;
		toggle.Set( _filters.FitsMine, false );
		System.Action<bool> changed = _filters.SetFits;
		toggle.Changed = changed;
		fits.Tooltip = "Only what fits the character and the arms you play now";
	}

	// One row of the column: a name, a count at its right, picked or not
	void SideRow( string name, string count, string hint, bool picked, System.Action pick )
	{
		var row = _side.AddChild<Sandbox.UI.Panel>( "side-row" );
		row.SetClass( "on", picked );
		PicassoText.Clip( row.AddChild( new Sandbox.UI.Label( name ) ) ).AddClass( "side-label" );
		if ( count != "" ) row.AddChild( new Sandbox.UI.Label( count ) ).AddClass( "side-count" );
		row.Tooltip = hint;
		row.AddEventListener( "onclick", pick );
	}

	bool Searching() => _filters.Text.Trim() != "";

	// The search's filters and the order, the profile's author, with "this", "held" and "worn" made real
	PicassoShareQuery Query()
	{
		var query = new PicassoShareQuery();
		_filters.Fill( query );
		query.Order = _order;
		query.Author = _view == ProfileView ? _author : query.Author;
		if ( _view == GridView && _filters.FitsMine )
		{
			query.ForModel = MyModel();
			query.ForArms = MyArms();
		}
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
		// Trending this week or this month: published in that span (the later of it and the search's own)
		var period = _view == GridView && _order == PicassoShareRules.Trending ? _rules.SpanSeconds( _period ) : 0;
		if ( period > 0 ) query.Since = Math.Max( query.Since, System.DateTime.UtcNow.Ticks - _rules.Ticks( period ) );
		return query;
	}

	/// <summary>The character model you play now ("" before you have a body).</summary>
	public string MyModel() => _watch is not null ? _watch.Character ?? "" : _characterShown;

	string _armsShown = "";

	/// <summary>The first-person arms model in view ("" while none is: view model shares then aren't filtered).</summary>
	public string MyArms()
	{
		var viewModels = _viewModels;
		return viewModels is null ? "" : viewModels.ArmsModel ?? "";
	}

	/// <summary>"" when you can try on or wear <paramref name="share"/> on the character you play, else why not ("Made for …: switch to it to wear this").</summary>
	public string WhyNotFor( PicassoShare share )
	{
		// A pose whose games aren't mounted here: nothing to try on or use (known once its item is here)
		if ( share.Kind == PicassoShareRules.PoseKind )
		{
			var item = _workshop.Fetched( share.Id );
			if ( item is null ) return "";
			var missing = Game.ActiveScene.GetSystem<PicassoPoseSystem>().MissingMounts( item );
			return missing.Count == 0 ? "" : "You need these games mounted to use this pose";
		}
		if ( share.Kind == PicassoShareRules.AnimationKind ) return _workshop.AnimationHooks.Missing;
		if ( share.Kind != PicassoShareRules.OutfitKind ) return "";
		return PicassoCharacterBinding.Why( share.Model, MyModel() );
	}

	/// <summary>The kind group a share falls under: "outfits", "effects", "skins", "finishes", "viewmodels", "poses", "stickers" or "animations".</summary>
	public static string GroupOf( string kind )
	{
		if ( kind == PicassoShareRules.OutfitKind ) return "outfits";
		if ( kind == PicassoShareRules.EffectKind || kind == PicassoShareRules.WeaponEffectKind ) return "effects";
		if ( kind == PicassoShareRules.SkinKind || kind == PicassoShareRules.CosmeticSkinKind ) return "skins";
		if ( kind == PicassoShareRules.ViewModelKind || kind == PicassoShareRules.ViewModelEffectKind ) return "viewmodels";
		if ( kind == PicassoShareRules.PoseKind ) return "poses";
		if ( kind == PicassoShareRules.StickerKind ) return "stickers";
		if ( kind == PicassoShareRules.AnimationKind ) return "animations";
		if ( kind == PicassoShareRules.EyesKind ) return "eyes";
		return "finishes";
	}

	void Skeletons()
	{
		_count.Text = "Loading…";
		var grid = _body.AddChild<Sandbox.UI.Panel>( "ws-grid" );
		for ( int i = 0; i < 8; i++ ) grid.AddChild( PicassoWorkshopCard.Skeleton() );
	}

	// Browse: the column with counts, the Featured strip on the first page of an unsearched list, then the grid's page
	void ShowShares()
	{
		var found = _workshop.Find( Query() );
		var counts = new int[GroupCount];
		var kept = new List<PicassoShare>();
		foreach ( var share in found )
		{
			var group = GroupOf( share.Kind );
			counts[0]++;
			counts[Math.Max( 0, GroupIndex( group ) )]++;
			if ( _group == "" || group == _group ) kept.Add( share );
		}
		KindColumn( counts );
		_featuredShown.Clear();
		if ( kept.Count == 0 )
		{
			_count.Text = "0 items";
			if ( Searching() )
			{
				System.Action clear = _filters.Clear;
				Empty( "No matches", "Nothing matches “" + _filters.Text.Trim() + "”. Take a filter away, or clear the search.", "Clear search", clear );
				return;
			}
			// A kind with nothing yet leads back to everything; an empty workshop points at Publish, bottom right
			if ( _group != "" && counts[0] > 0 )
			{
				System.Action all = () => ShowGroup( "" );
				Empty( "No " + GroupName( _group ).ToLowerInvariant() + " yet", "Nobody has published one here yet: publish yours, and everyone can try it on.", "Show every kind", all );
				return;
			}
			Empty( _group == "" ? "Nothing here yet" : "No " + GroupName( _group ).ToLowerInvariant() + " yet", "Publish yours with Publish, bottom right, and everyone can try it on.", "", null );
			return;
		}

		var pages = (kept.Count + CardsAPage - 1) / CardsAPage;
		if ( _page >= pages ) _page = pages - 1;
		if ( _page < 0 ) _page = 0;
		var first = _page * CardsAPage;
		var last = Math.Min( kept.Count, first + CardsAPage );
		_count.Text = (first + 1) + "-" + last + " of " + kept.Count;
		if ( _page == 0 && !Searching() && kept.Count >= FeaturedLeast ) Featured( kept );
		var grid = _body.AddChild<Sandbox.UI.Panel>( "ws-grid" );
		for ( int i = first; i < last; i++ ) Card( grid, kept[i] );
		PicassoMotion.Stagger( grid );
		_pager.Set( _page, pages );
		_pager.SetClass( "hidden", pages <= 1 );
	}

	// The Featured strip: the three trending most (recent votes and uses), the most used after them when fewer trend
	void Featured( List<PicassoShare> shares )
	{
		var picked = new List<PicassoShare>();
		for ( int round = 0; round < 2 && picked.Count < FeaturedCount; round++ )
		{
			while ( picked.Count < FeaturedCount )
			{
				PicassoShare best = null;
				foreach ( var share in shares )
				{
					if ( picked.Contains( share ) || (round == 0 && share.Trend <= 0f) ) continue;
					if ( best is null || (round == 0 ? share.Trend > best.Trend : share.Uses > best.Uses || share.Uses == best.Uses && share.Score() > best.Score()) ) best = share;
				}
				if ( best is null ) break;
				picked.Add( best );
			}
		}
		var title = _body.AddChild<Sandbox.UI.Panel>( "ws-section-title" );
		title.AddChild( new Sandbox.UI.Label( "Featured" ) ).AddClass( "label" );
		var strip = _body.AddChild<Sandbox.UI.Panel>( "ws-featured" );
		foreach ( var share in picked )
		{
			var showing = _preview.Showing is not null && _preview.Showing.Id == share.Id;
			strip.AddChild( new PicassoWorkshopCard( this, share, TileTagOf( share ), showing, true ) );
			_featuredShown.Add( share.Id );
		}
		var all = _body.AddChild<Sandbox.UI.Panel>( "ws-section-title" );
		all.AddChild( new Sandbox.UI.Label( _sorts.Value == PicassoShareRules.Trending ? "Trending" : _order == PicassoShareRules.Newest ? "Most recent" : _order == PicassoShareRules.Rated ? "Top rated" : "Most popular" ) ).AddClass( "label" );
	}

	// Your items: the column of lists, then the list picked
	void ShowMine()
	{
		var published = MyShares();
		var favourites = Shelved( _workshop.Shelf.Favourites );
		var used = Shelved( _workshop.Shelf.Used );
		_side.AddChild( new Sandbox.UI.Label( "Your items" ) ).AddClass( "side-heading" );
		System.Action showPublished = () => ShowList( PublishedList );
		SideRow( "Published", published.Count.ToString(), "What you published, in review and unpublished ones too", _list == PublishedList, showPublished );
		System.Action showFavourites = () => ShowList( FavouritesList );
		SideRow( "Favourites", favourites.Count.ToString(), "Shares you marked as favourites", _list == FavouritesList, showFavourites );
		System.Action showUsed = () => ShowList( UsedList );
		SideRow( "Used", used.Count.ToString(), "Shares you wore, used or kept a copy of", _list == UsedList, showUsed );
		System.Action showReady = () => ShowList( ReadyList );
		SideRow( "Ready to publish", "", "Your outfits, effects, skins, finishes and animations, to publish", _list == ReadyList, showReady );
		if ( _workshop.CloudLinking )
		{
			var waiting = _workshop.CloudPendingDevices;
			System.Action computers = OpenDevices;
			SideRow( "Linked computers", waiting > 0 ? waiting.ToString() : "", waiting > 0 ? waiting + " waiting for your approval" : "Every computer you play on, and new ones to approve", _list == ComputersList, computers );
		}

		if ( _list == ReadyList )
		{
			_mine.Show( _body );
			return;
		}
		if ( _list == ComputersList )
		{
			ShowDevices();
			return;
		}
		var list = _list == FavouritesList ? favourites : _list == UsedList ? used : published;
		_count.Text = list.Count + (list.Count == 1 ? " item" : " items");
		if ( list.Count == 0 )
		{
			System.Action browse = () => ShowView( GridView );
			System.Action ready = () => ShowList( ReadyList );
			if ( _list == FavouritesList ) Empty( "No favourites yet", "Open a share and press Favourite to keep it here.", "Browse the workshop", browse );
			else if ( _list == UsedList ) Empty( "Nothing used yet", "What you wear, use or keep a copy of from the workshop shows here.", "Browse the workshop", browse );
			else if ( !_workshop.Online ) Note( _body, _workshop.OfflineReason + ": what you published shows here once it's back." );
			else Empty( "Nothing published yet", "Publish one of your things with Publish, bottom right, or from Ready to publish.", "Ready to publish", ready );
		}
		else
		{
			var grid = _body.AddChild<Sandbox.UI.Panel>( "ws-grid" );
			for ( int i = 0; i < list.Count; i++ )
			{
				if ( i >= _shown )
				{
					_moreBelow = true;
					break;
				}
				Card( grid, list[i] );
			}
		}
		// Favourites or used shares that left the workshop: said once, with the way to tidy them away
		var gone = _list == FavouritesList ? _workshop.Shelf.Favourites.Count - favourites.Count : _list == UsedList ? _workshop.Shelf.Used.Count - used.Count : 0;
		if ( gone > 0 && !_workshop.Loading && _workshop.Online )
		{
			var row = _body.AddChild<Sandbox.UI.Panel>( "ws-gone" );
			row.AddChild( new Sandbox.UI.Label( gone == 1 ? "1 is no longer in the workshop." : gone + " are no longer in the workshop." ) ).AddClass( "ws-note" );
			System.Action tidy = () => ForgetGone( _list == FavouritesList ? _workshop.Shelf.Favourites : _workshop.Shelf.Used );
			row.AddChild( new PicassoButton( "Clear them", "ghost", tidy ) );
		}
	}

	// Everything you published here, unpublished and held ones too
	List<PicassoShare> MyShares()
	{
		var query = new PicassoShareQuery();
		query.Author = _workshop.Me;
		query.WithUnlisted = true;
		query.Order = PicassoShareRules.Newest;
		return _workshop.Find( query );
	}

	// The shares of a list of ids that are still in the workshop, in the list's order
	List<PicassoShare> Shelved( List<string> ids )
	{
		var shares = new List<PicassoShare>();
		foreach ( var id in ids )
		{
			var share = _workshop.Share( id );
			if ( share is not null ) shares.Add( share );
		}
		return shares;
	}

	void ForgetGone( List<string> ids )
	{
		var gone = new List<string>();
		foreach ( var id in ids )
			if ( _workshop.Share( id ) is null ) gone.Add( id );
		foreach ( var id in gone ) _workshop.ForgetShelved( id );
	}

	// Your linked computers: this one, the linked ones (remove), the waiting ones (approve with the code they show)
	void ShowDevices()
	{
		if ( !_workshop.Online )
		{
			Note( _body, _workshop.OfflineReason + ": your linked computers show here once it's back." );
			return;
		}
		Note( _body, "Every computer you play on is linked to your workshop account. A new one waits until you approve it here, with the 6-digit code it shows." );
		var code = _workshop.CloudDeviceCode;
		if ( code != "" )
		{
			var waiting = _body.AddChild<Sandbox.UI.Panel>( "ws-device-code" );
			waiting.AddChild( new Sandbox.UI.Label( "This computer waits for approval. Its code:" ) ).AddClass( "ws-note" );
			waiting.AddChild( new Sandbox.UI.Label( code ) ).AddClass( "device-code" );
			waiting.AddChild( new Sandbox.UI.Label( "On a computer you already use, enter it in the Workshop under Your items, Linked computers." ) ).AddClass( "ws-note" );
		}
		var devices = _workshop.CloudDevices();
		if ( devices.Count == 0 )
		{
			Note( _body, "Loading your linked computers…" );
			return;
		}
		foreach ( var device in devices ) DeviceRow( device );
	}

	void DeviceRow( PicassoCloudDevice device )
	{
		var row = _body.AddChild<Sandbox.UI.Panel>( "ws-device" );
		var text = row.AddChild<Sandbox.UI.Panel>( "device-text" );
		text.AddChild( new Sandbox.UI.Label( device.Key ) ).AddClass( "device-key" );
		var waiting = device.Status == "pending";
		var state = device.This ? "This computer" : waiting ? "Waiting for approval" : "Linked";
		text.AddChild( new Sandbox.UI.Label( state + ", " + PicassoWorkshopCard.Age( device.At ) ) ).AddClass( "device-state" );
		row.AddChild<Sandbox.UI.Panel>( "ws-spacer" );
		var key = device.Key;
		if ( waiting && !device.This )
		{
			var pin = row.AddChild( new Sandbox.UI.TextEntry() );
			pin.AddClass( "picasso-field" );
			pin.AddClass( "device-pin" );
			pin.MaxLength = 6;
			pin.Placeholder = "6-digit code";
			System.Action approve = () => _workshop.CloudApproveDevice( key, (pin.Text ?? "").Trim() );
			row.AddChild( new PicassoButton( "Approve", "primary", approve ) );
		}
		if ( device.This || waiting ) return;
		System.Action remove = () =>
		{
			System.Action sure = () => _workshop.CloudRemoveDevice( key );
			PicassoModal.Confirm( this, "Remove this computer?", "It leaves your workshop account; to use it again, approve it from another computer.", "Remove", sure );
		};
		row.AddChild( new PicassoIconButton( "delete", "Remove this computer", "", remove ) );
	}

	void ShowProfile()
	{
		var query = Query();
		query.Kind = "";
		query.Order = PicassoShareRules.Newest;
		query.WithUnlisted = _author == _workshop.Me;
		var found = _workshop.Find( query );
		var net = 0;
		foreach ( var share in found ) net += share.Score();
		_count.Text = found.Count + (found.Count == 1 ? " item" : " items");

		var back = _body.AddChild<Sandbox.UI.Panel>( "ws-back" );
		System.Action goBack = () => ShowView( GridView );
		back.AddChild( new PicassoIconButton( "arrow-left", "Back", "Esc", goBack ) );
		var head = back.AddChild<Sandbox.UI.Panel>( "ws-profile" );
		head.AddChild( new PicassoWorkshopAvatar( _author, _authorName, "large" ) );
		var text = head.AddChild<Sandbox.UI.Panel>( "profile-text" );
		var title = text.AddChild<Sandbox.UI.Panel>( "profile-title" );
		PicassoWorkshopAvatar.AddName( title, _author, _authorName, _authorRole, "profile-name" );
		text.AddChild( new Sandbox.UI.Label( found.Count + (found.Count == 1 ? " item, " : " items, ") + (net > 0 ? "+" : "") + net + " net votes" ) ).AddClass( "profile-totals" );
		var links = text.AddChild<Sandbox.UI.Panel>( "profile-links" );
		System.Action steam = OpenSteamProfile;
		System.Action sbox = OpenSboxProfile;
		System.Action copy = () => ShowProfileLink( text );
		var steamButton = links.AddChild( new PicassoIconButton( "person", "Steam profile", "", steam ) );
		steamButton.SetEnabled( AuthorHere(), "They aren't on this server now" );
		links.AddChild( new PicassoButton( "s&box profile", "ghost", sbox ) );
		links.AddChild( new PicassoIconButton( "copy", "Profile link to copy", "", copy ) );
		// Reporting a player (where the workshop takes it), never yourself
		if ( _workshop.CanReportPlayers && _author != _workshop.Me )
		{
			var who = _author;
			var name = string.IsNullOrEmpty( _authorName ) ? "this player" : _authorName;
			System.Action<PicassoModerationReportChoice> send = choice => _workshop.ReportPlayer( who, choice.Reason, choice.Note );
			System.Action report = () => PicassoModerationReportDialog.Open( this, "Report " + name, send );
			links.AddChild( new PicassoIconButton( "report", "Report " + name, "", report ) );
		}

		if ( found.Count == 0 )
		{
			Note( _body, "Nothing published here yet." );
			return;
		}
		var left = _shown;
		for ( int kindIndex = 0; kindIndex < KindCount; kindIndex++ )
		{
			var kind = KindAt( kindIndex );
			Sandbox.UI.Panel grid = null;
			foreach ( var share in found )
			{
				if ( share.Kind != kind ) continue;
				if ( left <= 0 )
				{
					_moreBelow = true;
					return;
				}
				if ( grid is null ) grid = Section( _rules.KindName( kind, true ) );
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

	// Scripts can't reach the clipboard: the link shows selected in a field, for Ctrl+C
	void ShowProfileLink( Sandbox.UI.Panel parent )
	{
		var row = parent.Children.FirstOrDefault( x => x.HasClass( "profile-link" ) );
		if ( row is null )
		{
			row = parent.AddChild<Sandbox.UI.Panel>( "profile-link" );
			var field = row.AddChild( new Sandbox.UI.TextEntry() );
			field.AddClass( "picasso-field" );
			field.AddClass( "profile-link-text" );
			row.AddChild( new Sandbox.UI.Label( "Press Ctrl+C to copy" ) ).AddClass( "picasso-hint" );
		}
		var entry = row.Children.OfType<Sandbox.UI.TextEntry>().First();
		entry.Text = ProfileUrl + _author;
		entry.Focus();
		var label = entry.Children.OfType<Sandbox.UI.Label>().FirstOrDefault();
		if ( label is not null ) label.SetSelection( 0, entry.Text.Length );
	}

	bool AuthorHere()
	{
		foreach ( var connection in Connection.All )
			if ( connection.SteamId.ToString() == _author ) return true;
		return false;
	}

	/// <summary>A section title in the list and the grid under it.</summary>
	public Sandbox.UI.Panel Section( string title )
	{
		var row = _body.AddChild<Sandbox.UI.Panel>( "ws-section-title" );
		row.AddChild( new Sandbox.UI.Label( title ) ).AddClass( "label" );
		return _body.AddChild<Sandbox.UI.Panel>( "ws-grid" );
	}

	/// <summary>A tile for <paramref name="share"/> in <paramref name="grid"/>.</summary>
	public void Card( Sandbox.UI.Panel grid, PicassoShare share )
	{
		var picked = _preview.Showing is not null && _preview.Showing.Id == share.Id;
		_cards.Add( grid.AddChild( new PicassoWorkshopCard( this, share, TileTagOf( share ), picked, false ) ) );
	}

	/// <summary>An empty state in the list: the workshop's art, a title naming the state, why, and the one way out.</summary>
	public void Empty( string title, string text, string action, System.Action click )
	{
		var empty = _body.AddChild<Sandbox.UI.Panel>( "picasso-empty" );
		empty.AddChild<Sandbox.UI.Panel>( "ws-badge" );
		empty.AddChild( new Sandbox.UI.Label( title ) ).AddClass( "empty-title" );
		empty.AddChild( new Sandbox.UI.Label( text ) ).AddClass( "empty-text" );
		// Secondary: Publish in the footer is the view's one primary
		if ( action != "" ) empty.AddChild( new PicassoButton( action, "secondary", click ) );
	}

	static void Note( Sandbox.UI.Panel parent, string text ) => parent.AddChild( new Sandbox.UI.Label( text ) ).AddClass( "ws-note" );

	/// <summary>What a tile's corner says <paramref name="share"/> is for: <see cref="TagOf"/>, without the character or arms.</summary>
	public string TileTagOf( PicassoShare share )
	{
		// The character or arms a share was made for reads on its page and its Fits note: too long for a tile's corner
		if ( share.Kind == PicassoShareRules.OutfitKind || share.Kind == PicassoShareRules.AnimationKind || _rules.IsViewModel( share.Kind ) ) return "";
		return TagOf( share );
	}

	/// <summary>
	/// What <paramref name="share"/> is for, in words: "Made for" its character (outfits, animations) or arms (view
	/// model shares), "Any character" / "Any arms" when it fits all, else its weapon, cosmetic or body part.
	/// </summary>
	public string TagOf( PicassoShare share )
	{
		if ( share.Kind == PicassoShareRules.OutfitKind || share.Kind == PicassoShareRules.AnimationKind ) return share.Model == "" ? "Any character" : "Made for " + PicassoCharacterName.Of( share.Model );
		if ( _rules.IsViewModel( share.Kind ) ) return share.Target == "" ? "Any arms" : "Made for " + PicassoCharacterName.Of( share.Target );
		if ( share.Target != "" ) return _apply.TargetName( share.Target );
		return share.Part;
	}

	/// <summary>Opens <paramref name="share"/>'s page in the window (null goes back to the list); trying on stops when another is picked.</summary>
	public void Pick( PicassoShare share )
	{
		if ( share is null || _tryOn.Showing != share.Id ) _tryOn.End();
		_preview.ShowShare( share, false );
		ShowAgain();
	}

	/// <summary>Whether share <paramref name="id"/> is being tried on.</summary>
	public bool IsTrying( string id ) => _tryOn.Showing == id;

	/// <summary>
	/// Tries <paramref name="share"/> on by itself (its page opened with "Show on me" on), without a toast: "" when it is
	/// on you (or there's nothing to try on), else why not, for the page to show in place. Its item must be here already.
	/// </summary>
	public string TryOnQuietly( PicassoShare share )
	{
		var item = _workshop.Fetched( share.Id );
		if ( item is null || IsTrying( share.Id ) || WhyNotFor( share ) != "" || share.Kind == PicassoShareRules.StickerKind ) return "";
		var said = _tryOn.Start( share, item );
		return IsGood( said ) ? "" : said;
	}

	/// <summary>Stops trying on (the item page's "Show on me" turned off).</summary>
	public void StopTrying() => _tryOn.End();

	/// <summary>Leaves the item page for Browse, searching for <paramref name="token"/> (a tag: "kind:outfit", "effect:halo").</summary>
	public void SearchFor( string token )
	{
		_group = "";
		PicassoUiMemory.Set( "workshop/group", "" );
		ShowView( GridView );
		_filters.Clear();
		_filters.AddToken( token );
	}

	/// <summary>Opens the publish wizard on <paramref name="kind"/> ("" to pick) and one of your things of it (<paramref name="choice"/>, "" for the first).</summary>
	public void OpenPublish( string kind, string choice )
	{
		// Publish buttons elsewhere (Weapons, Poses, View model, Stickers, Animations) lead here: offline, it says why instead
		if ( !_workshop.Online )
		{
			Toast( _workshop.OfflineReason + ": publish once it's back." );
			return;
		}
		PicassoWorkshopPublish.Open( this, kind, choice );
	}

	/// <summary>The word for taking a share of <paramref name="kind"/> (the Steam Workshop's subscribe): Wear, Use or Keep.</summary>
	public static string WearWord( string kind )
	{
		if ( kind == PicassoShareRules.StickerKind ) return "Keep";
		if ( kind == PicassoShareRules.ViewModelKind || kind == PicassoShareRules.ViewModelEffectKind || kind == PicassoShareRules.PoseKind || kind == PicassoShareRules.AnimationKind ) return "Use";
		return "Wear";
	}

	/// <summary>The word for keeping a copy of a share of <paramref name="kind"/> without taking it: Copy (to change, in its editor) or Keep.</summary>
	public static string CopyWord( string kind )
	{
		if ( kind == PicassoShareRules.ViewModelKind || kind == PicassoShareRules.ViewModelEffectKind || kind == PicassoShareRules.PoseKind || kind == PicassoShareRules.AnimationKind ) return "Keep a copy";
		return "Copy";
	}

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
		System.Action profile = () => ShowAuthor( share.Author, share.AuthorName, share.AuthorRole );
		menu.Add( "preview", "Open", "", true, "", open );
		// Try on, Add, Take off and Fork need the share's item: off while it can't be fetched (offline, the download gate)
		var itemWhy = _workshop.FetchRefusal( share.Id );
		var offline = _workshop.OfflineReason;
		menu.Add( IsTrying( share.Id ) ? "preview-off" : "preview", IsTrying( share.Id ) ? "Stop trying on" : "Try on", "", itemWhy == "" || IsTrying( share.Id ), itemWhy, preview );
		menu.Add( "add", WearWord( share.Kind ), "", itemWhy == "", itemWhy, add );
		menu.Add( "take-off", "Take off", "", itemWhy == "", itemWhy, remove );
		if ( share.Kind != PicassoShareRules.StickerKind && share.Kind != PicassoShareRules.EyesKind ) menu.Add( "fork", CopyWord( share.Kind ), "", itemWhy == "", itemWhy, fork );
		var favourite = _workshop.Shelf.IsFavourite( share.Id );
		System.Action love = () => _workshop.ToggleFavourite( share.Id );
		menu.Add( favourite ? "workshop-heart-filled" : "workshop-heart", favourite ? "Remove from favourites" : "Favourite", "", true, "", love );
		menu.Add( "code", "View code", "", true, "", code );
		menu.Add( "person", "Author profile", "", true, "", profile );
		menu.AddSeparator();
		if ( mine )
		{
			System.Action edit = () => PicassoWorkshopPublish.Edit( this, share );
			System.Action listing = () => Act( share, share.Hidden ? RepublishAction : UnpublishAction );
			System.Action delete = () => ConfirmDelete( share );
			menu.Add( "edit", "Edit name and description", "", offline == "", offline, edit );
			menu.Add( share.Hidden ? "upload" : "preview-off", share.Hidden ? "Publish again" : "Unpublish", "", offline == "", offline, listing );
			menu.Add( "delete", "Delete", "", offline == "", offline, delete );
			return;
		}
		if ( offline != "" )
		{
			menu.Add( "report", "Report", "", false, offline, null );
			return;
		}
		if ( _workshop.CanReportPlayers )
		{
			System.Action reportDialog = () => OpenReport( share );
			menu.Add( "report", "Report", "", true, "", reportDialog );
			return;
		}
		System.Action<PicassoContextMenu> reasons = sub => AddReasons( sub, share );
		menu.AddSubmenu( "report", "Report", reasons );
	}

	/// <summary>The report dialog for <paramref name="share"/>: a reason, and words of your own (Other needs them).</summary>
	public void OpenReport( PicassoShare share )
	{
		var id = share.Id;
		System.Action<PicassoModerationReportChoice> send = choice => _workshop.Report( id, choice.Reason, choice.Note );
		PicassoModerationReportDialog.Open( this, "Report “" + share.Name + "”", send );
	}

	/// <summary>Fills a menu with the reasons a share can be reported for.</summary>
	public void AddReasons( PicassoContextMenu menu, PicassoShare share )
	{
		foreach ( var reason in _rules.ReportReasons )
		{
			// "Other" needs words: only the report dialog takes them
			if ( reason == "other" ) continue;
			var because = reason;
			System.Action report = () => _workshop.Report( share.Id, because, "" );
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
		if ( (action == UnpublishAction || action == RepublishAction || action == DeleteAction) && !_workshop.Online )
		{
			_workshop.Tell( _workshop.OfflineReason + "." );
			return;
		}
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
		var whyNot = WhyNotFor( share );
		if ( whyNot != "" && (action == PreviewAction || action == AddAction) )
		{
			_workshop.Tell( whyNot + "." );
			return;
		}

		var item = _workshop.Fetched( share.Id );
		if ( item is not null )
		{
			_acting = share;
			_action = action;
			Finish( share, action, item );
			return;
		}
		// Fetched through the download gate; offline or refused, it says why once
		var refusal = _workshop.FetchRefusal( share.Id );
		if ( refusal != "" )
		{
			_workshop.Tell( refusal + "." );
			return;
		}
		_acting = share;
		_action = action;
		_workshop.Fetch( share.Id );
		if ( _workshop.IsFetching( share.Id ) ) _workshop.Tell( "Fetching “" + share.Name + "”…" );
		else _acting = null;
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
			_workshop.Tell( !_workshop.Online ? _workshop.OfflineReason + ": “" + share.Name + "” can be fetched once it's back." : "“" + share.Name + "” couldn't be fetched: it may have been taken down." );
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
		else if ( action == AddAction ) Took( share, PutOn( share, item ) );
		else if ( action == RemoveAction ) _workshop.Tell( Remove( share, item ) );
		else if ( action == ForkAction ) Took( share, Fork( share, item ) );
	}

	// Says what Wear, Use or Keep a copy did; when it worked, you count among the share's users and it's in Used
	void Took( PicassoShare share, string said )
	{
		_workshop.Tell( said );
		if ( IsGood( said ) ) _workshop.Used( share.Id );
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
			return _outfits.KeepCopy( outfit ) ? "Wearing “" + share.Name + "”, kept in your outfits." : "Wearing “" + share.Name + "” (no room to keep it in your outfits).";
		}
		if ( _rules.IsEffect( kind ) )
		{
			var index = _effects.ImportEffect( item );
			if ( index < 0 ) return "“" + share.Name + "” couldn't be added to your effects (is your library full?).";
			if ( kind == PicassoShareRules.WeaponEffectKind ) return _apply.AttachEffect( index );
			var why = _effects.Wear( index );
			return why ?? "Wearing “" + share.Name + "”, kept in your effects.";
		}
		if ( _rules.IsViewModel( kind ) )
		{
			if ( _viewModels is null ) return "View models aren't available here.";
			var why = _viewModels.UseCode( item, share.Name );
			return why != "" ? "“" + share.Name + "” couldn't be used: " + why + "." : "Using “" + share.Name + "” in first person, kept in your view model skins.";
		}
		if ( kind == PicassoShareRules.PoseKind )
		{
			var poses = Game.ActiveScene.GetSystem<PicassoPoseSystem>();
			var why = poses.Why( item );
			if ( why != "" ) return why;
			return poses.Use( item ) ? "Holding “" + share.Name + "”, kept in your poses." : "“" + share.Name + "” couldn't be kept (you may have the most poses).";
		}
		if ( kind == PicassoShareRules.StickerKind ) return PicassoWorkshopStickers.Keep( item, share.Name );
		if ( kind == PicassoShareRules.AnimationKind )
		{
			var use = _workshop.AnimationHooks.Use;
			if ( use is null ) return _workshop.AnimationHooks.Missing + ".";
			var why = use.Invoke( PicassoWorkshopAnimationAsk.Of( item, share.Name ) );
			return why != "" ? "“" + share.Name + "” couldn't be used: " + why + "." : "Playing “" + share.Name + "”, kept in your animations.";
		}
		if ( kind == PicassoShareRules.EyesKind )
		{
			// Into your look (saved); what you had is kept so taking them off puts it back
			var look = Game.ActiveScene.GetSystem<PicassoLookSystem>();
			var eyes = PicassoLookSystem.ReadEyes( item );
			if ( look is null || eyes is null ) return "“" + share.Name + "” couldn't be read.";
			if ( !_eyesBefore.ContainsKey( share.Id ) ) _eyesBefore[share.Id] = look.ExportEyes();
			look.WearEyes( eyes );
			return "Wearing “" + share.Name + "” in your look.";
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
			return "Took off “" + share.Name + "”; it stays in your outfits.";
		}
		if ( _rules.IsEffect( kind ) )
		{
			var index = _effects.ImportEffect( item );
			if ( kind == PicassoShareRules.WeaponEffectKind ) return _apply.DetachEffect( index );
			if ( index < 0 || !_effects.IsWorn( index ) ) return "“" + share.Name + "” isn't on you.";
			_effects.TakeOff( index );
			return "Took off “" + share.Name + "”; it stays in your effects.";
		}
		if ( _rules.IsViewModel( kind ) ) return "“" + share.Name + "” stays in your view model skins: pick another one in View model.";
		if ( kind == PicassoShareRules.StickerKind ) return "“" + share.Name + "” stays in your sticker designs: remove it in Stickers.";
		if ( kind == PicassoShareRules.AnimationKind ) return "“" + share.Name + "” stays in your animations: stop or pick another one in Animations.";
		if ( kind == PicassoShareRules.EyesKind )
		{
			var look = Game.ActiveScene.GetSystem<PicassoLookSystem>();
			if ( look is null || !_eyesBefore.ContainsKey( share.Id ) ) return "Nothing to take off: you didn't wear “" + share.Name + "” since the game started.";
			look.WearEyes( PicassoLookSystem.ReadEyes( _eyesBefore[share.Id] ) );
			_eyesBefore.Remove( share.Id );
			return "Took off “" + share.Name + "”: your eyes are back as they were.";
		}
		return _apply.TakeOff( kind, item );
	}

	// A copy in your library to edit, opened in its own editor
	string Fork( PicassoShare share, string item )
	{
		_tryOn.End();
		var kind = share.Kind;
		if ( _rules.IsViewModel( kind ) )
		{
			if ( _viewModels is null ) return "View models aren't available here.";
			var why = _viewModels.KeepCode( item, share.Name );
			return why != "" ? "“" + share.Name + "” couldn't be kept: " + why + "." : "Kept a copy of “" + share.Name + "” in your view model skins.";
		}
		if ( kind == PicassoShareRules.StickerKind ) return PicassoWorkshopStickers.Keep( item, share.Name );
		if ( kind == PicassoShareRules.AnimationKind )
		{
			var keep = _workshop.AnimationHooks.Keep;
			if ( keep is null ) return _workshop.AnimationHooks.Missing + ".";
			var why = keep.Invoke( PicassoWorkshopAnimationAsk.Of( item, share.Name ) );
			return why != "" ? "“" + share.Name + "” couldn't be kept: " + why + "." : "Kept a copy of “" + share.Name + "” in your animations.";
		}
		if ( kind == PicassoShareRules.PoseKind )
		{
			var at = Game.ActiveScene.GetSystem<PicassoPoseSystem>().Import( item );
			return at < 0 ? "“" + share.Name + "” couldn't be kept (you may have the most poses)." : "Kept “" + share.Name + "” in your poses (Poses, Mine).";
		}
		if ( kind == PicassoShareRules.SkinKind || kind == PicassoShareRules.CosmeticSkinKind )
		{
			var key = _apply.ForkSkin( item );
			if ( key == "" ) return "That skin can't be added: it's unreadable or that item has the most skins.";
			// A weapon skin opens in its code window (look, stickers and script in one text); a cosmetic's in Dresser
			if ( kind == PicassoShareRules.SkinKind && _apply.OpenSkinCode( key ) ) return "Forked “" + share.Name + "”: change anything in its code, then save.";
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
				return "Forked “" + share.Name + "”: kept in your outfits.";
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
