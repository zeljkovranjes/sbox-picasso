/// <summary>
/// Edits one paint (a whole item's or a part's, see <see cref="PicassoItemPaint"/>) as rows in two of the window's
/// sections, one line each with its help in the name's tooltip:
/// - Basic (open): for a part, the prop in its place first; then colour, finish, pattern, motion and glow (a glow not
///   set follows the finish, or for a part the whole item: the slider rests faintly on that value, which its tick
///   marks, and resetting it returns there).
/// - Advanced (folded, remembered): metalness and roughness over the finish; the pattern's second colour, scale and
///   scroll and the motion's speed, bands and palette, shown only while a pattern (a motion) is in use; for a part,
///   Hidden.
/// Every change goes straight into the paint and tells <see cref="Changed"/>, so it shows live; right-clicking a row
/// asks the window for its menu (<see cref="RowMenu"/>). The window calls <see cref="Settle"/> every frame.
/// </summary>
public sealed class PicassoWeaponPaintEditor
{
	// A slider this close to the value it follows counts as not set
	const float Near = 0.005f;
	// The base materials' own roughness when the finish sets none (as PicassoItemSurface draws them)
	const float ShinyRoughness = 0.502f;
	const float PlainRoughness = 0.708f;

	PicassoItemPaint _paint;
	PicassoItemPaint _whole;
	PicassoWeaponSystem _system;
	PicassoPropertySection _advanced;
	PicassoWeaponColour _colour;
	PicassoWeaponColour _patternColour;
	PicassoDropdown _finish;
	PicassoDropdown _pattern;
	PicassoDropdown _motion;
	PicassoDropdown _palette;
	PicassoSlider _metalness;
	PicassoSlider _roughness;
	PicassoSlider _glow;
	PicassoSlider _scale;
	PicassoSlider _scroll;
	PicassoSlider _speed;
	PicassoSlider _bands;
	PicassoToggle _hidden;
	PicassoDropdown _prop;
	PicassoPropertyRow _metalnessRow;
	PicassoPropertyRow _roughnessRow;
	PicassoPropertyRow _glowRow;
	// Rows that only apply while a pattern (a motion) is in use; their section counts and resets them only then
	List<PicassoPropertyRow> _patternRows = new List<PicassoPropertyRow>();
	List<PicassoPropertyRow> _motionRows = new List<PicassoPropertyRow>();
	bool _unsettled;

	List<string> _paletteNames = new List<string> { "Own", "Clan tags", "Fire", "Ice", "Neon", "Picasso" };
	List<string> _paletteColours = new List<string> { "", "#ff3333 #00ff00 #ffff00 #0000ff #00ffff", "#ffdd00 #ff7a00 #e11103 #5a0a00", "#ffffff #a8e6ff #3fa9f5 #1d3fbf", "#39ff88 #ff2fd0 #2fe0ff #fff12f", "#fab103 #e11103 #295fc4 #f8ebd4" };

	/// <summary>Called after every change you make.</summary>
	public System.Action Changed { get; set; }

	/// <summary>Called when one of its dropdowns opens (so the page closes any other).</summary>
	public System.Action<PicassoDropdown> Opened { get; set; }

	/// <summary>Called when a row is right-clicked (the page shows Copy, Paste, Reset).</summary>
	public System.Action<PicassoPropertyRow> RowMenu { get; set; }

	/// <summary>Asked before a part takes a prop it had none of (the skin's cap); false keeps it without.</summary>
	public System.Func<bool> PropAllowed { get; set; }

	/// <summary>Called after the part's prop changes (the window shows or hides its placing).</summary>
	public System.Action PropChanged { get; set; }

