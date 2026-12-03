/// <summary>
/// The Models window (the menu's "Models" section): a floating <see cref="PicassoWindow"/> (kept in
/// <c>picasso/models-window.json</c>) to switch your body to any human, animal or bird from the sbox.game workshop or a
/// game on this machine, the game's own way.
/// - Head: what you wear and who chose it (ours, "Chosen in another selector", the server's force), Original, and
///   "Styles (n)": a popover with your saved styles (saved outfits) for the model you wear (each one wears it), Save
///   style, Copy style and Paste style.
/// - Left: the source rail (workshop, recent, favourites, then each game by its logo, its name as the tooltip).
/// - Right: search, the kind chips (All, Humans, Animals, Birds) and a grid of <see cref="PicassoModelsCard"/>s that
///   loads 24 more as you scroll near its end (<see cref="PicassoModelsCatalog"/>; a game's models are listed by its
///   own browser, <see cref="PicassoModelsMountLister"/>). At most six cards turn live, the ones hovered or picked last;
///   the others show a picture (<see cref="PicassoModelsPictures"/>: stills made for the cards in view, a few at a time).
/// - Footer: the count, Favourite and Use (bottom right). Keys: arrows move, Enter wears, F favourite, / searches.
/// - Picker mode (<see cref="Picker"/>, for the server admin): its title in the head, Use reads "Pick", no refusals;
///   picking hands a copy of the model on and closes, Escape closes without.
/// While the server sets your model the window says so and Use is off; models it refuses are greyed with the reason.
/// The host (who sets the server's rules) gets a ban icon on each model card: it bans that model on this server, or
/// allows it again, through the server's model rules (<see cref="PicassoServerRulesEdits.BanModel"/>), Undo in its toast.
/// </summary>
public sealed class PicassoModelsPage : Sandbox.UI.Panel
{
	const string StyleSheetPath = "/Code/Features/Models/PicassoModelsPage.scss";
	const string ControlsStyleSheet = "/Code/Core/Controls/PicassoControls.scss";
	const string WindowPath = "picasso/models-window.json";
	const string All = "all";
	// Pixels from the grid's end where the next chunk loads
	const float LoadNearEnd = 320f;
	// Cards turning at once
	const int MostLive = 6;
	// How often the cards' states are looked at again (seconds), and how long typing settles before a search
	const float StateSeconds = 0.25f;
	const float SearchSeconds = 0.35f;
	// How often the cards in view are asked for their pictures, and how long after a scroll the window counts as in use
	const float PictureSeconds = 0.15f;
	const float BusySeconds = 0.25f;
	const int MostStyles = 8;

	Scene _scene;
	PicassoModelsSystem _system;
	PicassoOutfitSystem _outfits;
	PicassoModelsCatalog _catalog;
	PicassoWindow _window;
	PicassoModelsMountLister _lister;
	Sandbox.UI.Panel _rail;
	PicassoTextField _search;
	PicassoSegmented _kinds;
	PicassoIconButton _order;
	Sandbox.UI.Panel _grid;
	Sandbox.UI.Label _empty;
	Sandbox.UI.Label _count;
	Sandbox.UI.Label _wornName;
	Sandbox.UI.Label _wornState;
	Sandbox.UI.Label _picked;
	Sandbox.UI.Panel _styles;
	PicassoPopover _stylesPopover;
	PicassoButton _stylesButton;
	Sandbox.UI.Panel _mine;
	PicassoButton _use;
	PicassoIconButton _back;
	PicassoButton _original;
	string _stylesShown = "";
	PicassoIconButton _favourite;
	PicassoTurntableShelf _shelf = new PicassoTurntableShelf();
	PicassoModelsPictures _pictures = new PicassoModelsPictures();
	float _picturesAt;
	float _busyAt = -1f;
	// The grid's columns fill its width evenly (cards at least 148px, 12px apart)
	PicassoGridFit _gridFit = new PicassoGridFit( 148f, 12f );
	List<PicassoModelsCard> _cards = new List<PicassoModelsCard>();
	List<PicassoModelsCard> _live = new List<PicassoModelsCard>();
	List<Sandbox.UI.Panel> _railItems = new List<Sandbox.UI.Panel>();

	PicassoModelsSource _source;
	int _versionShown = -1;
	int _railShown = -1;
	string _kind = All;
	string _searchShown = "";
	float _typedAt = -1f;
	float _statesAt;
	int _cursor = -1;
	int _changesShown = -1;
	string _errorShown = "";
	System.Action<PicassoModelEntry> _picker;

	/// <summary>Keys over the window (the menu offers them).</summary>
	public PicassoWorldInput World { get; set; } = new PicassoWorldInput();

	/// <summary>Told when the window wants to close itself (a pick made in picker mode, or Escape there).</summary>
	public System.Action Done { get; set; }

	/// <summary>Whether it is picking for the admin.</summary>
	public bool Picking => _picker is not null;

	/// <summary>The cards built (probes).</summary>
	public int CardCount => _cards.Count;

	/// <summary>The source shown.</summary>
	public PicassoModelsSource Source => _source;

