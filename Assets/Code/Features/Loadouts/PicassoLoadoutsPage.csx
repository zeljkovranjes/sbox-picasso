/// <summary>
/// The Loadouts window (a <see cref="PicassoWindow"/> in the menu's window host, dragged by its title, sized by its
/// edges, kept in <c>picasso/loadouts-window.json</c>). Two levels:
/// - The catalog: search and the quick-switch key on top; a grid of loadout cards (picture, number key, name, the parts
///   it holds as icons, an Edit icon), 12 a page; click a card (or press its number, 1 to 9) to put it on, double-click
///   or Edit for its detail, right-click for the same actions as a menu. Foot: the count, the pager, Import code
///   (secondary) and Save what you wear (primary).
/// - A loadout's detail (back arrow, or Escape): its name (type to rename), its picture, one switch per part it can carry
///   (off leaves the part out, on takes it from what you wear now), then Update from what you wear, Duplicate, Copy as
///   code, Move earlier/later and Delete; Put on bottom right. Every change has Undo in its toast.
/// </summary>
public sealed class PicassoLoadoutsPage : Sandbox.UI.Panel
{
	const string StyleSheetPath = "/Code/Features/Loadouts/PicassoLoadouts.scss";
	const string ControlsPath = "/Code/Core/Controls/PicassoControls.scss";
	const string WindowPath = "picasso/loadouts-window.json";
	const string PageMemory = "loadouts/page";
	const int PerPage = 12;

	Scene _scene;
	PicassoLoadoutSystem _system;
	PicassoWindow _window;
	PicassoGridFit _gridFit = new PicassoGridFit( 148f, 12f );
	// Each card's picture: the loadout worn, rendered from its own code; the slots still waiting for theirs
	PicassoLoadoutStills _stills;
	int _stillsCount = -1;
	List<Sandbox.UI.Panel> _waitingPictures = new List<Sandbox.UI.Panel>();
	List<PicassoLoadout> _waitingLoadouts = new List<PicassoLoadout>();
	List<Sandbox.UI.Panel> _waitingIcons = new List<Sandbox.UI.Panel>();
	int _picturesShown;

	// The catalog
	Sandbox.UI.Panel _browse;
	PicassoTextField _search;
	Sandbox.UI.Label _keyAnswer;
	Sandbox.UI.Panel _grid;
	Sandbox.UI.Label _count;
	PicassoPager _pager;
	PicassoButton _save;

	// A loadout's detail
	Sandbox.UI.Panel _detail;
	Sandbox.UI.Panel _browseFoot;
	Sandbox.UI.Panel _detailFoot;
	string _open = "";
	Sandbox.UI.TextEntry _nameField;
	bool _focusName;

	string _query = "";
	int _versionShown = -1;
	string _applyingShown = "";
	int _page;

