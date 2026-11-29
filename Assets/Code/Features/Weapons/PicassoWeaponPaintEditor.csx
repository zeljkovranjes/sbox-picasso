/// <summary>
/// Edits one paint (a whole item's or a part's, see <see cref="PicassoItemPaint"/>): its colour and finish first (the
/// basics, in the editor itself); its pattern (second colour, scroll) and its motion (speed, bands, palette) in an
/// Advanced section, flat under two sub-headings: the page's own (which it fills on after them) or, when given none,
/// one of the editor's own, folded. Every change goes straight into the paint and tells <see cref="Changed"/>, so it
/// shows live; right-clicking a row asks the page for its menu (<see cref="RowMenu"/>); a dot marks values off their
/// default.
/// </summary>
public sealed class PicassoWeaponPaintEditor : Sandbox.UI.Panel
{
	PicassoItemPaint _paint;
	PicassoWeaponColour _colour;
	PicassoWeaponColour _patternColour;
	PicassoDropdown _finish;
	PicassoDropdown _pattern;
	PicassoDropdown _motion;
	PicassoDropdown _palette;
	PicassoSlider _scroll;
	PicassoSlider _speed;
	PicassoSlider _bands;
	// The basics' rows (the Advanced section filters its own)
	List<PicassoPropertyRow> _rows = new List<PicassoPropertyRow>();
	// The Advanced section when the editor made it (the page filters one it passed in)
	PicassoPropertySection _ownAdvanced;

	List<string> _paletteNames = new List<string> { "Own", "Clan tags", "Fire", "Ice", "Neon", "Picasso" };
	List<string> _paletteColours = new List<string> { "", "#ff3333 #00ff00 #ffff00 #0000ff #00ffff", "#ffdd00 #ff7a00 #e11103 #5a0a00", "#ffffff #a8e6ff #3fa9f5 #1d3fbf", "#39ff88 #ff2fd0 #2fe0ff #fff12f", "#fab103 #e11103 #295fc4 #f8ebd4" };

	/// <summary>Called after every change you make.</summary>
	public System.Action Changed { get; set; }

	/// <summary>Called when one of its dropdowns opens (so the page closes any other).</summary>
	public System.Action<PicassoDropdown> Opened { get; set; }

	/// <summary>Called when a row is right-clicked (the page shows Copy, Paste, Reset).</summary>
	public System.Action<PicassoPropertyRow> RowMenu { get; set; }

	/// <param name="advanced">The section the pattern and motion rows go in; null makes the editor's own, folded.</param>
	public PicassoWeaponPaintEditor( PicassoItemPaint paint, List<string> finishes, List<string> patterns, List<string> motions, PicassoPropertySection advanced )
	{
		_paint = paint;
		AddClass( "picasso-weapon-paint" );

		var colourRow = Row( this, "Colour", "colour", "Over its own colours; empty keeps them" );
		_colour = new PicassoWeaponColour( true );
		colourRow.AddControl( _colour );
		System.Action<string> colourChanged = hex =>
		{
			_paint.Colour = hex;
			Tell();
		};
		_colour.Changed = colourChanged;

		_finish = Dropdown( this, "Finish", finishes, "The material: stock, preset or one of yours" );
		System.Action<string> finishChanged = value =>
		{
			_paint.Finish = value;
			Tell();
		};
		_finish.Changed = finishChanged;

		if ( advanced is null )
		{
			_ownAdvanced = AddChild( new PicassoPropertySection( "Advanced", paint.Pattern != "" || paint.Motion != "" ) );
			advanced = _ownAdvanced;
		}
		var patternSection = advanced;
		Heading( patternSection, "Pattern" );
		_pattern = Dropdown( patternSection, "Pattern", patterns, "Drawn over the finish in the second colour" );
		System.Action<string> patternChanged = value =>
		{
			_paint.Pattern = value;
			Tell();
		};
		_pattern.Changed = patternChanged;
		var patternColourRow = Row( patternSection, "Second colour", "colour", "" );
		_patternColour = new PicassoWeaponColour( true );
		patternColourRow.AddControl( _patternColour );
		System.Action<string> patternColourChanged = hex =>
		{
			_paint.PatternColour = hex;
			Tell();
		};
		_patternColour.Changed = patternColourChanged;
		_scroll = Slider( patternSection, "Scroll", -2f, 2f, 0f, "Tiles a second, either way" );
		System.Action<float> scrollChanged = value =>
		{
			_paint.PatternScroll = MathF.Abs( value ) < 0.01f ? 0f : value;
			Tell();
		};
		_scroll.Changed = scrollChanged;

		var motionSection = advanced;
		Heading( motionSection, "Motion" );
		_motion = Dropdown( motionSection, "Motion", motions, "Colours running along it, in step for everyone" );
		System.Action<string> motionChanged = value =>
		{
			_paint.Motion = value;
			Tell();
		};
		_motion.Changed = motionChanged;
		_speed = Slider( motionSection, "Speed", 0.1f, PicassoSkinAnimator.MaxSpeed, 1f, "1 is the clan tags' pace" );
		System.Action<float> speedChanged = value =>
		{
			_paint.Speed = MathF.Abs( value - 1f ) < 0.01f ? 0f : value;
			Tell();
		};
		_speed.Changed = speedChanged;
		_bands = Slider( motionSection, "Bands", PicassoSkinAnimator.MinBands, PicassoSkinAnimator.MaxBands, PicassoSkinAnimator.DefaultBands, "Stripes of colour along it" );
		_bands.Step = 1f;
		_bands.Decimals = 0;
		System.Action<float> bandsChanged = value =>
		{
			var bands = (int)MathF.Round( value );
			_paint.Bands = bands == PicassoSkinAnimator.DefaultBands ? 0 : bands;
			Tell();
		};
		_bands.Changed = bandsChanged;

		var paletteRow = Row( motionSection, "Palette", "palette", "The colours it goes through" );
		_palette = paletteRow.AddDropdown();
		for ( int i = 0; i < _paletteNames.Count; i++ ) _palette.Add( _paletteColours[i], _paletteNames[i] );
		System.Action<string> paletteChanged = value =>
		{
			_paint.Palette = value;
			Tell();
		};
		_palette.Changed = paletteChanged;
		_palette.Opened = OpenedOne;

		Show();
	}

