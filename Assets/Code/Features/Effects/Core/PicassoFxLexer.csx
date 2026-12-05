/// <summary>
/// Splits an effect script into tokens: names, numbers (read without the machine's culture, an <c>f</c> or <c>d</c>
/// after them allowed as in C#), texts in double quotes, and symbols (C#'s: <c>== != &lt;= &gt;= &amp;&amp; || ++ -- += -= *= /= %= =&gt;</c>
/// and single ones); skips <c>//</c> line comments and <c>/* */</c> block comments. Stops at the first mistake, unless
/// <see cref="Tolerant"/> (the editor's colouring and outline, over half-typed code): then it reads on past mistakes
/// and keeps where each comment is.
/// </summary>
public sealed class PicassoFxLexer
{
	public const int MaxLineLength = 4096;
	public const int MaxTextLength = 256;

	string _source;
	int _at;
	int _line;
	int _lineStart;

	public List<PicassoFxToken> Tokens { get; private set; } = new List<PicassoFxToken>();
	public PicassoFxError Error { get; private set; }

	/// <summary>Reads on past mistakes, and records <see cref="CommentStarts"/> / <see cref="CommentLengths"/>.</summary>
	public bool Tolerant { get; set; }
	/// <summary>The longest text it takes (<see cref="MaxTextLength"/> unless a reader needs longer: appearance code's traced eye paths).</summary>
	public int MostText { get; set; } = MaxTextLength;
	public List<int> CommentStarts { get; private set; } = new List<int>();
	public List<int> CommentLengths { get; private set; } = new List<int>();

	/// <summary>Reads <paramref name="source"/>; true when it is all tokens, else <see cref="Error"/> says where it went wrong.</summary>
	public bool Read( string source )
	{
		_source = source ?? "";
		_at = 0;
		_line = 1;
		_lineStart = 0;
		Tokens = new List<PicassoFxToken>();
		CommentStarts = new List<int>();
		CommentLengths = new List<int>();
		Error = null;

		while ( Tolerant || Error is null )
		{
			SkipSpaceAndComments();
			if ( Error is not null && !Tolerant ) break;
			if ( _at >= _source.Length )
			{
				Add( PicassoFxToken.End, "", 0, _at );
				return Error is null;
			}

			var c = _source[_at];
			if ( IsLetter( c ) ) ReadName();
			else if ( IsDigit( c ) || (c == '.' && _at + 1 < _source.Length && IsDigit( _source[_at + 1] )) ) ReadNumber();
			else if ( c == '"' ) ReadText();
			else ReadSymbol();
		}

		return false;
	}

	void SkipSpaceAndComments()
	{
		while ( _at < _source.Length )
		{
			var c = _source[_at];
			if ( c == '\n' )
			{
				NewLine();
				continue;
			}

			if ( c == ' ' || c == '\t' || c == '\r' )
			{
				_at++;
				continue;
			}

			if ( c == '/' && _at + 1 < _source.Length && (_source[_at + 1] == '/' || _source[_at + 1] == '*') )
			{
				SkipComment();
				continue;
			}

			return;
		}
	}

	void NewLine()
	{
		if ( _at - _lineStart > MaxLineLength ) Fail( $"A line is at most {MaxLineLength} characters", _at );
		_at++;
		_line++;
		_lineStart = _at;
	}

	void SkipComment()
	{
		var start = _at;
		var block = _source[_at + 1] == '*';
		_at += 2;
		if ( block )
		{
			while ( _at + 1 < _source.Length && !(_source[_at] == '*' && _source[_at + 1] == '/') )
			{
				if ( _source[_at] == '\n' ) NewLine();
				else _at++;
			}

			if ( _at + 1 >= _source.Length )
			{
				_at = _source.Length;
				Comment( start );
				Fail( "This comment is never closed with */", start );
				return;
			}

			_at += 2;
			Comment( start );
			return;
		}

		// A native search to the line's end (appearance code carries long lines)
		var end = _source.IndexOf( '\n', _at );
		_at = end < 0 ? _source.Length : end;
		Comment( start );
	}

	void Comment( int start )
	{
		if ( !Tolerant ) return;
		CommentStarts.Add( start );
		CommentLengths.Add( _at - start );
	}

	void ReadName()
	{
		var start = _at;
		while ( _at < _source.Length && (IsLetter( _source[_at] ) || IsDigit( _source[_at] )) ) _at++;
		Add( PicassoFxToken.Name, _source.Substring( start, _at - start ), 0, start );
	}

	void ReadNumber()
	{
		var start = _at;
		double value = 0;
		while ( _at < _source.Length && IsDigit( _source[_at] ) ) value = value * 10 + (_source[_at++] - '0');

		if ( _at < _source.Length && _source[_at] == '.' && _at + 1 < _source.Length && IsDigit( _source[_at + 1] ) )
		{
			_at++;
			double scale = 0.1;
			while ( _at < _source.Length && IsDigit( _source[_at] ) )
			{
				value += (_source[_at++] - '0') * scale;
				scale *= 0.1;
			}
		}

		if ( _at < _source.Length && (_source[_at] == 'e' || _source[_at] == 'E') )
		{
			_at++;
			var negative = false;
			if ( _at < _source.Length && (_source[_at] == '-' || _source[_at] == '+') ) negative = _source[_at++] == '-';
			if ( _at >= _source.Length || !IsDigit( _source[_at] ) )
			{
				Fail( "A number's exponent needs digits", start );
				Add( PicassoFxToken.Number, _source.Substring( start, _at - start ), value, start );
				return;
			}

			var exponent = 0;
			while ( _at < _source.Length && IsDigit( _source[_at] ) && exponent < 400 ) exponent = exponent * 10 + (_source[_at++] - '0');
			value *= Math.Pow( 10, negative ? -exponent : exponent );
		}

		// C#'s float and double suffixes: 0.5f, 2d
		if ( _at < _source.Length && (_source[_at] == 'f' || _source[_at] == 'F' || _source[_at] == 'd' || _source[_at] == 'D') ) _at++;

		if ( _at < _source.Length && (IsLetter( _source[_at] ) || IsDigit( _source[_at] )) )
		{
			Fail( "A number can't run into a name", start );
			while ( _at < _source.Length && (IsLetter( _source[_at] ) || IsDigit( _source[_at] )) ) _at++;
		}

		Add( PicassoFxToken.Number, _source.Substring( start, _at - start ), value, start );
	}

