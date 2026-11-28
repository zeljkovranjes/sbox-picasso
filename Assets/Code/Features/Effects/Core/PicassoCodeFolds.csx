/// <summary>
/// The parts of a script or appearance code the editor can fold (<see cref="PicassoCodeFold"/>), read from the
/// tolerant lexer's tokens and comments (so a 100 KB text costs a pass over its tokens, not its characters):
/// - data: a text longer than <see cref="DataLength"/> characters, or texts joined by <c>+</c> that are (or span
///   <see cref="DataLines"/> lines or more), or a <c>new[] { … }</c> holding only texts and numbers that long; hidden
///   whole behind "[ 74 KB data ]". Texts inside folded data aren't parts of their own.
/// - blocks: a <c>{ }</c> spanning lines, its inside hidden behind " [ 12 lines ] ".
/// - sections: a <c>// heading</c> at a line's start after a blank line (or at the top), down to the last line before
///   the next heading; the lines under it hidden.
/// <see cref="Find"/> gives them in order of where they start (an outer one before an inner one at the same place).
/// </summary>
public static class PicassoCodeFolds
{
	/// <summary>Data this many characters long (or more) folds.</summary>
	public const int DataLength = 120;
	/// <summary>Data written over this many lines (or more) folds.</summary>
	public const int DataLines = 4;

	public static List<PicassoCodeFold> Find( string text, List<PicassoFxToken> tokens, List<int> commentStarts, List<int> commentLengths )
	{
		var found = new List<PicassoCodeFold>();
		if ( text is null || tokens is null ) return found;
		var opens = new List<int>();
		var pure = new List<bool>();
		var runStart = -1;
		var runEnd = -1;
		for ( int i = 0; i < tokens.Count; i++ )
		{
			var token = tokens[i];
			if ( token.Kind == PicassoFxToken.End ) break;

			if ( token.Kind == PicassoFxToken.Text )
			{
				if ( runEnd >= 0 && runEnd == i - 2 && tokens[i - 1].Is( "+" ) ) runEnd = i;
				else
				{
					AddRun( found, tokens, runStart, runEnd );
					runStart = i;
					runEnd = i;
				}
			}

			if ( token.Is( "{" ) )
			{
				if ( pure.Count > 0 ) pure[pure.Count - 1] = false;
				opens.Add( i );
				pure.Add( true );
				continue;
			}

			if ( token.Is( "}" ) && opens.Count > 0 )
			{
				var open = opens[opens.Count - 1];
				var onlyData = pure[pure.Count - 1];
				opens.RemoveAt( opens.Count - 1 );
				pure.RemoveAt( pure.Count - 1 );
				var fold = Close( tokens, open, i, onlyData );
				if ( fold is null ) continue;
				if ( fold.Kind == PicassoCodeFold.KindData )
				{
					// The texts inside are part of it, not parts of their own
					if ( runStart > open ) { runStart = -1; runEnd = -1; }
					while ( found.Count > 0 && found[found.Count - 1].Start > fold.Start ) found.RemoveAt( found.Count - 1 );
				}
				found.Add( fold );
				continue;
			}

			if ( pure.Count > 0 && !IsData( token ) ) pure[pure.Count - 1] = false;
		}

		AddRun( found, tokens, runStart, runEnd );
		AddSections( found, text, commentStarts, commentLengths );
		var sorted = Sorted( found );
		Name( sorted, text );
		return sorted;
	}

	// Texts, numbers and what joins or signs them
	static bool IsData( PicassoFxToken token )
	{
		if ( token.Kind == PicassoFxToken.Text || token.Kind == PicassoFxToken.Number ) return true;
		if ( token.Kind != PicassoFxToken.Symbol ) return false;
		return token.Value == "," || token.Value == "+" || token.Value == "-" || token.Value == ".";
	}

	// Texts joined by + (or one text) from token runStart to runEnd: data when long enough
	static void AddRun( List<PicassoCodeFold> found, List<PicassoFxToken> tokens, int runStart, int runEnd )
	{
		if ( runStart < 0 || runEnd < runStart ) return;
		var first = tokens[runStart];
		var last = tokens[runEnd];
		var start = first.Offset;
		var end = last.Offset + last.Length;
		var lines = last.Line - first.Line;
		if ( end - start < DataLength && lines + 1 < DataLines ) return;
		found.Add( new PicassoCodeFold { Kind = PicassoCodeFold.KindData, Start = start, End = end, Lines = lines, Chip = DataChip( end - start ) } );
	}

	// A { } closed: new[] { data } long enough is data (hidden whole), else a block over three lines or more
	static PicassoCodeFold Close( List<PicassoFxToken> tokens, int open, int close, bool onlyData )
	{
		var opener = tokens[open];
		var closer = tokens[close];
		var isList = open >= 3 && tokens[open - 1].Is( "]" ) && tokens[open - 2].Is( "[" ) && tokens[open - 3].Is( "new" );
		if ( isList && onlyData && close > open + 1 )
		{
			var first = tokens[open - 3];
			var start = first.Offset;
			var end = closer.Offset + closer.Length;
			if ( closer.Offset - opener.Offset > DataLength || closer.Line - opener.Line + 1 >= DataLines )
				return new PicassoCodeFold { Kind = PicassoCodeFold.KindData, Start = start, End = end, Lines = closer.Line - first.Line, Chip = DataChip( end - start ) };
		}

		var lines = closer.Line - opener.Line;
		if ( lines < 2 ) return null;
		return new PicassoCodeFold { Kind = PicassoCodeFold.KindBlock, Start = opener.Offset + opener.Length, End = closer.Offset, Lines = lines, Chip = " [ " + Count( lines - 1 ) + " ] " };
	}

