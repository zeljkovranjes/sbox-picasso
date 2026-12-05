/// <summary>
/// The Eyes part's preset gallery: Designs (the built-in ones, <see cref="PicassoEyePresets"/>) or Yours (your own,
/// <see cref="PicassoEyePresetStore"/>), a page of tiles at a time with a pager, the kind and each kind's page
/// remembered (<see cref="PicassoUiMemory"/>, "eyes/presets/…"). Each tile is a close-up still of one eyeball wearing
/// it (<see cref="PicassoLookSystem.EyeStill"/>; a disc of its iris colour until the still is ready) over its name; the
/// design your eyes wear now is picked (full strength, a line under its name). Resting on a tile tries it on your
/// character (the camera is on the eyes), leaving takes it off, a click keeps it with Undo in a toast, right-click on
/// yours removes it with Undo. Tiles are made a few a frame: reading a design's code (a traced path is thousands of
/// characters) for many tiles at once passed a script call's instruction budget (r17).
/// </summary>
public sealed class PicassoEyeDesignGrid : Sandbox.UI.Panel
{
	const float StillSeconds = 0.3f;
	// Characters of design code read into tiles a frame, at least one tile
	const int CodePerFrame = 6000;
	// Four a row, three rows
	const int PerPage = 12;
	const string KindDesigns = "designs";
	const string KindYours = "yours";
	const string KindMemory = "eyes/presets/kind";
	const string PageMemory = "eyes/presets/page/";

	PicassoLookSystem _looks;
	PicassoEyePresetStore _store = new PicassoEyePresetStore();
	PicassoSegmented _kinds;
	Sandbox.UI.Panel _grid;
	Sandbox.UI.Panel _empty;
	PicassoPager _pager;
	string _kind = KindDesigns;
	int _page;
	int _builtFor = -1;
	// The next tile to make on the page, and the one after its last (-1 when every tile is made)
	int _next = -1;
	int _end;
	List<PicassoEyePresetEntry> _mine = new List<PicassoEyePresetEntry>();
	// Per tile: its key, eyes, eyes as JSON (to find the one you wear), tile, picture panel and whether its still is in
	List<string> _keys = new List<string>();
	List<PicassoEyes> _eyes = new List<PicassoEyes>();
	List<string> _prints = new List<string>();
	List<Sandbox.UI.Panel> _tiles = new List<Sandbox.UI.Panel>();
	List<Sandbox.UI.Panel> _pictures = new List<Sandbox.UI.Panel>();
	List<bool> _stilled = new List<bool>();
	float _stillAt;
	bool _trying;
	// Your eyes as JSON when the picked mark was last set ("" your avatar's), and the look's change count then
	string _wearing = "";
	int _markedAt = -1;

	public PicassoEyeDesignGrid( PicassoLookSystem looks )
	{
		_looks = looks;
		AddClass( "picasso-eye-designs" );

		_kinds = AddChild( new PicassoSegmented() );
		_kinds.AddClass( "design-kinds" );
		_kinds.Add( KindDesigns, "Designs", "", "Eye designs that come with Picasso" );
		_kinds.Add( KindYours, "Yours", "", "Eyes you saved as presets. Right-click one to remove it" );
		System.Action<string> kind = ShowKind;
		_kinds.Changed = kind;

		_grid = AddChild<Sandbox.UI.Panel>( "design-grid" );
		_empty = AddChild<Sandbox.UI.Panel>( "picasso-empty design-empty" );
		_empty.AddChild( new Sandbox.UI.Label( "No presets yet" ) ).AddClass( "empty-title" );
		_empty.AddChild( new Sandbox.UI.Label( "Customise your eyes, then save them as a preset." ) ).AddClass( "empty-text" );
		_pager = AddChild( new PicassoPager() );
		_pager.AddClass( "design-pager" );
		System.Action<int> turn = page =>
		{
			_page = page;
			PicassoUiMemory.SetNumber( PageMemory + _kind, page );
			Build();
		};
		_pager.Changed = turn;

		var kept = PicassoUiMemory.Get( KindMemory, KindDesigns );
		_kind = kept == KindYours ? KindYours : KindDesigns;
		_kinds.Set( _kind, false );
		_page = PicassoUiMemory.GetNumber( PageMemory + _kind, 0 );
		Build();
	}

