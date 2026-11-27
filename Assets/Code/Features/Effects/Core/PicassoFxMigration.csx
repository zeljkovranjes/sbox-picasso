/// <summary>
/// Upgrades an effect script from the old Lua-like syntax (<c>local</c>, <c>function ... end</c>,
/// <c>if c then ... end</c>, <c>for i = a, b do</c>, <c>and / or / not</c>, <c>~=</c>, <c>--</c> comments,
/// <c>{ a, b }</c> lists, <c>if c then a else b</c> as a value) to the C#-style one, line for line (so a mistake's line
/// is the same in both) and keeping comments, spacing and names (a name that is a keyword now gets a <c>_</c> after it).
/// Engine-free; used when the library loads, imports or adds a script, and by the compiler for any old script it is
/// given (an outfit or a published effect from before).
/// </summary>
public sealed class PicassoFxMigration
{
	string _source = "";
	List<PicassoFxToken> _tokens = new List<PicassoFxToken>();
	int _at;
	int _lastEnd;
	System.Text.StringBuilder _out = new System.Text.StringBuilder();
	string _held;
	bool _glue;
	bool _returnsValue;
	int _depth;

	/// <summary>Why the last <see cref="Upgrade"/> failed (null when it didn't).</summary>
	public string Error { get; private set; }

	/// <summary>
	/// Whether <paramref name="source"/> is in the old syntax: it uses the old words (<c>local</c>, <c>end</c>,
	/// <c>then</c>, <c>function</c>, <c>elseif</c>), <c>~=</c>, single-quoted texts or <c>--</c> comments, and nothing
	/// only the new syntax has (<c>var</c>, <c>void</c>, <c>//</c>, <c>=&gt;</c>, <c>&amp;&amp;</c>, <c>++</c>, <c>+=</c>, ...).
	/// </summary>
	public static bool IsOld( string source )
	{
		source = source ?? "";
		// Most scripts are told apart by a few searches (each one host call): without the old words they aren't old
		if ( source.IndexOf( "local" ) < 0 && source.IndexOf( "then" ) < 0 && source.IndexOf( "function" ) < 0 && source.IndexOf( "--" ) < 0
			&& source.IndexOf( "~=" ) < 0 && source.IndexOf( '\'' ) < 0 && source.IndexOf( "elseif" ) < 0 )
		{
			return false;
		}

		var old = 0;
		var fresh = 0;
		var i = 0;
		var n = source.Length;
		while ( i < n )
		{
			var c = source[i];
			var next = i + 1 < n ? source[i + 1] : '\0';
			if ( c == '"' || c == '\'' )
			{
				if ( c == '\'' ) old++;
				i++;
				while ( i < n && source[i] != c && source[i] != '\n' )
				{
					if ( source[i] == '\\' ) i++;
					i++;
				}

				i++;
				continue;
			}

			if ( c == '-' && next == '-' )
			{
				var after = i + 2 < n ? source[i + 2] : '\n';
				if ( after == ' ' || after == '\t' || after == '[' || after == '-' || after == '\n' || after == '\r' )
				{
					old++;
					while ( i < n && source[i] != '\n' ) i++;
					continue;
				}

				fresh++;
				i += 2;
				continue;
			}

			if ( c == '/' && (next == '/' || next == '*') )
			{
				fresh++;
				while ( i < n && source[i] != '\n' ) i++;
				continue;
			}

			if ( c == '~' && next == '=' ) old++;
			if ( (c == '=' && next == '>') || (c == '&' && next == '&') || (c == '|' && next == '|') || (c == '+' && (next == '+' || next == '='))
				|| (c == '*' && next == '=') || (c == '-' && next == '=') || c == '?' || (c == '!' && next != '=') )
			{
				fresh++;
			}

			if ( IsLetter( c ) )
			{
				var start = i;
				while ( i < n && (IsLetter( source[i] ) || IsDigit( source[i] )) ) i++;
				var word = source.Substring( start, i - start );
				if ( word == "local" || word == "end" || word == "then" || word == "function" || word == "elseif" ) old++;
				else if ( word == "var" || word == "void" || word == "foreach" || word == "continue" || word == "new" ) fresh++;
				continue;
			}

			if ( IsDigit( c ) )
			{
				while ( i < n && (IsLetter( source[i] ) || IsDigit( source[i] ) || source[i] == '.') ) i++;
				continue;
			}

			i++;
		}

		return old > 0 && fresh == 0;
	}

