/// <summary>
/// A dropdown: its value over a 1px hairline (no box) and a small chevron at the right edge, 32px tall; the line
/// shows under the mouse and goes strong while open. A long value ends in an ellipsis, the whole in its tooltip. Its
/// list opens below it (above when there's no room), lined up with its left edge, at least as wide as it and at most
/// 480 by 400, on the menu's root so nothing clips it and never over the section rail:
/// - rows 28px tall in $text-2, full white under the mouse or the keys; the picked one full white with a 1px mark on
///   its left (no fills); it scrolls (picasso-scroll) and keeps the highlighted row in view;
/// - eight choices or more: a search field on top that filters as you type, the typed letters underlined, and your
///   recent choices pinned under "Recent"; fewer: typing a letter jumps to the next choice starting with it;
/// - keyboard: Up and Down move, Enter picks, Escape closes (the menu's Escape closes the top layer).
/// Gothic by default; <see cref="Mono"/> in a property row (its values are mono). Values are strings. Prefer
/// <see cref="PicassoSegmented"/> for five choices or fewer.
/// </summary>
public sealed class PicassoDropdown : Sandbox.UI.Panel
{
	const int SearchFrom = 8;
	const int MostRecent = 3;

	Sandbox.UI.Panel _field;
	Sandbox.UI.Label _text;
	List<string> _values = new List<string>();
	List<string> _labels = new List<string>();
	List<string> _recent = new List<string>();

	PicassoPopover _popover;
	Sandbox.UI.Panel _list;
	PicassoTextField _search;
	string _query = "";
	string _typed = "";
	// The rows shown in the open list and their values, in order
	List<Sandbox.UI.Panel> _rows = new List<Sandbox.UI.Panel>();
	List<string> _rowValues = new List<string>();
	List<string> _rowLabels = new List<string>();
	int _highlight = -1;

	public string Value { get; private set; } = "";

	/// <summary>The value Reset puts back.</summary>
	public string Default { get; set; } = "";

	/// <summary>Called with the new value when you pick one.</summary>
	public System.Action<string> Changed { get; set; }

	/// <summary>Called when it opens, so the owner can close any other.</summary>
	public System.Action<PicassoDropdown> Opened { get; set; }

	public bool IsOpen => _popover is not null && _popover.IsOpen;

	/// <summary>Its value and list in mono type (a property row's values are mono); Gothic otherwise.</summary>
	public bool Mono
	{
		get => HasClass( "mono" );
		set => SetClass( "mono", value );
	}

	public PicassoDropdown()
	{
		AddClass( "picasso-dropdown" );

		_field = AddChild<Sandbox.UI.Panel>( "field" );
		_text = _field.AddChild( new Sandbox.UI.Label( "" ) );
		_text.AddClass( "text" );
		PicassoIcons.Add( _field, "chevron-down" ).AddClass( "chevron" );
		_field.AddEventListener( "onclick", Toggle );
	}

	public void Add( string value, string label )
	{
		_values.Add( value );
		_labels.Add( label );
		Show();
	}

	/// <summary>Takes every choice away (to list others).</summary>
	public void ClearChoices()
	{
		Close();
		_values.Clear();
		_labels.Clear();
		_recent.Clear();
		Show();
	}

	/// <summary>Shows a value; <paramref name="notify"/> also tells <see cref="Changed"/>.</summary>
	public void Set( string value, bool notify )
	{
		Value = value;
		Show();
		var changed = Changed;
		if ( notify && changed is not null ) changed( value );
	}

	/// <summary>Opens its list, as a click on it does (nothing when open).</summary>
	public void Open()
	{
		if ( !IsOpen ) Toggle();
	}

	public void Close()
	{
		if ( IsOpen ) _popover.Close();
		_popover = null;
		RemoveClass( "open" );
	}

	void Toggle()
	{
		if ( IsOpen )
		{
			Close();
			return;
		}

		_popover = PicassoPopover.Below( _field );
		_popover.AddClass( "dropdown-popover" );
		_popover.SetClass( "mono", Mono );
		// At least as wide as the control, lined up with its left edge (PicassoLayer.PlaceBeside), clear of the rail
		_popover.Style.MinWidth = Sandbox.UI.Length.Pixels( _field.Box.Rect.Width * ScaleFromScreen );
		var rail = PicassoWindowArea.For( this );
		if ( rail is not null ) _popover.MinLeft = rail();
		System.Func<string, bool> keys = Key;
		_popover.Keys = keys;
		System.Action closed = () => RemoveClass( "open" );
		_popover.Layer.Closed = closed;
		AddClass( "open" );

		_search = null;
		_query = "";
		_typed = "";
		if ( _values.Count >= SearchFrom )
		{
			var field = _popover.AddChild<Sandbox.UI.Panel>( "picasso-search-field" );
			PicassoIcons.Add( field, "search" );
			_search = field.AddChild( new PicassoTextField() );
			_search.AddClass( "picasso-search" );
			_search.Placeholder = "Type to filter";
			_search.Keys = keys;
		}
		_list = _popover.AddChild<Sandbox.UI.Panel>( "dropdown-list picasso-scroll" );
		Rebuild();
		if ( _search is not null ) _search.Focus();
		else
		{
			_popover.AcceptsFocus = true;
			_popover.Focus();
		}

		var opened = Opened;
		if ( opened is not null ) opened( this );
	}

