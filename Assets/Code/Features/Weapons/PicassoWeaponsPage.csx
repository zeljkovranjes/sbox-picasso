/// <summary>
/// Weapons: a floating window over the 3D view (<see cref="PicassoWindow"/>, kept in <c>picasso/weapons-window.json</c>)
/// beside your character, in two levels.
/// - The catalog: the item (the weapon in your hands first, then your others), a search and the more icon (skin code,
///   share as text, new finish) on one bar; chips under it (All, Yours, then the preset categories: Finishes, Patterns,
///   Motion, Scripted); a grid of large cards, each the item itself turning in that look, 12 a page; the footer counts
///   them, pages them, makes a new skin (a new finish under Finishes) and holds the primary bottom right. Your cards:
///   Original and your skins (a click wears it; the more icon or right-click: Edit, Rename, Duplicate, Copy and paste
///   paint, Edit code, Share as text, Publish, Delete with Undo; a double-click edits). Presets: hovering tries one on,
///   a click keeps it on to look at and the primary becomes Use preset; a double-click uses it. Under Finishes your own
///   finishes come first and open their editor. The chip, its page and the search are remembered.
/// - One level deeper, a back arrow before the title: the skin in use, painted on the whole weapon or one part (picked
///   in the Paint row, or by clicking it on the weapon in 3D): Basic open (a part's prop, colour, finish, pattern,
///   motion, glow), Advanced folded; a part with a prop shows the gizmo on the weapon (drag it, or G, R, S) and its
///   numbers in a fold-out. The whole weapon also has its Stickers (add one by name: it goes on the side facing you;
///   pick one in the list or by clicking it on the weapon, then the gizmo slides it over the surface, turns and sizes
///   it; its tint, size and turn as rows) and Effects. Footer: Edit code, Reset part, Done.
/// - A finish (its editor and sharing) and the share text open at that level too.
/// In 3D: the part under the mouse is outlined; a click opens it; the 3D right-click menu gets its actions. Every
/// change shows at once and is kept as the skin's code (and reaches other players with it).
/// </summary>
public sealed class PicassoWeaponsPage : Sandbox.UI.Panel
{
	const string StyleSheetPath = "/Code/Features/Weapons/PicassoWeaponsPage.scss";
	const string ControlsPath = "/Code/Core/Controls/PicassoControls.scss";
	const string WindowPath = "picasso/weapons-window.json";
	const float HoverSeconds = 0.06f;
	// Cards a row; the rows a page are as many as the grid shows whole (FitPage)
	const int Columns = 3;
	// A card's height and the gap between rows (UI units) until a card is laid out and measured, and a preview's least
	// height (the stylesheet's; FitPage makes previews taller to fill the grid)
	const float CardHeight = 176f;
	const float PreviewHeight = 136f;
	const float CardGap = 12f;
	const float GridPadding = 32f;
	// At most this many rows a page, so a maximised window keeps at most 12 previews (each is a scene of its own)
	const int MostRows = 4;
	const string AllKind = "all";
	const string YoursKind = "yours";
	const string CatalogView = "catalog";
	const string SkinView = "skin";
	const string FinishView = "finish";
	const string ShareView = "share";

	Scene _scene;
	PicassoWeaponSystem _system;
	PicassoWindow _window;
	Sandbox.UI.Panel _root;
	PicassoWeaponGizmo _gizmo;
	// Your character hidden round the weapon in your hands while the window works on it
	PicassoWeaponAlone _alone = new PicassoWeaponAlone();

	string _key = "";
	bool _followHeld = true;
	string _view = CatalogView;
	string _kind = AllKind;
	int _page;
	string _query = "";
	string _target = "";
	int _finishPick = -1;
	int _renaming = -1;
	string _picked = "";
	string _previewing = "";
	PicassoItemLook _look;
	PicassoItemPaint _copied;
	int _changesShown;
	int _partsShown = -1;
	float _hoveredAt;
	string _hovered = "";

	// The catalog's pieces
	Sandbox.UI.TextEntry _search;
	Sandbox.UI.Panel _chips;
	Sandbox.UI.Panel _grid;
	Sandbox.UI.Label _count;
	PicassoPager _pager;
	PicassoButton _make;
	PicassoButton _primary;
	List<Sandbox.UI.Label> _chipLabels = new List<Sandbox.UI.Label>();
	List<string> _chipKinds = new List<string>();

	// The skin's pieces
	PicassoWeaponPaintEditor _editor;
	PicassoDropdown _openDropdown;
	PicassoPropertySection _numbers;
	List<PicassoSlider> _numberSliders = new List<PicassoSlider>();
	// The part whose prop the numbers place (the gizmo's too while the weapon is held)
	PicassoItemPaint _numberPaint;
	// The skin's sticker picked in the Stickers section (-1 none), and its size and turn rows
	int _stickerPick = -1;
	PicassoSlider _stickerSize;
	PicassoSlider _stickerTurn;

	public PicassoWeaponsPage( Scene scene )
	{
		_scene = scene;
		_system = scene.GetSystem<PicassoWeaponSystem>();
		StyleSheet.Load( ControlsPath );
		StyleSheet.Load( StyleSheetPath );
		AddClass( "picasso-weapons-host" );

		_window = AddChild( new PicassoWindow( "Weapons", WindowPath, 560f, 480f, 720f, 680f, true ) );
		System.Action fold = () => PicassoMenuSection.Fold( this );
		_window.AddClose( fold );
		_window.AddClass( "picasso-weapons-window" );
		// The catalog's grid and a skin's sections scroll edge to edge with their own padding
		_root = _window.Body;
		_root.AddClass( "flush" );

		System.Action committed = Commit;
		_gizmo = new PicassoWeaponGizmo( scene, committed );

		// The cards' stills: the world model wearing each look, rendered once (kept on disk) by one off-screen camera
		_stills = new PicassoStillCache( "picasso-weapon-still", "picasso/weapon-stills", 192 );
		_stills.View = new Angles( 10f, 115f, 0f );
		_stillDresser = _system.NewDresser();
		System.Func<SkinnedModelRenderer, bool> dress = DressStill;
		_stills.Dress = dress;
		System.Action<SkinnedModelRenderer> undress = stand => _stillDresser.Clear();
		_stills.Undress = undress;
		_liveDresser = _system.NewDresser();

		World = new PicassoWorldInput();
		System.Action<string> pressed = Pressed;
		World.Pressed = pressed;
		System.Action<string> released = Released;
		World.Released = released;
		System.Action<PicassoKey> key = Key;
		World.Key = key;
		System.Action<PicassoContextMenu> menu = WorldMenu;
		World.Menu = menu;
		System.Func<bool> busy = () => _gizmo.Busy;
		World.Busy = busy;

		_key = _system.Held;
		var keptKind = PicassoUiMemory.Get( "weapons/kind", AllKind );
		_kind = keptKind == YoursKind || _system.Presets.Categories.Contains( keptKind ) ? keptKind : AllKind;
		_page = KeptPage();
		_view = PicassoUiMemory.Get( "weapons/view", CatalogView ) == SkinView ? SkinView : CatalogView;
		Rebuild();
	}

	/// <summary>Clicks, keys and the 3D context menu over the world (see the class notes).</summary>
	public PicassoWorldInput World { get; private set; }

	/// <summary>The floating window.</summary>
	public PicassoWindow Window => _window;

	/// <summary>The view shown: "catalog", "skin", "finish" or "share" (for checks).</summary>
	public string View => _view;

	/// <summary>The catalog's chip: "all", "yours" or a preset category (for checks).</summary>
	public string Kind => _kind;

	/// <summary>The catalog's page, and how many cards a page holds (the rows that fit, three a row).</summary>
	public int Page => _page;
	public int PerPage => _perPage;

	/// <summary>The part being painted in the skin view ("" for the whole item).</summary>
	public string Target => _target;

	/// <summary>The gizmo on a part's prop or a sticker (checks drive it as G, R, S would).</summary>
	public PicassoWeaponGizmo Gizmo => _gizmo;

	/// <summary>The skin's sticker picked in the Stickers section (-1 none).</summary>
	public int StickerPick => _stickerPick;

	/// <summary>Picks the skin's sticker <paramref name="index"/> as a click on it does (-1 none).</summary>
	public void PickSticker( int index )
	{
		_stickerPick = index;
		Rebuild();
	}

	/// <summary>Picks a chip as a click on it does.</summary>
	public void ShowKind( string kind )
	{
		if ( kind == _kind ) return;
		SetKind( kind );
		ShowChips();
		ShowGrid();
	}

	/// <summary>Types <paramref name="text"/> into the catalog's search.</summary>
	public void Search( string text )
	{
		if ( _search is not null ) _search.Text = text ?? "";
	}

	/// <summary>Turns the catalog to <paramref name="page"/> as the pager does.</summary>
	public void TurnTo( int page )
	{
		_pager?.Turn( page );
	}

	/// <summary>Whether the window's one live preview exists (made on the first hover, kept while the window is open).</summary>
	public bool HasLivePreview => _live is not null && _live.IsValid();

	/// <summary>The cards' stills kept now, and how many wait to be made (for checks).</summary>
	public int Stills => _stills.Count;
	public int StillsWaiting => _stills.Waiting;

	/// <summary>Turns the item live in card <paramref name="index"/> of the page (as the mouse over it does); -1 puts it away.</summary>
	public void HoverCard( int index )
	{
		if ( index < 0 || _grid is null || !_grid.IsValid() )
		{
			ReleaseLive();
			return;
		}
		var at = 0;
		foreach ( var card in _grid.Children )
		{
			if ( !card.HasClass( "wp-card" ) ) continue;
			if ( at++ != index ) continue;
			foreach ( var preview in card.Children )
				if ( preview.HasClass( "wp-preview" ) && PreviewModel() != "" ) ShowLive( preview, PreviewModel(), "" );
			return;
		}
	}

	/// <summary>The window takes the mouse over all of it.</summary>
	public Sandbox.UI.Panel MouseOwner => _window;

	/// <summary>How far (pixels) the camera moves your character from the middle of a <paramref name="width"/> screen, to stand beside the window.</summary>
	public float CharacterShift( float from, float width ) => _window.CharacterShift( from, width );

