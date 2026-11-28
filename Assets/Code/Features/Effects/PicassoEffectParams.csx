/// <summary>
/// The Effects page's "Settings" for the open effect while you wear it: one row per knob its script declares with
/// <c>Param( ... )</c> (a number as a slider over its range, a colour as a swatch that opens the colour panel, a toggle,
/// a choice as a dropdown), named by the knob. A change is saved with the effect (<see cref="PicassoEffectsSystem.SetParam"/>)
/// and its run starts again with it: at once for toggles, choices and a colour kept, 0.3 s after the last move for a
/// slider drag or a colour being picked. Double-clicking a row, or Reset in its right-click menu, gives a knob back
/// its default; Reset all gives every one back. Hidden while the effect isn't worn or declares no knobs. The rows stay
/// while the run starts again, and are made again only when the script declares other knobs.
/// </summary>
public sealed class PicassoEffectParams : Sandbox.UI.Panel
{
	// Seconds after the last move of a slider or the colour picker before the change is kept
	const float KeepAfter = 0.3f;

	PicassoEffectsSystem _effects;
	PicassoPropertySection _section;

	// The knobs shown (copies of the run's, which go with it) and their rows' controls, one each (null where another kind)
	List<PicassoFxParam> _knobs = new List<PicassoFxParam>();
	List<PicassoSlider> _sliders = new List<PicassoSlider>();
	List<PicassoToggle> _toggles = new List<PicassoToggle>();
	List<PicassoDropdown> _dropdowns = new List<PicassoDropdown>();
	List<PicassoColourSwatch> _swatches = new List<PicassoColourSwatch>();

	string _id = "";
	// The declared list last looked at, and its length then; the knobs' shape shown; the overrides shown (null: refill)
	List<PicassoFxParam> _seen;
	int _seenCount = -1;
	string _shownShape = "";
	string _shownOverrides;
	// Changes not kept yet (name, value; "" gives the default back) and when the last came
	List<string> _pendingNames = new List<string>();
	List<string> _pendingValues = new List<string>();
	float _changedAt = -1f;

	public PicassoEffectParams( PicassoEffectsSystem effects )
	{
		_effects = effects;
		AddClass( "plays" );
		AddClass( "fx-params" );
		_section = AddChild( new PicassoPropertySection( "Settings", true ) );
		SetClass( "hidden", true );
	}

	/// <summary>Shows the knobs of library effect <paramref name="id"/> ("" for none: hidden).</summary>
	public void Use( string id )
	{
		id = id ?? "";
		if ( id == _id ) return;
		Keep();
		_id = id;
		Clear();
	}

	public override void OnDeleted()
	{
		base.OnDeleted();
		Keep();
	}

	public override void Tick()
	{
		base.Tick();
		var index = _id == "" ? -1 : _effects.Library.IndexOf( _id );
		if ( index < 0 || !_effects.IsWorn( index ) )
		{
			if ( _knobs.Count > 0 ) Clear();
			SetClass( "hidden", true );
			return;
		}

		// A run starting again has no knobs until it is built: the rows stay meanwhile
		var declared = _effects.DeclaredParams( index );
		if ( declared is not null && (declared != _seen || declared.Count != _seenCount) )
		{
			_seen = declared;
			_seenCount = declared.Count;
			var shape = Shape( declared );
			if ( shape != _shownShape )
			{
				Build( declared );
				_shownShape = shape;
				_shownOverrides = null;
			}
		}

		SetClass( "hidden", _knobs.Count == 0 );
		if ( _changedAt >= 0f && RealTime.Now - _changedAt >= KeepAfter ) Keep();
		if ( _changedAt >= 0f ) return;
		var overrides = _effects.EffectParams( index );
		if ( overrides != _shownOverrides ) Fill( overrides );
	}

	// ---- Rows

	void Clear()
	{
		_knobs.Clear();
		_sliders.Clear();
		_toggles.Clear();
		_dropdowns.Clear();
		_swatches.Clear();
		_section.Rows.Clear();
		_section.Content.DeleteChildren( true );
		_seen = null;
		_seenCount = -1;
		_shownShape = "";
		_shownOverrides = null;
		SetClass( "hidden", true );
	}