	/// <summary>Cards hidden as not a body (the quick or the full check) in the source shown (probes).</summary>
	public int DroppedByCheck { get; private set; }

	/// <summary>The stills made for its cards (probes).</summary>
	public PicassoModelsPictures Pictures => _pictures;

	/// <summary>The cards built (probes).</summary>
	public List<PicassoModelsCard> Cards => _cards;

	/// <summary>The footer's count as shown (probes).</summary>
	public string CountText => _count.Text;

	/// <summary>Opens source <paramref name="id"/> ("mount:hl2", "workshop", …) with <paramref name="search"/> typed (probes, the palette).</summary>
	public void Show( string id, string search )
	{
		Open( _catalog.Find( id ) );
		_search.Text = search ?? "";
	}

	/// <summary>Scrolls the grid to its end, as a player would (the next chunk loads).</summary>
	public void ScrollToEnd()
	{
		_grid.ScrollOffset = new Vector2( 0f, MathF.Max( 0f, _grid.ScrollSize.y ) );
	}

	/// <summary>Picks the <paramref name="index"/>th visible card and uses it, as a double-click would (probes).</summary>
	public string UseAt( int index )
	{
		var seen = 0;
		foreach ( var card in _cards )
		{
			if ( card.HasClass( "hidden" ) ) continue;
			if ( seen++ != index ) continue;
			Pick( card );
			UsePicked();
			return card.Entry.Title + " | " + card.Entry.Key;
		}
		return "none";
	}

	/// <summary>How far (pixels) the camera moves your character to stand beside the window (see <see cref="PicassoWindow.CharacterShift"/>).</summary>
	public float CharacterShift( float from, float width ) => _window.CharacterShift( from, width );

	/// <summary>How wide (pixels) the free side your character stands in is (see <see cref="PicassoWindow.FreeRoom"/>); 0 until the window has a place.</summary>
	public float CharacterRoom( float from ) => _window.FreeRoom( from );

	/// <summary>Whether the window is being moved or sized right now.</summary>
	public bool WindowMoving => _window.Dragging;

	public PicassoModelsPage( Scene scene )
	{
		_scene = scene;
		_system = scene.GetSystem<PicassoModelsSystem>();
		_outfits = scene.GetSystem<PicassoOutfitSystem>();
		_catalog = _system.Catalog;
		StyleSheet.Load( ControlsStyleSheet );
		StyleSheet.Load( StyleSheetPath );
		AddClass( "picasso-models-host" );
		System.Action<PicassoKey> key = OnKey;
		World.Key = key;

		_lister = AddChild( new PicassoModelsMountLister() );
		_window = AddChild( new PicassoWindow( "Models", WindowPath, 760f, 520f, 1120f, 800f, true ) );
		System.Action fold = () => PicassoMenuSection.Fold( this );
		_window.AddClose( fold );
		var root = _window.Body;
		root.AddClass( "flush" );
		root.AddClass( "picasso-models" );

		// Head: what you wear, Original, and your styles in a popover
		var head = root.AddChild<Sandbox.UI.Panel>( "models-head" );
		var worn = head.AddChild<Sandbox.UI.Panel>( "models-worn" );
		var wornLabel = worn.AddChild( new Sandbox.UI.Label( "Wearing" ) );
		wornLabel.AddClass( "models-label" );
		_wornName = worn.AddChild( new Sandbox.UI.Label( "" ) );
		_wornName.AddClass( "models-worn-name" );
		_wornState = worn.AddChild( new Sandbox.UI.Label( "" ) );
		_wornState.AddClass( "models-state" );
		_mine = head.AddChild<Sandbox.UI.Panel>( "models-tools" );
		System.Action original = Original;
		_original = _mine.AddChild( new PicassoButton( "Original", "secondary", original ) );
		System.Action openStyles = OpenStyles;
		_stylesButton = _mine.AddChild( new PicassoButton( "Styles", "ghost", openStyles ) );
		_stylesButton.Tooltip = "Saved outfits for this model: wear, save, copy and paste";

		var main = root.AddChild<Sandbox.UI.Panel>( "models-main" );
		_rail = main.AddChild<Sandbox.UI.Panel>( "models-rail picasso-scroll" );
		var browse = main.AddChild<Sandbox.UI.Panel>( "models-browse" );
		var bar = browse.AddChild<Sandbox.UI.Panel>( "models-bar" );
		System.Action back = () => Open( _catalog.Mounts );
		_back = bar.AddChild( new PicassoIconButton( "arrow-left", "Back to games", "Esc", back ) );
		var field = bar.AddChild<Sandbox.UI.Panel>( "picasso-search-field" );
		PicassoIcons.Add( field, "search" );
		_search = field.AddChild( new PicassoTextField() );
		_search.AddClass( "picasso-search" );
		_search.Placeholder = "Search models";
		_kinds = bar.AddChild( new PicassoSegmented() );
		_kinds.AddClass( "models-kinds" );
		_kinds.Add( All, "All", "", "Every model" );
		_kinds.Add( "Human", "Humans", "model-human", "People and anything upright" );
		_kinds.Add( "Animal", "Animals", "model-animal", "Four legs, or two with a tail" );
		_kinds.Add( "Bird", "Birds", "model-bird", "Wings and legs" );
		_kind = PicassoUiMemory.Get( "models/kind", All );
		_kinds.Set( _kind, false );
		System.Action<string> kindPicked = k =>
		{
			_kind = k;
			PicassoUiMemory.Set( "models/kind", k );
			ShowStates( true );
		};
		_kinds.Changed = kindPicked;

		System.Action openOrder = OpenOrder;
		_order = bar.AddChild( new PicassoIconButton( "sort", "Order", "", openOrder ) );
		_order.AddClass( "models-order" );

		_grid = browse.AddChild<Sandbox.UI.Panel>( "models-grid picasso-scroll" );
		_empty = browse.AddChild( new Sandbox.UI.Label( "" ) );
		_empty.AddClass( "models-empty" );

		var footer = _window.Footer;
		footer.AddClass( "models-footer" );
		_count = footer.AddChild( new Sandbox.UI.Label( "" ) );
		_count.AddClass( "models-count" );
		_picked = footer.AddChild( new Sandbox.UI.Label( "" ) );
		_picked.AddClass( "models-picked" );
		footer.AddChild<Sandbox.UI.Panel>( "models-spacer" );
		System.Action favourite = ToggleFavourite;
		_favourite = footer.AddChild( new PicassoIconButton( "star-outline", "Favourite", "F", favourite ) );
		System.Action use = UsePicked;
		_use = footer.AddChild( new PicassoButton( "Use", "primary", use ) );

		_catalog.FindGames();
		_catalog.Refresh( _system.Picks );
		Open( _catalog.Find( PicassoUiMemory.Get( "models/source", PicassoModelsSource.WorkshopId ) ) );
	}