	/// <summary>The script in the new syntax, or null when it couldn't be read as an old script (<see cref="Error"/> says why).</summary>
	public string Upgrade( string source )
	{
		_source = source ?? "";
		Error = null;
		if ( !Scan() ) return null;

		_at = 0;
		_lastEnd = 0;
		_out = new System.Text.StringBuilder();
		_held = null;
		_glue = false;
		_depth = 0;
		Block();
		if ( Error is null && Peek.Kind != PicassoFxToken.End ) Fail( Peek, $"'{Peek.Value}' doesn't start a statement here" );
		if ( Error is not null ) return null;

		// What follows the last token: comments and spacing
		_out.Append( Trivia( _source.Length ) );
		return _out.ToString();
	}

	// ---- Reading the old script

	bool Scan()
	{
		_tokens = new List<PicassoFxToken>();
		var i = 0;
		var line = 1;
		var n = _source.Length;
		while ( true )
		{
			while ( i < n )
			{
				var c = _source[i];
				if ( c == '\n' )
				{
					line++;
					i++;
				}
				else if ( c == ' ' || c == '\t' || c == '\r' ) i++;
				else if ( c == '-' && i + 1 < n && _source[i + 1] == '-' )
				{
					if ( i + 3 < n && _source[i + 2] == '[' && _source[i + 3] == '[' )
					{
						var close = _source.IndexOf( "]]", i + 4 );
						if ( close < 0 ) return Stop( line, "A --[[ comment is never closed" );
						for ( int k = i; k < close; k++ ) if ( _source[k] == '\n' ) line++;
						i = close + 2;
					}
					else
					{
						while ( i < n && _source[i] != '\n' ) i++;
					}
				}
				else break;
			}

			if ( i >= n )
			{
				Add( PicassoFxToken.End, "", i, 0, line );
				return true;
			}

			var start = i;
			var ch = _source[i];
			if ( IsLetter( ch ) )
			{
				while ( i < n && (IsLetter( _source[i] ) || IsDigit( _source[i] )) ) i++;
				Add( PicassoFxToken.Name, _source.Substring( start, i - start ), start, i - start, line );
			}
			else if ( IsDigit( ch ) || (ch == '.' && i + 1 < n && IsDigit( _source[i + 1] )) )
			{
				while ( i < n && (IsDigit( _source[i] ) || _source[i] == '.') ) i++;
				if ( i < n && (_source[i] == 'e' || _source[i] == 'E') )
				{
					i++;
					if ( i < n && (_source[i] == '-' || _source[i] == '+') ) i++;
					while ( i < n && IsDigit( _source[i] ) ) i++;
				}

				Add( PicassoFxToken.Number, _source.Substring( start, i - start ), start, i - start, line );
			}
			else if ( ch == '"' || ch == '\'' )
			{
				i++;
				while ( i < n && _source[i] != ch && _source[i] != '\n' )
				{
					if ( _source[i] == '\\' ) i++;
					i++;
				}

				if ( i >= n || _source[i] != ch ) return Stop( line, "A text is never closed" );
				i++;
				Add( PicassoFxToken.Text, _source.Substring( start, i - start ), start, i - start, line );
			}
			else
			{
				var next = i + 1 < n ? _source[i + 1] : '\0';
				var two = next == '=' && (ch == '=' || ch == '~' || ch == '!' || ch == '<' || ch == '>');
				if ( !two && "+-*/%=<>(){}[],.;:".IndexOf( ch ) < 0 ) return Stop( line, $"'{ch}' isn't part of the old syntax" );
				i += two ? 2 : 1;
				Add( PicassoFxToken.Symbol, _source.Substring( start, i - start ), start, i - start, line );
			}
		}
	}

