/// <summary>
/// The workshop's search in the window's strip: one field where free words and filters (<c>author:… kind:…
/// effect:halo</c>, see <see cref="PicassoShareSearch"/>) are typed, with suggestions as you type (↑ ↓ move, Enter or
/// Tab takes one, the typed part underlined), and a filter button that opens the filter sheet under it: quick filters,
/// then every key to start typing. The active filters show as chips (<see cref="Chips"/>, which the page puts over the
/// grid), each with a remove button, and "Clear all". "Fits my character" (on by default, kept in
/// <c>workshop/formodel</c>) is the page's switch in the kind column: it hides outfits made on another character and
/// view model skins for other arms. Filtering runs over the listing you hold: nothing is sent.
/// </summary>
public sealed class PicassoWorkshopFilterBar : Sandbox.UI.Panel
{
	PicassoWorkshopSystem _workshop;
	PicassoShareSearch _search = new PicassoShareSearch();
	PicassoWorkshopSearchBox _box;
	PicassoIconButton _filterButton;
	Sandbox.UI.Panel _chips;
	Sandbox.UI.Panel _suggestions;
	Sandbox.UI.Panel _sheet;
	PicassoIconButton _clearButton;
	List<PicassoShareSuggestion> _found = new List<PicassoShareSuggestion>();
	List<PicassoShareToken> _tokens = new List<PicassoShareToken>();
	string _shownText = "";
	int _highlight;
	bool _fits;

	/// <summary>Goes up whenever the search changes.</summary>
	public int Changes { get; private set; }

	/// <summary>The search as typed.</summary>
	public string Text => _box.Text ?? "";

	/// <summary>"Fits my character": only what fits the character and the arms you play now.</summary>
	public bool FitsMine => _fits;

	/// <summary>The active filters as chips (the page places them over the grid; hidden while there are none).</summary>
	public Sandbox.UI.Panel Chips => _chips;

	public PicassoWorkshopFilterBar( PicassoWorkshopSystem workshop )
	{
		_workshop = workshop;
		AddClass( "filter-bar" );

		var row = AddChild<Sandbox.UI.Panel>( "search-row" );
		var field = row.AddChild<Sandbox.UI.Panel>( "picasso-search-field" );
		PicassoIcons.Add( field, "search" );
		_box = field.AddChild( new PicassoWorkshopSearchBox() );
		_box.AddClass( "picasso-search" );
		_box.Placeholder = "Search the workshop";
		System.Action<PicassoKey> key = OnKey;
		_box.KeyTyped = key;
		field.AddChild( new Sandbox.UI.Label( "Ctrl+F" ) ).AddClass( "picasso-kbd" );
		System.Action clear = Clear;
		_clearButton = field.AddChild( new PicassoIconButton( "clear", "Clear the search", "", clear ) );
		_clearButton.AddClass( "search-clear" );
		System.Action toggle = ToggleSheet;
		_filterButton = row.AddChild( new PicassoIconButton( "filter", "Filters", "", toggle ) );

		_suggestions = AddChild<Sandbox.UI.Panel>( "suggestions" );
		_chips = AddChild<Sandbox.UI.Panel>( "chips" );
		_fits = PicassoUiMemory.Get( "workshop/formodel", "on" ) == "on";
		BuildSheet();
		// The search you left, without opening its suggestions
		_box.Text = PicassoUiMemory.Get( "workshop/search", "" );
		_shownText = Text;
		ShowTokens();
		ShowSuggestions();
	}

	// The filter sheet: quick filters, then every key to start typing one
	void BuildSheet()
	{
		_sheet = AddChild<Sandbox.UI.Panel>( "filter-sheet" );
		_sheet.AddClass( "hidden" );
		_sheet.AddChild( new Sandbox.UI.Label( "Quick filters" ) ).AddClass( "sheet-heading" );
		var quick = _sheet.AddChild<Sandbox.UI.Panel>( "quick" );
		Quick( quick, "Weapon I hold", "weapon:held" );
		Quick( quick, "What I wear", "cosmetic:worn" );
		Quick( quick, "Has code", "code:yes" );
		Quick( quick, "Score 5+", "votes:5" );
		Quick( quick, "This week", "within:week" );
		_sheet.AddChild( new Sandbox.UI.Label( "Filter by" ) ).AddClass( "sheet-heading" );
		var keys = _sheet.AddChild<Sandbox.UI.Panel>( "quick" );
		foreach ( var name in _search.Keys ) Quick( keys, name, name + ":" );
	}

	void ToggleSheet()
	{
		var open = _sheet.HasClass( "hidden" );
		_sheet.SetClass( "hidden", !open );
		_filterButton.Active = open;
	}

	void Quick( Sandbox.UI.Panel row, string label, string token )
	{
		var chip = row.AddChild( new Sandbox.UI.Label( label ) );
		chip.AddClass( "chip" );
		chip.AddClass( "plain" );
		chip.Tooltip = token;
		chip.TooltipClass = "picasso-tooltip";
		System.Action add = () => AddToken( token );
		chip.AddEventListener( "onclick", add );
	}