	// ------------------------------------------------------------------ picker mode

	/// <summary>Picker mode for the server admin: <paramref name="title"/> in the head, Use reads "Pick", no refusals.</summary>
	public void Picker( string title, System.Action<PicassoModelEntry> picked )
	{
		_picker = picked;
		_window.Title = title ?? "Pick a model";
		_use.Text = "Pick";
		SetClass( "picking", picked is not null );
		_changesShown = -1;
		_bansShown = -2;
		ShowStates( true );
	}

	/// <summary>Escape: closes picker mode (nothing picked), else clears the search; false when there is nothing to close.</summary>
	public bool Back()
	{
		if ( Picking )
		{
			_picker = null;
			Finish();
			return true;
		}
		// Inside a game: back to the game cards
		if ( _source is not null && _source.IsMount )
		{
			Open( _catalog.Mounts );
			return true;
		}
		if ( _search.Text != "" )
		{
			_search.Text = "";
			return true;
		}
		return false;
	}

	void Finish()
	{
		var done = Done;
		if ( done is not null ) done();
	}

	// ------------------------------------------------------------------ the sources

	void Open( PicassoModelsSource source )
	{
		if ( source is null ) source = _catalog.Workshop;
		if ( _source is not null ) _source.Scroll = _grid.ScrollOffset.y;
		_source = source;
		PicassoUiMemory.Set( "models/source", source.Id );
		_searchShown = source.Search;
		_search.Text = source.Search;
		if ( source.Id == PicassoModelsSource.RecentId || source.Id == PicassoModelsSource.FavouritesId ) _catalog.Refresh( _system.Picks );
		if ( source.IsMount && !_lister.Busy( source ) && source.Total < 0 ) ListGame( source );
		Rebuild();
		_grid.ScrollOffset = new Vector2( 0f, source.Scroll );
		ShowRail();
		_order.SetClass( "hidden", source != _catalog.Workshop );
		_back.SetClass( "hidden", !source.IsMount );
	}

	void Search( string text )
	{
		if ( _source is null ) return;
		_catalog.Search( _source, text );
		if ( _source.IsMount ) ListGame( _source );
		Rebuild();
	}

	// A game's bodies, with the installed games that own part of its files (their paths are theirs)
	void ListGame( PicassoModelsSource source )
	{
		var owners = new List<PicassoModelsSource>();
		foreach ( var ident in PicassoModelsMountOwners.Before( source.Game ) )
			foreach ( var game in _catalog.Games )
				if ( game.Game == ident ) owners.Add( game );
		_lister.Owners = owners;
		_lister.List( source );
	}

	void ShowRail()
	{
		var sources = _catalog.Sources;
		if ( sources.Count != _railShown )
		{
			_railShown = sources.Count;
			_rail.DeleteChildren( true );
			_railItems.Clear();
			foreach ( var source in sources )
			{
				var item = _rail.AddChild<Sandbox.UI.Panel>( "models-source" );
				var picture = item.AddChild<Sandbox.UI.Panel>( source.IsMount ? "models-logo" : "models-source-icon" );
				picture.Style.SetBackgroundImage( source.Picture != "" ? source.Picture : PicassoIcons.Path( "model-mount" ) );
				item.TooltipClass = "picasso-tooltip";
				item.Tooltip = source.IsMount && !source.Mounted ? source.Title + ": opens and mounts it" : source.Title;
				var open = source;
				System.Action pick = () => Open( open );
				item.AddEventListener( "onclick", pick );
				_railItems.Add( item );
			}
		}
		for ( int i = 0; i < _railItems.Count && i < sources.Count; i++ ) _railItems[i].SetClass( "active", sources[i] == _source );
	}

