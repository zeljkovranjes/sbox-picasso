/// <summary>
/// The Dresser workspace: the whole screen, your character in the middle (the menu's section rail hides while it is
/// open).
/// - Top bar, right: More (the pose your character holds, every cosmetic as code), the gizmo's mode (Move, Rotate,
///   Scale; G, R, S as in Blender) and the "Free placement" switch for the picked cosmetic (F).
/// - Left dock, the catalog: Stock | Workshop, a search field, the parts (All, Head, Face …) as words, the cards
///   (picture and name, a page at a time with a pager). A worn item carries a mark with how many you wear. Click one to
///   put it on (two hats are fine): it is picked at once, gizmo and all.
/// - Right side, two glass panels stacked: "Worn" (your s&box avatar's items, marked with the person icon, then yours,
///   each a row with its colour and take-off icons; "n / 8" yours, "n off" while avatar items are taken off), and, while
///   one is picked, the item's own panel: its part over its name, More (duplicate, code) and close, then three tabs
///   (remembered): Place (move, turn and size as numbers, or how to free clothes that bend with you), Colour
///   (<see cref="PicassoCosmeticPainter"/>) and Skins (<see cref="PicassoCosmeticSkins"/>).
/// - In 3D: the cosmetic under the mouse is outlined faintly, a click picks it, the gizmo moves, turns and sizes it
///   (see <see cref="PicassoCosmeticEditor"/>); while it works, what it is doing shows at the top of the 3D view.
/// Your character holds the picked pose (the default at first), the weapon put away, until the Dresser closes. Every
/// change shows at once and is saved half a second after the last. Escape cancels a gizmo move, clears the search,
/// lets the picked cosmetic go, then leaves the Dresser.
/// </summary>
public sealed class PicassoDresserPage : PicassoWorkspace
{
	const string StyleSheetPath = "/Code/Features/Dresser/PicassoDresserPage.scss";
	const float SaveDelaySeconds = 0.5f;
	const int CardsPerPage = 24;
	// The catalog's cards: at least this wide (UI units at 1080p) with this gap, as many to a row as the dock holds
	const float CardWidth = 92f;
	const float CardGap = 8f;
	// Number edits closer together than this are one undo step
	const float NumbersStepSeconds = 0.6f;
	// "All parts" in the catalog's part row
	const string AllParts = "";

	PicassoDresserSystem _dresser;
	Scene _scene;
	PicassoCosmeticEditor _editor;
	PicassoCosmeticPainter _painter;

	// The bar: the gizmo's modes as icon buttons (Move, Rotate, Scale) and the mode they last showed, free placement
	List<PicassoIconButton> _modes = new List<PicassoIconButton>();
	int _shownMode = -1;
	Sandbox.UI.Panel _freeGroup;
	PicassoToggle _freeToggle;
	// What the gizmo is doing, at the top of the 3D view
	Sandbox.UI.Label _status;

	// The catalog
	PicassoSegmented _source;
	bool _workshop;
	Sandbox.UI.TextEntry _search;
	Sandbox.UI.Panel _partRow;
	List<Sandbox.UI.Panel> _partChips = new List<Sandbox.UI.Panel>();
	List<string> _partNames = new List<string>();
	string _shelf = AllParts;
	string _searched = "";
	Sandbox.UI.Label _found;
	Sandbox.UI.Panel _cards;
	PicassoPager _pager;
	PicassoGridFit _fit = new PicassoGridFit( CardWidth, CardGap );
	int _page;
	// Each card shown and the item path it wears ("" for a Workshop package not fetched yet), for the worn marks
	List<Sandbox.UI.Panel> _cardPanels = new List<Sandbox.UI.Panel>();
	List<string> _cardPaths = new List<string>();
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
	// The cards' and worn rows' pictures: Picasso's own stills of each item's model (one made at a time over a few frames
	// in the game's scene, kept as PNGs on disk so a picture is made once per machine), not the engine's "thumb:"
	// thumbnails, which the engine draws in a new scene each on the main thread (every game system made, eight ticks, two
	// renders: one long frame per item the first time). The pictures still on their way (their items, keys, and whether
	// each is a worn row's), the items the worn rows show (kept through a card rebuild's Sweep), and the initials tile's maker
	PicassoStillCache _stills;
	List<Sandbox.UI.Panel> _stillPictures = new List<Sandbox.UI.Panel>();
	List<PicassoCosmeticItem> _stillItems = new List<PicassoCosmeticItem>();
	List<string> _stillKeys = new List<string>();
	List<bool> _stillRows = new List<bool>();
	List<PicassoCosmeticItem> _rowItems = new List<PicassoCosmeticItem>();
	PicassoCosmeticPicture _pictures = new PicassoCosmeticPicture();
	const string StillTag = "picasso-dresser-still";
	const string StillFolder = "picasso/dresser-stills";
	const int StillSize = 160;

	// What you wear: its panel (the right side's column holds it and the picked item's), the count, the "n off" chip, the
	// rows, the empty state, and the hint while nothing is picked
	Sandbox.UI.Panel _side;
	Sandbox.UI.Label _count;
	Sandbox.UI.Panel _offChip;
	Sandbox.UI.Label _offText;
	Sandbox.UI.Panel _wornList;
	Sandbox.UI.Panel _wornEmpty;
	Sandbox.UI.Label _wornHint;
	// The picked item's panel: its part and name, its tabs and what each shows; Place: what to do when it bends with you,
	// its numbers in three sections; Colour: the painter; Skins: its skins
	Sandbox.UI.Panel _picked;
	Sandbox.UI.Label _pickedKind;
	Sandbox.UI.Label _pickedName;
	PicassoSegmented _tabs;
	Sandbox.UI.Panel _skinsTabCell;
	string _tab = TabPlace;
	const string TabPlace = "place";
	const string TabColour = "colour";
	const string TabSkins = "skins";
	Sandbox.UI.Panel _placeTab;
	Sandbox.UI.Panel _pickedNote;
	PicassoPropertySection _move;
	PicassoPropertySection _rotate;
	PicassoPropertySection _scale;
	PicassoCosmeticSkins _skins;
	PicassoSlider _forward;
	PicassoSlider _left;
	PicassoSlider _up;
	PicassoSlider _pitch;
	PicassoSlider _yaw;
	PicassoSlider _roll;
	PicassoSlider _size;
	float _numbersAt;
	// What the worn list last showed (the edited list's version, whose it was, the pick): changes made elsewhere show at once
	int _shownChanges = -1;
	int _shownPick = -2;
	bool _shownGuest;

	int _pose;
	bool _unsaved;
	float _changedAt;
	// Dressing someone else (a guest, Features/CoEdit): your placement changes wait to be sent (one send every
	// SendSeconds at most), and the part you hold, renewed every LockSeconds while picked (also when others are in yours)
	const float SendSeconds = 0.2f;
	const float LockSeconds = 3f;
	bool _sendPending;
	float _sentAt;
	string _locked = "";
	float _lockedAt;

