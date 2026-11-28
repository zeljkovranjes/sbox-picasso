/// <summary>
/// The date as scripts read it (<c>Date.Month</c>, <c>Date.Day</c>, <c>Date.Weekday</c>, <c>Date.Hour</c>), from the
/// local clock of the machine running the effect: every player sees it by their own date and time zone, so two players
/// may see different seasons on New Year's Eve. Read when made and again once a second while a script names it.
/// <see cref="Set"/> takes a date (tests, and anything held to the calendar's ranges). Engine-free.
/// </summary>
public sealed class PicassoFxCalendar
{
	/// <summary>The month (1 January to 12 December), the day of the month (1 to 31), the day of the week (1 Monday to 7 Sunday) and the hour (0 to 23).</summary>
	public int Month { get; private set; } = 1;
	public int Day { get; private set; } = 1;
	public int Weekday { get; private set; } = 1;
	public int Hour { get; private set; }

	public PicassoFxCalendar()
	{
		Read( DateTime.Now );
	}

	/// <summary>Takes the date and hour of <paramref name="local"/> (a local time).</summary>
	public void Read( DateTime local )
	{
		Month = local.Month;
		Day = local.Day;
		Hour = local.Hour;
		var day = (int)local.DayOfWeek;
		Weekday = day == 0 ? 7 : day;
	}

	/// <summary>Takes a date: each part held to its range (the day to the month's days), the day of the week worked out. False when it had to hold a part.</summary>
	public bool Set( int year, int month, int day, int hour )
	{
		var y = Math.Clamp( year, 1, 9999 );
		var m = Math.Clamp( month, 1, 12 );
		var d = Math.Clamp( day, 1, DateTime.DaysInMonth( y, m ) );
		var h = Math.Clamp( hour, 0, 23 );
		Read( new DateTime( y, m, d, h, 0, 0 ) );
		return y == year && m == month && d == day && h == hour;
	}
}
