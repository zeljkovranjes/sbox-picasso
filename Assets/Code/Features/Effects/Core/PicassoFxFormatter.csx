/// <summary>
/// Writes a script in the house style (the editor's Format, Alt+Shift+F), keeping its lines, comments, texts and names
/// as written: each line indented with tabs by the blocks it is in (one more inside an open bracket, and for the one
/// statement of an <c>if</c> / <c>for</c> / <c>while</c> / <c>else</c> without braces), spaces around operators and
/// inside a call's, a keyword's and a lambda's brackets (<c>Math.Sin( t * 4 )</c>, <c>if ( c )</c>, <c>( p ) =&gt;</c>),
/// none inside grouping brackets or an index (<c>(a + b) * c</c>, <c>list[i]</c>), no space at a line's end, one blank
/// line at most between paragraphs.
/// </summary>
public sealed class PicassoFxFormatter
{
	// Names that are no value: a bracket after one groups, a minus after one is a sign
	HashSet<string> NoValue = new HashSet<string> { "if", "for", "foreach", "while", "switch", "return", "in", "else", "new", "case" };
	// Statements whose one statement may follow on the next line without braces
	HashSet<string> Leads = new HashSet<string> { "if", "for", "foreach", "while", "else" };

	PicassoFxLexer _lexer = new PicassoFxLexer();

	public PicassoFxFormatter()
	{
		_lexer.Tolerant = true;
	}

	/// <summary><paramref name="source"/> formatted; null when it doesn't read as tokens or its brackets don't pair (the editor then keeps it as it is).</summary>
	public string Format( string source )
	{
		source = source ?? "";
		if ( !_lexer.Read( source ) || _lexer.Error is not null ) return null;
		var tokens = _lexer.Tokens;
		var count = tokens.Count - 1;
		var spaced = Brackets( tokens, count );
		if ( spaced is null ) return null;

		var starts = _lexer.CommentStarts;
		var lengths = _lexer.CommentLengths;
		var text = new System.Text.StringBuilder( source.Length + source.Length / 8 );
		var open = new List<string>();
		var line = new System.Text.StringBuilder();
		var lineFirst = "";
		var lineLast = "";
		var lineOpen = false;
		var single = false;
		var blankBefore = false;
		var lastEnd = -1;
		var t = 0;
		var c = 0;
		PicassoFxToken previous = null;
		var previousUnary = false;
		var emitted = false;

		while ( t < count || c < starts.Count )
		{
			var isComment = c < starts.Count && (t >= count || starts[c] < tokens[t].Offset);
			var at = isComment ? starts[c] : tokens[t].Offset;
			var length = isComment ? lengths[c] : tokens[t].Length;
			var token = isComment ? null : tokens[t];

			// A new line when the source has one between the last item and this one
			var newLine = lastEnd < 0 || Breaks( source, lastEnd, at );
			if ( newLine )
			{
				if ( lastEnd >= 0 )
				{
					// The line before, finished: a lone if / for / while / else leads the next line in by one
					single = !lineOpen && Leads.Contains( lineFirst ) && lineLast != "{" && lineLast != ";" && lineLast != "}";
					Flush( text, line, emitted );
					emitted = true;
					blankBefore = Blank( source, lastEnd, at );
				}

				if ( blankBefore && text.Length > 0 ) text.Append( '\n' );
				var depth = 0;
				var extra = false;
				var closes = token is not null && token.Kind == PicassoFxToken.Symbol && (token.Value == "}" || token.Value == ")" || token.Value == "]");
				var top = open.Count - (closes ? 1 : 0);
				for ( int i = 0; i < top; i++ ) if ( open[i] == "{" ) depth++;
				if ( top > 0 && open[top - 1] != "{" ) extra = true;
				if ( single && !(token is not null && token.Is( "{" )) ) extra = true;
				single = false;
				if ( extra ) depth++;
				line.Append( '\t', depth );
				lineFirst = token is null ? "" : token.Value;
				previous = null;
				previousUnary = false;
			}
			else if ( isComment || previous is null || Spaced( previous, token, open, spaced, t, previousUnary ) ) line.Append( ' ' );

			line.Append( source, at, length );
			lastEnd = at + length;
			if ( isComment )
			{
				c++;
				continue;
			}

			previousUnary = (token.Is( "-" ) || token.Is( "!" ) || token.Is( "++" ) || token.Is( "--" )) && !(previous is not null && EndsValue( previous ));
			if ( token.Is( "!" ) ) previousUnary = true;
			if ( token.Kind == PicassoFxToken.Symbol )
			{
				var v = token.Value;
				if ( v == "{" || v == "(" || v == "[" ) open.Add( v );
				else if ( (v == "}" || v == ")" || v == "]") && open.Count > 0 ) open.RemoveAt( open.Count - 1 );
			}

			lineLast = token.Value;
			lineOpen = open.Count > 0 && open[open.Count - 1] != "{";
			previous = token;
			t++;
		}

		if ( lastEnd >= 0 ) Flush( text, line, emitted );
		if ( source.EndsWith( "\n" ) ) text.Append( '\n' );
		return text.ToString();
	}

