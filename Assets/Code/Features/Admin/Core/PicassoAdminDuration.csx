/// <summary>
/// How long a restriction or block lasts: the choices the admin page offers, and the time left in words. Times are UTC
/// ticks; 0 is "until lifted".
/// </summary>
public static class PicassoAdminDuration
{
	public const long TicksPerMinute = 600000000L;

	public const string TenMinutes = "10m";
	public const string OneHour = "1h";
	public const string OneDay = "1d";
	public const string Forever = "forever";

	/// <summary>The choices, shortest first.</summary>
	public static List<string> Choices() => new List<string> { TenMinutes, OneHour, OneDay, Forever };

	public static string Title( string choice )
	{
		switch ( choice )
		{
			case "10m": return "10 min";
			case "1h": return "1 hour";
			case "1d": return "1 day";
		}
		return "Until lifted";
	}

	/// <summary>When <paramref name="choice"/> made at <paramref name="now"/> ends; 0 for until lifted.</summary>
	public static long Until( string choice, long now )
	{
		switch ( choice )
		{
			case "10m": return now + 10 * TicksPerMinute;
			case "1h": return now + 60 * TicksPerMinute;
			case "1d": return now + 24 * 60 * TicksPerMinute;
		}
		return 0;
	}

	/// <summary>"9 min left", "2 h left", "3 days left", or "until lifted" for 0.</summary>
	public static string Left( long until, long now )
	{
		if ( until == 0 ) return "until lifted";
		var minutes = (int)Math.Max( 1L, (until - now + TicksPerMinute - 1) / TicksPerMinute );
		if ( minutes < 60 ) return minutes + " min left";
		var hours = (minutes + 59) / 60;
		if ( hours < 48 ) return hours + " h left";
		return (hours + 23) / 24 + " days left";
	}

	/// <summary>How long ago <paramref name="then"/> was, in words ("just now", "5 min ago", "3 h ago", "2 days ago").</summary>
	public static string Ago( long then, long now )
	{
		var minutes = (now - then) / TicksPerMinute;
		if ( minutes < 1 ) return "just now";
		if ( minutes < 60 ) return minutes + " min ago";
		var hours = minutes / 60;
		if ( hours < 48 ) return hours + " h ago";
		return hours / 24 + " days ago";
	}
}
