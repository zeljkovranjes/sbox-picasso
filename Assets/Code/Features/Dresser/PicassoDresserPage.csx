/// <summary>
/// The Dresser, over your character:
/// - in 3D space, a world label on each part of the body (head, face, torso, arms, hands, legs, feet, and accessories
///   at the neck), in two columns either side as Customize's are; clicking one opens the picker beside it: one tab row
///   (Stock | Workshop), a search field, and the cards (picture and name, 24 to a page with a pager). An empty search
///   shows that part's items; typing searches every part, each card naming its part, with "Showing all parts" and an
///   "Only <part>" chip to narrow. A worn item is framed white and carries a mark with how many you wear. Click one
///   to put it on (two hats are fine);
/// - on your character, a click picks a cosmetic (outlined) and the Player Model Selector's gizmo moves, turns and
///   sizes it (see <see cref="PicassoCosmeticEditor"/>), within the part it sits on, kept out of the body while it
///   fits to the body;
/// - along the bottom, one Worn row: your s&box avatar's own items (marked with the person icon), then yours, then a
///   free slot for each you can still add (8, the cap), the picked one framed white; an "n off" chip while avatar
///   items are taken off (click to put one back) and the ... menu (pose, code). Over it, only while an item is picked,
///   its strip: name, Colour (opens its colour panel, <see cref="PicassoCosmeticPainter"/>), Fit to body, Take off and
///   ... (its other actions). Over that, what the gizmo is doing and its keys.
/// Your character holds the picked pose (the default at first), the weapon put away, until the Dresser closes. Every
/// change shows at once and is saved half a second after the last. Go back (or Escape) closes the picker first, then
/// the colour panel, then lets the picked cosmetic go.
/// </summary>
public sealed class PicassoDresserPage : Sandbox.UI.Panel
{
	const string StyleSheetPath = "/Code/Features/Dresser/PicassoDresserPage.scss";
	const float SaveDelaySeconds = 0.5f;
	// How far the picker stands off its label, and off the screen's edges, in this panel's units
	const float MenuGap = 24f;
	const float EdgeGap = 24f;
	// The menu's section column on the left, which the picker keeps clear of (UI units)
	const float LeftClear = 200f;
	const int CardsPerPage = 24;
	// The worn bar and the keys line over it reach this high from the bottom (UI units)
	const float BarClear = 160f;
	// … and this high with the picked item's strip over it
	const float PickedClear = 212f;
	// Thumbnails judged (drawn or the engine's error model) at most this often, one per look
	const float PictureCheckSeconds = 0.1f;
	const int PictureSamples = 6;

	PicassoDresserSystem _dresser;
	Scene _scene;
	PicassoCalloutParts _parts;
	PicassoCallouts _callouts;
	PicassoCosmeticEditor _editor;
	PicassoCosmeticPainter _painter;

	Sandbox.UI.Panel _menu;
	Sandbox.UI.Label _menuTitle;
	Sandbox.UI.TextEntry _search;
	Sandbox.UI.Label _found;
	Sandbox.UI.Panel _menuItems;
	PicassoPager _pager;
	// The part whose picker is open (-1 for none), the search it shows, and whether a search was narrowed to that part
	int _shelf = -1;
	string _searched = "";
	bool _onlyPart;
	// Over the cards while something is searched: what they are and the chip that narrows (or widens) them
	Sandbox.UI.Label _scopeText;
	Sandbox.UI.Panel _scopeChip;
	Sandbox.UI.Label _scopeChipText;
	// Where the picker looks: the stock clothing on disk, or the Workshop's (sbox.game, 24 a page, every part)
	PicassoSegmented _source;
	bool _workshop;
	// The catalogue's Workshop version the Workshop page was built at; a search typed is asked once typing rests; the
	// package being fetched to wear ("" for none)
	int _workshopShown = -1;
	string _typed = "";
	float _typedAt;
	const float TypingRestSeconds = 0.5f;
	string _fetching = "";
	// The cards' 3D previews, kept across rebuilds by item, the hovered cards still waiting for a new one (made one a
	// frame: see TurnNext), and the cards showing one, oldest first (at most MostLive)
	PicassoTurntableShelf _turntables = new PicassoTurntableShelf();
	List<Sandbox.UI.Panel> _toTurn = new List<Sandbox.UI.Panel>();
	List<PicassoCosmeticItem> _toTurnItems = new List<PicassoCosmeticItem>();
	List<Sandbox.UI.Panel> _livePictures = new List<Sandbox.UI.Panel>();
	List<PicassoCosmeticItem> _liveItems = new List<PicassoCosmeticItem>();
	const int MostLive = 6;
	int _page;
	// Cards whose thumbnail isn't judged yet, and their items
	PicassoCosmeticPicture _pictures = new PicassoCosmeticPicture();
	List<Sandbox.UI.Panel> _waiting = new List<Sandbox.UI.Panel>();
	List<PicassoCosmeticItem> _waitingItems = new List<PicassoCosmeticItem>();
	float _checkedAt;

	Sandbox.UI.Panel _bar;
	Sandbox.UI.Label _status;
	Sandbox.UI.Label _count;
	// The Worn row's slots (made as needed) and which worn entry each shows (-1 for a free slot)
	Sandbox.UI.Panel _slotRow;
	List<Sandbox.UI.Panel> _slots = new List<Sandbox.UI.Panel>();
	List<int> _slotIndex = new List<int>();
	// "n off": your avatar's items taken off; a click lists them to put back
	Sandbox.UI.Panel _offChip;
	Sandbox.UI.Label _offText;
	// Under the bar (outside it), at its left: what to do
	Sandbox.UI.Label _hint;
	// The picked item's strip over the bar: its name, Colour, Fit to body (pinned items only; hidden for clothes)
	Sandbox.UI.Panel _strip;
	Sandbox.UI.Label _wornName;
	Sandbox.UI.Panel _colourChip;
	Sandbox.UI.Panel _fitGroup;
	PicassoToggle _fitToggle;
	// The Dresser's Changes count the bar last showed: avatar items adopted or worn elsewhere show at once
	int _shownChanges = -1;

