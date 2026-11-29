/// <summary>
/// The menu key's name and what a key pressed while waiting for one means. Names are the engine's button names in lower
/// case ("p", "f5", "space"); "" is no key (Unbound).
/// </summary>
public static class PicassoMenuKeyName
{
	/// <summary>The key the menu opens with until you change it.</summary>
	public const string Default = "p";

	/// <summary>A button name as kept: trimmed, lower case; "" for none.</summary>
	public static string Normalize( string button )
	{
		if ( button is null ) return "";
		return button.Trim().ToLowerInvariant();
	}

	/// <summary>Escape gives up waiting for a key and keeps the one there was.</summary>
	public static bool Cancels( string button ) => Normalize( button ) == "escape";

	/// <summary>Backspace or Delete leaves a key that may be unbound (the loadouts' quick switch, the emote wheel) with none; the menu key's field gives up instead.</summary>
	public static bool Unbinds( string button )
	{
		var name = Normalize( button );
		return name == "backspace" || name == "delete" || name == "del";
	}

	/// <summary>What a key is called on screen: "P", "F5", "Page Up", "Unbound" for none.</summary>
	public static string Label( string key )
	{
		var name = Normalize( key );
		if ( name == "" ) return "Unbound";
		if ( name.Length == 1 ) return name.ToUpperInvariant();

		switch ( name )
		{
			case "pgup": return "Page Up";
			case "pgdn": return "Page Down";
			case "ins": return "Insert";
			case "del": return "Delete";
			case "capslock": return "Caps Lock";
			case "numlock": return "Num Lock";
			case "scrolllock": return "Scroll Lock";
			case "lshift": return "Left Shift";
			case "rshift": return "Right Shift";
			case "lctrl": return "Left Ctrl";
			case "rctrl": return "Right Ctrl";
			case "lalt": return "Left Alt";
			case "ralt": return "Right Alt";
			case "lwin": return "Left Windows";
			case "rwin": return "Right Windows";
			case "semicolon": return ";";
			case "apostrophe": return "'";
			case "comma": return ",";
			case "period": return ".";
			case "slash": return "/";
			case "backslash": return "\\";
			case "minus": return "-";
			case "equal": return "=";
			case "lbracket": return "[";
			case "rbracket": return "]";
			case "backquote": return "`";
		}

		// F1–F24 stay in capitals
		if ( name[0] == 'f' && IsDigits( name, 1 ) ) return name.ToUpperInvariant();
		// Keypad keys: "kp_5", "pad_5" → "Pad 5"
		if ( name.StartsWith( "kp_" ) ) return "Pad " + Words( name.Substring( 3 ) );
		if ( name.StartsWith( "pad_" ) ) return "Pad " + Words( name.Substring( 4 ) );
		return Words( name );
	}

	/// <summary>
	/// What the key already does inside the Picasso menu, "" when nothing: as the menu key it closes the menu there
	/// instead.
	/// </summary>
	public static string InsideUse( string key )
	{
		var name = Normalize( key );
		if ( name == "c" ) return "appearance code";
		if ( name == "home" ) return "resetting the camera";
		if ( name == "slash" || name == "/" ) return "search";
		if ( name.Length == 1 && name[0] >= '1' && name[0] <= '9' ) return "picking a section";
		return "";
	}

	// "page_up" → "Page Up"
	static string Words( string name )
	{
		var words = name.Replace( '_', ' ' ).Split( ' ' );
		var text = "";
		for ( int i = 0; i < words.Length; i++ )
		{
			var word = words[i];
			if ( word == "" ) continue;
			if ( text != "" ) text += " ";
			text += word.Substring( 0, 1 ).ToUpperInvariant() + word.Substring( 1 );
		}
		return text;
	}

	static bool IsDigits( string text, int from )
	{
		if ( from >= text.Length ) return false;
		for ( int i = from; i < text.Length; i++ )
			if ( text[i] < '0' || text[i] > '9' ) return false;
		return true;
	}
}