	// What makes the rows: each knob's name, kind, range and words (not its value)
	static string Shape( List<PicassoFxParam> declared )
	{
		var shape = "";
		foreach ( var p in declared )
		{
			shape += p.Name + "|" + p.Kind + "|" + p.Least + "|" + p.Most + "|" + p.DefaultX + "|" + p.DefaultY + "|" + p.DefaultZ + "|" + p.DefaultW;
			foreach ( var word in p.Choices ) shape += "|" + word;
			shape += "\n";
		}
		return shape;
	}

	void Build( List<PicassoFxParam> declared )
	{
		Clear();
		foreach ( var p in declared ) AddRow( Copy( p ) );
	}

	static PicassoFxParam Copy( PicassoFxParam p )
	{
		var copy = new PicassoFxParam();
		copy.Name = p.Name;
		copy.Kind = p.Kind;
		copy.DefaultX = p.DefaultX;
		copy.DefaultY = p.DefaultY;
		copy.DefaultZ = p.DefaultZ;
		copy.DefaultW = p.DefaultW;
		copy.Least = p.Least;
		copy.Most = p.Most;
		copy.Choices = new List<string>( p.Choices );
		copy.Reset();
		return copy;
	}

	void AddRow( PicassoFxParam knob )
	{
		var name = knob.Name;
		var row = _section.Add( new PicassoPropertyRow( name, "fx-param-" + knob.Kind ) );
		row.MenuRequested = r => Menu( name );
		PicassoSlider slider = null;
		PicassoToggle toggle = null;
		PicassoDropdown dropdown = null;
		PicassoColourSwatch swatch = null;

		if ( knob.Kind == PicassoFxParam.KindNumber )
		{
			slider = row.AddSlider();
			slider.Min = knob.Least;
			slider.Max = knob.Most;
			slider.Default = knob.DefaultX;
			var range = knob.Most - knob.Least;
			slider.Decimals = range >= 100f ? 0 : range >= 10f ? 1 : 2;
			slider.Set( knob.DefaultX, false );
			slider.Changed = value => Queue( name, Text( knob, PicassoFxParams.WriteNumber( value ) ) );
		}
		else if ( knob.Kind == PicassoFxParam.KindBool )
		{
			toggle = row.AddToggle();
			toggle.Default = knob.DefaultX >= 0.5f;
			toggle.Set( toggle.Default, false );
			toggle.Changed = on => Commit( name, Text( knob, on ? "1" : "0" ) );
		}
		else if ( knob.Kind == PicassoFxParam.KindChoice )
		{
			dropdown = row.AddDropdown();
			foreach ( var word in knob.Choices ) dropdown.Add( word, word );
			dropdown.Default = Word( knob, knob.DefaultX );
			dropdown.Set( dropdown.Default, false );
			dropdown.Changed = value => Commit( name, Text( knob, value ) );
		}
		else
		{
			swatch = new PicassoColourSwatch();
			row.AddControl( swatch );
			var picked = swatch;
			System.Action pick = () => PickColour( knob, picked );
			swatch.Clicked = pick;
			// The row's dot, double-click and the section's reset, as for the other kinds
			var shown = knob;
			row.ChangedWhen = () => shown.Overridden;
			row.ResetWith = () => ResetKnob( name );
		}

		_knobs.Add( knob );
		_sliders.Add( slider );
		_toggles.Add( toggle );
		_dropdowns.Add( dropdown );
		_swatches.Add( swatch );
	}

	// Shows the values the overrides give (each held to its knob's range), without telling anyone
	void Fill( string overrides )
	{
		_shownOverrides = overrides;
		var read = new PicassoFxParams();
		read.Overrides = overrides;
		for ( int i = 0; i < _knobs.Count; i++ )
		{
			var knob = _knobs[i];
			knob.Take( read.ValueOf( knob.Name ) );
			if ( _sliders[i] is not null ) _sliders[i].Set( knob.X, false );
			if ( _toggles[i] is not null ) _toggles[i].Set( knob.X >= 0.5f, false );
			if ( _dropdowns[i] is not null ) _dropdowns[i].Set( Word( knob, knob.X ), false );
			if ( _swatches[i] is not null ) _swatches[i].Show( PicassoColours.Hex( new Color( knob.X, knob.Y, knob.Z, knob.W ) ) );
		}
	}

