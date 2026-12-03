/// <summary>
/// The small C#-style code skins and finishes are kept as (Breen's style: dotted names, <c>=</c>, semicolons, string
/// literals, <c>//</c> and <c>/* */</c> comments). A statement is one of:
/// <code>
/// Target.Field = value;            // Skin.Finish = "Gold";  Finish.Metalness = 0.8;
/// Part( "name" ).Field = value;    // Part( "Barrel" ).Color = Color.Parse( "#e11103" );  (Skin.Part( "name" ) too)
/// Target.Call( value );            // Effects.Add( "Halo" );
/// </code>
/// Values are text (<c>"Gold"</c>), colours (<c>Color.Parse( "#rrggbb" )</c>, <c>"#rrggbb"</c> or
/// <c>new Color( r, g, b )</c> with 0 to 1 channels), numbers (<c>0.25</c>) and three numbers
/// (<c>new Vector3( x, y, z )</c>, <c>new Angles( pitch, yaw, roll )</c>). Reading is tolerant: a statement it
/// can't read is skipped and reported in <see cref="Errors"/> ("Line 3: …"), the rest still count. A missing
/// semicolon at the end of a line is forgiven. A statement runs to its <c>;</c> outside braces, so a function's body
/// or <c>new[] { … }</c> is part of one statement, and each records where it lies in the code
/// (<see cref="PicassoItemCodeStatement.Start"/>, <see cref="PicassoItemCodeStatement.End"/>). With
/// <see cref="Scripts"/> on (a skin, whose code may be an effect script too), a statement that isn't one of the above
/// is kept as script instead of being reported.
/// </summary>
public sealed class PicassoItemCode
{
	/// <summary>The most characters of code read (a skin's brush strokes take up to <see cref="PicassoItemLook.MostPaint"/> of it).</summary>
	public const int MaxSource = 20000;

	/// <summary>What the last <see cref="Read"/> couldn't make sense of, one line each.</summary>
	public List<string> Errors { get; private set; } = new List<string>();

	/// <summary>
	/// Whether a statement that isn't item code (a variable, a function, an <c>if</c>, a call on anything) is kept as a
	/// <see cref="PicassoItemCodeStatement.IsScript"/> statement instead of being reported in <see cref="Errors"/>.
	/// </summary>
	public bool Scripts { get; set; }

	/// <summary>The statements of <paramref name="source"/>, in order.</summary>
	public List<PicassoItemCodeStatement> Read( string source )
	{
		Errors.Clear();
		var statements = new List<PicassoItemCodeStatement>();
		if ( string.IsNullOrEmpty( source ) ) return statements;
		if ( source.Length > MaxSource )
		{
			Errors.Add( "Line 1: the code is too long (" + source.Length + " characters, at most " + MaxSource + ")" );
			return statements;
		}

		var text = new System.Text.StringBuilder();
		var line = 1;
		var startLine = 1;
		var start = 0;
		var last = 0;
		var parens = 0;
		var braces = 0;
		var inString = false;
		var inChar = false;
		var i = 0;
		while ( i < source.Length )
		{
			var c = source[i];
			if ( inString || inChar )
			{
				text.Append( c );
				if ( c == '\\' && i + 1 < source.Length )
				{
					text.Append( source[i + 1] );
					if ( source[i + 1] == '\n' ) line++;
					i += 2;
					last = i;
					continue;
				}
				if ( c == '"' && inString ) inString = false;
				else if ( c == '\'' && inChar ) inChar = false;
				if ( c == '\n' ) line++;
				i++;
				last = i;
				continue;
			}

			if ( c == '/' && i + 1 < source.Length && source[i + 1] == '/' )
			{
				while ( i < source.Length && source[i] != '\n' ) i++;
				continue;
			}
			if ( c == '/' && i + 1 < source.Length && source[i + 1] == '*' )
			{
				i += 2;
				while ( i < source.Length && !(source[i] == '*' && i + 1 < source.Length && source[i + 1] == '/') )
				{
					if ( source[i] == '\n' ) line++;
					i++;
				}
				i += 2;
				continue;
			}

			var ends = (c == ';' && braces == 0) || (c == '\n' && parens == 0 && braces == 0 && !Continues( source, i + 1, text, last ));
			if ( ends )
			{
				Take( text.ToString(), startLine, start, c == ';' ? i + 1 : last, statements );
				text.Clear();
				if ( c == '\n' ) line++;
				startLine = line;
				parens = 0;
				i++;
				continue;
			}

			if ( c == '\n' ) line++;
			if ( c == '"' ) inString = true;
			else if ( c == '\'' ) inChar = true;
			else if ( c == '(' || c == '[' ) parens++;
			else if ( (c == ')' || c == ']') && parens > 0 ) parens--;
			else if ( c == '{' ) braces++;

			var closes = c == '}' && braces > 0;
			if ( closes ) braces--;
			if ( text.Length == 0 && char.IsWhiteSpace( c ) ) startLine = line;
			else
			{
				if ( text.Length == 0 ) start = i;
				text.Append( c );
				if ( !char.IsWhiteSpace( c ) ) last = i + 1;
			}
			i++;

			// A block closed at the top level ends its statement, unless the statement goes on after it (else, ';', …)
			if ( closes && braces == 0 && parens == 0 && !GoesOn( source, i ) )
			{
				Take( text.ToString(), startLine, start, i, statements );
				text.Clear();
				startLine = line;
			}
		}
		Take( text.ToString(), startLine, start, last, statements );
		return statements;
	}

