/// <summary>
/// The declarations in a script, read without compiling it (half-typed code included): variables, functions with their
/// arguments, foreach names and lambda arguments, each with where it is and where it can be used. The code editor's
/// go-to-definition, completion of your own names and their hover help come from it.
/// </summary>
public sealed class PicassoFxOutline
{
	public const int KindVariable = 0;
	public const int KindFunction = 1;
	public const int KindArgument = 2;

	/// <summary>Each declaration: its name, where its name is (offset and line), what it is, where it can be used (offsets), and its type or signature as written.</summary>
	public List<string> Names { get; private set; } = new List<string>();
	public List<int> Offsets { get; private set; } = new List<int>();
	public List<int> Lines { get; private set; } = new List<int>();
	public List<int> Kinds { get; private set; } = new List<int>();
	public List<int> ScopeStarts { get; private set; } = new List<int>();
	public List<int> ScopeEnds { get; private set; } = new List<int>();
	public List<string> Details { get; private set; } = new List<string>();

	/// <summary>The tokens read (tolerantly), for others reading the same text.</summary>
	public List<PicassoFxToken> Tokens { get; private set; } = new List<PicassoFxToken>();

	string _source = "";
	// For each token that opens a { block, where its } is (the text's end when it is never closed)
	Dictionary<int, int> _closes = new Dictionary<int, int>();

	public void Read( string source, List<PicassoFxToken> tokens )
	{
		_source = source ?? "";
		Tokens = tokens;
		Names = new List<string>();
		Offsets = new List<int>();
		Lines = new List<int>();
		Kinds = new List<int>();
		ScopeStarts = new List<int>();
		ScopeEnds = new List<int>();
		Details = new List<string>();
		_closes = new Dictionary<int, int>();

		var opened = new List<int>();
		for ( int i = 0; i < tokens.Count; i++ )
		{
			if ( IsSymbol( i, "{" ) ) opened.Add( i );
			else if ( IsSymbol( i, "}" ) && opened.Count > 0 )
			{
				_closes[opened[opened.Count - 1]] = tokens[i].Offset;
				opened.RemoveAt( opened.Count - 1 );
			}
		}

		foreach ( var open in opened ) _closes[open] = _source.Length;

		// The blocks the scan is inside, innermost last
		var blocks = new List<int>();
		for ( int i = 0; i < tokens.Count; i++ )
		{
			var token = tokens[i];
			if ( IsSymbol( i, "{" ) )
			{
				blocks.Add( i );
				continue;
			}

			if ( IsSymbol( i, "}" ) )
			{
				if ( blocks.Count > 0 ) blocks.RemoveAt( blocks.Count - 1 );
				continue;
			}

			if ( IsSymbol( i, "=>" ) )
			{
				LambdaArguments( i );
				continue;
			}

			if ( token.Kind != PicassoFxToken.Name || !PicassoFxCompiler.IsTypeName( token.Value ) ) continue;
			if ( !IsName( i + 1 ) || IsSymbol( i - 1, "." ) ) continue;

			var name = tokens[i + 1];
			if ( IsSymbol( i + 2, "(" ) )
			{
				var close = Matching( i + 2 );
				Add( name, KindFunction, 0, _source.Length, Text( i, close ) );
				Arguments( i + 3, close, BodyEnd( close + 1 ), tokens[i + 2].Offset );
				continue;
			}

			var scopeEnd = blocks.Count == 0 ? _source.Length : _closes[blocks[blocks.Count - 1]];
			var scopeStart = blocks.Count == 0 ? 0 : name.Offset;
			Add( name, KindVariable, scopeStart, scopeEnd, token.Value );
		}
	}

	bool IsSymbol( int i, string symbol ) => i >= 0 && i < Tokens.Count && Tokens[i].Kind == PicassoFxToken.Symbol && Tokens[i].Value == symbol;

	bool IsName( int i ) => i >= 0 && i < Tokens.Count && Tokens[i].Kind == PicassoFxToken.Name && !PicassoFxCompiler.IsKeyword( Tokens[i].Value );

	void Add( PicassoFxToken name, int kind, int scopeStart, int scopeEnd, string detail )
	{
		Names.Add( name.Value );
		Offsets.Add( name.Offset );
		Lines.Add( name.Line );
		Kinds.Add( kind );
		ScopeStarts.Add( scopeStart );
		ScopeEnds.Add( scopeEnd );
		Details.Add( detail );
	}