	void Add( int kind, string value, int offset, int length, int line )
	{
		var token = new PicassoFxToken();
		token.Kind = kind;
		token.Value = value;
		token.Offset = offset;
		token.Length = length;
		token.Line = line;
		_tokens.Add( token );
	}

	bool Stop( int line, string message )
	{
		Error = $"Line {line}: {message}";
		return false;
	}

	void Fail( PicassoFxToken at, string message )
	{
		if ( Error is null ) Error = $"Line {at.Line}: {message}";
	}

	bool Ok => Error is null;

	PicassoFxToken Peek => _tokens[_at];
	PicassoFxToken PeekAt( int ahead ) => _at + ahead < _tokens.Count ? _tokens[_at + ahead] : _tokens[_tokens.Count - 1];

	bool IsWord( PicassoFxToken token, string word ) => token.Kind == PicassoFxToken.Name && token.Value == word;
	bool IsSymbol( PicassoFxToken token, string symbol ) => token.Kind == PicassoFxToken.Symbol && token.Value == symbol;

	// ---- Writing the new script

	// The spacing and comments between the last token taken and 'end', comments in the new form
	string Trivia( int end )
	{
		var text = end > _lastEnd ? _source.Substring( _lastEnd, end - _lastEnd ) : "";
		if ( text.IndexOf( "--" ) < 0 ) return text;

		var result = new System.Text.StringBuilder();
		var i = 0;
		while ( i < text.Length )
		{
			if ( text[i] == '-' && i + 1 < text.Length && text[i + 1] == '-' )
			{
				if ( i + 3 < text.Length && text[i + 2] == '[' && text[i + 3] == '[' )
				{
					var close = text.IndexOf( "]]", i + 4 );
					if ( close < 0 ) close = text.Length - 2;
					result.Append( "/*" );
					result.Append( text.Substring( i + 4, close - (i + 4) ).Replace( "*/", "* /" ) );
					result.Append( "*/" );
					i = close + 2;
					continue;
				}

				result.Append( "//" );
				i += 2;
				continue;
			}

			result.Append( text[i] );
			i++;
		}

		return result.ToString();
	}

	// Takes the next token, writing its spacing then 'text' in its place
	PicassoFxToken Emit( string text )
	{
		var token = Peek;
		var trivia = Trivia( token.Offset );
		if ( _held is not null )
		{
			trivia = _held + trivia.TrimStart( ' ', '\t' );
			_held = null;
		}

		if ( _glue && trivia.IndexOf( '\n' ) < 0 && trivia.IndexOf( '/' ) < 0 ) trivia = "";
		_glue = false;
		_out.Append( trivia );
		_out.Append( text );
		Take();
		return token;
	}

	// Takes the next token, writing nothing: its spacing goes before the next token written
	void Drop()
	{
		var trivia = Trivia( Peek.Offset );
		_held = _held is null ? trivia : _held + trivia.TrimStart( ' ', '\t' );
		Take();
	}

	void Take()
	{
		_lastEnd = Peek.Offset + Peek.Length;
		if ( _at < _tokens.Count - 1 ) _at++;
	}

	PicassoFxToken EmitSame() => Emit( Peek.Value );

	void Expect( string symbol, string text )
	{
		if ( !Ok ) return;
		if ( (Peek.Kind == PicassoFxToken.Symbol || Peek.Kind == PicassoFxToken.Name) && Peek.Value == symbol )
		{
			Emit( text );
			return;
		}

		Fail( Peek, $"Expected '{symbol}', found '{Peek.Value}'" );
	}