	/// <summary>The held weapon's renderer while it shows alone (the window is on the weapon in your hands), else null: the menu frames it.</summary>
	public ModelRenderer Alone => _alone.Weapon;

	/// <summary>Go back one level: a rename, a preset kept on, the skin, a finish or the share text to the catalog; false at the catalog.</summary>
	public bool Back()
	{
		if ( _renaming >= 0 )
		{
			_renaming = -1;
			ShowGrid();
			return true;
		}
		if ( _view != CatalogView )
		{
			Open( CatalogView );
			return true;
		}
		if ( _picked != "" )
		{
			Unpick();
			return true;
		}
		return false;
	}

	/// <summary>Shows the skins of item <paramref name="key"/> (a weapon's world model, or a cosmetic's clothing path).</summary>
	public void OpenSkins( string key )
	{
		if ( string.IsNullOrEmpty( key ) ) return;
		_key = key;
		_followHeld = key == _system.Held;
		_kind = YoursKind;
		PicassoUiMemory.Set( "weapons/kind", _kind );
		_page = KeptPage();
		Open( CatalogView );
	}

	/// <summary>Opens the finish editor on your finish called <paramref name="name"/> (the Finishes chip when it isn't one of yours).</summary>
	public void OpenFinish( string name )
	{
		for ( int i = 0; i < _system.FinishCount; i++ )
		{
			if ( _system.FinishName( i ) != name ) continue;
			OpenFinishIndex( i );
			return;
		}
		SetKind( PicassoItemPreset.FinishCategory );
		Open( CatalogView );
	}

	public override void OnDeleted()
	{
		base.OnDeleted();
		_system.StopTryOn();
		_system.OutlineHeld( "" );
		_gizmo.Clear();
		_alone.Restore();
		_liveDresser.Clear();
		if ( _live is not null && _live.IsValid() ) _live.Delete( true );
		_live = null;
		_stillDresser.Clear();
		_stills.Destroy();
	}

	// ---- Views

	void Open( string view )
	{
		if ( view != CatalogView && _picked != "" ) Unpick();
		if ( _previewing != "" )
		{
			_previewing = "";
			_system.StopTryOn();
		}
		_view = view;
		PicassoUiMemory.Set( "weapons/view", view == SkinView ? SkinView : CatalogView );
		Rebuild();
	}

	void Rebuild()
	{
		_openDropdown = null;
		_editor = null;
		_numbers = null;
		_numberPaint = null;
		_numberSliders.Clear();
		_stickerSize = null;
		_stickerTurn = null;
		_search = null;
		_grid = null;
		_chips = null;
		_pager = null;
		_count = null;
		_make = null;
		_primary = null;
		_chipLabels.Clear();
		_chipKinds.Clear();
		ReleaseLive();
		ForgetWaiting();
		_root.DeleteChildren( true );
		_window.Strip.DeleteChildren( true );
		_window.Tools.DeleteChildren( true );
		_window.Footer.DeleteChildren( true );
		_placing = false;
		_changesShown = _system.Changes;
		_skinShown = _system.ActiveSkin( _key );
		_sourceShown = _system.SkinSource( _key, _skinShown );
		_look = _system.SkinLook( _key, _skinShown );

		if ( _view == SkinView && _key != "" ) BuildSkin();
		else if ( _view == FinishView ) BuildFinish();
		else if ( _view == ShareView && _key != "" ) BuildShare();
		else
		{
			_view = CatalogView;
			BuildCatalog();
		}
		// The gizmo keeps its target (and its undo) when the same prop or sticker is placed again, else lets go
		if ( !_placing ) _gizmo.Target = null;
	}

	bool Cosmetic => _key.EndsWith( ".clothing" ) || _key.Contains( "clothes" );

	// ---- The catalog

	void BuildCatalog()
	{
		_window.Title = "Weapons";
		var bar = _window.Strip;
		ItemPicker( bar );
		var field = bar.AddChild<Sandbox.UI.Panel>( "picasso-search-field wp-search" );
		PicassoIcons.Add( field, "search" );
		_search = field.AddChild( new Sandbox.UI.TextEntry() );
		_search.AddClass( "picasso-search" );
		_search.Placeholder = "Search skins and presets";
		_search.Text = _query;
		System.Action<Sandbox.UI.PanelEvent> escape = e =>
		{
			if ( _search.Text == "" ) return;
			_search.Text = "";
			e.StopPropagation();
		};
		_search.AddEventListener( "onescape", escape );
		System.Action more = OpenMore;
		_window.Tools.AddChild( new PicassoIconButton( "more", "More: skin code, share, new finish", "", more ) );

		_chips = _root.AddChild<Sandbox.UI.Panel>( "wp-chips" );
		Chip( AllKind, "All", "Your skins and every preset" );
		Chip( YoursKind, "Yours", "The original and your skins" );
		foreach ( var category in _system.Presets.Categories )
			Chip( category, PicassoItemPreset.CategoryTitle( category ), category == PicassoItemPreset.FinishCategory ? "Your finishes and the preset finishes" : "Presets: " + PicassoItemPreset.CategoryTitle( category ).ToLowerInvariant() );
		ShowChips();

		Refusal( _root );
		_grid = _root.AddChild<Sandbox.UI.Panel>( "wp-grid" );

		var foot = _window.Footer;
		_count = foot.AddChild( new Sandbox.UI.Label( "" ) );
		_count.AddClass( "wp-count" );
		_pager = foot.AddChild( new PicassoPager() );
		System.Action<int> turned = page =>
		{
			_page = page;
			ShowGrid();
		};
		_pager.Changed = turned;
		foot.AddChild<Sandbox.UI.Panel>( "wp-spacer" );
		System.Action make = () =>
		{
			if ( _kind == PicassoItemPreset.FinishCategory ) NewFinish();
			else NewSkin();
		};
		_make = foot.AddChild( new PicassoButton( "New skin", "secondary", make ) );
		System.Action primary = () =>
		{
			if ( _picked != "" ) UsePreset( _picked );
			else OpenSkin( _target );
		};
		_primary = foot.AddChild( new PicassoButton( "Edit skin", "primary", primary ) );
		ShowGrid();
	}

	void Chip( string kind, string label, string tip )
	{
		var chip = _chips.AddChild( new Sandbox.UI.Label( label ) );
		chip.AddClass( "wp-chip" );
		chip.Tooltip = tip;
		chip.TooltipClass = "picasso-tooltip";
		System.Action pick = () =>
		{
			if ( kind == _kind ) return;
			SetKind( kind );
			ShowChips();
			ShowGrid();
		};
		chip.AddEventListener( "onclick", pick );
		_chipLabels.Add( chip );
		_chipKinds.Add( kind );
	}

	void ShowChips()
	{
		for ( int i = 0; i < _chipLabels.Count; i++ ) _chipLabels[i].SetClass( "on", _chipKinds[i] == _kind );
	}

	void SetKind( string kind )
	{
		_kind = kind;
		PicassoUiMemory.Set( "weapons/kind", kind );
		_page = KeptPage();
		if ( _picked != "" ) Unpick();
	}

	// The page of this chip you were on last
	int KeptPage() => PicassoUiMemory.GetNumber( "weapons/page/" + _kind, 0 );

	void ItemPicker( Sandbox.UI.Panel bar )
	{
		var weapons = bar.AddChild( new PicassoDropdown() );
		weapons.AddClass( "wp-item" );
		var known = _system.KnownWeapons();
		if ( _key != "" && !known.Contains( _key ) ) known.Insert( 0, _key );
		foreach ( var key in known )
			weapons.Add( key, _system.WeaponName( key ) + (key == _system.Held ? " (in hand)" : "") );
		weapons.Set( _key, false );
		weapons.Default = _system.Held;
		weapons.Tooltip = Cosmetic ? "The item whose skins show" : "The weapon whose skins show: the one in your hands first";
		weapons.TooltipClass = "picasso-tooltip";
		System.Action<string> pick = key =>
		{
			_key = key;
			_followHeld = key == _system.Held;
			_target = "";
			if ( _picked != "" ) Unpick();
			Open( CatalogView );
		};
		weapons.Changed = pick;
		weapons.Opened = Opened;
	}

	// What the open chip and the search show, as ids: "original", "skin:3", "finish:1", "preset:Name"
	List<string> Entries()
	{
		var entries = new List<string>();
		if ( _key == "" ) return entries;
		var query = _query;
		if ( _kind == AllKind || _kind == YoursKind )
		{
			if ( Matches( "Original", "" ) ) entries.Add( "original" );
			for ( int i = 0; i < _system.SkinCount( _key ); i++ )
				if ( Matches( _system.SkinName( _key, i ), "" ) ) entries.Add( "skin:" + i );
		}
		if ( _kind == PicassoItemPreset.FinishCategory )
		{
			for ( int i = 0; i < _system.FinishCount; i++ )
				if ( Matches( _system.FinishName( i ), "" ) ) entries.Add( "finish:" + i );
		}
		if ( _kind == YoursKind ) return entries;
		var presets = _kind == AllKind ? _system.Presets.All : _system.Presets.InCategory( _kind );
		foreach ( var preset in presets )
			if ( Matches( preset.Name, preset.About ) ) entries.Add( "preset:" + preset.Name );
		return entries;
	}

	bool Matches( string name, string about )
	{
		if ( _query == "" ) return true;
		return name.IndexOf( _query, System.StringComparison.OrdinalIgnoreCase ) >= 0 || about.IndexOf( _query, System.StringComparison.OrdinalIgnoreCase ) >= 0;
	}

