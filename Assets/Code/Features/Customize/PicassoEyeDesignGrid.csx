/// <summary>
/// The Eyes panel's Designs: a tile per built-in design (<see cref="PicassoEyePresets"/>) and per preset of your own
/// (<see cref="PicassoEyePresetStore"/>), each a close-up still of one eyeball wearing it (<see cref="PicassoLookSystem.EyeStill"/>;
/// a disc of its iris colour until the still is ready). Resting on a tile tries it on your character (the camera is on
/// the eyes), leaving takes it off, a click keeps it with Undo in a toast, right-click on yours removes it with Undo.
/// <see cref="SaveMine"/> keeps your eyes as a new preset; <see cref="Apply"/> puts any eyes on (a traced picture).
/// Tiles are made a few a frame: reading a design's code (a traced path is thousands of characters) for every tile at
/// once passed a script call's instruction budget (r17).
/// </summary>
public sealed class PicassoEyeDesignGrid : Sandbox.UI.Panel
{
	const float StillSeconds = 0.3f;
	// Characters of design code read into tiles a frame, at least one tile
	const int CodePerFrame = 6000;

	PicassoLookSystem _looks;
	PicassoEyePresetStore _store = new PicassoEyePresetStore();
	int _builtFor = -1;
	// The next tile to make: built-in designs first, then yours (-1 when every tile is made)
	int _next = -1;
	List<PicassoEyePresetEntry> _mine = new List<PicassoEyePresetEntry>();
	// Per tile: its key, eyes, picture panel and whether its still is in
	List<string> _keys = new List<string>();
	List<PicassoEyes> _eyes = new List<PicassoEyes>();
	List<Sandbox.UI.Panel> _pictures = new List<Sandbox.UI.Panel>();
	List<bool> _stilled = new List<bool>();
	float _stillAt;
	bool _trying;

	public PicassoEyeDesignGrid( PicassoLookSystem looks )
	{
		_looks = looks;
		AddClass( "picasso-eye-designs" );
		Build();
	}

	// Starts again: the tiles are made from the next frame on (see MakeSome)
	void Build()
	{
		_builtFor = _store.Version;
		DeleteChildren( true );
		_keys.Clear();
		_eyes.Clear();
		_pictures.Clear();
		_stilled.Clear();
		_mine.Clear();
		foreach ( var mine in _store.All() ) _mine.Add( mine );
		_looks.HoldEyeStills();
		_next = 0;
	}

	// A few tiles, as much code as a frame reads; the unused stills go once the last is made
	void MakeSome()
	{
		var read = 0;
		var presets = PicassoEyePresets.Count();
		while ( _next >= 0 && (read == 0 || read < CodePerFrame) )
		{
			if ( _next < presets )
			{
				var name = PicassoEyePresets.NameOf( _next );
				var code = PicassoEyePresets.CodeOf( _next );
				read += code.Length + 1;
				Tile( "preset:" + name, name, PicassoEyeDesigns.FromCode( code ), false );
			}
			else if ( _next - presets < _mine.Count )
			{
				var mine = _mine[_next - presets];
				read += (mine.Code ?? "").Length + 1;
				Tile( "mine:" + mine.Name, mine.Name, PicassoEyeDesigns.FromCode( mine.Code ), true );
			}
			_next++;
			if ( _next >= presets + _mine.Count )
			{
				_next = -1;
				_looks.SweepEyeStills();
			}
		}
	}

	void Tile( string key, string name, PicassoEyes eyes, bool mine )
	{
		if ( eyes is null ) return;
		var tile = AddChild<Sandbox.UI.Panel>( "design" );
		var picture = tile.AddChild<Sandbox.UI.Panel>( "picture" );
		// Until the still is in: a disc in the iris's colour
		var frame = new PicassoEyeFrame();
		frame.Load( eyes );
		var v = frame.Values;
		var colour = v[PicassoEyeFrame.Inner + 3] > 0f ? new Color( v[PicassoEyeFrame.Inner], v[PicassoEyeFrame.Inner + 1], v[PicassoEyeFrame.Inner + 2] ) : new Color( 0.3f, 0.22f, 0.15f );
		picture.AddChild<Sandbox.UI.Panel>( "placeholder" ).Style.BackgroundColor = colour;
		PicassoText.Clip( tile.AddChild( new Sandbox.UI.Label( name ) ) ).AddClass( "name" );
		tile.Tooltip = mine ? name + ". Right-click to remove" : name;
		tile.TooltipClass = "picasso-tooltip";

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
		_keys.Add( key );
		_eyes.Add( eyes );
		_pictures.Add( picture );
		_stilled.Add( false );
	}

	void StopTrying()
	{
		if ( !_trying ) return;
		_trying = false;
		_looks.TryOnEyes( null );
	}

	/// <summary>
	/// Your eyes become <paramref name="eyes"/> (a design, a traced picture), saved, with Undo in a toast that names
	/// <paramref name="name"/>.
	/// </summary>
	public void Apply( string name, PicassoEyes eyes )
	{
		if ( eyes is null ) return;
		StopTrying();
		var look = _looks.Look;
		var before = look.Eyes is null ? "" : Json.Serialize( look.Eyes );
		look.EyesOrNew().CopyFrom( eyes );
		_looks.SaveSoon();
		System.Action undo = () =>
		{
			var now = _looks.Look;
			if ( before == "" ) now.Eyes = null;
			else now.EyesOrNew().CopyFrom( PicassoEyesJson.Read( before ) ?? new PicassoEyes() );
			_looks.Save();
		};
		PicassoToasts.Show( this, "Eyes: " + name, "info", "Undo", undo );
	}

	void Remove( string name )
	{
		var entry = _store.Find( name );
		if ( entry is null ) return;
		var at = _store.Remove( name );
		System.Action undo = () => _store.Insert( at, entry );
		PicassoToasts.Show( this, "Removed " + name, "info", "Undo", undo );
	}

	/// <summary>Keeps your eyes now as a preset of your own, with Undo; a toast says when there is no room.</summary>
	public void SaveMine()
	{
		var eyes = _looks.Look.Eyes;
		if ( eyes is null || !eyes.IsSet() ) return;
		var entry = _store.Add( PicassoEyeDesigns.CodeOf( eyes ) );
		if ( entry is null )
		{
			PicassoToasts.Show( this, $"You have {PicassoEyePresetStore.Most} eye presets: remove one first", "error", "", null );
			return;
		}
		var name = entry.Name;
		System.Action undo = () => _store.Remove( name );
		PicassoToasts.Show( this, "Saved as " + name, "info", "Undo", undo );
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
