/// <summary>
/// What the model selector can list, by source (<see cref="PicassoModelsSource"/>): the sbox.game workshop (searched
/// 24 at a time, newest page cached), every game mounted or installable on this machine (one source each, its models
/// listed through the game's own mount browser by <see cref="PicassoModelsMountLister"/>, character folders first),
/// your recent models and your favourites. Lazy: a source loads its next chunk when the grid's scroll nears its end
/// (<see cref="More"/>). Kept by the system, so a source's entries and scroll survive closing the window.
/// </summary>
public sealed class PicassoModelsCatalog
{
	/// <summary>How many models a chunk of recents, favourites or a game's list brings.</summary>
	public const int Chunk = 24;
	/// <summary>How many results each workshop search brings a page (the Player Model Selector's CloudCount).</summary>
	public const int PageSize = 50;
	/// <summary>
	/// The workshop's searches: the Player Model Selector's three (player models, Facepunch's own humans, sbox.game's
	/// Human category), then ours for animals and birds on top. Each is paged through on its own; a load brings the next
	/// page of every search not done; your words go on every one; a package is listed once.
	/// </summary>
	static string[] Families() => new string[] {
		"type:model playermodel", "type:model org:facepunch human", "type:model category:human",
		"type:model category:animal", "type:model creature", "type:model bird" };
	// Which searches are sorted (Facepunch's isn't, as in the Player Model Selector)
	static bool Sorted( int family ) => family != 1;
	/// <summary>How long a search page is kept before it is asked again (seconds).</summary>
	const float PageSeconds = 3600f;

	// Search pages kept by query and skip: their packages, the search's total and when they were fetched
	Dictionary<string, List<Package>> _pages = new Dictionary<string, List<Package>>();
	Dictionary<string, int> _pageTotals = new Dictionary<string, int>();
	Dictionary<string, float> _pagesAt = new Dictionary<string, float>();

	/// <summary>The workshop's order: "popular", "newest" or "used" (sbox.game's sort words).</summary>
	public string Order { get; private set; } = "popular";

	/// <summary>Sorts the workshop by <paramref name="order"/>; it starts over.</summary>
	public void SetOrder( string order )
	{
		if ( order == Order ) return;
		Order = order;
		Workshop.Reset( Workshop.Search );
		DroppedByTags = 0;
		DroppedByText = 0;
		DroppedBySearch = 0;
	}

	public PicassoModelsSource Workshop { get; private set; }
	public PicassoModelsSource Recent { get; private set; }
	public PicassoModelsSource Favourites { get; private set; }
	/// <summary>Every game this machine has, as cards (their entries are the games; opening one lists its models).</summary>
	public PicassoModelsSource Mounts { get; private set; }

	/// <summary>Every source in rail order: workshop, recent, favourites, then the games.</summary>
	public List<PicassoModelsSource> Sources { get; set; } = new List<PicassoModelsSource>();

	/// <summary>The mounted (or installable) games found, by ident, in title order.</summary>
	public List<PicassoModelsSource> Games { get; set; } = new List<PicassoModelsSource>();

	/// <summary>Whether the games were looked for.</summary>
	public bool GamesFound { get; private set; }

	public PicassoModelsCatalog()
	{
		Workshop = Make( PicassoModelsSource.WorkshopId, "sbox.game workshop", PicassoIcons.Path( "model-workshop" ) );
		Recent = Make( PicassoModelsSource.RecentId, "Recent", PicassoIcons.Path( "model-recent" ) );
		Favourites = Make( PicassoModelsSource.FavouritesId, "Favourites", PicassoIcons.Path( "star-outline" ) );
		Mounts = Make( PicassoModelsSource.MountsId, "Mounts: your installed games", PicassoIcons.Path( "mounts" ) );
	}

	static PicassoModelsSource Make( string id, string title, string picture )
	{
		var source = new PicassoModelsSource();
		source.Id = id;
		source.Title = title;
		source.Picture = picture;
		return source;
	}

	/// <summary>The source with <paramref name="id"/>, or the workshop.</summary>
	public PicassoModelsSource Find( string id )
	{
		foreach ( var source in Sources )
			if ( source.Id == id ) return source;
		foreach ( var game in Games )
			if ( game.Id == id ) return game;
		return Workshop;
	}