	// ------------------------------------------------------------------ the grid

	void Rebuild()
	{
		_shelf.Hold();
		_live.Clear();
		_grid.DeleteChildren( true );
		_cards.Clear();
		_cursor = -1;
		_versionShown = -1;
		_bansCards = -1;
		Build();
		_shelf.Sweep();
		ShowLive();
	}

	// Cards for the entries not built yet (a new chunk appends; a source emptied for a new search starts over)
	void Build()
	{
		if ( _source is null || _source.Version == _versionShown ) return;
		_versionShown = _source.Version;
		var entries = _source.Entries;
		if ( entries.Count < _cards.Count )
		{
			Rebuild();
			return;
		}
		System.Action<PicassoModelsCard> picked = Pick;
		System.Action<PicassoModelsCard> ban = ToggleBan;
		System.Action<PicassoModelsCard> used = card =>
		{
			Pick( card );
			UsePicked();
		};
		// Cards coming in fade up: a game's next read waits until they have
		if ( entries.Count > _cards.Count ) _lister.Hold();
		for ( int i = _cards.Count; i < entries.Count; i++ )
		{
			var card = _grid.AddChild( new PicassoModelsCard( entries[i], picked, used ) );
			card.BanPressed = ban;
			_cards.Add( card );
		}
		ShowStates( true );
	}

	// Each card's kind, favourite, worn and refusal, and whether it shows. A workshop card shows only once it has passed:
	// its quick check (tags, words, sbox.game's metadata, asked in list order six at a time), and where the metadata
	// doesn't say, the full check (downloaded and read). Unknown is hidden; failing either hides it. Mount models are read
	// lazily
	void ShowStates( bool now )
	{
		var time = RealTime.Now;
		if ( !now && time - _statesAt < StateSeconds ) return;
		_statesAt = time;
		var picks = _system.Picks;
		var worn = _system.Worn;
		var shown = 0;
		var dropped = 0;
		var asking = 0;
		var unknown = 0;
		var byFull = 0;
		var byTag = 0;
		var byText = 0;
		var byMetadata = 0;
		foreach ( var card in _cards )
		{
			var entry = card.Entry;
			var kind = entry.Kind ?? "";
			var waiting = false;
			if ( entry.Source == PicassoModelChoice.Workshop )
			{
				var quick = _catalog.QuickCheck( entry );
				var rule = PicassoModelsCatalog.RuleOf( quick );
				var verdict = _system.Known( entry.Key );
				if ( quick is null )
				{
					waiting = true;
					asking++;
				}
				else if ( rule != "" && rule != "unknown" )
				{
					kind = "NotBody";
					if ( rule == "tag" ) byTag++;
					else if ( rule == "text" ) byText++;
					else byMetadata++;
				}
				else if ( verdict is not null )
				{
					kind = verdict.Kind;
					if ( kind == "NotBody" ) byFull++;
				}
				else
				{
					// Passed the quick check: read once in view. Its metadata doesn't say: read now, hidden until then
					waiting = rule == "unknown";
					if ( waiting ) unknown++;
					if ( quick == PicassoModelsCatalog.NeedsFullCheck || (!waiting && InView( card )) ) _system.Check( entry );
				}
			}
			else if ( kind == "" )
			{
				var verdict = _system.Known( entry.Key );
				if ( verdict is not null ) kind = verdict.Kind;
				else if ( entry.Source == PicassoModelChoice.Mount && InView( card ) ) _system.Check( entry );
			}
			var refusal = Picking ? "" : _system.RefusalOf( entry );
			card.Show( kind, picks.IsFavourite( entry.Key ), worn is not null && worn.Key == entry.Key, refusal );
			if ( !waiting && kind == "NotBody" ) dropped++;
			var visible = !waiting && kind != "NotBody" && (_kind == All || kind == "" || kind == _kind);
			card.SetClass( "hidden", !visible );
			if ( visible ) shown++;
		}
		DroppedByCheck = dropped;
		_asking = asking;
		Counts = "shown " + shown + ", asking " + asking + ", unknown hidden " + unknown + ", not your words " + _catalog.DroppedBySearch
			+ ", dropped by tag " + (_catalog.DroppedByTags + byTag) + ", by words " + (_catalog.DroppedByText + byText) + ", by metadata " + byMetadata
			+ ", by full check " + byFull;
		ShowCount( shown );
		// Use's download countdown moves on
		ShowPicked();
	}

	// Workshop cards whose quick check is still being asked (hidden): the next page waits while many are
	int _asking;

	/// <summary>What the checks did to the source shown (probes): shown, still asked, unknown, and dropped by each rule.</summary>
	public string Counts { get; private set; } = "";

	/// <summary>The scan of the game being listed or listed last (probes, the report).</summary>
	public PicassoModelsMountScan Scan => _lister.Scan;

