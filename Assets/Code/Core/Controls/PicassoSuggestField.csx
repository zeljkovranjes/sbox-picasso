/// <summary>
/// A field that suggests as you type: 120 ms after the last key (and once when it gets the focus while empty, so the
/// owner can offer its defaults) it asks its owner (<see cref="Asked"/>) and shows up to 8 rows under it: a picture
/// (a player's avatar, a model's thumbnail, a cosmetic's icon, a game's logo, or a line icon), the name with the typed
/// part in full white, and a second line. Answers for older text are ignored. Up and Down move the highlight, Enter or
/// Tab pick it, Escape closes the list (and only that); the mouse picks too. Enter with no list hands over the text
/// (<see cref="Entered"/>). The picked name stays in the field when <see cref="KeepText"/>, else the field clears.
/// The rows come from the owner, so anything with a picture can be suggested (players, models, cosmetics, games).
/// </summary>
public sealed class PicassoSuggestField : Sandbox.UI.Panel
{
	const string StyleSheetPath = "/Code/Core/Controls/PicassoSuggestField.scss";
	const float Delay = 0.12f;
	const int MostShown = 8;

	PicassoUserPickerField _field;
	PicassoPopover _popover;
	Sandbox.UI.Panel _list;
	List<PicassoSuggestion> _items = new List<PicassoSuggestion>();
	List<Sandbox.UI.Panel> _rows = new List<Sandbox.UI.Panel>();
	int _highlight = -1;
	string _typed = "";
	float _typedAt = -1f;
	string _asked = "-";
	bool _focused;

	/// <summary>Told the text to suggest for (trimmed; "" when the field took the focus empty); answer with <see cref="Show"/>.</summary>
	public System.Action<string> Asked { get; set; }

	/// <summary>Told the row picked.</summary>
	public System.Action<PicassoSuggestion> Picked { get; set; }

	/// <summary>Told the text (trimmed) when Enter is pressed with no row to pick.</summary>
	public System.Action<string> Entered { get; set; }

	/// <summary>Shown when the owner has nothing for the text.</summary>
	public string Empty { get; set; } = "Nothing matches";

	/// <summary>Whether the picked name stays in the field (a choice shown); false clears it for the next one.</summary>
	public bool KeepText { get; set; }

	public PicassoSuggestField( string placeholder )
	{
		AddClass( "picasso-suggest" );
		StyleSheet.Load( StyleSheetPath );
		PicassoIcons.Add( this, "search" ).AddClass( "suggest-search-icon" );
		_field = AddChild( new PicassoUserPickerField() );
		_field.AddClass( "picasso-field" );
		_field.AddClass( "suggest-field" );
		_field.Placeholder = placeholder ?? "";
		System.Func<string, bool> keys = Key;
		_field.Keys = keys;
	}

	/// <summary>The text typed.</summary>
	public string Text
	{
		get => _field.Text ?? "";
		set
		{
			_field.Text = value ?? "";
			_typed = _field.Text;
			_typedAt = -1f;
		}
	}

	/// <summary>Takes at most <paramref name="most"/> characters.</summary>
	public void Limit( int most ) => _field.MaxLength = most;

	public bool IsOpen => _popover is not null && _popover.IsOpen;

	public void FocusField() => _field.Focus();

	/// <summary>The owner's rows for <paramref name="asked"/> (at most 8 shown). An answer for text no longer typed is ignored.</summary>
	public void Show( string asked, List<PicassoSuggestion> items )
	{
		if ( (asked ?? "") != _asked ) return;
		_items.Clear();
		if ( items is not null )
		{
			for ( int i = 0; i < items.Count && _items.Count < MostShown; i++ )
				if ( items[i] is not null ) _items.Add( items[i] );
		}
		_highlight = _items.Count > 0 ? 0 : -1;
		Build();
	}

	public override void Tick()
	{
		base.Tick();
		// Debounced: strings compared, nothing made until typing stops
		var text = _field.Text ?? "";
		if ( text != _typed )
		{
			_typed = text;
			_typedAt = RealTime.Now;
		}
		var focused = _field.HasFocus;
		if ( focused && !_focused && text.Trim() == "" ) Lookup( "" );
		_focused = focused;
		if ( _typedAt < 0f || RealTime.Now - _typedAt < Delay ) return;
		_typedAt = -1f;
		Lookup( text.Trim() );
	}