	int _pose;
	bool _unsaved;
	float _changedAt;

	public PicassoDresserPage( PicassoDresserSystem dresser, Scene scene, PicassoCalloutSettings settings, PicassoLookSystem looks )
	{
		_dresser = dresser;
		_scene = scene;
		StyleSheet.Load( StyleSheetPath );
		AddClass( "picasso-dresser" );

		// Your character holds the default pose, the weapon put away, while the Dresser is open
		_dresser.Pose = _dresser.Poses.Default;
		_dresser.Posing = true;

		_parts = new PicassoCalloutParts();
		_parts.AddAccessories();
		System.Action<int> open = OpenShelf;
		_callouts = AddChild( new PicassoCallouts( scene, settings, looks, _parts, open, null, null, null ) );
		// The labels stay above the worn bar and the gizmo's keys line
		_callouts.BottomClear = BarClear;

		System.Action changed = Changed;
		System.Action pickChanged = ShowWorn;
		_editor = new PicassoCosmeticEditor( dresser, scene, changed, pickChanged );
		_painter = AddChild( new PicassoCosmeticPainter( dresser, scene, changed ) );
		_editor.Painter = _painter;

		World = new PicassoWorldInput();
		System.Action<string> pressed = button => _editor.Pressed( button );
		System.Action<string> released = button => _editor.Released( button );
		System.Action<PicassoKey> key = pressedKey => pressedKey.Used = _editor.Key( pressedKey );
		// Right click cancels a gizmo move: no context menu then
		System.Func<bool> busy = () => _editor.Busy;
		World.Pressed = pressed;
		World.Released = released;
		World.Key = key;
		World.Busy = busy;

		BuildMenu();
		BuildBar();
		ShowWorn();

		// The colour picker and the lists of the colour panel stand clear of the picked cosmetic
		System.Func<Rect> keepClear = PickedOnScreen;
		PicassoKeepClear.Set( this, keepClear );
	}

	// The picked cosmetic's bounds on screen (screen pixels); empty when nothing is picked
	Rect PickedOnScreen()
	{
		var on = _dresser.WornAt( _editor.Picked );
		var camera = _scene.Camera;
		if ( on is null || !on.Renderer.IsValid() || !camera.IsValid() ) return new Rect( 0f, 0f, 0f, 0f );
		return PicassoScreenBounds.OfBox( camera, on.Renderer.Bounds );
	}

	/// <summary>What the Dresser does with clicks on your character and with keys (the gizmo).</summary>
	public PicassoWorldInput World { get; private set; }

	/// <summary>The mouse over any of its panels (the picker, the colour panel, the bar, the labels) is theirs; elsewhere it is the world's.</summary>
	public Sandbox.UI.Panel MouseOwner => this;

	/// <summary>Go back: closes the picker, else the colour panel, else lets the picked cosmetic go; false when there was none.</summary>
	public bool Back()
	{
		if ( _shelf >= 0 )
		{
			CloseShelf();
			return true;
		}
		if ( _painter.IsOpen )
		{
			_painter.SetOpen( false );
			return true;
		}
		if ( _editor.Picked >= 0 )
		{
			_editor.Pick( -1 );
			return true;
		}
		return false;
	}

	/// <summary>Picks a worn cosmetic for the gizmo (the 3D context menu); <paramref name="colour"/> opens its colour picker too.</summary>
	public void EditCosmetic( int index, bool colour )
	{
		if ( index < 0 || index >= _dresser.Cosmetics.Worn.Count ) return;
		CloseShelf();
		_editor.Pick( index );
		if ( colour ) _painter.PickColour();
	}

	// The picker: the part's name, Stock | Workshop, the search, what it shows and how many, the cards and the pager
	void BuildMenu()
	{
		_menu = AddChild<Sandbox.UI.Panel>( "shelf-menu" );
		var head = _menu.AddChild<Sandbox.UI.Panel>( "menu-head" );
		head.AddChild( new Sandbox.UI.Label( "Wear" ) ).AddClass( "menu-type" );
		_menuTitle = head.AddChild( new Sandbox.UI.Label( "" ) );
		_menuTitle.AddClass( "menu-title" );
		// Closes the picker (Escape does the same), at its top right corner
		System.Action closeShelf = CloseShelf;
		_menu.AddChild( new PicassoIconButton( "close", "Close", "Esc", closeShelf ) ).AddClass( "menu-close" );

		_source = _menu.AddChild( new PicassoSegmented() );
		_source.Add( "stock", "Stock", "", "The clothing that comes with s&box" );
		_source.Add( "workshop", "Workshop", "", "Clothing players made, on sbox.game" );
		_workshop = PicassoUiMemory.Get( "dresser/source", "stock" ) == "workshop";
		_source.Set( _workshop ? "workshop" : "stock", false );
		System.Action<string> source = value =>
		{
			_workshop = value == "workshop";
			PicassoUiMemory.Set( "dresser/source", value );
			_page = 0;
			ShowItems();
		};
		_source.Changed = source;

		var field = _menu.AddChild<Sandbox.UI.Panel>( "picasso-search-field" );
		PicassoIcons.Add( field, "search" );
		_search = field.AddChild( new Sandbox.UI.TextEntry() );
		_search.AddClass( "picasso-search" );
		// Escape in the box clears it first, instead of closing the picker
		System.Action<Sandbox.UI.PanelEvent> escape = e =>
		{
			if ( _search.Text == "" ) return;
			_search.Text = "";
			e.StopPropagation();
		};
		_search.AddEventListener( "onescape", escape );

		// What the cards are (while something is searched, with the chip to narrow or widen) and how many
		var info = _menu.AddChild<Sandbox.UI.Panel>( "picker-info" );
		_scopeText = info.AddChild( new Sandbox.UI.Label( "" ) );
		_scopeText.AddClass( "scope-text" );
		_scopeChip = info.AddChild<Sandbox.UI.Panel>( "scope-chip" );
		_scopeChipText = _scopeChip.AddChild( new Sandbox.UI.Label( "" ) );
		_scopeChipText.AddClass( "scope-chip-text" );
		_scopeChip.TooltipClass = "picasso-tooltip";
		System.Action narrow = () =>
		{
			_onlyPart = !_onlyPart;
			_page = 0;
			ShowItems();
		};
		_scopeChip.AddEventListener( "onclick", narrow );
		_found = info.AddChild( new Sandbox.UI.Label( "" ) );
		_found.AddClass( "found" );

		_menuItems = _menu.AddChild<Sandbox.UI.Panel>( "menu-items picasso-scroll" );
		_pager = _menu.AddChild( new PicassoPager() );
		System.Action<int> turn = page =>
		{
			_page = page;
			ShowItems();
		};
		_pager.Changed = turn;
		_menu.SetClass( "hidden", true );
	}

