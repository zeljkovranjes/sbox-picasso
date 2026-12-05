/// <summary>
/// Scenes' add palette: what to place, found by typing. A popover over the place bar's Prop or Character button (what
/// you pick then follows the mouse until you click where it goes), or at the mouse (Shift+A over the 3D view, or Add in
/// the 3D view's menu: what you pick lands on that spot at once).
/// - Top: Props | Characters (remembered), then a search (focused when it opens, remembered) and, for props, where they
///   come from in one dropdown: Game (the game's own under models/sbox_props and models/citizen_props), sbox.game (model
///   packages, asked once typing rests) or a mounted game (its models through the Models section's mount lister,
///   mounted the game's way first).
/// - Middle: the list (a picture and the name per row, 40 a page) beside one preview: the row under the mouse or the
///   keys, its model turning in 3D (a single <see cref="PicassoTurntable"/>, made once the row rests) or its sbox.game
///   picture. Up and Down move, Enter places, Escape closes.
/// - Characters: a model from the Models window (standing, or as a ragdoll), one looking like you, then the game's NPCs
///   with their own behaviour.
/// - Bottom: how many, and the pager (the page is remembered per source while nothing is searched).
/// Pictures come from the page's <see cref="PicassoScenesStills"/>; the mount lister lives on the page itself, never
/// inside this popover (its browser only builds the rows it thinks are on screen).
/// </summary>
public sealed class PicassoScenesPalette : Sandbox.UI.Panel
{
	const string StyleSheetPath = "/Code/Features/Scenes/PicassoScenes.scss";
	const string Memory = "scenes/add-";
	const int PerPage = 40;
	const float TypingRestSeconds = 0.35f;
	const float PreviewRestSeconds = 0.2f;
	const float ListedSeconds = 0.5f;
	string[] StockFolders = new string[] { "models/sbox_props", "models/citizen_props" };

	PicassoScenesPage _scenes;
	PicassoPopover _popover;
	bool _hasAt;
	Vector3 _at;

	PicassoSegmented _kinds;
	PicassoTextField _search;
	PicassoDropdown _sources;
	Sandbox.UI.Panel _list;
	Sandbox.UI.Panel _preview;
	Sandbox.UI.Panel _previewPicture;
	Sandbox.UI.Label _previewName;
	PicassoTurntable _turntable;
	Sandbox.UI.Label _count;
	Sandbox.UI.Panel _foot;
	PicassoPager _pager;
	PicassoModelsMountLister _lister;
	PicassoModelsSource _game;
	Dictionary<string, string> _gameTitles = new Dictionary<string, string>();

	string _kind = "props";
	string _source = "game";
	string _query = "";
	float _typedAt;
	int _page;
	int _on = -1;
	int _listedShown = -1;
	float _listedAt;
	string _previewWanted = "";
	float _previewAt;
	List<string> _stock;

	// The rows shown: each one's panel, what it places (or does), its model for the preview, its sbox.game picture
	List<Sandbox.UI.Panel> _rows = new List<Sandbox.UI.Panel>();
	List<PicassoSceneItem> _items = new List<PicassoSceneItem>();
	List<System.Action> _actions = new List<System.Action>();
	List<string> _models = new List<string>();
	List<string> _thumbs = new List<string>();
	List<string> _icons = new List<string>();
	List<string> _titles = new List<string>();

	// sbox.game
	List<Package> _packages = new List<Package>();
	int _packagesTotal = -1;
	bool _packagesLoading;
	string _packagesFor = "?";
	bool _packagesFailed;

	/// <summary>Opens the palette over <paramref name="anchor"/> (a place bar button) on <paramref name="kind"/> ("prop" or "character").</summary>
	public static PicassoScenesPalette Over( PicassoScenesPage page, Sandbox.UI.Panel anchor, string kind )
	{
		var popover = PicassoPopover.Below( anchor );
		var palette = popover.AddChild( new PicassoScenesPalette( page, popover, kind ) );
		palette._search.Focus();
		return palette;
	}