	/// <summary>Adds <paramref name="token"/> to the search ("key:value" replaces that key's filter; "key:" starts typing one).</summary>
	public void AddToken( string token )
	{
		var text = Text;
		var colon = token.IndexOf( ':' );
		var key = colon > 0 ? token.Substring( 0, colon ) : "";
		if ( key != "" && colon < token.Length - 1 )
		{
			foreach ( var old in _search.Tokens( text ) )
			{
				if ( old.Key != key ) continue;
				text = _search.Without( text, old );
				break;
			}
		}
		text = text.TrimEnd();
		_box.Text = (text == "" ? "" : text + " ") + token + (colon == token.Length - 1 ? "" : " ");
		_box.Focus();
	}

	/// <summary>Turns "Fits my character" on or off (kept for next time).</summary>
	public void SetFits( bool on )
	{
		if ( on == _fits ) return;
		_fits = on;
		PicassoUiMemory.Set( "workshop/formodel", on ? "on" : "off" );
		Changes++;
	}

	/// <summary>Fills <paramref name="query"/>'s search filters.</summary>
	public void Fill( PicassoShareQuery query ) => _search.Fill( _tokens, query );

	/// <summary>Puts the cursor in the search.</summary>
	public void FocusSearch() => _box.Focus();

	/// <summary>Empties the search.</summary>
	public void Clear() => _box.Text = "";

	public override void Tick()
	{
		base.Tick();
		var text = Text;
		if ( text == _shownText ) return;
		_shownText = text;
		PicassoUiMemory.Set( "workshop/search", text );
		ShowTokens();
		_search.Suggest( text, _workshop.Vocabulary, _found );
		_highlight = 0;
		ShowSuggestions();
		Changes++;
	}

	void ShowTokens()
	{
		_tokens = _search.Tokens( Text );
		_chips.DeleteChildren( true );
		_clearButton.SetClass( "hidden", Text == "" );
		var any = false;
		foreach ( var token in _tokens )
		{
			if ( token.Key == "" || token.Value == "" ) continue;
			any = true;
			var chip = _chips.AddChild<Sandbox.UI.Panel>( "chip" );
			chip.AddChild( new Sandbox.UI.Label( token.Key + ": " + token.Value ) );
			var gone = token;
			System.Action drop = () => _box.Text = _search.Without( Text, gone );
			chip.AddChild( new PicassoIconButton( "remove", "Remove this filter", "", drop ) );
		}
		_chips.SetClass( "hidden", !any );
		if ( !any ) return;
		var clear = _chips.AddChild( new Sandbox.UI.Label( "Clear all" ) );
		clear.AddClass( "chip-clear" );
		System.Action clearAll = () => _box.Text = "";
		clear.AddEventListener( "onclick", clearAll );
	}

	void ShowSuggestions()
	{
		_suggestions.DeleteChildren( true );
		_suggestions.SetClass( "hidden", _found.Count == 0 );
		for ( int i = 0; i < _found.Count; i++ )
		{
			var found = _found[i];
			var row = _suggestions.AddChild<Sandbox.UI.Panel>( "suggestion" );
			row.SetClass( "on", i == _highlight );
			var label = found.Label;
			var start = Math.Clamp( found.MatchStart, 0, label.Length );
			var end = Math.Clamp( found.MatchStart + found.MatchLength, start, label.Length );
			row.AddChild( new Sandbox.UI.Label( label.Substring( 0, start ) ) );
			row.AddChild( new Sandbox.UI.Label( label.Substring( start, end - start ) ) ).AddClass( "match" );
			row.AddChild( new Sandbox.UI.Label( label.Substring( end ) ) );
			System.Action take = () => Take( found );
			row.AddEventListener( "onclick", take );
		}
	}

	void Take( PicassoShareSuggestion suggestion )
	{
		_box.Text = _search.Complete( Text, suggestion );
		_found.Clear();
		ShowSuggestions();
		_box.Focus();
	}

	void OnKey( PicassoKey key )
	{
		if ( _found.Count == 0 ) return;
		if ( key.Button == "down" || key.Button == "up" )
		{
			_highlight = (_highlight + (key.Button == "down" ? 1 : _found.Count - 1)) % _found.Count;
			ShowSuggestions();
			key.Used = true;
		}
		else if ( key.Button == "enter" || key.Button == "tab" )
		{
			Take( _found[_highlight] );
			key.Used = true;
		}
		else if ( key.Button == "escape" )
		{
			_found.Clear();
			ShowSuggestions();
			key.Used = true;
		}
	}

	/// <summary>Closes the suggestions and the filter sheet; false when neither was open.</summary>
	public bool Dismiss()
	{
		var open = _found.Count > 0 || !_sheet.HasClass( "hidden" );
		_found.Clear();
		ShowSuggestions();
		_sheet.AddClass( "hidden" );
		_filterButton.Active = false;
		return open;
	}
}
