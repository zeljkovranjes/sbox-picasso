/// <summary>
/// Finds a mounted game's bodies, the Player Model Selector's way (<c>MountModels</c>) on a frame budget. Scripts can't
/// reach the engine's mount directory, so the game's models are listed through the Sandbox game's own mount browser
/// (its spawn menu's <c>MountContent</c>): an off-screen browser panel inside the window whose icons (their idents are
/// the models' <c>mount://</c> paths) are read and scrolled on. Its icons are <c>display: none</c>, so no thumbnail is
/// rendered. A game not mounted yet is mounted first, the game's way (a <c>MountPrefabSpawner</c>). Then:
/// 1. **Owners**: a game's mount lists its base game's files as its own (CS:S's and Garry's Mod's list all of HL2's), so
///    the games that own part of its files (<see cref="PicassoModelsMountOwners.Before"/>, the installed ones) are
///    listed too, and their paths are left to them.
/// 2. **Paths** (free): the game's engine is found (<see cref="PicassoModelsAssetConventions.Detect"/>: by ident, else
///    by layout) and each path ranked by that engine's conventions and the generic ones: character folders first,
///    character names next, the rest last; prop, weapon, effect and map folders and view-model names skipped outright.
/// 3. **Bones** (one model at a time): the model is loaded (a mount loads on the main thread, 15 to 300 ms each, which
///    no script can avoid) and read by <see cref="PicassoModelsReader"/>: the armature classifier (a whole humanoid set,
///    limb or wing chains), 15 bones and a body's size. Reads wait while you use the menu (<see cref="Hold"/>: the mouse
///    moved, a key, a scroll, cards coming in, a body changing) and come at most one every <see cref="ReadEveryFrames"/>
///    frames, then pause as long as the last one took. Bodies go into the source's <see cref="PicassoModelsSource.Paths"/>
///    and <see cref="PicassoModelsSource.Kinds"/> as they are found.
/// 4. The full wear check is the system's, when a model is picked.
/// Each game's scan (<see cref="PicassoModelsMountScan"/>) is kept on this machine (picasso/models-mounts.json) by
/// the game's and its owners' model counts, so the second time is instant and an interrupted scan goes on where it
/// stopped. With <see cref="Bodies"/> false (the pose-prop browser) it lists every model matching the source's search.
/// </summary>
public sealed class PicassoModelsMountLister : Sandbox.UI.Panel
{
	public const string CachePath = "picasso/models-mounts.json";
	/// <summary>The browser's size: 10 × 8 icons of 123px.</summary>
	const float ViewWidth = 1230f;
	const float ViewHeight = 984f;
	/// <summary>The most models the pose-prop browser lists.</summary>
	public const int MostAll = 2400;
	// Frames to wait for the browser after a new filter, before taking an empty one as empty
	const int SettleFrames = 2;
	const int EmptyFrames = 20;
	// Paths ranked a frame
	const int RankPerFrame = 250;
	// How long the scan's progress may wait before it is written (seconds)
	const float SaveSeconds = 3f;
	/// <summary>Frames at least between two reads.</summary>
	public const int ReadEveryFrames = 4;
	/// <summary>How long after you last used the menu a read may come (seconds).</summary>
	public const float IdleSeconds = 0.4f;
	// Frame times kept for the scan's report, one bucket per millisecond
	const int FrameBuckets = 1024;
	// Times a browser is gone through again for items it didn't show
	const int MostPasses = 3;

	PicassoModelsSource _source;
	MountContent _content;
	VirtualGrid _grid;
	MountPrefabSpawner _mounting;
	int _wait;
	int _empty;
	int _passes;
	bool _sized;
	float _lastOffset;
	HashSet<string> _seen = new HashSet<string>();

	// The pose-prop browser's list: its search as the browser's filter
	bool _filtered;

	// The body scan: its phase ("ownercount", "count", "ownerlist", "list", "rank", "read"), what was listed, ranked into
	// three queues, and read
	string _phase = "";
	float _phaseAt;
	PicassoModelsMountScans _scans;
	PicassoModelsMountScan _scan;
	PicassoModelsEngineConventions _row;
	// The generic rules every path is ranked by (with _row's own), made once
	PicassoModelsEngineConventions _generic = PicassoModelsAssetConventions.GenericRow();
	List<string> _listed = new List<string>();
	int _ranked;
	List<string> _queue = new List<string>();
	List<string> _names = new List<string>();
	List<string> _rest = new List<string>();
	int _next;
	HashSet<string> _done = new HashSet<string>();
	float _readAt;
	float _savedAt;
	bool _dirty;