	// Whether the statement in text goes on past the line break before at: its next line starts with '{', '.', an
	// operator or else, its line ends with an operator, or it is an if, for, while, … still waiting for its body
	bool Continues( string source, int at, System.Text.StringBuilder text, int last )
	{
		if ( text.Length == 0 ) return false;
		var next = Next( source, at );
		if ( next < source.Length )
		{
			if ( "{.?:=+-*/%&|,<>".IndexOf( source[next] ) >= 0 ) return true;
			if ( Word( source, next, "else" ) ) return true;
		}
		if ( last > 0 && "=+-*/%&|,<>?:.(".IndexOf( source[last - 1] ) >= 0 ) return true;
		var first = Identifier( text.ToString(), 0 );
		return first == "if" || first == "else" || first == "for" || first == "foreach" || first == "while" || first == "do"
			|| first == "switch" || first == "using" || first == "try" || first == "catch" || first == "finally";
	}

	// Whether a statement whose block closed just before at goes on: ';', ',', ')', '.', an operator, else, catch or finally next
	bool GoesOn( string source, int at )
	{
		var next = Next( source, at );
		if ( next >= source.Length ) return false;
		if ( ";,)].?:=+-*/%&|<>".IndexOf( source[next] ) >= 0 ) return true;
		return Word( source, next, "else" ) || Word( source, next, "catch" ) || Word( source, next, "finally" );
	}

	// The index of the first character at or after at that isn't a space or in a comment; source's length for none
	static int Next( string source, int at )
	{
		while ( at < source.Length )
		{
			var c = source[at];
			if ( char.IsWhiteSpace( c ) )
			{
				at++;
				continue;
			}
			if ( c == '/' && at + 1 < source.Length && source[at + 1] == '/' )
			{
				while ( at < source.Length && source[at] != '\n' ) at++;
				continue;
			}
			if ( c == '/' && at + 1 < source.Length && source[at + 1] == '*' )
			{
				at += 2;
				while ( at < source.Length && !(source[at] == '*' && at + 1 < source.Length && source[at + 1] == '/') ) at++;
				at += 2;
				continue;
			}
			return at;
		}
		return source.Length;
	}

	// Whether the word word stands at at in source (not the start of a longer name)
	static bool Word( string source, int at, string word )
	{
		if ( at + word.Length > source.Length ) return false;
		for ( int i = 0; i < word.Length; i++ )
			if ( source[at + i] != word[i] ) return false;
		var end = at + word.Length;
		return end >= source.Length || !(char.IsLetterOrDigit( source[end] ) || source[end] == '_');
	}

