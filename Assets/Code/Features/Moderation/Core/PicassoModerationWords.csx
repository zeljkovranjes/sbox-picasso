/// <summary>
/// The words and small rules the moderation window shows: role chips, refusals and rate limits, times, ban lengths,
/// a report's severity and the icon of a share's kind. Engine-free.
/// </summary>
public static class PicassoModerationWords
{
	public const string Admin = "admin";
	public const string Moderator = "moderator";
	const long TicksAt1970 = 621355968000000000L;

	/// <summary>The role's chip ("ADMIN", "MODERATOR"), "" for players.</summary>
	public static string RoleLabel( string role )
	{
		if ( role == Admin ) return "ADMIN";
		if ( role == Moderator ) return "MODERATOR";
		return "";
	}

	/// <summary>Whether the server said this role is staff (shows the panel; grants nothing: the server checks every op).</summary>
	public static bool IsStaff( string role ) => role == Admin || role == Moderator;

	/// <summary>"Try again in N min" for a full window of <paramref name="seconds"/> (rounded up, at least 1).</summary>
	public static string WaitText( int seconds )
	{
		var minutes = Math.Max( 1, (seconds + 59) / 60 );
		return "Try again in " + minutes + " min";
	}

	/// <summary>
	/// What to tell the moderator about an answer that isn't Ok: nothing came (<paramref name="answered"/> false), a
	/// rate limit, or the server's words.
	/// </summary>
	public static string Refusal( bool answered, string error, int wait )
	{
		if ( !answered ) return "The server didn't answer. Check the connection and try again.";
		if ( wait > 0 ) return WaitText( wait );
		if ( string.IsNullOrWhiteSpace( error ) ) return "The server refused that.";
		return error;
	}

	/// <summary>The last ms since 1970 a date can be written for (the end of year 9999); past it a date reads "".</summary>
	public const long LastMs = 253402300799999L;

	/// <summary>Beyond this (ms since 1970, the year 2100) a due time is the server's "waits for staff" marker, not a date.</summary>
	public const long FarMs = 4102444800000L;

	/// <summary>A date (UTC, "2026-11-27") from ms since 1970; "" outside what a date can be.</summary>
	public static string DateOf( long ms )
	{
		if ( ms < 0 || ms > LastMs ) return "";
		var at = new DateTime( TicksAt1970 + ms * 10000L, DateTimeKind.Utc );
		return at.Year + "-" + Two( at.Month ) + "-" + Two( at.Day );
	}

	/// <summary>A date and time (UTC, "2026-11-27 14:05") from ms since 1970; "" outside what a date can be.</summary>
	public static string TimeOf( long ms )
	{
		if ( ms < 0 || ms > LastMs ) return "";
		var at = new DateTime( TicksAt1970 + ms * 10000L, DateTimeKind.Utc );
		return at.Year + "-" + Two( at.Month ) + "-" + Two( at.Day ) + " " + Two( at.Hour ) + ":" + Two( at.Minute );
	}

	/// <summary>How long before <paramref name="nowMs"/> <paramref name="ms"/> was ("just now", "5m ago", "3h ago", "2d ago", a date).</summary>
	public static string Ago( long ms, long nowMs )
	{
		var minutes = (nowMs - ms) / 60000L;
		if ( minutes < 1 ) return "just now";
		if ( minutes < 60 ) return minutes + "m ago";
		if ( minutes < 60 * 24 ) return minutes / 60 + "h ago";
		if ( minutes < 60 * 24 * 30 ) return minutes / (60 * 24) + "d ago";
		return DateOf( ms );
	}

	/// <summary>Ms since 1970 from .NET UTC ticks (a share's Created).</summary>
	public static long MsOfTicks( long ticks ) => (ticks - TicksAt1970) / 10000L;

	/// <summary>A ban's state in words: "Banned from publishing until 2026-12-04", "Banned for good", "" when none.</summary>
	public static string BanText( string scope, long until )
	{
		if ( string.IsNullOrEmpty( scope ) ) return "";
		var what = scope == "publish" ? "Banned from publishing" : "Banned";
		return until == 0 ? what + " for good" : what + " until " + DateOf( until );
	}

	/// <summary>A publishing pause in words ("" when none).</summary>
	public static string PauseText( long until, string reason )
	{
		if ( until == 0 ) return "";
		var when = until < 0 ? "until lifted" : "until " + DateOf( until );
		return string.IsNullOrEmpty( reason ) ? "Publishing paused " + when : "Publishing paused " + when + " (" + reason + ")";
	}

