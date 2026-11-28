/// <summary>
/// Engine-free checks of <see cref="PicassoFxLineEdits"/>, the code editor's line and word keys: duplicate, delete,
/// move up and down, new line below and above, the whole line for Ctrl+X / Ctrl+C, smart Home, word steps and word
/// deletes, at the text's edges too. <see cref="Run"/> returns the failures.
/// </summary>
public static class PicassoFxLineEditsTests
{
	public static List<string> Run()
	{
		var failures = new List<string>();
		var text = "a\n\tbb\nccc";

		// Duplicate: the caret's line under itself, the caret on the copy
		Check( failures, "duplicate", text, PicassoFxLineEdits.Duplicate( text, 3, 3 ), "a\n\tbb\n\tbb\nccc", 7, 7 );
		Check( failures, "duplicate the last line", text, PicassoFxLineEdits.Duplicate( text, 7, 7 ), "a\n\tbb\nccc\nccc", 11, 11 );
		Check( failures, "duplicate a selection of two lines", text, PicassoFxLineEdits.Duplicate( text, 0, 4 ), "a\n\tbb\na\n\tbb\nccc", 6, 10 );

		// Delete: the line and its newline; the last line takes the newline before it
		Check( failures, "delete", text, PicassoFxLineEdits.Delete( text, 3, 3 ), "a\nccc", 2, 2 );
		Check( failures, "delete the last line", text, PicassoFxLineEdits.Delete( text, 8, 8 ), "a\n\tbb", 2, 2 );
		Check( failures, "delete the only line", "abc", PicassoFxLineEdits.Delete( "abc", 1, 1 ), "", 0, 0 );
		Check( failures, "delete lines a selection only reaches the start of", text, PicassoFxLineEdits.Delete( text, 0, 2 ), "\tbb\nccc", 0, 0 );
		if ( PicassoFxLineEdits.Delete( "", 0, 0 ) is not null ) failures.Add( "LineEdits: deleting in an empty text did something" );

		// Move: past the neighbour, the selection with it; nothing past the edges
		Check( failures, "move up", text, PicassoFxLineEdits.Move( text, 4, 4, true ), "\tbb\na\nccc", 2, 2 );
		Check( failures, "move down", text, PicassoFxLineEdits.Move( text, 4, 4, false ), "a\nccc\n\tbb", 8, 8 );
		Check( failures, "move two lines down", text, PicassoFxLineEdits.Move( text, 0, 4, false ), "ccc\na\n\tbb", 4, 8 );
		if ( PicassoFxLineEdits.Move( text, 0, 0, true ) is not null ) failures.Add( "LineEdits: moved the first line up" );
		if ( PicassoFxLineEdits.Move( text, 8, 8, false ) is not null ) failures.Add( "LineEdits: moved the last line down" );

		// New lines keep the indent (one more after a {)
		Check( failures, "new line below", text, PicassoFxLineEdits.NewLineBelow( text, 3, "\t" ), "a\n\tbb\n\t\nccc", 7, 7 );
		var block = "if ( x ) {\n}";
		Check( failures, "new line below a {", block, PicassoFxLineEdits.NewLineBelow( block, 2, "\t" ), "if ( x ) {\n\t\n}", 12, 12 );
		Check( failures, "new line above", text, PicassoFxLineEdits.NewLineAbove( text, 4 ), "a\n\t\n\tbb\nccc", 3, 3 );

		// The whole line for Ctrl+C / Ctrl+X with nothing selected
		if ( PicassoFxLineEdits.WholeLines( text, 3, 3 ) != "\tbb\n" ) failures.Add( "LineEdits: Ctrl+C copied '" + PicassoFxLineEdits.WholeLines( text, 3, 3 ) + "'" );
		Check( failures, "cut", text, PicassoFxLineEdits.Cut( text, 0 ), "\tbb\nccc", 0, 0 );

		// Home: first non-blank, then the line's start
		if ( PicassoFxLineEdits.SmartHome( text, 5 ) != 3 ) failures.Add( "LineEdits: Home went to " + PicassoFxLineEdits.SmartHome( text, 5 ) );
		if ( PicassoFxLineEdits.SmartHome( text, 3 ) != 2 ) failures.Add( "LineEdits: Home twice went to " + PicassoFxLineEdits.SmartHome( text, 3 ) );

		// Words: names, runs of signs, blanks skipped, lines stop it
		var code = "var x = Math.Sin( t );\nnext";
		if ( PicassoFxLineEdits.WordRight( code, 0 ) != 3 ) failures.Add( "LineEdits: Ctrl+Right from 0 went to " + PicassoFxLineEdits.WordRight( code, 0 ) );
		if ( PicassoFxLineEdits.WordRight( code, 3 ) != 5 ) failures.Add( "LineEdits: Ctrl+Right past a blank went to " + PicassoFxLineEdits.WordRight( code, 3 ) );
		if ( PicassoFxLineEdits.WordRight( code, 12 ) != 13 ) failures.Add( "LineEdits: Ctrl+Right over a dot went to " + PicassoFxLineEdits.WordRight( code, 12 ) );
		if ( PicassoFxLineEdits.WordRight( code, 22 ) != 23 ) failures.Add( "LineEdits: Ctrl+Right at a line's end went to " + PicassoFxLineEdits.WordRight( code, 22 ) );
		if ( PicassoFxLineEdits.WordLeft( code, 16 ) != 13 ) failures.Add( "LineEdits: Ctrl+Left went to " + PicassoFxLineEdits.WordLeft( code, 16 ) );
		if ( PicassoFxLineEdits.WordLeft( code, 23 ) != 22 ) failures.Add( "LineEdits: Ctrl+Left at a line's start went to " + PicassoFxLineEdits.WordLeft( code, 23 ) );
		if ( PicassoFxLineEdits.WordLeft( code, 0 ) != 0 ) failures.Add( "LineEdits: Ctrl+Left at the start moved" );
		Check( failures, "Ctrl+Backspace", code, PicassoFxLineEdits.DeleteWordLeft( code, 16, 16 ), "var x = Math.( t );\nnext", 13, 13 );
		Check( failures, "Ctrl+Delete", code, PicassoFxLineEdits.DeleteWordRight( code, 4, 4 ), "var  = Math.Sin( t );\nnext", 4, 4 );
		Check( failures, "Ctrl+Backspace over a selection", code, PicassoFxLineEdits.DeleteWordLeft( code, 0, 4 ), "x = Math.Sin( t );\nnext", 0, 0 );
		if ( PicassoFxLineEdits.DeleteWordLeft( code, 0, 0 ) is not null ) failures.Add( "LineEdits: Ctrl+Backspace at the start did something" );
		return failures;
	}

	static void Check( List<string> failures, string what, string text, PicassoFxLineEdit edit, string want, int from, int to )
	{
		if ( edit is null )
		{
			failures.Add( "LineEdits: " + what + ": nothing done" );
			return;
		}

		var got = edit.Apply( text );
		if ( got != want ) failures.Add( "LineEdits: " + what + ": '" + Show( got ) + "' (want '" + Show( want ) + "')" );
		if ( edit.SelectFrom != from || edit.SelectTo != to ) failures.Add( $"LineEdits: {what}: selection {edit.SelectFrom}..{edit.SelectTo} (want {from}..{to})" );
	}

	static string Show( string text ) => text.Replace( "\n", "\\n" ).Replace( "\t", "\\t" );
}
