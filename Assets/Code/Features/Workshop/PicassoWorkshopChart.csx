/// <summary>
/// A day chart on the creator page, drawn with panels: a soft area (one column per day), a 1px line through the days
/// (thin rotated segments), three hairline levels with their numbers, the first and last day under it, and one hover
/// column per day whose tooltip says the exact count and date. Sized by its box: the line is laid out again when the
/// width changes (<see cref="Tick"/>), never per frame otherwise. Themed by its stylesheet (gold on the creator page).
/// </summary>
public sealed class PicassoWorkshopChart : Sandbox.UI.Panel
{
	PicassoCreatorCharts _charts = new PicassoCreatorCharts();
	Sandbox.UI.Panel _plot;
	Sandbox.UI.Panel _area;
	Sandbox.UI.Panel _line;
	Sandbox.UI.Panel _hover;
	Sandbox.UI.Label _first;
	Sandbox.UI.Label _last;
	List<Sandbox.UI.Label> _levels = new List<Sandbox.UI.Label>();
	int[] _series = new int[0];
	int _top = 1;
	int _lastDay;
	string _one = "";
	string _many = "";
	float _laidWidth = -1f;

	public PicassoWorkshopChart()
	{
		AddClass( "ws-chart" );
		var body = AddChild<Sandbox.UI.Panel>( "chart-body" );
		var axis = body.AddChild<Sandbox.UI.Panel>( "chart-axis" );
		for ( int i = 0; i < 3; i++ ) _levels.Add( axis.AddChild( new Sandbox.UI.Label( "" ) ) );
		_plot = body.AddChild<Sandbox.UI.Panel>( "chart-plot" );
		for ( int i = 0; i < 3; i++ ) _plot.AddChild<Sandbox.UI.Panel>( "chart-level level-" + i );
		_area = _plot.AddChild<Sandbox.UI.Panel>( "chart-area" );
		_line = _plot.AddChild<Sandbox.UI.Panel>( "chart-line" );
		_hover = _plot.AddChild<Sandbox.UI.Panel>( "chart-hover" );
		var days = AddChild<Sandbox.UI.Panel>( "chart-days" );
		_first = days.AddChild( new Sandbox.UI.Label( "" ) );
		_last = days.AddChild( new Sandbox.UI.Label( "" ) );
	}

	/// <summary>
	/// Shows <paramref name="series"/> (oldest first) ending on day <paramref name="lastDay"/> (a day number), counted
	/// in <paramref name="one"/> / <paramref name="many"/> ("use" / "uses") for its tooltips.
	/// </summary>
	public void Set( int[] series, int lastDay, string one, string many )
	{
		_series = series ?? new int[0];
		_lastDay = lastDay;
		_one = one;
		_many = many;
		_top = _charts.NiceMax( _charts.Max( _series ) );
		_levels[0].Text = _top.ToString();
		_levels[1].Text = _top % 2 == 0 ? (_top / 2).ToString() : "";
		_levels[2].Text = "0";
		var count = _series.Length;
		_first.Text = count == 0 ? "" : _charts.Label( lastDay - (count - 1) );
		_last.Text = count == 0 ? "" : "Today";

		// The area and the hover columns: one per day, as wide as a day
		_area.DeleteChildren( true );
		_hover.DeleteChildren( true );
		for ( int i = 0; i < count; i++ )
		{
			var width = 100f / count;
			var column = _area.AddChild<Sandbox.UI.Panel>( "chart-column" );
			column.Style.Left = Sandbox.UI.Length.Percent( width * i );
			column.Style.Width = Sandbox.UI.Length.Percent( width );
			column.Style.Height = Sandbox.UI.Length.Percent( 100f * (_series[i] < _top ? _series[i] : _top) / _top );
			var hover = _hover.AddChild<Sandbox.UI.Panel>( "chart-spot" );
			hover.Style.Left = Sandbox.UI.Length.Percent( width * i );
			hover.Style.Width = Sandbox.UI.Length.Percent( width );
			hover.Tooltip = _charts.Label( lastDay - (count - 1 - i) ) + ": " + _series[i] + " " + (_series[i] == 1 ? _one : _many);
			hover.TooltipClass = "picasso-tooltip";
		}
		_laidWidth = -1f;
	}

	/// <summary>Every frame while shown: lays the line out again once the plot's width is known or changed.</summary>
	public void Tick()
	{
		var width = _plot.Box.Rect.Width * ScaleFromScreen;
		var height = _plot.Box.Rect.Height * ScaleFromScreen;
		if ( width < 2f || height < 2f || System.Math.Abs( width - _laidWidth ) < 1f ) return;
		_laidWidth = width;
		LayLine( width, height );
	}

	// The line: one segment from each day's top to the next, rotated about its left end (whole tenths of a degree)
	void LayLine( float width, float height )
	{
		_line.DeleteChildren( true );
		var count = _series.Length;
		if ( count < 2 ) return;
		for ( int i = 0; i < count - 1; i++ )
		{
			var x1 = _charts.X( i, count, width );
			var y1 = height - _charts.Y( _series[i], _top, height );
			var x2 = _charts.X( i + 1, count, width );
			var y2 = height - _charts.Y( _series[i + 1], _top, height );
			var segment = _line.AddChild<Sandbox.UI.Panel>( "chart-segment" );
			segment.Style.Left = Sandbox.UI.Length.Pixels( x1 );
			segment.Style.Top = Sandbox.UI.Length.Pixels( y1 );
			segment.Style.Width = Sandbox.UI.Length.Pixels( _charts.Length( x1, y1, x2, y2 ) + 0.5f );
			var tenths = _charts.Tenths( x1, y1, x2, y2 );
			var sign = tenths < 0 ? "-" : "";
			var whole = System.Math.Abs( tenths );
			segment.Style.Set( "transform", "rotate( " + sign + (whole / 10) + "." + (whole % 10) + "deg )" );
		}
	}
}
