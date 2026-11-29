/// <summary>
/// Every item the Dresser offers: the stock clothing shipped with s&box (models/citizen_clothes), found on the mounted
/// file system and loaded once, sorted by shelf and then by name. Scripts can't use ResourceLibrary, so the .clothing
/// files are listed and each is loaded by its path: a share a frame from the start of play (<see cref="LoadStep"/>, the
/// Dresser's system; a few hundred files in one frame ran a hitch and a script's budget), or all at once when something
/// asks for it before then. Other clothing (your avatar's workshop items, which the game has loaded to dress you or
/// another player) joins its shelf once asked for by path (<see cref="Resolve"/>).
/// </summary>
public sealed class PicassoCosmeticCatalog
{
	const string Root = "models/citizen_clothes";
	// Clothing files loaded a frame by LoadStep
	const int FilesAFrame = 12;

	PicassoCosmeticRules _rules;
	List<PicassoCosmeticItem> _items;
	// While it is loaded a share a frame: the clothing files listed, the next to load, and each shelf's items so far
	List<string> _files;
	int _next;
	List<PicassoCosmeticItem>[] _onShelf;
	Dictionary<string, PicassoCosmeticItem> _byPath = new Dictionary<string, PicassoCosmeticItem>();
	Dictionary<string, PicassoCosmeticItem> _byLower = new Dictionary<string, PicassoCosmeticItem>();
	// Each item by any of its models (lowercase), made on first ask; clothing paths that didn't load, and when they may
	// be tried again (a workshop item still downloading)
	Dictionary<string, PicassoCosmeticItem> _byModel;
	Dictionary<string, float> _missing = new Dictionary<string, float>();
	const float RetrySeconds = 5f;
	const int MostMissing = 256;

	public PicassoCosmeticCatalog( PicassoCosmeticRules rules )
	{
		_rules = rules;
	}

	/// <summary>Whether every stock item is loaded (see <see cref="LoadStep"/>); asking for any loads the rest at once.</summary>
	public bool Loaded => _items is not null;

	/// <summary>Every item, by shelf (in the Dresser's order) and then by name.</summary>
	public List<PicassoCosmeticItem> Items
	{
		get
		{
			if ( _items is null ) Load();
			return _items;
		}
	}

	/// <summary>
	/// The item at <paramref name="path"/> (in any case: Steam on Linux can install a folder twice, "hat/Beanie" beside
	/// "hat/beanie", and the game names garments by the lowercase one), or null for one the Dresser doesn't offer.
	/// </summary>
	public PicassoCosmeticItem Find( string path )
	{
		if ( _items is null ) Load();
		if ( string.IsNullOrEmpty( path ) ) return null;
		if ( _byPath.ContainsKey( path ) ) return _byPath[path];
		var lower = path.ToLowerInvariant();
		return _byLower.ContainsKey( lower ) ? _byLower[lower] : null;
	}

	/// <summary>
	/// The item at <paramref name="path"/>: the catalog's, or any other clothing resource loaded by its path (an avatar's
	/// workshop item, loaded by the game to dress someone), which then joins its shelf; null when there is none (one
	/// that failed is tried again after a few seconds, as a workshop item may still be downloading).
	/// </summary>
	public PicassoCosmeticItem Resolve( string path )
	{
		if ( string.IsNullOrEmpty( path ) ) return null;
		var found = Find( path );
		if ( found is not null || !path.EndsWith( ".clothing" ) ) return found;
		if ( _missing.ContainsKey( path ) && RealTime.Now - _missing[path] < RetrySeconds ) return null;

		var clothing = GameResource.Load<Clothing>( path );
		// The same stock item under the path it was loaded by
		var stock = clothing is not null ? Find( clothing.ResourcePath ?? "" ) : null;
		if ( stock is not null ) return stock;
		var item = clothing is not null ? Make( path, path, clothing, false ) : null;
		if ( item is null )
		{
			if ( _missing.Count >= MostMissing ) _missing.Clear();
			_missing[path] = RealTime.Now;
			return null;
		}

		_missing.Remove( path );
		Place( item );
		_byPath[path] = item;
		_byLower[path.ToLowerInvariant()] = item;
		if ( _byModel is not null ) Index( item );
		return item;
	}

	// Workshop items this session: package → clothing path, clothing path (lowercase) → package, and each package's
	// fetch: "loading", "ready", or why it failed (script tasks give no results, so they are kept here)
	Dictionary<string, string> _packagePaths = new Dictionary<string, string>();
	Dictionary<string, string> _pathPackages = new Dictionary<string, string>();
	Dictionary<string, string> _fetches = new Dictionary<string, string>();
	// The largest clothing package fetched (MB), as the Models window's largest model
	const float MostMegabytes = 200f;
	public const string Loading = "loading";
	public const string Ready = "ready";