	/// <summary>
	/// Looks for the games this machine has (installed ones the game can mount, and mounted ones), once: each becomes a
	/// source with its logo. Mounting happens when you open one.
	/// </summary>
	public void FindGames()
	{
		if ( GamesFound ) return;
		GamesFound = true;
		Games.Clear();
		_unsure.Clear();
		var seen = new List<string>();
		// Installed, not mounted yet: the game's own list of them (by its prefab tags, so all three are asked)
		foreach ( var tag in new string[] { "npc", "weapon", "item" } )
		{
			foreach ( var info in MountedPrefabs.Unmounted( tag ) )
			{
				var json = Json.Serialize( info );
				var found = Json.Deserialize<PicassoModelsMountInfo>( json );
				if ( found is null || found.Ident == "" || seen.Contains( found.Ident ) || !found.Available ) continue;
				seen.Add( found.Ident );
				AddGame( found.Ident, found.Title, found.Mounted );
			}
		}
		// Every other game the game knows that is installed here (the game's own check, ScriptedEntity.IsMountAvailable).
		// Sandbox's list above leaves out a game already mounted, and one it has seen mounted without prefabs of these
		// tags (Garry's Mod), so whether one of these is mounted can't be told: it isn't called "Not mounted" (see
		// _unsure), and the lister mounts it first, which does nothing for one already mounted; a game that isn't
		// installed isn't listed at all
		var probe = new ScriptedEntity();
		foreach ( var ident in PicassoModelsMounts.Known() )
		{
			if ( seen.Contains( ident ) ) continue;
			probe.RequiredMount = ident;
			if ( !probe.IsMountAvailable ) continue;
			var title = MountedPrefabs.GameTitle( "mount://" + ident + "/models/x.vmdl" );
			if ( title is null || title == "" ) continue;
			seen.Add( ident );
			_unsure.Add( ident );
			AddGame( ident, title, false );
		}
		Rebuild();
	}

	/// <summary>Adds a game found later (its model came from another player, or another selector put it on).</summary>
	public PicassoModelsSource AddGame( string ident, string title, bool mounted )
	{
		foreach ( var game in Games )
			if ( game.Game == ident ) return game;
		var source = new PicassoModelsSource();
		source.Id = "mount:" + ident;
		source.Game = ident;
		source.Title = title ?? ident;
		source.Picture = PicassoModelsMounts.LogoOf( ident );
		source.Mounted = mounted;
		var at = 0;
		while ( at < Games.Count && string.Compare( Games[at].Title, source.Title, StringComparison.OrdinalIgnoreCase ) < 0 ) at++;
		Games.Insert( at, source );
		Rebuild();
		return source;
	}

	/// <summary>Drops a game the lister found isn't there (not installed).</summary>
	public void DropGame( PicassoModelsSource source )
	{
		Games.Remove( source );
		Rebuild();
	}

	void Rebuild()
	{
		Sources.Clear();
		Sources.Add( Workshop );
		Sources.Add( Recent );
		Sources.Add( Favourites );
		Sources.Add( Mounts );
		Mounts.Reset( Mounts.Search );
	}

	/// <summary>Sets a source's search (a new one starts it over).</summary>
	public void Search( PicassoModelsSource source, string search )
	{
		var text = (search ?? "").Trim();
		if ( text == source.Search && (source.Entries.Count > 0 || source.Loading || source.Ended) ) return;
		source.Reset( text );
		if ( source == Workshop )
		{
			DroppedByTags = 0;
			DroppedByText = 0;
			DroppedBySearch = 0;
		}
	}

