/// <summary>
/// Engine-free checks of what the code editor reads from a script: colour literals and their rewriting, the outline's
/// declarations (go to definition), find, comment toggling and colouring. <see cref="Run"/> returns the failures.
/// </summary>
public static class PicassoFxEditorTests
{
	public static List<string> Run()
	{
		var failures = new List<string>();
		var library = new PicassoFxLibrary();
		var source = "var a = Color.Parse( \"#ff8000\" );\nvar b = new Color( 1, 0.5, 0, 0.25 );\nvar c = Color.Red;\nvar d = Color.FromHsv( 120, 1, 1 );\n"
			+ "float Twice( float x ) => x * 2;\nvoid OnUpdate( float dt )\n{\n\tvar a = Twice( dt );\n\tforeach ( var p in new[] { 1 } ) a += p;\n}\n";
		var lexer = new PicassoFxLexer();
		lexer.Tolerant = true;
		lexer.Read( source );

		var literals = new PicassoFxColourLiterals( library ).Find( lexer.Tokens );
		if ( literals.Count != 4 ) failures.Add( $"Found {literals.Count} colour literals, not 4" );
		else
		{
			if ( literals[0].Form != PicassoFxColourLiteral.FormHex || Math.Abs( literals[0].G - 128 / 255.0 ) > 0.001 ) failures.Add( "The hex literal read wrong" );
			if ( literals[1].Form != PicassoFxColourLiteral.FormNumbers || literals[1].A != 0.25 ) failures.Add( "The numbers literal read wrong" );
			if ( literals[3].Form != PicassoFxColourLiteral.FormHsv || literals[3].G < 0.99 ) failures.Add( "The hsv literal read wrong" );
			var rewritten = PicassoFxColourLiterals.Rewrite( source, literals[1], 0, 0.5, 1 );
			if ( rewritten.IndexOf( "new Color( 0, 0.5, 1, 0.25 )" ) < 0 ) failures.Add( "Numbers weren't written back in their form" );
			rewritten = PicassoFxColourLiterals.Rewrite( source, literals[2], 0, 0, 1 );
			if ( rewritten.IndexOf( "Color.Parse( \"#0000ff\" )" ) < 0 ) failures.Add( "A named colour wasn't written as Color.Parse" );
			rewritten = PicassoFxColourLiterals.Rewrite( source, literals[0], 0, 1, 0 );
			if ( rewritten.IndexOf( "\"#00ff00\"" ) < 0 ) failures.Add( "A hex colour wasn't written back" );
		}

		var outline = new PicassoFxOutline();
		outline.Read( source, lexer.Tokens );
		var inner = source.IndexOf( "a += p" );
		var found = outline.Find( "a", inner );
		if ( found < 0 || outline.Lines[found] != 8 ) failures.Add( "Go to definition of the inner 'a' didn't find line 8" );
		found = outline.Find( "Twice", 0 );
		if ( found < 0 || outline.Lines[found] != 5 ) failures.Add( "Go to definition of Twice didn't find line 5" );
		found = outline.Find( "p", inner + 5 );
		if ( found < 0 || outline.Lines[found] != 9 ) failures.Add( "Go to definition of the foreach's p didn't find line 9" );
		found = outline.Find( "dt", source.IndexOf( "Twice( dt )" ) + 7 );
		if ( found < 0 || outline.Kinds[found] != PicassoFxOutline.KindArgument ) failures.Add( "OnUpdate's dt wasn't an argument" );

		if ( PicassoFxCodeText.Find( "Var var VAR variable", "var", false, true ).Count != 3 ) failures.Add( "Whole-word, any-case find counted wrong" );
		if ( PicassoFxCodeText.Find( "Var var VAR variable", "var", true, false ).Count != 2 ) failures.Add( "Match-case find counted wrong" );
		var toggled = PicassoFxCodeText.ToggleComment( "a;\n\tb;\n", 0, 5 );
		if ( toggled != "// a;\n\t// b;\n" ) failures.Add( "Commenting out gave: " + toggled );
		if ( PicassoFxCodeText.ToggleComment( toggled, 0, 8 ) != "a;\n\tb;\n" ) failures.Add( "Commenting back in failed" );
		if ( PicassoFxCodeText.MatchingBracket( "f( a[0] )", 1 ) != 8 ) failures.Add( "The matching bracket was missed" );

		var classes = new PicassoFxHighlighter( library ).Classify( source, lexer );
		if ( classes[0] != PicassoFxHighlighter.Keyword ) failures.Add( "var wasn't a keyword" );
		if ( classes[source.IndexOf( "Parse" )] != PicassoFxHighlighter.Function ) failures.Add( "Color.Parse wasn't a function" );
		if ( classes[source.IndexOf( "\"#ff" )] != PicassoFxHighlighter.Text ) failures.Add( "A text wasn't a text" );
		if ( classes[source.IndexOf( "foreach" )] != PicassoFxHighlighter.Control ) failures.Add( "foreach wasn't control flow" );

		var docs = new PicassoFxDocs( library );
		var completer = new PicassoFxCompleter( library, docs );
		var typed = "var ring = Shape();\nvar r = Math.Si";
		var offered = completer.At( typed, typed.Length, outline, false );
		if ( offered.Count == 0 || offered[0].Label != "Sign" && offered[0].Label != "Sin" ) failures.Add( "Math.Si didn't offer Sin first" );
		if ( completer.WordStart != typed.Length - 2 ) failures.Add( "The completed word's start was wrong" );
		typed = "var g = Sprite();\ng.Siz";
		offered = completer.At( typed, typed.Length, outline, false );
		if ( offered.Count == 0 || offered[0].Label != "Size" ) failures.Add( "A member wasn't offered after a dot" );
		// Accepting reads the word at the caret from the text as it is now: a list made at "sparks.S" and accepted after
		// the "i" typed in the same frame still replaces "Si" (once gave "sparks.SiSize" / "sparks.Scalei")
		var made = "var sparks = Sprite();\nsparks.S";
		offered = completer.At( made, made.Length, outline, false );
		PicassoFxCompletion size = null;
		foreach ( var o in offered ) if ( o.Label == "Size" ) size = o;
		var live = made + "i\nsparks.Amount = 3;";
		var liveCaret = made.Length + 1;
		if ( size is null ) failures.Add( "sparks.S didn't offer Size" );
		else
		{
			var edit = completer.Accept( live, liveCaret, size, "\t" );
			var after = live.Substring( 0, edit.Start ) + edit.Text + live.Substring( edit.End );
			if ( after != "var sparks = Sprite();\nsparks.Size\nsparks.Amount = 3;" ) failures.Add( $"Accepting Size gave \"{after}\"" );
			if ( edit.Caret != edit.Start + 4 ) failures.Add( "The caret wasn't after the accepted Size" );
		}
		var mathTyped = "x = Math.Si";
		offered = completer.At( mathTyped, mathTyped.Length, outline, false );
		PicassoFxCompletion sin = null;
		foreach ( var o in offered ) if ( o.Label == "Sin" ) sin = o;
		if ( sin is not null )
		{
			var edit = completer.Accept( mathTyped, mathTyped.Length, sin, "\t" );
			var after = mathTyped.Substring( 0, edit.Start ) + edit.Text + mathTyped.Substring( edit.End );
			if ( after != "x = Math.Sin(  )" || edit.Caret != "x = Math.Sin( ".Length ) failures.Add( $"Accepting Math.Sin gave \"{after}\" caret {edit.Caret}" );
		}
		else failures.Add( "Math.Si didn't offer Sin" );
		var ownOutline = new PicassoFxOutline();
		var ownSource = "var glowing = Sprite();\ngl";
		var ownLexer = new PicassoFxLexer();
		ownLexer.Tolerant = true;
		ownLexer.Read( ownSource );
		ownOutline.Read( ownSource, ownLexer.Tokens );
		offered = completer.At( ownSource, ownSource.Length, ownOutline, false );
		if ( offered.Count == 0 || offered[0].Label != "glowing" ) failures.Add( "The script's own name wasn't offered" );
		var hovered = completer.DocAt( "x = Math.Sin( t );", 10 );
		if ( hovered is null || hovered.Key != "Math.Sin" ) failures.Add( "Hover on Math.Sin found no entry" );
		var call = completer.CallAt( "x = Math.Clamp( 1, ", 19 );
		if ( call is null || call.Key != "Math.Clamp" || completer.Argument != 1 ) failures.Add( "Signature help missed Math.Clamp's second argument" );

		return failures;
	}
}
