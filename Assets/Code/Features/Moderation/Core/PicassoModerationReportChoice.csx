/// <summary>
/// What a player reports a share, review or player for (the report dialog's answer): one of <see cref="Reasons"/> and
/// their own words (<see cref="Note"/>, at most <see cref="MostNote"/> characters; "Other" needs some). The server
/// takes them as <c>r=</c> and <c>tx=</c> (Text64 of the note). Engine-free.
/// </summary>
public sealed class PicassoModerationReportChoice
{
	public const string Spam = "spam";
	public const string Offensive = "offensive";
	public const string Stolen = "stolen";
	public const string Broken = "broken";
	public const string Other = "other";

	/// <summary>The most characters of a note (the server keeps as many).</summary>
	public const int MostNote = 200;

	public string Reason { get; set; } = "";
	public string Note { get; set; } = "";

	/// <summary>The reasons, in the order the dialog lists them.</summary>
	public static string[] Reasons() => new string[] { Spam, Offensive, Stolen, Broken, Other };

	/// <summary>A reason as the player reads it ("Stolen work").</summary>
	public static string Label( string reason )
	{
		if ( reason == Spam ) return "Spam";
		if ( reason == Offensive ) return "Offensive";
		if ( reason == Stolen ) return "Stolen work";
		if ( reason == Broken ) return "Broken";
		if ( reason == Other ) return "Other";
		return "";
	}

	/// <summary>A line of help under a reason.</summary>
	public static string Hint( string reason )
	{
		if ( reason == Spam ) return "Copies, ads or junk posted again and again";
		if ( reason == Offensive ) return "Hateful, sexual or cruel words or looks";
		if ( reason == Stolen ) return "Someone else's work posted as theirs";
		if ( reason == Broken ) return "Doesn't load, looks wrong or breaks the game";
		if ( reason == Other ) return "Say what is wrong below";
		return "";
	}

	/// <summary>The note trimmed, inner runs of spaces and new lines made one space, cut to <see cref="MostNote"/>.</summary>
	public static string TidyNote( string note )
	{
		var text = "";
		var space = false;
		foreach ( var c in (note ?? "").Trim() )
		{
			if ( char.IsWhiteSpace( c ) || char.IsControl( c ) )
			{
				space = text.Length > 0;
				continue;
			}
			if ( text.Length >= MostNote ) break;
			if ( space ) text += " ";
			space = false;
			text += c;
		}
		return text.Length > MostNote ? text.Substring( 0, MostNote ) : text;
	}

	/// <summary>Why it can't be sent yet ("" when it can): a reason is picked, and "Other" says what is wrong.</summary>
	public static string Missing( string reason, string note )
	{
		if ( Label( reason ) == "" ) return "Pick what is wrong";
		if ( reason == Other && TidyNote( note ) == "" ) return "Say what is wrong";
		return "";
	}

	/// <summary>A choice of <paramref name="reason"/> with <paramref name="note"/> tidied; null when <see cref="Missing"/> says so.</summary>
	public static PicassoModerationReportChoice Of( string reason, string note )
	{
		if ( Missing( reason, note ) != "" ) return null;
		var choice = new PicassoModerationReportChoice();
		choice.Reason = reason;
		choice.Note = TidyNote( note );
		return choice;
	}
}