	// The token closing the bracket opened at 'open' (the last token when it is never closed)
	int Matching( int open )
	{
		var depth = 0;
		for ( int i = open; i < Tokens.Count; i++ )
		{
			if ( IsSymbol( i, "(" ) ) depth++;
			else if ( IsSymbol( i, ")" ) )
			{
				depth--;
				if ( depth == 0 ) return i;
			}
		}

		return Tokens.Count - 1;
	}

	// Where a body starting at token 'at' ends: its { block }'s }, or the ; after => ...
	int BodyEnd( int at )
	{
		if ( IsSymbol( at, "{" ) && _closes.ContainsKey( at ) ) return _closes[at];
		for ( int i = at; i < Tokens.Count; i++ )
		{
			if ( IsSymbol( i, ";" ) ) return Tokens[i].Offset;
		}

		return _source.Length;
	}

	// ( float a, b ) between tokens 'from' and 'to'
	void Arguments( int from, int to, int scopeEnd, int scopeStart )
	{
		for ( int i = from; i < to; i++ )
		{
			if ( !IsName( i ) ) continue;
			if ( PicassoFxCompiler.IsTypeName( Tokens[i].Value ) && IsName( i + 1 ) ) continue;
			var type = i > from && Tokens[i - 1].Kind == PicassoFxToken.Name ? Tokens[i - 1].Value : "var";
			Add( Tokens[i], KindArgument, scopeStart, scopeEnd, type );
		}
	}

	// p => ... or ( a, b ) => ...
	void LambdaArguments( int arrow )
	{
		var scopeEnd = BodyEnd( arrow + 1 );
		var scopeStart = Tokens[arrow].Offset;
		if ( IsName( arrow - 1 ) )
		{
			Add( Tokens[arrow - 1], KindArgument, scopeStart, scopeEnd, "var" );
			return;
		}

		if ( !IsSymbol( arrow - 1, ")" ) ) return;
		var open = arrow - 1;
		while ( open > 0 && !IsSymbol( open, "(" ) ) open--;
		Arguments( open + 1, arrow - 1, scopeEnd, scopeStart );
	}

	// The source from token 'from' to token 'to', on one line
	string Text( int from, int to )
	{
		if ( from >= Tokens.Count || to >= Tokens.Count ) return "";
		var start = Tokens[from].Offset;
		var end = Tokens[to].Offset + Tokens[to].Length;
		if ( end <= start || end > _source.Length ) return "";
		return _source.Substring( start, end - start ).Replace( "\n", " " ).Replace( "\t", "" );
	}

	/// <summary>The declaration of <paramref name="name"/> seen from <paramref name="offset"/> (the innermost), or -1.</summary>
	public int Find( string name, int offset )
	{
		var best = -1;
		for ( int i = 0; i < Names.Count; i++ )
		{
			if ( Names[i] != name || !Sees( i, offset ) ) continue;
			if ( best < 0 || ScopeStarts[i] > ScopeStarts[best] || (ScopeStarts[i] == ScopeStarts[best] && Offsets[i] > Offsets[best] && Offsets[i] <= offset) ) best = i;
		}

		return best;
	}

	/// <summary>The declarations seen from <paramref name="offset"/>, one per name (the innermost).</summary>
	public List<int> SeenFrom( int offset )
	{
		var seen = new List<int>();
		var names = new HashSet<string>();
		for ( int i = Names.Count - 1; i >= 0; i-- )
		{
			if ( !Sees( i, offset ) || names.Contains( Names[i] ) ) continue;
			var found = Find( Names[i], offset );
			if ( found < 0 ) continue;
			names.Add( Names[i] );
			seen.Add( found );
		}

		return seen;
	}

	// A declaration is seen inside its scope after it is made; a top-level one (or a function) everywhere
	bool Sees( int i, int offset ) => offset >= ScopeStarts[i] && offset <= ScopeEnds[i] && (ScopeStarts[i] == 0 || Offsets[i] <= offset || Kinds[i] == KindArgument);

	/// <summary>How a declaration reads in help: "var ring (line 4)", "void OnUpdate( float dt ) (line 9)".</summary>
	public string Describe( int i )
	{
		if ( i < 0 || i >= Names.Count ) return "";
		if ( Kinds[i] == KindFunction ) return $"{Details[i]}  (line {Lines[i]})";
		var what = Kinds[i] == KindArgument ? "argument" : ScopeStarts[i] == 0 ? "top-level" : "local";
		return $"{Details[i]} {Names[i]}  ({what}, line {Lines[i]})";
	}
}
