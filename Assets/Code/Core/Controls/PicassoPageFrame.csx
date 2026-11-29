/// <summary>
/// The frame every page sits in: a 520px panel down the right side of the screen.
/// - Header: the page title over a short hairline that grows in, the page's icon tools on the right
///   (<see cref="Tools"/>: at most two, plus the … menu of everything less used, see <see cref="AddMore"/>), the close
///   icon at its top right (<see cref="AddClose"/>), and the section's name in huge thin capitals behind it, low
///   contrast and clipped to the header (<see cref="PicassoMotion.AddDisplay"/>).
/// - A help line under it: what to do next, one sentence (<see cref="SetHelp"/>; hidden while empty).
/// - The search field under that (Ctrl+F or / focuses it; the page reads <see cref="SearchChanged"/>).
/// - A scrolling body (<see cref="Body"/>, padding 24) with a thin visible scrollbar.
/// - A footer (72px, <see cref="Footer"/>) with the actions, the primary on the right; hidden while empty.
/// Enter ("switching on"): x +24→0 with opacity (300ms) while the frame's top and left hairlines draw in (200ms),
/// then the first 8 rows fade up 20ms apart (<see cref="PicassoMotion.Stagger"/>), the title flickers; exit: x +16 and
/// fade (200ms) via <see cref="Leave"/>.
/// </summary>
public sealed class PicassoPageFrame : Sandbox.UI.Panel
{
	const float ExitSeconds = 0.2f;

	Sandbox.UI.Panel _header;
	Sandbox.UI.Label _title;
	Sandbox.UI.Label _help;
	Sandbox.UI.TextEntry _search;
	string _query = "";
	string _typed = "";
	bool _staggered;
	float _leftAt = -1f;

	public Sandbox.UI.Panel Tools { get; private set; }
	public Sandbox.UI.Panel Body { get; private set; }
	public Sandbox.UI.Panel Footer { get; private set; }

	/// <summary>Told the search text (lower case, trimmed) as it changes.</summary>
	public System.Action<string> SearchChanged { get; set; }

	/// <param name="search">The search field's placeholder ("Search parts"), or "" for none.</param>
	public PicassoPageFrame( string title, string search )
	{
		AddClass( "picasso-page" );

		var header = AddChild<Sandbox.UI.Panel>( "page-header" );
		_header = header;
		var titles = header.AddChild<Sandbox.UI.Panel>( "page-titles" );
		_title = titles.AddChild( new Sandbox.UI.Label( title ) );
		_title.AddClass( "page-title" );
		titles.AddChild<Sandbox.UI.Panel>( "page-hairline" );
		Tools = header.AddChild<Sandbox.UI.Panel>( "page-tools" );
		// The section's name: the page's first title (titles of what is open inside it come and go over it)
		PicassoMotion.AddDisplay( header, title );

		_help = AddChild( new Sandbox.UI.Label( "" ) );
		_help.AddClass( "page-help" );
		_help.AddClass( "hidden" );
		if ( search != "" )
		{
			var field = AddChild<Sandbox.UI.Panel>( "picasso-search-field" );
			PicassoIcons.Add( field, "search" );
			_search = field.AddChild( new Sandbox.UI.TextEntry() );
			_search.AddClass( "picasso-search" );
			_search.Placeholder = search;
			field.AddChild( new Sandbox.UI.Label( "Ctrl+F" ) ).AddClass( "picasso-kbd" );
		}

		Body = AddChild<Sandbox.UI.Panel>( "page-body picasso-scroll" );
		Footer = AddChild<Sandbox.UI.Panel>( "page-footer" );
		PicassoMotion.AddFrameEdges( this );
	}

	/// <summary>Puts the close icon at the header's right end, after the tools (folds the section away).</summary>
	public void AddClose( System.Action close )
	{
		_header.AddChild( new PicassoIconButton( "close", "Close", "Esc", close ) ).AddClass( "page-close" );
	}

	/// <summary>The help line under the title: what to do next, one sentence ("" hides it).</summary>
	public void SetHelp( string text )
	{
		text ??= "";
		if ( _help.Text != text ) _help.Text = text;
		_help.SetClass( "hidden", text == "" );
	}

	/// <summary>
	/// Puts the … icon in the header's tools: a click opens a menu that <paramref name="fill"/> fills each time (the
	/// page's less used actions: code, import, reference …), so the header keeps at most two icons of its own.
	/// </summary>
	public PicassoIconButton AddMore( System.Action<PicassoContextMenu> fill )
	{
		PicassoIconButton more = null;
		System.Action open = () =>
		{
			var menu = PicassoContextMenu.OpenAt( this, Mouse.Position );
			if ( fill is not null ) fill( menu );
		};
		more = Tools.AddChild( new PicassoIconButton( "more", "More", "", open ) );
		return more;
	}

	public string Title
	{
		get => _title.Text;
		set
		{
			if ( _title.Text == value ) return;
			_title.Text = value;
			PicassoMotion.Flicker( _title );
		}
	}

	/// <summary>The search text, lower case.</summary>
	public string Query => _query;

	/// <summary>Puts the keyboard in the search field (Ctrl+F, /); false when the page has none.</summary>
	public bool FocusSearch()
	{
		if ( _search is null ) return false;
		_search.Focus();
		return true;
	}

	public void ClearSearch()
	{
		if ( _search is not null ) _search.Text = "";
	}

	/// <summary>Plays the exit, then deletes the frame.</summary>
	public void Leave()
	{
		if ( _leftAt >= 0f ) return;
		_leftAt = RealTime.Now;
		AddClass( "leaving" );
	}

	public bool IsLeaving => _leftAt >= 0f;

	public override void Tick()
	{
		base.Tick();
		if ( _leftAt >= 0f && RealTime.Now - _leftAt > ExitSeconds )
		{
			// Deferred: deleting itself immediately here would let the engine's tick go on with a dead panel
			Delete( false );
			return;
		}

		// The page fills its body after building the frame: its first rows stagger in on the first frame
		if ( !_staggered )
		{
			_staggered = true;
			PicassoMotion.Stagger( Body );
		}
		Footer.SetClass( "empty", !Footer.HasChildren );

		if ( _search is null ) return;
		var typed = _search.Text ?? "";
		if ( typed == _typed ) return;
		_typed = typed;
		var query = typed.Trim().ToLowerInvariant();
		if ( query == _query ) return;

		_query = query;
		var changed = SearchChanged;
		if ( changed is not null ) changed( query );
	}
}