	/// <summary>Opens the palette at the mouse; what is picked lands at <paramref name="at"/> when <paramref name="hasAt"/>. <paramref name="kind"/> "" opens the kind used last.</summary>
	public static PicassoScenesPalette AtMouse( PicassoScenesPage page, string kind, Vector3 at, bool hasAt )
	{
		var popover = PicassoPopover.At( page, Mouse.Position );
		var palette = popover.AddChild( new PicassoScenesPalette( page, popover, kind ) );
		palette._at = at;
		palette._hasAt = hasAt;
		palette._search.Focus();
		return palette;
	}

	public PicassoScenesPalette( PicassoScenesPage page, PicassoPopover popover, string kind )
	{
		_scenes = page;
		_popover = popover;
		StyleSheet.Load( StyleSheetPath );
		AddClass( "scenes-palette" );

		_kind = kind == "character" ? "characters" : kind == "prop" ? "props" : PicassoUiMemory.Get( Memory + "kind", "props" );
		if ( _kind != "characters" ) _kind = "props";
		_kinds = AddChild( new PicassoSegmented() );
		_kinds.AddClass( "tabs" );
		_kinds.Add( "props", "Props", "", "" );
		_kinds.Add( "characters", "Characters", "", "" );
		_kinds.Set( _kind, false );
		System.Action<string> kinds = value =>
		{
			_kind = value;
			PicassoUiMemory.Set( Memory + "kind", value );
			_page = KeptPage();
			Rebuild();
			_search.Focus();
		};
		_kinds.Changed = kinds;

		var top = AddChild<Sandbox.UI.Panel>( "scenes-palette-top" );
		var field = top.AddChild<Sandbox.UI.Panel>( "picasso-search-field" );
		PicassoIcons.Add( field, "search" );
		_search = field.AddChild( new PicassoTextField() );
		_search.AddClass( "picasso-search" );
		_query = PicassoUiMemory.Get( Memory + "search", "" );
		_search.Text = _query;
		System.Func<string, bool> keys = Key;
		_search.Keys = keys;
		_sources = top.AddChild( new PicassoDropdown() );
		_sources.AddClass( "scenes-palette-source" );
		BuildSources();

		var middle = AddChild<Sandbox.UI.Panel>( "scenes-palette-middle" );
		_list = middle.AddChild<Sandbox.UI.Panel>( "scenes-palette-list picasso-scroll" );
		_preview = middle.AddChild<Sandbox.UI.Panel>( "scenes-palette-preview" );
		_previewPicture = _preview.AddChild<Sandbox.UI.Panel>( "scenes-palette-stage" );
		_previewName = _preview.AddChild( new Sandbox.UI.Label( "" ) );
		_previewName.AddClass( "scenes-palette-preview-name" );
		PicassoText.Clamp( _previewName, 2, 20f );

		var foot = AddChild<Sandbox.UI.Panel>( "scenes-palette-foot" );
		_foot = foot;
		_count = foot.AddChild( new Sandbox.UI.Label( "" ) );
		_count.AddClass( "scenes-palette-count" );
		PicassoText.Clip( _count );
		_pager = foot.AddChild( new PicassoPager() );
		System.Action<int> turned = number =>
		{
			_page = number;
			if ( _query == "" ) PicassoUiMemory.SetNumber( PageKey(), number );
			Rebuild();
		};
		_pager.Changed = turned;

		// The mount lister works off screen, on the page itself (see the summary)
		_lister = page.AddChild( new PicassoModelsMountLister() );
		_lister.Bodies = false;
		_page = KeptPage();
		if ( _source.StartsWith( "mount:" ) ) PickGame( _source.Substring( 6 ) );
		Rebuild();
	}

	/// <summary>Closes the palette (its popover).</summary>
	public void Close()
	{
		if ( _popover is not null && _popover.IsValid() ) _popover.Close();
	}

	public override void OnDeleted()
	{
		base.OnDeleted();
		if ( _lister is not null && _lister.IsValid() )
		{
			_lister.Stop();
			_lister.Delete( true );
		}
	}

