/// <summary>
/// A titled run of properties that opens and closes from its header: a chevron, the name in secondary capitals, the
/// number of rows on the right, and a reset mark once a row in it changed. Search filtering hides the rows that don't
/// match (and opens every section with a match). Whether you left it open is remembered by its title
/// (<see cref="PicassoUiMemory"/>, "open/&lt;title&gt;"); <c>open</c> is only the first time's state.
/// </summary>
public sealed class PicassoPropertySection : Sandbox.UI.Panel
{
	Sandbox.UI.Panel _rows;
	Sandbox.UI.Label _count;
	PicassoIconButton _reset;
	string _searchText;
	int _shownCount = -1;

	public string Title { get; private set; }

	public List<PicassoPropertyRow> Rows { get; private set; } = new List<PicassoPropertyRow>();

	/// <summary>Called when the mouse comes over its title.</summary>
	public System.Action<PicassoPropertySection> Hovered { get; set; }

	/// <summary>Called when you open or close it.</summary>
	public System.Action<PicassoPropertySection> Toggled { get; set; }

	/// <summary>The panel its rows go in, for rows that aren't property rows (a strip of presets).</summary>
	public Sandbox.UI.Panel Content => _rows;

	public bool IsOpen => HasClass( "open" );

	public PicassoPropertySection( string title, bool open )
	{
		Title = title;
		_searchText = title.ToLowerInvariant();
		AddClass( "picasso-section" );
		SetClass( "open", PicassoUiMemory.GetFlag( MemoryKey(), open ) );

		var header = AddChild<Sandbox.UI.Panel>( "section-header" );
		PicassoIcons.Add( header, "chevron-right" ).AddClass( "section-chevron" );
		header.AddChild( new Sandbox.UI.Label( title ) ).AddClass( "section-title" );
		System.Action reset = ResetAll;
		_reset = header.AddChild( new PicassoIconButton( "reset", "Reset " + title, "", reset ) );
		_reset.AddClass( "section-reset" );
		_count = header.AddChild( new Sandbox.UI.Label( "" ) );
		_count.AddClass( "section-count" );
		_rows = AddChild<Sandbox.UI.Panel>( "section-rows" );

		System.Action toggle = () =>
		{
			SetOpen( !IsOpen );
			PicassoUiMemory.SetFlag( MemoryKey(), IsOpen );
			var toggled = Toggled;
			if ( toggled is not null ) toggled( this );
		};
		header.AddEventListener( "onclick", toggle );
		System.Action hover = () => { if ( Hovered is not null ) Hovered( this ); };
		header.AddEventListener( "onmouseover", hover );
	}

	public void SetOpen( bool open )
	{
		SetClass( "open", open );
	}

	string MemoryKey() => "open/" + Title;

	public PicassoPropertyRow Add( PicassoPropertyRow row )
	{
		_rows.AddChild( row );
		Rows.Add( row );
		return row;
	}

	/// <summary>Puts every row back to its default. A row's change may rebuild the page (this section deleted with it): the rows are walked from a copy and a deleted one is skipped.</summary>
	public void ResetAll()
	{
		var rows = new List<PicassoPropertyRow>( Rows );
		foreach ( var row in rows )
		{
			if ( !IsValid ) return;
			if ( row.IsValid() ) row.Reset();
		}
	}

	/// <summary>
	/// Shows the rows matching <paramref name="query"/> (lower case; "" shows all), or all of them when the section's
	/// title matches. Returns how many it shows.
	/// </summary>
	public int Filter( string query )
	{
		var all = query == "" || _searchText.Contains( query );
		var shown = 0;
		foreach ( var row in Rows )
		{
			var match = all || row.Matches( query );
			row.SetClass( "hidden", !match );
			if ( match ) shown++;
		}

		SetClass( "searching", query != "" );
		SetClass( "hidden", shown == 0 && Rows.Count > 0 );
		return shown;
	}

	public override void Tick()
	{
		base.Tick();
		if ( Rows.Count != _shownCount )
		{
			_shownCount = Rows.Count;
			_count.Text = Rows.Count > 0 ? Rows.Count.ToString() : "";
		}

		var changed = false;
		foreach ( var row in Rows )
		{
			if ( row.IsChanged )
			{
				changed = true;
				break;
			}
		}
		_reset.SetClass( "shown", changed );
	}
}
