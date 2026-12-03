/// <summary>
/// Picks a prop for a pose (a large modal): Game (the game's own props, every model under models/sbox_props and
/// models/citizen_props), Mounted games (a game's models through the Models section's mount lister, everything it has
/// matching the search, "props" by default, the game mounted its own way first; the game picked from one dropdown, so
/// thirty mounted games never crowd out the cards) and
/// sbox.game (model packages, 24 a page, with their pictures). Searchable, 24 cards a page filling the modal's width;
/// game and mounted props show real previews (stills made once and kept on this machine by
/// <see cref="PicassoModelsPictures"/>, only for the cards in view). A click adds the prop and closes; a prop that
/// doesn't load is never shown (see <see cref="PicassoPoseProps"/>).
/// </summary>
public sealed class PicassoPosePropBrowser : Sandbox.UI.Panel
{
	const int PerPage = 24;
	const float PictureSeconds = 0.25f;
	const float CardWidth = 132f;
	const float CardGap = 8f;
	string[] StockFolders = new string[] { "models/sbox_props", "models/citizen_props" };
	List<string> _stock;

	PicassoPoseSystem _poses;
	System.Action<PicassoPoseProp> _picked;
	PicassoModal _modal;
	// The panel it was opened from: once that is gone or hidden (the menu or photo mode closed), so is the browser
	Sandbox.UI.Panel _opener;
	Sandbox.UI.Panel _grid;
	Sandbox.UI.Panel _chips;
	// A game picked in the dropdown: the cards are made again next frame (never inside the dropdown's own callback)
	bool _rebuildWanted;
	PicassoPager _pager;
	Sandbox.UI.Label _note;
	PicassoModelsMountLister _lister;
	PicassoModelsSource _game;
	string _tab = "game";
	string _query = "";
	int _page;
	int _listedShown = -1;
	// Real previews: the cards still waiting for a still, and their models
	PicassoModelsPictures _pictures = new PicassoModelsPictures();
	List<Sandbox.UI.Panel> _waiting = new List<Sandbox.UI.Panel>();
	List<string> _waitingPaths = new List<string>();
	float _picturesAt;
	PicassoGridFit _fit = new PicassoGridFit( CardWidth, CardGap );
	// sbox.game
	List<Package> _packages = new List<Package>();
	int _packagesTotal = -1;
	bool _packagesLoading;
	string _packagesFor = "?";
	bool _packagesFailed;

	public static void Open( Sandbox.UI.Panel anyPanel, PicassoPoseSystem poses, System.Action<PicassoPoseProp> picked )
	{
		var modal = PicassoModal.Open( anyPanel, "L", "Add a prop", "From the game, your mounted games or sbox.game" );
		modal.Body.AddChild( new PicassoPosePropBrowser( poses, picked, modal, anyPanel ) );
	}

	/// <param name="opener">The panel it was opened from: the browser closes once that is gone or hidden.</param>
	public PicassoPosePropBrowser( PicassoPoseSystem poses, System.Action<PicassoPoseProp> picked, PicassoModal modal, Sandbox.UI.Panel opener )
	{
		_opener = opener;
		_poses = poses;
		_picked = picked;
		_modal = modal;
		AddClass( "pose-props-browser" );
		// Its rules are the Poses page's, but the modal stands on the menu's top layer, outside the page
		StyleSheet.Load( "/Code/Features/Poses/PicassoPoses.scss" );
		var top = AddChild<Sandbox.UI.Panel>( "pose-props-top" );
		var tabs = top.AddChild( new PicassoSegmented() );
		tabs.Add( "game", "Game", "", "The game's own props" );
		tabs.Add( "mounts", "Mounted games", "", "Half-Life 2 and other games you have mounted" );
		tabs.Add( "workshop", "sbox.game", "", "Model packages" );
		tabs.Set( _tab, false );
		System.Action<string> tab = value =>
		{
			_tab = value;
			_page = 0;
			Rebuild();
		};
		tabs.Changed = tab;
		var search = top.AddChild( new PicassoTextField() );
		search.AddClass( "picasso-field" );
		search.Placeholder = "Search props";
		System.Action<Sandbox.UI.PanelEvent> typed = e =>
		{
			_query = (search.Text ?? "").Trim().ToLowerInvariant();
			_page = 0;
			if ( _tab == "mounts" && _game is not null ) ListGame( _game );
			Rebuild();
		};
		search.AddEventListener( "onsubmit", typed );
		_chips = AddChild<Sandbox.UI.Panel>( "pose-props-chips" );
		_note = AddChild( new Sandbox.UI.Label( "" ) );
		_note.AddClass( "picasso-hint" );
		_grid = AddChild<Sandbox.UI.Panel>( "pose-props-grid" );
		_grid.AddClass( "picasso-scroll" );
		// The mount lister works off screen: on the modal's layer, never inside its clipped body (its browser only builds
		// the rows it thinks are in view)
		_lister = modal.Layer.AddChild( new PicassoModelsMountLister() );
		_lister.Bodies = false;
		Rebuild();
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
		if ( _opener is not null && (!_opener.IsValid() || !_opener.IsVisible) )
		{
			_opener = null;
			_modal.Close();
			return;
		}
		if ( _rebuildWanted || (_tab == "mounts" && _game is not null && _game.Paths.Count != _listedShown) ) Rebuild();
		_fit.Fit( _grid, "pose-props-card" );
		ShowPictures();
		_pictures.Step( false );
	}