	/// <summary>
	/// Loads <paramref name="source"/>'s next chunk (nothing while one loads or at the end): a workshop page, the next
	/// listed models of a game, or your recents and favourites from <paramref name="picks"/>.
	/// </summary>
	public void More( PicassoModelsSource source, PicassoModelPicks picks )
	{
		if ( source is null || source.Ended ) return;
		if ( !source.IsMount && source.Loading ) return;
		if ( source.Id == PicassoModelsSource.MountsId )
		{
			GameCards( source );
			return;
		}
		if ( source.Id == PicassoModelsSource.RecentId || source.Id == PicassoModelsSource.FavouritesId )
		{
			Picked( source, source.Id == PicassoModelsSource.RecentId ? picks.Recent : picks.Favourites );
			return;
		}
		if ( source.IsMount )
		{
			// The lister fills Paths and Kinds as it finds bodies; entries are made from them a chunk at a time, those
			// matching the search
			var added = 0;
			while ( added < Chunk && source.Listed < source.Paths.Count )
			{
				var at = source.Listed++;
				var path = source.Paths[at];
				var entry = new PicassoModelEntry();
				entry.Source = PicassoModelChoice.Mount;
				entry.Model = path;
				entry.Title = PicassoModelEntry.TitleOf( path );
				entry.Author = source.Title;
				entry.Game = source.Game;
				entry.Thumb = "thumb:" + path;
				entry.Kind = source.Kinds is not null && at < source.Kinds.Count ? source.Kinds[at] : "";
				if ( !entry.Matches( source.Search ) ) continue;
				source.Entries.Add( entry );
				added++;
			}
			if ( added > 0 ) source.Version++;
			return;
		}
		source.Loading = true;
		source.Error = "";
		var task = WorkshopPage( source );
	}

	// Your recent models or favourites that match the search
	static void Picked( PicassoModelsSource source, List<PicassoModelEntry> list )
	{
		source.Entries.Clear();
		foreach ( var entry in list )
			if ( entry.Matches( source.Search ) ) source.Entries.Add( entry );
		source.Total = source.Entries.Count;
		source.Ended = true;
		source.Version++;
	}

	/// <summary>A game card's kind of entry: <see cref="PicassoModelEntry.Source"/> of the Mounts grid's cards.</summary>
	public const string GameCard = "game";
	public const string NotMounted = "Not mounted";
	const string Installed = "Installed";

	// Games found installed whose mounting can't be told (see FindGames)
	List<string> _unsure = new List<string>();

	// The games as cards: logo, name, and how many bodies were found in them (kept on this machine)
	void GameCards( PicassoModelsSource source )
	{
		source.Entries.Clear();
		var kept = PicassoModelsMountLister.Kept();
		foreach ( var game in Games )
		{
			var entry = new PicassoModelEntry();
			entry.Source = GameCard;
			entry.Game = game.Game;
			entry.Title = game.Title;
			// The store's header art, whole (the card fits it): the transparent logo was cropped, or black on black
			var header = PicassoModelsMounts.HeaderOf( game.Game );
			entry.Thumb = header != "" ? header : game.Picture;
			var count = Math.Max( game.Paths.Count, kept.BodiesOf( game.Game ) );
			var known = count > 0 ? count + (count == 1 ? " model" : " models") : "Mounted";
			entry.Author = game.Mounted ? known : !_unsure.Contains( game.Game ) ? NotMounted : count > 0 ? known : Installed;
			if ( entry.Matches( source.Search ) ) source.Entries.Add( entry );
		}
		source.Total = source.Entries.Count;
		source.Ended = true;
		source.Version++;
	}

	/// <summary>The game source of a game card (null for none).</summary>
	public PicassoModelsSource GameOf( PicassoModelEntry card )
	{
		if ( card is null || card.Source != GameCard ) return null;
		foreach ( var game in Games )
			if ( game.Game == card.Game ) return game;
		return null;
	}

	/// <summary>Your recents and favourites again (after a pick or a favourite).</summary>
	public void Refresh( PicassoModelPicks picks )
	{
		Picked( Recent, picks.Recent );
		Picked( Favourites, picks.Favourites );
	}