	void ShowGrid()
	{
		if ( _grid is null || !_grid.IsValid() ) return;
		// The live preview leaves its card before the cards go (it is kept for the next hover)
		ReleaseLive();
		ForgetWaiting();
		// Stills no card of this page asks for again are freed once it is built (Sweep)
		_stills.Hold();
		_grid.DeleteChildren( true );
		_firstCard = null;
		_firstPreview = null;

		if ( _key == "" )
		{
			Empty( _grid, "weapon", "Nothing in your hands", "Hold a weapon to skin it, or pick one above." );
			ShowFoot( 0, 0, 0 );
			return;
		}

		var entries = Entries();
		var pages = (entries.Count + _perPage - 1) / _perPage;
		_page = Math.Clamp( _page, 0, Math.Max( 0, pages - 1 ) );
		if ( _query == "" ) PicassoUiMemory.SetNumber( "weapons/page/" + _kind, _page );
		_pager?.Set( _page, pages );
		var first = _page * _perPage;
		var end = Math.Min( entries.Count, first + _perPage );
		for ( int i = first; i < end; i++ ) Card( entries[i] );
		if ( entries.Count == 0 )
		{
			if ( _query != "" ) Empty( _grid, "search", "Nothing matches \u201c" + _query + "\u201d", "Try another word, or clear the search to see everything." );
			else Empty( _grid, "look", "No presets here yet", "Pick another chip above." );
		}
		ShowFoot( first, end, entries.Count );
		_stills.Sweep();
	}

	// The cards a page now, the first card shown and its preview (measured for the rows that fit), the width that makes
	// three a row fill it exactly and the previews' height that makes the rows fill it to its bottom (UI units; 0 until
	// the grid is laid out)
	int _perPage = Columns * 2;
	Sandbox.UI.Panel _firstCard;
	Sandbox.UI.Panel _firstPreview;
	float _cardWidth;
	float _previewHeight;

	// As many whole rows as the grid's height holds (at least one): the window sized or maximised shows more or fewer
	// cards a page, the first card shown staying on the page shown; each card a third of the row less the gaps, and the
	// height the rows leave over shared out to the previews, so no empty band stays under them (a maximised window at the
	// most rows keeps its previews no taller than wide)
	void FitPage()
	{
		if ( _grid is null || !_grid.IsValid() ) return;
		var scale = MathF.Max( _grid.ScaleToScreen, 0.01f );
		var height = _grid.Box.Rect.Height / scale;
		if ( height <= 0f ) return;
		// Less 2 screen pixels (at least 2 units): the UI rounds each card to whole screen pixels, and three cards a hair too
		// wide wrap to two a row (seen at 1305 px wide, and in a small game view: 2 a row, 3 rows, the last cut off)
		var width = MathF.Floor( (_grid.Box.Rect.Width / scale - GridPadding - CardGap * (Columns - 1)) / Columns ) - MathF.Max( 2f, 2f / scale );
		if ( width > 0f && MathF.Abs( width - _cardWidth ) >= 1f )
		{
			_cardWidth = width;
			foreach ( var child in _grid.Children )
				if ( child.HasClass( "wp-card" ) ) child.Style.Width = Sandbox.UI.Length.Pixels( width );
		}
		// The card's height once measured, as it is with its preview at the stylesheet's height (a card made this frame
		// isn't laid out yet: falling back to the default then made the rows a page flip every frame, rebuilding the grid
		// and its previews each time)
		var measured = _firstCard is not null && _firstCard.IsValid() ? _firstCard.Box.Rect.Height / scale : 0f;
		var measuredPreview = _firstPreview is not null && _firstPreview.IsValid() ? _firstPreview.Box.Rect.Height / scale : 0f;
		if ( measured > 0f && measuredPreview > 0f ) _cardHeight = measured - measuredPreview + PreviewHeight;
		var card = _cardHeight > 0f ? _cardHeight : CardHeight;
		var rows = Math.Clamp( (int)((height - GridPadding + CardGap) / (card + CardGap)), 1, MostRows );
		// Less 2 screen pixels (at least 2 units) for the grid's line and the rounding to whole screen pixels, as for the width
		var left = height - GridPadding - rows * card - (rows - 1) * CardGap - MathF.Max( 2f, 2f / scale );
		var preview = PreviewHeight + MathF.Max( 0f, MathF.Floor( left / rows ) );
		if ( rows == MostRows && _cardWidth > 0f ) preview = MathF.Min( preview, MathF.Max( PreviewHeight, _cardWidth ) );
		if ( MathF.Abs( preview - _previewHeight ) >= 1f )
		{
			_previewHeight = preview;
			foreach ( var child in _grid.Children )
				foreach ( var part in child.Children )
					if ( part.HasClass( "wp-preview" ) ) part.Style.Height = Sandbox.UI.Length.Pixels( preview );
		}
		var perPage = rows * Columns;
		if ( perPage == _perPage ) return;
		var first = _page * _perPage;
		_perPage = perPage;
		_page = first / perPage;
		ShowGrid();
	}

	void ShowFoot( int first, int end, int total )
	{
		if ( _count is not null ) _count.Text = total == 0 ? "" : (first + 1) + "-" + end + " of " + total;
		_make?.SetClass( "hidden", _key == "" );
		if ( _make is not null ) _make.Text = _kind == PicassoItemPreset.FinishCategory ? "New finish" : "New skin";
		if ( _primary is null ) return;
		_primary.Text = _picked != "" ? "Use preset" : "Edit skin";
		_primary.SetEnabled( _key != "", "Pick a weapon first" );
	}

	// One card: the item turning in that look, a strip of its colours and its name (a code mark on a scripted one)
	void Card( string id )
	{
		var active = _system.ActiveSkin( _key );
		var card = _grid.AddChild<Sandbox.UI.Panel>( "wp-card" );
		if ( _firstCard is null ) _firstCard = card;
		if ( _cardWidth > 0f ) card.Style.Width = Sandbox.UI.Length.Pixels( _cardWidth );
		var preview = card.AddChild<Sandbox.UI.Panel>( "wp-preview" );
		if ( _firstCard == card ) _firstPreview = preview;
		if ( _previewHeight > 0f ) preview.Style.Height = Sandbox.UI.Length.Pixels( _previewHeight );
		var strip = card.AddChild<Sandbox.UI.Panel>( "wp-strip" );
		var text = card.AddChild<Sandbox.UI.Panel>( "wp-card-text" );
		var name = "";
		var colour = "";
		// The look's code: what the still shows (the original: none)
		var source = "";
		PicassoItemLook look = null;

		if ( id == "original" )
		{
			name = "Original";
			card.SetClass( "on", active == -1 );
			card.Tooltip = (Cosmetic ? "The item" : "The weapon") + " as it comes: no skin, effects or paint. Click to wear it.";
			System.Action use = () =>
			{
				_system.UseSkin( _key, -1 );
				ShowGrid();
			};
			card.AddEventListener( "onclick", use );
			System.Action menu = OriginalMenu;
			card.AddEventListener( "onrightclick", menu );
		}
		else if ( id.StartsWith( "skin:" ) )
		{
			var index = int.Parse( id.Substring( 5 ) );
			name = _system.SkinName( _key, index );
			look = _system.SkinLook( _key, index );
			source = _system.SkinSource( _key, index );
			colour = MainColour( look );
			card.SetClass( "on", active == index );
			card.Tooltip = "Click to wear it, double-click to edit it" + (look.HasScript ? ". Its code runs while the item is held." : "");
			if ( look.HasScript ) PicassoIcons.Add( card, "code" ).AddClass( "wp-script-mark" );
			if ( index == _renaming )
			{
				Rename( card, index, name );
				name = "";
			}
			else
			{
				System.Action use = () =>
				{
					_system.UseSkin( _key, index );
					ShowGrid();
				};
				card.AddEventListener( "onclick", use );
				System.Action edit = () =>
				{
					_system.UseSkin( _key, index );
					OpenSkin( "" );
				};
				card.AddEventListener( "ondoubleclick", edit );
				System.Action menu = () => SkinMenu( index );
				card.AddEventListener( "onrightclick", menu );
				card.AddChild( new PicassoIconButton( "more", "More for " + name, "Right-click", menu ) ).AddClass( "wp-card-more" );
			}
		}
		else if ( id.StartsWith( "finish:" ) )
		{
			var index = int.Parse( id.Substring( 7 ) );
			var finish = _system.Finish( index );
			name = finish.Name;
			colour = finish.Colour;
			source = "Skin.Finish = \"" + finish.Name.Replace( "\\", "\\\\" ).Replace( "\"", "\\\"" ) + "\";";
			card.Tooltip = "Click to edit your finish: every skin using it changes with it";
			System.Action open = () => OpenFinishIndex( index );
			card.AddEventListener( "onclick", open );
			System.Action menu = () => FinishMenu( index );
			card.AddEventListener( "onrightclick", menu );
		}
		else
		{
			var presetName = id.Substring( 7 );
			var preset = _system.Presets.Find( presetName );
			if ( preset is null ) return;
			name = presetName;
			source = _system.PresetSkinSource( presetName );
			look = _system.LookFor( source );
			colour = MainColour( look );
			var scripted = preset.Category == PicassoItemPreset.ScriptCategory;
			card.SetClass( "on", _picked == presetName );
			card.Tooltip = preset.About + (scripted ? " Its code runs while the item is held." : "") + " Hover to try it on, click to keep it on, double-click to use it.";
			if ( scripted ) PicassoIcons.Add( card, "code" ).AddClass( "wp-script-mark" );
			System.Action enter = () =>
			{
				if ( _picked != "" ) return;
				_previewing = presetName;
				_system.TryOn( _key, _system.PresetSkinSource( presetName ) );
			};
			System.Action leave = () =>
			{
				if ( _previewing != presetName || _picked != "" ) return;
				_previewing = "";
				_system.StopTryOn();
			};
			card.AddEventListener( "onmouseover", enter );
			card.AddEventListener( "onmouseout", leave );
			System.Action pick = () => Pick( presetName );
			card.AddEventListener( "onclick", pick );
			System.Action use = () => UsePreset( presetName );
			card.AddEventListener( "ondoubleclick", use );
			System.Action menu = () => PresetMenu( presetName );
			card.AddEventListener( "onrightclick", menu );
		}
		card.TooltipClass = "picasso-tooltip";

		Strip( strip, look, colour );
		if ( name != "" ) PicassoText.Clip( text.AddChild( new Sandbox.UI.Label( name ) ) ).AddClass( "wp-card-name" );

		// A still of the item wearing the look, rendered once (its plain picture until it is ready); the card under the
		// mouse turns it live over the still instead (one preview scene for the whole window, see ShowLive)
		var picture = preview.AddChild<Sandbox.UI.Panel>( "wp-picture" );
		var model = PreviewModel();
		var still = model == "" ? null : _stills.Still( StillKey( model, source, look ), model, source );
		if ( still is not null ) picture.Style.SetBackgroundImage( still );
		else
		{
			picture.Style.SetBackgroundImage( PicassoWeaponOriginal.Picture( _key ) );
			if ( model != "" )
			{
				picture.AddClass( "waiting" );
				_stillPictures.Add( picture );
				_stillKeys.Add( StillKey( model, source, look ) );
				_stillModels.Add( model );
				_stillSources.Add( source );
			}
		}
		if ( model == "" ) return;
		var code = source;
		System.Action live = () => ShowLive( preview, model, code );
		card.AddEventListener( "onmouseover", live );
		System.Action unhover = () => HideLive( preview );
		card.AddEventListener( "onmouseout", unhover );
	}