	/// <param name="whole">The whole item's paint when <paramref name="paint"/> is a part's (what it follows), else null.</param>
	/// <param name="props">Whether a part offers a prop in its place (weapons: their parts are known in both views).</param>
	public PicassoWeaponPaintEditor( PicassoItemPaint paint, PicassoItemPaint whole, PicassoWeaponSystem system, PicassoPropertySection basic, PicassoPropertySection advanced, bool props )
	{
		_paint = paint;
		_whole = whole;
		_system = system;
		_advanced = advanced;
		var thing = whole is null ? "the whole item" : "this part";
		var look = basic;
		var pattern = basic;
		var motion = basic;

		// ---- Basic: a part's prop first (PAC3 style: the part goes, the prop takes its place and its paint)
		if ( whole is not null && props )
		{
			var propRow = Row( basic, "Prop", "name", "A prop in the part's place: it follows the part when the weapon moves and wears this part's paint" );
			_prop = propRow.AddDropdown();
			_prop.Add( "", "None" );
			foreach ( var name in PicassoItemProps.Names() ) _prop.Add( name, name );
			_prop.Opened = OpenedOne;
			System.Action<string> propChanged = value =>
			{
				var allowed = PropAllowed;
				if ( value != "" && _paint.Prop == "" && allowed is not null && !allowed() )
				{
					_prop.Set( "", false );
					return;
				}
				_paint.Prop = value;
				Tell();
				var told = PropChanged;
				if ( told is not null ) told.Invoke();
			};
			_prop.Changed = propChanged;
		}

		// ---- Look
		_colour = ColourRow( look, "Colour", whole is null ? "Over its own colours; empty keeps them" : "Over its own colours; empty follows the whole item", false );
		System.Action<string> colourChanged = hex =>
		{
			_paint.Colour = hex;
			Tell();
		};
		_colour.Changed = colourChanged;

		_finish = Dropdown( look, "Finish", _system.FinishNames(), "The material: stock, preset or one of yours" );
		System.Action<string> finishChanged = value =>
		{
			_paint.Finish = value;
			ShowFollowed();
			Tell();
		};
		_finish.Changed = finishChanged;

		_metalnessRow = Row( advanced, "Metalness", "number", "How metallic " + thing + " is; unset follows its finish" );
		_metalness = SliderOn( _metalnessRow, 0f, 1f );
		System.Action<float> metalnessChanged = value =>
		{
			_paint.Metalness = MathF.Abs( value - _metalness.Default ) < Near ? -1f : value;
			ShowUnset();
			Tell();
		};
		_metalness.Changed = metalnessChanged;

		_roughnessRow = Row( advanced, "Roughness", "number", "0 is a mirror, 1 fully matte; unset follows its finish" );
		_roughness = SliderOn( _roughnessRow, 0f, 1f );
		System.Action<float> roughnessChanged = value =>
		{
			_paint.Roughness = MathF.Abs( value - _roughness.Default ) < Near ? -1f : value;
			ShowUnset();
			Tell();
		};
		_roughness.Changed = roughnessChanged;

		// ---- Pattern and motion: picked in Basic, their settings in Advanced while one is in use

		_pattern = Dropdown( pattern, "Pattern", _system.PatternNames(), "Tiles drawn over the finish in the second colour" );
		System.Action<string> patternChanged = value =>
		{
			_paint.Pattern = value;
			ShowWhatApplies();
			Tell();
		};
		_pattern.Changed = patternChanged;

		_patternColour = ColourRow( advanced, "Second colour", "The pattern's other colour", true );
		System.Action<string> patternColourChanged = hex =>
		{
			_paint.PatternColour = hex;
			Tell();
		};
		_patternColour.Changed = patternColourChanged;

		_scale = Slider( advanced, "Pattern scale", 0.25f, 8f, 1f, "How many times bigger the tiles are drawn", true );
		System.Action<float> scaleChanged = value =>
		{
			_paint.PatternScale = MathF.Abs( value - 1f ) < 0.01f ? 0f : value;
			Tell();
		};
		_scale.Changed = scaleChanged;

		_scroll = Slider( advanced, "Pattern scroll", -2f, 2f, 0f, "Tiles a second, either way", true );
		System.Action<float> scrollChanged = value =>
		{
			_paint.PatternScroll = MathF.Abs( value ) < 0.01f ? 0f : value;
			Tell();
		};
		_scroll.Changed = scrollChanged;

		_motion = Dropdown( motion, "Motion", _system.MotionNames(), "Colours running along it, in step for everyone" );
		System.Action<string> motionChanged = value =>
		{
			_paint.Motion = value;
			ShowWhatApplies();
			Tell();
		};
		_motion.Changed = motionChanged;

		_speed = Slider( advanced, "Motion speed", 0.1f, PicassoSkinAnimator.MaxSpeed, 1f, "1 is the clan tags' pace", false );
		System.Action<float> speedChanged = value =>
		{
			_paint.Speed = MathF.Abs( value - 1f ) < 0.01f ? 0f : value;
			Tell();
		};
		_speed.Changed = speedChanged;

		_bands = Slider( advanced, "Bands", PicassoSkinAnimator.MinBands, PicassoSkinAnimator.MaxBands, PicassoSkinAnimator.DefaultBands, "Stripes of colour along it", false );
		_bands.Step = 1f;
		_bands.Decimals = 0;
		System.Action<float> bandsChanged = value =>
		{
			var bands = (int)MathF.Round( value );
			_paint.Bands = bands == PicassoSkinAnimator.DefaultBands ? 0 : bands;
			Tell();
		};
		_bands.Changed = bandsChanged;

		var paletteRow = Row( advanced, "Palette", "palette", "The colours the motion goes through" );
		_motionRows.Add( paletteRow );
		_palette = paletteRow.AddDropdown();
		for ( int i = 0; i < _paletteNames.Count; i++ ) _palette.Add( _paletteColours[i], _paletteNames[i] );
		System.Action<string> paletteChanged = value =>
		{
			_paint.Palette = value;
			Tell();
		};
		_palette.Changed = paletteChanged;
		_palette.Opened = OpenedOne;

		// Glow last in Basic: how much it lights itself
		_glowRow = Row( basic, "Glow", "number", "How much " + thing + " lights itself; unset follows its finish" );
		_glow = SliderOn( _glowRow, 0f, 1f );
		System.Action<float> glowChanged = value =>
		{
			_paint.Glow = MathF.Abs( value - _glow.Default ) < Near ? -1f : value;
			ShowUnset();
			Tell();
		};
		_glow.Changed = glowChanged;

		if ( whole is not null )
		{
			var hiddenRow = Row( advanced, "Hidden", "toggle", "Not drawn at all: the part disappears from the item" );
			_hidden = hiddenRow.AddToggle();
			System.Action<bool> hiddenChanged = on =>
			{
				_paint.Hidden = on;
				Tell();
			};
			_hidden.Changed = hiddenChanged;
		}

		Show();
		Settle();
	}