	// The owners (the games before it that are installed here), the one being browsed, their model count and their
	// paths (inside the game, lower case). No initializers: made on first use (hot-reloaded panels keep old fields)
	List<PicassoModelsSource> _owners;
	int _ownerAt;
	int _ownerModels;
	HashSet<string> _owned;
	string _browsing;

	// Reads wait while the menu is used, and come every few frames; frame times while reading, for the report
	float _heldUntil;
	Vector2 _mouseAt;
	int _sinceRead;
	int[] _frames;
	float _frameAt;

	public PicassoModelsMountLister()
	{
		AddClass( "models-lister" );
		// Laid out and ticking (a hidden panel's children don't tick, so the browser would never build), but off screen;
		// its icons are hidden, so they never ask for thumbnails
		Style.Set( "position", "absolute" );
		Style.Set( "left", "-20000px" );
		Style.Set( "top", "0px" );
		Style.Set( "width", ViewWidth + "px" );
		Style.Set( "height", ViewHeight + "px" );
		Style.Set( "pointer-events", "none" );
		StyleSheet.Parse( ".models-lister spawnmenuicon { display: none; }" );
	}

	/// <summary>
	/// Only models that are bodies (the default: the scan), or every model matching the search (false: the pose-prop
	/// browser, which never reads or writes the kept scans).
	/// </summary>
	public bool Bodies { get; set; } = true;

	/// <summary>The source being listed (null: none).</summary>
	public PicassoModelsSource Source => _source;

	/// <summary>Whether it is busy with <paramref name="source"/>.</summary>
	public bool Busy( PicassoModelsSource source ) => _source is not null && source is not null && _source.Id == source.Id;

	/// <summary>The scan of the game being scanned or last scanned, for the report and the probes (null: none yet).</summary>
	public PicassoModelsMountScan Scan => _scan;

	/// <summary>The menu is being used: the next read waits until it has been left alone for <see cref="IdleSeconds"/>.</summary>
	public void Hold()
	{
		_heldUntil = RealTime.Now + IdleSeconds;
	}

	/// <summary>
	/// The installed games that own part of the next listed game's files (<see cref="PicassoModelsMountOwners.Before"/>;
	/// null or empty: none), set before <see cref="List"/>.
	/// </summary>
	public List<PicassoModelsSource> Owners { get; set; }

	/// <summary>
	/// Lists <paramref name="source"/> (a mounted game): its bodies (a scan already running for it goes on; a search only
	/// filters what is found), or for the pose-prop browser every model matching its search.
	/// </summary>
	public void List( PicassoModelsSource source )
	{
		if ( source is null || !source.IsMount ) return;
		if ( Bodies && Busy( source ) ) return;
		Stop();
		_source = source;
		_source.Loading = true;
		_source.Paths.Clear();
		_source.Kinds = new List<string>();
		_source.Listed = 0;
		_seen.Clear();
		_filtered = !Bodies;
		_owners = Owners is null || !Bodies ? new List<PicassoModelsSource>() : Owners;
		_ownerAt = 0;
		_ownerModels = 0;
		_owned = new HashSet<string>();
		_phase = !Bodies ? "list" : _owners.Count > 0 ? "ownercount" : "count";
		_phaseAt = RealTime.Now;
		_listed.Clear();
		_ranked = 0;
		_queue.Clear();
		_names.Clear();
		_rest.Clear();
		_next = 0;
		_done.Clear();
		_readAt = 0f;
		_sinceRead = 0;
		_frameAt = 0f;
		_scan = null;
	}

	/// <summary>Stops (the window closed, or another source was opened); a scan's progress is kept.</summary>
	public void Stop()
	{
		CloseBrowser();
		_mounting = null;
		if ( _phase == "read" )
		{
			ReportFrames();
			_dirty = true;
		}
		if ( _dirty ) Save();
		if ( _source is not null ) _source.Loading = false;
		_source = null;
		_phase = "";
	}

	void CloseBrowser()
	{
		if ( _content is not null && _content.IsValid() ) _content.Delete( true );
		_content = null;
		_grid = null;
		_browsing = null;
	}

	bool OwnerPhase => _phase == "ownercount" || _phase == "ownerlist";