	// The stills on their way: the picture each goes into, its key, model and the look's code
	List<Sandbox.UI.Panel> _stillPictures = new List<Sandbox.UI.Panel>();
	List<string> _stillKeys = new List<string>();
	List<string> _stillModels = new List<string>();
	List<string> _stillSources = new List<string>();
	PicassoStillCache _stills;
	PicassoItemSkinDresser _stillDresser;
	// What a still is kept by (PicassoWeaponSystem.StillKey); the look is read once per code there
	string StillKey( string model, string source, PicassoItemLook look ) => _system.StillKey( model, source );

	// The still's stand-in wearing the look being made: true once it is fully on
	bool DressStill( SkinnedModelRenderer stand ) => _system.DressStill( _stillDresser, stand, _stills.DressData );

	// Stills ready since the cards were made go into their pictures
	void ShowStills()
	{
		for ( int i = _stillPictures.Count - 1; i >= 0; i-- )
		{
			var picture = _stillPictures[i];
			var texture = picture is not null && picture.IsValid() ? _stills.Still( _stillKeys[i], _stillModels[i], _stillSources[i] ) : null;
			if ( picture is not null && picture.IsValid() && texture is null && !_stills.Failed( _stillKeys[i] ) ) continue;
			if ( texture is not null )
			{
				picture.Style.SetBackgroundImage( texture );
				picture.RemoveClass( "waiting" );
			}
			_stillPictures.RemoveAt( i );
			_stillKeys.RemoveAt( i );
			_stillModels.RemoveAt( i );
			_stillSources.RemoveAt( i );
		}
	}

	void ForgetWaiting()
	{
		_stillPictures.Clear();
		_stillKeys.Clear();
		_stillModels.Clear();
		_stillSources.Clear();
	}

	// The one live preview (a scene of its own, made the first time a card is hovered, kept while the window is open)
	// and the card it shows in. Turntables a card each held a scene a card and grew the editor by GBs
	PicassoTurntable _live;
	Sandbox.UI.Panel _liveIn;

	// The live preview's dresser and the look it wears (the hovered card's)
	PicassoItemSkinDresser _liveDresser;
	string _liveSource = "";
	PicassoItemLook _liveLook;

	// The item turning in a card's preview, wearing that card's look
	void ShowLive( Sandbox.UI.Panel preview, string model, string source )
	{
		if ( preview is null || !preview.IsValid() ) return;
		if ( _live is null || !_live.IsValid() )
		{
			_live = new PicassoTurntable( model );
			if ( !_live.HasModel )
			{
				_live.Delete( true );
				_live = null;
				return;
			}
		}
		else if ( _live.Renderer.Model is null || (_live.Renderer.Model.ResourcePath ?? "") != model ) _live.ShowModel( model );
		if ( _liveIn is not null && _liveIn.IsValid() ) _liveIn.RemoveClass( "live" );
		_live.Parent = preview;
		_liveSource = source ?? "";
		_liveLook = _liveSource == "" ? null : _system.LookFor( _liveSource );
		_liveDresser.Show( _live.Renderer, _liveLook, _liveSource, _system.FinishesVersion );
		_live.Redraw();
		_liveIn = preview;
		preview.AddClass( "live" );
	}

	// The card the mouse left goes back to its picture (its "live" mark says it has the preview: panels can't be compared)
	void HideLive( Sandbox.UI.Panel preview )
	{
		if ( preview is null || !preview.IsValid() || !preview.HasClass( "live" ) ) return;
		ReleaseLive();
	}

	// The live preview out of its card (kept for the next one)
	void ReleaseLive()
	{
		_liveDresser?.Clear();
		if ( _liveIn is not null && _liveIn.IsValid() ) _liveIn.RemoveClass( "live" );
		_liveIn = null;
		if ( _live is not null && _live.IsValid() && _live.Parent is not null ) _live.Parent = null;
	}

	// The model the cards turn: a weapon's key is its world model; a cosmetic shows its picture instead
	string PreviewModel() => _key.EndsWith( ".vmdl" ) ? _key : "";

	// A look's colours as a strip under the preview: the whole's, its pattern's, then its parts'
	void Strip( Sandbox.UI.Panel strip, PicassoItemLook look, string colour )
	{
		var colours = new List<string>();
		if ( colour != "" ) colours.Add( colour );
		if ( look is not null )
		{
			if ( look.Whole.PatternColour != "" ) colours.Add( look.Whole.PatternColour );
			foreach ( var part in look.Parts )
				if ( part.Colour != "" && colours.Count < 4 && !colours.Contains( part.Colour ) ) colours.Add( part.Colour );
		}
		var moving = look is not null && look.Whole.Motion != "";
		if ( moving ) strip.AddClass( "moving" );
		foreach ( var hex in colours ) strip.AddChild<Sandbox.UI.Panel>( "wp-strip-colour" ).Style.BackgroundColor = ColourOf( hex );
	}

	// The measured card height (UI units, 0 until a card is laid out)
	float _cardHeight;

	void Rename( Sandbox.UI.Panel card, int index, string name )
	{
		var entry = card.AddChild( new Sandbox.UI.TextEntry() );
		entry.AddClass( "picasso-field" );
		entry.AddClass( "wp-rename" );
		entry.Text = name;
		System.Action<Sandbox.UI.PanelEvent> done = e =>
		{
			if ( _renaming != index ) return;
			_renaming = -1;
			_system.RenameSkin( _key, index, entry.Text );
			if ( _view == SkinView ) Rebuild();
			else ShowGrid();
		};
		entry.AddEventListener( "onsubmit", done );
		entry.AddEventListener( "onblur", done );
		entry.Focus();
	}

	/// <summary>Keeps preset <paramref name="name"/> on (a click on its card; again takes it off).</summary>
	public void Pick( string name )
	{
		_picked = _picked == name ? "" : name;
		_previewing = "";
		if ( _picked == "" ) _system.StopTryOn();
		else _system.TryOn( _key, _system.PresetSkinSource( name ) );
		ShowGrid();
	}

	void Unpick()
	{
		_picked = "";
		_system.StopTryOn();
		ShowGrid();
	}

	// The more icon: what the catalog does less often
	void OpenMore()
	{
		var menu = PicassoContextMenu.OpenAt( this, Mouse.Position );
		var skin = _key == "" ? -1 : _system.ActiveSkin( _key );
		System.Action code = () => OpenSkinCode( -1 );
		menu.Add( "code", "Edit skin code", "", _key != "", "Pick a weapon first", code );
		System.Action share = () => Open( ShareView );
		menu.Add( "copy", "Share skin as text", "", skin >= 0, "The original has nothing to share", share );
		System.Action finish = NewFinish;
		menu.Add( "finish", "New finish", "", true, "", finish );
	}

	void PresetMenu( string name )
	{
		var menu = PicassoContextMenu.OpenAt( this, Mouse.Position );
		menu.AddHeading( name );
		System.Action keep = () => Pick( name );
		System.Action use = () => UsePreset( name );
		System.Action fork = () =>
		{
			var preset = _system.Presets.Find( name );
			if ( _picked != "" ) Unpick();
			_system.StopTryOn();
			var index = _system.ForkPreset( _key, name );
			if ( index < 0 || preset is null ) return;
			if ( preset.Kind == PicassoItemPreset.FinishKind ) OpenFinishIndex( index );
			else OpenSkinCode( index );
		};
		menu.Add( "preview", _picked == name ? "Take it off" : "Try on", "Click", true, "", keep );
		menu.Add( "check", "Use preset", "Double-click", true, "", use );
		menu.Add( "code", "Edit code", "", true, "", fork );
	}

	/// <summary>Puts preset <paramref name="name"/> on the item with an Undo (a double-click on its card).</summary>
	public void UsePreset( string name )
	{
		_picked = "";
		_previewing = "";
		_system.StopTryOn();
		var active = _system.ActiveSkin( _key );
		var activeSource = _system.SkinSource( _key, active );
		var count = _system.SkinCount( _key );
		var used = _system.UsePreset( _key, name );
		if ( used < 0 )
		{
			Full();
			ShowGrid();
			return;
		}
		var added = _system.SkinCount( _key ) > count;
		var key = _key;
		System.Action undo = () =>
		{
			if ( added ) _system.DeleteSkin( key, used );
			else if ( active >= 0 ) _system.SetSkinSource( key, active, activeSource );
			_system.UseSkin( key, active );
			Rebuild();
		};
		PicassoToasts.Show( this, name + " is on the " + _system.WeaponName( _key ), "ok", "Undo", undo );
		ShowGrid();
	}

	/// <summary>Makes a new skin, wears it and starts renaming it (the footer's New skin).</summary>
	public void NewSkin()
	{
		var index = _system.CreateSkin( _key, "Skin " + (_system.SkinCount( _key ) + 1) );
		if ( index < 0 )
		{
			Full();
			return;
		}
		_system.UseSkin( _key, index );
		_renaming = index;
		if ( _kind != AllKind && _kind != YoursKind ) SetKind( YoursKind );
		ShowChips();
		_page = (index + 1) / _perPage;
		ShowGrid();
	}