	public PicassoLoadoutsPage( Scene scene )
	{
		_scene = scene;
		_system = scene.GetSystem<PicassoLoadoutSystem>();
		if ( _system is not null ) _stills = new PicassoLoadoutStills( scene, _system );
		StyleSheet.Load( ControlsPath );
		StyleSheet.Load( StyleSheetPath );
		AddClass( "picasso-loadouts-host" );

		_window = AddChild( new PicassoWindow( "Loadouts", WindowPath, 560f, 440f, 880f, 600f, true ) );
		_window.AddClass( "picasso-loadouts" );
		System.Action fold = () => PicassoMenuSection.Fold( this );
		_window.AddClose( fold );
		var root = _window.Body;

		// The strip: the quick-switch key at the left, the search (its last child) pushed right
		var strip = _window.Strip;
		strip.AddChild( new Sandbox.UI.Label( "Quick switch" ) ).AddClass( "loadouts-caption" );
		var keyField = strip.AddChild( new PicassoLoadoutKeyField() );
		keyField.Tooltip = "The key that switches loadouts in play. Tap: the next one. Hold: the wheel of your first 8; aim with the mouse, let go to put it on";
		keyField.TooltipClass = "picasso-tooltip";
		var field = strip.AddChild<Sandbox.UI.Panel>( "picasso-search-field" );
		PicassoIcons.Add( field, "search" );
		_search = field.AddChild( new PicassoTextField() );
		_search.AddClass( "picasso-search" );
		_search.Placeholder = "Search loadouts";

		_browse = root.AddChild<Sandbox.UI.Panel>( "loadouts-browse" );
		_keyAnswer = _browse.AddChild( new Sandbox.UI.Label( "" ) );
		_keyAnswer.AddClass( "loadouts-note" );
		_keyAnswer.AddClass( "warning" );
		_keyAnswer.AddClass( "hidden" );
		System.Action<string> refused = why =>
		{
			_keyAnswer.Text = why ?? "";
			_keyAnswer.SetClass( "hidden", string.IsNullOrEmpty( why ) );
		};
		keyField.Refused = refused;
		_grid = _browse.AddChild<Sandbox.UI.Panel>( "loadouts-grid picasso-scroll" );

		// The footer: the catalog's count, pager and actions, or a loadout's Delete and Put on
		_browseFoot = _window.Footer.AddChild<Sandbox.UI.Panel>( "loadouts-foot" );
		_count = _browseFoot.AddChild( new Sandbox.UI.Label( "" ) );
		_count.AddClass( "loadouts-count" );
		_pager = _browseFoot.AddChild( new PicassoPager() );
		System.Action<int> turned = page =>
		{
			_page = page;
			PicassoUiMemory.SetNumber( PageMemory, page );
			ShowGrid();
		};
		_pager.Changed = turned;
		_browseFoot.AddChild<Sandbox.UI.Panel>( "loadouts-spacer" );
		System.Action import = OpenImport;
		_browseFoot.AddChild( new PicassoButton( "Import code", "secondary", import ) );
		System.Action save = SaveCurrent;
		_save = _browseFoot.AddChild( new PicassoButton( "Save what you wear", "primary", save ) );
		_detailFoot = _window.Footer.AddChild<Sandbox.UI.Panel>( "loadouts-foot hidden" );

		_detail = root.AddChild<Sandbox.UI.Panel>( "loadouts-detail hidden" );

		World = new PicassoWorldInput();
		System.Action<PicassoKey> key = OnKey;
		World.Key = key;
		_page = PicassoUiMemory.GetNumber( PageMemory, 0 );

		// Loadouts saved on another PC may have arrived (Steam Cloud) since the folder was read
		if ( _system is not null && _system.FolderChanged() ) _system.Reload();
		ShowView();
	}

	/// <summary>The window: the menu's mouse is the page's over it.</summary>
	public PicassoWindow Window => _window;

	/// <summary>How many pictures on screen are the loadout's own render, and how many renders are kept and wait (checks).</summary>
	public int PicturesShown => _picturesShown;
	public int PicturesKept => _stills is null ? 0 : _stills.Count;
	public int PicturesWaiting => _stills is null ? 0 : _stills.Waiting;

	public override void OnDeleted()
	{
		// The stand-in goes and every render made here is freed
		_stills?.Destroy();
		base.OnDeleted();
	}

	/// <summary>The loadout whose detail is open ("" for the catalog).</summary>
	public string Opened => _open;

	/// <summary>The panel that takes the mouse: the window (the rest of the screen is the 3D view's).</summary>
	public Sandbox.UI.Panel MouseOwner => _window;

	/// <summary>Number keys put loadouts on while the window is open; Page Up/Down turn pages.</summary>
	public PicassoWorldInput World { get; private set; }

	/// <summary>How far (pixels) the camera moves your character to stand beside the window.</summary>
	public float CharacterShift( float from, float width ) => _window.CharacterShift( from, width );