	// Whether a card shows in the grid's scrolled view
	bool InView( PicassoModelsCard card )
	{
		if ( card.HasClass( "hidden" ) ) return false;
		var view = _grid.Box.Rect;
		var rect = card.Box.Rect;
		return rect.Bottom > view.Top && rect.Top < view.Bottom;
	}

	// What the grid shows, in words: how many of the kind picked are shown ("so far" while more are coming), and for a
	// game's list without a search, of how many found. Never packages the checks hid
	void ShowCount( int shown )
	{
		var source = _source;
		var loading = source.Loading || _lister.Busy( source ) || _asking > 0;
		var more = loading || (source.Id == PicassoModelsSource.WorkshopId && !source.Ended);
		var found = source.IsMount && source.Search == "" && _kind == All && !loading ? source.Paths.Count : 0;
		_count.Text = found > shown ? shown + " of " + found + " " + Noun( found ) : shown + " " + Noun( shown ) + (more ? " so far" : "");
		var empty = shown == 0 && !loading;
		_empty.SetClass( "hidden", !empty );
		if ( empty ) _empty.Text = source.Error != "" ? source.Error
			: source.Id == PicassoModelsSource.FavouritesId ? "No favourites yet: pick a model and press F"
			: source.Id == PicassoModelsSource.RecentId ? "Models you wear show here"
			: source.Search != "" ? "Nothing matches that search" : "No models here";
	}

	// The count's word for what the grid shows
	string Noun( int count )
	{
		var one = count == 1;
		if ( _source.Id == PicassoModelsSource.MountsId ) return one ? "game" : "games";
		if ( _kind == "Human" ) return one ? "human" : "humans";
		if ( _kind == "Animal" ) return one ? "animal" : "animals";
		if ( _kind == "Bird" ) return one ? "bird" : "birds";
		return one ? "character" : "characters";
	}

	// The next chunk once the grid's end is near (or the grid isn't full)
	void LoadMore()
	{
		var source = _source;
		var height = _grid.Box.Rect.Height / MathF.Max( _grid.ScaleToScreen, 0.01f );
		var near = _grid.ScrollSize.y <= height + 1f || _grid.ScrollOffset.y + height >= _grid.ScrollSize.y - LoadNearEnd;
		if ( !near ) return;
		if ( source.IsMount )
		{
			if ( source.Listed < source.Paths.Count ) _catalog.More( source, _system.Picks );
			return;
		}
		if ( _asking > PicassoModelsCatalog.Chunk ) return;
		if ( source.Entries.Count == 0 || !source.Ended ) _catalog.More( source, _system.Picks );
	}

	void Pick( PicassoModelsCard card )
	{
		_cursor = _cards.IndexOf( card );
		foreach ( var c in _cards ) c.SetClass( "picked", c == card );
		Live( card );
		ShowPicked();
	}

	PicassoModelsCard Picked => _cursor >= 0 && _cursor < _cards.Count ? _cards[_cursor] : null;

	// Turntables: the cards hovered or picked last turn, once their model is loaded here (one loaded this session and
	// let go since is loaded again first: the card turns once it is back)
	void Live( PicassoModelsCard card )
	{
		if ( card is null ) return;
		var entry = card.Entry;
		var key = entry.Key;
		var verdict = _system.Known( key );
		var model = entry.Source == PicassoModelChoice.Mount ? entry.Model : verdict is not null ? verdict.Model : "";
		if ( model == "" ) return;
		if ( !_system.IsKept( key ) )
		{
			_system.Warm( entry, key );
			return;
		}
		if ( card.Turntable is null )
		{
			var turntable = _shelf.Take( key, model );
			if ( turntable is null ) return;
			card.Hold( turntable );
		}
		_live.Remove( card );
		_live.Add( card );
		while ( _live.Count > MostLive )
		{
			var oldest = _live[0];
			_live.RemoveAt( 0 );
			if ( oldest.IsValid() ) oldest.Hold( null );
		}
		_shelf.Sweep();
		ShowLive();
	}

	// The turning cards' models, kept ready by the system while they turn
	void ShowLive()
	{
		var keys = new List<string>();
		foreach ( var live in _live )
			if ( live.IsValid() && live.Turntable is not null ) keys.Add( live.Entry.Key );
		_system.Showing( keys );
	}

	// ------------------------------------------------------------------ actions

	void UsePicked()
	{
		var card = Picked;
		if ( card is null ) return;
		// A game card opens the game's models
		var game = _catalog.GameOf( card.Entry );
		if ( game is not null )
		{
			Open( game );
			return;
		}
		if ( Picking )
		{
			var picked = _picker;
			_picker = null;
			picked( card.Entry.Copy() );
			Finish();
			return;
		}
		if ( card.Refusal != "" || _system.Forced || _system.DownloadRefusal( card.Entry ) != "" ) return;
		_system.Use( card.Entry );
		_catalog.Refresh( _system.Picks );
	}

	void Original()
	{
		_system.Original();
	}

	void ToggleFavourite()
	{
		var card = Picked;
		if ( card is null ) return;
		var on = _system.ToggleFavourite( card.Entry );
		_catalog.Refresh( _system.Picks );
		PicassoToasts.Show( this, on ? "Added to favourites" : "Taken out of favourites", "ok", "", null );
		ShowStates( true );
		ShowPicked();
	}