	public override void Tick()
	{
		base.Tick();
		var now = RealTime.Now;
		var text = (_search.Text ?? "").Trim();
		if ( text != _query )
		{
			if ( _typedAt <= 0f ) _typedAt = now;
			// The game's props and the characters filter at once; sbox.game and a game's mount are asked once typing rests
			var asks = _kind == "props" && _source != "game";
			if ( !asks || now - _typedAt > TypingRestSeconds )
			{
				_typedAt = 0f;
				_query = text;
				PicassoUiMemory.Set( Memory + "search", text );
				_page = text == "" ? KeptPage() : 0;
				if ( _game is not null && _source.StartsWith( "mount:" ) ) ListGame();
				Rebuild();
			}
		}
		else _typedAt = 0f;
		// A game's models come in as its mount is looked through
		if ( _kind == "props" && _game is not null && _source.StartsWith( "mount:" ) && _game.Paths.Count != _listedShown && now - _listedAt > ListedSeconds )
		{
			// More of the game's models came in: the same page again, where you were in it
			var offset = _list.ScrollOffset;
			var on = _on;
			Rebuild();
			_list.ScrollOffset = offset;
			if ( on > 0 && on < _rows.Count ) Highlight( on );
		}
		if ( _previewWanted != "" && now >= _previewAt ) ShowModel();
	}

	// ---- Sources

	void BuildSources()
	{
		_sources.Add( "game", "Game" );
		_sources.Add( "workshop", "sbox.game" );
		var first = true;
		foreach ( var ident in PicassoModelsMounts.Known() )
		{
			var title = MountedPrefabs.GameTitle( "mount://" + ident + "/models/x.vmdl" );
			if ( string.IsNullOrEmpty( title ) ) continue;
			if ( first ) _sources.AddGroup( "Mounted games" );
			first = false;
			_gameTitles[ident] = title;
			_sources.Add( "mount:" + ident, PicassoModelsMounts.Tidy( title, ident ) );
		}
		_source = PicassoUiMemory.Get( Memory + "source", "game" );
		if ( _source.StartsWith( "mount:" ) && !_gameTitles.ContainsKey( _source.Substring( 6 ) ) ) _source = "game";
		if ( _source != "workshop" && !_source.StartsWith( "mount:" ) ) _source = "game";
		_sources.Set( _source, false );
		System.Action<string> picked = value =>
		{
			if ( value == _source ) return;
			_source = value;
			PicassoUiMemory.Set( Memory + "source", value );
			if ( value.StartsWith( "mount:" ) ) PickGame( value.Substring( 6 ) );
			else if ( _game is not null )
			{
				_lister.Stop();
				_game = null;
			}
			_page = KeptPage();
			Rebuild();
			_search.Focus();
		};
		_sources.Changed = picked;
	}

	void PickGame( string ident )
	{
		if ( !_gameTitles.ContainsKey( ident ) ) return;
		var source = new PicassoModelsSource();
		source.Id = "sceneprops:" + ident;
		source.Game = ident;
		source.Title = _gameTitles[ident];
		// Mounted the game's way first (nothing happens when it already is): a game known but not mounted listed nothing
		source.Mounted = false;
		_game = source;
		ListGame();
	}

	void ListGame()
	{
		_game.Search = _query == "" ? "props" : _query.ToLowerInvariant();
		_lister.List( _game );
	}

	string PageKey() => Memory + "page/" + (_kind == "characters" ? "characters" : _source);

	int KeptPage() => _query == "" ? PicassoUiMemory.GetNumber( PageKey(), 0 ) : 0;

	// ---- The list

	void Rebuild()
	{
		_list.DeleteChildren( true );
		_rows.Clear();
		_items.Clear();
		_actions.Clear();
		_models.Clear();
		_thumbs.Clear();
		_icons.Clear();
		_titles.Clear();
		_on = -1;
		_sources.SetClass( "hidden", _kind != "props" );
		// The characters fit one page: no count, no pager
		_foot.SetClass( "hidden", _kind == "characters" );
		_search.Placeholder = _kind == "characters" ? "Search characters" : "Search props";
		if ( _kind == "characters" ) Characters();
		else if ( _source == "workshop" ) Workshop();
		else if ( _source.StartsWith( "mount:" ) ) Mounted();
		else Paths( Stock(), false );
		_list.ScrollOffset = Vector2.Zero;
		Highlight( _rows.Count > 0 ? 0 : -1 );
	}

