/// <summary>
/// Engine-free checks of the menu key's names: how a key is kept and shown, which keys cancel or unbind while waiting
/// for one, and what a key already does inside the menu. <see cref="Run"/> returns the failures.
/// </summary>
public static class PicassoMenuKeyNameTests
{
	public static List<string> Run()
	{
		var failures = new List<string>();

		// Kept trimmed and in lower case; nothing is no key
		if ( PicassoMenuKeyName.Normalize( " P " ) != "p" ) failures.Add( "A key wasn't kept trimmed in lower case" );
		if ( PicassoMenuKeyName.Normalize( null ) != "" ) failures.Add( "No key wasn't kept as empty" );
		if ( PicassoMenuKeyName.Default != "p" ) failures.Add( "The menu key isn't P until changed" );

		// Shown as on the key cap
		Expect( failures, "p", "P" );
		Expect( failures, "", "Unbound" );
		Expect( failures, "f5", "F5" );
		Expect( failures, "f12", "F12" );
		Expect( failures, "space", "Space" );
		Expect( failures, "pgup", "Page Up" );
		Expect( failures, "page_down", "Page Down" );
		Expect( failures, "kp_5", "Pad 5" );
		Expect( failures, "lshift", "Left Shift" );
		Expect( failures, "semicolon", ";" );
		Expect( failures, "F", "F" );
		Expect( failures, "forward", "Forward" );

		// Waiting for a key: Escape gives up, Backspace and Delete leave it unbound, anything else is the key
		if ( !PicassoMenuKeyName.Cancels( "escape" ) || !PicassoMenuKeyName.Cancels( "ESCAPE" ) ) failures.Add( "Escape didn't cancel" );
		if ( PicassoMenuKeyName.Cancels( "p" ) ) failures.Add( "P cancelled" );
		if ( !PicassoMenuKeyName.Unbinds( "backspace" ) || !PicassoMenuKeyName.Unbinds( "delete" ) ) failures.Add( "Backspace or Delete didn't unbind" );
		if ( PicassoMenuKeyName.Unbinds( "escape" ) || PicassoMenuKeyName.Unbinds( "b" ) ) failures.Add( "Escape or B unbound" );

		// Keys the menu itself uses
		if ( PicassoMenuKeyName.InsideUse( "c" ) != "appearance code" ) failures.Add( "C wasn't known as appearance code" );
		if ( PicassoMenuKeyName.InsideUse( "3" ) != "picking a section" ) failures.Add( "3 wasn't known as a section" );
		if ( PicassoMenuKeyName.InsideUse( "home" ) == "" ) failures.Add( "Home wasn't known" );
		if ( PicassoMenuKeyName.InsideUse( "p" ) != "" ) failures.Add( "P was taken inside the menu" );
		if ( PicassoMenuKeyName.InsideUse( "0" ) != "" ) failures.Add( "0 was taken inside the menu" );

		return failures;
	}

	static void Expect( List<string> failures, string key, string label )
	{
		var shown = PicassoMenuKeyName.Label( key );
		if ( shown != label ) failures.Add( "\"" + key + "\" showed as \"" + shown + "\", not \"" + label + "\"" );
	}
}