	void NewFinish()
	{
		var index = _system.CreateFinish( "My finish" );
		if ( index < 0 )
		{
			PicassoToasts.Show( this, "You have the most finishes already (" + PicassoItemSkinLibrary.MaxFinishes + "): delete one first", "error", "", null );
			return;
		}
		OpenFinishIndex( index );
	}

	void Full() => PicassoToasts.Show( this, "No room for another skin on this item (" + PicassoItemSkinLibrary.MaxSkinsPerItem + " at most): delete one first", "error", "", null );

	void SkinMenu( int index )
	{
		var menu = PicassoContextMenu.OpenAt( this, Mouse.Position );
		var key = _key;
		menu.AddHeading( _system.SkinName( key, index ) );
		System.Action use = () =>
		{
			_system.UseSkin( key, index );
			Rebuild();
		};
		System.Action edit = () =>
		{
			_system.UseSkin( key, index );
			OpenSkin( "" );
		};
		System.Action rename = () =>
		{
			_renaming = index;
			if ( _view != CatalogView ) Open( CatalogView );
			else ShowGrid();
		};
		System.Action duplicate = () =>
		{
			if ( _system.DuplicateSkin( key, index ) < 0 ) Full();
			Rebuild();
		};
		System.Action code = () => OpenSkinCode( index );
		System.Action share = () =>
		{
			_system.UseSkin( key, index );
			Open( ShareView );
		};
		System.Action copyPaint = () => _copied = Copy( _system.SkinLook( key, index ).Whole );
		System.Action pastePaint = () =>
		{
			var look = _system.SkinLook( key, index );
			look.Whole.CopyLook( _copied );
			_system.SetSkinLook( key, index, look );
			Rebuild();
		};
		System.Action original = () =>
		{
			PicassoWeaponOriginal.Use( _system, key, this );
			Rebuild();
		};
		var choice = key + "|" + index;
		var kind = Cosmetic ? "cosmetic-skin" : "skin";
		System.Action publish = () => Publish( kind, choice );
		var offline = PicassoWorkshopSystem.OfflineWhy();
		System.Action remove = () => DeleteSkin( index );
		menu.Add( "check", "Wear", "Click", _system.ActiveSkin( key ) != index, "It is in use", use );
		menu.Add( "edit", "Edit", "Double-click", true, "", edit );
		menu.Add( "restore", "Switch to original", "", _system.ActiveSkin( key ) >= 0, "The original is in use", original );
		menu.Add( "edit", "Rename", "", true, "", rename );
		menu.Add( "duplicate", "Duplicate", "", true, "", duplicate );
		menu.Add( "copy", "Copy paint", "", true, "", copyPaint );
		menu.Add( "paste", "Paste paint", "", _copied is not null, "Copy a paint first", pastePaint );
		menu.Add( "code", "Edit code", "", true, "", code );
		menu.Add( "copy", "Share as text", "", true, "", share );
		menu.Add( "upload", "Publish to the workshop", "", offline == "", offline, publish );
		menu.AddSeparator();
		menu.Add( "delete", "Delete", "Del", true, "", remove );
	}

	void OriginalMenu()
	{
		var menu = PicassoContextMenu.OpenAt( this, Mouse.Position );
		var key = _key;
		menu.AddHeading( "Original" );
		System.Action original = () =>
		{
			PicassoWeaponOriginal.Use( _system, key, this );
			Rebuild();
		};
		menu.Add( "restore", "Switch to original", "Click", _system.ActiveSkin( key ) >= 0, "The original is in use", original );
	}

	// Deletes a skin at once, with an Undo that puts it back where it was
	void DeleteSkin( int index )
	{
		var key = _key;
		var name = _system.SkinName( key, index );
		var source = _system.SkinSource( key, index );
		var wasActive = _system.ActiveSkin( key ) == index;
		_system.DeleteSkin( key, index );
		System.Action undo = () =>
		{
			_system.RestoreSkin( key, index, name, source, wasActive );
			Rebuild();
		};
		PicassoToasts.Show( this, "Deleted " + name, "info", "Undo", undo );
		Open( CatalogView );
	}

	// The code window on skin index (used first), or (-1) on the skin in use: a new one when the original is
	void OpenSkinCode( int index )
	{
		var code = _scene.GetSystem<PicassoSkinCodeSystem>();
		if ( code is null || _key == "" ) return;
		if ( index >= 0 ) _system.UseSkin( _key, index );
		Open( CatalogView );
		if ( index >= 0 ) code.Open( _key, index );
		else if ( !code.OpenInUse( _key ) ) Full();
	}

	// ---- The skin: the whole weapon or one part

	/// <summary>Opens the skin in use painted on part <paramref name="part"/> ("" for the whole item), as Edit skin or a click on the part does.</summary>
	public void OpenSkin( string part )
	{
		_target = part ?? "";
		_stickerPick = -1;
		Open( SkinView );
	}

	void BuildSkin()
	{
		var skin = _system.ActiveSkin( _key );
		var name = skin >= 0 ? _system.SkinName( _key, skin ) : "New skin";
		_window.Title = "Weapons";
		Head( name, skin >= 0 ? "" : "Your first change makes a new skin", _system.WeaponName( _key ) );
		var body = _root.AddChild<Sandbox.UI.Panel>( "wp-body picasso-scroll" );
		Refusal( body );

		// What the rows paint: the whole weapon or a part (also picked by clicking it on the weapon)
		var names = _system.PartNames( _key );
		_partsShown = names.Count;
		if ( _target != "" && !names.Contains( _target ) && _look.Find( _target ) is null ) _target = "";
		var targetRow = body.AddChild( new PicassoPropertyRow( "Paint", "weapon" ) );
		targetRow.SetTip( names.Count == 0 ? (_system.PartsReady( _key ) ? "This one is painted whole" : "Finding its parts") : "The whole " + (Cosmetic ? "item" : "weapon") + ", or one part: click a part on it to pick it" );
		var targets = targetRow.AddDropdown();
		targets.Add( "", Cosmetic ? "Whole item" : "Whole weapon" );
		foreach ( var part in names ) targets.Add( part, part + Mark( _look.Find( part ) ) );
		targets.Set( _target, false );
		System.Action<string> picked = value =>
		{
			_target = value;
			Rebuild();
		};
		targets.Changed = picked;
		targets.Opened = Opened;

		var paint = _target == "" ? _look.Whole : _look.Part( _target );
		if ( paint is null )
		{
			Hint( body, "This skin paints " + PicassoItemLook.MaxParts + " parts already: reset one to paint this one." );
			Foot( false );
			return;
		}

		// Basic always opens (its folded state is remembered by title across every page)
		var basic = body.AddChild( new PicassoPropertySection( "Basic", true ) );
		basic.SetOpen( true );
		PicassoPropertySection place = null;
		PicassoPropertySection numbers = null;
		if ( _target != "" && paint.Prop != "" )
		{
			place = body.AddChild( new PicassoPropertySection( "Prop place", true ) );
			numbers = body.AddChild( new PicassoPropertySection( "Prop numbers", false ) );
		}
		PicassoPropertySection stickers = null;
		if ( _target == "" && !Cosmetic ) stickers = body.AddChild( new PicassoPropertySection( "Stickers", true ) );
		var advanced = body.AddChild( new PicassoPropertySection( "Advanced", false ) );
		_editor = new PicassoWeaponPaintEditor( paint, _target == "" ? null : _look.Whole, _system, basic, advanced, !Cosmetic );
		System.Action changed = Commit;
		_editor.Changed = changed;
		_editor.Opened = Opened;
		System.Action<PicassoPropertyRow> rowMenu = RowMenu;
		_editor.RowMenu = rowMenu;
		System.Func<bool> allowed = () =>
		{
			if ( _look.PropCount() < PicassoItemLook.MaxProps ) return true;
			PicassoToasts.Show( this, "A skin swaps at most " + PicassoItemLook.MaxProps + " parts for props: take one off first", "error", "", null );
			return false;
		};
		_editor.PropAllowed = allowed;
		System.Action propChanged = Rebuild;
		_editor.PropChanged = propChanged;

		if ( place is not null ) BuildPlace( place, numbers, paint );
		if ( stickers is not null ) BuildStickers( stickers );
		if ( _target == "" ) ShowEffects( body.AddChild( new PicassoPropertySection( "Effects", false ) ) );
		Foot( _target != "" );
	}

	// A part's mark in the Paint list: what it has of its own
	static string Mark( PicassoItemPaint paint )
	{
		if ( paint is null || paint.IsEmpty ) return "";
		if ( paint.Prop != "" ) return " (" + paint.Prop + ")";
		if ( paint.Hidden ) return " (hidden)";
		return " (painted)";
	}

