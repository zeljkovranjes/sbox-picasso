/// <summary>
/// The Dresser, over your character:
/// - in 3D space, a world label on each part of the body (head, face, torso, arms, hands, legs, feet, and accessories
///   at the neck), in two columns either side as Customize's are; clicking one opens the picker beside it: that
///   part's items as cards (picture and name, 24 to a page with a pager), a search field that filters them as you
///   type, and a "This part / All parts" switch; a worn item carries a gold mark with how many you wear. Click one to
///   put it on (two hats are fine);
/// - on your character, a click picks a cosmetic (outlined) and the Player Model Selector's gizmo moves, turns and
///   sizes it (see <see cref="PicassoCosmeticEditor"/>), within the part it sits on, kept out of the body by auto-fit;
///   its colour panel opens beside it (<see cref="PicassoCosmeticPainter"/>);
/// - along the bottom, the worn bar: a slot per cosmetic you can wear (8, the cap), the picked one ringed gold, with
///   its name and Take off; the pose, stepped with ‹ ›; over it, what the gizmo is doing and its keys.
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
	const int CardsPerPage = 24;
	// The worn bar and the keys line over it reach this high from the bottom (UI units)
	const float BarClear = 160f;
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
	PicassoIconButton _takeOff;
	Sandbox.UI.Label _poseName;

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

		_scope = _menu.AddChild( new PicassoSegmented() );
		_scope.Add( "part", "This part", "", "" );
		_scope.Add( "all", "All parts", "", "Search every shelf at once" );
		_scope.Set( "part", false );
		System.Action<string> scope = value =>
		{
			_allParts = value == "all";
			_page = 0;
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
		_allParts = false;
		_scope.Set( "part", false );
		_page = 0;
		_search.Text = "";
		_menu.SetClass( "hidden", false );
		ShowItems();
		_search.Focus();
	}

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

		_menuItems.DeleteChildren( true );
		_waiting.Clear();
		_waitingItems.Clear();
		var matches = new List<PicassoCosmeticItem>();
		var items = _allParts ? _dresser.Catalog.Items : _dresser.Catalog.On( shelf );
		foreach ( var item in items )
		{
			if ( _searched != "" && item.Title.IndexOf( _searched, System.StringComparison.OrdinalIgnoreCase ) < 0 ) continue;
			matches.Add( item );
		}

		var pages = Math.Max( 1, (matches.Count + CardsPerPage - 1) / CardsPerPage );
		_page = Math.Clamp( _page, 0, pages - 1 );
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
			tile.AddChild( new Sandbox.UI.Label( worn > 1 ? "×" + worn : "✓" ) ).AddClass( "worn-mark" );
		}

		System.Action wear = () => Wear( wearing );
		tile.AddEventListener( "onclick", wear );
	}

	// A card's picture: the item's thumbnail, or, when that came out as the engine's error model, the item's initials and
	// its part's badge on a tile. A thumbnail not judged yet is looked at once it has drawn (CheckPictures).
	void ShowPicture( Sandbox.UI.Panel picture, PicassoCosmeticItem item )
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
		if ( !_dresser.CanWear )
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
		PicassoToasts.Show( this, "Put on " + item.Title, "ok", "Undo", undo );
	}

	// The bottom bar: what the gizmo is doing, how many are worn, a slot for each of the cap, the picked one's name and
	// Take off, the pose
	void BuildBar()
	{
		_status = AddChild( new Sandbox.UI.Label( "" ) );
		_status.AddClass( "status" );

		_bar = AddChild<Sandbox.UI.Panel>( "worn-bar" );
		var worn = _bar.AddChild<Sandbox.UI.Panel>( "bar-group" );
		worn.AddChild( new Sandbox.UI.Label( "Worn" ) ).AddClass( "bar-type" );
		_count = worn.AddChild( new Sandbox.UI.Label( "" ) );
		_count.AddClass( "count" );

		var slots = _bar.AddChild<Sandbox.UI.Panel>( "slots" );
		for ( int i = 0; i < _dresser.Rules.Cap; i++ )
		{
			var index = i;
			var slot = slots.AddChild<Sandbox.UI.Panel>( "slot" );
			slot.TooltipClass = "picasso-tooltip";
			System.Action pick = () => PickSlot( index );
			slot.AddEventListener( "onclick", pick );
			_slots.Add( slot );
		}

		var picked = _bar.AddChild<Sandbox.UI.Panel>( "bar-picked" );
		_wornName = picked.AddChild( new Sandbox.UI.Label( "" ) );
		_wornName.AddClass( "worn-name" );
		System.Action off = () => _editor.TakeOff();
		_takeOff = picked.AddChild( new PicassoIconButton( "take-off", "Take off", "Del", off ) );
		System.Action code = () => Game.ActiveScene.GetSystem<PicassoAppearanceCodeSystem>().Open( "cosmetics" );
		picked.AddChild( new PicassoIconButton( "code", "Edit your cosmetics as code", "", code ) ).AddClass( "code-button" );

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
	}

	// One pose on, or back, wrapping round
	void StepPose( int by )
	{
		var poses = _dresser.Poses.All;
		_pose = (_pose + by + poses.Count) % poses.Count;
		_dresser.Pose = poses[_pose];
		_poseName.Text = _dresser.Pose.Name;
	}

	void PickSlot( int index )
	{
		if ( index >= _dresser.Cosmetics.Worn.Count ) return;
		_editor.Pick( index == _editor.Picked ? -1 : index );
	}

	// The slots: each worn cosmetic's picture, the picked one ringed; the picked one's name and Take off
	void ShowWorn()
	{
		var worn = _dresser.Cosmetics.Worn;
		var picked = _editor.Picked;
		for ( int i = 0; i < _slots.Count; i++ )
		{
			var slot = _slots[i];
			var item = i < worn.Count ? _dresser.Catalog.Find( worn[i].Item ) : null;
			slot.SetClass( "filled", i < worn.Count );
			slot.SetClass( "picked", i == picked );
			slot.Tooltip = item is not null ? item.Title : "An empty slot: pick a part's label to put something on";
			if ( item is not null ) slot.Style.SetBackgroundImage( item.Picture == PicassoCosmeticPicture.Failed ? PartBadge( item.Shelf ) : item.Icon );
			else slot.Style.BackgroundImage = null;
		}

		var pickedItem = picked >= 0 && picked < worn.Count ? _dresser.Catalog.Find( worn[picked].Item ) : null;
		_wornName.Text = pickedItem is not null ? pickedItem.Title : "Click something you wear to move it";
		_wornName.SetClass( "empty", pickedItem is null );
		_takeOff.SetClass( "hidden", pickedItem is null );
		_count.Text = worn.Count + " / " + _dresser.Rules.Cap;
		_count.SetClass( "full", false );
		_painter.Show( picked );
		if ( _shelf >= 0 ) ShowItems();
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
		CheckPictures();
		PlaceMenu();
		// One panel at a time on that side: the picker covers the colour panel's place
		_painter.SetClass( "tucked", _shelf >= 0 );
		// The picker stands where the labels are: they step back while it is open (Go back brings them again)
		_callouts.SetClass( "behind-picker", _shelf >= 0 );
		_editor.Tick();
		var status = _editor.Status;
		_status.Text = status != "" ? status : _editor.Picked >= 0 ? "G move  ·  R turn  ·  S size  ·  Ctrl+Z undo" : "";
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
		left = Math.Clamp( left, 120f, MathF.Max( 120f, screenWidth - width - EdgeGap ) );
		_menu.Style.Left = Sandbox.UI.Length.Pixels( left );
		_menu.Style.Top = Sandbox.UI.Length.Pixels( top );
	}

	public override void OnDeleted()
	{
		base.OnDeleted();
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