	/// <summary>Designs or Yours (remembered), at the page last seen of it.</summary>
	public void ShowKind( string kind )
	{
		_kind = kind == KindYours ? KindYours : KindDesigns;
		if ( _kinds.Value != _kind ) _kinds.Set( _kind, false );
		PicassoUiMemory.Set( KindMemory, _kind );
		_page = PicassoUiMemory.GetNumber( PageMemory + _kind, 0 );
		Build();
	}

	/// <summary>The kind shown ("designs" or "yours") and its page (from 0).</summary>
	public string Kind => _kind;
	public int Page => _page;

	// Starts the page again: its tiles are made from the next frame on (see MakeSome)
	void Build()
	{
		StopTrying();
		_builtFor = _store.Version;
		_grid.DeleteChildren( true );
		_keys.Clear();
		_eyes.Clear();
		_prints.Clear();
		_tiles.Clear();
		_pictures.Clear();
		_stilled.Clear();
		_mine.Clear();
		foreach ( var mine in _store.All() ) _mine.Add( mine );

		var count = _kind == KindYours ? _mine.Count : PicassoEyePresets.Count();
		var pages = Math.Max( 1, (count + PerPage - 1) / PerPage );
		_page = Math.Clamp( _page, 0, pages - 1 );
		_pager.Set( _page, pages );
		_pager.SetClass( "hidden", pages <= 1 );
		// Paged: every page as tall as a full one, so the column doesn't jump on the last
		_grid.SetClass( "full", pages > 1 );
		_empty.SetClass( "hidden", count > 0 );
		_wearing = Wearing();
		_markedAt = _looks.Changes;

		_looks.HoldEyeStills();
		_next = _page * PerPage;
		_end = Math.Min( count, _next + PerPage );
		if ( _next >= _end ) Done();
	}

	// The page's tiles are all made: they fade up together, and the stills nothing asked for go
	void Done()
	{
		_next = -1;
		_looks.SweepEyeStills();
		PicassoMotion.Stagger( _grid );
	}

	// A few tiles, as much code as a frame reads
	void MakeSome()
	{
		var read = 0;
		while ( _next >= 0 && (read == 0 || read < CodePerFrame) )
		{
			if ( _kind == KindDesigns )
			{
				var name = PicassoEyePresets.NameOf( _next );
				var code = PicassoEyePresets.CodeOf( _next );
				read += code.Length + 1;
				Tile( "preset:" + name, name, PicassoEyeDesigns.FromCode( code ), false );
			}
			else if ( _next < _mine.Count )
			{
				var mine = _mine[_next];
				read += (mine.Code ?? "").Length + 1;
				Tile( "mine:" + mine.Name, mine.Name, PicassoEyeDesigns.FromCode( mine.Code ), true );
			}
			_next++;
			if ( _next >= _end ) Done();
		}
	}

	void Tile( string key, string name, PicassoEyes eyes, bool mine )
	{
		if ( eyes is null ) return;
		var tile = _grid.AddChild<Sandbox.UI.Panel>( "design" );
		var picture = tile.AddChild<Sandbox.UI.Panel>( "picture" );
		// Until the still is in: a disc in the iris's colour
		var frame = new PicassoEyeFrame();
		frame.Load( eyes );
		var v = frame.Values;
		var colour = v[PicassoEyeFrame.Inner + 3] > 0f ? new Color( v[PicassoEyeFrame.Inner], v[PicassoEyeFrame.Inner + 1], v[PicassoEyeFrame.Inner + 2] ) : new Color( 0.3f, 0.22f, 0.15f );
		picture.AddChild<Sandbox.UI.Panel>( "placeholder" ).Style.BackgroundColor = colour;
		PicassoText.Clip( tile.AddChild( new Sandbox.UI.Label( name ) ) ).AddClass( "name" );
		if ( mine )
		{
			tile.Tooltip = name + ". Right-click to remove";
			tile.TooltipClass = "picasso-tooltip";
		}

		System.Action enter = () =>
		{
			_trying = true;
			_looks.TryOnEyes( eyes );
		};
		System.Action leave = () => StopTrying();
		System.Action pick = () => Apply( name, eyes );
		tile.AddEventListener( "onmouseenter", enter );
		tile.AddEventListener( "onmouseleave", leave );
		tile.AddEventListener( "onclick", pick );
		if ( mine )
		{
			System.Action menu = () => Remove( name );
			tile.AddEventListener( "onrightclick", menu );
		}

		// As your look would keep it, to tell whether you wear it
		var kept = new PicassoEyes();
		kept.CopyFrom( eyes );
		var print = Json.Serialize( kept );
		tile.SetClass( "picked", print == _wearing );
		_keys.Add( key );
		_eyes.Add( eyes );
		_prints.Add( print );
		_tiles.Add( tile );
		_pictures.Add( picture );
		_stilled.Add( false );
	}