	/// <summary>Closes the picker.</summary>
	public void CloseShelf()
	{
		_shelf = -1;
		_menu.SetClass( "hidden", true );
	}

	// A part's label was clicked: its picker opens beside it (clicked again, it closes)
	void OpenShelf( int index )
	{
		if ( index == _shelf )
		{
			CloseShelf();
			return;
		}

		_shelf = index;
		_onlyPart = false;
		_page = KeptPage();
		_search.Text = "";
		_searched = "";
		_menu.SetClass( "hidden", false );
		ShowItems();
		_search.Focus();
	}

	// The picker's page you left, per part; kept only while nothing is searched
	string PageKey() => "dresser/page/" + (_shelf < 0 ? "all" : _parts.All[_shelf].Name);

	int KeptPage() => PicassoUiMemory.GetNumber( PageKey(), 0 );

	// The items the picker shows now: with nothing searched, the part's; with a search, every part's whose name has it
	// in it (or only the part's, narrowed with the chip); a page of them at a time
	void ShowItems()
	{
		if ( _shelf < 0 ) return;
		if ( _workshop )
		{
			ShowScope( false, false, "" );
			_menuItems.SetClass( "all-parts", false );
			ShowWorkshop();
			return;
		}

		var shelf = _parts.All[_shelf].Name;
		var searched = _search.Text ?? "";
		if ( searched != _searched )
		{
			// Back to the part's own list: the page you left there; a new search starts at its first page
			_page = searched == "" ? KeptPage() : 0;
			if ( searched == "" ) _onlyPart = false;
		}
		_searched = searched;
		var wide = _searched != "" && !_onlyPart;
		_menuTitle.Text = shelf;
		_search.Placeholder = "Search every part";
		ShowScope( _searched != "", wide, shelf );

		// The cards' 3D previews step out before the cards go (the same items keep theirs)
		_turntables.Hold();
		_menuItems.DeleteChildren( true );
		_menuItems.SetClass( "all-parts", wide );
		_waiting.Clear();
		_waitingItems.Clear();
		_toTurn.Clear();
		_toTurnItems.Clear();
		_livePictures.Clear();
		_liveItems.Clear();
		var matches = new List<PicassoCosmeticItem>();
		var items = wide ? _dresser.Catalog.Items : _dresser.Catalog.On( shelf );
		foreach ( var item in items )
		{
			if ( _searched != "" && item.Title.IndexOf( _searched, System.StringComparison.OrdinalIgnoreCase ) < 0 ) continue;
			matches.Add( item );
		}

		var pages = Math.Max( 1, (matches.Count + CardsPerPage - 1) / CardsPerPage );
		_page = Math.Clamp( _page, 0, pages - 1 );
		if ( _searched == "" && matches.Count > 0 ) PicassoUiMemory.SetNumber( PageKey(), _page );
		_pager.Set( _page, pages );
		var from = _page * CardsPerPage;
		var to = Math.Min( matches.Count, from + CardsPerPage );
		for ( int i = from; i < to; i++ ) Card( matches[i], wide );

		if ( matches.Count == 0 )
		{
			var empty = _menuItems.AddChild<Sandbox.UI.Panel>( "picasso-empty" );
			empty.AddChild( new Sandbox.UI.Label( _searched != "" ? "No matches for \"" + _searched + "\"" : "Nothing for this part yet" ) ).AddClass( "empty-title" );
			var tip = _searched == "" ? "Type a name to search every part." : wide ? "Try another word." : "Try another word, or search all parts.";
			empty.AddChild( new Sandbox.UI.Label( tip ) ).AddClass( "empty-text" );
		}
		_found.Text = matches.Count == 1 ? "1 item" : matches.Count + " items";
		PicassoMotion.Stagger( _menuItems );
		_turntables.Sweep();
	}

	// Over the cards while something is searched: every part's ("Showing all parts", the chip narrows to the part) or
	// only the part's (the chip widens again); nothing while the part's own list shows
	void ShowScope( bool shown, bool wide, string shelf )
	{
		_scopeText.SetClass( "hidden", !shown );
		_scopeChip.SetClass( "hidden", !shown );
		if ( !shown ) return;
		_scopeText.Text = wide ? "Showing all parts" : "Showing " + shelf;
		_scopeChipText.Text = wide ? "Only " + shelf : "All parts";
		_scopeChip.Tooltip = wide ? "Show only " + shelf.ToLowerInvariant() + " items" : "Search every part again";
	}

