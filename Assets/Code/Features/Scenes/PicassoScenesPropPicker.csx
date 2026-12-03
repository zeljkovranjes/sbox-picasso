/// <summary>
/// Add a prop (a window over the Scenes stage, its place kept): Game (the game's own props under models/sbox_props and
/// models/citizen_props), Mounted games (a list of the mounted games, one line however many there are; a game's models through the Models
/// section's mount lister, mounted the game's way first) and sbox.game (model packages, with their pictures). A search,
/// 24 cards a page with a pager. Game and mounted props show real previews: stills made once and kept on this machine
/// (<see cref="PicassoModelsPictures"/>, the Models window's), only for the cards in view. A click hands the prop's
/// prop (an item: its source and name) to <see cref="Picked"/> and closes the window.
/// </summary>
public sealed class PicassoScenesPropPicker : Sandbox.UI.Panel
{
	const string WindowPath = "picasso/scenes-props.json";
	const int PerPage = 24;
	const float PictureSeconds = 0.25f;
	string[] StockFolders = new string[] { "models/sbox_props", "models/citizen_props" };

	PicassoWindow _window;
	PicassoSegmented _tabs;
	Sandbox.UI.Panel _chips;
	PicassoDropdown _games;
	Sandbox.UI.Label _note;
	Sandbox.UI.Panel _grid;
	PicassoPager _pager;
	PicassoModelsMountLister _lister;
	PicassoModelsSource _game;
	PicassoModelsPictures _pictures = new PicassoModelsPictures();
	List<string> _stock;
	List<Sandbox.UI.Panel> _waiting = new List<Sandbox.UI.Panel>();
	List<string> _waitingPaths = new List<string>();
	string _tab = "game";
	string _query = "";
	int _page;
	int _listedShown = -1;
	float _picturesAt;
	// sbox.game
	List<Package> _packages = new List<Package>();
	int _packagesTotal = -1;
	bool _packagesLoading;
	string _packagesFor = "?";
	bool _packagesFailed;

	/// <summary>The prop picked, as an item to place: its source ("prop:…", "mount:…") and its name.</summary>
	public System.Action<PicassoSceneItem> Picked { get; set; }

	public PicassoScenesPropPicker( Sandbox.UI.Panel lister )
	{
		AddClass( "scenes-prop-picker" );
		_window = AddChild( new PicassoWindow( "Add a prop", WindowPath, 420f, 360f, 560f, 600f, true ) );
		System.Action close = Close;
		_window.AddClose( close );
		var top = _window.Body.AddChild<Sandbox.UI.Panel>( "scenes-picker-top" );
		_tabs = top.AddChild( new PicassoSegmented() );
		_tabs.Add( "game", "Game", "", "The game's own props" );
		_tabs.Add( "mounts", "Mounted", "", "Half-Life 2 and other games you have" );
		_tabs.Add( "workshop", "sbox.game", "", "Model packages on sbox.game" );
		_tab = PicassoUiMemory.Get( "scenes/props-tab", "game" );
		_tabs.Set( _tab, false );
		System.Action<string> tab = value =>
		{
			_tab = value;
			_page = 0;
			PicassoUiMemory.Set( "scenes/props-tab", value );
			Rebuild();
		};
		_tabs.Changed = tab;
		var search = top.AddChild( new PicassoTextField() );
		search.AddClass( "picasso-field" );
		search.Placeholder = "Search";
		System.Action<Sandbox.UI.PanelEvent> typed = e =>
		{
			_query = (search.Text ?? "").Trim().ToLowerInvariant();
			_page = 0;
			if ( _tab == "mounts" && _game is not null ) ListGame( _game );
			Rebuild();
		};
		search.AddEventListener( "onsubmit", typed );
		_chips = _window.Body.AddChild<Sandbox.UI.Panel>( "scenes-picker-chips" );
		_note = _window.Body.AddChild( new Sandbox.UI.Label( "" ) );
		_note.AddClass( "scenes-help" );
		_grid = _window.Body.AddChild<Sandbox.UI.Panel>( "scenes-picker-grid picasso-scroll" );
		// The mount lister works off screen: it lives on the page itself, never inside this window's clipped body (its
		// browser only builds the rows it thinks are in view)
		_lister = lister.AddChild( new PicassoModelsMountLister() );
		_lister.Bodies = false;
		Rebuild();
	}

	public void Close()
	{
		Delete( true );
	}

