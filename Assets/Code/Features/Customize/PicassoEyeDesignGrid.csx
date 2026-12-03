/// <summary>
/// The Eyes panel's Designs: a tile per built-in design (<see cref="PicassoEyePresets"/>) and per preset of your own
/// (<see cref="PicassoEyePresetStore"/>), each a close-up still of one eyeball wearing it (<see cref="PicassoLookSystem.EyeStill"/>;
/// a disc of its iris colour until the still is ready). Resting on a tile tries it on your character (the camera is on
/// the eyes), leaving takes it off, a click keeps it with Undo in a toast, right-click on yours removes it with Undo.
/// <see cref="SaveMine"/> keeps your eyes as a new preset.
/// </summary>
public sealed class PicassoEyeDesignGrid : Sandbox.UI.Panel
{
	const float StillSeconds = 0.3f;

	PicassoLookSystem _looks;
	PicassoEyePresetStore _store = new PicassoEyePresetStore();
	int _builtFor = -1;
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

	void Build()
	{
		_builtFor = _store.Version;
		DeleteChildren( true );
		_keys.Clear();
		_eyes.Clear();
		_pictures.Clear();
		_stilled.Clear();
		_looks.HoldEyeStills();
		for ( int i = 0; i < PicassoEyePresets.Count(); i++ )
			Tile( "preset:" + PicassoEyePresets.NameOf( i ), PicassoEyePresets.NameOf( i ), PicassoEyeDesigns.Read( PicassoEyePresets.NameOf( i ) ), false );
		foreach ( var mine in _store.All() )
			Tile( "mine:" + mine.Name, mine.Name, PicassoEyeDesigns.FromCode( mine.Code ), true );
		_looks.SweepEyeStills();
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
		System.Action pick = () => Pick( name, eyes );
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

	// Your eyes become the design, with Undo
	void Pick( string name, PicassoEyes eyes )
	{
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
		if ( RealTime.Now - _stillAt < StillSeconds ) return;
		_stillAt = RealTime.Now;
		for ( int i = 0; i < _keys.Count; i++ )
		{
			if ( _stilled[i] ) continue;
			var still = _looks.EyeStill( _keys[i], _eyes[i] );
			if ( still is null ) continue;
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