	// A name, renamed when it is a keyword now
	static string NewName( string name ) => PicassoFxCompiler.IsKeyword( name ) ? name + "_" : name;

	PicassoFxToken EmitName()
	{
		if ( Peek.Kind != PicassoFxToken.Name || IsOldKeyword( Peek.Value ) )
		{
			Fail( Peek, $"Expected a name, found '{Peek.Value}'" );
			return Peek;
		}

		return Emit( NewName( Peek.Value ) );
	}

	static bool IsOldKeyword( string name ) => name == "local" || name == "function" || name == "end" || name == "if" || name == "then"
		|| name == "elseif" || name == "else" || name == "for" || name == "do" || name == "while" || name == "return" || name == "break"
		|| name == "and" || name == "or" || name == "not" || name == "true" || name == "false";

	// Writes what 'write' writes into a text of its own instead
	string Capture( System.Action write )
	{
		var saved = _out;
		_out = new System.Text.StringBuilder();
		write.Invoke();
		var text = _out.ToString();
		_out = saved;
		return text;
	}

	// ---- Statements

	bool BlockEnds => Peek.Kind == PicassoFxToken.End || IsWord( Peek, "end" ) || IsWord( Peek, "else" ) || IsWord( Peek, "elseif" );

	void Block()
	{
		_depth++;
		if ( _depth > 64 )
		{
			Fail( Peek, "Nested too deep" );
			return;
		}

		while ( Ok && !BlockEnds ) Statement();
		_depth--;
	}

	void Statement()
	{
		var start = Peek;
		if ( IsSymbol( start, ";" ) )
		{
			EmitSame();
			return;
		}

		if ( start.Kind == PicassoFxToken.Name )
		{
			switch ( start.Value )
			{
				case "local":
					if ( IsWord( PeekAt( 1 ), "function" ) )
					{
						Function();
						return;
					}

					Local();
					return;
				case "function": Function(); return;
				case "if": If(); return;
				case "for": For(); return;
				case "while": While(); return;
				case "return": Return(); return;
				case "break":
					EmitSame();
					EndStatement();
					return;
			}
		}

		Suffixed();
		if ( Ok && IsSymbol( Peek, "=" ) )
		{
			EmitSame();
			Expression();
		}

		EndStatement();
	}

	// An old ';' kept, else one added after the statement
	void EndStatement()
	{
		if ( !Ok ) return;
		if ( IsSymbol( Peek, ";" ) ) EmitSame();
		else _out.Append( ';' );
	}

	// local x = e → var x = e;   local x → object x;
	void Local()
	{
		var hasValue = IsSymbol( PeekAt( 2 ), "=" );
		Emit( hasValue ? "var" : "object" );
		EmitName();
		if ( hasValue )
		{
			EmitSame();
			Expression();
		}

		EndStatement();
	}

	// [local] function name( a ) ... end → void name( var a ) { ... }   (var when it returns a value)
	// function layer.Particle( p ) ... end → layer.Particle = ( p ) => { ... };
	void Function()
	{
		if ( IsWord( Peek, "local" ) )
		{
			Drop();
			Drop();
		}
		else Drop();

		var heldBefore = _held;
		_held = null;
		var isMember = Peek.Kind == PicassoFxToken.Name && IsSymbol( PeekAt( 1 ), "." );
		if ( isMember )
		{
			_held = heldBefore;
			EmitName();
			EmitSame();
			EmitName();
			_out.Append( " = " );
			_glue = true;
			Parameters( "" );
			_out.Append( " =>" );
			FunctionBody( "};" );
			return;
		}

		var savedReturns = _returnsValue;
		_returnsValue = false;
		var name = Peek.Value;
		var rest = Capture( () =>
		{
			EmitName();
			var type = name == "OnUpdate" || name == "OnLand" ? "float " : name.StartsWith( "On" ) ? "" : "var ";
			Parameters( type );
			FunctionBody( "}" );
		} );

		var leading = heldBefore ?? "";
		_out.Append( leading );
		_out.Append( _returnsValue ? "var" : "void" );
		_out.Append( rest );
		_returnsValue = savedReturns;
	}