	/// <summary>Escape: a loadout's detail back to the catalog, then a search cleared; false when there is nothing to go back from.</summary>
	public bool Back()
	{
		if ( _open != "" )
		{
			CloseDetail();
			return true;
		}
		if ( (_search.Text ?? "") != "" )
		{
			_search.Text = "";
			return true;
		}
		return false;
	}

	public override void Tick()
	{
		base.Tick();
		if ( _system is null ) return;
		var typed = (_search.Text ?? "").Trim().ToLowerInvariant();
		if ( typed != _query )
		{
			_query = typed;
			_page = 0;
			ShowGrid();
		}
		// A change from elsewhere (the wheel, the command palette, another window): shown again, but never under a
		// name being typed
		var typing = _nameField is not null && _nameField.HasFocus;
		if ( !typing && (_system.Version != _versionShown || _system.Applying != _applyingShown) ) ShowView();
		if ( _open == "" ) _gridFit.Fit( _grid, "loadout-card" );
		// Pictures: one step of the one being made; a new one shown on its card at once
		if ( _stills is not null )
		{
			_stills.Step();
			if ( _stills.Count != _stillsCount ) FillPictures();
		}
		if ( _focusName && _nameField is not null )
		{
			_focusName = false;
			_nameField.Focus();
		}
	}

	// 1 to 9: the loadout of that number; the pager's keys turn pages
	void OnKey( PicassoKey key )
	{
		if ( _system is null ) return;
		var button = key.Button;
		if ( !key.Ctrl && !key.Alt && button.Length == 1 && button[0] >= '1' && button[0] <= '9' )
		{
			key.Used = true;
			Apply( _system.Loadouts.Count >= button[0] - '0' ? _system.Loadouts[button[0] - '1'].Id : "" );
			return;
		}
		if ( _open == "" && _pager.Key( button ) ) key.Used = true;
	}

	// ------------------------------------------------------------------ the catalog

	void ShowView()
	{
		if ( _system is null ) return;
		_versionShown = _system.Version;
		_applyingShown = _system.Applying;
		if ( _open != "" && _system.Find( _open ) is null ) _open = "";
		_browse.SetClass( "hidden", _open != "" );
		_browseFoot.SetClass( "hidden", _open != "" );
		_window.Strip.SetClass( "hidden", _open != "" );
		_detail.SetClass( "hidden", _open == "" );
		_detailFoot.SetClass( "hidden", _open == "" );
		if ( _open != "" ) ShowDetail();
		else ShowGrid();
	}

	void ShowGrid()
	{
		_grid.DeleteChildren( true );
		if ( _system is null ) return;
		// The old cards are gone: pictures replaced or deleted since they were built can be freed
		_system.DropRetiredPictures();
		HoldPictures();
		var loadouts = _system.Loadouts;
		var shown = new List<PicassoLoadout>();
		foreach ( var loadout in loadouts )
			if ( _query == "" || (loadout.Name ?? "").ToLowerInvariant().Contains( _query ) || Summary( loadout ).ToLowerInvariant().Contains( _query ) ) shown.Add( loadout );

		var pages = Math.Max( 1, (shown.Count + PerPage - 1) / PerPage );
		_page = Math.Clamp( _page, 0, pages - 1 );
		for ( int i = _page * PerPage; i < Math.Min( shown.Count, (_page + 1) * PerPage ); i++ ) Card( shown[i], loadouts.IndexOf( shown[i] ) );
		_pager.Set( _page, pages );
		_pager.SetClass( "hidden", pages <= 1 );
		_count.Text = $"{loadouts.Count} of {PicassoLoadoutBook.MostLoadouts}";

		if ( loadouts.Count == 0 ) Empty( "No loadouts yet", "A loadout keeps everything you wear (model, look, cosmetics, paint, effects, weapon skins, view model) to put back on with one click.", true );
		else if ( shown.Count == 0 ) Empty( "Nothing matches", "No loadout has that in its name or what it holds.", false );

		var full = loadouts.Count >= PicassoLoadoutBook.MostLoadouts;
		_save.SetEnabled( !full, $"You have {PicassoLoadoutBook.MostLoadouts}: delete one first" );
		_stills?.Sweep();
	}

