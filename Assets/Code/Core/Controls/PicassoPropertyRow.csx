/// <summary>
/// One property, 44px: its name on the left (about 40%), its control on the right (a slider, a dropdown, a toggle or
/// any panel), and an optional one-line hint under the name. A gold dot before the name marks a value changed from its
/// default; double-clicking the name resets it. Right-clicking asks the owner for its menu (Copy, Paste, Reset,
/// Mirror). Values travel as strings, so one clipboard serves every kind.
/// </summary>
public sealed class PicassoPropertyRow : Sandbox.UI.Panel
{
	// A slider's value travels as whole hundred-thousandths: integers read the same in every culture, and
	// scripts can't reach CultureInfo
	const float SliderUnits = 100000f;

	string _searchText;
	Sandbox.UI.Panel _line;
	Sandbox.UI.Panel _name;
	Sandbox.UI.Label _hint;

	/// <summary>The property's name.</summary>
	public string Title { get; private set; }

	/// <summary>What can be pasted into it: only a value copied from a property of the same kind.</summary>
	public string Kind { get; private set; }

	public PicassoSlider Slider { get; private set; }
	public PicassoDropdown Dropdown { get; private set; }
	public PicassoToggle Toggle { get; private set; }

	/// <summary>Its other side, e.g. "Jaw right" for "Jaw left"; null when it has none.</summary>
	public PicassoPropertyRow Mirror { get; set; }

	/// <summary>Called when it is right-clicked.</summary>
	public System.Action<PicassoPropertyRow> MenuRequested { get; set; }

	/// <summary>
	/// For a control put on with <see cref="AddControl"/> (a colour swatch): whether it is off its default (the gold
	/// dot, the section's reset) and how it goes back (double-click, the section's reset). Null: neither.
	/// </summary>
	public System.Func<bool> ChangedWhen { get; set; }
	public System.Action ResetWith { get; set; }

	public PicassoPropertyRow( string title, string kind )
	{
		Title = title;
		Kind = kind;
		_searchText = title.ToLowerInvariant();
		AddClass( "picasso-row" );
		// One wrapping row: the name, the control(s) beside it, the hint on a line of its own under them (older pages
		// add their controls and hints straight into the row)
		_line = this;
		_name = AddChild<Sandbox.UI.Panel>( "row-label" );
		_name.AddChild<Sandbox.UI.Panel>( "changed-dot" );
		_name.AddChild( new Sandbox.UI.Label( title ) ).AddClass( "row-name" );
		_name.Tooltip = title + "\nDouble-click to reset";
		_name.TooltipClass = "picasso-tooltip";
		System.Action reset = Reset;
		_name.AddEventListener( "ondoubleclick", reset );
	}

	/// <summary>A line under the name in secondary text (what is wrong, in place); "" hides it. Plain help goes in <see cref="SetTip"/>.</summary>
	public void SetHint( string hint )
	{
		hint = hint ?? "";
		if ( _hint is null )
		{
			if ( hint == "" ) return;
			_hint = AddChild( new Sandbox.UI.Label( "" ) );
			_hint.AddClass( "row-hint" );
		}
		_hint.Text = hint;
		_hint.SetClass( "hidden", hint == "" );
		_searchText = (Title + " " + hint).ToLowerInvariant();
	}

	/// <summary>Help for the property in its name's tooltip (no line under it): for pages that keep rows to one line.</summary>
	public void SetTip( string tip )
	{
		_name.Tooltip = tip == "" ? Title + "\nDouble-click to reset" : Title + "\n" + tip + "\nDouble-click to reset";
		_searchText = (Title + " " + tip).ToLowerInvariant();
	}

	public PicassoSlider AddSlider()
	{
		Slider = _line.AddChild( new PicassoSlider() );
		return Slider;
	}

	public PicassoDropdown AddDropdown()
	{
		Dropdown = _line.AddChild( new PicassoDropdown() );
		// A row's values are mono
		Dropdown.Mono = true;
		return Dropdown;
	}

	public PicassoToggle AddToggle()
	{
		Toggle = _line.AddChild( new PicassoToggle() );
		AddClass( "with-toggle" );
		return Toggle;
	}

	/// <summary>Puts any control on the right.</summary>
	public Sandbox.UI.Panel AddControl( Sandbox.UI.Panel control )
	{
		AddChild( control );
		return control;
	}

	public string Value
	{
		get
		{
			if ( Slider is not null ) return ((int)MathF.Round( Slider.Value * SliderUnits )).ToString();
			if ( Toggle is not null ) return Toggle.Value ? "1" : "0";
			return Dropdown is not null ? Dropdown.Value : "";
		}
	}

	/// <summary>Whether its value is off its default.</summary>
	public bool IsChanged
	{
		get
		{
			if ( Slider is not null ) return MathF.Abs( Slider.Value - Slider.Default ) > (Slider.Max - Slider.Min) * 0.0005f;
			if ( Toggle is not null ) return Toggle.Value != Toggle.Default;
			if ( Dropdown is not null ) return Dropdown.Value != Dropdown.Default;
			var changed = ChangedWhen;
			return changed is not null && changed();
		}
	}

	/// <summary>
	/// Sets a value as if you had picked it. Takes only what <see cref="Value"/> gives for a property of the same
	/// <see cref="Kind"/>, so a slider always gets a number it wrote itself.
	/// </summary>
	public void Paste( string value )
	{
		if ( Slider is not null ) Slider.Set( int.Parse( value ) / SliderUnits, true );
		if ( Toggle is not null ) Toggle.Set( value == "1", true );
		if ( Dropdown is not null ) Dropdown.Set( value, true );
	}

	/// <summary>Back to its default.</summary>
	public void Reset()
	{
		if ( Slider is not null ) Slider.Set( Slider.Default, true );
		if ( Toggle is not null ) Toggle.Set( Toggle.Default, true );
		if ( Dropdown is not null ) Dropdown.Set( Dropdown.Default, true );
		var reset = ResetWith;
		if ( reset is not null ) reset();
	}

	/// <summary>Is <paramref name="query"/> (lower case) in its name or hint?</summary>
	public bool Matches( string query ) => query == "" || _searchText.Contains( query );

	// The whole row is the target: a click on a toggle's row flips it
	protected override void OnClick( Sandbox.UI.MousePanelEvent e )
	{
		base.OnClick( e );
		if ( Toggle is not null && !Toggle.HasHovered ) Toggle.Flip();
	}

	protected override void OnRightClick( Sandbox.UI.MousePanelEvent e )
	{
		base.OnRightClick( e );
		var menu = MenuRequested;
		if ( menu is not null ) menu( this );
		e.StopPropagation();
	}

	public override void Tick()
	{
		base.Tick();
		SetClass( "changed", IsChanged );
	}
}