	void Lookup( string typed )
	{
		if ( typed == "" && !_field.HasFocus )
		{
			_asked = "-";
			Close();
			return;
		}
		_asked = typed;
		var asked = Asked;
		if ( asked is not null ) asked.Invoke( typed );
	}

	// The list under the field: the rows, or the empty line
	void Build()
	{
		if ( !IsOpen )
		{
			_popover = PicassoPopover.Below( this );
			_popover.AddClass( "suggest-popover" );
			_popover.StyleSheet.Load( StyleSheetPath );
			_list = _popover.AddChild<Sandbox.UI.Panel>( "suggest-list" );
		}
		_list.DeleteChildren( true );
		_rows.Clear();
		if ( _items.Count == 0 )
		{
			_list.AddChild( new Sandbox.UI.Label( Empty ) ).AddClass( "suggest-state" );
			return;
		}
		for ( int i = 0; i < _items.Count; i++ ) _rows.Add( AddRow( i, _items[i] ) );
		MarkHighlight();
	}

	Sandbox.UI.Panel AddRow( int index, PicassoSuggestion item )
	{
		var row = _list.AddChild<Sandbox.UI.Panel>( "suggest-row" );
		if ( (item.Picture ?? "") != "" )
		{
			var picture = row.AddChild<Sandbox.UI.Panel>( "suggest-picture" );
			picture.SetClass( "round", item.Round );
			picture.Style.SetBackgroundImage( item.Picture );
		}
		else PicassoIcons.Add( row, (item.Icon ?? "") != "" ? item.Icon : "search" ).AddClass( "suggest-icon" );
		var words = row.AddChild<Sandbox.UI.Panel>( "suggest-words" );
		var name = words.AddChild<Sandbox.UI.Panel>( "suggest-name picasso-clip-joined" );
		var text = item.Name ?? "";
		var at = _asked == "" ? -1 : text.ToLowerInvariant().IndexOf( _asked.ToLowerInvariant() );
		var length = _asked.Length;
		if ( at < 0 ) name.AddChild( new Sandbox.UI.Label( text ) );
		else
		{
			if ( at > 0 ) name.AddChild( new Sandbox.UI.Label( text.Substring( 0, at ) ) );
			name.AddChild( new Sandbox.UI.Label( text.Substring( at, length ) ) ).AddClass( "matched" );
			if ( at + length < text.Length ) name.AddChild( new Sandbox.UI.Label( text.Substring( at + length ) ) );
		}
		if ( (item.Sub ?? "") != "" ) PicassoText.Clip( words.AddChild( new Sandbox.UI.Label( item.Sub ) ) ).AddClass( "suggest-sub" );
		System.Action pick = () => Pick( index );
		row.AddEventListener( "onclick", pick );
		return row;
	}

	void MarkHighlight()
	{
		for ( int i = 0; i < _rows.Count; i++ ) _rows[i].SetClass( "highlight", i == _highlight );
	}

	bool Key( string button )
	{
		var open = IsOpen;
		if ( button == "escape" )
		{
			if ( !open ) return false;
			Close();
			return true;
		}
		if ( button == "down" || button == "up" )
		{
			if ( !open || _items.Count == 0 ) return open;
			var step = button == "down" ? 1 : -1;
			_highlight = Math.Clamp( _highlight + step, 0, _items.Count - 1 );
			MarkHighlight();
			return true;
		}
		if ( button == "enter" || button == "tab" )
		{
			if ( open && _highlight >= 0 && _highlight < _items.Count )
			{
				Pick( _highlight );
				return true;
			}
			if ( button == "tab" ) return open;
			_typedAt = -1f;
			Close();
			var entered = Entered;
			if ( entered is not null ) entered.Invoke( (_field.Text ?? "").Trim() );
			return true;
		}
		return false;
	}

	void Pick( int index )
	{
		if ( index < 0 || index >= _items.Count ) return;
		var item = _items[index];
		Close();
		_field.Text = KeepText ? item.Name ?? "" : "";
		_typed = _field.Text;
		_typedAt = -1f;
		var picked = Picked;
		if ( picked is not null ) picked.Invoke( item );
	}

	/// <summary>Closes the list.</summary>
	public void Close()
	{
		if ( IsOpen ) _popover.Close();
		_popover = null;
		_rows.Clear();
		_highlight = -1;
	}

	/// <summary>Moves the highlight as Up/Down would and picks as Enter would (probes): "down", "up", "enter", "tab", "escape".</summary>
	public bool Press( string button ) => Key( button );
}