	// ------------------------------------------------------------------ pictures

	// Before a view is built: no picture is in use until asked for again, and no slot waits
	void HoldPictures()
	{
		_stills?.Hold();
		_waitingPictures.Clear();
		_waitingLoadouts.Clear();
		_waitingIcons.Clear();
		_picturesShown = 0;
	}

	// The loadout's render on the picture; while it waits, the picture taken when it was saved (or a figure icon),
	// swapped for the render as soon as it is made (FillPictures)
	void ShowPicture( Sandbox.UI.Panel picture, PicassoLoadout loadout )
	{
		var still = _stills is null ? null : _stills.Of( loadout );
		if ( still is not null )
		{
			picture.Style.SetBackgroundImage( still );
			_picturesShown++;
			return;
		}
		var saved = _system.Picture( loadout.Id );
		Sandbox.UI.Panel icon = null;
		if ( saved is not null ) picture.Style.SetBackgroundImage( saved );
		else
		{
			icon = PicassoIcons.Add( picture, "person" );
			icon.AddClass( "loadout-picture-none" );
		}
		if ( _stills is null || _stills.Failed( loadout ) ) return;
		_waitingPictures.Add( picture );
		_waitingLoadouts.Add( loadout );
		_waitingIcons.Add( icon );
	}

	// A render was made: every slot whose render is there now shows it
	void FillPictures()
	{
		_stillsCount = _stills.Count;
		for ( int i = _waitingPictures.Count - 1; i >= 0; i-- )
		{
			var picture = _waitingPictures[i];
			var still = picture.IsValid() ? _stills.Of( _waitingLoadouts[i] ) : null;
			if ( picture.IsValid() && still is null && !_stills.Failed( _waitingLoadouts[i] ) ) continue;
			if ( still is not null )
			{
				picture.Style.SetBackgroundImage( still );
				var icon = _waitingIcons[i];
				if ( icon is not null && icon.IsValid() ) icon.Delete( true );
				_picturesShown++;
			}
			_waitingPictures.RemoveAt( i );
			_waitingLoadouts.RemoveAt( i );
			_waitingIcons.RemoveAt( i );
		}
	}

	void Empty( string title, string text, bool offerSave )
	{
		var empty = _grid.AddChild<Sandbox.UI.Panel>( "loadouts-empty" );
		empty.AddChild( new Sandbox.UI.Label( title ) ).AddClass( "loadouts-empty-title" );
		empty.AddChild( new Sandbox.UI.Label( text ) ).AddClass( "loadouts-empty-text" );
		if ( offerSave )
		{
			System.Action save = SaveCurrent;
			empty.AddChild( new PicassoButton( "Save what you wear", "secondary", save ) );
		}
		else
		{
			System.Action clear = () => _search.Text = "";
			empty.AddChild( new PicassoButton( "Clear search", "secondary", clear ) );
		}
	}

