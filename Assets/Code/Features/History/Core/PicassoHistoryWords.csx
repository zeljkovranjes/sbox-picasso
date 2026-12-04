/// <summary>
/// History's part keys and every word it shows: section titles, row lines and toasts. Engine-free, so the UI text
/// tests (no dots or dashes as separators) can run them.
/// </summary>
public static class PicassoHistoryWords
{
	public const string Model = "model";
	public const string Look = "look";
	public const string Paint = "paint";
	public const string Cosmetics = "cosmetics";
	public const string Effects = "effects";
	public const string Weapons = "weapons";
	public const string ViewModel = "viewmodel";
	public const string Stickers = "stickers";

	/// <summary>The page's sections, top to bottom, by their part keys (the view model shows under Weapons).</summary>
	public static string[] Sections() => new string[] { Model, Look, Paint, Cosmetics, Effects, Weapons, Stickers };

	public const string Empty = "Nothing changed: this is your original character";
	public const string Cleared = "Back to your original character";
	public const string AlreadyOriginal = "This is already your original character";
	public const string UndoneAll = "Back to what you had";
	public const string Wait = "Still putting things back: try again in a moment";
	public const string ModelStuck = "Your model didn't come off in time: nothing else changed";
	public const string OtherCharacter = "You wear another character now: only what isn't kept per character came back";

	/// <summary>The section a part's rows show under.</summary>
	public static string SectionOf( string part ) => part == ViewModel ? Weapons : part ?? "";

	/// <summary>A section's title.</summary>
	public static string Title( string section )
	{
		if ( section == Model ) return "Model";
		if ( section == Look ) return "Look";
		if ( section == Paint ) return "Body paint";
		if ( section == Cosmetics ) return "Dresser";
		if ( section == Effects ) return "Effects";
		if ( section == Weapons ) return "Weapons";
		if ( section == Stickers ) return "Stickers";
		return "";
	}

	/// <summary>"1 sticker", "3 stickers".</summary>
	public static string Count( int count, string one, string many ) => count == 1 ? "1 " + one : count + " " + many;

	/// <summary>A key as words: "hands_gloves" → "Hands gloves".</summary>
	public static string Readable( string name )
	{
		var text = (name ?? "").Replace( '_', ' ' ).Replace( '-', ' ' ).Trim();
		if ( text == "" ) return "";
		return char.ToUpperInvariant( text[0] ) + text.Substring( 1 );
	}

	/// <summary>A path's file name as words: "models/citizen_clothes/hat/beanie/beanie.clothing" → "Beanie".</summary>
	public static string NameOfPath( string path )
	{
		var name = (path ?? "").Replace( '\\', '/' );
		var slash = name.LastIndexOf( '/' );
		if ( slash >= 0 ) name = name.Substring( slash + 1 );
		var dot = name.IndexOf( '.' );
		if ( dot > 0 ) name = name.Substring( 0, dot );
		return Readable( name );
	}

	/// <summary>A skin row's line: "Skin: Gold rush".</summary>
	public static string Skin( string name ) => (name ?? "") == "" ? "Skin" : "Skin: " + name;

	/// <summary>The toast after one row's reset.</summary>
	public static string Done( string kind, string name )
	{
		if ( kind == "worn" || kind == "effect" ) return name + " taken off";
		if ( kind == "removed" ) return name + " is back on";
		if ( kind == "model" ) return "Back to your own player model";
		if ( kind == "stickers-body" ) return "Stickers taken off your body";
		if ( kind == "stickers-weapons" ) return "Stickers taken off your weapons";
		if ( kind == "paint" ) return "Body paint taken off";
		return name + " back to original";
	}

	/// <summary>The toast after Clear everything; <paramref name="note"/> is what couldn't go ("" for none).</summary>
	public static string ClearedWith( string note ) => (note ?? "") == "" ? Cleared : Cleared + ". " + note;
}