	public override void OnDeleted()
	{
		base.OnDeleted();
		if ( _lister is not null && _lister.IsValid() )
		{
			_lister.Stop();
			_lister.Delete( true );
		}
		_pictures.Destroy();
	}

	public override void Tick()
	{
		base.Tick();
		if ( _tab == "mounts" && _game is not null && _game.Paths.Count != _listedShown ) Rebuild();
		ShowPictures();
		_pictures.Step( false );
	}

	void Rebuild()
	{
		_grid.DeleteChildren( true );
		_chips.DeleteChildren( true );
		_waiting.Clear();
		_waitingPaths.Clear();
		if ( _pager is not null && _pager.IsValid() ) _pager.Delete( true );
		_pager = null;
		_note.Text = "";
		_games = null;
		_chips.SetClass( "hidden", _tab != "mounts" );
		if ( _tab == "game" ) Paths( Stock(), "" );
		else if ( _tab == "mounts" ) Mounts();
		else Workshop();
		_grid.ScrollOffset = Vector2.Zero;
	}

	// ---- The game's own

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
				if ( PicassoSceneRules.SafePath( path, ".vmdl" ) ) _stock.Add( path );
			}
		}
		_stock.Sort( string.CompareOrdinal );
		return _stock;
	}

	void Paths( List<string> all, string game )
	{
		var shown = new List<string>();
		foreach ( var path in all )
			if ( _query == "" || path.ToLowerInvariant().Contains( _query ) ) shown.Add( path );
		var pages = Math.Max( 1, (shown.Count + PerPage - 1) / PerPage );
		_page = Math.Clamp( _page, 0, pages - 1 );
		for ( int i = _page * PerPage; i < Math.Min( shown.Count, (_page + 1) * PerPage ); i++ )
		{
			var path = shown[i];
			var source = game != "" ? "mount:" + path : "prop:" + path;
			var card = Card( NameOf( path ), source );
			_waiting.Add( card );
			_waitingPaths.Add( path );
		}
		if ( shown.Count == 0 && _note.Text == "" ) _note.Text = all.Count == 0 ? "No props here." : "Nothing matches the search.";
		Pager( pages );
	}

	// ---- Mounted games

	void Mounts()
	{
		// The games as one dropdown: thirty mounted games as chips filled the window and left the props no room
		var any = false;
		_games = _chips.AddChild( new PicassoDropdown() );
		_games.AddClass( "scenes-picker-games" );
		_games.Add( "", "Pick a game" );
		var titles = new Dictionary<string, string>();
		foreach ( var ident in PicassoModelsMounts.Known() )
		{
			var title = MountedPrefabs.GameTitle( "mount://" + ident + "/models/x.vmdl" );
			if ( string.IsNullOrEmpty( title ) ) continue;
			any = true;
			titles[ident] = title;
			_games.Add( ident, PicassoModelsMounts.Tidy( title, ident ) );
		}
		_games.Set( _game is null ? "" : _game.Game, false );
		System.Action<string> pick = game =>
		{
			if ( game == "" || !titles.ContainsKey( game ) ) return;
			var source = new PicassoModelsSource();
			source.Id = "sceneprops:" + game;
			source.Game = game;
			source.Title = titles[game];
			// Mounted the game's way first (nothing happens when it already is): a game known but not mounted listed nothing
			source.Mounted = false;
			_game = source;
			_page = 0;
			ListGame( source );
			Rebuild();
		};
		_games.Changed = pick;
		if ( !any )
		{
			_note.Text = "No games are mounted. Mount one from the game's spawn menu (Half-Life 2, Counter-Strike: Source and more).";
			return;
		}
		if ( _game is null )
		{
			_note.Text = "Pick a game.";
			return;
		}
		_listedShown = _game.Paths.Count;
		if ( _game.Loading ) _note.Text = "Looking through " + PicassoModelsMounts.Tidy( _game.Title, _game.Game ) + ": " + _game.Paths.Count + " found";
		Paths( _game.Paths, _game.Game );
	}

	void ListGame( PicassoModelsSource source )
	{
		source.Search = _query == "" ? "props" : _query;
		_lister.List( source );
	}

	// ---- sbox.game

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
		var pages = Math.Max( 1, _packagesTotal < 0 ? 1 : (_packagesTotal + PerPage - 1) / PerPage );
		_page = Math.Clamp( _page, 0, pages - 1 );
		if ( have < (_page + 1) * PerPage && have < _packagesTotal && !_packagesLoading )
		{
			var more = FetchPackages();
		}
		for ( int i = _page * PerPage; i < Math.Min( have, (_page + 1) * PerPage ); i++ )
		{
			var package = _packages[i];
			var ident = package.FullIdent.ToLowerInvariant();
			var card = Card( PicassoModelsMounts.Tidy( package.Title, package.FullIdent ), "prop:" + ident );
			var picture = card.Children.FirstOrDefault();
			if ( picture is not null && !string.IsNullOrEmpty( package.Thumb ) ) Picture( picture, package.Thumb );
		}
		if ( _packagesLoading ) _note.Text = "Asking sbox.game";
		else if ( _packagesFailed ) _note.Text = "sbox.game didn't answer. Try again in a moment.";
		else if ( _packagesTotal == 0 ) _note.Text = "Nothing matches the search.";
		Pager( pages );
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
			if ( _tab == "workshop" ) Rebuild();
			return;
		}
		_packagesTotal = result.TotalCount;
		foreach ( var package in result.Packages )
			if ( package is not null && package.TypeName == "model" && PicassoSceneRules.SafeIdent( package.FullIdent.ToLowerInvariant() ) ) _packages.Add( package );
		if ( _tab == "workshop" ) Rebuild();
	}

	// ---- Cards and pictures

	Sandbox.UI.Panel Card( string title, string source )
	{
		var card = _grid.AddChild<Sandbox.UI.Panel>( "scenes-picker-card" );
		var picture = card.AddChild<Sandbox.UI.Panel>( "scenes-picker-picture" );
		PicassoIcons.Add( picture, "prop" );
		var label = card.AddChild( new Sandbox.UI.Label( title ) );
		label.AddClass( "scenes-picker-title" );
		PicassoText.Clip( label );
		var name = title;
		System.Action add = () =>
		{
			var item = new PicassoSceneItem();
			item.Kind = PicassoSceneRules.Prop;
			item.Source = source;
			item.Name = name;
			var picked = Picked;
			if ( picked is not null ) picked( item );
			Close();
		};
		card.AddEventListener( "onclick", add );
		return card;
	}

	static void Picture( Sandbox.UI.Panel picture, string url )
	{
		picture.DeleteChildren( true );
		picture.Style.SetBackgroundImage( url );
		picture.AddClass( "shown" );
	}

	// Stills for the cards in view still waiting for one (asked again each look, so only those in view are made)
	void ShowPictures()
	{
		var time = RealTime.Now;
		if ( time - _picturesAt < PictureSeconds || _waiting.Count == 0 ) return;
		_picturesAt = time;
		_pictures.Forget();
		var view = _grid.Box.Rect;
		for ( int i = _waiting.Count - 1; i >= 0; i-- )
		{
			var card = _waiting[i];
			if ( !card.IsValid() ) continue;
			var rect = card.Box.Rect;
			if ( rect.Width <= 0f || rect.Bottom < view.Top || rect.Top > view.Bottom ) continue;
			var path = _waitingPaths[i];
			var still = _pictures.Still( path, PicassoModelChoice.GameOf( path ) );
			var picture = card.Children.FirstOrDefault();
			if ( still is not null && picture is not null )
			{
				picture.DeleteChildren( true );
				picture.Style.SetBackgroundImage( still );
				picture.AddClass( "shown" );
			}
			if ( still is not null || _pictures.Failed( path ) )
			{
				_waiting.RemoveAt( i );
				_waitingPaths.RemoveAt( i );
			}
		}
	}

	void Pager( int pages )
	{
		if ( pages <= 1 ) return;
		_pager = _window.Footer.AddChild( new PicassoPager() );
		_pager.Set( _page, pages );
		System.Action<int> turned = page =>
		{
			_page = page;
			Rebuild();
		};
		_pager.Changed = turned;
	}

	static string NameOf( string path )
	{
		var name = path ?? "";
		var slash = name.LastIndexOf( '/' );
		if ( slash >= 0 ) name = name.Substring( slash + 1 );
		var dot = name.LastIndexOf( '.' );
		if ( dot > 0 ) name = name.Substring( 0, dot );
		name = name.Replace( '_', ' ' );
		return PicassoSceneRules.CleanName( name.Length > 0 ? char.ToUpperInvariant( name[0] ) + name.Substring( 1 ) : name );
	}
}
