/// <summary>
/// The Workshop's creator page (the strip's "Creator stats" tab), in the creator's gold: how your shares do over the
/// last 30 or 90 days. Totals over the range and all time; a line and area chart of uses and one of favourites (hover
/// a day for its count and date); a bar per item (press one for its own charts, Back returns); and where your items
/// are worn. Built by the page into its body when the tab shows; the range and the item open are remembered
/// (<c>workshop/creator-days</c>, <c>workshop/creator-item</c>). Its stats come from the cloud workshop
/// (<see cref="PicassoWorkshopSystem.CreatorStats"/>): asked once per range and item, kept until Refresh.
/// </summary>
public sealed class PicassoWorkshopCreator
{
	const string DaysMemory = "workshop/creator-days";
	const string ItemMemory = "workshop/creator-item";
	// Bars in the item chart before "and N more"
	const int MostBars = 12;

	PicassoWorkshopPage _page;
	PicassoWorkshopSystem _workshop;
	PicassoCreatorCharts _charts = new PicassoCreatorCharts();
	List<PicassoWorkshopChart> _shownCharts = new List<PicassoWorkshopChart>();
	int _days;
	string _item;

	public PicassoWorkshopCreator( PicassoWorkshopPage page, PicassoWorkshopSystem workshop )
	{
		_page = page;
		_workshop = workshop;
		_days = PicassoUiMemory.Get( DaysMemory, "30" ) == "90" ? 90 : 30;
		_item = PicassoUiMemory.Get( ItemMemory, "" );
	}

	/// <summary>The range shown, in days (30 or 90).</summary>
	public int Days => _days;

	/// <summary>The item whose own charts show ("" for all your items).</summary>
	public string Item => _item;

	/// <summary>Shows <paramref name="days"/> (30 or 90).</summary>
	public void ShowDays( int days )
	{
		_days = days == 90 ? 90 : 30;
		PicassoUiMemory.Set( DaysMemory, _days.ToString() );
		_page.ShowAgain();
	}

	/// <summary>Opens share <paramref name="id"/>'s own charts ("" back to all your items).</summary>
	public void ShowItem( string id )
	{
		_item = id ?? "";
		PicassoUiMemory.Set( ItemMemory, _item );
		_page.ShowAgain();
	}

	/// <summary>Every frame while shown: charts lay their lines out once their width is known.</summary>
	public void Tick()
	{
		foreach ( var chart in _shownCharts ) if ( chart.IsValid() ) chart.Tick();
	}

	/// <summary>The page into <paramref name="body"/>: as the stats stand (asked for once when not here yet).</summary>
	public void Build( Sandbox.UI.Panel body )
	{
		_shownCharts.Clear();
		var root = body.AddChild<Sandbox.UI.Panel>( "ws-creator" );
		if ( !_workshop.HasCreatorStats )
		{
			Header( root, null );
			Empty( root, "Stats come from the cloud workshop", "This workshop doesn't keep them: on the cloud workshop, your items' uses and favourites show here.", "", null );
			return;
		}
		var stats = _workshop.CreatorStats( _days, _item );
		var item = stats is null || _item == "" ? null : stats.Item( _item );
		Header( root, stats );
		if ( stats is null )
		{
			root.AddChild( new Sandbox.UI.Label( "Loading your stats" ) ).AddClass( "creator-note" );
			return;
		}
		if ( stats.Error != "" )
		{
			System.Action retry = () =>
			{
				_workshop.ForgetCreatorStats();
				_page.ShowAgain();
			};
			Empty( root, "No stats right now", stats.Error, "Try again", retry );
			return;
		}
		if ( _item == "" && stats.Totals.Items == 0 )
		{
			System.Action publish = () => _page.OpenPublish( "", "" );
			Empty( root, "Nothing published yet", "Publish something and see how many players use it, favourite it, and where they wear it.", "Publish", publish );
			return;
		}

		var today = _charts.DayNumber( stats.Today );
		var uses = _charts.Series( item is null ? stats.UsesByDay : item.UsesByDay, stats.Today, _days );
		var favourites = _charts.Series( item is null ? stats.FavouritesByDay : item.FavouritesByDay, stats.Today, _days );
		Totals( root, stats, item, uses, favourites );
		Chart( root, "Uses", "Players who wore, used or kept a copy, by the day they first did", uses, today, "use", "uses" );
		Chart( root, "Favourites", "Hearts given, by day (a heart taken back leaves its day)", favourites, today, "favourite", "favourites" );
		if ( item is null ) Items( root, stats );
		if ( item is null ) Where( root, stats );
		if ( stats.More ) root.AddChild( new Sandbox.UI.Label( "Your " + PicassoCreatorStats.MostItems + " newest items show; the totals count all of them." ) ).AddClass( "creator-note" );
	}