	// Whether each ( at token i is spaced inside: a call's (after a value), a keyword's (if, for, ...) or a lambda's
	// parameters (its ) followed by =>); not a grouping. Null when the brackets don't pair.
	List<bool> Brackets( List<PicassoFxToken> tokens, int count )
	{
		var spaced = new List<bool>();
		var stack = new List<int>();
		for ( int i = 0; i < count; i++ )
		{
			spaced.Add( false );
			var token = tokens[i];
			if ( token.Kind != PicassoFxToken.Symbol ) continue;
			var v = token.Value;
			if ( v == "(" || v == "[" || v == "{" )
			{
				stack.Add( i );
				if ( v == "(" ) spaced[i] = i > 0 && (EndsValue( tokens[i - 1] ) || (tokens[i - 1].Kind == PicassoFxToken.Name && NoValue.Contains( tokens[i - 1].Value ) && tokens[i - 1].Value != "return" && tokens[i - 1].Value != "in"));
				continue;
			}

			if ( v != ")" && v != "]" && v != "}" ) continue;
			if ( stack.Count == 0 ) return null;
			var opener = stack[stack.Count - 1];
			stack.RemoveAt( stack.Count - 1 );
			var want = v == ")" ? "(" : v == "]" ? "[" : "{";
			if ( tokens[opener].Value != want ) return null;
			if ( v == ")" && i + 1 < count && tokens[i + 1].Is( "=>" ) ) spaced[opener] = true;
			if ( v == ")" ) spaced[i] = spaced[opener];
		}

		return stack.Count == 0 ? spaced : null;
	}

	bool Spaced( PicassoFxToken a, PicassoFxToken b, List<string> open, List<bool> spaced, int index, bool aUnary )
	{
		var av = a.Kind == PicassoFxToken.Symbol ? a.Value : "";
		var bv = b.Kind == PicassoFxToken.Symbol ? b.Value : "";
		if ( bv == "," || bv == ";" || bv == "." ) return false;
		if ( av == "." ) return false;
		if ( bv == ")" ) return !a.Is( "(" ) && spaced[index];
		if ( bv == "]" || av == "[" ) return false;
		if ( av == "(" ) return spaced[index - 1];
		if ( bv == "}" || av == "{" || bv == "{" ) return true;
		if ( aUnary ) return false;
		if ( (bv == "++" || bv == "--") && EndsValue( a ) ) return false;
		if ( bv == "(" ) return !EndsValue( a );
		if ( bv == "[" ) return !EndsValue( a ) && !a.Is( "new" );
		return true;
	}

	// A token that ends a value: what follows it is a call, an index or an operator
	bool EndsValue( PicassoFxToken token )
	{
		if ( token.Kind == PicassoFxToken.Number || token.Kind == PicassoFxToken.Text ) return true;
		if ( token.Kind == PicassoFxToken.Name ) return !NoValue.Contains( token.Value );
		return token.Is( ")" ) || token.Is( "]" ) || token.Is( "++" ) || token.Is( "--" );
	}

	// The line, without spaces at its end, onto the text (after a line break when it isn't the first)
	static void Flush( System.Text.StringBuilder text, System.Text.StringBuilder line, bool after )
	{
		var end = line.Length;
		while ( end > 0 && (line[end - 1] == ' ' || line[end - 1] == '\t') ) end--;
		if ( after ) text.Append( '\n' );
		text.Append( line.ToString( 0, end ) );
		line.Clear();
	}

	static bool Breaks( string source, int from, int to )
	{
		for ( int i = from; i < to; i++ ) if ( source[i] == '\n' ) return true;
		return false;
	}

	// Two line breaks or more between: a blank line
	static bool Blank( string source, int from, int to )
	{
		var breaks = 0;
		for ( int i = from; i < to; i++ ) if ( source[i] == '\n' ) breaks++;
		return breaks > 1;
	}
}