	/// <summary>The ban lengths offered, in days (0 = for good), with <see cref="DurationLabel"/> for each.</summary>
	public static int[] Durations() => new int[] { 1, 3, 7, 30, 90, 0 };

	public static string DurationLabel( int days )
	{
		if ( days == 0 ) return "For good";
		if ( days == 1 ) return "1 day";
		return days + " days";
	}

	/// <summary>
	/// How urgent a queue entry is: each reporter counts, offensive reports most, stolen next; an entry already held
	/// counts more (it's hidden while it waits), a deleted one least (it's out of sight already).
	/// </summary>
	public static int Severity( PicassoModerationEntry entry )
	{
		if ( entry is null ) return 0;
		var score = Math.Max( 0, entry.Reporters ) * 10;
		var parts = (entry.Reasons ?? "").Split( ',' );
		foreach ( var raw in parts )
		{
			var part = raw.Trim();
			var space = part.IndexOf( ' ' );
			if ( space <= 0 ) continue;
			var count = 0;
			var digits = part.Substring( 0, space );
			for ( int i = 0; i < digits.Length; i++ )
			{
				var c = digits[i];
				if ( c < '0' || c > '9' ) { count = -1; break; }
				count = count * 10 + (c - '0');
			}
			if ( count <= 0 ) continue;
			var reason = part.Substring( space + 1 ).Trim();
			score += count * ReasonWeight( reason );
		}
		// Held by the automated review: its risk counts like reports
		if ( entry.IsAuto && entry.Jev is not null ) score += Math.Clamp( entry.Jev.Risk, 0, 100 );
		if ( entry.Held ) score += 50;
		if ( entry.Deleted ) score -= 1000;
		return score;
	}

	static int ReasonWeight( string reason )
	{
		if ( reason == "offensive" ) return 30;
		if ( reason == "stolen" ) return 20;
		if ( reason == "spam" ) return 10;
		return 5;
	}

	/// <summary>The server's report counts in words ("2 stolen, 1 other" reads "2 stolen work, 1 other").</summary>
	public static string ReasonsText( string reasons )
	{
		var parts = (reasons ?? "").Split( ',' );
		var text = "";
		foreach ( var raw in parts )
		{
			var part = raw.Trim();
			if ( part == "" ) continue;
			if ( part.EndsWith( " stolen" ) ) part += " work";
			text += (text == "" ? "" : ", ") + part;
		}
		return text;
	}

	/// <summary>The entries most urgent first (ties keep the server's order). A new list; scripts can't sort with a lambda.</summary>
	public static List<PicassoModerationEntry> BySeverity( List<PicassoModerationEntry> entries )
	{
		var sorted = new List<PicassoModerationEntry>();
		var scores = new List<int>();
		if ( entries is null ) return sorted;
		foreach ( var entry in entries )
		{
			var score = Severity( entry );
			var at = sorted.Count;
			while ( at > 0 && scores[at - 1] < score ) at--;
			sorted.Insert( at, entry );
			scores.Insert( at, score );
		}
		return sorted;
	}

	/// <summary>The automated review's verdict line: model, verdict and who decided ("Model jev-1.14.0: held, by Jev").</summary>
	public static string JevLine( PicassoModerationJev jev )
	{
		if ( jev is null ) return "";
		var by = jev.ReviewedBy == "jev" ? "by Jev"
			: jev.ReviewedBy == "regex-fallback" ? "by the word list only (Jev unreachable or out of budget)"
			: jev.ReviewedBy == "words" ? "by the word filter"
			: jev.ReviewedBy == "staff" ? "by staff"
			: jev.ReviewAfter >= FarMs ? "waiting for staff"
			: jev.ReviewAfter > 0 ? "waiting, checked after " + TimeOf( jev.ReviewAfter ) + " UTC" : "waiting";
		var model = string.IsNullOrEmpty( jev.Model ) ? "" : "Model " + jev.Model + ": ";
		return model + (string.IsNullOrEmpty( jev.State ) ? "no verdict" : jev.State) + ", " + by;
	}

