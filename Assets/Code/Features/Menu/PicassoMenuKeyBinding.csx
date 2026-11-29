/// <summary>
/// The key that opens and closes the Picasso menu: P until you change it. There is always one: in a game without
/// Sandbox's C menu (PICASSO → Open Picasso) it is the only way in. Kept in <c>picasso/ui.json</c> as "menu/key" (the
/// engine's button name; "" left there by an earlier version reads as P) and written at once when changed. Keys
/// typed into a text field never reach it.
/// </summary>
public static class PicassoMenuKeyBinding
{
	const string MemoryKey = "menu/key";

	/// <summary>The key's name ("p", "f5"). No allocation: read every frame.</summary>
	public static string Key()
	{
		var key = PicassoUiMemory.Get( MemoryKey, PicassoMenuKeyName.Default );
		return key == "" ? PicassoMenuKeyName.Default : key;
	}

	/// <summary>"P", "F5".</summary>
	public static string Label() => PicassoMenuKeyName.Label( Key() );

	/// <summary>Makes <paramref name="key"/> the menu key and writes it at once (no key keeps the one there is).</summary>
	public static void Set( string key )
	{
		var name = PicassoMenuKeyName.Normalize( key );
		if ( name == "" ) return;
		PicassoUiMemory.Set( MemoryKey, name );
		PicassoUiMemory.Flush( true );
	}

	/// <summary>Whether the menu key went down this frame (never while a text field has the keys).</summary>
	public static bool Pressed() => Input.Keyboard.Pressed( Key() );

	/// <summary>
	/// What else the key does, for a warning beside it: the game's actions bound to it ("Sandbox also uses C for
	/// Inspect menu.") and what it does inside the Picasso menu; "" when nothing. Both still work: in the game the menu
	/// opens as well, inside the menu the key closes it.
	/// </summary>
	public static string Conflicts( string key )
	{
		var name = PicassoMenuKeyName.Normalize( key );
		if ( name == "" ) return "";

		var label = PicassoMenuKeyName.Label( name );
		var actions = "";
		foreach ( var action in Input.Keyboard.GetBoundActions( new List<string> { name } ) )
		{
			var title = ActionTitle( action );
			if ( title == "" || actions.Contains( title ) ) continue;
			actions += (actions == "" ? "" : ", ") + title;
		}

		var text = actions == "" ? "" : "Sandbox also uses " + label + " for " + actions + ": both happen.";
		var inside = PicassoMenuKeyName.InsideUse( name );
		if ( inside != "" ) text += (text == "" ? "" : " ") + "In Picasso, " + label + " closes the menu instead of " + inside + ".";
		return text;
	}

	// An action's name as Sandbox's key settings show it ("Open context menu")
	static string ActionTitle( InputAction action )
	{
		var title = action.Title;
		if ( string.IsNullOrEmpty( title ) || title.StartsWith( "#" ) ) return PicassoMenuKeyName.Label( action.Name );
		return title.Trim();
	}
}