	// One statement's text, taken apart; start and end are where it lies in the code
	void Take( string text, int line, int start, int end, List<PicassoItemCodeStatement> statements )
	{
		var s = text.Trim();
		if ( s == "" ) return;

		var statement = new PicassoItemCodeStatement();
		statement.Line = line;
		statement.Start = start;
		statement.End = Math.Max( start, end );
		statement.Text = s;
		var at = 0;
		var target = Identifier( s, at );
		if ( target == "" )
		{
			Reject( statement, "expected a name like Skin, Part( \"…\" ) or Effects, found \"" + Short( s ) + "\"", statements );
			return;
		}
		at = Skip( s, at + target.Length );
		statement.Target = target;

		// A sticker's chain of calls is read whole by the skin
		if ( Scripts && target == "Sticker" )
		{
			statements.Add( statement );
			return;
		}

		// Skin.Part( "x" ) is Part( "x" )
		if ( target == "Skin" && at < s.Length && s[at] == '.' )
		{
			var inner = Skip( s, at + 1 );
			if ( Identifier( s, inner ) == "Part" )
			{
				var open = Skip( s, inner + 4 );
				if ( open < s.Length && s[open] == '(' )
				{
					target = "Part";
					statement.Target = target;
					at = open;
				}
			}
		}

		if ( target == "Part" )
		{
			if ( at >= s.Length || s[at] != '(' )
			{
				Reject( statement, "expected Part( \"name\" )", statements );
				return;
			}
			var close = Closing( s, at );
			if ( close < 0 )
			{
				Reject( statement, "Part( … ) isn't closed", statements );
				return;
			}
			var name = Text( s.Substring( at + 1, close - at - 1 ) );
			if ( name is null )
			{
				Reject( statement, "Part( … ) needs the part's name in quotes", statements );
				return;
			}
			if ( name == "" )
			{
				Fail( line, "Part( … ) needs the part's name in quotes" );
				return;
			}
			statement.PartName = name;
			at = Skip( s, close + 1 );
		}

		if ( at >= s.Length || s[at] != '.' )
		{
			Reject( statement, "expected '.' after " + target, statements );
			return;
		}
		at = Skip( s, at + 1 );
		var field = Identifier( s, at );
		if ( field == "" )
		{
			Reject( statement, "expected a name after '" + target + ".'", statements );
			return;
		}
		statement.Field = field;
		at = Skip( s, at + field.Length );

		if ( at < s.Length && s[at] == '(' )
		{
			var close = Closing( s, at );
			if ( close < 0 )
			{
				Reject( statement, target + "." + field + "( … ) isn't closed", statements );
				return;
			}
			// In a script, a call with more after it (a chain, an operator) is script
			if ( Scripts && Skip( s, close + 1 ) < s.Length )
			{
				Reject( statement, "", statements );
				return;
			}
			statement.IsCall = true;
			statement.Value = s.Substring( at + 1, close - at - 1 ).Trim();
			statements.Add( statement );
			return;
		}

		if ( at >= s.Length || s[at] != '=' || (at + 1 < s.Length && s[at + 1] == '=') )
		{
			Reject( statement, "expected '=' after " + target + "." + field, statements );
			return;
		}
		statement.Value = s.Substring( at + 1 ).Trim();
		if ( statement.Value == "" )
		{
			Reject( statement, target + "." + field + " = needs a value", statements );
			return;
		}
		statements.Add( statement );
	}

	// A statement that isn't item code: kept as script when reading scripts, else reported
	void Reject( PicassoItemCodeStatement statement, string message, List<PicassoItemCodeStatement> statements )
	{
		if ( !Scripts )
		{
			Fail( statement.Line, message );
			return;
		}
		statement.IsScript = true;
		statements.Add( statement );
	}