	// The Player Model Selector's paging: the next page (50) of every search not done, one search after another; results
	// de-duplicated by package, parts left out by their tags, and what sbox.game says has too few bones or (for humans)
	// is too small. Ended once every search has given all it has.
	async Task WorkshopPage( PicassoModelsSource source )
	{
		var families = Families();
		while ( source.Skips.Count < families.Length )
		{
			source.Skips.Add( 0 );
			source.Totals.Add( -1 );
		}
		var search = source.Search;
		var version = source.Version;
		var answered = false;
		for ( int at = 0; at < families.Length; at++ )
		{
			if ( source.Totals[at] >= 0 && source.Skips[at] >= source.Totals[at] ) continue;
			var skip = source.Skips[at];
			var query = families[at] + (search == "" ? "" : " " + search) + (Sorted( at ) ? " sort:" + Order : "");
			var key = query + "|" + skip;
			if ( !_pages.ContainsKey( key ) || RealTime.Now - _pagesAt[key] > PageSeconds )
			{
				var result = await Package.FindAsync( query, PageSize, skip );
				// A new search or order started meanwhile: these pages are for the old one
				if ( source.Search != search || source.Version != version )
				{
					source.Loading = false;
					return;
				}
				if ( result is null ) continue;
				_pages[key] = result.Packages is null ? new List<Package>() : new List<Package>( result.Packages );
				_pageTotals[key] = result.TotalCount;
				_pagesAt[key] = RealTime.Now;
			}
			answered = true;
			var packages = _pages[key];
			foreach ( var package in packages ) Add( source, package );
			source.Skips[at] = skip + PageSize;
			source.Totals[at] = packages.Count < PageSize ? source.Skips[at] : _pageTotals[key];
		}
		source.Loading = false;
		if ( !answered ) source.Error = "sbox.game didn't answer";
		// The count to show: what is listed plus what the searches still hold (an upper bound: they overlap)
		var asked = true;
		var left = 0;
		for ( int i = 0; i < source.Totals.Count; i++ )
		{
			if ( source.Totals[i] < 0 ) asked = false;
			else left += Math.Max( source.Totals[i] - source.Skips[i], 0 );
		}
		if ( asked && left == 0 ) source.Ended = true;
		source.Total = asked ? source.Entries.Count + left : -1;
		source.Version++;
	}

	void Add( PicassoModelsSource source, Package package )
	{
		if ( package is null || package.TypeName != "model" || !PicassoModelChoice.IsPackageIdent( package.FullIdent ) ) return;
		var ident = package.FullIdent.ToLowerInvariant();
		if ( source.Idents.Contains( ident ) ) return;
		source.Idents.Add( ident );
		var entry = new PicassoModelEntry();
		entry.Source = PicassoModelChoice.Workshop;
		entry.Ident = ident;
		entry.Title = PicassoModelsMounts.Tidy( package.Title, package.FullIdent );
		entry.Author = package.Org is not null ? package.Org.Title ?? "" : "";
		entry.Thumb = package.Thumb ?? "";
		entry.Tags = package.Tags is null ? "" : string.Join( ",", package.Tags );
		// sbox.game matches any of the words (a "house" search brings every player model): yours must all be in it
		if ( !entry.Matches( source.Search ) )
		{
			DroppedBySearch++;
			return;
		}
		// The Player Model Selector's discard rules plus the owner's: tags, then words in the title, ident and summary,
		// all in the search result. Its metadata (bones, size) isn't: that is the quick check's, before the card may show
		if ( PicassoModelsBodyFilter.TagReason( package.Tags ) != "" )
		{
			DroppedByTags++;
			return;
		}
		if ( PicassoModelsBodyFilter.TextReason( package.Title, package.FullIdent, package.Summary ) != "" )
		{
			DroppedByText++;
			return;
		}
		source.Entries.Add( entry );
	}

	/// <summary>
	/// Workshop packages of the current search dropped before they became cards: not matching your words, by their tags,
	/// and by words in their title, ident or summary (probes, the counts). The quick check's drops are counted by the window.
	/// </summary>
	public int DroppedBySearch { get; private set; }
	public int DroppedByTags { get; private set; }
	public int DroppedByText { get; private set; }

	// Packages being asked about (the quick check) with when each was asked, and what was found for each. No
	// initializers: the system (and its catalog) outlives a hotload, and a new field's initializer fails to upgrade
	// ("Unable to upgrade delegate methods"), so they are made on first use (Asks, Whys)
	Dictionary<string, float> _asks;
	Dictionary<string, string> _whys;