	// ------------------------------------------------------------------ the host's bans

	// The rules version and card count the ban icons show (-2: ask again)
	int _bansShown = -2;
	int _bansCards = -1;

	// The ban icons follow the server's rules: shown to the host only (as the admin decides who sets rules), marked on
	// models banned here. Compared each frame, made again only when the rules or the cards change
	void ShowBans()
	{
		var rules = _scene.GetSystem<PicassoServerRulesSystem>();
		var can = rules is not null && rules.IsHost && !Picking;
		var shown = can ? rules.Version : -1;
		if ( shown == _bansShown && _cards.Count == _bansCards ) return;
		_bansShown = shown;
		_bansCards = _cards.Count;
		foreach ( var card in _cards )
		{
			var kind = BanKind( card.Entry );
			var banned = can && kind != "" && rules.Rules.Models.BanOf( kind, BanKey( card.Entry ) ) is not null;
			card.ShowBan( can && kind != "", banned );
		}
	}

	// Bans the card's model on this server, or allows it again; a ban's toast undoes it
	void ToggleBan( PicassoModelsCard card )
	{
		var rules = _scene.GetSystem<PicassoServerRulesSystem>();
		if ( rules is null || !rules.IsHost || card is null ) return;
		var entry = card.Entry;
		var kind = BanKind( entry );
		if ( kind == "" ) return;
		var key = BanKey( entry );
		var title = (entry.Title ?? "") != "" ? entry.Title : PicassoModelEntry.TitleOf( entry.Model );
		_bansShown = -2;
		if ( card.Banned )
		{
			rules.Edits.UnbanModel( kind, key, title );
			PicassoToasts.Show( this, title + " is allowed on this server again", "ok", "", null );
			return;
		}
		var why = rules.Edits.BanModel( kind, key, title, "" );
		if ( why != "" )
		{
			PicassoToasts.Show( this, why, "error", "", null );
			return;
		}
		System.Action undo = () => rules.Edits.UnbanModel( kind, key, title );
		PicassoToasts.Show( this, title + " is banned on this server: players wearing it go back to their own character", "ok", "Undo", undo );
	}

	// The server rule a model card can be banned by: an sbox.game package by its ident, a game's or the game's own model
	// by its path; "" for game cards and anything a rule can't name
	static string BanKind( PicassoModelEntry entry )
	{
		if ( entry is null ) return "";
		if ( entry.Source == PicassoModelChoice.Workshop ) return PicassoAdminModelRule.IsPackage( (entry.Ident ?? "").ToLowerInvariant() ) ? PicassoAdminModelRule.Workshop : "";
		var path = entry.Source == PicassoModelChoice.Mount || entry.Source == PicassoModelChoice.Local;
		return path && PicassoAdminModelRule.IsModelPath( (entry.Model ?? "").ToLowerInvariant() ) ? PicassoAdminModelRule.Model : "";
	}

	static string BanKey( PicassoModelEntry entry ) => entry.Source == PicassoModelChoice.Workshop ? entry.Ident ?? "" : entry.Model ?? "";

	void CopyStyle()
	{
		if ( _outfits is null || _outfits.Character == "" ) return;
		_system.CopiedStyle = _outfits.Capture( "From " + PicassoModelEntry.TitleOf( _outfits.Character ) );
		PicassoToasts.Show( this, "Style copied: paste it on another model", "ok", "", null );
	}

	void PasteStyle()
	{
		var style = _system.CopiedStyle;
		if ( _outfits is null || style is null ) return;
		_outfits.KeepCopy( style );
		_outfits.Wear( style );
		PicassoToasts.Show( this, "Style pasted and kept among this model's styles", "ok", "", null );
	}

	// ------------------------------------------------------------------ each frame

	public override void Tick()
	{
		base.Tick();
		// On its way out (the menu's exit fade): a game's scan stops now, not once the page is deleted
		if ( HasClass( "page-leaving" ) )
		{
			_lister.Stop();
			return;
		}
		if ( _source is null ) return;
		var text = _search.Text ?? "";
		if ( text != _searchShown )
		{
			_searchShown = text;
			_typedAt = RealTime.Now;
			_lister.Hold();
		}
		// Scrolling, and a body changing, are the menu in use: a game's next read waits
		var scroll = _grid.ScrollOffset.y;
		if ( scroll != _scrollShown || _system.Pending is not null )
		{
			_scrollShown = scroll;
			_lister.Hold();
			_busyAt = RealTime.Now;
		}
		if ( _typedAt >= 0f && RealTime.Now - _typedAt > SearchSeconds )
		{
			_typedAt = -1f;
			Search( text );
		}
		ShowRail();
		Build();
		_gridFit.Fit( _grid, "models-card" );
		LoadMore();
		ShowStates( false );
		ShowBans();
		foreach ( var card in _cards )
			if ( card.HasHovered && card.Turntable is null ) Live( card );
		ShowPictures();
		_pictures.Step( _busyAt >= 0f && RealTime.Now - _busyAt < BusySeconds );
		ShowWorn();
		ShowStyles();
	}

