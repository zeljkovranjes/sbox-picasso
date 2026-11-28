/// <summary>
/// Engine-free checks of code folding: <see cref="PicassoCodeFolds"/> finds data (long texts, texts joined by +, a
/// new[] { … } of texts), blocks and sections in appearance code and leaves short code alone; <see cref="PicassoCodeFoldView"/>
/// shows the folded text, maps places both ways, takes edits of the shown text back to the full text exactly (typing
/// around a chip, deleting a chip with its selection, refusing an edit into a chip), keeps folds through edits,
/// undoes and redoes to the same text, and numbers the shown lines truly. <see cref="Run"/> returns the failures.
/// </summary>
public static class PicassoCodeFoldsTests
{
	public static List<string> Run()
	{
		var failures = new List<string>();
		var data = Repeat( "iVBORw0KGgoAAAANSUhEUgAAA", 40 );
		var points = Repeat( "0.12,0.34,", 20 );
		var text = "// Picasso appearance code\n"
			+ "Character.Model( \"citizen\" );\n"
			+ "\n"
			+ "// Paint: pictures\n"
			+ "Paint.Model( \"citizen\" );\n"
			+ "Paint.Picture( \"skin\", new[] {\n"
			+ "\t\"" + data.Substring( 0, 200 ) + "\",\n"
			+ "\t\"" + data.Substring( 200, 200 ) + "\",\n"
			+ "\t\"" + data.Substring( 400, 200 ) + "\",\n"
			+ "\t\"" + data.Substring( 600, 200 ) + "\",\n"
			+ "} );\n"
			+ "Paint.Finish( \"skin\", new[] { \"AAAA\" } );\n"
			+ "Paint.Stroke( \"skin\", \"arms\", Brush.Round, Color.Parse( \"#ff0000\" ), 0.5, 7, \"" + points + "\" );\n"
			+ "\n"
			+ "// Effects\n"
			+ "Effects.Code( \"Halo\",\n"
			+ "\t\"var a = 1;\\n\" +\n"
			+ "\t\"var b = 2;\\n\" +\n"
			+ "\t\"var c = 3;\\n\" +\n"
			+ "\t\"var d = 4;\\n\" );\n"
			+ "if ( true )\n"
			+ "{\n"
			+ "\tx = 1;\n"
			+ "\ty = 2;\n"
			+ "}\n";
		var lexer = new PicassoFxLexer();
		lexer.Tolerant = true;
		lexer.Read( text );
		var folds = PicassoCodeFolds.Find( text, lexer.Tokens, lexer.CommentStarts, lexer.CommentLengths );

		// What it finds
		var picture = FindAt( folds, text, "new[] {\n", PicassoCodeFold.KindData );
		if ( picture is null ) failures.Add( "Folds: the picture's new[] { … } isn't data" );
		else if ( text.Substring( picture.End - 1, 1 ) != "}" || picture.Lines != 5 ) failures.Add( "Folds: the picture's data spans '" + Ends( text, picture ) + "', " + picture.Lines + " lines" );
		if ( FindAt( folds, text, "new[] { \"AAAA\"", PicassoCodeFold.KindData ) is not null ) failures.Add( "Folds: a short new[] { } folds" );
		var stroke = FindAt( folds, text, "\"" + points.Substring( 0, 10 ), PicassoCodeFold.KindData );
		if ( stroke is null ) failures.Add( "Folds: a stroke's long points text isn't data" );
		else if ( stroke.End - stroke.Start != points.Length + 2 ) failures.Add( "Folds: the stroke's data is " + (stroke.End - stroke.Start) + " long" );
		var script = FindAt( folds, text, "\"var a", PicassoCodeFold.KindData );
		if ( script is null ) failures.Add( "Folds: texts joined by + over four lines aren't data" );
		else if ( !text.Substring( script.Start, script.End - script.Start ).EndsWith( "var d = 4;\\n\"" ) ) failures.Add( "Folds: the joined texts end at '" + Ends( text, script ) + "'" );
		var block = FindAt( folds, text, "\n\tx = 1;", PicassoCodeFold.KindBlock );
		if ( block is null ) failures.Add( "Folds: the if's block isn't a fold" );
		else if ( block.Chip != " [ 2 lines ] " ) failures.Add( "Folds: the block's chip is '" + block.Chip + "'" );
		var section = FindKind( folds, PicassoCodeFold.KindSection, "s:// Paint: pictures#0" );
		if ( section is null ) failures.Add( "Folds: the Paint heading has no section" );
		else if ( !text.Substring( section.Start, section.End - section.Start ).TrimEnd().EndsWith( "\" );" ) ) failures.Add( "Folds: the Paint section ends at '" + Ends( text, section ) + "'" );
		if ( FindKind( folds, PicassoCodeFold.KindSection, "s:// Picasso appearance code#0" ) is not null ) failures.Add( "Folds: a one-line section folds" );
		foreach ( var fold in folds )
			if ( picture is not null && fold.Kind == PicassoCodeFold.KindData && fold.Start > picture.Start && fold.End <= picture.End ) failures.Add( "Folds: a text inside the picture's data is a fold of its own" );
		for ( int i = 1; i < folds.Count; i++ )
			if ( folds[i].Start < folds[i - 1].Start ) failures.Add( "Folds: not in order of start at " + i );
		if ( PicassoCodeFolds.DataChip( 75776 ) != "[ 74 KB data ]" || PicassoCodeFolds.DataChip( 2458 ) != "[ 2.4 KB data ]" || PicassoCodeFolds.DataChip( 812 ) != "[ 812 B data ]" )
			failures.Add( "Folds: data chips read " + PicassoCodeFolds.DataChip( 75776 ) + ", " + PicassoCodeFolds.DataChip( 2458 ) + ", " + PicassoCodeFolds.DataChip( 812 ) );

		if ( picture is null || section is null ) return failures;
		var chipText = picture.Chip;

		// Every data folded: the statement's start and a chip, nothing else of the data
		var view = new PicassoCodeFoldView();
		view.Load( text );
		var all = new List<PicassoCodeFold>();
		foreach ( var fold in folds ) if ( fold.Kind == PicassoCodeFold.KindData ) all.Add( fold );
		view.FoldAll( all );
		if ( view.Display.IndexOf( "Paint.Picture( \"skin\", " + chipText + " );\n" ) < 0 ) failures.Add( "View: the picture doesn't show folded: " + Short( view.Display ) );
		if ( view.Display.IndexOf( data.Substring( 0, 20 ) ) >= 0 ) failures.Add( "View: the folded data still shows" );
		if ( view.Full != text ) failures.Add( "View: folding changed the text" );

		// Places both ways
		var after = view.Display.IndexOf( "Paint.Finish" );
		if ( view.ToFull( after, false ) != text.IndexOf( "Paint.Finish" ) ) failures.Add( "View: a place after a chip maps to " + view.ToFull( after, false ) );
		if ( view.ToDisplay( text.IndexOf( "Paint.Finish" ) ) != after ) failures.Add( "View: the full place maps to " + view.ToDisplay( text.IndexOf( "Paint.Finish" ) ) );
		var chip = view.Display.IndexOf( chipText );
		if ( view.ToFull( chip + 3, false ) != picture.Start || view.ToFull( chip + 3, true ) != picture.End ) failures.Add( "View: inside a chip doesn't map to its fold's ends" );
		if ( view.ToDisplay( picture.Start + 50 ) != chip ) failures.Add( "View: a hidden place doesn't show at its chip" );
		if ( !view.IsHidden( picture.Start + 1 ) || view.IsHidden( picture.Start ) ) failures.Add( "View: IsHidden is wrong at the fold's start" );

		// Line numbers: true numbers, the folded lines skipped
		var numbers = view.LineNumbers().Split( '\n' );
		if ( numbers.Length != view.ShownLines() ) failures.Add( "View: " + numbers.Length + " numbers for " + view.ShownLines() + " lines" );
		var finishLine = PicassoCodeFolds.Breaks( view.Display, 0, after );
		var trueLine = PicassoFxCodeText.LineOf( text, text.IndexOf( "Paint.Finish" ) );
		if ( finishLine >= numbers.Length || numbers[finishLine] != trueLine.ToString() ) failures.Add( "View: the line after the fold is numbered " + (finishLine < numbers.Length ? numbers[finishLine] : "-") + ", not " + trueLine );

		// Typing before a chip, after a chip and between chips goes to the right place in the full text
		var original = view.Full;
		var at = view.Display.IndexOf( chipText );
		Type( view, at, "X", failures, "before the chip" );
		if ( view.Full.IndexOf( "\"skin\", Xnew[] {" ) < 0 ) failures.Add( "View: typed before the chip landed elsewhere" );
		at = view.Display.IndexOf( chipText ) + chipText.Length;
		Type( view, at, "Y", failures, "after the chip" );
		if ( view.Full.IndexOf( "} );".Insert( 1, "Y" ) ) < 0 ) failures.Add( "View: typed after the chip landed elsewhere" );
		if ( view.Display.IndexOf( chipText ) < 0 ) failures.Add( "View: typing beside the chip unfolded it" );

		// Typing into a chip is refused, naming its fold
		at = view.Display.IndexOf( chipText ) + 3;
		var before = view.Full;
		var into = view.Display.Substring( 0, at ) + "Z" + view.Display.Substring( at );
		if ( view.DisplayEdit( into, at + 1, 50f ) || view.Touched is null || view.Full != before ) failures.Add( "View: typing into a chip was taken" );

		// Undo and redo bring back the exact texts
		while ( view.CanUndo ) view.Undo();
		if ( view.Full != original ) failures.Add( "View: undo didn't bring back the text" );
		if ( view.Display.IndexOf( chipText ) < 0 ) failures.Add( "View: undo unfolded the data" );
		view.Redo();
		view.Redo();
		if ( view.Full != before ) failures.Add( "View: redo didn't bring back the edits" );
		while ( view.CanUndo ) view.Undo();

		// A selection over a chip deleted takes the whole data with it; undo puts it back
		var lineStart = view.Display.IndexOf( "Paint.Picture" );
		var lineEnd = view.Display.IndexOf( '\n', lineStart ) + 1;
		var cut = view.Display.Substring( 0, lineStart ) + view.Display.Substring( lineEnd );
		if ( !view.DisplayEdit( cut, lineStart, 60f ) ) failures.Add( "View: deleting a line with a chip was refused" );
		else if ( view.Full.IndexOf( "Paint.Picture" ) >= 0 || view.Full.IndexOf( data.Substring( 0, 20 ) ) >= 0 ) failures.Add( "View: deleting the chip's line left its data" );
		view.Undo();
		if ( view.Full != original ) failures.Add( "View: undoing the delete didn't bring the data back" );

		// A copy of a chip's line pasted is refused (its chip's text isn't code)
		view.Fold( picture );
		lineStart = view.Display.IndexOf( "Paint.Picture" );
		lineEnd = view.Display.IndexOf( '\n', lineStart ) + 1;
		var pasted = view.Display.Substring( 0, lineStart ) + view.Display.Substring( lineStart, lineEnd - lineStart ) + view.Display.Substring( lineStart );
		if ( view.DisplayEdit( pasted, lineEnd, 70f ) ) failures.Add( "View: a chip's text pasted was taken as code" );

		// An edit of the full text into a fold unfolds it; edits around it keep it
		var stay = view.Folded.Count;
		view.Edit( 0, 0, "// top\n", PicassoCodeFoldView.EditSingle, 80f );
		if ( view.Folded.Count != stay || view.Full != "// top\n" + original ) failures.Add( "View: an edit above the folds lost one" );
		var hidden = view.Full.IndexOf( data.Substring( 0, 20 ) );
		view.Edit( hidden, hidden + 1, "Q", PicassoCodeFoldView.EditSingle, 81f );
		if ( view.Folded.Count != stay - 1 || view.Display.IndexOf( data.Substring( 1, 19 ) ) < 0 ) failures.Add( "View: an edit inside a fold didn't unfold it" );
		if ( view.Full.Substring( hidden, 1 ) != "Q" ) failures.Add( "View: the edit inside the fold went elsewhere" );

		// Unfolding everything shows the text as it is
		view.UnfoldAll();
		if ( view.Display != view.Full ) failures.Add( "View: unfolded, the shown text differs" );

		// Colours: runs agree with the per-character classes; the shown window copies them around chips, and chips
		// take the chip key with the marks inside them
		var highlighter = new PicassoFxHighlighter( new PicassoFxLibrary() );
		var classes = highlighter.Classify( text, lexer );
		var runs = highlighter.Runs( text, lexer );
		for ( int i = 0; i < classes.Length; i++ )
			if ( runs.ClassAt( i ) != classes[i] ) { failures.Add( "Runs: class at " + i + " is " + runs.ClassAt( i ) + ", not " + classes[i] ); break; }
		view.Load( text );
		view.Fold( picture );
		var marks = new List<int> { picture.Start + 40, 16 };
		var shownKeys = view.WindowKeys( runs, 0, view.Display.Length, 14, marks );
		var chipAt = view.Display.IndexOf( chipText );
		if ( shownKeys.Length != view.Display.Length || shownKeys[chipAt] != (14 | 16) ) failures.Add( "View: the chip's colour is off" );
		for ( int i = 0; i < shownKeys.Length; i++ )
		{
			if ( i >= chipAt && i < chipAt + chipText.Length ) continue;
			if ( shownKeys[i] != classes[view.ToFull( i, false )] ) { failures.Add( "View: the shown colour at " + i + " is off" ); break; }
		}
		var window = view.WindowKeys( runs, chipAt - 5, chipAt + chipText.Length + 9, 14, null );
		if ( window.Length != chipText.Length + 14 || window[5] != 14 || window[4] != shownKeys[chipAt - 1] || window[window.Length - 1] != shownKeys[chipAt + chipText.Length + 8] ) failures.Add( "View: a window of the shown colours is off" );

		// Runs follow edits without a read: typing inside a name, typing after it, deleting across tokens
		ShiftCase( failures, highlighter, "var abc = 1;\nvar d = \"text\";", 5, 5, "x" );
		ShiftCase( failures, highlighter, "var abc = 1;\nvar d = \"text\";", 7, 7, "q" );
		ShiftCase( failures, highlighter, "var abc = 1;\nvar d = \"text\";", 0, 0, "// note\n" );
		ShiftCase( failures, highlighter, "var abc = 1;\nvar d = \"text\";", 4, 13, "" );

		// Nested folds: a section over folded data shows one chip; unfolding the section shows the data's chip again
		view.Load( text );
		view.Fold( picture );
		view.Fold( section );
		if ( view.Shown.Count != 1 || view.Display.IndexOf( chipText ) >= 0 ) failures.Add( "View: a folded section still shows the data's chip" );
		view.Unfold( section.Start, section.End );
		if ( view.Display.IndexOf( "Paint.Picture( \"skin\", " + chipText + " );" ) < 0 ) failures.Add( "View: the data didn't stay folded under the section" );
		return failures;
	}