	public PicassoDresserPage( PicassoDresserSystem dresser, Scene scene, PicassoCalloutSettings settings, PicassoLookSystem looks )
	{
		_dresser = dresser;
		_scene = scene;
		Title = "Dresser";
		StyleSheet.Load( StyleSheetPath );
		AddClass( "picasso-dresser" );

		// Your character holds the pose you picked last (the default at first), the weapon put away, while it is open
		_dresser.Posing = true;
		_pose = Math.Max( 0, _dresser.Poses.All.IndexOf( _dresser.Pose ) );

		System.Action changed = Changed;
		System.Action pickChanged = ShowWorn;
		_editor = new PicassoCosmeticEditor( dresser, scene, changed, pickChanged );
		_editor.SetMode( ModeOf( PicassoUiMemory.Get( "dresser/mode", "move" ) ) );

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
		// A guest's edit to your outfit is one undo step here (a burst of the same edit, one step)
		System.Action beforeGuest = () => _editor.BeforeChange();
		_dresser.BeforeGuestEdit = beforeGuest;

		_stills = new PicassoStillCache( StillTag, StillFolder, StillSize );
		_stills.Spot = new Vector3( 8000f, 8000f, -30000f );
		System.Func<SkinnedModelRenderer, bool> dressStill = DressStill;
		_stills.Dress = dressStill;
		System.Action<SkinnedModelRenderer> undressStill = UndressStill;
		_stills.Undress = undressStill;

		BuildTools();
		BuildCatalog();
		BuildWorn();
		_status = Stage.AddChild( new Sandbox.UI.Label( "" ) );
		_status.AddClass( "dresser-status" );
		_status.AddClass( "hidden" );

		ShowItems();
		ShowWorn();

		// The colour picker and the lists of the colour panel stand clear of the picked cosmetic
		System.Func<Rect> keepClear = PickedOnScreen;
		PicassoKeepClear.Set( this, keepClear );
	}

	/// <summary>What the Dresser does with clicks on your character and with keys (the gizmo).</summary>
	public PicassoWorldInput World { get; private set; }

	/// <summary>The gizmo's editor (what is picked, its mode, keys): for checks.</summary>
	public PicassoCosmeticEditor Editor => _editor;

	/// <summary>Escape: clears the search, else lets the picked cosmetic go; false when there was neither (the Dresser closes).</summary>
	public bool Back()
	{
		if ( (_search.Text ?? "") != "" )
		{
			_search.Text = "";
			return true;
		}
		if ( _editor.Picked >= 0 )
		{
			_editor.Pick( -1 );
			return true;
		}
		return false;
	}

	/// <summary>Picks a worn cosmetic for the gizmo (the 3D context menu); <paramref name="colour"/> opens its colour picker too (on its Colour tab, or its Skins tab while a skin is in use).</summary>
	public void EditCosmetic( int index, bool colour )
	{
		if ( index < 0 || index >= _dresser.Editing.Count ) return;
		_editor.Pick( index );
		if ( !colour ) return;
		ShowTab( _painter.Skinned ? TabSkins : TabColour );
		_painter.PickColour();
	}

	// The picked cosmetic's bounds on screen (screen pixels); empty when nothing is picked
	Rect PickedOnScreen()
	{
		var on = _dresser.EditingAt( _editor.Picked );
		var camera = _scene.Camera;
		if ( on is null || on.Renderer is null || !on.Renderer.IsValid() || !camera.IsValid() ) return new Rect( 0f, 0f, 0f, 0f );
		return PicassoScreenBounds.OfBox( camera, on.Renderer.Bounds );
	}

	// ---------------------------------------------------------------- the bar

	// The bar's right side: More, the gizmo's mode, and free placement at the top right corner (before the close icon)
	void BuildTools()
	{
		// Dressing together: invite a nearby player into your Dresser, or see who is in it (Features/CoEdit)
		BarTools.AddChild( new PicassoCoEditButton( "dresser" ) );
		System.Action more = BarMenu;
		BarTools.AddChild( new PicassoIconButton( "more", "Pose and code", "", more ) );

		var modes = BarTools.AddChild<Sandbox.UI.Panel>( "dresser-modes" );
		ModeButton( modes, "dresser-move", "Move", "G", PicassoTransformGizmo.Move );
		ModeButton( modes, "dresser-rotate", "Rotate", "R", PicassoTransformGizmo.Rotate );
		ModeButton( modes, "dresser-scale", "Scale", "S", PicassoTransformGizmo.Scale );
		ShowMode();

		// Free placement: off, auto-fit fits it to your body; on, it stays exactly where you put it, any size
		_freeGroup = BarTools.AddChild<Sandbox.UI.Panel>( "dresser-free" );
		_freeGroup.AddChild( new Sandbox.UI.Label( "Free placement" ) ).AddClass( "dresser-free-text" );
		_freeToggle = _freeGroup.AddChild( new PicassoToggle() );
		System.Action<bool> free = on =>
		{
			// Dimmed (nothing picked, or wristwear, which is placed freely anyway): the switch goes back
			if ( _freeGroup.HasClass( "off" ) || !_editor.SetFree( on ) ) ShowFree();
			else ShowWorn();
		};
		_freeToggle.Changed = free;
		System.Action flip = () =>
		{
			if ( !_freeGroup.HasClass( "off" ) ) _freeToggle.Flip();
		};
		_freeGroup.AddEventListener( "onclick", flip );
		_freeGroup.TooltipClass = "picasso-tooltip";
	}

	static int ModeOf( string name ) => name == "rotate" ? PicassoTransformGizmo.Rotate : name == "scale" ? PicassoTransformGizmo.Scale : PicassoTransformGizmo.Move;

	static string ModeName( int mode ) => mode == PicassoTransformGizmo.Rotate ? "rotate" : mode == PicassoTransformGizmo.Scale ? "scale" : "move";

	// One of the gizmo's modes: lit while it is the one shown
	void ModeButton( Sandbox.UI.Panel modes, string icon, string name, string key, int mode )
	{
		System.Action pick = () => _editor.SetMode( mode );
		_modes.Add( modes.AddChild( new PicassoIconButton( icon, name, key, pick ) ) );
	}

	// The lit mode follows the gizmo (the buttons, or G, R, S over the 3D view), remembered
	void ShowMode()
	{
		_shownMode = _editor.Mode;
		for ( int i = 0; i < _modes.Count; i++ ) _modes[i].Active = i == _shownMode;
		PicassoUiMemory.Set( "dresser/mode", ModeName( _shownMode ) );
	}