	/// <summary>
	/// Starts fetching Workshop clothing package <paramref name="ident"/> ("org.name"), once a session: fetched,
	/// mounted and its clothing loaded, it joins its shelf. <see cref="FetchState"/> says how it went.
	/// </summary>
	public void Fetch( string ident )
	{
		if ( !PicassoModelChoice.IsPackageIdent( ident ) ) return;
		var key = ident.ToLowerInvariant();
		if ( _fetches.ContainsKey( key ) ) return;
		_fetches[key] = Loading;
		// Kept in a local, as everywhere else in Picasso: a task discarded with "_ =" never ran here
		var task = FetchAsync( key );
	}

	/// <summary>Where <paramref name="ident"/>'s fetch is: "" not asked, <see cref="Loading"/>, <see cref="Ready"/>, or why it failed.</summary>
	public string FetchState( string ident )
	{
		var key = (ident ?? "").ToLowerInvariant();
		return _fetches.ContainsKey( key ) ? _fetches[key] : "";
	}

	// The Models window's way: the package, checked to be clothing and not too big, mounted, its clothing loaded
	async Task FetchAsync( string key )
	{
		var package = await Package.FetchAsync( key, false );
		if ( package is null || package.TypeName != "clothing" )
		{
			_fetches[key] = "It isn't clothing on sbox.game";
			return;
		}
		if ( package.FileSize > MostMegabytes )
		{
			_fetches[key] = "It is over " + (int)MostMegabytes + " MB";
			return;
		}
		await package.MountAsync( false );
		var path = package.PrimaryAsset ?? "";
		if ( !path.ToLowerInvariant().EndsWith( ".clothing" ) )
		{
			_fetches[key] = "Its package has no clothing";
			return;
		}
		_packagePaths[key] = path;
		_pathPackages[path.ToLowerInvariant()] = key;
		_missing.Remove( path );
		_fetches[key] = Resolve( path ) is not null ? Ready : "Its clothing didn't load";
	}

	/// <summary>Starts fetching <paramref name="ident"/> for a worn item that doesn't load yet (once a session).</summary>
	public void Want( string ident ) => Fetch( ident );

	// Workshop clothing pages asked this session, by "search|page": the packages found and how many match in all (-1
	// while asked). Kept here (a plain class's task comes back; a panel's never did) and read by the Dresser's picker
	Dictionary<string, List<Package>> _workshopPages = new Dictionary<string, List<Package>>();
	Dictionary<string, int> _workshopTotals = new Dictionary<string, int>();

	/// <summary>Bumped when a Workshop page comes in (the picker shows it then).</summary>
	public int WorkshopVersion { get; private set; }

	/// <summary>Asks sbox.game for a page of clothing matching <paramref name="search"/> (once each; see <see cref="WorkshopTotal"/>).</summary>
	public void AskWorkshop( string search, int page, int perPage )
	{
		var key = search + "|" + page;
		if ( _workshopTotals.ContainsKey( key ) ) return;
		_workshopTotals[key] = -1;
		_workshopPages[key] = new List<Package>();
		var task = AskWorkshopAsync( key, search, page, perPage );
	}

	async Task AskWorkshopAsync( string key, string search, int page, int perPage )
	{
		var query = "type:clothing sort:popular" + (search == "" ? "" : " " + search);
		var result = await Package.FindAsync( query, perPage, page * perPage );
		_workshopPages[key] = result is null || result.Packages is null ? new List<Package>() : new List<Package>( result.Packages );
		_workshopTotals[key] = result is null ? 0 : result.TotalCount;
		WorkshopVersion++;
	}

	/// <summary>The packages on a Workshop page asked for (none while asked).</summary>
	public List<Package> WorkshopPage( string search, int page )
	{
		var key = search + "|" + page;
		return _workshopPages.ContainsKey( key ) ? _workshopPages[key] : new List<Package>();
	}

	/// <summary>How many clothing packages match a search asked for: -1 while asked (or not asked).</summary>
	public int WorkshopTotal( string search, int page )
	{
		var key = search + "|" + page;
		return _workshopTotals.ContainsKey( key ) ? _workshopTotals[key] : -1;
	}

	/// <summary>The Workshop package that brought <paramref name="path"/> ("" for stock clothing and avatar items).</summary>
	public string PackageOf( string path )
	{
		var key = (path ?? "").ToLowerInvariant();
		return _pathPackages.ContainsKey( key ) ? _pathPackages[key] : "";
	}

	/// <summary>The clothing path Workshop package <paramref name="ident"/> brought ("" before it is mounted).</summary>
	public string PathOfPackage( string ident )
	{
		var key = (ident ?? "").ToLowerInvariant();
		return _packagePaths.ContainsKey( key ) ? _packagePaths[key] : "";
	}

	/// <summary>The item one of whose models (its own, or one made for the human body) is <paramref name="model"/>, or null.</summary>
	public PicassoCosmeticItem WithModel( string model )
	{
		if ( string.IsNullOrEmpty( model ) ) return null;
		if ( _byModel is null )
		{
			_byModel = new Dictionary<string, PicassoCosmeticItem>();
			foreach ( var item in Items ) Index( item );
		}
		var key = model.ToLowerInvariant();
		return _byModel.ContainsKey( key ) ? _byModel[key] : null;
	}