	void Rebuild()
	{
		_rebuildWanted = false;
		_grid.DeleteChildren( true );
		_chips.DeleteChildren( true );
		_waiting.Clear();
		_waitingPaths.Clear();
		if ( _pager is not null && _pager.IsValid() ) _pager.Delete( true );
		_pager = null;
		_note.Text = "";
		_chips.SetClass( "hidden", _tab != "mounts" );
		if ( _tab == "game" ) Paths( Stock(), "" );
		else if ( _tab == "mounts" ) Mounts();
		else Workshop();
	}

	// ------------------------------------------------------------------ the game's own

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
				if ( PicassoPoseLimits.IsModelPath( path ) ) _stock.Add( path );
			}
		}
		_stock.Sort( string.CompareOrdinal );
		return _stock;
	}

	void Paths( List<string> all, string mount )
	{
		var shown = new List<string>();
		foreach ( var path in all )
			if ( _query == "" || path.ToLowerInvariant().Contains( _query ) ) shown.Add( path );
		var pages = Math.Max( 1, (shown.Count + PerPage - 1) / PerPage );
		_page = Math.Clamp( _page, 0, pages - 1 );
		for ( int i = _page * PerPage; i < Math.Min( shown.Count, (_page + 1) * PerPage ); i++ )
		{
			var path = shown[i];
			var prop = new PicassoPoseProp();
			prop.Model = path;
			prop.Mount = mount;
			var card = Card( PicassoPoseScene.PropName( prop ), Folder( path ), "", prop );
			_waiting.Add( card );
			_waitingPaths.Add( path );
		}
		if ( shown.Count == 0 && _note.Text == "" ) _note.Text = all.Count == 0 ? "No props here." : "Nothing matches the search.";
		Pager( pages );
	}

	static string Folder( string path )
	{
		var start = path.StartsWith( "mount://" ) ? path.IndexOf( '/', 8 ) + 1 : 0;
		var end = path.LastIndexOf( '/' );
		return end > start ? path.Substring( start, end - start ) : "";
	}

	// ------------------------------------------------------------------ mounted games

	void Mounts()
	{
		var any = false;
		var games = new PicassoDropdown();
		games.AddClass( "pose-props-games" );
		games.Add( "", "Pick a game" );
		games.Default = "";
		var titles = new Dictionary<string, string>();
		foreach ( var ident in PicassoModelsMounts.Known() )
		{
			var title = MountedPrefabs.GameTitle( "mount://" + ident + "/models/x.vmdl" );
			if ( string.IsNullOrEmpty( title ) || titles.ContainsKey( ident ) ) continue;
			any = true;
			titles[ident] = title;
			games.Add( ident, PicassoModelsMounts.Tidy( title, ident ) );
		}
		if ( any )
		{
			_chips.AddChild( games );
			games.Set( _game is not null ? _game.Game : "", false );
			System.Action<string> picked = game =>
			{
				if ( game == "" || !titles.ContainsKey( game ) ) return;
				var source = new PicassoModelsSource();
				source.Id = "poseprops:" + game;
				source.Game = game;
				source.Title = titles[game];
				// Mounted the game's way first (nothing happens when it already is): a game known but not mounted listed nothing
				source.Mounted = false;
				_game = source;
				_page = 0;
				ListGame( source );
				_rebuildWanted = true;
			};
			games.Changed = picked;
		}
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

	// ------------------------------------------------------------------ sbox.game

	void Workshop()
	{
		if ( _packagesFor != _query )
		{
			_packagesFor = _query;
			_packages.Clear();
			_packagesTotal = -1;
			_packagesFailed = false;
			// Kept in a local: a bare call to an async method is never started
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
			var prop = new PicassoPoseProp();
			prop.Package = ident;
			prop.Model = "models/packages/" + ident + ".vmdl";
			Card( PicassoModelsMounts.Tidy( package.Title, package.FullIdent ), package.Org is not null ? package.Org.Title ?? "" : "", package.Thumb ?? "", prop );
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
			if ( package is not null && package.TypeName == "model" && PicassoPoseLimits.IsIdent( package.FullIdent.ToLowerInvariant() ) ) _packages.Add( package );
		if ( _tab == "workshop" ) Rebuild();
	}

	// ------------------------------------------------------------------ cards

	Sandbox.UI.Panel Card( string title, string under, string picture, PicassoPoseProp prop )
	{
		var card = _grid.AddChild<Sandbox.UI.Panel>( "pose-props-card" );
		var image = card.AddChild<Sandbox.UI.Panel>( "pose-props-picture" );
		if ( picture != "" ) image.Style.SetBackgroundImage( picture );
		else PicassoIcons.Add( image, "prop" );
		var label = card.AddChild( new Sandbox.UI.Label( title ) );
		label.AddClass( "pose-props-title" );
		PicassoText.Clip( label );
		if ( under != "" ) card.AddChild( new Sandbox.UI.Label( under ) ).AddClass( "pose-props-under" );
		System.Action add = () =>
		{
			var picked = _picked;
			picked( prop );
			_modal.Close();
		};
		card.AddEventListener( "onclick", add );
		return card;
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
		_pager = AddChild( new PicassoPager() );
		_pager.Set( _page, pages );
		System.Action<int> turned = page =>
		{
			_page = page;
			Rebuild();
		};
		_pager.Changed = turned;
	}
}