	// The prop's place: the gizmo on the weapon does it; the numbers fold out under it
	void BuildPlace( PicassoPropertySection place, PicassoPropertySection numbers, PicassoItemPaint paint )
	{
		// The gizmo works on the weapon in your hands only; the numbers work on any
		_gizmo.Target = _key == _system.Held ? new PicassoWeaponPropTarget( _system, paint ) : null;
		_placing = true;
		_numberPaint = paint;
		var tools = place.Content.AddChild<Sandbox.UI.Panel>( "wp-place-tools" );
		var held = _key == _system.Held;
		System.Action move = () => _gizmo.Start( PicassoTransformGizmo.Move );
		System.Action turn = () => _gizmo.Start( PicassoTransformGizmo.Rotate );
		System.Action size = () => _gizmo.Start( PicassoTransformGizmo.Scale );
		System.Action reset = () =>
		{
			// Through the gizmo (one undo step) when it places it, else straight into the paint
			if ( _gizmo.Target is not null ) _gizmo.Reset( "" );
			else
			{
				paint.PropX = 0f;
				paint.PropY = 0f;
				paint.PropZ = 0f;
				paint.PropPitch = 0f;
				paint.PropYaw = 0f;
				paint.PropRoll = 0f;
				paint.PropScale = 0f;
				Commit();
			}
			ShowNumbers();
		};
		var reason = "Hold the " + _system.WeaponName( _key ) + " to place its prop";
		tools.AddChild( new PicassoIconButton( "dresser-move", "Move the prop", "G", move ) ).SetEnabled( held, reason );
		tools.AddChild( new PicassoIconButton( "dresser-rotate", "Turn the prop", "R", turn ) ).SetEnabled( held, reason );
		tools.AddChild( new PicassoIconButton( "dresser-scale", "Size the prop", "S", size ) ).SetEnabled( held, reason );
		tools.AddChild<Sandbox.UI.Panel>( "wp-spacer" );
		tools.AddChild( new PicassoIconButton( "reset", "Put it back in the part's place", "Alt+G", reset ) );
		Hint( place.Content, held ? "Drag the gizmo on the weapon, or press G, R or S. Ctrl snaps, Shift is finer." : reason + "." );

		_numbers = numbers;
		Number( "Forward", -PicassoItemSkinSource.MaxPropOffset, PicassoItemSkinSource.MaxPropOffset, 0f, "Inches along the weapon from the part's middle", 0 );
		Number( "Left", -PicassoItemSkinSource.MaxPropOffset, PicassoItemSkinSource.MaxPropOffset, 0f, "Inches to the weapon's left", 1 );
		Number( "Up", -PicassoItemSkinSource.MaxPropOffset, PicassoItemSkinSource.MaxPropOffset, 0f, "Inches up", 2 );
		Number( "Pitch", -180f, 180f, 0f, "Degrees, nose up or down", 3 );
		Number( "Yaw", -180f, 180f, 0f, "Degrees, turned left or right", 4 );
		Number( "Roll", -180f, 180f, 0f, "Degrees, rolled round its length", 5 );
		Number( "Size", PicassoItemSkinSource.MinPropScale, 4f, 1f, "Times the size that fills the part", 6 );
		ShowNumbers();
	}

	void Number( string title, float min, float max, float start, string tip, int field )
	{
		var row = _numbers.Add( new PicassoPropertyRow( title, "number" ) );
		row.SetTip( tip );
		var slider = row.AddSlider();
		slider.Min = min;
		slider.Max = max;
		slider.Default = start;
		slider.Decimals = field == 6 ? 2 : 1;
		System.Action<float> changed = value =>
		{
			var paint = _numberPaint;
			if ( paint is null ) return;
			if ( field == 0 ) paint.PropX = value;
			else if ( field == 1 ) paint.PropY = value;
			else if ( field == 2 ) paint.PropZ = value;
			else if ( field == 3 ) paint.PropPitch = value;
			else if ( field == 4 ) paint.PropYaw = value;
			else if ( field == 5 ) paint.PropRoll = value;
			else paint.PropScale = MathF.Abs( value - 1f ) < 0.005f ? 0f : value;
			Commit();
		};
		slider.Changed = changed;
		_numberSliders.Add( slider );
	}

	// The numbers as the prop is placed now (while the gizmo drags, every frame)
	void ShowNumbers()
	{
		var paint = _numberPaint;
		if ( paint is null || _numberSliders.Count < 7 ) return;
		_numberSliders[0].Set( paint.PropX, false );
		_numberSliders[1].Set( paint.PropY, false );
		_numberSliders[2].Set( paint.PropZ, false );
		_numberSliders[3].Set( paint.PropPitch, false );
		_numberSliders[4].Set( paint.PropYaw, false );
		_numberSliders[5].Set( paint.PropRoll, false );
		_numberSliders[6].Set( paint.PropScale > 0f ? paint.PropScale : 1f, false );
	}

	// The skin's stickers: add one by name, the list (a click picks one for the gizmo), and the picked one's tools,
	// tint, size and turn
	void BuildStickers( PicassoPropertySection section )
	{
		var held = _key == _system.Held;
		var reason = "Hold the " + _system.WeaponName( _key ) + " to put stickers on it";
		var stickers = _look.Stickers;
		if ( _stickerPick >= stickers.Count ) _stickerPick = -1;

		var add = section.Add( new PicassoPropertyRow( "Add", "sticker" ) );
		add.SetTip( held ? "It goes on the side of the weapon facing you: then slide it with the gizmo" : reason );
		var names = add.AddDropdown();
		names.Add( "", stickers.Count >= PicassoItemLook.MaxStickers ? "Full: take one off" : "Pick a sticker" );
		var stickerSystem = _scene.GetSystem<PicassoStickerSystem>();
		if ( stickerSystem is not null )
		{
			foreach ( var name in stickerSystem.DesignNames() ) names.Add( name, name );
		}
		names.Set( "", false );
		System.Action<string> picked = AddSticker;
		names.Changed = picked;
		names.Opened = Opened;

		if ( stickers.Count == 0 )
		{
			Hint( section.Content, held ? "No stickers yet: pick one above, then drag it over the weapon." : reason + "." );
			return;
		}
		for ( var i = 0; i < stickers.Count; i++ )
		{
			var index = i;
			var row = section.Content.AddChild<Sandbox.UI.Panel>( "wp-sticker" );
			if ( i == _stickerPick ) row.AddClass( "picked" );
			var label = PicassoText.Clip( row.AddChild( new Sandbox.UI.Label( stickers[i].Packed ? "Carried design" : stickers[i].Sticker ) ) );
			label.AddClass( "wp-sticker-name" );
			System.Action pick = () => PickSticker( index == _stickerPick ? -1 : index );
			label.AddEventListener( "onclick", pick );
			// The picked one's underline sits under its name only
			row.AddChild<Sandbox.UI.Panel>( "wp-spacer" );
			System.Action remove = () => RemoveSticker( index );
			row.AddChild( new PicassoIconButton( "delete", "Take the sticker off", "Del", remove ) ).AddClass( "wp-edge" );
		}
		if ( _stickerPick < 0 )
		{
			Hint( section.Content, held ? "Pick a sticker in the list or on the weapon to move it." : reason + "." );
			return;
		}

		var sticker = stickers[_stickerPick];
		_gizmo.Target = held ? new PicassoWeaponStickerTarget( _system, _scene, _look, _stickerPick ) : null;
		_placing = true;
		var tools = section.Content.AddChild<Sandbox.UI.Panel>( "wp-place-tools" );
		System.Action move = () => _gizmo.Start( PicassoTransformGizmo.Move );
		System.Action turn = () => _gizmo.Start( PicassoTransformGizmo.Rotate );
		System.Action size = () => _gizmo.Start( PicassoTransformGizmo.Scale );
		System.Action reset = () =>
		{
			if ( _gizmo.Target is not null ) _gizmo.Reset( "r" );
			else
			{
				sticker.Turn = 0f;
				Commit();
			}
			ShowStickerNumbers();
		};
		tools.AddChild( new PicassoIconButton( "dresser-move", "Slide the sticker", "G", move ) ).SetEnabled( held, reason );
		tools.AddChild( new PicassoIconButton( "dresser-rotate", "Turn the sticker", "R", turn ) ).SetEnabled( held, reason );
		tools.AddChild( new PicassoIconButton( "dresser-scale", "Size the sticker", "S", size ) ).SetEnabled( held, reason );
		tools.AddChild<Sandbox.UI.Panel>( "wp-spacer" );
		tools.AddChild( new PicassoIconButton( "reset", "Turn it back straight", "Alt+R", reset ) );
		Hint( section.Content, held ? "Drag the gizmo's arrows to slide it over the weapon, the X ring to turn it. Ctrl snaps, Shift is finer." : reason + "." );

		var tintRow = section.Add( new PicassoPropertyRow( "Tint", "colour" ) );
		tintRow.SetTip( "Its colour, in place of the design's own; empty keeps the design's" );
		var tint = new PicassoWeaponColour( true );
		tintRow.AddControl( tint );
		tint.Set( sticker.Tint );
		System.Action<string> tinted = hex =>
		{
			sticker.Tint = PicassoStickerMaterials.IsColour( hex ) ? hex : "";
			Commit();
		};
		tint.Changed = tinted;
		System.Func<bool> tintChanged = () => tint.Value != "";
		tintRow.ChangedWhen = tintChanged;
		System.Action tintReset = () =>
		{
			tint.Set( "" );
			tinted( "" );
		};
		tintRow.ResetWith = tintReset;

		var sizeRow = section.Add( new PicassoPropertyRow( "Size", "number" ) );
		sizeRow.SetTip( "Its width in inches" );
		_stickerSize = sizeRow.AddSlider();
		_stickerSize.Min = PicassoStickerPlacement.MinSize;
		_stickerSize.Max = 8f;
		_stickerSize.Default = 3f;
		_stickerSize.Decimals = 1;
		System.Action<float> sized = value =>
		{
			sticker.Size = Math.Clamp( value, PicassoStickerPlacement.MinSize, PicassoStickerPlacement.MaxSize );
			Commit();
		};
		_stickerSize.Changed = sized;

		var turnRow = section.Add( new PicassoPropertyRow( "Turn", "number" ) );
		turnRow.SetTip( "Degrees round the way it faces" );
		_stickerTurn = turnRow.AddSlider();
		_stickerTurn.Min = -180f;
		_stickerTurn.Max = 180f;
		_stickerTurn.Default = 0f;
		_stickerTurn.Decimals = 0;
		System.Action<float> turned = value =>
		{
			sticker.Turn = value;
			Commit();
		};
		_stickerTurn.Changed = turned;
		ShowStickerNumbers();
	}

	// The picked sticker's size and turn as it is placed now (while the gizmo drags, every frame)
	void ShowStickerNumbers()
	{
		if ( _stickerSize is null || _stickerTurn is null || _stickerPick < 0 || _stickerPick >= _look.Stickers.Count ) return;
		var sticker = _look.Stickers[_stickerPick];
		_stickerSize.Set( sticker.Size, false );
		_stickerTurn.Set( sticker.Turn, false );
	}

	// A sticker by name on the side of the held weapon facing you, picked for the gizmo
	void AddSticker( string name )
	{
		if ( string.IsNullOrEmpty( name ) ) return;
		if ( _look.Stickers.Count >= PicassoItemLook.MaxStickers )
		{
			PicassoToasts.Show( this, "A skin carries at most " + PicassoItemLook.MaxStickers + " stickers: take one off first", "error", "", null );
			Rebuild();
			return;
		}
		var placed = PicassoWeaponStickerTarget.FacingCamera( _system, _scene, name );
		var clean = placed is null ? null : placed.Sanitized();
		if ( clean is null )
		{
			PicassoToasts.Show( this, "Hold the " + _system.WeaponName( _key ) + " to put stickers on it", "error", "", null );
			Rebuild();
			return;
		}
		_look.Stickers.Add( clean );
		Commit();
		_stickerPick = _look.Stickers.Count - 1;
		Rebuild();
	}

