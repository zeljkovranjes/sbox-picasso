/// <summary>
/// Engine-free checks of the creator page's stats and chart arithmetic (round 10: creator analytics) and the eyes share
/// kind. <see cref="Run"/> returns the failures.
/// </summary>
public static class PicassoCreatorStatsTests
{
	public static List<string> Run()
	{
		var failures = new List<string>();
		var charts = new PicassoCreatorCharts();

		// Dates: days since 1970 by the civil calendar, labels back from them, nonsense refused
		if ( charts.DayNumber( "1970-01-01" ) != 0 ) failures.Add( "Charts: 1970-01-01 isn't day 0" );
		if ( charts.DayNumber( "2026-12-03" ) != 20790 ) failures.Add( "Charts: 2026-12-03 is day " + charts.DayNumber( "2026-12-03" ) );
		if ( charts.DayNumber( "2024-02-29" ) != 19782 ) failures.Add( "Charts: a leap day is day " + charts.DayNumber( "2024-02-29" ) );
		if ( charts.DayNumber( "2026-03-01" ) - charts.DayNumber( "2026-02-28" ) != 1 ) failures.Add( "Charts: 28 Feb to 1 Mar 2026 isn't one day" );
		if ( charts.Label( 20790 ) != "3 Dec" || charts.Label( 19782 ) != "29 Feb" ) failures.Add( "Charts: labels read " + charts.Label( 20790 ) + ", " + charts.Label( 19782 ) );
		foreach ( var bad in new string[] { "", "2026-13-01", "2026-1-01", "20261203xx", "abcd-ef-gh", null } )
			if ( charts.DayNumber( bad ) != -1 ) failures.Add( "Charts: \"" + bad + "\" read as a day" );

		// A series: days filled out to the range, oldest first, outside or unreadable days left out
		var days = new List<PicassoCreatorDay>();
		days.Add( Day( "2026-12-03", 4 ) );
		days.Add( Day( "2026-12-01", 2 ) );
		days.Add( Day( "2026-11-04", 7 ) );
		days.Add( Day( "2026-11-03", 9 ) );
		days.Add( Day( "2026-12-04", 5 ) );
		days.Add( Day( "nonsense", 3 ) );
		days.Add( null );
		days.Add( Day( "2026-12-01", -6 ) );
		var series = charts.Series( days, "2026-12-03", 30 );
		if ( series.Length != 30 ) failures.Add( "Series: " + series.Length + " days, not 30" );
		else
		{
			if ( series[29] != 4 || series[27] != 2 || series[0] != 7 ) failures.Add( "Series: days landed wrong (" + series[29] + ", " + series[27] + ", " + series[0] + ")" );
			if ( charts.Sum( series ) != 13 ) failures.Add( "Series: sums to " + charts.Sum( series ) + ", not 13 (outside, future, nonsense or negative days counted)" );
		}
		if ( charts.Series( days, "nonsense", 30 ).Length != 30 || charts.Sum( charts.Series( days, "nonsense", 30 ) ) != 0 ) failures.Add( "Series: no today still has to be an empty range" );
		if ( charts.Sum( charts.Series( days, "2026-12-03", 90 ) ) != 22 ) failures.Add( "Series: 90 days sums to " + charts.Sum( charts.Series( days, "2026-12-03", 90 ) ) );
		if ( charts.DayAt( "2026-12-03", 29, 30 ) != 20790 || charts.DayAt( "2026-12-03", 0, 30 ) != 20761 ) failures.Add( "Series: day at an index is off" );

		// Axis tops: 1, 2 or 5 times a power of ten
		var tops = new int[] { 0, 1, 1, 1, 2, 2, 3, 5, 7, 10, 11, 20, 49, 50, 51, 100, 101, 200, 999, 1000 };
		for ( int i = 0; i < tops.Length; i += 2 )
			if ( charts.NiceMax( tops[i] ) != tops[i + 1] ) failures.Add( "Charts: top for " + tops[i] + " is " + charts.NiceMax( tops[i] ) + ", not " + tops[i + 1] );

		// Points and segments: ends at the edges, values clamped to the top, angles in tenths (screen y down)
		if ( charts.X( 0, 30, 290f ) != 0f || charts.X( 29, 30, 290f ) != 290f || charts.X( 0, 1, 100f ) != 50f ) failures.Add( "Charts: x of the ends is off" );
		if ( charts.Y( 5, 10, 100f ) != 50f || charts.Y( 20, 10, 100f ) != 100f || charts.Y( 3, 0, 100f ) != 0f ) failures.Add( "Charts: y isn't clamped to the axis" );
		if ( charts.Tenths( 0f, 0f, 10f, 10f ) != 450 || charts.Tenths( 0f, 10f, 10f, 0f ) != -450 || charts.Tenths( 0f, 0f, 10f, 0f ) != 0 ) failures.Add( "Charts: segment angles are off" );
		if ( System.Math.Abs( charts.Length( 0f, 0f, 3f, 4f ) - 5f ) > 0.001f ) failures.Add( "Charts: a 3-4-5 segment isn't 5 long" );

		// A hostile answer: nulls emptied, lists capped, negatives zeroed
		var stats = new PicassoCreatorStats();
		stats.Items = null;
		stats.UsesByDay = null;
		stats.Where = null;
		stats.Totals = null;
		stats.Normalise();
		if ( stats.Items is null || stats.UsesByDay is null || stats.Where is null || stats.Totals is null ) failures.Add( "Stats: a null stayed null" );
		var big = new PicassoCreatorStats();
		for ( int i = 0; i < 500; i++ )
		{
			var item = new PicassoCreatorItem();
			item.Id = "s" + i;
			item.Uses = -3;
			item.UsesByDay = null;
			for ( int d = 0; d < (i == 0 ? 1000 : 0); d++ ) item.FavouritesByDay.Add( Day( "2026-12-03", 1 ) );
			big.Items.Add( item );
			var place = new PicassoCreatorPlace();
			place.Place = null;
			big.Where.Add( place );
		}
		big.Items.Add( null );
		big.Normalise();
		if ( big.Items.Count != PicassoCreatorStats.MostItems || big.Items[0].FavouritesByDay.Count != PicassoCreatorStats.MostDays ) failures.Add( "Stats: items or days not capped" );
		if ( big.Items[0].Uses != 0 || big.Items[0].UsesByDay is null ) failures.Add( "Stats: a negative count or null days kept" );
		if ( big.Where.Count != PicassoCreatorStats.MostPlaces || big.Where[0].Place != "" ) failures.Add( "Stats: places not capped or null names kept" );
		if ( big.Item( "s3" ) is null || big.Item( "nope" ) is not null ) failures.Add( "Stats: finding an item by id is off" );

		// Eyes: a kind of its own, at most 1 KB, JSON only
		var rules = new PicassoShareRules();
		if ( !rules.IsKind( PicassoShareRules.EyesKind ) || rules.MostBytes( PicassoShareRules.EyesKind ) != 12 * 1024 ) failures.Add( "Eyes: not a kind, or not 12 KB" );
		if ( rules.KindName( PicassoShareRules.EyesKind, false ) != "eyes" || rules.KindName( PicassoShareRules.EyesKind, true ) != "eyes" ) failures.Add( "Eyes: named " + rules.KindName( PicassoShareRules.EyesKind, true ) );
		var eyes = new PicassoShare();
		eyes.Kind = PicassoShareRules.EyesKind;
		eyes.Name = "Green";
		eyes.Item = "{\"Colour\":\"#22aa44\"}";
		if ( rules.Refusal( eyes ) != "" ) failures.Add( "Eyes: refused: " + rules.Refusal( eyes ) );
		eyes.Item = "Sticker";
		if ( rules.Refusal( eyes ) == "" ) failures.Add( "Eyes: text that isn't JSON allowed" );
		eyes.Item = "{\"Colour\":\"" + new string( 'a', 12 * 1024 + 10 ) + "\"}";
		if ( rules.Refusal( eyes ) == "" ) failures.Add( "Eyes: over 12 KB allowed" );
		if ( new PicassoShareSearch().KindOf( "eye" ) != PicassoShareRules.EyesKind ) failures.Add( "Eyes: kind:eye doesn't find eyes" );
		return failures;
	}

	static PicassoCreatorDay Day( string day, int n )
	{
		var made = new PicassoCreatorDay();
		made.Day = day;
		made.N = n;
		return made;
	}
}