	// The Workshop's clothing: a page of sbox.game's clothing packages (every part; the search narrows it), asked when
	// the page or search changes, each package's picture as its card; a click fetches it and puts it on
	void ShowWorkshop()
	{
		var searched = _search.Text ?? "";
		if ( searched != _searched ) _page = 0;
		_searched = searched;
		_menuTitle.Text = "Workshop";
		_search.Placeholder = "Search the Workshop";

		_turntables.Hold();
		_menuItems.DeleteChildren( true );
		_waiting.Clear();
		_waitingItems.Clear();
		_toTurn.Clear();
		_toTurnItems.Clear();
		_livePictures.Clear();
		_liveItems.Clear();
		var search = searched.Trim();
		var catalog = _dresser.Catalog;
		catalog.AskWorkshop( search, _page, CardsPerPage );
		_workshopShown = catalog.WorkshopVersion;
		var total = catalog.WorkshopTotal( search, _page );
		foreach ( var package in catalog.WorkshopPage( search, _page ) ) WorkshopCard( package );
		if ( total == 0 )
		{
			var empty = _menuItems.AddChild<Sandbox.UI.Panel>( "picasso-empty" );
			empty.AddChild( new Sandbox.UI.Label( searched != "" ? "Nothing on the Workshop for \"" + searched + "\"" : "The Workshop didn't answer" ) ).AddClass( "empty-title" );
			empty.AddChild( new Sandbox.UI.Label( searched != "" ? "Try another word." : "Try again in a moment." ) ).AddClass( "empty-text" );
		}
		_found.Text = total < 0 ? "Looking on sbox.game" : total == 1 ? "1 item" : total + " items";
		var pages = total < 0 ? _page + 1 : Math.Max( 1, (total + CardsPerPage - 1) / CardsPerPage );
		_pager.Set( _page, pages );
		PicassoMotion.Stagger( _menuItems );
		_turntables.Sweep();
	}

	void WorkshopCard( Package package )
	{
		var ident = (package.FullIdent ?? "").ToLowerInvariant();
		var title = string.IsNullOrEmpty( package.Title ) ? ident : package.Title;
		var tile = _menuItems.AddChild<Sandbox.UI.Panel>( "item" );
		tile.Tooltip = title;
		tile.TooltipClass = "picasso-tooltip";
		var picture = tile.AddChild<Sandbox.UI.Panel>( "picture" );
		if ( !string.IsNullOrEmpty( package.Thumb ) ) picture.Style.SetBackgroundImage( package.Thumb );
		tile.AddChild( new Sandbox.UI.Label( title ) ).AddClass( "item-name" );

		var path = _dresser.Catalog.PathOfPackage( ident );
		var worn = path == "" ? 0 : Wearing( path );
		if ( worn > 0 )
		{
			tile.AddClass( "worn" );
			var mark = tile.AddChild<Sandbox.UI.Panel>( "worn-mark" );
			if ( worn > 1 ) mark.AddChild( new Sandbox.UI.Label( "×" + worn ) );
			else PicassoIcons.Add( mark, "check" );
		}
		tile.SetClass( "fetching", _fetching == ident );
		System.Action wear = () => WearPackage( ident );
		tile.AddEventListener( "onclick", wear );
	}

	// A Workshop card clicked: fetched first (one at a time), put on by FollowFetch once it is ready
	void WearPackage( string ident )
	{
		if ( _fetching != "" ) return;
		var state = _dresser.Catalog.FetchState( ident );
		if ( state == PicassoCosmeticCatalog.Ready )
		{
			WearFetched( ident );
			return;
		}
		if ( state != "" && state != PicassoCosmeticCatalog.Loading )
		{
			PicassoToasts.Show( this, state, "error", "", null );
			return;
		}
		_fetching = ident;
		_dresser.Catalog.Fetch( ident );
		ShowWorkshop();
	}

	void FollowFetch()
	{
		if ( _fetching == "" ) return;
		var state = _dresser.Catalog.FetchState( _fetching );
		if ( state == PicassoCosmeticCatalog.Loading ) return;
		var ident = _fetching;
		_fetching = "";
		if ( state == PicassoCosmeticCatalog.Ready ) WearFetched( ident );
		else PicassoToasts.Show( this, state, "error", "", null );
		if ( _shelf >= 0 && _workshop ) ShowWorkshop();
	}

	void WearFetched( string ident )
	{
		var item = _dresser.Catalog.Resolve( _dresser.Catalog.PathOfPackage( ident ) );
		if ( item is not null ) Wear( item );
	}

	// A stock card; <paramref name="withPart"/> also names its part (a search over every part)
	void Card( PicassoCosmeticItem item, bool withPart )
	{
		var wearing = item;
		var tile = _menuItems.AddChild<Sandbox.UI.Panel>( "item" );
		tile.Tooltip = item.Title;
		tile.TooltipClass = "picasso-tooltip";
		var picture = tile.AddChild<Sandbox.UI.Panel>( "picture" );
		ShowPicture( picture, item );
		tile.AddChild( new Sandbox.UI.Label( item.Title ) ).AddClass( "item-name" );
		if ( withPart ) tile.AddChild( new Sandbox.UI.Label( item.Shelf ) ).AddClass( "item-part" );

		var worn = Wearing( item.Path );
		if ( worn > 0 )
		{
			tile.AddClass( "worn" );
			var mark = tile.AddChild<Sandbox.UI.Panel>( "worn-mark" );
			if ( worn > 1 ) mark.AddChild( new Sandbox.UI.Label( "×" + worn ) );
			else PicassoIcons.Add( mark, "check" );
		}

		System.Action wear = () => Wear( wearing );
		tile.AddEventListener( "onclick", wear );
		System.Action hover = () => Hovered( picture, wearing );
		tile.AddEventListener( "onmouseover", hover );
	}

	// A card's picture: its thumbnail, or, when that came out as the engine's error model, the item's initials and its
	// part's badge on a tile; a card you hover gets the item itself slowly turning in 3D over it (PicassoTurntable),
	// made later, one a frame (TurnNext), at most MostLive at once, kept across rebuilds. A picker of 24 live previews
	// made 24 scenes every time you flipped to another part. A thumbnail not judged yet is looked at once it has drawn
	// (CheckPictures).
	void ShowPicture( Sandbox.UI.Panel picture, PicassoCosmeticItem item )
	{
		ShowStill( picture, item );
		var model = item.Model ?? "";
		if ( model == "" || !_turntables.Has( item.Path, model ) ) return;
		var kept = _turntables.Take( item.Path, model );
		if ( kept is not null ) Turn( picture, item, kept );
	}

	// A hovered card's preview goes in the queue (once)
	void Hovered( Sandbox.UI.Panel picture, PicassoCosmeticItem item )
	{
		if ( string.IsNullOrEmpty( item.Model ) || !picture.IsValid() || picture.HasClass( "has-turntable" ) || _toTurn.Contains( picture ) ) return;
		_toTurn.Add( picture );
		_toTurnItems.Add( item );
	}