	void Card( PicassoLoadout loadout, int index )
	{
		var id = loadout.Id;
		var card = _grid.AddChild<Sandbox.UI.Panel>( "loadout-card" );
		card.SetClass( "selected", _system.LastApplied == id );
		card.SetClass( "applying", _system.Applying == id );

		var picture = card.AddChild<Sandbox.UI.Panel>( "loadout-picture" );
		ShowPicture( picture, loadout );
		if ( index < 9 ) picture.AddChild( new Sandbox.UI.Label( (index + 1).ToString() ) ).AddClass( "loadout-key" );
		if ( _system.Applying == id ) picture.AddChild( new Sandbox.UI.Label( "Putting it on" ) ).AddClass( "loadout-busy" );

		var name = card.AddChild( new Sandbox.UI.Label( loadout.Name ) );
		name.AddClass( "loadout-name" );
		PicassoText.Clip( name );

		var line = card.AddChild<Sandbox.UI.Panel>( "loadout-line" );
		var icons = line.AddChild<Sandbox.UI.Panel>( "loadout-icons" );
		foreach ( var part in _system.Parts )
		{
			if ( !loadout.Has( part.Key() ) || part.Icon() == "" ) continue;
			var icon = icons.AddChild<Sandbox.UI.Panel>( "loadout-icon" );
			icon.Style.SetBackgroundImage( part.Icon() );
		}
		icons.Tooltip = Summary( loadout );
		icons.TooltipClass = "picasso-tooltip";
		System.Action edit = () => OpenDetail( id );
		// Not the pencil: that is the paint part's icon in the row beside it
		line.AddChild( new PicassoIconButton( "chevron-right", "Open loadout", "Double-click", edit ) ).AddClass( "loadout-edit" );

		System.Action apply = () => Apply( id );
		card.AddEventListener( "onclick", apply );
		card.AddEventListener( "ondoubleclick", edit );
		System.Action<Sandbox.UI.PanelEvent> right = e => CardMenu( id );
		card.AddEventListener( "onrightclick", right );
	}

	// What it holds in words: "3 cosmetics, Paint, 2 weapon skins"
	string Summary( PicassoLoadout loadout )
	{
		var words = new List<string>();
		foreach ( var part in _system.Parts )
		{
			if ( !loadout.Has( part.Key() ) ) continue;
			var said = Describe( part, loadout );
			words.Add( said == "" ? part.Title() : said );
		}
		var unknown = Unknown( loadout );
		if ( unknown > 0 ) words.Add( unknown == 1 ? "1 part from a newer version" : $"{unknown} parts from a newer version" );
		return string.Join( ", ", words );
	}

	static string Describe( PicassoLoadoutPart part, PicassoLoadout loadout )
	{
		try
		{
			return part.Describe( loadout.Section( part.Key() ) ) ?? "";
		}
		catch ( Exception )
		{
			return "";
		}
	}

	int Unknown( PicassoLoadout loadout )
	{
		var unknown = 0;
		foreach ( var key in loadout.SectionKeys() )
			if ( _system.PartOf( key ) is null ) unknown++;
		return unknown;
	}

	// Right-click on a card: the detail's actions as a menu
	void CardMenu( string id )
	{
		var loadout = _system.Find( id );
		if ( loadout is null ) return;
		var menu = PicassoContextMenu.OpenAt( this, Mouse.Position );
		System.Action apply = () => Apply( id );
		menu.Add( "loadout-apply", "Put on", "Click", _system.Applying == "", "Still putting one on", apply );
		System.Action edit = () => OpenDetail( id );
		menu.Add( "chevron-right", "Open loadout", "Double-click", true, "", edit );
		System.Action update = () => UpdateFromCurrent( id );
		menu.Add( "save", "Update from what you wear", "", true, "", update );
		System.Action duplicate = () => Duplicate( id );
		menu.Add( "duplicate", "Duplicate", "", _system.Loadouts.Count < PicassoLoadoutBook.MostLoadouts, $"You have {PicassoLoadoutBook.MostLoadouts}", duplicate );
		System.Action code = () => ShowCode( id );
		menu.Add( "code", "Copy as code", "", true, "", code );
		menu.AddSeparator();
		System.Action remove = () => Delete( id );
		menu.Add( "delete", "Delete", "", true, "", remove );
	}

	// ------------------------------------------------------------------ a loadout's detail

	/// <summary>Opens loadout <paramref name="id"/>'s detail (a card's Open icon or double-click).</summary>
	public void OpenDetail( string id )
	{
		if ( _system.Find( id ) is null ) return;
		_open = id;
		ShowView();
	}

	void CloseDetail()
	{
		_open = "";
		_nameField = null;
		ShowView();
	}

