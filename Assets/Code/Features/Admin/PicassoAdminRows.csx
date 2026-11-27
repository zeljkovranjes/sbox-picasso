/// <summary>
/// Builds the rows the admin screens share, from the editor controls (<see cref="PicassoPropertySection"/>,
/// <see cref="PicassoPropertyRow"/>, <see cref="PicassoDropdown"/>): settings with a switch or a dropdown (right-click
/// resets them), "More settings", quiet notes. Each screen keeps one, with the page's navigator and rules.
/// </summary>
public sealed class PicassoAdminRows
{
	// The screen's dropdowns, closed by Back and when another opens
	List<PicassoDropdown> _dropdowns = new List<PicassoDropdown>();

	public PicassoAdminRows( PicassoAdminNavigator owner )
	{
		Owner = owner;
	}

	/// <summary>The page, as far as a screen may ask it.</summary>
	public PicassoAdminNavigator Owner { get; private set; }

	/// <summary>The server rules system.</summary>
	public PicassoServerRulesSystem Server => Owner.Rules;

	/// <summary>Closes any open dropdown; false when none was open.</summary>
	public bool CloseDropdowns()
	{
		var closed = false;
		foreach ( var dropdown in _dropdowns )
		{
			if ( !dropdown.IsValid() || !dropdown.IsOpen ) continue;
			dropdown.Close();
			closed = true;
		}
		return closed;
	}

	/// <summary>
	/// A setting with a switch: its name, the switch on the right, a one-line hint below. Right-click resets it to
	/// <paramref name="byDefault"/>.
	/// </summary>
	public PicassoAdminSwitch SwitchRow( PicassoPropertySection section, string title, string hint, bool byDefault, System.Action<bool> changed )
	{
		var row = section.Add( new PicassoPropertyRow( title, "switch" ) );
		var toggle = row.AddChild( new PicassoAdminSwitch() );
		toggle.Changed = changed;
		Hint( row, hint );
		System.Action<PicassoPropertyRow> menu = r =>
		{
			var context = Owner.NewMenu();
			System.Action reset = () =>
			{
				toggle.Set( byDefault );
				var told = toggle.Changed;
				if ( told is not null ) told( byDefault );
			};
			context.Add( byDefault ? "Reset (on)" : "Reset (off)", toggle.Disabled == "" && toggle.On != byDefault, reset );
		};
		row.MenuRequested = menu;
		return toggle;
	}

	/// <summary>A setting with a dropdown of <paramref name="values"/> shown as <paramref name="labels"/>.</summary>
	public PicassoDropdown DropdownRow( PicassoPropertySection section, string title, string hint, List<string> values, List<string> labels, string byDefault, System.Action<string> changed )
	{
		var row = section.Add( new PicassoPropertyRow( title, "choice" ) );
		var dropdown = row.AddDropdown();
		for ( int i = 0; i < values.Count; i++ ) dropdown.Add( values[i], labels[i] );
		dropdown.Default = byDefault;
		dropdown.Changed = changed;
		Hint( row, hint );
		var index = _dropdowns.Count;
		System.Action<PicassoDropdown> opened = d =>
		{
			for ( int i = 0; i < _dropdowns.Count; i++ )
				if ( i != index && _dropdowns[i].IsValid() && _dropdowns[i].IsOpen ) _dropdowns[i].Close();
		};
		dropdown.Opened = opened;
		_dropdowns.Add( dropdown );
		System.Action<PicassoPropertyRow> menu = r =>
		{
			var context = Owner.NewMenu();
			System.Action reset = () => dropdown.Set( byDefault, true );
			context.Add( "Reset", dropdown.Value != byDefault, reset );
		};
		row.MenuRequested = menu;
		return dropdown;
	}

	/// <summary>
	/// A "More settings" row: rows marked with <see cref="Advanced"/> show only once it is clicked (or while searching).
	/// </summary>
	public void MoreRow( PicassoPropertySection section )
	{
		var row = section.Add( new PicassoPropertyRow( "More settings", "more" ) );
		row.AddClass( "more-row" );
		System.Action toggle = () =>
		{
			section.SetClass( "show-advanced", !section.HasClass( "show-advanced" ) );
		};
		row.AddEventListener( "onclick", toggle );
	}

	/// <summary>Marks the row holding <paramref name="control"/> as advanced (behind "More settings").</summary>
	public void Advanced( Sandbox.UI.Panel control )
	{
		if ( control is not null && control.Parent is not null ) control.Parent.AddClass( "advanced" );
	}

	/// <summary>A quiet line of text at the end of <paramref name="parent"/>.</summary>
	public Sandbox.UI.Label Note( Sandbox.UI.Panel parent, string text )
	{
		var note = parent.AddChild( new Sandbox.UI.Label( text ) );
		note.AddClass( "admin-note" );
		return note;
	}

	static void Hint( PicassoPropertyRow row, string hint )
	{
		if ( string.IsNullOrEmpty( hint ) ) return;
		row.Tooltip = hint;
		row.AddChild( new Sandbox.UI.Label( hint ) ).AddClass( "row-hint" );
	}
}
