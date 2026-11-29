/// <summary>
/// The Workshop: a floating window over the 3D view (<see cref="PicassoWindow"/>, title "Workshop", dragged by its title
/// bar, sized from its edges, kept in <c>picasso/workshop-window.json</c>), so your character stays in sight beside it.
/// - Browse: one bar with the search (words and filters, <see cref="PicassoWorkshopFilterBar"/>, / focuses it; "Fits my
///   character" lives in its filter sheet), the sort icon (a menu: Top, New) and Your shares; under it the kinds (All,
///   Outfits, Effects, Skins, Poses, Stickers; Skins shows a row of chips for Skins, Finishes and View models), then a grid of roomy cards
///   (<see cref="PicassoWorkshopCard"/>: votes and stars on each), 24 a page; the footer counts them, pages them and
///   holds Publish, the primary, bottom right. Arrows move through the grid, Enter opens, Page Up/Down turn pages.
/// - A card opens its share page in the window (<see cref="PicassoWorkshopPreview"/>: Try on, Wear, Copy, votes,
///   ratings and reviews); the back arrow left of its title (or Escape) returns to the grid. "Your shares" (with your
///   linked computers) and an author's profile open the
///   same way.
/// - Loading shows skeleton cards; an empty or unreachable workshop says what to do. Answers show as toasts.
/// - Offline (<see cref="PicassoWorkshopSystem.Online"/>: the Picasso workshop server doesn't answer): the grid shows a
///   calm offline state with a small Try again (as often as the back-off allows), the title bar's chip says "Offline",
///   and everything that needs the server (Publish, linked computers, votes, reports, reviews, fetching a share) is off with the
///   reason; Your shares and everything kept stays usable. It comes back by itself, without reopening.
/// Everything you take (Wear, Copy) is copied into your own library, so it stays yours whatever becomes of the share.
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

	/// <summary>The order "Most reviewed" (the listing's own orders are <see cref="PicassoShareRules"/>' Top and Newest).</summary>
	public const string MostReviewed = "reviewed";

	const string StyleSheetPath = "/Code/Features/Workshop/PicassoWorkshopPage.scss";
	const string ControlsStyleSheet = "/Code/Core/Controls/PicassoControls.scss";
	const string WindowPath = "picasso/workshop-window.json";
	const string GridView = "grid";
	const string MineView = "mine";
	const string ProfileView = "profile";
	const string DevicesView = "devices";
	const string ProfileUrl = "https://sbox.game/u/";
	// Cards a page shows; cards "Your shares" and profiles add each time you scroll near their end
	const int CardsAPage = 24;
	// Pixels from a list's end where the next cards load
	const float LoadNearEnd = 200f;

	PicassoWorkshopSystem _workshop;
	PicassoOutfitSystem _outfits;
	PicassoEffectsSystem _effects;
	PicassoWorkshopApply _apply;
	PicassoShareRules _rules;
	PicassoWorkshopTryOn _tryOn;
	PicassoWorkshopMine _mine;
	PicassoWindow _window;
	PicassoWorkshopFilterBar _filters;
	PicassoSegmented _kind;
	// Under Skins: "" (all three), "skins", "finishes" or "viewmodels"
	string _skinKind = "";
	Sandbox.UI.Panel _skinKinds;
	PicassoCharacterWatch _watch;
	PicassoViewModelSystem _viewModels;
	int _watchShown = -1;
	// Top or Newest (PicassoShareRules), picked in the sort icon's menu
	string _order = PicassoShareRules.Top;
	PicassoIconButton _sort;
	PicassoPager _pager;
	PicassoWorkshopPreview _preview;
	Sandbox.UI.Panel _browse;
	Sandbox.UI.Panel _controls;
	Sandbox.UI.Panel _body;
	Sandbox.UI.Label _count;
	PicassoButton _mineButton;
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
	// Each share's score as last shown (cards count from it to the new one), and the cards' 3D previews kept across
	// rebuilds (by share and model; a vote rebuilds the grid without remaking its scenes)
	Dictionary<string, int> _scores = new Dictionary<string, int>();
	PicassoTurntableShelf _turntables = new PicassoTurntableShelf();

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
		_watch = scene.GetSystem<PicassoCharacterWatch>();
		_viewModels = scene.GetSystem<PicassoViewModelSystem>();
		_answersShown = _workshop.Answers;
		StyleSheet.Load( ControlsStyleSheet );
		StyleSheet.Load( StyleSheetPath );
		AddClass( "picasso-workshop-host" );
		System.Action<PicassoKey> key = OnKey;
		World.Key = key;

		_window = AddChild( new PicassoWindow( "Workshop", WindowPath, 760f, 520f, 1120f, 800f, true ) );
		System.Action fold = () => PicassoMenuSection.Fold( this );
		_window.AddClose( fold );
		var root = _window.Body;
		root.AddClass( "picasso-workshop" );

		_browse = root.AddChild<Sandbox.UI.Panel>( "ws-browse" );
		var bar = _browse.AddChild<Sandbox.UI.Panel>( "ws-bar" );
		_filters = bar.AddChild( new PicassoWorkshopFilterBar( _workshop ) );
		// "Most reviewed" stays out while reviews are hidden from the interface
		var keptOrder = PicassoUiMemory.Get( "workshop/order", PicassoShareRules.Top );
		_order = keptOrder == PicassoShareRules.Newest ? keptOrder : PicassoShareRules.Top;
		System.Action sort = OpenSort;
		_sort = bar.AddChild( new PicassoIconButton( "sort", SortName(), "", sort ) );
		_sort.AddClass( "ws-sort" );
		System.Action mine = () => ShowView( MineView );
		_mineButton = bar.AddChild( new PicassoButton( "Your shares", "ghost", mine ) );
		_mineButton.AddClass( "ws-mine" );
		_mineButton.Tooltip = "What you published, your things to publish and your linked computers";

		_controls = _browse.AddChild<Sandbox.UI.Panel>( "ws-controls" );
		_kind = _controls.AddChild( new PicassoSegmented() );
		_kind.AddClass( "ws-kinds" );
		_kind.Add( "", "All", "", "Everything" );
		_kind.Add( "outfits", "Outfits", "", "Whole looks for a character" );
		_kind.Add( "effects", "Effects", "", "Effects for your body and for weapons" );
		_kind.Add( "skins", "Skins", "", "Weapon and cosmetic skins, weapon finishes and view models" );
		_kind.Add( "poses", "Poses", "", "Poses made joint by joint, with their props" );
		_kind.Add( "stickers", "Stickers", "", "Sticker designs to place on anything" );
		// Finishes and View models were kinds of their own: a kept one opens Skins on its chip
		var keptKind = PicassoUiMemory.Get( "workshop/group", "" );
		_skinKind = PicassoUiMemory.Get( "workshop/skins", "" );
		if ( keptKind == "finishes" || keptKind == "viewmodels" )
		{
			_skinKind = keptKind;
			keptKind = "skins";
		}
		if ( _skinKind != "skins" && _skinKind != "finishes" && _skinKind != "viewmodels" ) _skinKind = "";
		_kind.Set( keptKind == "outfits" || keptKind == "effects" || keptKind == "skins" || keptKind == "poses" || keptKind == "stickers" ? keptKind : "", false );
		System.Action<string> kindPicked = k =>
		{
			PicassoUiMemory.Set( "workshop/group", k );
			TurnTo( 0 );
		};
		_kind.Changed = kindPicked;
		// Under Skins only: which of its three
		_skinKinds = _controls.AddChild<Sandbox.UI.Panel>( "ws-skin-kinds" );
		SkinKind( "", "All", "Skins, finishes and view models" );
		SkinKind( "skins", "Skins", "Weapon and cosmetic skins" );
		SkinKind( "finishes", "Finishes", "Weapon finishes" );
		SkinKind( "viewmodels", "View models", "First-person arms skins and effects" );

		_mine = new PicassoWorkshopMine( this, _workshop, _outfits, _effects );
		_body = _browse.AddChild<Sandbox.UI.Panel>( "ws-body picasso-scroll" );

		var foot = _browse.AddChild<Sandbox.UI.Panel>( "ws-foot" );
		_count = foot.AddChild( new Sandbox.UI.Label( "" ) );
		_count.AddClass( "ws-count" );
		_pager = foot.AddChild( new PicassoPager() );
		System.Action<int> turn = TurnTo;
		_pager.Changed = turn;
		foot.AddChild<Sandbox.UI.Panel>( "ws-spacer" );
		System.Action publish = () => OpenPublish( "", "" );
		_publish = foot.AddChild( new PicassoButton( "Publish", "primary", publish ) );

		_preview = root.AddChild( new PicassoWorkshopPreview( this, _workshop ) );
		// The list page you left
		_page = PicassoUiMemory.GetNumber( "workshop/page", 0 );
		_workshop.Refresh();
		ShowAgain();
	}

	// The sort icon's name: what it sorts by now
	string SortName() => _order == PicassoShareRules.Newest ? "Sort: newest first" : "Sort: most votes first";

	// The sort icon's menu: Top or New, the one in use checked
	void OpenSort()
	{
		var menu = PicassoContextMenu.OpenAt( this, Mouse.Position );
		menu.AddHeading( "Sort" );
		System.Action top = () => SetOrder( PicassoShareRules.Top );
		menu.Add( _order == PicassoShareRules.Top ? "check" : "", "Top: most votes first", "", true, "", top );
		System.Action newest = () => SetOrder( PicassoShareRules.Newest );
		menu.Add( _order == PicassoShareRules.Newest ? "check" : "", "New: newest first", "", true, "", newest );
	}

	void SetOrder( string order )
	{
		if ( order == _order ) return;
		_order = order;
		PicassoUiMemory.Set( "workshop/order", order );
		_sort.Rename( SortName() );
		TurnTo( 0 );
	}

	// One chip of the row under Skins
	List<Sandbox.UI.Label> _skinChips = new List<Sandbox.UI.Label>();
	List<string> _skinChipKinds = new List<string>();

	void SkinKind( string kind, string label, string hint )
	{
		var chip = _skinKinds.AddChild( new Sandbox.UI.Label( label ) );
		chip.AddClass( "chip" );
		chip.AddClass( "plain" );
		chip.Tooltip = hint;
		chip.TooltipClass = "picasso-tooltip";
		System.Action pick = () =>
		{
			if ( kind == _skinKind ) return;
			_skinKind = kind;
			PicassoUiMemory.Set( "workshop/skins", kind );
			TurnTo( 0 );
		};
		chip.AddEventListener( "onclick", pick );
		_skinChips.Add( chip );
		_skinChipKinds.Add( kind );
	}

	/// <summary>Opens your linked computers (from Your shares).</summary>
	public void OpenDevices()
	{
		_workshop.CloudDevicesRefresh();
		ShowView( DevicesView );
	}

	/// <summary>How many kinds the workshop keeps.</summary>
	public const int KindCount = 10;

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
		}
		return "";
	}

	/// <summary>The window takes the mouse over all of it.</summary>
	public Sandbox.UI.Panel MouseOwner => _window;

	/// <summary>The floating window (probes move and size it).</summary>
	public PicassoWindow Window => _window;

	/// <summary>The workshop it shows.</summary>
	public PicassoWorkshopSystem Workshop => _workshop;

	/// <summary>The courtesy word check every text field here uses (made once per window).</summary>
	public PicassoProfanity Profanity
	{
		get
		{
			if ( _profanity is null ) _profanity = new PicassoProfanity( new PicassoProfanityWords() );
			return _profanity;
		}
	}

	/// <summary>The courtesy link check for what is published from here (the workshop's one, made on first use).</summary>
	public PicassoLinks Links => _workshop.Links;

	/// <summary>How far (pixels) the camera moves your character from the middle of a <paramref name="width"/> screen, to stand beside the window.</summary>
	public float CharacterShift( float from, float width ) => _window.CharacterShift( from, width );

	/// <summary>Go back: closes the search's suggestions or filters, the share page, "Your shares" or a profile; false when none was open (the window closes).</summary>
	public bool Back()
	{
		if ( _filters.Dismiss() ) return true;
		if ( _preview.Showing is not null )
		{
			Pick( null );
			return true;
		}
		if ( _view == GridView ) return false;
		ShowView( _view == DevicesView ? MineView : GridView );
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
		PicassoWorkshopCard.ReleasePosePictures( null );
	}

	/// <summary>
	/// The score the grid last showed for share <paramref name="id"/> (<paramref name="now"/> the first time), and
	/// <paramref name="now"/> remembered as shown: a card made again counts from the old score to the new.
	/// </summary>
	public float ScoreShown( string id, int now )
	{
		var before = _scores.ContainsKey( id ) ? _scores[id] : now;
		_scores[id] = now;
		return before;
	}

	/// <summary>
	/// The 3D preview for <paramref name="share"/>'s card (<see cref="PicassoWorkshopApply.PreviewModel"/>), kept across
	/// rebuilds; null when it has no model this game knows or the model doesn't load.
	/// </summary>
	public PicassoTurntable Turntable( PicassoShare share ) => _turntables.Take( share.Id, _apply.PreviewModel( share ) );

	void OnKey( PicassoKey key )
	{
		var button = key.Button;
		if ( (button == "f" && key.Ctrl) || button == "/" )
		{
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

	// Cards in the grid's first row: as many as share the first card's top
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

	void ShowView( string view )
	{
		_view = view;
		if ( view != ProfileView ) _author = "";
		_shown = CardsAPage;
		if ( _preview.Showing is not null ) Pick( null );
		ShowAgain();
		_body.ScrollOffset = Vector2.Zero;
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
			if ( _filters.Changes != _filtersShown ) _page = 0;
			ShowAgain();
		}
		var linking = _workshop.CloudLinking ? 1 : 0;
		if ( _workshop.CloudPendingDevices != _pendingShown || linking != _linkingShown )
		{
			_pendingShown = _workshop.CloudPendingDevices;
			_linkingShown = linking;
			// A computer waiting for approval shows on Your shares, where Linked computers are
			var waiting = linking == 1 && _pendingShown > 0;
			_mineButton.Text = waiting ? "Your shares (" + _pendingShown + " waiting)" : "Your shares";
			// With device linking off the server lets a new computer in at once: nothing to approve, so no Linked computers
			if ( linking == 0 && _view == DevicesView ) ShowView( MineView );
			else if ( _view == MineView ) ShowAgain();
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
		// An outfit tried on ends once you switch character
		_tryOn.Follow();
		if ( _acting is not null ) ActWhenHere();
		if ( _opening != "" ) OpenWhenHere();

		// "Your shares" and profiles load more cards near their end
		var height = _body.Box.Rect.Height;
		if ( _view != GridView && _moreBelow && _body.ScrollSize.y > height && _body.ScrollOffset.y + height >= _body.ScrollSize.y - LoadNearEnd )
		{
			_shown += CardsAPage;
			ShowAgain();
		}
		FitCards();
	}

	// The cards share the body's width evenly, so no strip is left empty on the right: as many columns of at least
	// CardWidth as fit, each widened to fill. Walks body, grids (or sections holding grids) and cards without allocating,
	// and only restyles when the width or the number of cards changes.
	const float CardWidth = 248f;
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
		// A rebuilt grid has new card panels even when it holds as many
		var first = FirstCard( _body, 0 );
		if ( width == _fitWidth && count == _fitCount && first == _fitFirst ) return;
		_fitWidth = width;
		_fitCount = count;
		_fitFirst = first;
		// A card's 1px hairline sits outside its width, so the width set leaves room for it
		SizeCards( _body, 0, width - 2f );
	}

	static Sandbox.UI.Panel FirstCard( Sandbox.UI.Panel at, int depth )
	{
		for ( int i = 0; i < at.ChildrenCount; i++ )
		{
			var child = at.GetChild( i, false );
			if ( child.HasClass( "ws-card" ) ) return child;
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
			if ( child.HasClass( "ws-card" ) ) count++;
			else if ( depth < 2 ) count += CountCards( child, depth + 1 );
		}
		return count;
	}

	static void SizeCards( Sandbox.UI.Panel at, int depth, float width )
	{
		for ( int i = 0; i < at.ChildrenCount; i++ )
		{
			var child = at.GetChild( i, false );
			if ( child.HasClass( "ws-card" ) ) child.Style.Width = Sandbox.UI.Length.Pixels( width );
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

	// The grid while the workshop server doesn't answer: a calm state, a small Try again, Your shares still there
	void ShowOffline()
	{
		_count.Text = "Offline";
		var empty = _body.AddChild<Sandbox.UI.Panel>( "picasso-empty" );
		empty.AddClass( "ws-offline" );
		empty.AddChild<Sandbox.UI.Panel>( "ws-badge" );
		empty.AddChild( new Sandbox.UI.Label( "The workshop is offline" ) ).AddClass( "empty-title" );
		empty.AddChild( new Sandbox.UI.Label( "The Picasso workshop server isn't answering right now, so browsing, publishing, votes and reviews wait until it's back. Everything else in Picasso works as usual, and so does everything you kept. This comes back by itself." ) ).AddClass( "empty-text" );
		var actions = empty.AddChild<Sandbox.UI.Panel>( "ws-offline-actions" );
		var checking = _workshop.CheckingOnline;
		System.Action again = _workshop.TryAgain;
		var retry = actions.AddChild( new PicassoButton( checking ? "Checking…" : "Try again", "secondary", again ) );
		retry.SetEnabled( _workshop.CanTryAgain, checking ? "Checking whether it's back" : "Checked a moment ago: it checks again by itself" );
		System.Action mine = () => ShowView( MineView );
		actions.AddChild( new PicassoButton( "Your shares", "ghost", mine ) );
	}

	// A toast for what the workshop or an action said: green for what worked, red for what didn't
	void Toast( string message )
	{
		if ( string.IsNullOrEmpty( message ) ) return;
		var kind = message.EndsWith( "…" ) || message.StartsWith( PicassoCloudReach.Reason ) ? "info" : "error";
		foreach ( var good in new string[] { "Published", "Saved", "Wearing", "Using", "Took off", "Forked", "Copied", "Deleted", "Unpublished", "Thanks", "Trying", "Kept", "Stopped", "Showing", "Voted", "Review", "Your review" } )
			if ( message.StartsWith( good ) ) kind = "ok";
		if ( message.IndexOf( "” is in your" ) >= 0 || message.IndexOf( "” is on your" ) >= 0 || PicassoWorkshopPublish.Succeeded( message ) ) kind = "ok";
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
		var skins = _view == GridView && _kind.Value == "skins";
		_skinKinds.SetClass( "hidden", !skins );
		for ( int i = 0; i < _skinChips.Count; i++ ) _skinChips[i].SetClass( "on", _skinChipKinds[i] == _skinKind );
		_armsShown = MyArms();

		var sharing = _preview.Showing is not null;
		_browse.SetClass( "hidden", sharing );
		var grid = _view == GridView;
		_filters.Parent.SetClass( "hidden", !grid );
		_controls.SetClass( "hidden", !grid );
		var scroll = _body.ScrollOffset;
		_turntables.Hold();
		// Items the last showing didn't read may go (a few recent ones stay): the cards below read what they show
		_workshop.SweepItems();
		_body.DeleteChildren( true );
		_cards.Clear();
		var cursor = _cursor;
		_cursor = -1;
		_moreBelow = false;
		_count.Text = "";
		_pager.Set( 0, 1 );
		_pager.SetClass( "hidden", true );

		if ( _view == ProfileView ) ShowProfile();
		else if ( _view == MineView ) ShowMine();
		else if ( _view == DevicesView ) ShowDevices();
		else if ( !_workshop.Online ) ShowOffline();
		else if ( _workshop.Loading ) Skeletons();
		else if ( _workshop.ListingError != "" && _workshop.Find( new PicassoShareQuery() ).Count == 0 )
		{
			System.Action retry = _workshop.Refresh;
			var code = _workshop.CloudDeviceCode;
			Empty( "Couldn't load the workshop", _workshop.ListingError + (code == "" ? "" : " This computer's code: " + code + "."), "Try again", retry );
		}
		else ShowShares();
		_body.ScrollOffset = scroll;
		if ( cursor >= 0 && _cards.Count > 0 ) MoveCursor( Math.Min( cursor, _cards.Count - 1 ) );
		_turntables.Sweep();
		// Pose pictures of shares no longer shown (the old cards are gone) are freed; the open share page keeps its own
		var shown = new HashSet<string>();
		foreach ( var card in _cards ) shown.Add( card.Share.Id );
		if ( _preview.Showing is not null ) shown.Add( _preview.Showing.Id );
		PicassoWorkshopCard.ReleasePosePictures( shown );
	}

	bool Searching() => _filters.Text.Trim() != "";

	// The search's filters and the order, the profile's author, with "this", "held" and "worn" made real
	PicassoShareQuery Query()
	{
		var query = new PicassoShareQuery();
		_filters.Fill( query );
		query.Order = _order == MostReviewed ? PicassoShareRules.Top : _order;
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
		if ( share.Kind != PicassoShareRules.OutfitKind ) return "";
		return PicassoCharacterBinding.Why( share.Model, MyModel() );
	}

	/// <summary>The kind filter a share falls under: "outfits", "effects", "skins", "finishes", "viewmodels", "poses" or "stickers".</summary>
	public static string GroupOf( string kind )
	{
		if ( kind == PicassoShareRules.OutfitKind ) return "outfits";
		if ( kind == PicassoShareRules.EffectKind || kind == PicassoShareRules.WeaponEffectKind ) return "effects";
		if ( kind == PicassoShareRules.SkinKind || kind == PicassoShareRules.CosmeticSkinKind ) return "skins";
		if ( kind == PicassoShareRules.ViewModelKind || kind == PicassoShareRules.ViewModelEffectKind ) return "viewmodels";
		if ( kind == PicassoShareRules.PoseKind ) return "poses";
		if ( kind == PicassoShareRules.StickerKind ) return "stickers";
		return "finishes";
	}

	// The grid's shares: the query's, in the kind picked (under Skins, the chip picked), most reviewed first when asked
	// (in place, keeping the order among equals)
	List<PicassoShare> Found()
	{
		var found = _workshop.Find( Query() );
		var group = _kind.Value;
		var kept = new List<PicassoShare>();
		foreach ( var share in found )
			if ( group == "" || InKind( GroupOf( share.Kind ), group ) ) kept.Add( share );
		if ( _order != MostReviewed ) return kept;
		for ( int i = 1; i < kept.Count; i++ )
		{
			var share = kept[i];
			var j = i - 1;
			while ( j >= 0 && kept[j].Ratings < share.Ratings )
			{
				kept[j + 1] = kept[j];
				j--;
			}
			kept[j + 1] = share;
		}
		return kept;
	}

	// Whether a share of <paramref name="shareGroup"/> (GroupOf) shows under the kind tab picked
	bool InKind( string shareGroup, string group )
	{
		if ( group != "skins" ) return shareGroup == group;
		if ( _skinKind != "" ) return shareGroup == _skinKind;
		return shareGroup == "skins" || shareGroup == "finishes" || shareGroup == "viewmodels";
	}

	// The kind picked, in words ("" for All)
	string KindWords()
	{
		var group = _kind.Value == "skins" && _skinKind != "" ? _skinKind : _kind.Value;
		return group == "viewmodels" ? "view models" : group;
	}

	void Skeletons()
	{
		_count.Text = "Loading…";
		var grid = _body.AddChild<Sandbox.UI.Panel>( "ws-grid" );
		for ( int i = 0; i < 8; i++ ) grid.AddChild( PicassoWorkshopCard.Skeleton() );
	}

	void ShowShares()
	{
		var found = Found();
		_count.Text = found.Count + (found.Count == 1 ? " share" : " shares");
		if ( found.Count == 0 )
		{
			if ( Searching() )
			{
				System.Action clear = _filters.Clear;
				Empty( "No matches", "Nothing matches “" + _filters.Text.Trim() + "”. Take a filter away, or clear the search.", "Clear search", clear );
				return;
			}
			System.Action publish = () => OpenPublish( "", "" );
			Empty( KindWords() == "" ? "Nothing here yet" : "No " + KindWords() + " yet", "Publish yours, and everyone can try it on.", "Publish", publish );
			return;
		}

		var pages = (found.Count + CardsAPage - 1) / CardsAPage;
		if ( _page >= pages ) _page = pages - 1;
		if ( _page < 0 ) _page = 0;
		var grid = _body.AddChild<Sandbox.UI.Panel>( "ws-grid" );
		for ( int i = _page * CardsAPage; i < found.Count && i < (_page + 1) * CardsAPage; i++ ) Card( grid, found[i] );
		PicassoMotion.Stagger( grid );
		_pager.Set( _page, pages );
		_pager.SetClass( "hidden", pages <= 1 );
	}

	// "Your shares": what you published (with its state), and your things to publish
	void ShowMine()
	{
		BackRow( "Your shares" );
		_moreBelow = _mine.Show( _body, _shown );
	}

	// Your linked computers: this one, the linked ones (remove), the waiting ones (approve with the code they show)
	void ShowDevices()
	{
		BackRow( "Linked computers" );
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
			waiting.AddChild( new Sandbox.UI.Label( "On a computer you already use, enter it in the Workshop under Your shares, Linked computers." ) ).AddClass( "ws-note" );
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

	void BackRow( string title )
	{
		var back = _body.AddChild<Sandbox.UI.Panel>( "ws-back" );
		System.Action goBack = () => ShowView( _view == DevicesView ? MineView : GridView );
		back.AddChild( new PicassoIconButton( "arrow-left", _view == DevicesView ? "Back to Your shares" : "Back to the Workshop", "Esc", goBack ) );
		if ( title != "" ) back.AddChild( new Sandbox.UI.Label( title ) ).AddClass( "ws-view-title" );
	}

	void ShowProfile()
	{
		var query = Query();
		query.Kind = "";
		query.WithUnlisted = _author == _workshop.Me;
		var found = _workshop.Find( query );
		var net = 0;
		foreach ( var share in found ) net += share.Score();

		BackRow( "" );
		var head = _body.AddChild<Sandbox.UI.Panel>( "ws-profile" );
		head.AddChild( new PicassoWorkshopAvatar( _author, _authorName, "large" ) );
		var text = head.AddChild<Sandbox.UI.Panel>( "profile-text" );
		var title = text.AddChild<Sandbox.UI.Panel>( "profile-title" );
		PicassoWorkshopAvatar.AddName( title, _author, _authorName, _authorRole, "profile-name" );
		text.AddChild( new Sandbox.UI.Label( found.Count + (found.Count == 1 ? " share, " : " shares, ") + (net > 0 ? "+" : "") + net + " net votes" ) ).AddClass( "profile-totals" );
		var links = text.AddChild<Sandbox.UI.Panel>( "profile-links" );
		System.Action steam = OpenSteamProfile;
		System.Action sbox = OpenSboxProfile;
		System.Action copy = () => ShowProfileLink( text );
		var steamButton = links.AddChild( new PicassoIconButton( "person", "Steam profile", "", steam ) );
		steamButton.SetEnabled( AuthorHere(), "They aren't on this server now" );
		links.AddChild( new PicassoButton( "s&box profile", "ghost", sbox ) );
		links.AddChild( new PicassoIconButton( "copy", "Profile link to copy", "", copy ) );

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

	/// <summary>A card for <paramref name="share"/> in <paramref name="grid"/>.</summary>
	public void Card( Sandbox.UI.Panel grid, PicassoShare share )
	{
		var picked = _preview.Showing is not null && _preview.Showing.Id == share.Id;
		_cards.Add( grid.AddChild( new PicassoWorkshopCard( this, share, TagOf( share ), picked ) ) );
	}

	/// <summary>An empty state in the list: the workshop's art, a title, what to do, and its action.</summary>
	public void Empty( string title, string text, string action, System.Action click )
	{
		var empty = _body.AddChild<Sandbox.UI.Panel>( "picasso-empty" );
		empty.AddChild<Sandbox.UI.Panel>( "ws-badge" );
		empty.AddChild( new Sandbox.UI.Label( title ) ).AddClass( "empty-title" );
		empty.AddChild( new Sandbox.UI.Label( text ) ).AddClass( "empty-text" );
		if ( action != "" ) empty.AddChild( new PicassoButton( action, "primary", click ) );
	}

	static void Note( Sandbox.UI.Panel parent, string text ) => parent.AddChild( new Sandbox.UI.Label( text ) ).AddClass( "ws-note" );

	/// <summary>
	/// What <paramref name="share"/> is for, in words: "Made for" its character (outfits) or arms (view model shares),
	/// "Any character" / "Any arms" when it fits all, else its weapon, cosmetic or body part.
	/// </summary>
	public string TagOf( PicassoShare share )
	{
		if ( share.Kind == PicassoShareRules.OutfitKind ) return share.Model == "" ? "Any character" : "Made for " + PicassoCharacterName.Of( share.Model );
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

	/// <summary>Opens the publish wizard on <paramref name="kind"/> ("" to pick) and one of your things of it (<paramref name="choice"/>, "" for the first).</summary>
	public void OpenPublish( string kind, string choice )
	{
		// Publish buttons elsewhere (Weapons, Poses, View model, Stickers) lead here: offline, it says why instead
		if ( !_workshop.Online )
		{
			Toast( _workshop.OfflineReason + ": publish once it's back." );
			return;
		}
		PicassoWorkshopPublish.Open( this, kind, choice );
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
		menu.Add( "add", "Add to my character", "", itemWhy == "", itemWhy, add );
		menu.Add( "take-off", "Take off", "", itemWhy == "", itemWhy, remove );
		menu.Add( "fork", "Fork", "", itemWhy == "", itemWhy, fork );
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
		if ( _rules.IsViewModel( kind ) ) return "“" + share.Name + "” stays in your view model skins: pick another one in View model.";
		if ( kind == PicassoShareRules.StickerKind ) return "“" + share.Name + "” stays in your sticker designs: remove it in Stickers.";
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