	void ShowDetail()
	{
		_detail.DeleteChildren( true );
		_detailFoot.DeleteChildren( true );
		_nameField = null;
		HoldPictures();
		var loadout = _system.Find( _open );
		if ( loadout is null ) return;
		var id = loadout.Id;
		var index = _system.Loadouts.IndexOf( loadout );

		var head = _detail.AddChild<Sandbox.UI.Panel>( "loadouts-head" );
		System.Action back = CloseDetail;
		head.AddChild( new PicassoIconButton( "arrow-left", "Back", "Esc", back ) );
		var nameField = head.AddChild( new Sandbox.UI.TextEntry() );
		nameField.AddClass( "picasso-field" );
		nameField.AddClass( "loadouts-name-field" );
		nameField.Text = loadout.Name;
		nameField.MaxLength = PicassoLoadoutBook.MostNameLength;
		nameField.Tooltip = "Type to rename";
		nameField.TooltipClass = "picasso-tooltip";
		_nameField = nameField;
		System.Action<Sandbox.UI.PanelEvent> renamed = e => Rename( id, nameField.Text );
		nameField.AddEventListener( "onsubmit", renamed );
		nameField.AddEventListener( "onblur", renamed );
		if ( index < 9 ) head.AddChild( new Sandbox.UI.Label( "Key " + (index + 1) ) ).AddClass( "loadouts-key-chip" );

		var main = _detail.AddChild<Sandbox.UI.Panel>( "loadouts-main picasso-scroll" );
		var picture = main.AddChild<Sandbox.UI.Panel>( "loadouts-big-picture" );
		ShowPicture( picture, loadout );
		_stills?.Sweep();

		var side = main.AddChild<Sandbox.UI.Panel>( "loadouts-side" );
		side.AddChild( new Sandbox.UI.Label( "What it puts on" ) ).AddClass( "loadouts-caption" );
		var parts = side.AddChild<Sandbox.UI.Panel>( "loadouts-parts" );
		foreach ( var part in _system.Parts ) PartRow( parts, loadout, part );
		var unknown = Unknown( loadout );
		if ( unknown > 0 ) side.AddChild( new Sandbox.UI.Label( (unknown == 1 ? "1 part" : unknown + " parts") + " from a newer version of Picasso: kept, put on there" ) ).AddClass( "loadouts-note" );

		var tools = side.AddChild<Sandbox.UI.Panel>( "loadouts-tools" );
		System.Action update = () => UpdateFromCurrent( id );
		var updateButton = tools.AddChild( new PicassoButton( "Update from what you wear", "secondary", update ) );
		updateButton.Tooltip = "Takes what you wear now into the parts switched on";
		System.Action duplicate = () => Duplicate( id );
		tools.AddChild( new PicassoIconButton( "duplicate", "Duplicate", "", duplicate ) )
			.SetEnabled( _system.Loadouts.Count < PicassoLoadoutBook.MostLoadouts, $"You have {PicassoLoadoutBook.MostLoadouts}: delete one first" );
		System.Action code = () => ShowCode( id );
		tools.AddChild( new PicassoIconButton( "code", "Copy as code", "", code ) );
		System.Action earlier = () => _system.Move( id, index - 1 );
		tools.AddChild( new PicassoIconButton( "chevron-left", "Move earlier", "", earlier ) ).SetEnabled( index > 0, "It is first" );
		System.Action later = () => _system.Move( id, index + 1 );
		tools.AddChild( new PicassoIconButton( "chevron-right", "Move later", "", later ) ).SetEnabled( index < _system.Loadouts.Count - 1, "It is last" );

		var foot = _detailFoot;
		System.Action remove = () => Delete( id );
		foot.AddChild( new PicassoButton( "Delete loadout", "destructive", remove ) );
		foot.AddChild<Sandbox.UI.Panel>( "loadouts-spacer" );
		System.Action apply = () => Apply( id );
		var put = foot.AddChild( new PicassoButton( _system.Applying == id ? "Putting it on" : "Put on", "primary", apply ) );
		put.SetEnabled( _system.Applying == "", "Still putting one on" );
	}