	List<string> Stock()
	{
		if ( _stock is not null ) return _stock;
		_stock = new List<string>();
		foreach ( var folder in StockFolders )
		{
			if ( !FileSystem.Mounted.DirectoryExists( folder ) ) continue;
			foreach ( var file in FileSystem.Mounted.FindFile( folder, "*.vmdl_c", true ) )
			{
				var path = folder + "/" + file.Substring( 0, file.Length - 2 );
				// Break pieces and level-of-detail copies aren't props of their own
				if ( IsPiece( path ) ) continue;
				if ( PicassoSceneRules.SafePath( path, ".vmdl" ) ) _stock.Add( path );
			}
		}
		_stock.Sort( string.CompareOrdinal );
		return _stock;
	}

	void Paths( List<string> all, bool mounted )
	{
		var query = _query.ToLowerInvariant();
		var shown = new List<string>();
		foreach ( var path in all )
			if ( query == "" || path.ToLowerInvariant().Contains( query ) ) shown.Add( path );
		var pages = Pages( shown.Count );
		for ( int i = _page * PerPage; i < Math.Min( shown.Count, (_page + 1) * PerPage ); i++ )
		{
			var path = shown[i];
			var item = new PicassoSceneItem();
			item.Kind = PicassoSceneRules.Prop;
			item.Source = (mounted ? "mount:" : "prop:") + path;
			item.Name = NameOf( path );
			var picture = Row( item.Name, "prop", item, null, path, "" );
			_scenes.Stills.Want( picture, path );
		}
		if ( shown.Count == 0 ) Empty( all.Count == 0 ? "No props here" : "Nothing matches the search" );
		Count( shown.Count, "prop", "props" );
		_pager.Set( _page, pages );
	}

	void Mounted()
	{
		_listedShown = _game is null ? -1 : _game.Paths.Count;
		_listedAt = RealTime.Now;
		if ( _game is null )
		{
			_pager.Set( 0, 1 );
			_count.Text = "";
			return;
		}
		Paths( _game.Paths, true );
		if ( _game.Loading ) _count.Text = "Looking through " + PicassoModelsMounts.Tidy( _game.Title, _game.Game ) + ": " + _game.Paths.Count + " found";
	}

	void Workshop()
	{
		if ( _packagesFor != _query )
		{
			_packagesFor = _query;
			_packages.Clear();
			_packagesTotal = -1;
			_packagesFailed = false;
			var task = FetchPackages();
		}
		var have = _packages.Count;
		var pages = _packagesTotal < 0 ? Math.Max( 1, _page + 1 ) : Pages( _packagesTotal );
		_page = Math.Clamp( _page, 0, pages - 1 );
		if ( have < (_page + 1) * PerPage && (_packagesTotal < 0 || have < _packagesTotal) && !_packagesLoading )
		{
			var more = FetchPackages();
		}
		for ( int i = _page * PerPage; i < Math.Min( have, (_page + 1) * PerPage ); i++ )
		{
			var package = _packages[i];
			var item = new PicassoSceneItem();
			item.Kind = PicassoSceneRules.Prop;
			item.Source = "prop:" + package.FullIdent.ToLowerInvariant();
			item.Name = PicassoSceneRules.CleanName( PicassoModelsMounts.Tidy( package.Title, package.FullIdent ) );
			var thumb = package.Thumb ?? "";
			var picture = Row( item.Name, "prop", item, null, "", thumb );
			if ( thumb != "" ) PicassoScenesStills.Show( picture, thumb );
		}
		if ( _packagesLoading && have == 0 ) Empty( "Asking sbox.game" );
		else if ( _packagesFailed && have == 0 ) Empty( "sbox.game didn't answer. Try again in a moment" );
		else if ( _packagesTotal == 0 ) Empty( "Nothing matches the search" );
		if ( _packagesTotal >= 0 ) Count( _packagesTotal, "prop", "props" );
		else _count.Text = "";
		_pager.Set( _page, pages );
	}