	// The pictures of the cards in view that wait for one: a still of a mounted or local model (read from disk or made),
	// an old workshop recent's thumbnail; the placeholder once its model won't load. Asked again each look, so only the
	// cards in view are made
	void ShowPictures()
	{
		var time = RealTime.Now;
		if ( time - _picturesAt < PictureSeconds ) return;
		_picturesAt = time;
		_pictures.Forget();
		var view = _grid.Box.Rect;
		foreach ( var card in _cards )
		{
			if ( card.Picture != "waiting" || card.HasClass( "hidden" ) ) continue;
			var rect = card.Box.Rect;
			if ( rect.Width <= 0f || rect.Bottom < view.Top || rect.Top > view.Bottom ) continue;
			var entry = card.Entry;
			if ( entry.Source == PicassoModelChoice.Workshop )
			{
				var thumb = _pictures.Thumb( entry.Ident ?? "" );
				if ( thumb == "" ) card.ShowNone();
				else if ( thumb != "?" ) card.ShowThumb( thumb );
				continue;
			}
			var path = entry.Model ?? "";
			var still = _pictures.Still( path, PicassoModelChoice.GameOf( path ) );
			if ( still is not null ) card.ShowStill( still );
			else if ( _pictures.Failed( path ) ) card.ShowNone();
		}
	}

	// The head: what you wear and who chose it; the tools on or off
	void ShowWorn()
	{
		var error = _system.LastError;
		if ( error != _errorShown )
		{
			_errorShown = error;
			if ( error != "" ) PicassoToasts.Show( this, error, "error", "", null );
		}
		var pending = _system.Pending;
		var changes = _system.Changes * 4 + (pending is not null ? 1 : 0) + (_system.Forced ? 2 : 0);
		if ( changes == _changesShown ) return;
		_changesShown = changes;
		var worn = _system.Worn;
		_wornName.Text = worn.IsOriginal ? "Your citizen" : worn.Title != "" ? worn.Title : PicassoModelEntry.TitleOf( worn.Model );
		var state = _system.Forced ? _system.ForceWords
			: pending is not null ? "Getting it ready"
			: _system.External ? "Chosen in another selector"
			: "";
		_wornState.Text = state;
		_wornState.SetClass( "hidden", state == "" );
		_wornState.SetClass( "warn", _system.Forced );
		_original.SetEnabled( !_system.Forced && !worn.IsOriginal, _system.Forced ? _system.ForceWords : "You wear your citizen" );
		ShowPicked();
	}

	void ShowPicked()
	{
		var card = Picked;
		_picked.Text = card is null ? "" : card.Entry.Title;
		_favourite.SetIcon( card is not null && _system.Picks.IsFavourite( card.Entry.Key ) ? "star-filled" : "star-outline" );
		_favourite.SetEnabled( card is not null, "Pick a model first" );
		if ( Picking )
		{
			_use.SetEnabled( card is not null, "Pick a model first" );
			return;
		}
		var reason = _system.Forced ? _system.ForceWords
			: card is null ? "Pick a model first"
			: card.Refusal != "" ? card.Refusal
			: card.Kind == "NotBody" ? "Not a body"
			: _system.DownloadRefusal( card.Entry );
		_use.SetEnabled( reason == "", reason );
		// The download limit shows on the button itself: its countdown, or that one is downloading
		var seconds = _system.DownloadSeconds( card is null ? null : card.Entry );
		var waiting = card is not null && reason == PicassoDownloadGate.BusyWords;
		var label = seconds > 0 ? "Use in " + seconds + " s" : waiting ? "Downloading" : "Use";
		if ( _use.Text != label ) _use.Text = label;
	}

	// The head's Styles button counts the styles; the popover (when open) lists them
	void ShowStyles()
	{
		if ( _outfits is null || Picking ) return;
		var character = _outfits.Character;
		var outfits = _outfits.Outfits;
		var label = outfits.Count > 0 ? $"Styles ({outfits.Count})" : "Styles";
		if ( _stylesButton.Text != label ) _stylesButton.Text = label;

		var open = _stylesPopover is not null && _stylesPopover.IsOpen && _styles is not null && _styles.IsValid();
		if ( !open ) return;
		var shown = character + "|" + outfits.Count + "|" + (_system.CopiedStyle is not null);
		if ( shown == _stylesShown ) return;
		_stylesShown = shown;
		_styles.DeleteChildren( true );
		_styles.AddChild( new Sandbox.UI.Label( "Styles" ) ).AddClass( "popover-title" );
		var chips = _styles.AddChild<Sandbox.UI.Panel>( "models-style-list" );
		for ( int i = 0; i < outfits.Count && i < MostStyles; i++ )
		{
			var outfit = outfits[i];
			System.Action wear = () => _outfits.Wear( outfit );
			var chip = chips.AddChild( new PicassoButton( outfit.Name, "ghost", wear ) );
			chip.AddClass( "models-style" );
			chip.Tooltip = "Saved outfit for this model";
		}
		if ( outfits.Count == 0 ) chips.AddChild( new Sandbox.UI.Label( "No styles yet: Save style keeps what this model wears now." ) ).AddClass( "models-styles-empty" );

		var tools = _styles.AddChild<Sandbox.UI.Panel>( "models-style-tools" );
		System.Action copy = CopyStyle;
		tools.AddChild( new PicassoButton( "Copy", "ghost", copy ) ).Tooltip = "Copy this look to paste on another model";
		System.Action paste = PasteStyle;
		var pasteButton = tools.AddChild( new PicassoButton( "Paste", "ghost", paste ) );
		pasteButton.SetEnabled( _system.CopiedStyle is not null, "Copy a style first" );
		tools.AddChild<Sandbox.UI.Panel>( "models-spacer" );
		System.Action keep = () =>
		{
			var kept = _outfits.Keep( "Style " + (_outfits.Outfits.Count + 1) );
			PicassoToasts.Show( this, kept is null ? "No room for another style on this model" : "Style saved for this model", kept is null ? "error" : "ok", "", null );
		};
		var save = tools.AddChild( new PicassoButton( "Save style", "primary", keep ) );
		save.SetEnabled( _outfits.CanKeep, character == "" ? "No body yet" : "This model has all the styles it can keep" );
	}