	// One part: its icon, name and what it holds; the switch puts it in (from what you wear now) or leaves it out
	void PartRow( Sandbox.UI.Panel into, PicassoLoadout loadout, PicassoLoadoutPart part )
	{
		var key = part.Key();
		var has = loadout.Has( key );
		var row = into.AddChild<Sandbox.UI.Panel>( "loadouts-part" );
		row.SetClass( "off", !has );
		var icon = row.AddChild<Sandbox.UI.Panel>( "loadout-icon" );
		if ( part.Icon() != "" ) icon.Style.SetBackgroundImage( part.Icon() );
		row.AddChild( new Sandbox.UI.Label( part.Title() ) ).AddClass( "loadouts-part-name" );
		var said = has ? Describe( part, loadout ) : "Left out";
		var what = row.AddChild( new Sandbox.UI.Label( said ) );
		what.AddClass( "loadouts-part-text" );
		PicassoText.Clip( what );
		var toggle = row.AddChild( new PicassoToggle() );
		toggle.Set( has, false );
		toggle.Tooltip = has ? "On: putting it on puts this back. Off leaves it out" : "Off: switching it on takes it from what you wear now";
		toggle.TooltipClass = "picasso-tooltip";
		var id = loadout.Id;
		System.Action<bool> flip = on =>
		{
			var before = _system.Find( id )?.Copy();
			if ( !_system.SetIncluded( id, key, on ) )
			{
				PicassoToasts.Show( this, _system.LastError, "error", "", null );
				toggle.Set( !on, false );
				return;
			}
			System.Action undo = () => Revert( before );
			PicassoToasts.Show( this, on ? part.Title() + " taken from what you wear now" : part.Title() + " left out", "ok", "Undo", undo );
		};
		toggle.Changed = flip;
	}

	// ------------------------------------------------------------------ actions

	/// <summary>Puts loadout <paramref name="id"/> on (a card's click, its number key, Put on).</summary>
	public void Apply( string id )
	{
		if ( id == "" || _system.Applying != "" ) return;
		if ( !_system.Apply( id ) ) PicassoToasts.Show( this, _system.LastError, "error", "", null );
		else PicassoUiSound.Confirm();
		ShowView();
	}

	/// <summary>Save what you wear: a new loadout, its detail opened with the name ready to type.</summary>
	public void SaveCurrent()
	{
		var id = _system.SaveCurrent( "" );
		if ( id == "" )
		{
			PicassoToasts.Show( this, _system.LastError, "error", "", null );
			return;
		}
		PicassoUiSound.Confirm();
		PicassoMotion.Sweep( _window );
		// The new one opens, its name ready to type over
		_search.Text = "";
		_query = "";
		_page = (_system.Loadouts.Count - 1) / PerPage;
		_open = id;
		ShowView();
		_focusName = true;
	}

	void Rename( string id, string name )
	{
		var loadout = _system.Find( id );
		if ( loadout is null || (name ?? "").Trim() == "" || name == loadout.Name ) return;
		var before = loadout.Copy();
		var got = _system.Rename( id, name );
		if ( got == "" )
		{
			PicassoToasts.Show( this, _system.LastError, "error", "", null );
			return;
		}
		System.Action undo = () => Revert( before );
		PicassoToasts.Show( this, "Renamed to " + got, "ok", "Undo", undo );
	}

	void UpdateFromCurrent( string id )
	{
		var loadout = _system.Find( id );
		if ( loadout is null ) return;
		var before = loadout.Copy();
		if ( !_system.UpdateFromCurrent( id ) )
		{
			PicassoToasts.Show( this, _system.LastError, "error", "", null );
			return;
		}
		System.Action undo = () => Revert( before );
		PicassoToasts.Show( this, "Updated " + loadout.Name + " from what you wear", "ok", "Undo", undo );
	}

