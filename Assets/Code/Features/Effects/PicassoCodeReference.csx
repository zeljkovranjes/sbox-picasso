/// <summary>
/// The language's reference, a pane inside the code editor's window beside the code (F1 or the Reference tool): a
/// search box and every entry of <see cref="PicassoFxDocs"/> grouped by category in a list (guides first); the picked
/// one beside it with its signature, what it does and its example in colour. "Try on me" runs the example (the live
/// preview; hidden where the code open can't try examples, see <see cref="SetTryable"/>), "Insert" puts it into your
/// script at the caret. Both columns scroll (wheel or bar).
/// Escape (or F1, or the Reference tool) hides it.
/// </summary>
public sealed class PicassoCodeReference : Sandbox.UI.Panel
{
	const string StyleSheetPath = "/Code/Features/Effects/PicassoCodeReference.scss";
	PicassoFxDocs _docs;
	PicassoFxLibrary _library;
	PicassoFxHighlighter _highlighter;
	Sandbox.UI.TextEntry _search;
	Sandbox.UI.Panel _list;
	Sandbox.UI.Label _title;
	Sandbox.UI.Label _category;
	Sandbox.UI.Label _signature;
	Sandbox.UI.Label _summary;
	PicassoCodeEntry _example;
	PicassoButton _try;
	Sandbox.UI.Panel _page;
	string _shownSearch = null;
	string _key = "";
	bool _paintExample;
	bool _light;
	// The picked entry's row is scrolled into view over the next few frames: the first may still see the places the
	// rows had when the sheet was last laid out (hidden since, or scrolled without a layout), the next ones see fresh
	const int RevealFrames = 4;
	int _reveal;

	/// <summary>Puts an example's code into the script being edited.</summary>
	public System.Action<string> InsertExample { get; set; }

	/// <summary>Runs an example (the live preview).</summary>
	public System.Action<string> TryExample { get; set; }

	/// <summary>Shows "Try on me" with <paramref name="tip"/> as its tooltip, or hides it.</summary>
	public void SetTryable( bool tryable, string tip )
	{
		_try.SetClass( "hidden", !tryable );
		_try.Tooltip = tip ?? "";
	}

	public PicassoCodeReference( PicassoFxLibrary library, PicassoFxDocs docs )
	{
		_library = library;
		_docs = docs;
		_highlighter = new PicassoFxHighlighter( library );
		StyleSheet.Load( StyleSheetPath );
		AddClass( "code-reference" );

		var header = AddChild<Sandbox.UI.Panel>( "reference-header" );
		var heading = header.AddChild( new Sandbox.UI.Label( "Reference" ) );
		heading.AddClass( "reference-title" );
		var field = AddChild<Sandbox.UI.Panel>( "picasso-search-field" );
		field.AddClass( "reference-search-field" );
		PicassoIcons.Add( field, "search" );
		_search = field.AddChild( new Sandbox.UI.TextEntry() );
		_search.AddClass( "picasso-search" );
		_search.Placeholder = "Search names, words, examples";
		// Escape in the search (the engine's entry blurs and keeps it from the menu) closes the reference
		System.Action hide = Hide;
		_search.AddEventListener( "oncancel", hide );

		var columns = AddChild<Sandbox.UI.Panel>( "reference-columns" );
		_list = columns.AddChild<Sandbox.UI.Panel>( "reference-list picasso-scroll" );
		_page = columns.AddChild<Sandbox.UI.Panel>( "reference-page picasso-scroll" );
		_title = _page.AddChild( new Sandbox.UI.Label( "" ) );
		_title.AddClass( "page-title" );
		_category = _page.AddChild( new Sandbox.UI.Label( "" ) );
		_category.AddClass( "page-category" );
		_signature = _page.AddChild( new Sandbox.UI.Label( "" ) );
		_signature.AddClass( "page-signature" );
		_summary = _page.AddChild( new Sandbox.UI.Label( "" ) );
		_summary.AddClass( "page-summary" );
		var actions = _page.AddChild<Sandbox.UI.Panel>( "page-actions" );
		System.Action tryExample = Try;
		_try = actions.AddChild( new PicassoButton( "Try on me", "secondary", tryExample ) );
		_try.Tooltip = "Runs this example on your character";
		System.Action insertExample = Insert;
		actions.AddChild( new PicassoButton( "Insert", "secondary", insertExample ) ).Tooltip = "Puts this example into your script at the caret";
		_example = _page.AddChild( new PicassoCodeEntry() );
		_example.AddClass( "page-example" );
		_example.IsCode = false;
		_example.ReadOnly = true;
		_example.MakeCode();

		SetClass( "hidden", true );
	}

	public bool IsOpen => !HasClass( "hidden" );