	void RemoveSticker( int index )
	{
		if ( index < 0 || index >= _look.Stickers.Count ) return;
		var removed = _look.Stickers[index];
		_look.Stickers.RemoveAt( index );
		Commit();
		_stickerPick = -1;
		Rebuild();
		var title = removed.Packed ? "The sticker" : removed.Sticker;
		System.Action undo = () =>
		{
			if ( _look.Stickers.Count >= PicassoItemLook.MaxStickers ) return;
			_look.Stickers.Insert( Math.Min( index, _look.Stickers.Count ), removed );
			Commit();
			_stickerPick = Math.Min( index, _look.Stickers.Count - 1 );
			Rebuild();
		};
		PicassoToasts.Show( this, title + " is off the skin", "info", "Undo", undo );
	}

	void Foot( bool part )
	{
		var foot = _window.Footer;
		foot.AddChild<Sandbox.UI.Panel>( "wp-spacer" );
		System.Action code = () => OpenSkinCode( -1 );
		foot.AddChild( new PicassoButton( "Edit code", "secondary", code ) );
		if ( part )
		{
			var name = _target;
			System.Action reset = () => ResetPart( name );
			foot.AddChild( new PicassoButton( "Reset part", "secondary", reset ) ).SetEnabled( _look.Find( name ) is not null, "It follows the whole already" );
		}
		System.Action done = () => Open( CatalogView );
		foot.AddChild( new PicassoButton( "Done", "primary", done ) );
	}

	// The header one level down: the back arrow, the title (and what it belongs to, dimmer), the more icon for the skin in use
	void Head( string title, string tip, string meta )
	{
		var head = _window.Strip;
		System.Action back = () => Open( CatalogView );
		head.AddChild( new PicassoIconButton( "arrow-left", "Back", "Esc", back ) ).AddClass( "wp-back" );
		var label = PicassoText.Clip( head.AddChild( new Sandbox.UI.Label( title ) ) );
		label.AddClass( "wp-title" );
		if ( tip != "" )
		{
			label.Tooltip = tip;
			label.TooltipClass = "picasso-tooltip";
		}
		if ( meta != "" ) PicassoText.Clip( head.AddChild( new Sandbox.UI.Label( meta ) ) ).AddClass( "wp-head-meta" );
		head.AddChild<Sandbox.UI.Panel>( "wp-spacer" );
		var skin = _system.ActiveSkin( _key );
		if ( _view == SkinView && skin >= 0 )
		{
			System.Action more = () => SkinMenu( skin );
			head.AddChild( new PicassoIconButton( "more", "More for " + title, "Right-click", more ) );
		}
	}

	void ResetPart( string part )
	{
		var paint = _look.Find( part );
		if ( paint is null ) return;
		var before = Copy( paint );
		paint.Reset();
		Commit();
		Rebuild();
		System.Action undo = () =>
		{
			var again = _look.Part( part );
			if ( again is null ) return;
			again.CopyLook( before );
			Commit();
			Rebuild();
		};
		PicassoToasts.Show( this, part + " follows the whole again", "info", "Undo", undo );
	}

	void FillPartMenu( PicassoContextMenu menu, string part )
	{
		menu.AddHeading( part );
		System.Action open = () => OpenSkin( part );
		System.Action copy = () =>
		{
			var own = _look.Find( part );
			_copied = own is null ? new PicassoItemPaint() : Copy( own );
		};
		System.Action paste = () =>
		{
			var paint = _look.Part( part );
			if ( paint is null ) return;
			paint.CopyLook( _copied );
			Commit();
			Rebuild();
		};
		System.Action reset = () => ResetPart( part );
		menu.Add( "colour", "Paint this part", "Click", true, "", open );
		menu.Add( "copy", "Copy paint", "", true, "", copy );
		menu.Add( "paste", "Paste paint", "", _copied is not null, "Copy a paint first", paste );
		menu.Add( "reset", "Reset part", "", _look.Find( part ) is not null, "It follows the whole already", reset );
	}

	void ShowEffects( PicassoPropertySection section )
	{
		var skin = _system.ActiveSkin( _key );
		var library = _system.LibraryEffects();
		if ( library.Count == 0 )
		{
			Hint( section.Content, "Your effects library is empty: make one in Effects, then attach it here." );
			return;
		}
		var attached = skin >= 0 ? _system.SkinEffects( _key, skin ) : new List<string>();
		foreach ( var name in library )
		{
			var effect = name;
			var row = section.Add( new PicassoPropertyRow( effect, "effect" ) );
			row.SetTip( "Runs on the weapon while the skin is in use: at most " + PicassoItemLook.MaxEffects + " a skin" );
			var toggle = row.AddToggle();
			toggle.Set( attached.Contains( effect ), false );
			System.Action<bool> changed = on => ToggleEffect( effect, on, toggle );
			toggle.Changed = changed;
		}
	}

	void ToggleEffect( string effect, bool on, PicassoToggle toggle )
	{
		var skin = EnsureSkin();
		if ( skin < 0 ) return;
		if ( !on )
		{
			_system.DetachEffect( _key, skin, effect );
			return;
		}
		if ( _system.AttachEffect( _key, skin, effect ) ) return;
		toggle.Set( false, false );
		PicassoToasts.Show( this, "A skin runs at most " + PicassoItemLook.MaxEffects + " effects: turn one off first", "error", "", null );
	}

	// ---- A finish, the share text

	void OpenFinishIndex( int index )
	{
		_finishPick = index;
		Open( FinishView );
	}

	void FinishMenu( int index )
	{
		var menu = PicassoContextMenu.OpenAt( this, Mouse.Position );
		menu.AddHeading( _system.FinishName( index ) );
		System.Action open = () => OpenFinishIndex( index );
		System.Action duplicate = () =>
		{
			var copy = _system.DuplicateFinish( index );
			if ( copy >= 0 ) OpenFinishIndex( copy );
		};
		var choice = index.ToString();
		System.Action publish = () => Publish( "finish", choice );
		var offline = PicassoWorkshopSystem.OfflineWhy();
		System.Action remove = () => DeleteFinish( index );
		menu.Add( "edit", "Edit", "Click", true, "", open );
		menu.Add( "duplicate", "Duplicate", "", true, "", duplicate );
		menu.Add( "upload", "Publish to the workshop", "", offline == "", offline, publish );
		menu.AddSeparator();
		menu.Add( "delete", "Delete", "Del", true, "", remove );
	}

	void DeleteFinish( int index )
	{
		var finish = _system.Finish( index );
		if ( finish is null ) return;
		_system.DeleteFinish( index );
		System.Action undo = () =>
		{
			_system.RestoreFinish( index, finish );
			Rebuild();
		};
		PicassoToasts.Show( this, "Deleted " + finish.Name, "info", "Undo", undo );
		Open( CatalogView );
	}

	void BuildFinish()
	{
		var finish = _system.Finish( _finishPick );
		if ( finish is null )
		{
			_view = CatalogView;
			BuildCatalog();
			return;
		}
		_window.Title = "Weapons";
		Head( finish.Name, "", "Your finish" );
		var body = _root.AddChild<Sandbox.UI.Panel>( "wp-body picasso-scroll" );
		var editor = body.AddChild( new PicassoWeaponFinishEditor( _system, _finishPick ) );
		System.Action<PicassoPropertyRow> rowMenu = RowMenu;
		editor.RowMenu = rowMenu;

		var share = body.AddChild( new PicassoPropertySection( "Share", false ) );
		Hint( share.Content, "Press Ctrl+A, then Ctrl+C to copy: the finish as text to give anyone." );
		var export = share.Content.AddChild( new Sandbox.UI.TextEntry() );
		export.AddClass( "picasso-field" );
		export.AddClass( "share-text" );
		export.Multiline = true;
		export.Text = _system.ExportFinish( _finishPick );
		var importRow = share.Content.AddChild<Sandbox.UI.Panel>( "share-import" );
		var import = importRow.AddChild( new Sandbox.UI.TextEntry() );
		import.AddClass( "picasso-field" );
		import.Placeholder = "Paste a finish to add it";
		var answer = Hint( share.Content, "" );
		System.Action take = () =>
		{
			var before = _system.FinishCount;
			var taken = _system.ImportFinish( import.Text ?? "" );
			answer.Text = taken < 0 ? "That isn't a finish, or you have the most already." : _system.FinishCount > before ? "Added \u201c" + _system.FinishName( taken ) + "\u201d." : "You have it already: \u201c" + _system.FinishName( taken ) + "\u201d.";
		};
		importRow.AddChild( new PicassoButton( "Import finish", "secondary", take ) );

		var index = _finishPick;
		var foot = _window.Footer;
		System.Action remove = () => DeleteFinish( index );
		foot.AddChild( new PicassoButton( "Delete", "destructive", remove ) );
		foot.AddChild<Sandbox.UI.Panel>( "wp-spacer" );
		var choice = index.ToString();
		System.Action publish = () => Publish( "finish", choice );
		var publishButton = foot.AddChild( new PicassoButton( "Publish finish", "secondary", publish ) );
		var offline = PicassoWorkshopSystem.OfflineWhy();
		if ( offline != "" ) publishButton.SetEnabled( false, offline );
		System.Action done = () => Open( CatalogView );
		foot.AddChild( new PicassoButton( "Done", "primary", done ) );
	}

