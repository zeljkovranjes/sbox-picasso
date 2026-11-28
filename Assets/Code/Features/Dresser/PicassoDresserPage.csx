/// <summary>
/// The Dresser, over your character:
/// - in 3D space, a world label on each part of the body (head, face, torso, arms, hands, legs, feet, and accessories
///   at the neck), in two columns either side as Customize's are; clicking one opens the picker beside it: that
///   part's items as cards (picture and name, 24 to a page with a pager), a search field that filters them as you
///   type, and a "This part / All parts" switch; a worn item is framed white and carries a mark with how many you wear. Click one to
///   put it on (two hats are fine);
/// - on your character, a click picks a cosmetic (outlined) and the Player Model Selector's gizmo moves, turns and
///   sizes it (see <see cref="PicassoCosmeticEditor"/>), within the part it sits on, kept out of the body by auto-fit;
///   its colour panel opens beside it (<see cref="PicassoCosmeticPainter"/>);
/// - along the bottom, the worn bar: a slot per cosmetic you can add (8, the cap), the picked one framed white, with
///   its name and Take off; the pose, stepped with ‹ ›; over it, what the gizmo is doing and its keys. Above it, while
///   you have any, the avatar bar: your s&box avatar's own items, worn ones picked and edited like the rest, taken-off
///   ones dimmed (click to put back).
/// Your character holds the picked pose (the default at first), the weapon put away, until the Dresser closes. Every
/// change shows at once and is saved half a second after the last. Go back (or Escape) closes the picker first, then
/// lets the picked cosmetic go.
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
	// … and this high with the avatar bar over it
	const float AvatarBarClear = 216f;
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
	PicassoSegmented _scope;
	Sandbox.UI.TextEntry _search;
	Sandbox.UI.Label _found;
	Sandbox.UI.Panel _menuItems;
	PicassoPager _pager;
	// The part whose picker is open (-1 for none), whether it searches every shelf, and the search it shows
	int _shelf = -1;
	bool _allParts;
	string _searched = "";
	// The cards' 3D previews, kept across rebuilds by item, and the cards still waiting for a new one (made one a frame:
	// see TurnNext)
	PicassoTurntableShelf _turntables = new PicassoTurntableShelf();
	List<Sandbox.UI.Panel> _toTurn = new List<Sandbox.UI.Panel>();
	List<PicassoCosmeticItem> _toTurnItems = new List<PicassoCosmeticItem>();
	int _page;
	// Cards whose thumbnail isn't judged yet, and their items
	PicassoCosmeticPicture _pictures = new PicassoCosmeticPicture();
	List<Sandbox.UI.Panel> _waiting = new List<Sandbox.UI.Panel>();
	List<PicassoCosmeticItem> _waitingItems = new List<PicassoCosmeticItem>();
	float _checkedAt;

	Sandbox.UI.Panel _bar;
	Sandbox.UI.Label _status;
	Sandbox.UI.Label _count;
	List<Sandbox.UI.Panel> _slots = new List<Sandbox.UI.Panel>();
	Sandbox.UI.Label _wornName;
	// Under the bar (outside it), at its left: how to take something off (shown while anything is worn)
	Sandbox.UI.Label _hint;
	PicassoIconButton _takeOff;
	Sandbox.UI.Label _poseName;
	// How the picked cosmetic is placed: by auto-fit, or freely (pinned items only; hidden for clothes)
	Sandbox.UI.Panel _fitGroup;
	PicassoSegmented _fitChoice;
	// The avatar bar: its slots and how many of your avatar's items are on; which worn entry each slot of both bars
	// shows (worn bar: -1 for an empty slot; avatar bar: -1 - n for the nth taken-off item)
	Sandbox.UI.Panel _avatarBar;
	Sandbox.UI.Panel _avatarRow;
	Sandbox.UI.Label _avatarCount;
	List<Sandbox.UI.Panel> _avatarSlots = new List<Sandbox.UI.Panel>();
	List<int> _slotIndex = new List<int>();
	List<int> _avatarIndex = new List<int>();
	// The Dresser's Changes count the bars last showed: avatar items adopted or worn elsewhere show at once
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

	/// <summary>Go back: closes the picker, else lets the picked cosmetic go; false when there was neither.</summary>
	public bool Back()
	{
		if ( _shelf >= 0 )
		{
			CloseShelf();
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

	// The picker: the part's name, This part / All parts, the search, how many are found, the cards and the pager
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

		_scope = _menu.AddChild( new PicassoSegmented() );
		_scope.Add( "part", "This part", "", "" );
		_scope.Add( "all", "All parts", "", "Search every shelf at once" );
		_scope.Set( "part", false );
		System.Action<string> scope = value =>
		{
			_allParts = value == "all";
			PicassoUiMemory.Set( "dresser/scope", _allParts ? "all" : "part" );
			_page = KeptPage();
			ShowItems();
		};
		_scope.Changed = scope;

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

		_found = _menu.AddChild( new Sandbox.UI.Label( "" ) );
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
		_allParts = PicassoUiMemory.Get( "dresser/scope", "part" ) == "all";
		_scope.Set( _allParts ? "all" : "part", false );
		_page = KeptPage();
		_search.Text = "";
		_searched = "";
		_menu.SetClass( "hidden", false );
		ShowItems();
		_search.Focus();
	}

	// The picker's page you left, per part (or for all parts); kept only while nothing is searched
	string PageKey() => "dresser/page/" + (_allParts || _shelf < 0 ? "all" : _parts.All[_shelf].Name);

	int KeptPage() => PicassoUiMemory.GetNumber( PageKey(), 0 );

	// The items the picker shows now: the part's (or every shelf's), those whose name has the search in it, a page
	// of them at a time
	void ShowItems()
	{
		if ( _shelf < 0 ) return;

		var shelf = _parts.All[_shelf].Name;
		var searched = _search.Text ?? "";
		if ( searched != _searched ) _page = 0;
		_searched = searched;
		_menuTitle.Text = _allParts ? "All parts" : shelf;
		_search.Placeholder = _allParts ? "Search every part" : "Search " + shelf.ToLowerInvariant();

		// The cards' 3D previews step out before the cards go (the same items keep theirs)
		_turntables.Hold();
		_menuItems.DeleteChildren( true );
		_waiting.Clear();
		_waitingItems.Clear();
		_toTurn.Clear();
		_toTurnItems.Clear();
		var matches = new List<PicassoCosmeticItem>();
		var items = _allParts ? _dresser.Catalog.Items : _dresser.Catalog.On( shelf );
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
		for ( int i = from; i < to; i++ ) Card( matches[i] );

		if ( matches.Count == 0 )
		{
			var empty = _menuItems.AddChild<Sandbox.UI.Panel>( "picasso-empty" );
			empty.AddChild( new Sandbox.UI.Label( _searched != "" ? "No matches for \"" + _searched + "\"" : "Nothing for this part yet" ) ).AddClass( "empty-title" );
			empty.AddChild( new Sandbox.UI.Label( _searched != "" ? "Try another word, or search all parts." : "Try All parts to see every shelf." ) ).AddClass( "empty-text" );
		}
		_found.Text = matches.Count == 1 ? "1 item" : matches.Count + " items";
		PicassoMotion.Stagger( _menuItems );
		_turntables.Sweep();
	}

	void Card( PicassoCosmeticItem item )
	{
		var wearing = item;
		var tile = _menuItems.AddChild<Sandbox.UI.Panel>( "item" );
		tile.Tooltip = item.Title;
		tile.TooltipClass = "picasso-tooltip";
		ShowPicture( tile.AddChild<Sandbox.UI.Panel>( "picture" ), item );
		tile.AddChild( new Sandbox.UI.Label( item.Title ) ).AddClass( "item-name" );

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
	}

	// A card's picture: the item itself slowly turning in 3D (PicassoTurntable: at most 6 turn at once, the rest stay
	// still; kept across rebuilds), else its thumbnail, or, when that came out as the engine's error model, the item's
	// initials and its part's badge on a tile. A preview kept from before shows at once; a new one is made later, one a
	// frame (TurnNext). A thumbnail not judged yet is looked at once it has drawn (CheckPictures).
	void ShowPicture( Sandbox.UI.Panel picture, PicassoCosmeticItem item )
	{
		var model = item.Model ?? "";
		if ( _turntables.Has( item.Path, model ) )
		{
			var kept = _turntables.Take( item.Path, model );
			if ( kept is not null ) Turn( picture, kept );
			else ShowStill( picture, item );
			return;
		}
		if ( model != "" )
		{
			_toTurn.Add( picture );
			_toTurnItems.Add( item );
			return;
		}
		ShowStill( picture, item );
	}

	void Turn( Sandbox.UI.Panel picture, PicassoTurntable turntable )
	{
		picture.Style.Set( "position", "relative" );
		picture.AddClass( "has-turntable" );
		picture.AddChild( turntable );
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

	// Makes the next waiting card's 3D preview, one new one a frame (kept ones cost nothing). Each is a scene of its own,
	// and making a scene runs every game system's constructor inside the caller's script budget: a picker's 24 at once
	// ran past it ("Instruction limit exceeded" when a part's label was clicked, PicassoWorkshopSystem's constructor
	// the last straw)
	void TurnNext()
	{
		while ( _toTurn.Count > 0 )
		{
			var picture = _toTurn[0];
			var item = _toTurnItems[0];
			_toTurn.RemoveAt( 0 );
			_toTurnItems.RemoveAt( 0 );
			if ( !picture.IsValid() ) continue;

			var model = item.Model ?? "";
			var made = !_turntables.Has( item.Path, model );
			var turntable = _turntables.Take( item.Path, model );
			if ( turntable is not null ) Turn( picture, turntable );
			else ShowStill( picture, item );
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

	// The bottom bar: what the gizmo is doing, how many are worn, a slot for each of the cap, the picked one's name and
	// Take off, the pose
	void BuildBar()
	{
		_status = AddChild( new Sandbox.UI.Label( "" ) );
		_status.AddClass( "status" );

		// The bars and, under them, the hint stand together along the bottom
		var dock = AddChild<Sandbox.UI.Panel>( "worn-dock" );
		_avatarBar = dock.AddChild<Sandbox.UI.Panel>( "worn-bar" );
		_avatarBar.AddClass( "avatar-bar" );
		var avatar = _avatarBar.AddChild<Sandbox.UI.Panel>( "bar-group" );
		avatar.AddChild( new Sandbox.UI.Label( "Avatar" ) ).AddClass( "bar-type" );
		_avatarCount = avatar.AddChild( new Sandbox.UI.Label( "" ) );
		_avatarCount.AddClass( "count" );
		_avatarRow = _avatarBar.AddChild<Sandbox.UI.Panel>( "slots" );
		_bar = dock.AddChild<Sandbox.UI.Panel>( "worn-bar" );
		_hint = dock.AddChild( new Sandbox.UI.Label( "Right-click something you wear to remove it" ) );
		_hint.AddClass( "bar-hint" );
		var worn = _bar.AddChild<Sandbox.UI.Panel>( "bar-group" );
		worn.AddChild( new Sandbox.UI.Label( "Worn" ) ).AddClass( "bar-type" );
		_count = worn.AddChild( new Sandbox.UI.Label( "" ) );
		_count.AddClass( "count" );

		var slots = _bar.AddChild<Sandbox.UI.Panel>( "slots" );
		for ( int i = 0; i < _dresser.Rules.Cap; i++ )
		{
			var number = i;
			var slot = slots.AddChild<Sandbox.UI.Panel>( "slot" );
			slot.TooltipClass = "picasso-tooltip";
			System.Action pick = () => PickSlot( _slotIndex[number] );
			slot.AddEventListener( "onclick", pick );
			System.Action menu = () => SlotMenu( _slotIndex[number] );
			slot.AddEventListener( "onrightclick", menu );
			_slots.Add( slot );
			_slotIndex.Add( -1 );
		}

		var picked = _bar.AddChild<Sandbox.UI.Panel>( "bar-picked" );
		_wornName = picked.AddChild( new Sandbox.UI.Label( "" ) );
		_wornName.AddClass( "worn-name" );
		System.Action off = () => _editor.TakeOff();
		_takeOff = picked.AddChild( new PicassoIconButton( "take-off", "Take off", "Del", off ) );
		System.Action code = () => Game.ActiveScene.GetSystem<PicassoAppearanceCodeSystem>().Open( "cosmetics" );
		picked.AddChild( new PicassoIconButton( "code", "Edit your cosmetics as code", "", code ) ).AddClass( "code-button" );

		_fitGroup = _bar.AddChild<Sandbox.UI.Panel>( "bar-group" );
		_fitGroup.AddClass( "fit-group" );
		_fitGroup.AddChild( new Sandbox.UI.Label( "Placement" ) ).AddClass( "bar-type" );
		_fitChoice = _fitGroup.AddChild( new PicassoSegmented() );
		_fitChoice.AddClass( "fit-choice" );
		_fitChoice.Add( "auto", "Auto-fit", "", "Auto-fit: fitted to your body and kept out of the skin, your move, turn and size on top (F)" );
		_fitChoice.Add( "free", "Free", "", "Free: placed exactly where you put it; auto-fit no longer moves it (F)" );
		System.Action<string> placement = value => _editor.SetFree( value == "free" );
		_fitChoice.Changed = placement;

		var pose = _bar.AddChild<Sandbox.UI.Panel>( "pose" );
		pose.AddChild( new Sandbox.UI.Label( "Pose" ) ).AddClass( "bar-type" );
		var stepper = pose.AddChild<Sandbox.UI.Panel>( "pose-stepper" );
		System.Action previous = () => StepPose( -1 );
		stepper.AddChild( new PicassoIconButton( "chevron-left", "Previous pose", "", previous ) );
		_poseName = stepper.AddChild( new Sandbox.UI.Label( "" ) );
		_poseName.AddClass( "pose-name" );
		System.Action next = () => StepPose( 1 );
		_poseName.AddEventListener( "onclick", next );
		stepper.AddChild( new PicassoIconButton( "chevron-right", "Next pose", "", next ) );
		_poseName.Text = _dresser.Pose.Name;
		_pose = Math.Max( 0, _dresser.Poses.All.IndexOf( _dresser.Pose ) );
	}

	// One pose on, or back, wrapping round
	void StepPose( int by )
	{
		var poses = _dresser.Poses.All;
		_pose = (_pose + by + poses.Count) % poses.Count;
		_dresser.Pose = poses[_pose];
		_poseName.Text = _dresser.Pose.Name;
		PicassoUiMemory.Set( "dresser/pose", _dresser.Pose.Name );
	}

	void PickSlot( int index )
	{
		if ( index < 0 || index >= _dresser.Cosmetics.Worn.Count ) return;
		_editor.Pick( index == _editor.Picked ? -1 : index );
	}

	// A slot of the avatar bar: a worn avatar item is picked; a taken-off one goes back on
	void PickAvatarSlot( int number )
	{
		var index = _avatarIndex[number];
		if ( index >= 0 ) PickSlot( index );
		else PutBack( -1 - index );
	}

	void AvatarSlotMenu( int number )
	{
		var index = _avatarIndex[number];
		if ( index >= 0 )
		{
			SlotMenu( index );
			return;
		}
		var removed = _dresser.AvatarRemoved;
		var at = -1 - index;
		if ( at >= removed.Count ) return;
		var item = _dresser.Catalog.Resolve( removed[at] );
		var menu = PicassoContextMenu.OpenAt( this, Mouse.Position );
		menu.AddHeading( item is not null ? item.Title : "Avatar item" );
		System.Action back = () => PutBack( at );
		menu.Add( "add", "Put back", "", item is not null, "Not loaded here", back );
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
		menu.Add( free ? "pin" : "unlock", free ? "Auto-fit" : "Free placement", "F", _dresser.CanPlaceFreely( index ), "Clothes that bend with the body have no auto-fit to turn off", placement );
		System.Action colour = () => EditCosmetic( index, true );
		menu.Add( "colour", "Colour and skins…", "", true, "", colour );
		System.Action duplicate = () =>
		{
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
		menu.Add( "restore", "Reset to original", "", PicassoOriginals.CosmeticChanged( Game.ActiveScene, index ), "It is as made already", original );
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

	// The bars: the avatar's items (worn, then taken off, dimmed) and yours (then the free slots), each slot its item's
	// picture, the picked one ringed; the picked one's name and Take off
	void ShowWorn()
	{
		_shownChanges = _dresser.Changes;
		var worn = _dresser.Cosmetics.Worn;
		var removed = _dresser.AvatarRemoved;
		var picked = _editor.Picked;

		var slot = 0;
		for ( int i = 0; i < worn.Count && slot < _slots.Count; i++ )
			if ( !worn[i].Avatar ) _slotIndex[slot++] = i;
		while ( slot < _slots.Count ) _slotIndex[slot++] = -1;
		for ( int i = 0; i < _slots.Count; i++ ) ShowSlot( _slots[i], _slotIndex[i], picked, "" );

		_avatarIndex.Clear();
		for ( int i = 0; i < worn.Count; i++ )
			if ( worn[i].Avatar ) _avatarIndex.Add( i );
		var on = _avatarIndex.Count;
		for ( int i = 0; i < removed.Count; i++ ) _avatarIndex.Add( -1 - i );
		while ( _avatarSlots.Count < _avatarIndex.Count ) AddAvatarSlot();
		for ( int i = 0; i < _avatarSlots.Count; i++ )
		{
			var shown = i < _avatarIndex.Count;
			_avatarSlots[i].SetClass( "hidden", !shown );
			if ( !shown ) continue;
			var index = _avatarIndex[i];
			ShowSlot( _avatarSlots[i], index, picked, index >= 0 ? "" : removed[-1 - index] );
		}
		var hasAvatar = _avatarIndex.Count > 0;
		_avatarBar.SetClass( "hidden", !hasAvatar );
		SetClass( "has-avatar", hasAvatar );
		_callouts.BottomClear = hasAvatar ? AvatarBarClear : BarClear;
		_avatarCount.Text = on + " / " + _avatarIndex.Count;

		var pickedItem = picked >= 0 && picked < worn.Count ? _dresser.Catalog.Resolve( worn[picked].Item ) : null;
		_wornName.Text = pickedItem is not null ? pickedItem.Title : "";
		_hint.SetClass( "hidden", worn.Count == 0 );
		_wornName.SetClass( "empty", pickedItem is null );
		_takeOff.SetClass( "hidden", pickedItem is null );
		_count.Text = PicassoAvatarClothes.OwnCount( worn ) + " / " + _dresser.Rules.Cap;
		_count.SetClass( "full", false );
		_painter.Show( picked );
		if ( _shelf >= 0 ) ShowItems();
	}

	// One slot: worn entry <paramref name="index"/> (-1 for none), or the taken-off avatar item <paramref name="removed"/>
	void ShowSlot( Sandbox.UI.Panel slot, int index, int picked, string removed )
	{
		var worn = _dresser.Cosmetics.Worn;
		var path = index >= 0 && index < worn.Count ? worn[index].Item : removed;
		var item = path != "" ? _dresser.Catalog.Resolve( path ) : null;
		var filled = index >= 0 && index < worn.Count;
		slot.SetClass( "filled", filled );
		slot.SetClass( "removed", !filled && removed != "" );
		slot.SetClass( "picked", filled && index == picked );
		var title = item is not null ? item.Title : "Avatar item";
		if ( removed != "" ) slot.Tooltip = "Put back " + title;
		else if ( filled && worn[index].Avatar ) slot.Tooltip = title + " (your avatar's)";
		else slot.Tooltip = filled ? title : "An empty slot: pick a part's label to put something on";
		if ( item is not null ) slot.Style.SetBackgroundImage( item.Picture == PicassoCosmeticPicture.Failed ? PartBadge( item.Shelf ) : item.Icon );
		else slot.Style.BackgroundImage = null;
	}

	void AddAvatarSlot()
	{
		var number = _avatarSlots.Count;
		var slot = _avatarRow.AddChild<Sandbox.UI.Panel>( "slot" );
		slot.TooltipClass = "picasso-tooltip";
		System.Action pick = () => PickAvatarSlot( number );
		slot.AddEventListener( "onclick", pick );
		System.Action menu = () => AvatarSlotMenu( number );
		slot.AddEventListener( "onrightclick", menu );
		_avatarSlots.Add( slot );
	}

	void Changed()
	{
		_unsaved = true;
		_changedAt = RealTime.Now;
	}

	public override void Tick()
	{
		base.Tick();
		if ( _shelf >= 0 && (_search.Text ?? "") != _searched ) ShowItems();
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
		var canFree = picked >= 0 && _dresser.CanPlaceFreely( picked );
		_fitGroup.SetClass( "hidden", !canFree );
		if ( canFree ) _fitChoice.Set( _dresser.Cosmetics.Worn[picked].Free ? "free" : "auto", false );
		if ( status == "" && picked >= 0 ) status = canFree ? "G to move, R to turn, S to size, F to switch placement, Ctrl+Z to undo" : "G to move, R to turn, S to size, Ctrl+Z to undo";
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