	// ( a, b ) with each name typed 'type'
	void Parameters( string type )
	{
		Expect( "(", "(" );
		while ( Ok && !IsSymbol( Peek, ")" ) )
		{
			if ( Peek.Kind != PicassoFxToken.Name )
			{
				Fail( Peek, "Expected an argument name" );
				return;
			}

			Emit( type + NewName( Peek.Value ) );
			if ( !IsSymbol( Peek, "," ) ) break;
			EmitSame();
		}

		Expect( ")", ")" );
	}

	void FunctionBody( string close )
	{
		_out.Append( " {" );
		Block();
		Expect( "end", close );
	}

	void If()
	{
		Emit( "if" );
		Condition();
		Expect( "then", "{" );
		Block();
		while ( Ok && IsWord( Peek, "elseif" ) )
		{
			Emit( "} else if" );
			Condition();
			Expect( "then", "{" );
			Block();
		}

		if ( Ok && IsWord( Peek, "else" ) )
		{
			Emit( "} else {" );
			Block();
		}

		Expect( "end", "}" );
	}

	// ( condition ), spaced the C# way
	void Condition()
	{
		_out.Append( " (" );
		Expression();
		_out.Append( " )" );
	}

	// for k = a, b[, step] do → for ( var k = a; k <= b; k++ ) {
	void For()
	{
		Emit( "for" );
		_out.Append( " ( var" );
		if ( Peek.Kind != PicassoFxToken.Name )
		{
			Fail( Peek, "Expected the loop's counter" );
			return;
		}

		var counter = NewName( Peek.Value );
		EmitName();
		Expect( "=", "=" );
		var from = Capture( Expression );
		var to = "";
		var step = "";
		if ( Ok && IsSymbol( Peek, "," ) )
		{
			Drop();
			_held = null;
			to = Capture( Expression ).Trim();
		}
		else Fail( Peek, "Expected ',' between the start and the end" );

		if ( Ok && IsSymbol( Peek, "," ) )
		{
			Drop();
			_held = null;
			step = Capture( Expression ).Trim();
		}

		_out.Append( from );
		if ( step == "" || step == "1" ) _out.Append( $"; {counter} <= {to}; {counter}++ )" );
		else if ( IsNumber( step ) ) _out.Append( $"; {counter} <= {to}; {counter} += {step} )" );
		else if ( step.StartsWith( "-" ) && IsNumber( step.Substring( 1 ).Trim() ) )
		{
			var by = step.Substring( 1 ).Trim();
			_out.Append( by == "1" ? $"; {counter} >= {to}; {counter}-- )" : $"; {counter} >= {to}; {counter} -= {by} )" );
		}
		else _out.Append( $"; ({step}) > 0 ? {counter} <= {to} : {counter} >= {to}; {counter} += {step} )" );

		Expect( "do", "{" );
		Block();
		Expect( "end", "}" );
	}

	static bool IsNumber( string text )
	{
		if ( text == "" ) return false;
		foreach ( var c in text ) if ( !IsDigit( c ) && c != '.' ) return false;
		return true;
	}

	void While()
	{
		Emit( "while" );
		Condition();
		Expect( "do", "{" );
		Block();
		Expect( "end", "}" );
	}

	void Return()
	{
		EmitSame();
		if ( !BlockEnds && !IsSymbol( Peek, ";" ) )
		{
			_returnsValue = true;
			Expression();
		}

		EndStatement();
	}

	// ---- Expressions (written as they come, but for the operators, lists, texts and if-values)

	void Expression()
	{
		_depth++;
		if ( _depth > 64 )
		{
			Fail( Peek, "Nested too deep" );
			return;
		}

		Unary();
		while ( Ok && IsOperator( Peek ) )
		{
			var op = Peek.Value;
			Emit( op == "and" ? "&&" : op == "or" ? "||" : op == "~=" ? "!=" : op );
			Unary();
		}

		_depth--;
	}