	// The title (or Back and the item's name), and the range switch at the right
	void Header( Sandbox.UI.Panel root, PicassoCreatorStats stats )
	{
		var head = root.AddChild<Sandbox.UI.Panel>( "creator-head" );
		var item = stats is null || _item == "" ? null : stats.Item( _item );
		if ( _item != "" )
		{
			System.Action back = () => ShowItem( "" );
			head.AddChild( new PicassoIconButton( "arrow-left", "Back", "Esc", back ) ).AddClass( "creator-back" );
		}
		var titles = head.AddChild<Sandbox.UI.Panel>( "creator-titles" );
		titles.AddChild( new Sandbox.UI.Label( _item == "" ? "Creator stats" : "Item stats" ) ).AddClass( "creator-kicker" );
		var name = titles.AddChild( new Sandbox.UI.Label( _item == "" ? "Your items" : item is null ? "This item" : item.Name ) );
		name.AddClass( "creator-title" );
		PicassoText.Clip( name );
		if ( !_workshop.HasCreatorStats ) return;
		var range = head.AddChild( new PicassoSegmented() );
		range.AddClass( "creator-range" );
		range.Add( "30", "30 days", "", "The last 30 days" );
		range.Add( "90", "90 days", "", "The last 90 days" );
		range.Set( _days.ToString(), false );
		System.Action<string> changed = value => ShowDays( value == "90" ? 90 : 30 );
		range.Changed = changed;
	}

	// The range's uses and favourites, and all time
	void Totals( Sandbox.UI.Panel root, PicassoCreatorStats stats, PicassoCreatorItem item, int[] uses, int[] favourites )
	{
		var row = root.AddChild<Sandbox.UI.Panel>( "creator-totals" );
		var range = _days + " days";
		Figure( row, "Uses, " + range, _charts.Sum( uses ) );
		Figure( row, "Favourites, " + range, _charts.Sum( favourites ) );
		Figure( row, "Uses, all time", item is null ? stats.Totals.Uses : item.Uses );
		if ( item is null ) Figure( row, "Items", stats.Totals.Items );
		else Figure( row, "Favourites now", item.Favourites );
	}

	static void Figure( Sandbox.UI.Panel row, string label, int value )
	{
		var figure = row.AddChild<Sandbox.UI.Panel>( "creator-figure" );
		var number = figure.AddChild( new PicassoLiveNumber( 0f ) );
		number.AddClass( "figure-value" );
		number.GlideTo( value );
		PicassoText.Clip( figure.AddChild( new Sandbox.UI.Label( label ) ) ).AddClass( "figure-label" );
	}

	void Chart( Sandbox.UI.Panel root, string title, string hint, int[] series, int today, string one, string many )
	{
		var section = Section( root, title, hint );
		var chart = section.AddChild( new PicassoWorkshopChart() );
		chart.Set( series, today, one, many );
		_shownCharts.Add( chart );
		if ( _charts.Sum( series ) == 0 ) section.AddChild( new Sandbox.UI.Label( "None in the last " + _days + " days yet." ) ).AddClass( "creator-note" );
	}