	void Turn( Sandbox.UI.Panel picture, PicassoCosmeticItem item, PicassoTurntable turntable )
	{
		picture.Style.Set( "position", "relative" );
		picture.AddClass( "has-turntable" );
		picture.AddChild( turntable );
		_livePictures.Add( picture );
		_liveItems.Add( item );
		if ( _livePictures.Count <= MostLive ) return;

		// The oldest goes back to its picture
		var oldest = _livePictures[0];
		var oldItem = _liveItems[0];
		_livePictures.RemoveAt( 0 );
		_liveItems.RemoveAt( 0 );
		var old = _turntables.Take( oldItem.Path, oldItem.Model ?? "" );
		if ( old is not null && old.IsValid() ) old.Parent = null;
		if ( oldest.IsValid() ) oldest.RemoveClass( "has-turntable" );
		_turntables.Sweep();
	}

	void ShowStill( Sandbox.UI.Panel picture, PicassoCosmeticItem item )
	{
		if ( item.Picture == PicassoCosmeticPicture.Failed )
		{
			Fallback( picture, item );
			return;
		}
		picture.Style.SetBackgroundImage( item.Icon );
		if ( item.Picture != PicassoCosmeticPicture.Unknown ) return;
		_waiting.Add( picture );
		_waitingItems.Add( item );
	}

	// Makes the next hovered card's 3D preview, one new one a frame (kept ones cost nothing). Each is a scene of its
	// own, and making a scene runs every game system's constructor inside the caller's script budget: a picker's 24 at
	// once ran past it ("Instruction limit exceeded" when a part's label was clicked, PicassoWorkshopSystem's
	// constructor the last straw)
	void TurnNext()
	{
		while ( _toTurn.Count > 0 )
		{
			var picture = _toTurn[0];
			var item = _toTurnItems[0];
			_toTurn.RemoveAt( 0 );
			_toTurnItems.RemoveAt( 0 );
			if ( !picture.IsValid() || picture.HasClass( "has-turntable" ) ) continue;

			var model = item.Model ?? "";
			var made = !_turntables.Has( item.Path, model );
			var turntable = _turntables.Take( item.Path, model );
			if ( turntable is not null ) Turn( picture, item, turntable );
			if ( made ) return;
		}
	}

	void Fallback( Sandbox.UI.Panel picture, PicassoCosmeticItem item )
	{
		picture.Style.BackgroundImage = null;
		picture.AddClass( "no-picture" );
		picture.AddChild( new Sandbox.UI.Label( _pictures.Initials( item.Title ) ) ).AddClass( "initials" );
		picture.AddChild<Sandbox.UI.Panel>( "part-badge" ).Style.SetBackgroundImage( PartBadge( item.Shelf ) );
	}

	static string PartBadge( string shelf ) => "/ui/callouts/part-" + shelf.ToLowerInvariant() + ".svg";

	// Judges one waiting thumbnail at a time: still drawing (nothing opaque yet) waits; the error model swaps in the
	// initials tile on every card of that item
	void CheckPictures()
	{
		if ( _waiting.Count == 0 || RealTime.Now - _checkedAt < PictureCheckSeconds ) return;
		_checkedAt = RealTime.Now;

		var last = _waiting.Count - 1;
		var item = _waitingItems[last];
		if ( item.Picture == PicassoCosmeticPicture.Unknown ) item.Picture = Judge( item.Icon );
		if ( item.Picture == PicassoCosmeticPicture.Unknown )
		{
			// Back of the queue, so the others get their turn
			var waiting = _waiting[last];
			_waiting.RemoveAt( last );
			_waitingItems.RemoveAt( last );
			_waiting.Insert( 0, waiting );
			_waitingItems.Insert( 0, item );
			return;
		}

		for ( int i = _waiting.Count - 1; i >= 0; i-- )
		{
			if ( _waitingItems[i].Path != item.Path ) continue;
			var picture = _waiting[i];
			_waiting.RemoveAt( i );
			_waitingItems.RemoveAt( i );
			if ( item.Picture == PicassoCosmeticPicture.Failed && picture.IsValid() ) Fallback( picture, item );
		}
	}

	// Samples a grid of the thumbnail's pixels for PicassoCosmeticPicture.Judge
	int Judge( string icon )
	{
		var texture = Texture.Load( icon );
		if ( texture is null || texture.IsError ) return PicassoCosmeticPicture.Failed;
		if ( !texture.IsLoaded || texture.Width < PictureSamples || texture.Height < PictureSamples ) return PicassoCosmeticPicture.Unknown;

		var red = new List<float>();
		var green = new List<float>();
		var blue = new List<float>();
		var alpha = new List<float>();
		for ( int y = 0; y < PictureSamples; y++ )
		{
			for ( int x = 0; x < PictureSamples; x++ )
			{
				var pixel = texture.GetPixel( (x + 0.5f) * texture.Width / PictureSamples, (y + 0.5f) * texture.Height / PictureSamples, 0 );
				// Some formats read back in 0..255
				var scale = pixel.r > 1f || pixel.g > 1f || pixel.b > 1f || pixel.a > 1f ? 1f / 255f : 1f;
				red.Add( pixel.r * scale );
				green.Add( pixel.g * scale );
				blue.Add( pixel.b * scale );
				alpha.Add( pixel.a * scale );
			}
		}
		return _pictures.Judge( red, green, blue, alpha );
	}

	// How many of <paramref name="path"/> you wear
	int Wearing( string path )
	{
		var count = 0;
		foreach ( var worn in _dresser.Cosmetics.Worn )
			if ( worn.Item == path ) count++;
		return count;
	}