	// The switch shows the picked cosmetic's placement, and says what it does (or why it can't)
	void ShowFree()
	{
		var index = _editor.Picked;
		var worn = _dresser.Editing;
		var picked = index >= 0 && index < worn.Count;
		var on = picked ? _dresser.EditingAt( index ) : null;
		// Wristwear sits on its hand as made (auto-fit doesn't know its joint): it is placed freely whatever the switch
		// says. Told by the item's own joint: a shirt placed freely rides a joint auto-fit doesn't know either
		var item = picked ? _dresser.Catalog.Resolve( worn[index].Item ) : null;
		var always = false;
		if ( item is not null && item.Joint != "" ) always = !_dresser.Rules.Fits( item.Joint );
		var enabled = picked && !always && _dresser.CanPlaceFreely( index );
		var shown = picked && (worn[index].Free || always);
		if ( _freeToggle.Value != shown ) _freeToggle.Set( shown, false );
		_freeGroup.SetClass( "off", !enabled );
		var tip = "Free placement (F): on, it stays exactly where you put it, at any size. Off, it fits your body and stays out of the skin";
		if ( !picked ) tip = "Free placement (F): pick something you wear first";
		else if ( always ) tip = "This sits where you put it already: move, turn and size it with the gizmo";
		else if ( !enabled ) tip = "This item isn't loaded here";
		else if ( on is not null && !on.Pinned && !worn[index].Free ) tip = "Free placement (F): on, it rides one bone so you can move, turn and size it, and stops bending with your body";
		// Set only when it changes: the tooltip showing isn't made again every frame
		if ( _freeGroup.Tooltip != tip ) _freeGroup.Tooltip = tip;
	}

	// The bar's More: the pose your character holds, and every cosmetic as code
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

	// ---------------------------------------------------------------- the catalog (left dock)

	// Stock | Workshop, the search, the parts, how many, the cards and the pager
	void BuildCatalog()
	{
		// The cards scroll, not the dock: the pager stays at its foot
		LeftDock.RemoveClass( "picasso-scroll" );
		LeftDock.AddClass( "dresser-catalog" );

		_source = LeftDock.AddChild( new PicassoSegmented() );
		_source.Add( "stock", "Stock", "", "The clothing that comes with s&box" );
		_source.Add( "workshop", "Workshop", "", "Clothing players made, on sbox.game" );
		_workshop = PicassoUiMemory.Get( "dresser/source", "stock" ) == "workshop";
		_source.Set( _workshop ? "workshop" : "stock", false );
		System.Action<string> source = value =>
		{
			_workshop = value == "workshop";
			PicassoUiMemory.Set( "dresser/source", value );
			_page = _workshop ? 0 : KeptPage();
			ShowItems();
		};
		_source.Changed = source;

		var field = LeftDock.AddChild<Sandbox.UI.Panel>( "picasso-search-field" );
		PicassoIcons.Add( field, "search" );
		_search = field.AddChild( new Sandbox.UI.TextEntry() );
		_search.AddClass( "picasso-search" );
		// Escape in the box clears it first, instead of leaving
		System.Action<Sandbox.UI.PanelEvent> escape = e =>
		{
			if ( _search.Text == "" ) return;
			_search.Text = "";
			e.StopPropagation();
		};
		_search.AddEventListener( "onescape", escape );

		// The parts, as words; the picked one underlined (remembered)
		_partRow = LeftDock.AddChild<Sandbox.UI.Panel>( "dresser-parts" );
		_shelf = PicassoUiMemory.Get( "dresser/shelf", AllParts );
		PartChip( AllParts, "All" );
		foreach ( var shelf in _dresser.Rules.Shelves ) PartChip( shelf, shelf );
		if ( !_partNames.Contains( _shelf ) ) _shelf = AllParts;
		_page = KeptPage();

		_found = LeftDock.AddChild( new Sandbox.UI.Label( "" ) );
		_found.AddClass( "dresser-found" );
		_cards = LeftDock.AddChild<Sandbox.UI.Panel>( "dresser-cards picasso-scroll" );
		_pager = LeftDock.AddChild( new PicassoPager() );
		System.Action<int> turn = page =>
		{
			_page = page;
			ShowItems();
		};
		_pager.Changed = turn;
	}

	void PartChip( string shelf, string title )
	{
		var chip = _partRow.AddChild<Sandbox.UI.Panel>( "dresser-part" );
		chip.AddChild( new Sandbox.UI.Label( title ) ).AddClass( "dresser-part-text" );
		System.Action pick = () =>
		{
			if ( _shelf == shelf ) return;
			_shelf = shelf;
			PicassoUiMemory.Set( "dresser/shelf", shelf );
			_page = KeptPage();
			ShowItems();
		};
		chip.AddEventListener( "onclick", pick );
		_partChips.Add( chip );
		_partNames.Add( shelf );
	}

	// The catalog's page you left, per part; kept only while nothing is searched
	string PageKey() => "dresser/page/" + (_shelf == AllParts ? "all" : _shelf);

	int KeptPage() => PicassoUiMemory.GetNumber( PageKey(), 0 );

	// Clears the cards (their 3D previews step out first: the same items keep theirs; their stills are kept if asked for
	// again by the end of the build) and what waits on them
	void ClearCards()
	{
		_turntables.Hold();
		_stills.Hold();
		_cards.DeleteChildren( true );
		_cardPanels.Clear();
		_cardPaths.Clear();
		_toTurn.Clear();
		_toTurnItems.Clear();
		_livePictures.Clear();
		_liveItems.Clear();
	}

	// After a build: stills no card or worn row asked for since ClearCards go (the rows' are asked again here)
	void SweepStills()
	{
		foreach ( var item in _rowItems ) _stills.Still( StillKey( item ), item.Model, item.MaterialGroup ?? "" );
		_stills.Sweep();
	}

	// The items the catalog shows now: the picked part's (or every part's), those whose name has the search in it, a page
	// at a time; each card names its part while every part shows
	void ShowItems()
	{
		for ( int i = 0; i < _partChips.Count; i++ ) _partChips[i].SetClass( "on", _partNames[i] == _shelf );
		_partRow.SetClass( "hidden", _workshop );
		if ( _workshop )
		{
			ShowWorkshop();
			return;
		}

		var searched = _search.Text ?? "";
		if ( searched != _searched ) _page = searched == "" ? KeptPage() : 0;
		_searched = searched;
		_search.Placeholder = _shelf == AllParts ? "Search every part" : "Search " + _shelf.ToLowerInvariant();

		ClearCards();
		var all = _shelf == AllParts;
		var matches = new List<PicassoCosmeticItem>();
		var items = all ? _dresser.Catalog.Items : _dresser.Catalog.On( _shelf );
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
		for ( int i = from; i < to; i++ ) Card( matches[i], all );

		if ( matches.Count == 0 )
		{
			var empty = _cards.AddChild<Sandbox.UI.Panel>( "picasso-empty" );
			empty.AddChild( new Sandbox.UI.Label( _searched != "" ? "No matches for \"" + _searched + "\"" : "Nothing for this part yet" ) ).AddClass( "empty-title" );
			empty.AddChild( new Sandbox.UI.Label( _searched != "" ? "Try another word." : "Look under All." ) ).AddClass( "empty-text" );
			if ( !all )
			{
				System.Action everything = () =>
				{
					_shelf = AllParts;
					PicassoUiMemory.Set( "dresser/shelf", AllParts );
					_page = 0;
					ShowItems();
				};
				empty.AddChild( new PicassoButton( "Show every part", "secondary", everything ) );
			}
		}
		_found.Text = matches.Count == 1 ? "1 item" : matches.Count + " items";
		PicassoMotion.Stagger( _cards );
		_turntables.Sweep();
		SweepStills();
	}