	void Index( PicassoCosmeticItem item )
	{
		if ( item.Model != "" ) _byModel[item.Model.ToLowerInvariant()] = item;
		if ( item.HumanModel != "" ) _byModel[item.HumanModel.ToLowerInvariant()] = item;
		if ( item.HumanFemaleModel != "" ) _byModel[item.HumanFemaleModel.ToLowerInvariant()] = item;
	}

	/// <summary>The items on <paramref name="shelf"/>, in name order.</summary>
	public List<PicassoCosmeticItem> On( string shelf )
	{
		var found = new List<PicassoCosmeticItem>();
		foreach ( var item in Items )
			if ( item.Shelf == shelf ) found.Add( item );
		return found;
	}

	/// <summary>
	/// Loads the next share of the stock clothing (the listing first, then <c>FilesAFrame</c> files a call), until
	/// <see cref="Loaded"/>: one call a frame spreads the load from the start of play.
	/// </summary>
	public void LoadStep()
	{
		if ( _items is not null ) return;
		var shelves = _rules.Shelves;
		if ( _files is null )
		{
			_files = new List<string>();
			foreach ( var listed in FileSystem.Mounted.FindFile( Root, "*.clothing", true ) ) _files.Add( listed );
			_onShelf = new List<PicassoCosmeticItem>[shelves.Length];
			for ( int s = 0; s < shelves.Length; s++ ) _onShelf[s] = new List<PicassoCosmeticItem>();
			_next = 0;
			return;
		}

		// Each into its shelf (one the Dresser doesn't show is left out), in name order there
		var end = Math.Min( _files.Count, _next + FilesAFrame );
		for ( ; _next < end; _next++ )
		{
			var file = _files[_next];
			var path = Root + "/" + file;
			var clothing = GameResource.Load<Clothing>( path );
			if ( clothing is null ) continue;
			var item = Make( path, file, clothing, true );
			if ( item is null ) continue;
			var rank = Rank( item.Shelf );
			if ( rank < shelves.Length ) Insert( _onShelf[rank], item );
		}
		if ( _next < _files.Count ) return;

		// Shelf by shelf
		var items = new List<PicassoCosmeticItem>();
		foreach ( var on in _onShelf ) items.AddRange( on );
		_files = null;
		_onShelf = null;
		_items = items;
		foreach ( var item in _items )
		{
			_byPath[item.Path] = item;
			_byLower[item.Path.ToLowerInvariant()] = item;
		}
	}

	// The rest of the stock clothing at once: something asked before the shares were done
	void Load()
	{
		while ( _items is null ) LoadStep();
	}

	// One item from its clothing resource, or null for a body's skin or one without a model. Stock items only when their
	// model is installed (a missing one draws as an error, picture and all); others were loaded by the game to dress
	// someone, so their models are taken as given
	PicassoCosmeticItem Make( string path, string file, Clothing clothing, bool stock )
	{
		var group = _rules.GroupOf( clothing.Category.ToString() );
		var model = ModelOf( clothing.Model, stock );
		if ( model == "" ) model = ModelOf( clothing.HumanAltModel, stock );
		if ( group == "" || model == "" ) return null;

		var item = new PicassoCosmeticItem();
		item.Path = path;
		item.Title = string.IsNullOrEmpty( clothing.Title ) ? file : clothing.Title;
		item.Shelf = _rules.ShelfOf( group );
		// Stock items' own icons mostly don't draw: the engine draws each model's thumbnail instead
		item.Icon = "thumb:" + model;
		item.Model = model;
		item.HumanModel = ModelOf( clothing.HumanAltModel, stock );
		item.HumanFemaleModel = ModelOf( clothing.HumanAltFemaleModel, stock );
		item.Joint = _rules.JointOf( group );
		item.MaterialGroup = clothing.MaterialGroup ?? "";
		return item;
	}

	static string ModelOf( string path, bool stock ) => stock ? Shipped( path ) : path ?? "";

	// The model at <paramref name="path"/> if it ships (compiled and mounted), else ""
	static string Shipped( string path ) => !string.IsNullOrEmpty( path ) && FileSystem.Mounted.FileExists( path + "_c" ) ? path : "";

	// Into its shelf (in the Dresser's order), in name order there
	void Place( PicassoCosmeticItem item )
	{
		var items = Items;
		var rank = Rank( item.Shelf );
		var at = 0;
		while ( at < items.Count && Rank( items[at].Shelf ) < rank ) at++;
		while ( at < items.Count && items[at].Shelf == item.Shelf && string.Compare( items[at].Title, item.Title, System.StringComparison.OrdinalIgnoreCase ) <= 0 ) at++;
		items.Insert( at, item );
	}

	int Rank( string shelf )
	{
		var shelves = _rules.Shelves;
		for ( int i = 0; i < shelves.Length; i++ )
			if ( shelves[i] == shelf ) return i;
		return shelves.Length;
	}

	// Into its place by name
	static void Insert( List<PicassoCosmeticItem> list, PicassoCosmeticItem item )
	{
		var at = list.Count;
		while ( at > 0 && string.Compare( list[at - 1].Title, item.Title, System.StringComparison.OrdinalIgnoreCase ) > 0 ) at--;
		list.Insert( at, item );
	}
}