	// A bar per item, most used in the range first; pressing one opens its own charts
	void Items( Sandbox.UI.Panel root, PicassoCreatorStats stats )
	{
		var section = Section( root, "By item", "Uses in the last " + _days + " days: press an item for its own charts" );
		// Most used in the range first, then most used of all time (an insertion sort: scripts take no comparison delegate)
		var items = new List<PicassoCreatorItem>();
		foreach ( var item in stats.Items )
		{
			var at = 0;
			while ( at < items.Count && (items[at].UsesInRange > item.UsesInRange || items[at].UsesInRange == item.UsesInRange && items[at].Uses >= item.Uses) ) at++;
			items.Insert( at, item );
		}
		var most = 1;
		foreach ( var item in items ) if ( item.UsesInRange > most ) most = item.UsesInRange;
		var shown = 0;
		foreach ( var item in items )
		{
			if ( shown == MostBars ) break;
			shown++;
			var id = item.Id;
			System.Action open = () => ShowItem( id );
			var bar = Bar( section, item.Name, item.UsesInRange, most, item.UsesInRange + (item.UsesInRange == 1 ? " use, " : " uses, ") + item.FavouritesInRange + (item.FavouritesInRange == 1 ? " favourite" : " favourites") + " in " + _days + " days" );
			bar.AddClass( "can-open" );
			bar.AddEventListener( "onclick", open );
			if ( !item.Listed ) bar.AddClass( "unlisted" );
		}
		if ( items.Count > shown ) section.AddChild( new Sandbox.UI.Label( "and " + (items.Count - shown) + " more" ) ).AddClass( "creator-note" );
	}

	// Where your items were worn: a bar per place, most first
	void Where( Sandbox.UI.Panel root, PicassoCreatorStats stats )
	{
		var section = Section( root, "Where it's worn", "Uses by server or map, as players' games report it" );
		if ( stats.Where.Count == 0 )
		{
			section.AddChild( new Sandbox.UI.Label( "No places yet: they show once players use your items." ) ).AddClass( "creator-note" );
			return;
		}
		var most = 1;
		foreach ( var place in stats.Where ) if ( place.Uses > most ) most = place.Uses;
		foreach ( var place in stats.Where ) Bar( section, place.Place == "" ? "Unknown" : place.Place, place.Uses, most, place.Uses + (place.Uses == 1 ? " use" : " uses") );
	}

	// A row: the name, a bar as long as its share of the most, the number at the right edge; the tooltip says it all
	static Sandbox.UI.Panel Bar( Sandbox.UI.Panel section, string name, int value, int most, string tip )
	{
		var row = section.AddChild<Sandbox.UI.Panel>( "creator-bar" );
		PicassoText.Clip( row.AddChild( new Sandbox.UI.Label( name ) ) ).AddClass( "bar-name" );
		var track = row.AddChild<Sandbox.UI.Panel>( "bar-track" );
		var fill = track.AddChild<Sandbox.UI.Panel>( "bar-fill" );
		fill.Style.Width = Sandbox.UI.Length.Percent( most <= 0 ? 0f : 100f * value / most );
		row.AddChild( new Sandbox.UI.Label( value.ToString() ) ).AddClass( "bar-value" );
		row.Tooltip = tip;
		row.TooltipClass = "picasso-tooltip";
		return row;
	}

	static Sandbox.UI.Panel Section( Sandbox.UI.Panel root, string title, string hint )
	{
		var section = root.AddChild<Sandbox.UI.Panel>( "creator-section" );
		var head = section.AddChild<Sandbox.UI.Panel>( "section-head" );
		head.AddChild( new Sandbox.UI.Label( title ) ).AddClass( "section-title" );
		PicassoText.Clip( head.AddChild( new Sandbox.UI.Label( hint ) ) ).AddClass( "section-hint" );
		return section;
	}

	static void Empty( Sandbox.UI.Panel root, string title, string text, string action, System.Action click )
	{
		var empty = root.AddChild<Sandbox.UI.Panel>( "picasso-empty" );
		empty.AddChild( new Sandbox.UI.Label( title ) ).AddClass( "empty-title" );
		empty.AddChild( new Sandbox.UI.Label( text ) ).AddClass( "empty-text" );
		if ( action != "" ) empty.AddChild( new PicassoButton( action, "secondary", click ) );
	}

	/// <summary>
	/// The last 30 days of uses for your share <paramref name="id"/> for its tile's sparkline, once your 30-day stats
	/// are here (asked for once); null when there are none to show.
	/// </summary>
	public int[] Spark( string id )
	{
		if ( !_workshop.HasCreatorStats ) return null;
		var stats = _workshop.CreatorStats( 30, "" );
		if ( stats is null || stats.Error != "" ) return null;
		var item = stats.Item( id );
		return item is null ? null : _charts.Series( item.UsesByDay, stats.Today, 30 );
	}
}