	public override void Tick()
	{
		base.Tick();
		if ( _source is null ) return;

		// The mouse moving over the screen is the menu being used
		var mouse = Mouse.Position;
		if ( mouse != _mouseAt )
		{
			_mouseAt = mouse;
			Hold();
		}

		if ( _mounting is not null )
		{
			var loading = _mounting.Loading;
			if ( loading is not null && !loading.IsCompleted ) return;
			_mounting = null;
			if ( OwnerPhase ) _owners[_ownerAt].Mounted = true;
			else _source.Mounted = true;
		}

		if ( _phase == "rank" )
		{
			Rank();
			return;
		}
		if ( _phase == "read" )
		{
			ReadNext();
			return;
		}

		var owner = OwnerPhase ? _owners[_ownerAt] : null;
		var game = owner is not null ? owner.Game : _source.Game;
		if ( _content is null || !_content.IsValid() || _browsing != game )
		{
			CloseBrowser();
			// Mounted the game's way first (nothing happens for a game already mounted)
			var mounted = owner is not null ? owner.Mounted : _source.Mounted;
			if ( !mounted )
			{
				_mounting = new MountPrefabSpawner( "mount://" + game + "/picasso_mount.prefab" );
				return;
			}
			_browsing = game;
			_seen.Clear();
			_content = AddChild( new MountContent() );
			_content.Ident = game;
			_content.Filter = _filtered ? _source.Search : "";
			_content.Style.Set( "width", ViewWidth + "px" );
			_content.Style.Set( "height", ViewHeight + "px" );
			_content.StateHasChanged();
			_wait = SettleFrames;
			_empty = 0;
			_passes = 0;
			_sized = false;
			_lastOffset = -1f;
			return;
		}
		if ( _wait > 0 )
		{
			_wait--;
			return;
		}

		_grid = FindGrid();
		if ( _grid is null )
		{
			// The browser shows its empty state (nothing matches, or the game isn't there) instead of a grid
			if ( ++_empty < EmptyFrames ) return;
			if ( owner is not null )
			{
				NextOwner();
				return;
			}
			Finish( _filtered ? "" : "Nothing to list: the game isn't installed" );
			return;
		}
		// Outside the spawn menu its stylesheet isn't there and the grid lays out 0 wide: degenerate rows, scrolled through
		// it showed 53 to 60% of a game (2026-11-28, CS:S's own player models among the missing). Sized here, the grid is
		// 10 icons a row and every row comes into view as it scrolls
		if ( !_sized )
		{
			_sized = true;
			_grid.Style.Set( "width", ViewWidth + "px" );
			_grid.Style.Set( "height", ViewHeight + "px" );
			_grid.Style.Set( "flex-shrink", "0" );
			_wait = SettleFrames;
			return;
		}

		if ( _phase == "ownercount" )
		{
			_ownerModels += _grid.ItemCount;
			NextOwner();
			return;
		}
		if ( _phase == "count" )
		{
			Count( _grid.ItemCount );
			return;
		}

		// Half a view a step (the smaller of its height in pixels and in panel units, whichever the offset counts in), two
		// frames to lay out (the grid builds only the rows in view), until every item was seen or the grid stops moving:
		// its ScrollSize is the furthest offset, so stopping a view short of it (as before) missed the last rows. Items
		// still not seen send it round again from the top
		ReadIcons();
		var total = _grid.ItemCount;
		var all = _seen.Count >= total;
		var offset = _grid.ScrollOffset.y;
		var moved = offset > _lastOffset + 0.5f;
		_lastOffset = offset;
		var rect = _grid.Box.Rect.Height;
		var step = MathF.Min( rect, rect / MathF.Max( _grid.ScaleToScreen, 0.01f ) ) * 0.5f;
		if ( step < 1f ) step = ViewHeight * 0.5f;
		var capped = _filtered && _seen.Count >= MostAll;
		if ( !all && moved && !capped )
		{
			_grid.ScrollOffset = new Vector2( 0f, offset + step );
			_wait = 2;
			return;
		}
		if ( !all && _passes < MostPasses && !capped )
		{
			_passes++;
			_lastOffset = -1f;
			_grid.ScrollOffset = new Vector2( 0f, 0f );
			_wait = 2;
			return;
		}
		if ( _filtered )
		{
			Finish( "" );
			return;
		}
		if ( owner is not null )
		{
			NextOwner();
			return;
		}
		// Every path is in: the engine by its layout, then each path ranked a few hundred a frame
		CloseBrowser();
		_scan.ListSeconds = RealTime.Now - _phaseAt;
		_scan.Seen = _listed.Count;
		_row = PicassoModelsAssetConventions.Detect( _source.Game, _listed );
		_scan.Engine = _row.Engine;
		_phase = "rank";
		_phaseAt = RealTime.Now;
	}