	bool IsOperator( PicassoFxToken token )
	{
		if ( token.Kind == PicassoFxToken.Name ) return token.Value == "and" || token.Value == "or";
		if ( token.Kind != PicassoFxToken.Symbol ) return false;
		switch ( token.Value )
		{
			case "+": case "-": case "*": case "/": case "%":
			case "==": case "~=": case "!=": case "<": case "<=": case ">": case ">=":
				return true;
		}

		return false;
	}

	void Unary()
	{
		while ( Ok && (IsWord( Peek, "not" ) || IsSymbol( Peek, "-" )) )
		{
			Emit( IsWord( Peek, "not" ) ? "!" : "-" );
			_glue = true;
		}

		Suffixed();
	}

	void Suffixed()
	{
		Primary();
		while ( Ok )
		{
			if ( IsSymbol( Peek, "." ) )
			{
				EmitSame();
				EmitName();
				continue;
			}

			if ( IsSymbol( Peek, "[" ) )
			{
				EmitSame();
				Expression();
				Expect( "]", "]" );
				continue;
			}

			if ( IsSymbol( Peek, "(" ) )
			{
				EmitSame();
				while ( Ok && !IsSymbol( Peek, ")" ) )
				{
					Expression();
					if ( !IsSymbol( Peek, "," ) ) break;
					EmitSame();
				}

				Expect( ")", ")" );
				continue;
			}

			return;
		}
	}

	void Primary()
	{
		if ( !Ok ) return;
		var token = Peek;
		switch ( token.Kind )
		{
			case PicassoFxToken.Number:
				EmitSame();
				return;
			case PicassoFxToken.Text:
				Emit( DoubleQuoted( token.Value ) );
				return;
			case PicassoFxToken.Name:
				if ( token.Value == "true" || token.Value == "false" )
				{
					EmitSame();
					return;
				}

				if ( token.Value == "if" )
				{
					IfValue();
					return;
				}

				EmitName();
				return;
			case PicassoFxToken.Symbol:
				if ( token.Value == "(" )
				{
					EmitSame();
					Expression();
					Expect( ")", ")" );
					return;
				}

				if ( token.Value == "{" )
				{
					Emit( "new[] {" );
					while ( Ok && !IsSymbol( Peek, "}" ) )
					{
						Expression();
						if ( !IsSymbol( Peek, "," ) ) break;
						EmitSame();
					}

					Expect( "}", "}" );
					return;
				}

				break;
		}

		Fail( token, token.Kind == PicassoFxToken.End ? "The script ended in the middle of an expression" : $"Expected a value, found '{token.Value}'" );
	}

	// if c then a else b → (c ? a : b)
	void IfValue()
	{
		Emit( "(" );
		_glue = true;
		Expression();
		Expect( "then", "?" );
		Expression();
		Expect( "else", ":" );
		Expression();
		_out.Append( ')' );
	}

	// 'text' → "text"; "text" stays as written
	static string DoubleQuoted( string raw )
	{
		if ( raw.Length < 2 || raw[0] == '"' ) return raw;
		var result = new System.Text.StringBuilder();
		result.Append( '"' );
		for ( int i = 1; i < raw.Length - 1; i++ )
		{
			var c = raw[i];
			if ( c == '\\' && i + 1 < raw.Length - 1 )
			{
				var next = raw[i + 1];
				if ( next == '\'' ) result.Append( '\'' );
				else
				{
					result.Append( c );
					result.Append( next );
				}

				i++;
				continue;
			}

			if ( c == '"' ) result.Append( "\\\"" );
			else result.Append( c );
		}

		result.Append( '"' );
		return result.ToString();
	}

	static bool IsLetter( char c ) => (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || c == '_';
	static bool IsDigit( char c ) => c >= '0' && c <= '9';
}