	// Where a text's plain run from <paramref name="from"/> ends: its closing quote, an escape or a line break; -1 when
	// none comes. Searched natively: a character at a time cost too many script instructions on long texts (a painted
	// skin's pictures in appearance code)
	int TextStop( int from )
	{
		var quote = _source.IndexOf( '"', from );
		var end = quote < 0 ? _source.Length : quote;
		var escape = _source.IndexOf( '\\', from, end - from );
		if ( escape >= 0 ) end = escape;
		var line = _source.IndexOf( '\n', from, end - from );
		if ( line >= 0 ) end = line;
		return end < _source.Length ? end : -1;
	}

	void ReadText()
	{
		var start = _at;
		_at++;
		var stop = TextStop( _at );
		if ( stop >= 0 && _source[stop] == '"' )
		{
			var plain = _source.Substring( _at, stop - _at );
			_at = stop + 1;
			if ( plain.Length > MostText ) Fail( $"A text is at most {MostText} characters", start );
			Add( PicassoFxToken.Text, plain, 0, start );
			return;
		}

		var text = new System.Text.StringBuilder();
		while ( _at < _source.Length && _source[_at] != '"' )
		{
			var c = _source[_at];
			if ( c == '\n' )
			{
				Fail( "A text must end on the line it starts", start );
				Add( PicassoFxToken.Text, text.ToString(), 0, start );
				return;
			}

			if ( c == '\\' && _at + 1 < _source.Length && _source[_at + 1] != '\n' )
			{
				_at++;
				var escaped = _source[_at];
				if ( escaped == 'n' ) text.Append( '\n' );
				else if ( escaped == 't' ) text.Append( '\t' );
				else text.Append( escaped );
			}
			else text.Append( c );

			_at++;
		}

		if ( _at >= _source.Length )
		{
			Fail( "This text is never closed", start );
			Add( PicassoFxToken.Text, text.ToString(), 0, start );
			return;
		}

		_at++;
		if ( text.Length > MostText ) Fail( $"A text is at most {MostText} characters", start );
		Add( PicassoFxToken.Text, text.ToString(), 0, start );
	}

	// Two-character symbols first, then single ones
	void ReadSymbol()
	{
		var start = _at;
		var c = _source[_at];
		var next = _at + 1 < _source.Length ? _source[_at + 1] : '\0';
		if ( IsPair( c, next ) )
		{
			_at += 2;
			Add( PicassoFxToken.Symbol, _source.Substring( start, 2 ), 0, start );
			return;
		}

		if ( "+-*/%=<>(){}[],.;:?!".IndexOf( c ) < 0 )
		{
			_at++;
			if ( c == '\'' ) Fail( "Texts are written in double quotes: \"like this\"", start );
			else if ( c == '~' ) Fail( "'~' isn't part of the language: 'not equal' is !=", start );
			else Fail( $"'{c}' isn't part of the language", start );
			if ( c == '\'' ) SkipQuoted();
			return;
		}

		_at++;
		Add( PicassoFxToken.Symbol, c.ToString(), 0, start );
	}

	// Past a single-quoted text, read on in tolerant mode
	void SkipQuoted()
	{
		while ( _at < _source.Length && _source[_at] != '\'' && _source[_at] != '\n' ) _at++;
		if ( _at < _source.Length && _source[_at] == '\'' ) _at++;
	}

	static bool IsPair( char c, char next )
	{
		if ( next == '=' ) return c == '=' || c == '!' || c == '<' || c == '>' || c == '+' || c == '-' || c == '*' || c == '/' || c == '%';
		if ( c == '&' && next == '&' ) return true;
		if ( c == '|' && next == '|' ) return true;
		if ( c == '+' && next == '+' ) return true;
		if ( c == '-' && next == '-' ) return true;
		return c == '=' && next == '>';
	}

	void Add( int kind, string value, double amount, int at )
	{
		var token = new PicassoFxToken();
		token.Kind = kind;
		token.Value = value;
		token.Amount = amount;
		token.Line = _line;
		token.Column = at - _lineStart + 1;
		token.Offset = at;
		token.Length = _at - at;
		Tokens.Add( token );
	}

	void Fail( string message, int at )
	{
		if ( Error is not null ) return;
		Error = new PicassoFxError();
		Error.Line = _line;
		Error.Column = at - _lineStart + 1;
		Error.Message = message;
		if ( !Tolerant ) _at = _source.Length;
	}

	static bool IsLetter( char c ) => (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || c == '_';
	static bool IsDigit( char c ) => c >= '0' && c <= '9';
}