	// The next owner to count or list; after the last, the game itself
	void NextOwner()
	{
		CloseBrowser();
		_ownerAt++;
		if ( _ownerAt < _owners.Count ) return;
		_ownerAt = 0;
		_phase = _phase == "ownercount" ? "count" : "list";
	}

	// The whole game's model count and its owners' are its signature: a kept scan for those counts is used as it is, or
	// goes on
	void Count( int total )
	{
		_scan = Scans().For( _source.Game, total, _ownerModels );
		foreach ( var body in _scan.Bodies )
		{
			var path = PicassoModelsMountScan.PathOf( body );
			_done.Add( path );
			Deliver( path, PicassoModelsMountScan.KindOf( body ) );
		}
		foreach ( var path in _scan.Rejected ) _done.Add( path );
		if ( _scan.Complete )
		{
			Finish( "" );
			return;
		}
		_scan.Seen = 0;
		_scan.Inherited = 0;
		_scan.Skipped = 0;
		// The game's browser lists on; it closes only when the owners are listed first
		if ( _owners.Count > 0 ) CloseBrowser();
		_phase = _owners.Count > 0 ? "ownerlist" : "list";
		_phaseAt = RealTime.Now;
	}

	VirtualGrid FindGrid()
	{
		foreach ( var d in _content.Descendants )
			if ( d is VirtualGrid g ) return g;
		return null;
	}

	// The icons laid out now: each one's ident is "mount:" + the model's path
	void ReadIcons()
	{
		var added = false;
		var owners = OwnerPhase;
		foreach ( var d in _content.Descendants )
		{
			var icon = d as SpawnMenuIcon;
			if ( icon is null ) continue;
			var ident = icon.Ident ?? "";
			var path = ident.StartsWith( "mount:" ) ? ident.Substring( 6 ) : ident;
			if ( !PicassoModelChoice.IsMountPath( path ) || !_seen.Add( path ) ) continue;
			if ( owners ) _owned.Add( PicassoModelsMountOwners.Inside( path ) );
			else if ( _filtered )
			{
				_source.Paths.Add( path );
				added = true;
			}
			else _listed.Add( path );
		}
		if ( added ) _source.Version++;
	}

	// Stage 1: a few hundred paths a frame into the three queues (character folders, character names, the rest); paths
	// an owner has are its, never this game's
	void Rank()
	{
		var end = Math.Min( _ranked + RankPerFrame, _listed.Count );
		for ( ; _ranked < end; _ranked++ )
		{
			var path = _listed[_ranked];
			if ( _owned.Count > 0 && _owned.Contains( PicassoModelsMountOwners.Inside( path ) ) )
			{
				_scan.Inherited++;
				continue;
			}
			var rank = PicassoModelsMounts.MayBeBody( path ) ? PicassoModelsAssetConventions.Rank( _generic, _row, path ) : PicassoModelsAssetConventions.Skipped;
			if ( rank == PicassoModelsAssetConventions.Skipped ) _scan.Skipped++;
			else if ( _done.Contains( path ) ) continue;
			else if ( rank == PicassoModelsAssetConventions.CharacterFolder ) _queue.Add( path );
			else if ( rank == PicassoModelsAssetConventions.CharacterName ) _names.Add( path );
			else _rest.Add( path );
		}
		if ( _ranked < _listed.Count ) return;
		_queue.AddRange( _names );
		_queue.AddRange( _rest );
		_names.Clear();
		_rest.Clear();
		_listed.Clear();
		_owned.Clear();
		_next = 0;
		_phase = "read";
		_phaseAt = RealTime.Now;
		// The frames are this sitting's (a scan that goes on starts its report again)
		if ( _frames is null ) _frames = new int[FrameBuckets];
		for ( int i = 0; i < FrameBuckets; i++ ) _frames[i] = 0;
		_frameAt = 0f;
		_scan.Frames = 0;
		_scan.FrameP99Ms = 0f;
		_scan.FrameWorstMs = 0f;
		_scan.HeldFrames = 0;
	}