	/// <summary>
	/// The calls of a chain like <c>Sticker( "Holo" ).At( 1, 2, 3, 0, 0, 1 ).Size( 2 )</c>, in order: each a statement
	/// whose <see cref="PicassoItemCodeStatement.Field"/> is the call's name and <see cref="PicassoItemCodeStatement.Value"/>
	/// its arguments; null when <paramref name="text"/> isn't such a chain.
	/// </summary>
	public List<PicassoItemCodeStatement> Calls( string text )
	{
		var calls = new List<PicassoItemCodeStatement>();
		var s = (text ?? "").Trim();
		var at = 0;
		while ( at < s.Length )
		{
			var name = Identifier( s, at );
			if ( name == "" ) return null;
			at = Skip( s, at + name.Length );
			if ( at >= s.Length || s[at] != '(' ) return null;
			var close = Closing( s, at );
			if ( close < 0 ) return null;

			var call = new PicassoItemCodeStatement();
			call.Field = name;
			call.IsCall = true;
			call.Value = s.Substring( at + 1, close - at - 1 ).Trim();
			calls.Add( call );
			at = Skip( s, close + 1 );
			if ( at >= s.Length ) return calls;
			if ( s[at] != '.' ) return null;
			at = Skip( s, at + 1 );
		}
		return null;
	}

	/// <summary>Notes a statement that couldn't be used (for readers of the statements).</summary>
	public void Fail( int line, string message ) => Errors.Add( "Line " + line + ": " + message );

	// ---- Values

	/// <summary>The text of a string literal (<c>"Gold"</c>), or null when <paramref name="value"/> isn't one.</summary>
	public string Text( string value )
	{
		var v = value.Trim();
		if ( v.Length < 2 || v[0] != '"' || v[v.Length - 1] != '"' ) return null;

		var text = new System.Text.StringBuilder();
		for ( int i = 1; i < v.Length - 1; i++ )
		{
			var c = v[i];
			if ( c == '\\' && i + 1 < v.Length - 1 )
			{
				i++;
				var next = v[i];
				text.Append( next == 'n' ? '\n' : next == 't' ? '\t' : next );
				continue;
			}
			if ( c == '"' ) return null;
			text.Append( c );
		}
		return text.ToString();
	}

	/// <summary>
	/// A colour as "#rrggbb" from <c>Color.Parse( "#…" )</c>, a <c>"#…"</c> string or <c>new Color( r, g, b )</c>; null
	/// when <paramref name="value"/> is none of them.
	/// </summary>
	public string Colour( string value )
	{
		var v = value.Trim();
		var text = Text( v );
		if ( text is not null ) return Hex( text );

		var parse = Call( v, "Color.Parse" );
		if ( parse is not null )
		{
			var inner = Text( parse );
			return inner is null ? null : Hex( inner );
		}

		var made = Call( v, "new Color" );
		if ( made is null ) return null;
		var channels = made.Split( ',' );
		if ( channels.Length < 3 ) return null;
		var r = Number( channels[0] );
		var g = Number( channels[1] );
		var b = Number( channels[2] );
		if ( float.IsNaN( r ) || float.IsNaN( g ) || float.IsNaN( b ) ) return null;
		return HexOf( r, g, b );
	}

	/// <summary>A number (<c>0.25</c>, <c>-1</c>, <c>0.5f</c>), or NaN when <paramref name="value"/> isn't one.</summary>
	public float Number( string value )
	{
		var v = value.Trim();
		if ( v.EndsWith( "f" ) || v.EndsWith( "F" ) ) v = v.Substring( 0, v.Length - 1 );
		if ( v == "" ) return float.NaN;

		var at = 0;
		var negative = false;
		if ( v[0] == '-' || v[0] == '+' )
		{
			negative = v[0] == '-';
			at = 1;
		}

		double whole = 0;
		double fraction = 0;
		double scale = 1;
		var digits = 0;
		var dot = false;
		for ( ; at < v.Length; at++ )
		{
			var c = v[at];
			if ( c == '.' && !dot )
			{
				dot = true;
				continue;
			}
			if ( c < '0' || c > '9' ) return float.NaN;
			digits++;
			if ( dot )
			{
				scale *= 0.1;
				fraction += (c - '0') * scale;
			}
			else whole = whole * 10 + (c - '0');
		}
		if ( digits == 0 ) return float.NaN;

		var number = (float)(whole + fraction);
		return negative ? -number : number;
	}