	// The Workshop's clothing: a page of sbox.game's clothing packages (every part; the search narrows it), asked when
	// the page or search changes, each package's picture as its card; a click fetches it and puts it on
	void ShowWorkshop()
	{
		var searched = _search.Text ?? "";
		if ( searched != _searched ) _page = 0;
		_searched = searched;
		_search.Placeholder = "Search the Workshop";

		ClearCards();
		var search = searched.Trim();
		var catalog = _dresser.Catalog;
		catalog.AskWorkshop( search, _page, CardsPerPage );
		_workshopShown = catalog.WorkshopVersion;
		var total = catalog.WorkshopTotal( search, _page );
		foreach ( var package in catalog.WorkshopPage( search, _page ) ) WorkshopCard( package );
		if ( total == 0 )
		{
			var empty = _cards.AddChild<Sandbox.UI.Panel>( "picasso-empty" );
			empty.AddChild( new Sandbox.UI.Label( searched != "" ? "Nothing on the Workshop for \"" + searched + "\"" : "The Workshop didn't answer" ) ).AddClass( "empty-title" );
			empty.AddChild( new Sandbox.UI.Label( searched != "" ? "Try another word." : "Try again in a moment." ) ).AddClass( "empty-text" );
		}
		_found.Text = total < 0 ? "Looking on sbox.game" : total == 1 ? "1 item" : total + " items";
		var pages = total < 0 ? _page + 1 : Math.Max( 1, (total + CardsPerPage - 1) / CardsPerPage );
		_pager.Set( _page, pages );
		PicassoMotion.Stagger( _cards );
		_turntables.Sweep();
		SweepStills();
	}

	// A card: its picture in a hairline frame, its name, its part (<paramref name="withPart"/>), and the worn mark
	Sandbox.UI.Panel NewCard( string title, string path )
	{
		var card = _cards.AddChild<Sandbox.UI.Panel>( "dresser-card" );
		card.Tooltip = title;
		card.TooltipClass = "picasso-tooltip";
		var mark = card.AddChild<Sandbox.UI.Panel>( "worn-mark" );
		PicassoIcons.Add( mark, "check" );
		mark.AddChild( new Sandbox.UI.Label( "" ) ).AddClass( "worn-count" );
		_cardPanels.Add( card );
		_cardPaths.Add( path );
		return card;
	}

	void WorkshopCard( Package package )
	{
		var ident = (package.FullIdent ?? "").ToLowerInvariant();
		var title = string.IsNullOrEmpty( package.Title ) ? ident : package.Title;
		var card = NewCard( title, _dresser.Catalog.PathOfPackage( ident ) );
		var picture = card.AddChild<Sandbox.UI.Panel>( "picture" );
		if ( !string.IsNullOrEmpty( package.Thumb ) ) picture.Style.SetBackgroundImage( package.Thumb );
		card.AddChild( new Sandbox.UI.Label( title ) ).AddClass( "item-name" );
		card.SetClass( "fetching", _fetching == ident );
		MarkCard( card, _cardPaths[_cardPaths.Count - 1] );
		System.Action wear = () => WearPackage( ident );
		card.AddEventListener( "onclick", wear );
	}

	// A stock card; <paramref name="withPart"/> also names its part (every part shown)
	void Card( PicassoCosmeticItem item, bool withPart )
	{
		var wearing = item;
		var card = NewCard( item.Title, item.Path );
		var picture = card.AddChild<Sandbox.UI.Panel>( "picture" );
		ShowPicture( picture, item );
		card.AddChild( new Sandbox.UI.Label( item.Title ) ).AddClass( "item-name" );
		if ( withPart ) card.AddChild( new Sandbox.UI.Label( item.Shelf ) ).AddClass( "item-part" );
		MarkCard( card, item.Path );

		System.Action wear = () => Wear( wearing );
		card.AddEventListener( "onclick", wear );
		System.Action hover = () => Hovered( picture, wearing );
		card.AddEventListener( "onmouseover", hover );
	}

	// A card's worn mark: framed white with a tick, or with how many you wear
	void MarkCard( Sandbox.UI.Panel card, string path )
	{
		var worn = path == "" ? 0 : Wearing( path );
		card.SetClass( "worn", worn > 0 );
		card.SetClass( "worn-many", worn > 1 );
		if ( card.GetChild( 0, false ).GetChild( 1, false ) is Sandbox.UI.Label count ) count.Text = worn > 1 ? "×" + worn : "";
	}

	// Every card's worn mark again (something was put on or taken off), without making the cards again
	void MarkCards()
	{
		for ( int i = 0; i < _cardPanels.Count; i++ )
			if ( _cardPanels[i].IsValid() ) MarkCard( _cardPanels[i], _cardPaths[i] );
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
		if ( _workshop ) ShowWorkshop();
	}

	void WearFetched( string ident )
	{
		var item = _dresser.Catalog.Resolve( _dresser.Catalog.PathOfPackage( ident ) );
		if ( item is not null ) Wear( item );
	}

