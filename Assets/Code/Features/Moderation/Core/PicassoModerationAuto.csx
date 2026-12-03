/// <summary>
/// The workshop's automatic rules (<c>mod do=auto</c>, set by the admin with <c>mod do=setauto</c>): how new display
/// names and new publishes are decided, and the words the word filter must let through (it blocked them wrongly).
/// Plain data, and the allowed words as typed in the window. Engine-free.
/// </summary>
public sealed class PicassoModerationAuto
{
	/// <summary>The word filter, then the automated review after a delay (the server's default).</summary>
	public const string Check = "check";
	/// <summary>Names: shown at once when the word filter passes them, denied when it catches them.</summary>
	public const string Filter = "filter";
	/// <summary>Every one waits for staff.</summary>
	public const string Manual = "manual";

	public const int MostAllow = 200;
	public const int LeastWord = 2;
	public const int MostWord = 32;

	/// <summary>Distinct reporters that hide a share until staff look at it: the server's default and its range.</summary>
	public const int HoldDefault = 3;
	public const int HoldLeast = 1;
	public const int HoldMost = 50;

	public string Names { get; set; } = Check;
	public string Shares { get; set; } = Check;
	public List<string> Allow { get; set; } = new List<string>();
	/// <summary>Distinct reporters that hide a share (0 from a server without it: <see cref="HoldDefault"/> applies).</summary>
	public int Hold { get; set; } = HoldDefault;

	/// <summary><paramref name="value"/> as a hold number in range (a slider's float rounded).</summary>
	public static int HoldOf( float value ) => Math.Clamp( (int)Math.Round( value ), HoldLeast, HoldMost );

	/// <summary>What the hold number does, in words.</summary>
	public static string HoldWords( int hold )
	{
		var n = hold <= 0 ? HoldDefault : hold;
		return n == 1 ? "One report hides a share until staff look at it" : n + " players' reports hide a share until staff look at it";
	}

	/// <summary>
	/// The allowed words in <paramref name="text"/> (one per line, or separated by commas): trimmed, lower case, each
	/// once, 2 to 32 characters with no spaces inside, at most <see cref="MostAllow"/>.
	/// </summary>
	public static List<string> ParseAllow( string text )
	{
		var words = new List<string>();
		var parts = (text ?? "").Replace( "\r", "\n" ).Replace( ",", "\n" ).Split( '\n' );
		foreach ( var part in parts )
		{
			var word = part.Trim().ToLowerInvariant();
			if ( word.Length < LeastWord || word.Length > MostWord || word.IndexOf( ' ' ) >= 0 || word.IndexOf( '\t' ) >= 0 ) continue;
			if ( words.Contains( word ) ) continue;
			words.Add( word );
			if ( words.Count >= MostAllow ) break;
		}
		return words;
	}

	/// <summary>The words one per line, as the window's text box shows them.</summary>
	public static string AllowText( List<string> words )
	{
		if ( words is null || words.Count == 0 ) return "";
		return string.Join( "\n", words );
	}

	/// <summary>How names are decided, in words.</summary>
	public static string NamesWords( string mode )
	{
		if ( mode == Filter ) return "Shown at once when the word filter passes them";
		if ( mode == Manual ) return "Every new name waits for staff";
		return "Word filter, then the automatic check";
	}

	/// <summary>How publishes are decided, in words.</summary>
	public static string SharesWords( string mode )
	{
		if ( mode == Manual ) return "Every publish waits for staff";
		return "Word filter, then the automatic check";
	}
}
