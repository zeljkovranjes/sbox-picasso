/// <summary>
/// The arithmetic behind the creator page's charts, engine-free: a day series filled out to the range (oldest first),
/// day labels, a rounded top for an axis, and the points of a line. Dates are UTC "yyyy-MM-dd", counted as days since
/// 1970-01-01 by the civil calendar (no culture, no clock).
/// </summary>
public sealed class PicassoCreatorCharts
{
	string[] _months = new string[] { "Jan", "Feb", "Mar", "Apr", "May", "Jun", "Jul", "Aug", "Sep", "Oct", "Nov", "Dec" };

	/// <summary>Days since 1970-01-01 of "yyyy-MM-dd"; -1 when it isn't one.</summary>
	public int DayNumber( string date )
	{
		var text = date ?? "";
		if ( text.Length != 10 || text[4] != '-' || text[7] != '-' ) return -1;
		var y = Digits( text, 0, 4 );
		var m = Digits( text, 5, 2 );
		var d = Digits( text, 8, 2 );
		if ( y < 1970 || m < 1 || m > 12 || d < 1 || d > 31 ) return -1;
		// Days from civil (Howard Hinnant's algorithm)
		var year = m <= 2 ? y - 1 : y;
		var era = year / 400;
		var yoe = year - era * 400;
		var mp = (m + 9) % 12;
		var doy = (153 * mp + 2) / 5 + d - 1;
		var doe = yoe * 365 + yoe / 4 - yoe / 100 + doy;
		return era * 146097 + doe - 719468;
	}

	/// <summary>"30 Nov" for a day number from <see cref="DayNumber"/>.</summary>
	public string Label( int day )
	{
		// Civil from days (Howard Hinnant's algorithm)
		var z = day + 719468;
		var era = z / 146097;
		var doe = z - era * 146097;
		var yoe = (doe - doe / 1460 + doe / 36524 - doe / 146096) / 365;
		var doy = doe - (365 * yoe + yoe / 4 - yoe / 100);
		var mp = (5 * doy + 2) / 153;
		var d = doy - (153 * mp + 2) / 5 + 1;
		var m = mp < 10 ? mp + 3 : mp - 9;
		return d + " " + _months[m - 1];
	}

	/// <summary>
	/// <paramref name="days"/> as <paramref name="range"/> counts ending on <paramref name="today"/>, oldest first, days
	/// not given as 0; days outside the range or unreadable are left out.
	/// </summary>
	public int[] Series( List<PicassoCreatorDay> days, string today, int range )
	{
		var count = range < 1 ? 1 : range;
		var series = new int[count];
		var last = DayNumber( today );
		if ( last < 0 || days is null ) return series;
		foreach ( var day in days )
		{
			if ( day is null ) continue;
			var at = DayNumber( day.Day );
			if ( at < 0 ) continue;
			var index = count - 1 - (last - at);
			if ( index < 0 || index >= count ) continue;
			series[index] += day.N < 0 ? 0 : day.N;
		}
		return series;
	}

	/// <summary>The day number of index <paramref name="index"/> in a series of <paramref name="range"/> ending <paramref name="today"/>.</summary>
	public int DayAt( string today, int index, int range ) => DayNumber( today ) - (range - 1 - index);

	/// <summary>The sum of <paramref name="series"/>.</summary>
	public int Sum( int[] series )
	{
		var sum = 0;
		if ( series is null ) return 0;
		foreach ( var n in series ) sum += n;
		return sum;
	}

	/// <summary>The largest of <paramref name="series"/> (0 for none).</summary>
	public int Max( int[] series )
	{
		var max = 0;
		if ( series is null ) return 0;
		foreach ( var n in series ) if ( n > max ) max = n;
		return max;
	}

	/// <summary>The axis top for <paramref name="max"/>: the next 1, 2 or 5 times a power of ten at or above it (1 for 0).</summary>
	public int NiceMax( int max )
	{
		if ( max <= 1 ) return 1;
		var step = 1;
		while ( true )
		{
			if ( step >= max ) return step;
			if ( step * 2 >= max ) return step * 2;
			if ( step * 5 >= max ) return step * 5;
			if ( step > 100000000 ) return max;
			step *= 10;
		}
	}

	/// <summary>The x of point <paramref name="index"/> of <paramref name="count"/> across <paramref name="width"/> (first at 0, last at the width).</summary>
	public float X( int index, int count, float width ) => count <= 1 ? width * 0.5f : width * index / (count - 1);

	/// <summary>The y of <paramref name="value"/> on an axis of <paramref name="top"/> in <paramref name="height"/> (0 at the bottom, so height - y from the top).</summary>
	public float Y( int value, int top, float height ) => top <= 0 ? 0f : height * (value < top ? value : top) / top;

	/// <summary>The length of the segment from (x1, y1) to (x2, y2).</summary>
	public float Length( float x1, float y1, float x2, float y2 ) => (float)System.Math.Sqrt( (x2 - x1) * (x2 - x1) + (y2 - y1) * (y2 - y1) );

	/// <summary>The angle in tenths of a degree of that segment, screen y down (positive turns clockwise).</summary>
	public int Tenths( float x1, float y1, float x2, float y2 ) => (int)System.Math.Round( System.Math.Atan2( y2 - y1, x2 - x1 ) * 1800.0 / System.Math.PI );

	static int Digits( string text, int start, int length )
	{
		var n = 0;
		for ( int i = start; i < start + length; i++ )
		{
			var c = text[i];
			if ( c < '0' || c > '9' ) return -1;
			n = n * 10 + (c - '0');
		}
		return n;
	}
}