	/// <summary>Shows the paint's values again (after a paste or reset), telling nobody.</summary>
	public void Show()
	{
		_colour.Set( _paint.Colour );
		_finish.Set( _paint.Finish, false );
		_pattern.Set( _paint.Pattern, false );
		_patternColour.Set( _paint.PatternColour );
		_scale.Set( _paint.PatternScale == 0f ? 1f : _paint.PatternScale, false );
		_scroll.Set( _paint.PatternScroll, false );
		_motion.Set( _paint.Motion, false );
		_speed.Set( _paint.Speed == 0f ? 1f : _paint.Speed, false );
		_bands.Set( _paint.Bands == 0 ? PicassoSkinAnimator.DefaultBands : _paint.Bands, false );
		_palette.Set( _paint.Palette, false );
		_hidden?.Set( _paint.Hidden, false );
		_prop?.Set( _paint.Prop, false );
		ShowFollowed();
		ShowWhatApplies();
	}

	/// <summary>
	/// Puts the rows that came to apply (or stopped) into their section's count and reset. Done a frame later, as a
	/// section's reset may be going through its rows when a pattern or motion is turned off.
	/// </summary>
	public void Settle()
	{
		if ( !_unsettled ) return;
		_unsettled = false;
		Include( _advanced, _patternRows, PatternInUse() );
		Include( _advanced, _motionRows, MotionInUse() );
	}

	// Whether a pattern (a motion) draws on it: its own, or for a part the whole item's
	bool PatternInUse() => _paint.Pattern != "" || (_whole is not null && _whole.Pattern != "");
	bool MotionInUse() => _paint.Motion != "" || (_whole is not null && _whole.Motion != "");

	// The rows for a pattern's or motion's settings show only while one is in use
	void ShowWhatApplies()
	{
		var patterned = PatternInUse();
		foreach ( var patternRow in _patternRows ) patternRow.SetClass( "off", !patterned );
		var moving = MotionInUse();
		foreach ( var motionRow in _motionRows ) motionRow.SetClass( "off", !moving );
		_unsettled = true;
	}