	// Stage 2: one model at a time, while the menu is left alone, at most one every ReadEveryFrames frames, then a pause
	// as long as it took
	void ReadNext()
	{
		var now = RealTime.Now;
		CountFrame( now );
		_sinceRead++;
		if ( _next >= _queue.Count )
		{
			_scan.Complete = true;
			Finish( "" );
			return;
		}
		if ( now < _readAt || _sinceRead < ReadEveryFrames ) return;
		if ( now < _heldUntil )
		{
			_scan.HeldFrames++;
			return;
		}
		var path = _queue[_next++];
		var started = RealTime.Now;
		// A mount loads on the main thread: the task is done when the call returns
		var task = Read( path );
		var took = RealTime.Now - started;
		_sinceRead = 0;
		_scan.ReadSeconds += took;
		_scan.WorstReadMs = MathF.Max( _scan.WorstReadMs, took * 1000f );
		_readAt = RealTime.Now + took;
		if ( _dirty && RealTime.Now - _savedAt > SaveSeconds ) Save();
	}

	// One frame's time into the report's buckets (no allocation)
	void CountFrame( float now )
	{
		if ( _frameAt > 0f && _frames is not null )
		{
			var ms = (now - _frameAt) * 1000f;
			_frames[Math.Min( Math.Max( (int)ms, 0 ), FrameBuckets - 1 )]++;
			_scan.Frames++;
			_scan.FrameWorstMs = MathF.Max( _scan.FrameWorstMs, ms );
		}
		_frameAt = now;
	}

	// The 99th-percentile frame time from the buckets
	void ReportFrames()
	{
		if ( _scan is null || _frames is null || _scan.Frames <= 0 ) return;
		var within = (int)MathF.Ceiling( _scan.Frames * 0.99f );
		var counted = 0;
		for ( int ms = 0; ms < FrameBuckets; ms++ )
		{
			counted += _frames[ms];
			if ( counted < within ) continue;
			_scan.FrameP99Ms = ms + 1;
			return;
		}
	}

	async Task Read( string path )
	{
		var source = _source;
		var scan = _scan;
		var model = await Model.LoadAsync( path );
		var kind = "NotBody";
		if ( model is not null && !model.IsError ) kind = PicassoArmature.NameOf( PicassoModelsReader.Read( model ).Kind );
		scan.Keep( path, kind );
		_dirty = true;
		if ( source == _source && kind != "NotBody" ) Deliver( path, kind );
	}

	void Deliver( string path, string kind )
	{
		_source.Paths.Add( path );
		if ( _source.Kinds is null ) _source.Kinds = new List<string>();
		_source.Kinds.Add( kind );
		_source.Version++;
	}

	void Finish( string error )
	{
		var source = _source;
		// Every model the game listed belongs to a game before it: its own files aren't here
		if ( error == "" && _scan is not null && _scan.Bodies.Count == 0 && _scan.Seen > 0 && _scan.Inherited >= _scan.Seen ) error = OnlyOwners();
		Stop();
		if ( source is null ) return;
		source.Error = error;
		source.Total = source.Paths.Count;
		source.Version++;
	}

	string OnlyOwners()
	{
		var titles = new List<string>();
		foreach ( var owner in _owners ) titles.Add( owner.Title );
		return PicassoModelsMountOwners.OnlyOwners( _source.Title, titles );
	}

	// ------------------------------------------------------------------ the kept scans

	void Save()
	{
		_dirty = false;
		_savedAt = RealTime.Now;
		FileSystem.Data.CreateDirectory( "picasso" );
		FileSystem.Data.WriteAllText( CachePath, Json.Serialize( Scans() ) );
	}

	PicassoModelsMountScans Scans()
	{
		if ( _scans is null ) _scans = Kept();
		return _scans;
	}

	/// <summary>The scans kept on this machine (empty when there are none or the file is unreadable).</summary>
	public static PicassoModelsMountScans Kept()
	{
		PicassoModelsMountScans scans = null;
		if ( FileSystem.Data.FileExists( CachePath ) )
		{
			try
			{
				scans = Json.Deserialize<PicassoModelsMountScans>( FileSystem.Data.ReadAllText( CachePath ) );
			}
			catch ( Exception )
			{
				scans = null;
			}
		}
		if ( scans is null ) scans = new PicassoModelsMountScans();
		scans.Tidy();
		return scans;
	}
}