	void Duplicate( string id )
	{
		var copy = _system.Duplicate( id );
		if ( copy == "" )
		{
			PicassoToasts.Show( this, _system.LastError, "error", "", null );
			return;
		}
		System.Action undo = () => _system.Delete( copy );
		var made = _system.Find( copy );
		PicassoToasts.Show( this, "Made " + (made is null ? "a copy" : made.Name), "ok", "Undo", undo );
	}

	void Delete( string id )
	{
		var gone = _system.Delete( id );
		if ( gone is null ) return;
		if ( _open == id ) _open = "";
		System.Action undo = () =>
		{
			if ( !_system.Restore( gone ) ) PicassoToasts.Show( this, _system.LastError, "error", "", null );
		};
		PicassoToasts.Show( this, "Deleted " + gone.Loadout.Name, "ok", "Undo", undo );
		ShowView();
	}

	void Revert( PicassoLoadout before )
	{
		if ( !_system.Revert( before ) ) PicassoToasts.Show( this, _system.LastError, "error", "", null );
	}

	// Scripts can't reach the clipboard: the code shows selected in a field, for Ctrl+C
	void ShowCode( string id )
	{
		var loadout = _system.Find( id );
		if ( loadout is null ) return;
		var code = _system.ExportCode( id );
		var modal = PicassoModal.Open( this, "m", "Copy as code", loadout.Name );
		modal.AddClass( "loadout-code" );
		Note( modal.Body, $"The whole loadout as text ({Math.Max( 1, code.Length / 1024 )} KB). Anyone can add it with Import code." );
		var field = modal.Body.AddChild( new Sandbox.UI.TextEntry() );
		field.AddClass( "picasso-field" );
		field.AddClass( "loadout-code-text" );
		field.Multiline = true;
		field.Text = code;
		Note( modal.Body, "Press Ctrl+C to copy" );
		System.Action close = modal.Close;
		modal.AddAction( "Close", "primary", close );
		field.Focus();
		var label = field.Children.OfType<Sandbox.UI.Label>().FirstOrDefault();
		if ( label is not null ) label.SetSelection( 0, code.Length );
	}

	void OpenImport()
	{
		var modal = PicassoModal.Open( this, "m", "Import code", "" );
		modal.AddClass( "loadout-code" );
		Note( modal.Body, "Paste a loadout's code (Ctrl+V). It is added to your loadouts; put it on from its card." );
		var field = modal.Body.AddChild( new Sandbox.UI.TextEntry() );
		field.AddClass( "picasso-field" );
		field.AddClass( "loadout-code-text" );
		field.Multiline = true;
		field.Placeholder = "Loadout code";
		var answer = Note( modal.Body, "" );
		answer.AddClass( "warning" );
		answer.SetClass( "hidden", true );
		System.Action cancel = modal.Close;
		modal.AddAction( "Cancel", "secondary", cancel );
		System.Action take = () =>
		{
			var id = _system.ImportCode( field.Text ?? "" );
			if ( id == "" )
			{
				answer.Text = _system.LastError;
				answer.SetClass( "hidden", false );
				return;
			}
			modal.Close();
			var added = _system.Find( id );
			System.Action undo = () => _system.Delete( id );
			PicassoToasts.Show( this, "Added " + (added is null ? "it" : added.Name), "ok", "Undo", undo );
			_page = (_system.Loadouts.Count - 1) / PerPage;
			ShowView();
		};
		modal.AddAction( "Import loadout", "primary", take );
		field.Focus();
	}

	Sandbox.UI.Label Note( Sandbox.UI.Panel into, string text )
	{
		var label = into.AddChild( new Sandbox.UI.Label( text ) );
		label.AddClass( "loadouts-note" );
		return label;
	}
}