	Dictionary<string, float> Asks()
	{
		if ( _asks is null ) _asks = new Dictionary<string, float>();
		return _asks;
	}

	Dictionary<string, string> Whys()
	{
		if ( _whys is null ) _whys = new Dictionary<string, string>();
		return _whys;
	}
	/// <summary>How many quick checks run at once (the Player Model Selector's QuickChecksAtOnce).</summary>
	public const int QuickAtOnce = 6;
	/// <summary>How long an ask may take before the package counts as unanswered (seconds; a failed fetch never ends).</summary>
	const float QuickSeconds = 20f;
	/// <summary>The quick check's answer for a package whose metadata doesn't say: only the full check may show it.</summary>
	public const string NeedsFullCheck = "?";
	/// <summary>Why a package sbox.game didn't answer for isn't shown.</summary>
	public const string Unanswered = "sbox.game didn't say what it is";

	/// <summary>
	/// The quick check of a workshop entry, before its card may show and before any download: its tags, the words of its
	/// title, ident and summary, and what sbox.game's metadata says of its bones and size. Null while unknown (asked in
	/// the background, six at a time), "" when it may be a body, <see cref="NeedsFullCheck"/> when the metadata doesn't
	/// say (hidden until the full check passes), else why not.
	/// </summary>
	public string QuickCheck( PicassoModelEntry entry )
	{
		var ident = entry.Ident ?? "";
		if ( ident == "" ) return Unanswered;
		var whys = Whys();
		var asks = Asks();
		if ( whys.ContainsKey( ident ) ) return whys[ident];
		if ( asks.ContainsKey( ident ) )
		{
			if ( RealTime.Now - asks[ident] < QuickSeconds ) return null;
			asks.Remove( ident );
			whys[ident] = Unanswered;
			return Unanswered;
		}
		if ( asks.Count >= QuickAtOnce ) return null;
		asks[ident] = RealTime.Now;
		var task = Ask( ident );
		return null;
	}

	/// <summary>Which rule a quick-check answer is: "tag", "text", "metadata", "unknown" (unanswered or no metadata) or "" (passed or not asked yet).</summary>
	public static string RuleOf( string why )
	{
		if ( why is null || why == "" ) return "";
		if ( why == NeedsFullCheck || why == Unanswered ) return "unknown";
		if ( why.StartsWith( "Tagged" ) ) return "tag";
		if ( why.StartsWith( "Its " ) ) return "text";
		return "metadata";
	}

	// Fetches the package (search results carry no metadata) and keeps the verdict. Script tasks give no results, so
	// the answer goes in Whys (a fetch that throws never gets here: QuickCheck gives up on it after QuickSeconds)
	async Task Ask( string ident )
	{
		var package = await Package.FetchAsync( ident, false );
		var asks = Asks();
		if ( !asks.ContainsKey( ident ) ) return;
		asks.Remove( ident );
		// Whatever happens reading it, the package gets an answer (else it would be asked again and again)
		var why = Unanswered;
		try
		{
			if ( package is not null && package.TypeName == "model" ) why = Quick( package );
		}
		catch ( Exception )
		{
			why = Unanswered;
		}
		Whys()[ident] = why;
	}

	static string Quick( Package package )
	{
		var why = PicassoModelsBodyFilter.TagReason( package.Tags );
		if ( why == "" ) why = PicassoModelsBodyFilter.TextReason( package.Title, package.FullIdent, package.Summary );
		if ( why != "" ) return why;
		if ( !(package.Metadata is Package.ModelMetaData model) ) return NeedsFullCheck;
		// Breen hands an int? over as the int itself or null: HasValue, Value and ?? on it fail; a type pattern reads it
		var bones = -1;
		var count = model.Bones;
		if ( count is int known ) bones = known;
		var size = model.BoundsMax - model.BoundsMin;
		var largest = MathF.Max( size.x, MathF.Max( size.y, size.z ) );
		if ( !PicassoModelsBodyFilter.MetadataKnown( bones, largest ) ) return NeedsFullCheck;
		return PicassoModelsBodyFilter.MetadataReason( bones, largest, PicassoModelsBodyFilter.SaysCreature( package.Tags, package.Title, package.FullIdent ) );
	}
}