	// Your eyes as JSON, "" while they are your avatar's
	string Wearing()
	{
		var eyes = _looks.Look.Eyes;
		return eyes is null || !eyes.IsSet() ? "" : Json.Serialize( eyes );
	}

	void StopTrying()
	{
		if ( !_trying ) return;
		_trying = false;
		_looks.TryOnEyes( null );
	}

	/// <summary>Your eyes become <paramref name="eyes"/>, with Undo in a toast that names <paramref name="name"/>.</summary>
	public void Apply( string name, PicassoEyes eyes )
	{
		StopTrying();
		Put( _looks, this, name, eyes );
	}

	/// <summary>
	/// Your eyes become <paramref name="eyes"/> (a design, a traced picture), saved, with Undo in a toast (shown from
	/// <paramref name="from"/>) that names <paramref name="name"/>.
	/// </summary>
	public static void Put( PicassoLookSystem looks, Sandbox.UI.Panel from, string name, PicassoEyes eyes )
	{
		if ( eyes is null ) return;
		var look = looks.Look;
		var before = look.Eyes is null ? "" : Json.Serialize( look.Eyes );
		look.EyesOrNew().CopyFrom( eyes );
		looks.SaveSoon();
		System.Action undo = () =>
		{
			var now = looks.Look;
			if ( before == "" ) now.Eyes = null;
			else now.EyesOrNew().CopyFrom( PicassoEyesJson.Read( before ) ?? new PicassoEyes() );
			looks.Save();
		};
		PicassoToasts.Show( from, "Eyes: " + name, "info", "Undo", undo );
	}

	void Remove( string name )
	{
		var entry = _store.Find( name );
		if ( entry is null ) return;
		var at = _store.Remove( name );
		System.Action undo = () => _store.Insert( at, entry );
		PicassoToasts.Show( this, "Removed " + name, "info", "Undo", undo );
	}

	public override void Tick()
	{
		base.Tick();
		if ( _store.Version != _builtFor ) Build();
		if ( _next >= 0 )
		{
			MakeSome();
			return;
		}
		// The picked mark follows your eyes once a change is saved (a click here, an undo, the editor, the code)
		if ( _looks.Changes != _markedAt )
		{
			_markedAt = _looks.Changes;
			_wearing = Wearing();
			for ( int i = 0; i < _tiles.Count; i++ ) _tiles[i].SetClass( "picked", _prints[i] == _wearing );
		}
		if ( RealTime.Now - _stillAt < StillSeconds ) return;
		_stillAt = RealTime.Now;
		for ( int i = 0; i < _keys.Count; i++ )
		{
			if ( _stilled[i] ) continue;
			var still = _looks.EyeStill( _keys[i], _eyes[i] );
			if ( still is null )
			{
				// A still that couldn't be made: the tile keeps its colour disc and stops asking
				if ( _looks.EyeStillFailed( _keys[i] ) ) _stilled[i] = true;
				continue;
			}
			_stilled[i] = true;
			_pictures[i].Style.SetBackgroundImage( still );
			_pictures[i].AddClass( "stilled" );
		}
	}

	public override void OnDeleted()
	{
		base.OnDeleted();
		StopTrying();
	}
}