	void Wear( PicassoCosmeticItem item )
	{
		if ( !_dresser.CanPutOn( item ) )
		{
			// Full: the count says so, and a toast says what to do
			_count.SetClass( "full", true );
			PicassoToasts.Show( this, "You're wearing " + _dresser.Rules.Cap + ": take one off first", "error", "", null );
			return;
		}

		_editor.BeforeChange();
		var index = _dresser.Wear( item );
		_editor.Pick( index );
		ShowItems();
		System.Action undo = () =>
		{
			if ( index >= 0 && index < _dresser.Cosmetics.Worn.Count ) _dresser.TakeOff( index );
			_editor.Pick( -1 );
			ShowWorn();
		};
		var back = index >= 0 && index < _dresser.Cosmetics.Worn.Count && _dresser.Cosmetics.Worn[index].Avatar;
		PicassoToasts.Show( this, (back ? "Put back " : "Put on ") + item.Title, "ok", "Undo", undo );
	}

	// Along the bottom: the picked item's strip (only while one is picked), the Worn row and the hint under it; over
	// them, what the gizmo is doing
	void BuildBar()
	{
		_status = AddChild( new Sandbox.UI.Label( "" ) );
		_status.AddClass( "status" );

		var dock = AddChild<Sandbox.UI.Panel>( "worn-dock" );
		BuildStrip( dock );

		_bar = dock.AddChild<Sandbox.UI.Panel>( "worn-bar" );
		var worn = _bar.AddChild<Sandbox.UI.Panel>( "bar-group" );
		worn.AddChild( new Sandbox.UI.Label( "Worn" ) ).AddClass( "bar-type" );
		_count = worn.AddChild( new Sandbox.UI.Label( "" ) );
		_count.AddClass( "count" );
		_count.Tooltip = "Yours, of the most you can add (your avatar's items aside)";
		_count.TooltipClass = "picasso-tooltip";
		_slotRow = _bar.AddChild<Sandbox.UI.Panel>( "slots" );

		_offChip = _bar.AddChild<Sandbox.UI.Panel>( "off-chip" );
		_offText = _offChip.AddChild( new Sandbox.UI.Label( "" ) );
		_offText.AddClass( "off-chip-text" );
		_offChip.Tooltip = "Your avatar's items you took off: click to put one back";
		_offChip.TooltipClass = "picasso-tooltip";
		System.Action off = OffMenu;
		_offChip.AddEventListener( "onclick", off );

		System.Action more = BarMenu;
		_bar.AddChild( new PicassoIconButton( "more", "More", "", more ) ).AddClass( "bar-more" );

		_hint = dock.AddChild( new Sandbox.UI.Label( "Click a part to add clothes. Click something you wear to change it." ) );
		_hint.AddClass( "bar-hint" );
		_pose = Math.Max( 0, _dresser.Poses.All.IndexOf( _dresser.Pose ) );
	}

	// The picked item's strip: its name, Colour, Fit to body, Take off and the ... menu of its other actions
	void BuildStrip( Sandbox.UI.Panel dock )
	{
		_strip = dock.AddChild<Sandbox.UI.Panel>( "picked-strip" );
		_wornName = _strip.AddChild( new Sandbox.UI.Label( "" ) );
		_wornName.AddClass( "worn-name" );

		_colourChip = _strip.AddChild<Sandbox.UI.Panel>( "strip-chip" );
		_colourChip.AddChild( new Sandbox.UI.Label( "Colour" ) ).AddClass( "strip-chip-text" );
		_colourChip.Tooltip = "Its colour and skins";
		_colourChip.TooltipClass = "picasso-tooltip";
		System.Action colour = () =>
		{
			var open = !_painter.IsOpen;
			// The picker covers the colour panel's place: it steps aside
			if ( open ) CloseShelf();
			_painter.SetOpen( open );
		};
		_colourChip.AddEventListener( "onclick", colour );

		// Fit to body: on, auto-fit fits it and keeps it out of the skin; off, it stays exactly where you put it
		_fitGroup = _strip.AddChild<Sandbox.UI.Panel>( "strip-fit" );
		_fitGroup.AddChild( new Sandbox.UI.Label( "Fit to body" ) ).AddClass( "strip-chip-text" );
		_fitToggle = _fitGroup.AddChild( new PicassoToggle() );
		System.Action<bool> fit = on => _editor.SetFree( !on );
		_fitToggle.Changed = fit;
		System.Action flip = () => _fitToggle.Flip();
		_fitGroup.AddEventListener( "onclick", flip );
		_fitGroup.Tooltip = "On: fitted to your body and kept out of the skin, your move, turn and size on top. Off: stays exactly where you put it (F)";
		_fitGroup.TooltipClass = "picasso-tooltip";

		System.Action takeOff = () => _editor.TakeOff();
		_strip.AddChild( new PicassoIconButton( "take-off", "Take off", "Del", takeOff ) );
		System.Action more = PickedMenu;
		_strip.AddChild( new PicassoIconButton( "more", "More", "", more ) );
		_strip.SetClass( "hidden", true );
	}

	// The bar's ... menu: the pose your character holds, and every cosmetic as code
	void BarMenu()
	{
		var menu = PicassoContextMenu.OpenAt( this, Mouse.Position );
		System.Action<PicassoContextMenu> poses = FillPoses;
		menu.AddSubmenu( "", "Pose: " + _dresser.Pose.Name, poses );
		menu.AddSeparator();
		System.Action code = OpenCode;
		menu.Add( "code", "Edit your cosmetics as code", "", true, "", code );
	}

	void FillPoses( PicassoContextMenu menu )
	{
		List<PicassoPose> poses = _dresser.Poses.All;
		for ( int i = 0; i < poses.Count; i++ )
		{
			var number = i;
			System.Action pick = () => SetPose( number );
			menu.Add( i == _pose ? "check" : "", poses[i].Name, "", true, "", pick );
		}
	}

	void SetPose( int at )
	{
		var poses = _dresser.Poses.All;
		if ( at < 0 || at >= poses.Count ) return;
		_pose = at;
		_dresser.Pose = poses[_pose];
		PicassoUiMemory.Set( "dresser/pose", _dresser.Pose.Name );
	}

	void OpenCode()
	{
		Game.ActiveScene.GetSystem<PicassoAppearanceCodeSystem>().Open( "cosmetics" );
	}

