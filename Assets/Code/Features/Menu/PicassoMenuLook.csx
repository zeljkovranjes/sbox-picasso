/// <summary>
/// Menu settings' "Look" part (<see cref="PicassoPostFxSystem"/>: post-processing on your own camera, only you see it):
/// the switch, presets first (a dropdown, each with its one line of help), the picture style with its two sliders while
/// one is picked, the six common sliders, the rest folded under "Advanced" (remembered), high-quality effects and Reset.
/// Every change shows at once and is saved by the system. Picking a preset puts its values in the sliders.
/// </summary>
public sealed class PicassoMenuLook
{
	PicassoPostFxSystem _fx;
	PicassoToggle _on;
	PicassoDropdown _preset;
	PicassoDropdown _style;
	Sandbox.UI.Panel _styleRows;
	List<PicassoSlider> _sliders = new List<PicassoSlider>();
	List<string> _keys = new List<string>();

	/// <summary>Builds the part into <paramref name="parent"/> (the settings popover); nothing without the system.</summary>
	public PicassoMenuLook( Sandbox.UI.Panel parent, PicassoPostFxSystem fx )
	{
		_fx = fx;
		if ( fx is null ) return;

		parent.AddChild( new Sandbox.UI.Label( "Look" ) ).AddClass( "popover-title" );
		var onRow = parent.AddChild( new PicassoPropertyRow( "Show look", "look" ) );
		onRow.SetTip( "A picture look on your own camera: only you see it" );
		_on = onRow.AddToggle();
		_on.Default = false;
		_on.Set( fx.Enabled, false );
		System.Action<bool> setOn = on => _fx.Enabled = on;
		_on.Changed = setOn;

		var presetRow = parent.AddChild( new PicassoPropertyRow( "Preset", "preset" ) );
		_preset = presetRow.AddDropdown();
		_preset.Add( "", "Custom" );
		_preset.Default = "Natural";
		foreach ( var name in PicassoPostFxPresets.Names() ) _preset.Add( name, name );
		_preset.Set( fx.Preset, false );
		presetRow.SetTip( fx.Preset == "" ? "Your own values" : PicassoPostFxPresets.Summary( fx.Preset ) );
		System.Action<string> pickPreset = name =>
		{
			if ( name == "" ) return;
			_fx.UsePreset( name );
			presetRow.SetTip( PicassoPostFxPresets.Summary( name ) );
			ShowValues();
		};
		_preset.Changed = pickPreset;

		var styleRow = parent.AddChild( new PicassoPropertyRow( "Style", "style" ) );
		_style = styleRow.AddDropdown();
		var styles = PicassoPostFxStyles.Names();
		for ( int i = 0; i < styles.Count; i++ ) _style.Add( i.ToString(), styles[i] );
		_style.Default = "0";
		_style.Set( fx.Look.Style.ToString(), false );
		_styleRows = parent.AddChild<Sandbox.UI.Panel>( "look-style-rows" );
		System.Action<string> pickStyle = id =>
		{
			_fx.Look.Style = id.ToInt( 0 );
			_fx.Changed();
			BuildStyleRows();
			ShowPreset();
		};
		_style.Changed = pickStyle;
		BuildStyleRows();

		var advanced = new PicassoPropertySection( "Advanced", false );
		foreach ( var slider in PicassoPostFxLook.Sliders() )
		{
			if ( slider.Advanced ) advanced.Add( SliderRow( slider ) );
			else parent.AddChild( SliderRow( slider ) );
		}
		parent.AddChild( advanced );

		var qualityRow = parent.AddChild( new PicassoPropertyRow( "High-quality effects", "effects-quality" ) );
		qualityRow.SetTip( "Smoke, fire and ribbons drawn with richer shaders" );
		var quality = qualityRow.AddToggle();
		quality.Default = false;
		quality.Set( fx.HighQualityEffects, false );
		System.Action<bool> setQuality = on => _fx.HighQualityEffects = on;
		quality.Changed = setQuality;

		var tools = parent.AddChild<Sandbox.UI.Panel>( "look-tools" );
		System.Action reset = () =>
		{
			_fx.Reset();
			ShowValues();
		};
		tools.AddChild( new PicassoButton( "Reset look", "ghost", reset ) );
	}

	// One slider row of the look: shown in its unit (a percentage of its range's end, or stops with one decimal)
	PicassoPropertyRow SliderRow( PicassoPostFxSlider slider )
	{
		var row = new PicassoPropertyRow( slider.Label, slider.Key.ToLowerInvariant() );
		row.SetTip( slider.Hint );
		var control = row.AddSlider();
		control.Min = slider.Min;
		control.Max = slider.Max;
		control.Default = slider.DefaultValue;
		if ( slider.Unit >= 100f )
		{
			control.DisplayScale = 100f;
			control.Decimals = 0;
			control.Unit = "%";
		}
		else
		{
			control.Decimals = 1;
			control.Unit = "";
		}
		control.Set( _fx.Look.Get( slider.Key ), false );
		string key = slider.Key;
		System.Action<float> changed = value =>
		{
			_fx.Look.Set( key, value );
			_fx.Changed();
			ShowPreset();
		};
		control.Changed = changed;
		_sliders.Add( control );
		_keys.Add( key );
		return row;
	}

	// The style's two sliders, only while a style is picked (the old ones' entries go with them)
	void BuildStyleRows()
	{
		_styleRows.DeleteChildren( true );
		for ( int i = _sliders.Count - 1; i >= 0; i-- )
		{
			if ( _sliders[i].IsValid() ) continue;
			_sliders.RemoveAt( i );
			_keys.RemoveAt( i );
		}
		var style = _fx.Look.Style;
		if ( style <= 0 ) return;
		foreach ( var slider in PicassoPostFxLook.StyleSliders( style ) ) _styleRows.AddChild( SliderRow( slider ) );
	}

	// After a preset or a reset: every control shows the look's values
	void ShowValues()
	{
		_on.Set( _fx.Enabled, false );
		_style.Set( _fx.Look.Style.ToString(), false );
		BuildStyleRows();
		for ( int i = 0; i < _sliders.Count; i++ )
		{
			if ( _sliders[i].IsValid() ) _sliders[i].Set( _fx.Look.Get( _keys[i] ), false );
		}
		ShowPreset();
	}

	// The preset the look matches now ("Custom" when none)
	void ShowPreset()
	{
		_preset.Set( _fx.Preset, false );
	}
}