	void BuildShare()
	{
		var skin = _system.ActiveSkin( _key );
		Head( skin >= 0 ? _system.SkinName( _key, skin ) : "Share", "", "Share as text" );
		var body = _root.AddChild<Sandbox.UI.Panel>( "wp-body picasso-scroll" );
		if ( skin < 0 )
		{
			Empty( body, "code", "The original has nothing to share", "Wear or make a skin first: it can be shared here." );
			return;
		}
		var view = body.AddChild( new PicassoWeaponCodeView( _system, _key, skin ) );
		System.Action changed = () => _look = _system.SkinLook( _key, _system.ActiveSkin( _key ) );
		view.Changed = changed;
		var foot = _window.Footer;
		foot.AddChild<Sandbox.UI.Panel>( "wp-spacer" );
		System.Action edit = () => OpenSkinCode( skin );
		foot.AddChild( new PicassoButton( "Edit code", "primary", edit ) );
	}

	// ---- Editing

	// A row's Copy, Paste, Reset (a value travels as text between rows of one kind)
	string _rowCopied = "";
	string _rowCopiedKind = "";

	void RowMenu( PicassoPropertyRow row )
	{
		var menu = PicassoContextMenu.OpenAt( this, Mouse.Position );
		menu.AddHeading( row.Title );
		System.Action copy = () =>
		{
			_rowCopied = row.Value;
			_rowCopiedKind = row.Kind;
		};
		System.Action paste = () => row.Paste( _rowCopied );
		System.Action reset = () => row.Reset();
		var canCopy = row.Slider is not null || row.Dropdown is not null || row.Toggle is not null;
		menu.Add( "copy", "Copy", "", canCopy, "Pick the value instead", copy );
		menu.Add( "paste", "Paste", "", canCopy && _rowCopiedKind == row.Kind && _rowCopied != "", "Copy a value of this kind first", paste );
		menu.Add( "reset", "Reset", "Double-click", row.IsChanged, "It is at its default", reset );
	}

	// The look edited, written as the skin's code; a first change on the original starts a new skin
	void Commit()
	{
		var skin = EnsureSkin();
		if ( skin < 0 ) return;
		_system.SetSkinLook( _key, skin, _look );
		_changesShown = _system.Changes;
		_skinShown = skin;
		_sourceShown = _system.SkinSource( _key, skin );
	}

	// The skin in use, made (and used) when the original is in use; -1 when it has no room
	int EnsureSkin()
	{
		var skin = _system.ActiveSkin( _key );
		if ( skin >= 0 ) return skin;
		skin = _system.CreateSkin( _key, "Skin " + (_system.SkinCount( _key ) + 1) );
		if ( skin < 0 )
		{
			Full();
			return -1;
		}
		_system.UseSkin( _key, skin );
		return skin;
	}

	static PicassoItemPaint Copy( PicassoItemPaint paint )
	{
		var copy = new PicassoItemPaint();
		copy.CopyLook( paint );
		return copy;
	}

	// One dropdown open at a time: the other one is the one the mouse isn't over (panels can't be compared)
	void Opened( PicassoDropdown dropdown )
	{
		if ( _openDropdown is not null && _openDropdown.IsValid() && !_openDropdown.HasHovered ) _openDropdown.Close();
		_openDropdown = dropdown;
	}

	// The workshop's publish wizard on that skin or finish (the menu switches to the workshop)
	void Publish( string kind, string choice )
	{
		var menu = _scene.GetAllComponents<PicassoMenu>().FirstOrDefault();
		if ( menu is null ) return;
		menu.OpenPublish( kind, choice );
	}

	// ---- The weapon in 3D

	void Pressed( string button )
	{
		if ( _view == SkinView && _gizmo.Pressed( button ) ) return;
		var camera = _scene.Camera;
		if ( camera is null || button != "left" ) return;
		var ray = camera.ScreenPixelToRay( Mouse.Position );
		// On the whole weapon's view, a click on one of the skin's stickers picks it
		if ( _view == SkinView && _target == "" && !Cosmetic && _key == _system.Held )
		{
			var sticker = PicassoWeaponStickerTarget.StickerAt( _system, _look, ray );
			if ( sticker >= 0 )
			{
				PickSticker( sticker );
				return;
			}
		}
		if ( !_system.HitsHeld( ray ) ) return;
		_key = _system.Held;
		_followHeld = true;
		OpenSkin( _system.HeldPartAt( ray ) );
	}

	void Released( string button )
	{
		if ( _view == SkinView ) _gizmo.Released( button );
	}

	// The 3D right-click menu over the held weapon: the part's own actions
	void WorldMenu( PicassoContextMenu menu )
	{
		var camera = _scene.Camera;
		if ( camera is null || _system.Held == "" ) return;
		var part = _system.HeldPartAt( camera.ScreenPixelToRay( Mouse.Position ) );
		if ( part == "" ) return;
		if ( _key != _system.Held )
		{
			_key = _system.Held;
			Rebuild();
		}
		FillPartMenu( menu, part );
	}

	void Key( PicassoKey key )
	{
		if ( _view == SkinView && _gizmo.Key( key ) )
		{
			key.Used = true;
			ShowNumbers();
			ShowStickerNumbers();
			return;
		}
		if ( _view == SkinView && _target == "" && _stickerPick >= 0 && !key.Ctrl && key.Button == "delete" && !HasFocusedField() )
		{
			key.Used = true;
			RemoveSticker( _stickerPick );
			return;
		}
		if ( _view == CatalogView && _pager is not null && !key.Ctrl && !HasFocusedField() && _pager.Key( key.Button ) ) key.Used = true;
	}

	bool HasFocusedField() => _renaming >= 0 || (_search is not null && _search.HasFocus);

	// Whether the skin shown was changed outside this view (another skin worn, its code saved elsewhere, a script)
	bool SkinChangedElsewhere()
	{
		var skin = _system.ActiveSkin( _key );
		return skin != _skinShown || _system.SkinSource( _key, skin ) != _sourceShown;
	}

	// The skin and code the view was built from (or last wrote); whether the gizmo was given a part this build
	int _skinShown = -2;
	string _sourceShown = "";
	bool _placing;

	public override void Tick()
	{
		base.Tick();

		// The window follows the weapon in your hands until you pick another
		var held = _system.Held;
		if ( _followHeld && held != "" && held != _key && !_gizmo.Busy )
		{
			_key = held;
			_target = "";
			if ( _view != FinishView ) _view = CatalogView;
			Rebuild();
		}
		else if ( _view == CatalogView && _system.Changes != _changesShown && !HasFocusedField() )
		{
			// Skins changed elsewhere (the 3D menu, the workshop, the code): show them again
			_changesShown = _system.Changes;
			ShowGrid();
		}
		else if ( _view == SkinView && _partsShown == 0 && _system.PartsReady( _key ) && _system.PartCount( _key ) > 0 ) Rebuild();
		else if ( _view == SkinView && SkinChangedElsewhere() && !_gizmo.Busy && (_openDropdown is null || !_openDropdown.IsOpen) && !HasFocusedField() )
		{
			// The skin changed elsewhere (the code window, the 3D menu, another skin worn): edit what it is now, so a
			// change here never writes back an old copy over it
			Rebuild();
		}

		if ( _search is not null && (_search.Text ?? "") != _query )
		{
			_query = _search.Text ?? "";
			_page = 0;
			ShowGrid();
		}
		if ( _view == CatalogView ) FitPage();
		// One stage of the still being made, the ready ones into their cards, and the hovered card's look kept on
		_stills.Step();
		if ( _stillPictures.Count > 0 ) ShowStills();
		if ( _liveIn is not null && _liveIn.IsValid() && _live is not null && _live.IsValid() ) _liveDresser.Show( _live.Renderer, _liveLook, _liveSource, _system.FinishesVersion );
		_editor?.Settle();
		// Off the skin view it has no part and only hides its lines
		_gizmo.Tick();
		if ( _gizmo.Busy )
		{
			ShowNumbers();
			ShowStickerNumbers();
		}
		Hover();
		// Only the weapon draws while the window is on the one in your hands (a cosmetic or another item, or the window
		// on its way out: your character)
		var on = held != "" && held == _key && !HasClass( "page-leaving" );
		_alone.Show( on ? _system.LocalPlayer : null, _system.HeldObject, _system.HeldRenderer );
	}

	// The part under the mouse outlined on the weapon (the part being painted while the mouse is over the window)
	void Hover()
	{
		if ( _key != _system.Held ) return;
		if ( RealTime.Now - _hoveredAt < HoverSeconds ) return;
		_hoveredAt = RealTime.Now;
		var hovered = "";
		var camera = _scene.Camera;
		if ( !HasHovered && camera is not null && !_gizmo.Hovering && !_gizmo.Busy ) hovered = _system.HeldPartAt( camera.ScreenPixelToRay( Mouse.Position ) );
		var shown = hovered != "" ? hovered : _view == SkinView ? _target : "";
		if ( shown == _hovered ) return;
		_hovered = shown;
		_system.OutlineHeld( shown );
	}

	// ---- Small pieces

	void Refusal( Sandbox.UI.Panel parent )
	{
		var refusal = _key == "" ? "" : _system.Refusal( _key );
		if ( refusal != "" ) Hint( parent, "Others here don't see it: " + refusal ).AddClass( "warning" );
	}

	static Sandbox.UI.Label Hint( Sandbox.UI.Panel parent, string text )
	{
		var hint = parent.AddChild( new Sandbox.UI.Label( text ) );
		hint.AddClass( "picasso-hint" );
		return hint;
	}

	static void Empty( Sandbox.UI.Panel parent, string icon, string title, string text )
	{
		var empty = parent.AddChild<Sandbox.UI.Panel>( "picasso-empty" );
		PicassoIcons.Add( empty, icon ).AddClass( "empty-icon" );
		empty.AddChild( new Sandbox.UI.Label( title ) ).AddClass( "empty-title" );
		empty.AddChild( new Sandbox.UI.Label( text ) ).AddClass( "empty-text" );
	}

	string MainColour( PicassoItemLook look )
	{
		if ( look is null ) return "";
		if ( look.Whole.Colour != "" ) return look.Whole.Colour;
		var finish = _system.FindFinish( look.Whole.Finish );
		if ( finish is not null ) return finish.Colour;
		return look.Whole.Motion != "" ? "#21918c" : "";
	}

	static Color ColourOf( string hex )
	{
		var colour = PicassoColours.Parse( hex );
		return colour.HasValue ? colour.Value : Color.Gray;
	}
}
