/// <summary>
/// Builds the rows the admin screens share, from the editor controls (<see cref="PicassoPropertySection"/>,
/// <see cref="PicassoPropertyRow"/>, <see cref="PicassoToggle"/>, <see cref="PicassoDropdown"/>): settings with an
/// on/off switch or a dropdown, their one line of help in the name's tooltip (double-click or right-click resets them),
/// and quiet notes. Each screen keeps one, with the page's navigator and rules.
/// </summary>
public sealed class PicassoAdminRows
{
	// The screen's dropdowns, closed by Back and when another opens
	List<PicassoDropdown> _dropdowns = new List<PicassoDropdown>();

	// Every setting's dropdown, px at 1080p: wide enough for "Mounted games" and "Until lifted"
	const float DropdownWidth = 192f;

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
	/// A setting with an on/off switch at the row's end (a click anywhere on the row flips it); <paramref name="hint"/>
	/// is its tooltip. Right-click or double-click resets it to <paramref name="byDefault"/>.
	/// </summary>
	public PicassoToggle SwitchRow( PicassoPropertySection section, string title, string hint, bool byDefault, System.Action<bool> changed )
	{
		var row = section.Add( new PicassoPropertyRow( title, "switch" ) );
		var toggle = row.AddToggle();
		toggle.Default = byDefault;
		toggle.Changed = changed;
		Tip( row, hint );
		System.Action<PicassoPropertyRow> menu = r =>
		{
			var context = Owner.NewMenu();
			System.Action reset = () => toggle.Set( byDefault, true );
			context.Add( byDefault ? "Reset (on)" : "Reset (off)", toggle.Value != byDefault, reset );
		};
		row.MenuRequested = menu;
		return toggle;
	}

	/// <summary>A setting with a dropdown of <paramref name="values"/> shown as <paramref name="labels"/>.</summary>
	public PicassoDropdown DropdownRow( PicassoPropertySection section, string title, string hint, List<string> values, List<string> labels, string byDefault, System.Action<string> changed )
	{
		var row = section.Add( new PicassoPropertyRow( title, "choice" ) );
		var dropdown = row.AddDropdown();
		// One width for every setting's dropdown, set here: the core dropdown grows from a 0 basis, which a stylesheet
		// width doesn't override
		dropdown.Style.Width = Sandbox.UI.Length.Pixels( DropdownWidth );
		dropdown.Style.MinWidth = Sandbox.UI.Length.Pixels( DropdownWidth );
		dropdown.Style.MaxWidth = Sandbox.UI.Length.Pixels( DropdownWidth );
		dropdown.Style.FlexGrow = 0;
		dropdown.Style.FlexShrink = 0;
		for ( int i = 0; i < values.Count; i++ ) dropdown.Add( values[i], labels[i] );
		dropdown.Default = byDefault;
		dropdown.Changed = changed;
		Tip( row, hint );
		Keep( dropdown );
		System.Action<PicassoPropertyRow> menu = r =>
		{
			var context = Owner.NewMenu();
			System.Action reset = () => dropdown.Set( byDefault, true );
			context.Add( "Reset", dropdown.Value != byDefault, reset );
		};
		row.MenuRequested = menu;
		return dropdown;
	}

	/// <summary>A dropdown made elsewhere, closed with the others (Back, or when another opens).</summary>
	public void Keep( PicassoDropdown dropdown )
	{
		var index = _dropdowns.Count;
		System.Action<PicassoDropdown> opened = d =>
		{
			for ( int i = 0; i < _dropdowns.Count; i++ )
				if ( i != index && _dropdowns[i].IsValid() && _dropdowns[i].IsOpen ) _dropdowns[i].Close();
		};
		dropdown.Opened = opened;
		_dropdowns.Add( dropdown );
	}

	/// <summary>A quiet line of text at the end of <paramref name="parent"/>.</summary>
	public Sandbox.UI.Label Note( Sandbox.UI.Panel parent, string text )
	{
		var note = parent.AddChild( new Sandbox.UI.Label( text ) );
		note.AddClass( "admin-note" );
		return note;
	}

	/// <summary>A quiet line closing <paramref name="section"/>: what its rows have in common, said once.</summary>
	public Sandbox.UI.Label SectionNote( PicassoPropertySection section, string text )
	{
		var note = section.Content.AddChild( new Sandbox.UI.Label( text ) );
		note.AddClass( "admin-note" );
		note.AddClass( "section-note" );
		return note;
	}

	static void Tip( PicassoPropertyRow row, string hint )
	{
		if ( !string.IsNullOrEmpty( hint ) ) row.SetTip( hint );
	}
}