	// The list for the current search: recent picks first (when it's long and nothing is typed), then every match
	void Rebuild()
	{
		_list.DeleteChildren( true );
		_rows.Clear();
		_rowValues.Clear();
		_rowLabels.Clear();

		if ( _query == "" && _values.Count >= SearchFrom && _recent.Count > 0 )
		{
			_list.AddChild( new Sandbox.UI.Label( "Recent" ) ).AddClass( "list-heading" );
			foreach ( var value in _recent )
			{
				var i = _values.IndexOf( value );
				if ( i >= 0 ) Row( i );
			}
			_list.AddChild( new Sandbox.UI.Label( "All" ) ).AddClass( "list-heading" );
		}

		for ( int i = 0; i < _values.Count; i++ )
		{
			if ( _query != "" && !_labels[i].ToLowerInvariant().Contains( _query ) ) continue;
			Row( i );
		}

		if ( _rows.Count == 0 ) _list.AddChild( new Sandbox.UI.Label( "No matches for \"" + _query + "\"" ) ).AddClass( "list-empty" );

		_highlight = _rowValues.IndexOf( Value );
		if ( _highlight < 0 && _rows.Count > 0 && _query != "" ) _highlight = 0;
		Highlight();
	}

	void Row( int index )
	{
		var value = _values[index];
		var label = _labels[index];
		var row = _list.AddChild<Sandbox.UI.Panel>( "option" );
		// Its text in pieces round the typed letters: the whole option is the tooltip when the last piece is cut
		row.AddClass( "picasso-clip-joined" );
		row.SetClass( "selected", value == Value );

		// The typed letters in gold
		var at = _query == "" ? -1 : label.ToLowerInvariant().IndexOf( _query );
		if ( at < 0 ) row.AddChild( new Sandbox.UI.Label( label ) ).AddClass( "option-text" );
		else
		{
			if ( at > 0 ) row.AddChild( new Sandbox.UI.Label( label.Substring( 0, at ) ) ).AddClass( "option-text" );
			row.AddChild( new Sandbox.UI.Label( label.Substring( at, _query.Length ) ) ).AddClass( "option-text match" );
			var end = at + _query.Length;
			if ( end < label.Length ) row.AddChild( new Sandbox.UI.Label( label.Substring( end ) ) ).AddClass( "option-text" );
		}

		System.Action pick = () => Pick( value );
		row.AddEventListener( "onclick", pick );
		_rows.Add( row );
		_rowValues.Add( value );
		_rowLabels.Add( label );
	}

	void Highlight()
	{
		for ( int i = 0; i < _rows.Count; i++ ) _rows[i].SetClass( "highlight", i == _highlight );
		if ( _highlight >= 0 && _highlight < _rows.Count ) ScrollToRow( _rows[_highlight] );
	}

	// Keeps a row inside the list's view
	void ScrollToRow( Sandbox.UI.Panel row )
	{
		var view = _list.Box.Rect;
		var rect = row.Box.Rect;
		if ( view.Height <= 0f ) return;
		var offset = _list.ScrollOffset;
		if ( rect.Top < view.Top ) offset.y -= view.Top - rect.Top;
		else if ( rect.Bottom > view.Bottom ) offset.y += rect.Bottom - view.Bottom;
		else return;
		_list.ScrollOffset = offset;
	}

	void Pick( string value )
	{
		Close();
		_recent.Remove( value );
		_recent.Insert( 0, value );
		while ( _recent.Count > MostRecent ) _recent.RemoveAt( _recent.Count - 1 );
		if ( value != Value ) Set( value, true );
	}

	void Show()
	{
		var picked = _values.IndexOf( Value );
		// Cut with an ellipsis when long: PicassoTooltip shows the whole on hover
		_text.Text = picked >= 0 ? _labels[picked] : Value;
	}

	/// <summary>Up, Down, Enter and (without a search field) a letter to jump to, while its list is open; true when it used the key.</summary>
	public bool Key( string button )
	{
		if ( !IsOpen ) return false;
		if ( _search is null && button.Length == 1 && char.IsLetterOrDigit( button[0] ) )
		{
			Jump( button[0] );
			return true;
		}
		if ( button == "down" || button == "up" )
		{
			if ( _rows.Count == 0 ) return true;
			_highlight = button == "down" ? Math.Min( _highlight + 1, _rows.Count - 1 ) : Math.Max( _highlight - 1, 0 );
			Highlight();
			return true;
		}
		if ( button == "enter" || button == "return" || button == "keypadenter" )
		{
			if ( _highlight >= 0 && _highlight < _rowValues.Count ) Pick( _rowValues[_highlight] );
			return true;
		}
		return false;
	}

	// The next row after the highlighted one whose label starts with `letter` (round to the top)
	void Jump( char letter )
	{
		var wanted = char.ToLowerInvariant( letter );
		for ( int step = 1; step <= _rows.Count; step++ )
		{
			var i = (_highlight + step + _rows.Count) % _rows.Count;
			var label = _rowLabels[i];
			if ( label.Length == 0 || char.ToLowerInvariant( label[0] ) != wanted ) continue;
			_highlight = i;
			Highlight();
			return;
		}
	}

	public override void Tick()
	{
		base.Tick();
		if ( !IsOpen )
		{
			if ( HasClass( "open" ) ) RemoveClass( "open" );
			return;
		}

		// Keys typed in the open list: the popover (or its search field) has the keyboard
		if ( _search is null ) return;
		var typed = _search.Text ?? "";
		if ( typed == _typed ) return;
		_typed = typed;
		_query = typed.Trim().ToLowerInvariant();
		Rebuild();
	}
}