	// The strip's ... menu: the picked item's actions the strip doesn't show, and the code
	void PickedMenu()
	{
		var index = _editor.Picked;
		var worn = _dresser.Cosmetics.Worn;
		if ( index < 0 || index >= worn.Count ) return;
		var item = _dresser.Catalog.Resolve( worn[index].Item );
		var menu = PicassoContextMenu.OpenAt( this, Mouse.Position );
		menu.AddHeading( item is not null ? item.Title : "Cosmetic" );
		System.Action move = () => EditCosmetic( index, false );
		menu.Add( "edit", "Move, turn, size", "G", true, "", move );
		AddItemExtras( menu, index );
		menu.AddSeparator();
		System.Action code = OpenCode;
		menu.Add( "code", "Edit your cosmetics as code", "", true, "", code );
	}

	// "n off" clicked: your avatar's taken-off items, each put back with a click
	void OffMenu()
	{
		var removed = _dresser.AvatarRemoved;
		if ( removed.Count == 0 ) return;
		var menu = PicassoContextMenu.OpenAt( this, Mouse.Position );
		menu.AddHeading( "Put back" );
		for ( int i = 0; i < removed.Count; i++ )
		{
			var at = i;
			var item = _dresser.Catalog.Resolve( removed[i] );
			System.Action back = () => PutBack( at );
			menu.Add( "add", item is not null ? item.Title : "Avatar item", "", item is not null, "Not loaded here", back );
		}
	}

	void PickSlot( int index )
	{
		if ( index < 0 || index >= _dresser.Cosmetics.Worn.Count ) return;
		_editor.Pick( index == _editor.Picked ? -1 : index );
	}

	// Puts the nth taken-off avatar item back on, with an Undo toast that takes it off again
	void PutBack( int at )
	{
		var removed = _dresser.AvatarRemoved;
		if ( at < 0 || at >= removed.Count ) return;
		var item = _dresser.Catalog.Resolve( removed[at] );
		if ( item is null ) return;
		Wear( item );
		ShowWorn();
	}

	// Right-click on a worn slot: that cosmetic's actions, taking it off first among them (with Undo)
	void SlotMenu( int index )
	{
		var worn = _dresser.Cosmetics.Worn;
		if ( index < 0 || index >= worn.Count ) return;
		var item = _dresser.Catalog.Resolve( worn[index].Item );
		var menu = PicassoContextMenu.OpenAt( this, Mouse.Position );
		menu.AddHeading( item is not null ? item.Title : "Cosmetic" );
		System.Action off = () => TakeOffSlot( index );
		menu.Add( "take-off", "Take off", "Del", true, "", off );
		menu.AddSeparator();
		System.Action move = () => EditCosmetic( index, false );
		menu.Add( "edit", "Move, turn, size", "G", true, "", move );
		var free = worn[index].Free;
		System.Action placement = () =>
		{
			_editor.Pick( index );
			_editor.SetFree( !free );
			ShowWorn();
		};
		menu.Add( free ? "pin" : "unlock", free ? "Fit to body" : "Stop fitting to body", "F", _dresser.CanPlaceFreely( index ), "Clothes that bend with the body always fit it", placement );
		System.Action colour = () => EditCosmetic( index, true );
		menu.Add( "colour", "Colour and skins", "", true, "", colour );
		AddItemExtras( menu, index );
	}

	// Duplicate, and back to original: what the slot's menu and the strip's ... menu both end with
	void AddItemExtras( PicassoContextMenu menu, int index )
	{
		System.Action duplicate = () =>
		{
			if ( index < 0 || index >= _dresser.Cosmetics.Worn.Count ) return;
			var copy = Json.Deserialize<PicassoCosmetic>( Json.Serialize( _dresser.Cosmetics.Worn[index] ) );
			copy.Avatar = false;
			_dresser.Cosmetics.Worn.Add( copy );
			_dresser.Save();
			ShowWorn();
		};
		menu.Add( "duplicate", "Duplicate", "Shift+D", _dresser.CanWear, "You're wearing as many as you can", duplicate );
		menu.AddSeparator();
		System.Action original = () =>
		{
			PicassoOriginals.ResetCosmetic( Game.ActiveScene, index, this );
			ShowWorn();
		};
		menu.Add( "restore", "Back to original", "", PicassoOriginals.CosmeticChanged( Game.ActiveScene, index ), "It is original already", original );
	}

	// Takes off the cosmetic in slot index (picked or not), with an Undo toast that puts it back in its place
	void TakeOffSlot( int index )
	{
		var worn = _dresser.Cosmetics.Worn;
		if ( index < 0 || index >= worn.Count ) return;
		var was = worn[index];
		_editor.Pick( -1 );
		_dresser.TakeOff( index );
		ShowWorn();
		System.Action undo = () =>
		{
			_dresser.Cosmetics.Worn.Insert( Math.Min( index, _dresser.Cosmetics.Worn.Count ), was );
			_dresser.Save();
			ShowWorn();
		};
		PicassoToasts.Show( this, "Taken off", "info", "Undo", undo );
	}

	// The Worn row: your avatar's items (marked), then yours, then the free slots up to the cap, each slot its item's
	// picture, the picked one ringed; "n off" while avatar items are taken off; the picked one's strip
	void ShowWorn()
	{
		_shownChanges = _dresser.Changes;
		var worn = _dresser.Cosmetics.Worn;
		var removed = _dresser.AvatarRemoved;
		var picked = _editor.Picked;

		_slotIndex.Clear();
		for ( int i = 0; i < worn.Count; i++ )
			if ( worn[i].Avatar ) _slotIndex.Add( i );
		for ( int i = 0; i < worn.Count; i++ )
			if ( !worn[i].Avatar ) _slotIndex.Add( i );
		var own = PicassoAvatarClothes.OwnCount( worn );
		for ( int i = own; i < _dresser.Rules.Cap; i++ ) _slotIndex.Add( -1 );
		while ( _slots.Count < _slotIndex.Count ) AddSlot();
		for ( int i = 0; i < _slots.Count; i++ )
		{
			var shown = i < _slotIndex.Count;
			_slots[i].SetClass( "hidden", !shown );
			if ( shown ) ShowSlot( _slots[i], _slotIndex[i], picked );
		}

		_offChip.SetClass( "hidden", removed.Count == 0 );
		_offText.Text = removed.Count + " off";

		var hasPicked = picked >= 0 && picked < worn.Count;
		var pickedItem = hasPicked ? _dresser.Catalog.Resolve( worn[picked].Item ) : null;
		_wornName.Text = pickedItem is not null ? pickedItem.Title : "Cosmetic";
		_strip.SetClass( "hidden", !hasPicked );
		SetClass( "has-picked", hasPicked );
		_callouts.BottomClear = hasPicked ? PickedClear : BarClear;
		_count.Text = own + " / " + _dresser.Rules.Cap;
		_count.SetClass( "full", false );
		_painter.Show( picked );
		if ( _shelf >= 0 ) ShowItems();
	}