	/// <summary>
	/// Whether <paramref name="value"/> is a plain value as written: text in quotes, a number, <c>true</c>, <c>false</c>,
	/// <c>Color.Parse( "…" )</c>, <c>new Color( r, g, b )</c>, <c>new Vector3( x, y, z )</c> or
	/// <c>new Angles( p, y, r )</c> with numbers (whether it is a good one aside).
	/// </summary>
	public bool Plain( string value )
	{
		var v = (value ?? "").Trim();
		if ( v == "true" || v == "false" || Text( v ) is not null || !float.IsNaN( Number( v ) ) ) return true;
		if ( Triple( v, "Vector3" ) is not null || Triple( v, "Angles" ) is not null ) return true;
		var parse = Call( v, "Color.Parse" );
		if ( parse is not null ) return Text( parse ) is not null;
		var made = Call( v, "new Color" );
		if ( made is null ) return false;
		var channels = Arguments( made );
		if ( channels.Count < 3 || channels.Count > 4 ) return false;
		foreach ( var channel in channels )
			if ( float.IsNaN( Number( channel ) ) ) return false;
		return true;
	}

	/// <summary>
	/// The three numbers of <c>new <paramref name="type"/>( a, b, c )</c> (<c>Vector3</c>, <c>Angles</c>), or null when
	/// <paramref name="value"/> isn't exactly that.
	/// </summary>
	public List<float> Triple( string value, string type )
	{
		var v = (value ?? "").Trim();
		if ( !v.StartsWith( "new " ) ) return null;
		var inner = Call( Skip( v, 4 ) >= v.Length ? "" : v.Substring( Skip( v, 4 ) ), type );
		if ( inner is null ) return null;
		var args = Arguments( inner );
		if ( args.Count != 3 ) return null;
		var numbers = new List<float>();
		foreach ( var arg in args )
		{
			var number = Number( arg );
			if ( float.IsNaN( number ) ) return null;
			numbers.Add( number );
		}
		return numbers;
	}

	/// <summary>Three numbers as <c>new <paramref name="type"/>( a, b, c )</c>.</summary>
	public string WriteTriple( string type, float a, float b, float c ) => "new " + type + "( " + Write( a ) + ", " + Write( b ) + ", " + Write( c ) + " )";

	// The inside of name( … ) when value is exactly that call, else null
	string Call( string value, string name )
	{
		if ( !value.StartsWith( name ) ) return null;
		var at = Skip( value, name.Length );
		if ( at >= value.Length || value[at] != '(' ) return null;
		var close = Closing( value, at );
		if ( close != value.Length - 1 ) return null;
		return value.Substring( at + 1, close - at - 1 );
	}

	/// <summary>
	/// The values of a call's argument list (<paramref name="value"/>, the text between its brackets), split at the
	/// commas outside strings and brackets, each trimmed; empty for none.
	/// </summary>
	public List<string> Arguments( string value )
	{
		var values = new List<string>();
		var v = value ?? "";
		if ( v.Trim() == "" ) return values;
		var depth = 0;
		var inString = false;
		var start = 0;
		for ( int i = 0; i < v.Length; i++ )
		{
			var c = v[i];
			if ( inString )
			{
				if ( c == '\\' ) i++;
				else if ( c == '"' ) inString = false;
				continue;
			}
			if ( c == '"' ) inString = true;
			else if ( c == '(' ) depth++;
			else if ( c == ')' ) depth--;
			else if ( c == ',' && depth == 0 )
			{
				values.Add( v.Substring( start, i - start ).Trim() );
				start = i + 1;
			}
		}
		values.Add( v.Substring( start ).Trim() );
		return values;
	}

	// ---- Writing

	/// <summary><paramref name="text"/> as a string literal.</summary>
	public string Quote( string text )
	{
		var quoted = new System.Text.StringBuilder();
		quoted.Append( '"' );
		var raw = text ?? "";
		for ( int i = 0; i < raw.Length; i++ )
		{
			var c = raw[i];
			if ( c == '"' || c == '\\' ) quoted.Append( '\\' );
			if ( c == '\n' )
			{
				quoted.Append( "\\n" );
				continue;
			}
			quoted.Append( c );
		}
		quoted.Append( '"' );
		return quoted.ToString();
	}