	// Headings: a // comment at a line's start after a blank line (or the top); each folds to the next heading
	static void AddSections( List<PicassoCodeFold> found, string text, List<int> starts, List<int> lengths )
	{
		if ( starts is null || lengths is null ) return;
		var headings = new List<int>();
		var ends = new List<int>();
		for ( int i = 0; i < starts.Count && i < lengths.Count; i++ )
		{
			var at = starts[i];
			if ( at + 2 > text.Length || text[at] != '/' || text[at + 1] != '/' ) continue;
			var top = at == 0 || (at == 1 && text[0] == '\n') || (at >= 2 && text[at - 1] == '\n' && text[at - 2] == '\n');
			if ( !top ) continue;
			headings.Add( at );
			ends.Add( at + lengths[i] );
		}

		for ( int h = 0; h < headings.Count; h++ )
		{
			var start = ends[h];
			var end = h + 1 < headings.Count ? headings[h + 1] : text.Length;
			while ( end > start && (text[end - 1] == '\n' || text[end - 1] == ' ' || text[end - 1] == '\t' || text[end - 1] == '\r') ) end--;
			if ( end <= start ) continue;
			var lines = Breaks( text, start, end );
			if ( lines < 2 ) continue;
			found.Add( new PicassoCodeFold { Kind = PicassoCodeFold.KindSection, Start = start, End = end, Lines = lines, Chip = "  [ " + Count( lines ) + " ]" } );
		}
	}

	/// <summary>The line breaks from <paramref name="start"/> to <paramref name="end"/> (a native search a line, not a loop a character).</summary>
	public static int Breaks( string text, int start, int end )
	{
		var count = 0;
		var at = text.IndexOf( '\n', start );
		while ( at >= 0 && at < end )
		{
			count++;
			at = text.IndexOf( '\n', at + 1 );
		}
		return count;
	}

	static string Count( int lines ) => lines == 1 ? "1 line" : lines + " lines";

	/// <summary>The chip for data <paramref name="characters"/> long: "[ 812 B data ]", "[ 2.4 KB data ]", "[ 74 KB data ]".</summary>
	public static string DataChip( int characters )
	{
		if ( characters < 1024 ) return "[ " + characters + " B data ]";
		if ( characters < 10240 )
		{
			var tenths = (int)Math.Round( characters / 102.4 );
			return "[ " + (tenths / 10) + "." + (tenths % 10) + " KB data ]";
		}
		return "[ " + (int)Math.Round( characters / 1024.0 ) + " KB data ]";
	}

	// By start, an outer part before an inner one starting at the same place (sorting numbers: script objects can't be sorted by a lambda)
	static List<PicassoCodeFold> Sorted( List<PicassoCodeFold> found )
	{
		var keys = new List<long>();
		for ( int i = 0; i < found.Count; i++ )
		{
			var length = Math.Min( found[i].Length, 524287 );
			keys.Add( (long)found[i].Start * 1099511627776L + (long)(524287 - length) * 1048576L + i );
		}
		keys.Sort();
		var sorted = new List<PicassoCodeFold>();
		foreach ( var key in keys ) sorted.Add( found[(int)(key % 1048576L)] );
		return sorted;
	}

	// Keys: the kind, the code before it on its line (a section: its heading), and which of the same it is
	static void Name( List<PicassoCodeFold> folds, string text )
	{
		var seen = new Dictionary<string, int>();
		foreach ( var fold in folds )
		{
			var head = fold.Kind == PicassoCodeFold.KindSection ? Heading( text, fold.Start ) : Before( text, fold.Start );
			var key = (fold.Kind == PicassoCodeFold.KindData ? "d:" : fold.Kind == PicassoCodeFold.KindBlock ? "b:" : "s:") + head;
			var count = seen.ContainsKey( key ) ? seen[key] : 0;
			seen[key] = count + 1;
			fold.Key = key + "#" + count;
		}
	}

	// The code from the line's start to <paramref name="at"/>, trimmed, its last 120 characters
	static string Before( string text, int at )
	{
		var start = at == 0 ? 0 : text.LastIndexOf( '\n', at - 1 ) + 1;
		var head = text.Substring( start, at - start ).Trim();
		return head.Length <= 120 ? head : head.Substring( head.Length - 120 );
	}

	// A section's heading: its line (the fold starts at the line's end)
	static string Heading( string text, int end )
	{
		var start = end == 0 ? 0 : text.LastIndexOf( '\n', end - 1 ) + 1;
		var head = text.Substring( start, end - start ).Trim();
		return head.Length <= 120 ? head : head.Substring( 0, 120 );
	}
}