	static void Include( PicassoPropertySection section, List<PicassoPropertyRow> rows, bool on )
	{
		foreach ( var row in rows )
		{
			var counted = section.Rows.Contains( row );
			if ( on && !counted ) section.Rows.Add( row );
			else if ( !on && counted ) section.Rows.Remove( row );
		}
	}

	// The metalness, roughness and glow sliders' ticks on what an unset value follows: the whole item's when it sets
	// one (for a part), else the finish's own (the base material's roughness when the finish sets none)
	void ShowFollowed()
	{
		var finishName = _paint.Finish != "" || _whole is null ? _paint.Finish : _whole.Finish;
		var finish = finishName == "" ? null : _system.FindFinish( finishName );
		var baseRoughness = finish is not null && finish.Base == PicassoItemFinish.Shiny ? ShinyRoughness : PlainRoughness;
		_metalness.Default = Followed( _whole is null ? -1f : _whole.Metalness, finish is null ? 0f : finish.Metalness );
		_roughness.Default = Followed( _whole is null ? -1f : _whole.Roughness, finish is not null && finish.Roughness >= 0f ? finish.Roughness : baseRoughness );
		_glow.Default = Followed( _whole is null ? -1f : _whole.Glow, finish is null ? 0f : finish.Glow );
		_metalness.Set( _paint.Metalness >= 0f ? _paint.Metalness : _metalness.Default, false );
		_roughness.Set( _paint.Roughness >= 0f ? _paint.Roughness : _roughness.Default, false );
		_glow.Set( _paint.Glow >= 0f ? _paint.Glow : _glow.Default, false );
		ShowUnset();
	}

	static float Followed( float whole, float finish ) => whole >= 0f ? whole : finish;

	// An unset value's row is faint (see the page's stylesheet)
	void ShowUnset()
	{
		_metalnessRow.SetClass( "unset", _paint.Metalness < 0f );
		_roughnessRow.SetClass( "unset", _paint.Roughness < 0f );
		_glowRow.SetClass( "unset", _paint.Glow < 0f );
	}

	PicassoPropertyRow Row( PicassoPropertySection section, string title, string kind, string tip )
	{
		var row = section.Add( new PicassoPropertyRow( title, kind ) );
		row.SetTip( tip );
		System.Action<PicassoPropertyRow> menu = AskMenu;
		row.MenuRequested = menu;
		return row;
	}

	// A colour field's row: off its default while a colour is set, reset clears it
	PicassoWeaponColour ColourRow( PicassoPropertySection section, string title, string tip, bool forPattern )
	{
		var row = Row( section, title, "colour", tip );
		if ( forPattern ) _patternRows.Add( row );
		var field = new PicassoWeaponColour( true );
		row.AddControl( field );
		System.Func<bool> changed = () => field.Value != "";
		row.ChangedWhen = changed;
		System.Action reset = () =>
		{
			if ( field.Value == "" ) return;
			field.Set( "" );
			var told = field.Changed;
			if ( told is not null ) told( "" );
		};
		row.ResetWith = reset;
		return field;
	}

	PicassoDropdown Dropdown( PicassoPropertySection section, string title, List<string> values, string tip )
	{
		var row = Row( section, title, "name", tip );
		var dropdown = row.AddDropdown();
		dropdown.Add( "", "None" );
		foreach ( var value in values ) dropdown.Add( value, value );
		dropdown.Opened = OpenedOne;
		return dropdown;
	}

	PicassoSlider Slider( PicassoPropertySection section, string title, float min, float max, float start, string tip, bool forPattern )
	{
		var row = Row( section, title, "number", tip );
		if ( forPattern ) _patternRows.Add( row );
		else _motionRows.Add( row );
		var slider = SliderOn( row, min, max );
		slider.Default = start;
		slider.Set( start, false );
		return slider;
	}

	static PicassoSlider SliderOn( PicassoPropertyRow row, float min, float max )
	{
		var slider = row.AddSlider();
		slider.Min = min;
		slider.Max = max;
		return slider;
	}

	void AskMenu( PicassoPropertyRow row )
	{
		var menu = RowMenu;
		if ( menu is not null ) menu.Invoke( row );
	}

	void OpenedOne( PicassoDropdown dropdown )
	{
		var opened = Opened;
		if ( opened is not null ) opened.Invoke( dropdown );
	}

	void Tell()
	{
		var changed = Changed;
		if ( changed is not null ) changed.Invoke();
	}
}