	/// <summary>The line icon (Assets/ui/actions) of a share's kind, or of a review, name or reply.</summary>
	public static string KindIcon( string kind )
	{
		if ( kind == "outfit" || kind == "name" || kind == "player" ) return "person";
		if ( kind == "effect" || kind == "weapon-effect" || kind == "viewmodel-effect" ) return "effects";
		if ( kind == "cosmetic-skin" ) return "cosmetic";
		if ( kind == "finish" ) return "finish";
		if ( kind == "review" ) return "star";
		if ( kind == "reply" ) return "message";
		return "weapon";
	}

	/// <summary>A share's kind in words, capitals for the mono label ("WEAPON EFFECT"); also REVIEW, NAME, REPLY.</summary>
	public static string KindLabel( string kind )
	{
		if ( kind == "cosmetic-skin" ) return "COSMETIC SKIN";
		if ( kind == "weapon-effect" ) return "WEAPON EFFECT";
		if ( kind == "skin" ) return "WEAPON SKIN";
		if ( kind == "viewmodel" ) return "VIEW MODEL SKIN";
		if ( kind == "viewmodel-effect" ) return "VIEW MODEL EFFECT";
		if ( kind == "name" ) return "DISPLAY NAME";
		return (kind ?? "").ToUpperInvariant();
	}

	/// <summary>Why a queue entry is there, capitals for its chip ("WAITS FOR YOU", "HELD", "DENIED" …).</summary>
	public static string StateLabel( PicassoModerationEntry entry )
	{
		if ( entry is null ) return "";
		if ( entry.State == PicassoModerationEntry.PendingState ) return entry.Due == 0 ? "WAITS FOR YOU" : "NOT CHECKED YET";
		if ( entry.State == PicassoModerationEntry.ReportedState ) return "REPORTED";
		if ( entry.State == PicassoModerationEntry.DeniedState ) return "DENIED";
		return "HELD";
	}

	/// <summary>
	/// What happens next to a waiting entry, in words: it waits for staff (<paramref name="due"/> 0), or the automatic
	/// check takes it on its next run, or in N min.
	/// </summary>
	public static string DueText( long due, long nowMs )
	{
		if ( due <= 0 || due >= FarMs ) return "Waits for you: nothing decides it on its own.";
		if ( due <= nowMs ) return "The automatic check takes it on its next run, unless you decide first.";
		var minutes = Math.Max( 1L, (due - nowMs + 59999L) / 60000L );
		return "The automatic check takes it in " + minutes + " min, unless you decide first.";
	}

	/// <summary>What an older workshop server (without the queue's routes) is told about.</summary>
	public const string NotUpdated = "This workshop server doesn't have the moderation queue yet: it needs the 2026-12-03 update.";

	/// <summary>
	/// A refusal of the queue's routes (queue, decide, auto) in words: the server's "That request isn't valid." there means
	/// it doesn't know them (<see cref="NotUpdated"/>); anything else as the server said it.
	/// </summary>
	public static string QueueRefusal( string error )
	{
		if ( error == "That request isn't valid." ) return NotUpdated;
		return string.IsNullOrEmpty( error ) ? "The server refused that." : error;
	}

	/// <summary>Who decided, in words ("the word filter", "Jev", "staff"); "" when nobody did yet.</summary>
	public static string DecidedBy( string reviewedBy )
	{
		if ( reviewedBy == "words" ) return "the word filter";
		if ( reviewedBy == "jev" ) return "Jev";
		if ( reviewedBy == "regex-fallback" || reviewedBy == "regex-recheck" ) return "the word list (Jev didn't answer)";
		if ( reviewedBy == "staff" ) return "staff";
		return "";
	}

	/// <summary>Stars in words ("3 of 5 stars"), for text; the window draws star icons (<see cref="StarIcon"/>).</summary>
	public static string Stars( int stars ) => Math.Clamp( stars, 0, 5 ) + " of 5 stars";

	/// <summary>The icon of the <paramref name="index"/>th of five stars for a rating of <paramref name="stars"/>.</summary>
	public static string StarIcon( int index, int stars ) => index < Math.Clamp( stars, 0, 5 ) ? "star-filled" : "star-outline";

	/// <summary>Whether <paramref name="text"/> is a Steam id (17 digits starting 7656).</summary>
	public static bool IsSteamId( string text )
	{
		if ( text is null || text.Length != 17 || !text.StartsWith( "7656" ) ) return false;
		for ( int i = 0; i < text.Length; i++ ) if ( text[i] < '0' || text[i] > '9' ) return false;
		return true;
	}

	static string Two( int n ) => n < 10 ? "0" + n : n.ToString();
}