	async Task FetchPackages()
	{
		_packagesLoading = true;
		var asked = _packagesFor;
		var query = "type:model " + (asked == "" ? "prop" : asked) + " sort:popular";
		var result = await Package.FindAsync( query, PerPage, _packages.Count );
		_packagesLoading = false;
		if ( asked != _packagesFor || !IsValid ) return;
		if ( result is null || result.Packages is null )
		{
			_packagesFailed = true;
			if ( _kind == "props" && _source == "workshop" ) Rebuild();
			return;
		}
		_packagesTotal = result.TotalCount;
		foreach ( var package in result.Packages )
			if ( package is not null && package.TypeName == "model" && PicassoSceneRules.SafeIdent( package.FullIdent.ToLowerInvariant() ) ) _packages.Add( package );
		if ( _kind == "props" && _source == "workshop" ) Rebuild();
	}

	void Characters()
	{
		var query = _query.ToLowerInvariant();
		var titles = new List<string>();
		var icons = new List<string>();
		var actions = new List<System.Action>();
		var items = new List<PicassoSceneItem>();
		var models = new List<string>();
		var page = _scenes;
		System.Action standing = () => { page.PickModel( PicassoSceneRules.Npc ); };
		System.Action ragdoll = () => { page.PickModel( PicassoSceneRules.Ragdoll ); };
		titles.Add( "Choose a model" ); icons.Add( "model-human" ); actions.Add( standing ); items.Add( null ); models.Add( "" );
		titles.Add( "Choose a model as a ragdoll" ); icons.Add( "model-recent" ); actions.Add( ragdoll ); items.Add( null ); models.Add( "" );
		titles.Add( "Looking like you" ); icons.Add( "look" ); actions.Add( null ); items.Add( page.MeItem() ); models.Add( "" );
		var npcs = PicassoSceneCatalog.Npcs();
		var npcNames = PicassoSceneCatalog.NpcNames();
		for ( int i = 0; i < npcs.Length; i++ )
		{
			var item = new PicassoSceneItem();
			item.Kind = PicassoSceneRules.Entity;
			item.Source = "entity:" + npcs[i];
			item.Name = npcNames[i];
			// Their own behaviour: they walk and fight, so not frozen
			item.Frozen = false;
			titles.Add( npcNames[i] ); icons.Add( "person" ); actions.Add( null ); items.Add( item ); models.Add( "" );
		}
		var shown = 0;
		for ( int i = 0; i < titles.Count; i++ )
		{
			if ( query != "" && !titles[i].ToLowerInvariant().Contains( query ) ) continue;
			shown++;
			Row( titles[i], icons[i], items[i], actions[i], models[i], "" );
		}
		if ( shown == 0 ) Empty( "Nothing matches the search" );
		_count.Text = "";
		_pager.Set( 0, 1 );
	}

	int Pages( int count )
	{
		var pages = Math.Max( 1, (count + PerPage - 1) / PerPage );
		_page = Math.Clamp( _page, 0, pages - 1 );
		return pages;
	}

	void Count( int count, string one, string many )
	{
		_count.Text = count == 1 ? "1 " + one : count + " " + many;
	}

	void Empty( string text )
	{
		_list.AddChild( new Sandbox.UI.Label( text ) ).AddClass( "scenes-palette-empty" );
	}

	// A row: its picture (a placeholder icon until a picture comes), its name; returns the picture
	Sandbox.UI.Panel Row( string title, string icon, PicassoSceneItem item, System.Action action, string model, string thumb )
	{
		var index = _rows.Count;
		var row = _list.AddChild<Sandbox.UI.Panel>( "scenes-palette-row" );
		var picture = row.AddChild<Sandbox.UI.Panel>( "scenes-palette-picture" );
		PicassoIcons.Add( picture, icon );
		var label = row.AddChild( new Sandbox.UI.Label( title ) );
		label.AddClass( "scenes-palette-name" );
		PicassoText.Clip( label );
		System.Action choose = () => { Choose( index ); };
		row.AddEventListener( "onclick", choose );
		System.Action hover = () => { Highlight( index ); };
		row.AddEventListener( "onmouseover", hover );
		_rows.Add( row );
		_items.Add( item );
		_actions.Add( action );
		_models.Add( model );
		_thumbs.Add( thumb );
		_icons.Add( icon );
		_titles.Add( title );
		return picture;
	}