	// The runs of <paramref name="text"/> shifted by replacing start to end with <paramref name="insert"/> agree with a
	// fresh read of the result everywhere outside the inserted characters (those stay provisional until the read)
	static void ShiftCase( List<string> failures, PicassoFxHighlighter highlighter, string text, int start, int end, string insert )
	{
		var lexer = new PicassoFxLexer();
		lexer.Tolerant = true;
		lexer.Read( text );
		var runs = highlighter.Runs( text, lexer );
		var after = text.Substring( 0, start ) + insert + text.Substring( end );
		runs.Shift( start, end, start + insert.Length );
		lexer.Read( after );
		var fresh = highlighter.Runs( after, lexer );
		for ( int i = 0; i < after.Length; i++ )
		{
			if ( i >= start && i < start + insert.Length ) continue;
			if ( runs.ClassAt( i ) == fresh.ClassAt( i ) ) continue;
			failures.Add( "Runs: after replacing " + start + ".." + end + " with '" + insert.Replace( "\n", "\\n" ) + "', the class at " + i + " is " + runs.ClassAt( i ) + ", a read says " + fresh.ClassAt( i ) );
			return;
		}
	}

	// Types <paramref name="text"/> at shown place <paramref name="at"/> as the entry would
	static void Type( PicassoCodeFoldView view, int at, string text, List<string> failures, string where )
	{
		var shown = view.Display.Substring( 0, at ) + text + view.Display.Substring( at );
		if ( !view.DisplayEdit( shown, at + text.Length, 10f ) ) failures.Add( "View: typing " + where + " was refused" );
		else if ( view.Display != shown ) failures.Add( "View: typing " + where + " shows '" + Short( view.Display ) + "'" );
	}

	static PicassoCodeFold FindAt( List<PicassoCodeFold> folds, string text, string startsWith, int kind )
	{
		foreach ( var fold in folds )
			if ( fold.Kind == kind && string.CompareOrdinal( text, fold.Start, startsWith, 0, startsWith.Length ) == 0 ) return fold;
		return null;
	}

	static PicassoCodeFold FindKind( List<PicassoCodeFold> folds, int kind, string key )
	{
		foreach ( var fold in folds ) if ( fold.Kind == kind && fold.Key == key ) return fold;
		return null;
	}

	static string Ends( string text, PicassoCodeFold fold )
	{
		var part = text.Substring( fold.Start, fold.End - fold.Start );
		return part.Length <= 40 ? part : part.Substring( 0, 20 ) + " .. " + part.Substring( part.Length - 20 );
	}

	static string Short( string text ) => text.Length <= 300 ? text : text.Substring( 0, 300 );

	static string Repeat( string piece, int times )
	{
		var text = new System.Text.StringBuilder();
		for ( int i = 0; i < times; i++ ) text.Append( piece );
		return text.ToString();
	}
}