	// A card's picture: the item's still (StillFor), or, when its model can't be drawn, the item's initials and its part's
	// badge on a tile; a card you hover gets the item itself slowly turning in 3D over it (PicassoTurntable), made later,
	// one a frame and only while the card is still hovered (TurnNext), at most MostLive at once, kept across rebuilds.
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
		StillFor( picture, item, false );
	}

	// The still of item's model (in its material group) on picture: at once when made before (in memory or on disk),
	// else once made (ShowStills); a model that can't be drawn gets the initials tile, or a worn row its part's badge
	void StillFor( Sandbox.UI.Panel picture, PicassoCosmeticItem item, bool row )
	{
		var model = item.Model ?? "";
		var key = model == "" || item.Picture == PicassoCosmeticPicture.Failed ? "" : StillKey( item );
		var still = key == "" ? null : _stills.Still( key, model, item.MaterialGroup ?? "" );
		if ( still is not null )
		{
			item.Picture = PicassoCosmeticPicture.Drawn;
			picture.Style.SetBackgroundImage( still );
			return;
		}
		if ( key == "" || _stills.Failed( key ) )
		{
			item.Picture = PicassoCosmeticPicture.Failed;
			NoPicture( picture, item, row );
			return;
		}
		_stillPictures.Add( picture );
		_stillItems.Add( item );
		_stillKeys.Add( key );
		_stillRows.Add( row );
	}

	// What a still is kept by: the model and its material group ("dresser1": framed by the still cache's own lights)
	static string StillKey( PicassoCosmeticItem item ) => "dresser1|" + (item.Model ?? "").ToLowerInvariant() + "|" + (item.MaterialGroup ?? "");

	// The still's stand-in in the item's material group (a colour of a model several items share)
	bool DressStill( SkinnedModelRenderer stand )
	{
		var group = _stills.DressData;
		if ( group != "" && stand.MaterialGroup != group ) stand.MaterialGroup = group;
		return true;
	}

	void UndressStill( SkinnedModelRenderer stand )
	{
		if ( !string.IsNullOrEmpty( stand.MaterialGroup ) ) stand.MaterialGroup = null;
	}

	// Stills made since their pictures asked go in (one still a few frames; gone pictures drop out)
	void ShowStills()
	{
		_stills.Step();
		for ( int i = _stillPictures.Count - 1; i >= 0; i-- )
		{
			var picture = _stillPictures[i];
			var item = _stillItems[i];
			var key = _stillKeys[i];
			var valid = picture.IsValid();
			var texture = valid ? _stills.Still( key, item.Model, item.MaterialGroup ?? "" ) : null;
			if ( valid && texture is null && !_stills.Failed( key ) ) continue;
			if ( texture is not null )
			{
				item.Picture = PicassoCosmeticPicture.Drawn;
				picture.Style.SetBackgroundImage( texture );
			}
			else if ( valid )
			{
				item.Picture = PicassoCosmeticPicture.Failed;
				NoPicture( picture, item, _stillRows[i] );
			}
			_stillPictures.RemoveAt( i );
			_stillItems.RemoveAt( i );
			_stillKeys.RemoveAt( i );
			_stillRows.RemoveAt( i );
		}
	}

	void NoPicture( Sandbox.UI.Panel picture, PicassoCosmeticItem item, bool row )
	{
		if ( row ) picture.Style.SetBackgroundImage( PartBadge( item.Shelf ) );
		else Fallback( picture, item );
	}

	// Makes the next hovered card's 3D preview, one new one a frame (kept ones cost nothing). Each is a scene of its
	// own, and making a scene runs every game system's constructor inside the caller's script budget: 24 at once ran
	// past it ("Instruction limit exceeded", PicassoWorkshopSystem's constructor the last straw)
	void TurnNext()
	{
		while ( _toTurn.Count > 0 )
		{
			var picture = _toTurn[0];
			var item = _toTurnItems[0];
			_toTurn.RemoveAt( 0 );
			_toTurnItems.RemoveAt( 0 );
			if ( !picture.IsValid() || picture.HasClass( "has-turntable" ) ) continue;
			// Only a card still under the mouse: a sweep across the cards makes no scenes on the way
			if ( picture.Parent is null || !picture.Parent.HasHovered ) continue;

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

	// How many of <paramref name="path"/> the edited outfit wears
	int Wearing( string path )
	{
		var count = 0;
		foreach ( var worn in _dresser.Editing )
			if ( worn is not null && worn.Item == path ) count++;
		return count;
	}

	void Wear( PicassoCosmeticItem item )
	{
		if ( !_dresser.CanPutOn( item ) )
		{
			// Full: the count says so, and a toast says what to do
			_count.SetClass( "full", true );
			PicassoToasts.Show( this, (_dresser.Guest ? _dresser.EditingName + " is wearing " : "You're wearing ") + _dresser.Rules.Cap + ": take one off first", "error", "", null );
			return;
		}
		// Dressing someone else: they put it on (it shows once their outfit comes back)
		if ( _dresser.Guest )
		{
			if ( _dresser.SendWear( item ) ) PicassoToasts.Show( this, "Putting " + item.Title + " on " + _dresser.EditingName, "ok", "", null );
			return;
		}

		_editor.BeforeChange();
		var index = _dresser.Wear( item );
		_editor.Pick( index );
		System.Action undo = () =>
		{
			if ( index >= 0 && index < _dresser.Cosmetics.Worn.Count ) _dresser.TakeOff( index );
			_editor.Pick( -1 );
		};
		var back = index >= 0 && index < _dresser.Cosmetics.Worn.Count && _dresser.Cosmetics.Worn[index].Avatar;
		PicassoToasts.Show( this, (back ? "Put back " : "Put on ") + item.Title, "ok", "Undo", undo );
	}

	// ---------------------------------------------------------------- what you wear (right side)

	// The right side: a column of its own in the workspace's row (the right dock stays empty, so unseen), holding two glass
	// panels with stage between them: Worn (its head with the count and "n off", the rows, the empty state, a hint) and
	// the picked item's
	void BuildWorn()
	{
		_side = WorkspaceMain.AddChild<Sandbox.UI.Panel>( "dresser-side" );
		var panel = _side.AddChild<Sandbox.UI.Panel>( "dresser-panel dresser-worn-panel" );
		var head = panel.AddChild<Sandbox.UI.Panel>( "dresser-head" );
		head.AddChild( new Sandbox.UI.Label( "Worn" ) ).AddClass( "dresser-heading" );
		_count = head.AddChild( new Sandbox.UI.Label( "" ) );
		_count.AddClass( "dresser-count" );
		_count.Tooltip = "Yours, of the most you can add (your avatar's items aside)";
		_count.TooltipClass = "picasso-tooltip";
		_offChip = head.AddChild<Sandbox.UI.Panel>( "off-chip" );
		_offText = _offChip.AddChild( new Sandbox.UI.Label( "" ) );
		_offText.AddClass( "off-chip-text" );
		_offChip.Tooltip = "Your avatar's items you took off: click to put one back";
		_offChip.TooltipClass = "picasso-tooltip";
		System.Action off = OffMenu;
		_offChip.AddEventListener( "onclick", off );

		_wornList = panel.AddChild<Sandbox.UI.Panel>( "dresser-rows picasso-scroll" );
		_wornEmpty = panel.AddChild<Sandbox.UI.Panel>( "picasso-empty dresser-empty" );
		_wornEmpty.AddChild( new Sandbox.UI.Label( "Nothing worn yet" ) ).AddClass( "empty-title" );
		_wornEmpty.AddChild( new Sandbox.UI.Label( "Click a card in the catalog to put it on." ) ).AddClass( "empty-text" );
		_wornHint = panel.AddChild( new Sandbox.UI.Label( "Pick something here or on your character to place it, colour it or give it a skin." ) );
		_wornHint.AddClass( "dresser-hint" );

		BuildPicked();
	}

	// The picked item's panel: its part over its name, More and close; the tabs; under them the tab shown (it scrolls)
	void BuildPicked()
	{
		_picked = _side.AddChild<Sandbox.UI.Panel>( "dresser-panel dresser-item-panel" );
		var head = _picked.AddChild<Sandbox.UI.Panel>( "dresser-picked-head" );
		var words = head.AddChild<Sandbox.UI.Panel>( "dresser-picked-words" );
		_pickedKind = words.AddChild( new Sandbox.UI.Label( "" ) );
		_pickedKind.AddClass( "dresser-picked-kind" );
		PicassoText.Clip( _pickedKind );
		_pickedName = words.AddChild( new Sandbox.UI.Label( "" ) );
		_pickedName.AddClass( "dresser-picked-name" );
		PicassoText.Clip( _pickedName );
		System.Action more = PickedMenu;
		head.AddChild( new PicassoIconButton( "more", "More", "", more ) ).AddClass( "dresser-picked-tool" );
		System.Action close = () => _editor.Pick( -1 );
		head.AddChild( new PicassoIconButton( "close", "Close", "Esc", close ) ).AddClass( "dresser-picked-tool" );

		_tabs = _picked.AddChild( new PicassoSegmented() );
		_tabs.AddClass( "tabs" );
		_tabs.AddClass( "dresser-tabs" );
		_tabs.Add( TabPlace, "Place", "", "Move, turn and size it as numbers (G, R, S on your character)" );
		_tabs.Add( TabColour, "Colour", "", "Its colour, finish and parts" );
		_skinsTabCell = _tabs.Add( TabSkins, "Skins", "", "Skins you made for it: use one, or edit the one in use" );
		System.Action<string> tab = ShowTab;
		_tabs.Changed = tab;
		var body = _picked.AddChild<Sandbox.UI.Panel>( "dresser-tab-body picasso-scroll" );

		_placeTab = body.AddChild<Sandbox.UI.Panel>( "dresser-tab" );
		_pickedNote = _placeTab.AddChild<Sandbox.UI.Panel>( "dresser-note-block" );
		_pickedNote.AddChild( new Sandbox.UI.Label( "Bends with your body. Turn on Free placement (F) to move, turn and size it: it then rides one bone and keeps its shape." ) ).AddClass( "dresser-note" );
		System.Action free = () =>
		{
			if ( _editor.SetFree( true ) ) ShowWorn();
		};
		_pickedNote.AddChild( new PicassoButton( "Free placement", "secondary", free ) ).AddClass( "dresser-note-action" );
		_move = _placeTab.AddChild( new PicassoPropertySection( "Move", true ) );
		_forward = Number( _move, "Forward", "in", 1, -_dresser.Rules.FreeReachInches, _dresser.Rules.FreeReachInches, 0f );
		_left = Number( _move, "Left", "in", 1, -_dresser.Rules.FreeReachInches, _dresser.Rules.FreeReachInches, 0f );
		_up = Number( _move, "Up", "in", 1, -_dresser.Rules.FreeReachInches, _dresser.Rules.FreeReachInches, 0f );
		_rotate = _placeTab.AddChild( new PicassoPropertySection( "Rotate", true ) );
		_pitch = Number( _rotate, "Pitch", "°", 0, -180f, 180f, 0f );
		_yaw = Number( _rotate, "Yaw", "°", 0, -180f, 180f, 0f );
		_roll = Number( _rotate, "Roll", "°", 0, -180f, 180f, 0f );
		_scale = _placeTab.AddChild( new PicassoPropertySection( "Scale", true ) );
		_size = Number( _scale, "Size", "×", 2, _dresser.Rules.FreeScaleMin, _dresser.Rules.FreeScaleMax, 1f );

		System.Action changed = Changed;
		// Hiding or showing a part notes an undo step first
		System.Action before = () => _editor.BeforeChange();
		_skins = new PicassoCosmeticSkins( _dresser, _scene );
		_painter = body.AddChild( new PicassoCosmeticPainter( _dresser, _scene, _skins, changed, before ) );
		_painter.AddClass( "dresser-tab" );
		System.Action editSkin = () => _tabs.Set( TabSkins, true );
		_painter.EditSkin = editSkin;
		body.AddChild( _skins );
		_skins.AddClass( "dresser-tab" );
		_editor.Painter = _painter;

		var kept = PicassoUiMemory.Get( "dresser/tab", TabPlace );
		ShowTab( kept == TabColour || kept == TabSkins ? kept : TabPlace );
	}

	// Shows one tab of the picked item's panel (remembered); the painter and the skins light parts on the item and take
	// clicks on it only while theirs shows
	void ShowTab( string tab )
	{
		_tab = tab;
		if ( _tabs.Value != tab ) _tabs.Set( tab, false );
		_placeTab.SetClass( "off-tab", tab != TabPlace );
		_painter.SetClass( "off-tab", tab != TabColour );
		_skins.SetClass( "off-tab", tab != TabSkins );
		_painter.Active = tab == TabColour;
		_skins.Active = tab == TabSkins;
		PicassoUiMemory.Set( "dresser/tab", tab );
	}

	// One number of the picked item's placement in <paramref name="section"/>: a slider row that writes it as you drag
	// (one undo step a burst)
	PicassoSlider Number( PicassoPropertySection section, string title, string unit, int decimals, float min, float max, float fallback )
	{
		var row = section.Add( new PicassoPropertyRow( title, title.ToLowerInvariant() ) );
		var slider = row.AddSlider();
		slider.Min = min;
		slider.Max = max;
		slider.Default = fallback;
		slider.Decimals = decimals;
		slider.Unit = unit;
		System.Action<float> changed = value => SetNumber( title, value );
		slider.Changed = changed;
		return slider;
	}

	void SetNumber( string title, float value )
	{
		var index = _editor.Picked;
		if ( index < 0 || index >= _dresser.Editing.Count ) return;
		if ( RealTime.Now - _numbersAt > NumbersStepSeconds ) _editor.BeforeChange();
		_numbersAt = RealTime.Now;

		var c = _dresser.Editing[index];
		if ( title == "Forward" ) c.Forward = value;
		else if ( title == "Left" ) c.Left = value;
		else if ( title == "Up" ) c.Up = value;
		else if ( title == "Pitch" ) c.Pitch = value;
		else if ( title == "Yaw" ) c.Yaw = value;
		else if ( title == "Roll" ) c.Roll = value;
		else c.Scale = value;
		Changed();
	}

	// The numbers follow the picked item (the gizmo, the limits, undo); only those that differ are set
	void ShowNumbers( PicassoCosmetic c )
	{
		Follow( _forward, c.Forward );
		Follow( _left, c.Left );
		Follow( _up, c.Up );
		Follow( _pitch, c.Pitch );
		Follow( _yaw, c.Yaw );
		Follow( _roll, c.Roll );
		Follow( _size, c.Scale );
	}

	static void Follow( PicassoSlider slider, float value )
	{
		if ( slider.Value != value ) slider.Set( value, false );
	}

	// The picked item's More: its actions the row and the bar don't show, and the code
	void PickedMenu()
	{
		var index = _editor.Picked;
		if ( index < 0 || index >= _dresser.Editing.Count ) return;
		var menu = PicassoContextMenu.OpenAt( this, Mouse.Position );
		menu.AddHeading( TitleOf( index ) );
		AddItemExtras( menu, index );
		menu.AddSeparator();
		if ( _dresser.Guest ) return;
		System.Action code = OpenCode;
		menu.Add( "code", "Edit your cosmetics as code", "", true, "", code );
	}

	// The worn cosmetic's name, as the catalog has it
	string TitleOf( int index )
	{
		var worn = _dresser.Editing;
		var item = index >= 0 && index < worn.Count ? _dresser.Catalog.Resolve( worn[index].Item ) : null;
		if ( item is not null ) return item.Title;
		return index >= 0 && index < worn.Count && worn[index].Avatar ? "Avatar item" : "Cosmetic";
	}

	// "n off" clicked: your avatar's taken-off items, each put back with a click
	void OffMenu()
	{
		var removed = _dresser.AvatarRemoved;
		if ( removed.Count == 0 || _dresser.Guest ) return;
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

	// Puts the nth taken-off avatar item back on, with an Undo toast that takes it off again
	void PutBack( int at )
	{
		var removed = _dresser.AvatarRemoved;
		if ( at < 0 || at >= removed.Count ) return;
		var item = _dresser.Catalog.Resolve( removed[at] );
		if ( item is not null ) Wear( item );
	}

	// Right-click on a worn row: that cosmetic's actions, taking it off first among them (with Undo)
	void RowMenu( int index )
	{
		var worn = _dresser.Editing;
		if ( index < 0 || index >= worn.Count ) return;
		var menu = PicassoContextMenu.OpenAt( this, Mouse.Position );
		menu.AddHeading( TitleOf( index ) );
		System.Action off = () => TakeOff( index );
		menu.Add( "take-off", "Take off", "Del", true, "", off );
		menu.AddSeparator();
		var free = worn[index].Free;
		System.Action placement = () =>
		{
			_editor.Pick( index );
			_editor.SetFree( !free );
		};
		menu.Add( free ? "pin" : "unlock", free ? "Fit to body" : "Free placement", "F", _dresser.CanPlaceFreely( index ), "This item isn't loaded here", placement );
		System.Action colour = () => EditCosmetic( index, true );
		menu.Add( "colour", "Colour", "", true, "", colour );
		AddItemExtras( menu, index );
	}

	// Duplicate, and back to original: what the row's menu and the picked item's More both end with (your own outfit only)
	void AddItemExtras( PicassoContextMenu menu, int index )
	{
		var guest = _dresser.Guest;
		var whose = guest ? "Only " + _dresser.EditingName + " can do this" : "";
		System.Action duplicate = () =>
		{
			if ( _dresser.Guest || index < 0 || index >= _dresser.Cosmetics.Worn.Count || !_dresser.CanWear ) return;
			_editor.BeforeChange();
			var copy = Json.Deserialize<PicassoCosmetic>( Json.Serialize( _dresser.Cosmetics.Worn[index] ) );
			// A copy of an avatar item is yours: it counts against the cap and taking it off leaves the avatar's alone
			copy.Avatar = false;
			_dresser.Cosmetics.Worn.Add( copy );
			_dresser.Save();
			_editor.Pick( _dresser.Cosmetics.Worn.Count - 1 );
		};
		menu.Add( "duplicate", "Duplicate", "Shift+D", !guest && _dresser.CanWear, guest ? whose : "You're wearing as many as you can", duplicate );
	}

	// Takes off the cosmetic at <paramref name="index"/> (picked or not), with an Undo toast that puts it back in its
	// place; dressing someone else, asks them to (their Dresser keeps the undo)
	void TakeOff( int index )
	{
		if ( _dresser.Guest )
		{
			if ( index == _editor.Picked ) _editor.Pick( -1 );
			_dresser.SendTakeOff( index );
			return;
		}

		var worn = _dresser.Cosmetics.Worn;
		if ( index < 0 || index >= worn.Count ) return;
		var was = worn[index];
		var title = TitleOf( index );
		_editor.BeforeChange();
		_editor.Pick( -1 );
		_dresser.TakeOff( index );
		System.Action undo = () =>
		{
			_dresser.Cosmetics.Worn.Insert( Math.Min( index, _dresser.Cosmetics.Worn.Count ), was );
			_dresser.Save();
		};
		PicassoToasts.Show( this, "Took off " + title, "info", "Undo", undo );
	}

	// The worn rows (your avatar's first, then yours), the count, "n off", the empty state, and the picked item
	void ShowWorn()
	{
		_shownChanges = _dresser.EditingVersion;
		_shownGuest = _dresser.Guest;
		_shownPick = _editor.Picked;
		var worn = _dresser.Editing;
		var picked = _editor.Picked;

		_wornList.DeleteChildren( true );
		_rowItems.Clear();
		for ( int i = 0; i < worn.Count; i++ )
			if ( worn[i].Avatar ) Row( i, picked );
		for ( int i = 0; i < worn.Count; i++ )
			if ( !worn[i].Avatar ) Row( i, picked );
		_wornEmpty.SetClass( "hidden", worn.Count > 0 );
		_wornList.SetClass( "hidden", worn.Count == 0 );

		// Your avatar's taken-off items are yours to put back: not shown while dressing someone else
		var removed = _dresser.AvatarRemoved;
		_offChip.SetClass( "hidden", removed.Count == 0 || _dresser.Guest );
		_offText.Text = removed.Count + " off";
		_count.Text = PicassoAvatarClothes.OwnCount( worn ) + " / " + _dresser.Rules.Cap;
		_count.SetClass( "full", false );

		var hasPicked = picked >= 0 && picked < worn.Count;
		_picked.SetClass( "hidden", !hasPicked );
		_wornHint.SetClass( "hidden", hasPicked || worn.Count == 0 );
		_pickedName.Text = hasPicked ? TitleOf( picked ) : "";
		var item = hasPicked ? _dresser.Catalog.Resolve( worn[picked].Item ) : null;
		_pickedKind.Text = item is null ? "" : worn[picked].Avatar ? item.Shelf + ", your avatar's" : item.Shelf;
		// Skins are kept per player: dressing someone else, only the item's own colours are edited
		_skinsTabCell.SetClass( "hidden", _dresser.Guest );
		if ( _dresser.Guest && _tab == TabSkins ) ShowTab( TabColour );
		_painter.Show( hasPicked ? picked : -1 );
		ShowFree();
		MarkCards();
	}

	// One worn row: its picture, its name (your avatar's marked), its colour and take-off icons; the picked one marked
	void Row( int index, int picked )
	{
		var cosmetic = _dresser.Editing[index];
		var item = _dresser.Catalog.Resolve( cosmetic.Item );
		var row = _wornList.AddChild<Sandbox.UI.Panel>( "dresser-row" );
		row.SetClass( "picked", index == picked );
		var picture = row.AddChild<Sandbox.UI.Panel>( "dresser-row-picture" );
		if ( item is not null )
		{
			_rowItems.Add( item );
			StillFor( picture, item, true );
		}
		var name = row.AddChild( new Sandbox.UI.Label( TitleOf( index ) ) );
		name.AddClass( "dresser-row-name" );
		PicassoText.Clip( name );
		if ( cosmetic.Avatar )
		{
			var mark = PicassoIcons.Add( row, "person" );
			mark.AddClass( "dresser-row-mark" );
			mark.Tooltip = "Your s&box avatar's";
			mark.TooltipClass = "picasso-tooltip";
		}
		// Someone else editing it (dressing together): dimmed, and its tooltip says who
		var held = _dresser.HeldWords( index );
		row.SetClass( "held", held != "" );
		if ( held != "" )
		{
			row.Tooltip = held;
			row.TooltipClass = "picasso-tooltip";
		}
		System.Action colour = () => EditCosmetic( index, true );
		row.AddChild( new PicassoIconButton( "colour", "Colour", "", colour ) ).AddClass( "dresser-row-tool" );
		System.Action off = () => TakeOff( index );
		row.AddChild( new PicassoIconButton( "take-off", "Take off", "Del", off ) ).AddClass( "dresser-row-tool" );

		System.Action pick = () => _editor.Pick( index == _editor.Picked ? -1 : index );
		row.AddEventListener( "onclick", pick );
		System.Action menu = () => RowMenu( index );
		row.AddEventListener( "onrightclick", menu );
	}

	void Changed()
	{
		// Dressing someone else: your change shows here at once and goes to them (a few times a second)
		if ( _dresser.Guest )
		{
			_sendPending = true;
			return;
		}
		_unsaved = true;
		_changedAt = RealTime.Now;
	}

	// Sends the picked cosmetic's placement and colours to the owner while you dress them (not more than every
	// SendSeconds, and once more when it rests)
	void SendPending()
	{
		if ( !_sendPending || RealTime.Now - _sentAt < SendSeconds ) return;
		_sendPending = false;
		_sentAt = RealTime.Now;
		_dresser.SendPlacement( _editor.Picked );
	}

	// Dressing together: the picked cosmetic's part is yours while picked (renewed every LockSeconds; a refusal says
	// who has it and lets it go), and your cursor shows on the body to the others
	void Share()
	{
		if ( _editor.Refused != "" )
		{
			PicassoToasts.Show( this, _editor.Refused, "info", "", null );
			_editor.Refused = "";
		}
		if ( !_dresser.Together )
		{
			_locked = "";
			return;
		}

		var picked = _editor.Picked;
		var part = picked >= 0 ? _dresser.PartOf( picked ) : "";
		if ( part != _locked )
		{
			_dresser.Unlock( _locked );
			_locked = part;
			_lockedAt = -LockSeconds;
		}
		if ( part != "" && RealTime.Now - _lockedAt >= LockSeconds )
		{
			_lockedAt = RealTime.Now;
			System.Action<string> answered = holder =>
			{
				if ( holder == "" || _editor.Picked != picked ) return;
				PicassoToasts.Show( this, holder + " is editing " + part + ".", "info", "", null );
				_editor.Pick( -1 );
			};
			_dresser.Lock( picked, answered );
		}

		// Where you point: the cosmetic under the mouse (where the ray meets its box), else the picked one's middle
		var camera = _scene.Camera;
		if ( camera is null || !camera.IsValid() ) return;
		var hovered = _editor.Hovered;
		var on = hovered >= 0 ? _dresser.EditingAt( hovered ) : null;
		if ( on is not null && on.Renderer is not null && on.Renderer.IsValid() )
		{
			var ray = camera.ScreenPixelToRay( Mouse.Position );
			var along = PicassoCosmeticRack.Enters( ray, on.Renderer.Bounds );
			if ( along >= 0f ) _dresser.Cursor( ray.Position + ray.Forward * along, hovered );
		}
		else if ( picked >= 0 && _editor.Framed ) _dresser.Cursor( _editor.Pivot, picked );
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
		// The stock catalog filters at once; the Workshop is asked once typing rests
		if ( text != _searched && (!_workshop || RealTime.Now - _typedAt > TypingRestSeconds) ) ShowItems();
		FollowFetch();
		// A Workshop page came in
		if ( _workshop && _dresser.Catalog.WorkshopVersion != _workshopShown ) ShowWorkshop();
		_fit.Fit( _cards, "dresser-card" );
		TurnNext();
		ShowStills();
		// Saved elsewhere (avatar items adopted as the game dresses you, the 3D menu, a loadout, a guest), or the owner's
		// outfit heard while you dress them: the list follows
		if ( _dresser.EditingVersion != _shownChanges || _dresser.Guest != _shownGuest || _editor.Picked != _shownPick ) ShowWorn();
		// Whose outfit this is
		var title = _dresser.Guest ? "Dressing " + _dresser.EditingName : "Dresser";
		if ( Title != title ) Title = title;

		// The mouse over a dock or the bar is theirs: the 3D view's hover and gizmo handles only without
		_editor.Tick( MouseOwner is null );
		if ( _shownMode != _editor.Mode ) ShowMode();
		ShowFree();

		var picked = _editor.Picked;
		var worn = _dresser.Editing;
		if ( picked >= 0 && picked < worn.Count )
		{
			var movable = _editor.Movable( picked );
			var on = _dresser.EditingAt( picked );
			// Clothes bending with the body say how to move them; an item still being fitted shows nothing yet
			_pickedNote.SetClass( "hidden", movable || on is null || on.Pinned );
			_move.SetClass( "hidden", !movable );
			_rotate.SetClass( "hidden", !movable );
			_scale.SetClass( "hidden", !movable );
			if ( movable ) ShowNumbers( worn[picked] );
		}

		_status.Text = _editor.Status;
		_status.SetClass( "hidden", _status.Text == "" );
		if ( _unsaved && RealTime.Now - _changedAt > SaveDelaySeconds ) SaveNow();
		SendPending();
		Share();
	}

	public override void OnDeleted()
	{
		base.OnDeleted();
		_turntables.Clear();
		_stills.Destroy();
		PicassoKeepClear.Clear( this );
		_editor.Clear();
		_dresser.Posing = false;
		_dresser.BeforeGuestEdit = null;
		_dresser.Unlock( _locked );
		if ( _sendPending ) _dresser.SendPlacement( _editor.Picked );
		if ( _unsaved ) SaveNow();
	}

	void SaveNow()
	{
		_unsaved = false;
		_dresser.Save();
	}
}