	static string Word( PicassoFxParam knob, float at )
	{
		var i = (int)at;
		return i >= 0 && i < knob.Choices.Count ? knob.Choices[i] : "";
	}

	// The override for a value: "" when it is the knob's default (the override goes, the default stays the script's)
	static string Text( PicassoFxParam knob, string value )
	{
		var probe = Copy( knob );
		return value == probe.Text() ? "" : value;
	}

	// ---- Colours

	void PickColour( PicassoFxParam knob, PicassoColourSwatch swatch )
	{
		var name = knob.Name;
		var start = PicassoColours.Hex( new Color( knob.X, knob.Y, knob.Z, knob.W ) );
		System.Action<string> changed = hex =>
		{
			var text = ColourText( knob, hex );
			if ( text is null ) return;
			swatch.Show( hex );
			Queue( name, text );
		};
		System.Action<string> committed = hex =>
		{
			var text = ColourText( knob, hex );
			if ( text is null ) return;
			swatch.Show( hex );
			Commit( name, text );
		};
		PicassoColourPanel.OpenBelow( swatch, start, changed, committed );
	}

	// A picked colour as the knob's override (its alpha kept: the picker has none), "" for its default, null when it isn't one
	static string ColourText( PicassoFxParam knob, string hex )
	{
		var colour = PicassoColours.Parse( hex );
		if ( !colour.HasValue ) return null;
		var c = colour.Value;
		return Text( knob, PicassoFxParams.WriteColour( c.r, c.g, c.b, knob.W ) );
	}

	// ---- Keeping changes

	// A change kept after KeepAfter without another (a drag, the colour picker)
	void Queue( string name, string value )
	{
		var at = _pendingNames.IndexOf( name );
		if ( at >= 0 ) _pendingValues[at] = value;
		else
		{
			_pendingNames.Add( name );
			_pendingValues.Add( value );
		}
		_changedAt = RealTime.Now;
	}

	// A change kept now (with any waiting)
	void Commit( string name, string value )
	{
		Queue( name, value );
		Keep();
	}

	// Keeps the waiting changes on the effect shown: saved, and its run starts again with them
	void Keep()
	{
		_changedAt = -1f;
		if ( _pendingNames.Count == 0 ) return;
		var index = _id == "" ? -1 : _effects.Library.IndexOf( _id );
		if ( index >= 0 )
		{
			var text = _effects.EffectParams( index );
			for ( int i = 0; i < _pendingNames.Count; i++ ) text = PicassoFxParams.With( text, _pendingNames[i], _pendingValues[i] );
			_effects.SetParams( index, text );
			// The controls show it already
			_shownOverrides = _effects.EffectParams( index );
		}
		_pendingNames.Clear();
		_pendingValues.Clear();
	}

	void ResetKnob( string name )
	{
		Commit( name, "" );
		_shownOverrides = null;
	}

	void ResetAll()
	{
		_pendingNames.Clear();
		_pendingValues.Clear();
		_changedAt = -1f;
		var index = _id == "" ? -1 : _effects.Library.IndexOf( _id );
		if ( index >= 0 ) _effects.SetParams( index, "" );
		_shownOverrides = null;
	}

	void Menu( string name )
	{
		var index = _id == "" ? -1 : _effects.Library.IndexOf( _id );
		if ( index < 0 ) return;
		var overrides = _effects.EffectParams( index );
		var menu = PicassoContextMenu.OpenAt( this, Mouse.Position );
		menu.AddHeading( name );
		System.Action reset = () => ResetKnob( name );
		System.Action all = ResetAll;
		var changed = PicassoFxParams.With( overrides, name, "" ) != overrides;
		menu.Add( "reset", "Reset", "", changed, "Already its default", reset );
		menu.Add( "reset", "Reset all", "", overrides != "", "Every setting is at its default", all );
	}
}