	/// <summary><paramref name="value"/> written to three decimals at most, the same in every culture ("0.25", "1").</summary>
	public string Write( float value )
	{
		var thousandths = (int)MathF.Round( value * 1000f );
		var sign = thousandths < 0 ? "-" : "";
		if ( thousandths < 0 ) thousandths = -thousandths;
		var whole = thousandths / 1000;
		var fraction = thousandths % 1000;
		var text = sign + whole;
		if ( fraction == 0 ) return text;

		var digits = "" + (char)('0' + fraction / 100) + (char)('0' + fraction / 10 % 10) + (char)('0' + fraction % 10);
		return text + "." + digits.TrimEnd( '0' );
	}

	/// <summary>A colour as code: <c>Color.Parse( "#rrggbb" )</c>.</summary>
	public string WriteColour( string hex ) => "Color.Parse( " + Quote( hex ) + " )";

	// ---- Colours as text

	/// <summary>"#rrggbb" (lower case) from "#rgb", "#rrggbb" or "#rrggbbaa" (alpha dropped); null when it isn't one.</summary>
	public string Hex( string text )
	{
		var t = (text ?? "").Trim().ToLowerInvariant();
		if ( t.StartsWith( "#" ) ) t = t.Substring( 1 );
		if ( t.Length == 3 ) t = "" + t[0] + t[0] + t[1] + t[1] + t[2] + t[2];
		if ( t.Length == 8 ) t = t.Substring( 0, 6 );
		if ( t.Length != 6 ) return null;
		for ( int i = 0; i < t.Length; i++ )
			if ( HexDigit( t[i] ) < 0 ) return null;
		return "#" + t;
	}

	/// <summary>"#rrggbb" from channels 0 to 1.</summary>
	public string HexOf( float red, float green, float blue ) => "#" + Byte( red ) + Byte( green ) + Byte( blue );

	/// <summary>Channel <paramref name="index"/> (0 red, 1 green, 2 blue) of "#rrggbb", 0 to 1; 1 when it isn't a colour.</summary>
	public float Channel( string hex, int index )
	{
		if ( hex is null || hex.Length != 7 ) return 1f;
		var high = HexDigit( hex[1 + index * 2] );
		var low = HexDigit( hex[2 + index * 2] );
		if ( high < 0 || low < 0 ) return 1f;
		return (high * 16 + low) / 255f;
	}

	string Byte( float channel )
	{
		var value = (int)MathF.Round( Math.Clamp( channel, 0f, 1f ) * 255f );
		var digits = "0123456789abcdef";
		return "" + digits[value / 16] + digits[value % 16];
	}

	static int HexDigit( char c )
	{
		if ( c >= '0' && c <= '9' ) return c - '0';
		if ( c >= 'a' && c <= 'f' ) return c - 'a' + 10;
		if ( c >= 'A' && c <= 'F' ) return c - 'A' + 10;
		return -1;
	}

	// ---- Scanning

	static string Identifier( string s, int at )
	{
		var end = at;
		while ( end < s.Length && (char.IsLetterOrDigit( s[end] ) || s[end] == '_') ) end++;
		if ( end == at || char.IsDigit( s[at] ) ) return "";
		return s.Substring( at, end - at );
	}

	static int Skip( string s, int at )
	{
		while ( at < s.Length && char.IsWhiteSpace( s[at] ) ) at++;
		return at;
	}

	// The index of the ')' closing the '(' at open, strings skipped; -1 when there is none
	static int Closing( string s, int open )
	{
		var depth = 0;
		var inString = false;
		for ( int i = open; i < s.Length; i++ )
		{
			var c = s[i];
			if ( inString )
			{
				if ( c == '\\' ) i++;
				else if ( c == '"' ) inString = false;
				continue;
			}
			if ( c == '"' ) inString = true;
			else if ( c == '(' ) depth++;
			else if ( c == ')' )
			{
				depth--;
				if ( depth == 0 ) return i;
			}
		}
		return -1;
	}

	static string Short( string s ) => s.Length <= 32 ? s : s.Substring( 0, 32 ) + "…";
}
