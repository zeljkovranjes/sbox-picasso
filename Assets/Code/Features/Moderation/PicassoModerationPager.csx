/// <summary>
/// Turning the pages of a list the server hands out with keyset cursors: ‹ 31–60 › under the list ("31–42 of 42" on the
/// last page; the server sends no total before that). It keeps the cursors (<see cref="PicassoModerationPages"/>) and
/// how many rows each page seen held; the list asks <see cref="Query"/>, then tells <see cref="Answered"/> the next
/// page's cursor and its row count. A list of one page shows no pager. <see cref="Turned"/> runs when a page is turned.
/// </summary>
public sealed class PicassoModerationPager : Sandbox.UI.Panel
{
	PicassoModerationPages _pages = new PicassoModerationPages();
	List<int> _counts = new List<int>();
	PicassoIconButton _back;
	PicassoIconButton _forward;
	Sandbox.UI.Label _label;

	public System.Action Turned { get; set; }

	public PicassoModerationPager()
	{
		AddClass( "mod-pager" );
		System.Action back = () => Turn( -1 );
		System.Action forward = () => Turn( 1 );
		_back = AddChild( new PicassoIconButton( "chevron-left", "Previous page", "", back ) );
		_label = AddChild( new Sandbox.UI.Label( "" ) );
		_label.AddClass( "pager-label" );
		_forward = AddChild( new PicassoIconButton( "chevron-right", "Next page", "", forward ) );
		Show( 0 );
	}

	/// <summary>The cursor to ask ("" for the first page).</summary>
	public string Cursor => _pages.Cursor;

	/// <summary>The query part for the cursor ("cur=…" or "").</summary>
	public string Query => _pages.Cursor == "" ? "" : "cur=" + _pages.Cursor;

	/// <summary>The page asked came: <paramref name="next"/> is the next page's cursor ("" for none), <paramref name="count"/> its rows.</summary>
	public void Answered( string next, int count )
	{
		_pages.Answered( next );
		var page = _pages.Page;
		while ( _counts.Count <= page ) _counts.Add( 0 );
		_counts[page] = count;
		Show( count );
	}

	/// <summary>Back to the first page (a new filter).</summary>
	public void Reset()
	{
		_pages.Reset();
		_counts.Clear();
		Show( 0 );
	}

	void Turn( int step )
	{
		var turned = step > 0 ? _pages.Forward() : _pages.Back();
		if ( !turned ) return;
		var page = _pages.Page;
		Show( page < _counts.Count ? _counts[page] : 0 );
		var told = Turned;
		if ( told is not null ) told.Invoke();
	}

	void Show( int count )
	{
		var first = 0;
		for ( int i = 0; i < _pages.Page && i < _counts.Count; i++ ) first += _counts[i];
		var last = first + count;
		_label.Text = count <= 0 ? "PAGE " + (_pages.Page + 1)
			: (first + 1) + "-" + last + (_pages.HasNext ? "" : " of " + last);
		_back.SetEnabled( _pages.HasPrevious, "This is the first page" );
		_forward.SetEnabled( _pages.HasNext, "This is the last page" );
		SetClass( "single", !_pages.HasPrevious && !_pages.HasNext );
	}
}