	void OpenStyles()
	{
		if ( _outfits is null ) return;
		if ( _stylesPopover is not null && _stylesPopover.IsOpen )
		{
			_stylesPopover.Close();
			return;
		}
		_stylesPopover = PicassoPopover.Below( _stylesButton );
		_stylesPopover.StyleSheet.Load( StyleSheetPath );
		_stylesPopover.AddClass( "models-styles-popover" );
		_styles = _stylesPopover.AddChild<Sandbox.UI.Panel>( "models-styles" );
		_stylesShown = "";
		ShowStyles();
	}

	// The Workshop's order: Popular, Newest, Most used
	void OpenOrder()
	{
		var menu = PicassoContextMenu.OpenAt( this, Mouse.Position );
		menu.AddHeading( "Order" );
		OrderItem( menu, "popular", "Popular" );
		OrderItem( menu, "newest", "Newest" );
		OrderItem( menu, "used", "Most used" );
	}

	void OrderItem( PicassoContextMenu menu, string order, string label )
	{
		System.Action pick = () =>
		{
			_catalog.SetOrder( order );
			Rebuild();
		};
		menu.Add( _catalog.Order == order ? "check" : "", label, "", true, "", pick );
	}

	// ------------------------------------------------------------------ keys

	void OnKey( PicassoKey key )
	{
		var button = key.Button;
		_lister.Hold();
		if ( (button == "f" && key.Ctrl) || button == "/" )
		{
			_search.Focus();
			key.Used = true;
			return;
		}
		if ( key.Ctrl || key.Alt ) return;
		if ( button == "enter" )
		{
			UsePicked();
			key.Used = true;
			return;
		}
		if ( button == "f" )
		{
			ToggleFavourite();
			key.Used = true;
			return;
		}
		var step = button == "left" ? -1 : button == "right" ? 1 : button == "up" ? -Columns() : button == "down" ? Columns() : 0;
		if ( step == 0 || _cards.Count == 0 ) return;
		key.Used = true;
		var at = _cursor < 0 ? 0 : _cursor + step;
		// Hidden cards (another kind) are stepped over
		while ( at >= 0 && at < _cards.Count && _cards[at].HasClass( "hidden" ) ) at += step > 0 ? 1 : -1;
		if ( at < 0 || at >= _cards.Count ) return;
		Pick( _cards[at] );
		Reveal( _cards[at] );
	}

	int Columns()
	{
		var top = -1f;
		var columns = 0;
		foreach ( var card in _cards )
		{
			if ( card.HasClass( "hidden" ) ) continue;
			if ( top < 0f ) top = card.Box.Rect.Top;
			if ( MathF.Abs( card.Box.Rect.Top - top ) > 2f ) break;
			columns++;
		}
		return Math.Max( columns, 1 );
	}

	void Reveal( PicassoModelsCard card )
	{
		var scale = MathF.Max( _grid.ScaleToScreen, 0.01f );
		var height = _grid.Box.Rect.Height / scale;
		var top = (card.Box.Rect.Top - _grid.Box.Rect.Top) / scale + _grid.ScrollOffset.y;
		var bottom = top + card.Box.Rect.Height / scale;
		if ( top < _grid.ScrollOffset.y ) _grid.ScrollOffset = new Vector2( 0f, top );
		else if ( bottom > _grid.ScrollOffset.y + height ) _grid.ScrollOffset = new Vector2( 0f, bottom - height );
	}

	// The grid's scroll last frame (a change holds a game's reads)
	float _scrollShown;

	protected override void OnMouseDown( Sandbox.UI.MousePanelEvent e )
	{
		base.OnMouseDown( e );
		_lister.Hold();
	}

	public override void OnDeleted()
	{
		base.OnDeleted();
		if ( _source is not null && _grid is not null ) _source.Scroll = _grid.ScrollOffset.y;
		_lister.Stop();
		_shelf.Clear();
		_pictures.Destroy();
		_system.Showing( null );
	}
}