	/// <summary>Shows the paint's values again (after a paste or reset), telling nobody.</summary>
	public void Show()
	{
		_colour.Set( _paint.Colour );
		_finish.Set( _paint.Finish, false );
		_pattern.Set( _paint.Pattern, false );
		_patternColour.Set( _paint.PatternColour );
		_scroll.Set( _paint.PatternScroll, false );
		_motion.Set( _paint.Motion, false );
		_speed.Set( _paint.Speed == 0f ? 1f : _paint.Speed, false );
		_bands.Set( _paint.Bands == 0 ? PicassoSkinAnimator.DefaultBands : _paint.Bands, false );
		_palette.Set( _paint.Palette, false );
	}

	/// <summary>Shows the rows matching <paramref name="query"/> (lower case, "" for all); how many show.</summary>
	public int Filter( string query )
	{
		var shown = 0;
		foreach ( var row in _rows )
		{
			var matches = row.Matches( query );
			row.SetClass( "hidden", !matches );
			if ( matches ) shown++;
		}
		if ( _ownAdvanced is not null ) shown += _ownAdvanced.Filter( query );
		return shown;
	}

	/// <summary>Closes its open dropdowns.</summary>
	public void CloseDropdowns()
	{
		_finish.Close();
		_pattern.Close();
		_motion.Close();
		_palette.Close();
	}

	// A sub-heading inside the Advanced section (a label, not a section of its own)
	static void Heading( PicassoPropertySection section, string title )
	{
		section.Content.AddChild( new Sandbox.UI.Label( title ) ).AddClass( "section-subheading" );
	}

	PicassoPropertyRow Row( Sandbox.UI.Panel parent, string title, string kind, string hint )
	{
		var row = new PicassoPropertyRow( title, kind );
		if ( parent is PicassoPropertySection section ) section.Add( row );
		else parent.AddChild( row );
		if ( hint != "" ) row.SetHint( hint );
		System.Action<PicassoPropertyRow> menu = AskMenu;
		row.MenuRequested = menu;
		if ( parent is PicassoPropertySection ) return row;
		_rows.Add( row );
		return row;
	}

	PicassoDropdown Dropdown( Sandbox.UI.Panel parent, string title, List<string> values, string hint )
	{
		var row = Row( parent, title, "name", hint );
		var dropdown = row.AddDropdown();
		dropdown.Add( "", "None" );
		foreach ( var value in values ) dropdown.Add( value, value );
		dropdown.Opened = OpenedOne;
		return dropdown;
	}

	PicassoSlider Slider( PicassoPropertySection section, string title, float min, float max, float start, string hint )
	{
		var row = Row( section, title, "number", hint );
		var slider = row.AddSlider();
		slider.Min = min;
		slider.Max = max;
		slider.Default = start;
		slider.Set( start, false );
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