	// One slot: worn entry <paramref name="index"/> (-1 for a free one); your avatar's items carry the person mark
	void ShowSlot( Sandbox.UI.Panel slot, int index, int picked )
	{
		var worn = _dresser.Cosmetics.Worn;
		var filled = index >= 0 && index < worn.Count;
		var item = filled ? _dresser.Catalog.Resolve( worn[index].Item ) : null;
		var avatar = filled && worn[index].Avatar;
		slot.SetClass( "filled", filled );
		slot.SetClass( "avatar", avatar );
		slot.SetClass( "picked", filled && index == picked );
		var title = item is not null ? item.Title : avatar ? "Avatar item" : "Cosmetic";
		if ( avatar ) slot.Tooltip = title + " (your avatar's)";
		else slot.Tooltip = filled ? title : "A free slot: click a part's label to put something on";
		if ( item is not null ) slot.Style.SetBackgroundImage( item.Picture == PicassoCosmeticPicture.Failed ? PartBadge( item.Shelf ) : item.Icon );
		else slot.Style.BackgroundImage = null;
	}

	void AddSlot()
	{
		var number = _slots.Count;
		var slot = _slotRow.AddChild<Sandbox.UI.Panel>( "slot" );
		slot.TooltipClass = "picasso-tooltip";
		PicassoIcons.Add( slot, "person" ).AddClass( "avatar-mark" );
		System.Action pick = () => PickSlot( number < _slotIndex.Count ? _slotIndex[number] : -1 );
		slot.AddEventListener( "onclick", pick );
		System.Action menu = () => SlotMenu( number < _slotIndex.Count ? _slotIndex[number] : -1 );
		slot.AddEventListener( "onrightclick", menu );
		_slots.Add( slot );
	}

	void Changed()
	{
		_unsaved = true;
		_changedAt = RealTime.Now;
	}

	public override void Tick()
	{
		base.Tick();
		var text = _search.Text ?? "";
		if ( text != _typed )
		{
			_typed = text;
			_typedAt = RealTime.Now;
		}
		// The stock shelves filter at once; the Workshop is asked once typing rests
		if ( _shelf >= 0 && text != _searched && (!_workshop || RealTime.Now - _typedAt > TypingRestSeconds) ) ShowItems();
		FollowFetch();
		// A Workshop page came in
		if ( _shelf >= 0 && _workshop && _dresser.Catalog.WorkshopVersion != _workshopShown ) ShowWorkshop();
		TurnNext();
		CheckPictures();
		// Saved elsewhere (avatar items adopted as the game dresses you, the 3D menu, a loadout): the bars follow
		if ( _dresser.Changes != _shownChanges ) ShowWorn();
		PlaceMenu();
		// One panel at a time on that side: the picker covers the colour panel's place
		_painter.SetClass( "tucked", _shelf >= 0 );
		// The picker stands where the labels are: they step back while it is open (Go back brings them again)
		_callouts.SetClass( "behind-picker", _shelf >= 0 );
		_editor.Tick();
		var status = _editor.Status;
		var picked = _editor.Picked;
		var worn = _dresser.Cosmetics.Worn;
		var canFree = picked >= 0 && picked < worn.Count && _dresser.CanPlaceFreely( picked );
		_fitGroup.SetClass( "hidden", !canFree );
		if ( canFree ) _fitToggle.Set( !worn[picked].Free, false );
		_colourChip.SetClass( "on", _painter.IsOpen );
		if ( status == "" && picked >= 0 ) status = canFree ? "G to move, R to turn, S to size, F for Fit to body, Ctrl+Z to undo" : "G to move, R to turn, S to size, Ctrl+Z to undo";
		_status.Text = status;
		_status.SetClass( "hidden", _status.Text == "" );
		if ( _unsaved && RealTime.Now - _changedAt > SaveDelaySeconds ) SaveNow();
	}

	// The picker beside its label, on the side away from the body, kept on screen
	void PlaceMenu()
	{
		if ( _shelf < 0 ) return;

		var scale = ScaleFromScreen;
		var badge = _callouts.TagRect( _shelf );
		var width = _menu.Box.Rect.Width * scale;
		var height = _menu.Box.Rect.Height * scale;
		var screenWidth = Box.Rect.Width * scale;
		var screenHeight = Box.Rect.Height * scale;
		var onLeft = (badge.Left + badge.Right) * 0.5f < Box.Rect.Width * 0.5f;

		var left = onLeft ? badge.Left * scale - MenuGap - width : badge.Right * scale + MenuGap;
		var top = Math.Clamp( badge.Top * scale - 24f, EdgeGap, MathF.Max( EdgeGap, screenHeight - height - EdgeGap ) );
		left = Math.Clamp( left, LeftClear, MathF.Max( LeftClear, screenWidth - width - EdgeGap ) );
		_menu.Style.Left = Sandbox.UI.Length.Pixels( left );
		_menu.Style.Top = Sandbox.UI.Length.Pixels( top );
	}

	public override void OnDeleted()
	{
		base.OnDeleted();
		_turntables.Clear();
		PicassoKeepClear.Clear( this );
		_editor.Clear();
		_dresser.Posing = false;
		_dresser.Outline( -1 );
		if ( _unsaved ) SaveNow();
	}

	void SaveNow()
	{
		_unsaved = false;
		_dresser.Save();
	}
}