	// ---- The row under the mouse or the keys, and its preview

	void Highlight( int index )
	{
		if ( index == _on ) return;
		if ( _on >= 0 && _on < _rows.Count ) _rows[_on].SetClass( "on", false );
		_on = index;
		if ( index < 0 || index >= _rows.Count )
		{
			_preview.SetClass( "hidden", true );
			_previewWanted = "";
			return;
		}
		_preview.SetClass( "hidden", false );
		_rows[index].SetClass( "on", true );
		_previewName.Text = _titles[index];
		var model = _models[index];
		var thumb = _thumbs[index];
		if ( model != "" )
		{
			// The model turns once the row rests: sweeping down the list loads nothing on the way
			_previewWanted = model;
			_previewAt = RealTime.Now + PreviewRestSeconds;
			return;
		}
		_previewWanted = "";
		ClearStage();
		if ( _turntable is not null && _turntable.IsValid() ) _turntable.SetClass( "hidden", true );
		if ( thumb != "" )
		{
			_previewPicture.Style.SetBackgroundImage( thumb );
			_previewPicture.AddClass( "shown" );
		}
		else PicassoIcons.Add( _previewPicture, _icons[index] );
	}

	// The preview's picture and placeholder go; its turntable stays (made once, shown again for the next model)
	void ClearStage()
	{
		_previewPicture.Style.BackgroundImage = null;
		_previewPicture.RemoveClass( "shown" );
		foreach ( var child in _previewPicture.Children.ToList() )
			if ( child != _turntable ) child.Delete( true );
	}

	void ShowModel()
	{
		var model = _previewWanted;
		_previewWanted = "";
		ClearStage();
		if ( _turntable is null || !_turntable.IsValid() ) _turntable = _previewPicture.AddChild( new PicassoTurntable( model ) );
		else _turntable.ShowModel( model );
		_turntable.SetClass( "hidden", false );
	}

	bool Key( string button )
	{
		if ( button == "down" || button == "up" )
		{
			if ( _rows.Count == 0 ) return true;
			var next = Math.Clamp( _on + (button == "down" ? 1 : -1), 0, _rows.Count - 1 );
			Highlight( next );
			ScrollToRow( _rows[next] );
			return true;
		}
		if ( button == "enter" || button == "pad_enter" || button == "kp_enter" )
		{
			if ( _on >= 0 ) Choose( _on );
			return true;
		}
		if ( button == "pageup" || button == "pagedown" ) return _pager.Key( button == "pageup" ? "left" : "right" );
		return false;
	}

	void Choose( int index )
	{
		if ( index < 0 || index >= _rows.Count ) return;
		var item = _items[index];
		var action = _actions[index];
		Close();
		if ( action is not null ) action();
		else if ( item is not null ) _scenes.Place( item, _hasAt, _at );
	}

	// Keeps a row inside the list's view
	void ScrollToRow( Sandbox.UI.Panel row )
	{
		var view = _list.Box.Rect;
		var rect = row.Box.Rect;
		if ( view.Height <= 0f ) return;
		var offset = _list.ScrollOffset;
		if ( rect.Top < view.Top ) offset.y -= view.Top - rect.Top;
		else if ( rect.Bottom > view.Bottom ) offset.y += rect.Bottom - view.Bottom;
		else return;
		_list.ScrollOffset = offset;
	}

	static string NameOf( string path )
	{
		var name = path ?? "";
		var slash = name.LastIndexOf( '/' );
		if ( slash >= 0 ) name = name.Substring( slash + 1 );
		// "vent.mdl.vmdl" (a mounted game's) loses both
		var dot = name.IndexOf( '.' );
		if ( dot > 0 ) name = name.Substring( 0, dot );
		name = name.Replace( '_', ' ' );
		return PicassoSceneRules.CleanName( name.Length > 0 ? char.ToUpperInvariant( name[0] ) + name.Substring( 1 ) : name );
	}

	static bool IsPiece( string path )
	{
		var slash = path.LastIndexOf( '/' );
		var file = path.Substring( slash + 1 ).ToLowerInvariant();
		return file.Contains( "gib" ) || file.Contains( "_lod" );
	}
}