	/// <summary>Opens the reference on <paramref name="key"/> (<c>Math.Sin</c>, <c>.Size</c>, ...), or where it was when null or unknown; the picked entry is scrolled into the list's view.</summary>
	public void Open( string key )
	{
		SetClass( "hidden", false );
		if ( key is not null && _docs.Find( key ) is not null ) ShowEntry( key );
		else if ( _key == "" && _docs.Entries.Count > 0 ) ShowEntry( _docs.Entries[0].Key );
		_reveal = RevealFrames;
	}

	public void Hide() => SetClass( "hidden", true );

	public override void Tick()
	{
		base.Tick();
		if ( !IsOpen ) return;
		var search = _search.Text ?? "";
		if ( search != _shownSearch )
		{
			_shownSearch = search;
			ShowList();
		}

		// The example's colours go on once its text is laid out, in the menu's theme
		var light = InLightTheme();
		if ( light != _light )
		{
			_light = light;
			_example.UsePalette( light );
			_paintExample = true;
		}

		if ( _paintExample )
		{
			_paintExample = false;
			var lexer = new PicassoFxLexer();
			lexer.Tolerant = true;
			lexer.Read( _example.Source );
			_example.Paint( _highlighter.Classify( _example.Source, lexer ), 0 );
		}

		if ( _reveal > 0 ) Reveal();
	}

	// The picked row scrolled into the list's view (screen pixels, as the list scrolls), once it has a place
	void Reveal()
	{
		Sandbox.UI.Panel picked = null;
		foreach ( var child in _list.Children ) if ( child.HasClass( "picked" ) ) picked = child;
		if ( picked is null )
		{
			_reveal = 0;
			return;
		}

		var view = _list.Box.Rect;
		var row = picked.Box.Rect;
		if ( view.Height <= 0f || row.Height <= 0f ) return;
		_reveal--;
		var scroll = _list.ScrollOffset.y;
		var top = row.Top - view.Top + scroll;
		if ( top < scroll ) scroll = top - row.Height;
		else if ( top + row.Height > scroll + view.Height ) scroll = top + row.Height * 2f - view.Height;
		else return;
		// A wheel's leftover glide would carry it off again
		_list.ScrollVelocity = Vector2.Zero;
		_list.ScrollOffset = new Vector2( 0f, MathF.Max( 0f, scroll ) );
	}

	bool InLightTheme()
	{
		for ( var panel = Parent; panel is not null; panel = panel.Parent )
		{
			if ( panel.HasClass( "theme-light" ) ) return true;
			if ( panel.HasClass( "theme-dark" ) ) return false;
		}
		return false;
	}

	// Every entry matching every word of the search, under its category
	void ShowList()
	{
		_list.DeleteChildren( true );
		var words = (_shownSearch ?? "").ToLowerInvariant().Split( ' ' );
		var category = "";
		var shown = 0;
		foreach ( var entry in _docs.Entries )
		{
			if ( !Matches( entry, words ) ) continue;
			if ( entry.Category != category )
			{
				category = entry.Category;
				var group = _list.AddChild( new Sandbox.UI.Label( category ) );
				group.AddClass( "list-group" );
			}

			string key = entry.Key;
			var row = _list.AddChild( new Sandbox.UI.Label( Title( entry ) ) );
			row.AddClass( "list-row" );
			row.SetClass( "picked", key == _key );
			System.Action pick = () => ShowEntry( key );
			row.AddEventListener( "onclick", pick );
			shown++;
		}

		if ( shown == 0 )
		{
			var none = _list.AddChild( new Sandbox.UI.Label( "Nothing matches" ) );
			none.AddClass( "list-group" );
		}
	}

	static bool Matches( PicassoFxDoc entry, string[] words )
	{
		var text = (entry.Key + " " + entry.Category + " " + entry.Signature + " " + entry.Summary).ToLowerInvariant();
		foreach ( var word in words )
		{
			if ( word.Length > 0 && text.IndexOf( word ) < 0 ) return false;
		}

		return true;
	}

	static string Title( PicassoFxDoc entry ) => entry.Key;

	void ShowEntry( string key )
	{
		var entry = _docs.Find( key );
		if ( entry is null ) return;
		_key = key;
		_title.Text = Title( entry );
		_category.Text = entry.Category;
		_signature.Text = entry.Signature;
		_summary.Text = entry.Summary;
		_example.LoadText( entry.Example );
		_paintExample = true;
		_page.ScrollOffset = new Vector2( 0, 0 );
		foreach ( var child in _list.Children )
		{
			if ( child is Sandbox.UI.Label row && child.HasClass( "list-row" ) ) row.SetClass( "picked", row.Text == key );
		}

		_reveal = RevealFrames;
	}

	void Try()
	{
		var entry = _docs.Find( _key );
		var tryExample = TryExample;
		if ( entry is not null && tryExample is not null ) tryExample.Invoke( entry.Example );
	}

	void Insert()
	{
		var entry = _docs.Find( _key );
		var insert = InsertExample;
		if ( entry is not null && insert is not null ) insert.Invoke( entry.Example );
	}
}
