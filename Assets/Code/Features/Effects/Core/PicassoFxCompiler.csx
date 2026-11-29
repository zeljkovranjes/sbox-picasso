/// <summary>
/// Compiles an effect script into a <see cref="PicassoFxProgram"/>. The language is written like Breen's C#: statements
/// end with <c>;</c>, <c>var x = 1;</c> (or a type: <c>float</c>, <c>bool</c>, <c>string</c>, <c>Vector3</c>,
/// <c>Color</c>, <c>Shape</c>, <c>Layer</c>, <c>List</c>, checked loosely), <c>x += 1;</c>, <c>i++;</c>,
/// <c>if ( c ) { } else if ( c ) { } else { }</c>, <c>for ( var i = 0; i &lt; n; i++ ) { }</c>,
/// <c>foreach ( var x in list ) { }</c>, <c>while ( c ) { }</c>, <c>break; continue; return v;</c>,
/// <c>&amp;&amp; || !</c>, <c>c ? a : b</c>, lists <c>new[] { a, b }</c> counted from 0, functions
/// <c>void Name( float a ) { }</c> at the top of the script (events among them: <c>void OnUpdate( float dt ) { }</c>) and
/// lambdas <c>p =&gt; { }</c> for particle functions. Every name is checked here: a mistake is an error at its line and
/// column before anything runs. Scripts in the old Lua-like syntax are upgraded first (<see cref="PicassoFxMigration"/>).
/// Parsing is iterative where it can be, and nesting is capped, so it stays inside Breen's call depth.
/// </summary>
public sealed class PicassoFxCompiler
{
	// Each level costs up to ten nested calls here, and Breen stops at 128
	public const int MaxNesting = 12;
	public const int MaxSourceLength = 16384;
	public const int MaxListLiteral = 64;

	// What the last suffixed expression is, before it is read: a value already pushed, a local, a global, a global
	// declared later, a member of the object pushed, or an item of the list and index pushed
	const int IsValue = 0;
	const int IsLocal = 1;
	const int IsGlobal = 2;
	const int IsPending = 3;
	const int IsMember = 4;
	const int IsIndex = 5;

	PicassoFxLibrary _library;
	PicassoFxMigration _migration = new PicassoFxMigration();
	PicassoFxCode _code;
	List<PicassoFxToken> _tokens;
	int _at;
	PicassoFxToken _previous;
	PicassoFxError _error;
	int _depth;
	int _blockDepth;
	bool _inFunction;
	List<List<int>> _breaks = new List<List<int>>();
	List<List<int>> _continues = new List<List<int>>();
	// Event functions declared with an object argument (OnLand( Land l ), OnHurt( Hurt h ), OnFootstep( Step s )), and
	// the types of the last parameter list read ("" for an untyped one)
	List<string> _objectEvents = new List<string>();
	List<string> _parameterTypes = new List<string>();

	// The suffixed expression being read
	int _target;
	int _targetArg;
	PicassoFxToken _targetName;
	bool _wasCall;

	public PicassoFxCompiler( PicassoFxLibrary library )
	{
		_library = library;
	}

	/// <summary>Compiles <paramref name="source"/>; the program's <see cref="PicassoFxProgram.Errors"/> hold the first mistake, if any.</summary>
	public PicassoFxProgram Compile( string source )
	{
		_code = new PicassoFxCode();
		_error = null;
		_depth = 0;
		_blockDepth = 0;
		_inFunction = false;
		_breaks = new List<List<int>>();
		_continues = new List<List<int>>();
		_objectEvents = new List<string>();

		source = source ?? "";
		if ( source.Length > MaxSourceLength ) return Failed( 1, 1, $"A script is at most {MaxSourceLength / 1024} KB" );

		// An old script (saved or shared before the C#-style syntax) compiles as its upgrade, line for line
		if ( PicassoFxMigration.IsOld( source ) )
		{
			var upgraded = _migration.Upgrade( source );
			if ( upgraded is not null ) source = upgraded;
		}

		var lexer = new PicassoFxLexer();
		if ( !lexer.Read( source ) ) return Failed( lexer.Error.Line, lexer.Error.Column, lexer.Error.Message );

		_tokens = lexer.Tokens;
		_at = 0;
		_previous = _tokens[0];
		Block( false );
		if ( _error is null && Peek.Kind != PicassoFxToken.End ) Fail( Peek, $"'{Peek.Value}' doesn't start a statement here" );
		_code.Emit( PicassoFxOps.ReturnNothing, 0, 0, Peek.Line );

		if ( _error is null )
		{
			var missing = _code.ResolvePending();
			if ( missing is not null ) Fail( missing, Unknown( missing.Value ) );
		}

		if ( _error is null && _code.IsFull ) Fail( Peek, $"A script is at most {PicassoFxCode.MaxInstructions} instructions" );

		var program = _code.Finish();
		program.ObjectEvents = _objectEvents;
		if ( _error is not null ) program.Errors.Add( _error );
		return program;
	}

	PicassoFxProgram Failed( int line, int column, string message )
	{
		var program = new PicassoFxProgram();
		var error = new PicassoFxError();
		error.Line = line;
		error.Column = column;
		error.Message = message;
		program.Errors.Add( error );
		return program;
	}

	// ---- Tokens

	PicassoFxToken Peek => _tokens[_at];
	PicassoFxToken PeekNext => _at + 1 < _tokens.Count ? _tokens[_at + 1] : _tokens[_tokens.Count - 1];
	PicassoFxToken PeekAt( int ahead ) => _at + ahead < _tokens.Count ? _tokens[_at + ahead] : _tokens[_tokens.Count - 1];

	PicassoFxToken Next()
	{
		var token = _tokens[_at];
		_previous = token;
		if ( _at < _tokens.Count - 1 ) _at++;
		return token;
	}

	// A symbol (or keyword) and not a text that happens to read the same
	bool IsSymbol( PicassoFxToken token, string text ) => token.Kind != PicassoFxToken.Text && token.Is( text );

	bool Accept( string text )
	{
		if ( !IsSymbol( Peek, text ) ) return false;
		Next();
		return true;
	}

	void Expect( string text, string why )
	{
		if ( _error is not null ) return;
		if ( IsSymbol( Peek, text ) )
		{
			Next();
			return;
		}

		Fail( Peek, $"Expected '{text}' {why}" + (Peek.Kind == PicassoFxToken.End ? ", but the script ended" : $", found '{Peek.Value}'") );
	}

	// A statement's ';', missed at the end of the token before (where C# says it is missing)
	void ExpectSemicolon()
	{
		if ( _error is not null ) return;
		if ( Accept( ";" ) ) return;
		if ( Peek.Line == _previous.Line || Peek.Kind == PicassoFxToken.End && Peek.Line == _previous.Line )
		{
			Fail( Peek, Peek.Kind == PicassoFxToken.End ? "Expected ';' at the end of the statement" : $"Expected ';' before '{Peek.Value}'" );
			return;
		}

		var at = new PicassoFxToken();
		at.Line = _previous.Line;
		at.Column = _previous.Column + _previous.Length;
		Fail( at, "Expected ';' at the end of the statement" );
	}

	PicassoFxToken ExpectName( string what )
	{
		if ( Peek.Kind == PicassoFxToken.Name && !IsKeyword( Peek.Value ) ) return Next();
		if ( Peek.Kind == PicassoFxToken.Name && IsKeyword( Peek.Value ) ) Fail( Peek, $"'{Peek.Value}' is a keyword: it can't be {what}" );
		else Fail( Peek, $"Expected {what}" );
		return Peek;
	}

	void Fail( PicassoFxToken at, string message )
	{
		if ( _error is not null ) return;
		_error = new PicassoFxError();
		_error.Line = at.Line;
		_error.Column = at.Column;
		_error.Message = message;
	}

	bool Ok => _error is null && !_code.IsFull;

	int Emit( int op, int a, int b ) => _code.Emit( op, a, b, Peek.Line );

	/// <summary>Words that are the language's own: they can't name anything.</summary>
	public static bool IsKeyword( string name )
	{
		switch ( name )
		{
			case "var": case "void": case "if": case "else": case "for": case "foreach": case "in": case "while": case "break":
			case "continue": case "return": case "true": case "false": case "new": case "null":
			case "float": case "double": case "int": case "bool": case "string": case "object":
			// The old syntax's, kept out so old habits get a clear message
			case "local": case "function": case "end": case "then": case "elseif": case "do": case "and": case "or": case "not": case "nil":
				return true;
		}

		return false;
	}

	/// <summary>The type names a declaration can start with (checked loosely: values are checked where they are used).</summary>
	public static bool IsTypeName( string name )
	{
		switch ( name )
		{
			case "var": case "void": case "float": case "double": case "int": case "bool": case "string": case "object":
			case "Vector3": case "Color": case "Shape": case "Layer": case "List": case "Particle": case "Shot": case "Hurt": case "Land": case "Step":
				return true;
		}

		return false;
	}

	// What an old keyword is written as now
	static string OldKeyword( string name )
	{
		switch ( name )
		{
			case "local": return "'local' is the old syntax: declare with var (var x = 1;)";
			case "function": return "'function' is the old syntax: write void Name( a ) { ... } (or a lambda p => { ... })";
			case "end": return "'end' is the old syntax: close a block with }";
			case "then": case "do": return "'" + name + "' is the old syntax: put the condition in ( ) and the body in { }";
			case "elseif": return "'elseif' is the old syntax: write else if";
			case "and": return "'and' is the old syntax: write &&";
			case "or": return "'or' is the old syntax: write ||";
			case "not": return "'not' is the old syntax: write !";
			case "nil": case "null": return "There is no null: give it a value";
		}

		return null;
	}

	bool Enter()
	{
		_depth++;
		if ( _depth <= MaxNesting ) return true;
		Fail( Peek, $"Nested too deep (at most {MaxNesting})" );
		return false;
	}

	void Leave() => _depth--;

	// ---- Blocks

	// Statements up to the closing } (braced) or the end of the script, in a scope of their own
	void Block( bool braced )
	{
		if ( !Enter() ) return;
		_blockDepth++;
		var mark = _code.BlockMark;
		while ( Ok && Peek.Kind != PicassoFxToken.End && !(braced && IsSymbol( Peek, "}" )) ) Statement();
		_code.EndBlock( mark );
		_blockDepth--;
		Leave();
	}

	void Braced( string what )
	{
		Expect( "{", $"to open {what}" );
		if ( !Ok ) return;
		Block( true );
		Expect( "}", $"to close {what}" );
	}

	// The body of an if or a loop: a { block } or one statement
	void Body( string what )
	{
		if ( IsSymbol( Peek, "{" ) )
		{
			Braced( what );
			return;
		}

		if ( !Enter() ) return;
		_blockDepth++;
		var mark = _code.BlockMark;
		Statement();
		_code.EndBlock( mark );
		_blockDepth--;
		Leave();
	}

	// Top level of the script: not inside a function, a loop or an if
	bool AtTop => !_inFunction && _blockDepth == 1;

	// ---- Statements

	void Statement()
	{
		var start = Peek;
		if ( IsSymbol( start, ";" ) )
		{
			Next();
			return;
		}

		if ( IsSymbol( start, "{" ) )
		{
			Braced( "the block" );
			return;
		}

		if ( IsSymbol( start, "}" ) )
		{
			Fail( start, "'}' closes nothing here" );
			return;
		}

		if ( start.Kind == PicassoFxToken.Name )
		{
			switch ( start.Value )
			{
				case "if": Next(); If(); return;
				case "for": Next(); For(); return;
				case "foreach": Next(); Foreach(); return;
				case "while": Next(); While(); return;
				case "return": Next(); Return(); ExpectSemicolon(); return;
				case "break": Next(); Jump( start, _breaks, "break" ); ExpectSemicolon(); return;
				case "continue": Next(); Jump( start, _continues, "continue" ); ExpectSemicolon(); return;
				case "else":
					Fail( start, "This 'else' has no if before it" );
					return;
			}

			var old = OldKeyword( start.Value );
			if ( old is not null )
			{
				Fail( start, old );
				return;
			}

			if ( IsTypeName( start.Value ) && PeekNext.Kind == PicassoFxToken.Name )
			{
				if ( IsSymbol( PeekAt( 2 ), "(" ) ) FunctionDeclaration();
				else
				{
					Declaration();
					ExpectSemicolon();
				}

				return;
			}

			if ( start.Value == "var" )
			{
				Fail( PeekNext, "Expected a name after 'var'" );
				return;
			}
		}

		SimpleStatement();
		ExpectSemicolon();
	}

	// var x = 1, y = 2 (no ';'): a global at the top of the script, else a local
	void Declaration()
	{
		var type = Next();
		while ( Ok )
		{
			var name = ExpectName( "a name for the variable" );
			if ( !Ok || IsReserved( name ) ) return;

			if ( Accept( "=" ) )
			{
				CheckLiteral( type, name );
				Expression();
			}
			else if ( type.Value == "var" )
			{
				Fail( name, $"'var {name.Value}' needs a value (var {name.Value} = ...;), or give it a type (float {name.Value};)" );
				return;
			}
			else DefaultValue( type.Value );

			if ( !Ok ) return;
			Declare( name );
			if ( !Accept( "," ) ) return;
		}
	}

	// A declaration without a value starts at its type's empty value
	void DefaultValue( string type )
	{
		switch ( type )
		{
			case "float": case "double": case "int": Emit( PicassoFxOps.Number, _code.Number( 0 ), 0 ); return;
			case "bool": Emit( PicassoFxOps.False, 0, 0 ); return;
			case "string": Emit( PicassoFxOps.Text, _code.Text( "" ), 0 ); return;
			case "Vector3": Emit( PicassoFxOps.Vector, _code.Quad( 0, 0, 0, 0 ), 0 ); return;
			case "Color": Emit( PicassoFxOps.Colour, _code.Quad( 1, 1, 1, 1 ), 0 ); return;
		}

		Emit( PicassoFxOps.Nil, 0, 0 );
	}

	// Loosely: a lone literal of the wrong kind for its declared type
	void CheckLiteral( PicassoFxToken type, PicassoFxToken name )
	{
		var after = PeekNext;
		if ( !IsSymbol( after, ";" ) && !IsSymbol( after, "," ) ) return;
		var literal = Peek.Kind == PicassoFxToken.Number ? "number" : Peek.Kind == PicassoFxToken.Text ? "string"
			: IsSymbol( Peek, "true" ) || IsSymbol( Peek, "false" ) ? "bool" : "";
		if ( literal == "" ) return;

		var wants = type.Value == "float" || type.Value == "double" || type.Value == "int" ? "number"
			: type.Value == "bool" ? "bool" : type.Value == "string" ? "string" : type.Value == "var" || type.Value == "object" ? literal : "object";
		if ( wants != literal ) Fail( Peek, $"'{name.Value}' is a {type.Value}: it can't start as a {literal}" );
	}

	// Stores the value pushed in a new variable
	void Declare( PicassoFxToken name )
	{
		if ( AtTop )
		{
			var slot = _code.DeclareGlobal( name.Value );
			if ( slot < 0 ) Fail( name, $"A script has at most {PicassoFxCode.MaxGlobals} top-level names" );
			Emit( PicassoFxOps.StoreGlobal, slot, 0 );
			return;
		}

		var local = _code.DeclareLocal( name.Value );
		if ( local < 0 ) Fail( name, $"A function has at most {PicassoFxCode.MaxLocals} locals" );
		Emit( PicassoFxOps.StoreLocal, local, 0 );
	}

	// A name a script can't declare: a library name or an input
	bool IsReserved( PicassoFxToken name )
	{
		if ( _library.Namespaces.Contains( name.Value ) || _library.Functions.ContainsKey( name.Value ) || _library.Inputs.ContainsKey( name.Value ) )
		{
			Fail( name, $"'{name.Value}' is the library's: pick another name" );
			return true;
		}

		return false;
	}

	// void Name( float a, b ) { ... } or float Name( float a ) => a * 2; at the top of the script
	void FunctionDeclaration()
	{
		var type = Next();
		if ( !AtTop )
		{
			Fail( type, "Functions are declared at the top of the script, not inside another block or function" );
			return;
		}

		var name = ExpectName( "the function's name" );
		if ( !Ok || IsReserved( name ) ) return;

		var arguments = Parameters();
		if ( !Ok ) return;
		var other = _library.EventAlternatives.ContainsKey( name.Value ) ? _library.EventAlternatives[name.Value] : -1;
		if ( _library.Events.ContainsKey( name.Value ) && _library.Events[name.Value] != arguments.Count && other != arguments.Count )
		{
			var wanted = _library.Events[name.Value];
			Fail( name, $"{name.Value} takes {wanted} argument{(wanted == 1 ? "" : "s")}: {EventShape( name.Value )}" );
			return;
		}

		// OnLand( Land l ), OnHurt( Hurt h ), OnFootstep( Step s ): the run hands these the event as an object
		if ( _library.Events.ContainsKey( name.Value ) && _parameterTypes.Count == 1 && IsEventObject( _parameterTypes[0] ) ) _objectEvents.Add( name.Value );

		// Declared before its body, so it can call itself
		var slot = _code.DeclareGlobal( name.Value );
		if ( slot < 0 ) Fail( name, $"A script has at most {PicassoFxCode.MaxGlobals} top-level names" );
		var function = FunctionBody( name.Value, arguments, false );
		Emit( PicassoFxOps.Function, function, 0 );
		Emit( PicassoFxOps.StoreGlobal, slot, 0 );
	}

	static string EventShape( string name )
	{
		switch ( name )
		{
			case "OnUpdate": return "void OnUpdate( float dt ) { }";
			case "OnLand": return "void OnLand( Land land ) { } or void OnLand( float fallSpeed ) { }";
			case "OnShoot": return "void OnShoot( Shot shot ) { }";
			case "OnWeaponChange": return "void OnWeaponChange( string weapon ) { }";
			case "OnHit": return "void OnHit( string part ) { }";
			case "OnHurt": return "void OnHurt( Hurt hurt ) { } or void OnHurt( string part, float damage ) { }";
			case "OnKey": return "void OnKey( string key ) { }";
			case "OnKeyDown": return "void OnKeyDown( string key ) { }";
			case "OnKeyUp": return "void OnKeyUp( string key ) { }";
			case "OnFootstep": return "void OnFootstep( Step step ) { }";
			case "OnImpact": return "void OnImpact( float speed ) { }";
			case "OnEquip": return "void OnEquip( string weapon ) { }";
		}

		return "void " + name + "() { }";
	}

	/// <summary>The argument types an event function may take as an object (<c>Land</c>, <c>Hurt</c>, <c>Step</c>).</summary>
	public static bool IsEventObject( string type ) => type == "Land" || type == "Hurt" || type == "Step";

	// ( float a, b ): the names; their types (or "") left in _parameterTypes
	List<string> Parameters()
	{
		var names = new List<string>();
		_parameterTypes = new List<string>();
		Expect( "(", "before the arguments" );
		while ( Ok && !IsSymbol( Peek, ")" ) )
		{
			var type = "";
			if ( Peek.Kind == PicassoFxToken.Name && IsTypeName( Peek.Value ) && PeekNext.Kind == PicassoFxToken.Name ) type = Next().Value;
			var argument = ExpectName( "an argument name" );
			if ( !Ok ) break;
			names.Add( argument.Value );
			_parameterTypes.Add( type );
			if ( !Accept( "," ) ) break;
		}

		Expect( ")", "after the arguments" );
		return names;
	}

	// { block } or => body, compiled in place behind a jump; returns the function's id. A lambda's => body has no ';'
	int FunctionBody( string name, List<string> arguments, bool isLambda )
	{
		if ( !Ok ) return 0;
		var skip = Emit( PicassoFxOps.Jump, 0, 0 );
		var topLocals = _code.Locals;
		var topMost = _code.MostLocals;
		var function = _code.BeginFunction( name, arguments );
		if ( function < 0 )
		{
			Fail( Peek, $"A script has at most {PicassoFxCode.MaxFunctions} functions" );
			return 0;
		}

		_inFunction = true;
		var breaks = _breaks;
		var continues = _continues;
		_breaks = new List<List<int>>();
		_continues = new List<List<int>>();
		var blockDepth = _blockDepth;
		_blockDepth = 0;

		if ( Accept( "=>" ) ) ArrowBody( isLambda );
		else Braced( "the function" );
		Emit( PicassoFxOps.ReturnNothing, 0, 0 );

		_blockDepth = blockDepth;
		_breaks = breaks;
		_continues = continues;
		_inFunction = false;
		_code.EndFunction( topLocals, topMost );
		_code.PatchA( skip, _code.Here );
		return function;
	}

	// => p.Alpha = 0.5 (a statement), or => x * 2 (a value returned)
	void ArrowBody( bool isLambda )
	{
		if ( IsSymbol( Peek, "{" ) )
		{
			Braced( "the function" );
			return;
		}

		if ( !Enter() ) return;
		_blockDepth++;
		if ( ArrowIsStatement() ) SimpleStatement();
		else
		{
			Expression();
			Emit( PicassoFxOps.Return, 0, 0 );
		}

		_blockDepth--;
		Leave();
		if ( !isLambda ) ExpectSemicolon();
	}

	// Whether the => body ahead sets something (an assignment, ++ or --) before it ends
	bool ArrowIsStatement()
	{
		var depth = 0;
		for ( int i = _at; i < _tokens.Count; i++ )
		{
			var token = _tokens[i];
			if ( token.Kind == PicassoFxToken.End || token.Kind == PicassoFxToken.Text ) continue;
			if ( token.Kind != PicassoFxToken.Symbol ) continue;
			var v = token.Value;
			if ( v == "(" || v == "[" || v == "{" ) depth++;
			else if ( v == ")" || v == "]" || v == "}" )
			{
				depth--;
				if ( depth < 0 ) return false;
			}
			else if ( depth == 0 && (v == ";" || v == ",") ) return false;
			else if ( depth == 0 && IsAssignment( v ) ) return true;
			else if ( depth == 0 && (v == "++" || v == "--") ) return true;
		}

		return false;
	}

	static bool IsAssignment( string symbol ) => symbol == "=" || symbol == "+=" || symbol == "-=" || symbol == "*=" || symbol == "/=" || symbol == "%=";

	void If()
	{
		var ends = new List<int>();
		Condition( "if" );
		var skip = Emit( PicassoFxOps.JumpIfFalse, 0, 0 );
		Body( "the if" );

		// else if, one after another without nesting deeper
		while ( Ok && IsSymbol( Peek, "else" ) && IsSymbol( PeekNext, "if" ) )
		{
			Next();
			Next();
			ends.Add( Emit( PicassoFxOps.Jump, 0, 0 ) );
			_code.PatchA( skip, _code.Here );
			Condition( "if" );
			skip = Emit( PicassoFxOps.JumpIfFalse, 0, 0 );
			Body( "the else if" );
		}

		if ( Ok && Accept( "else" ) )
		{
			ends.Add( Emit( PicassoFxOps.Jump, 0, 0 ) );
			_code.PatchA( skip, _code.Here );
			skip = -1;
			Body( "the else" );
		}

		_code.PatchA( skip, _code.Here );
		foreach ( var end in ends ) _code.PatchA( end, _code.Here );
	}

	// ( condition )
	void Condition( string what )
	{
		Expect( "(", $"after '{what}'" );
		Expression();
		Expect( ")", "after the condition" );
	}

	void While()
	{
		var start = _code.Here;
		Condition( "while" );
		var exit = Emit( PicassoFxOps.JumpIfFalse, 0, 0 );
		OpenLoop();
		Body( "the while" );
		Emit( PicassoFxOps.Jump, start, 0 );
		_code.PatchA( exit, _code.Here );
		CloseLoop( start );
	}

	// for ( init; condition; step ) body, laid out as: init, jump to the condition, body, step, condition, jump back to
	// the body while true. The step and the condition are compiled after the body, so the tokens are read out of order
	void For()
	{
		Expect( "(", "after 'for'" );
		if ( !Ok ) return;
		var mark = _code.BlockMark;
		_blockDepth++;

		if ( !Accept( ";" ) )
		{
			if ( Peek.Kind == PicassoFxToken.Name && IsTypeName( Peek.Value ) && PeekNext.Kind == PicassoFxToken.Name ) Declaration();
			else SimpleStatement();
			Expect( ";", "after the for loop's start" );
		}

		var conditionAt = _at;
		SkipTo( ";", "after the for loop's condition" );
		var stepAt = _at;
		SkipTo( ")", "to close the for" );
		if ( !Ok ) return;

		var toCondition = Emit( PicassoFxOps.Jump, 0, 0 );
		var body = _code.Here;
		OpenLoop();
		Body( "the for" );
		var after = _at;
		var afterPrevious = _previous;

		var step = _code.Here;
		_at = stepAt;
		while ( Ok && !IsSymbol( Peek, ")" ) )
		{
			SimpleStatement();
			if ( !Accept( "," ) ) break;
		}

		Expect( ")", "to close the for" );

		_code.PatchA( toCondition, _code.Here );
		_at = conditionAt;
		if ( IsSymbol( Peek, ";" ) ) Emit( PicassoFxOps.Jump, body, 0 );
		else
		{
			Expression();
			Expect( ";", "after the for loop's condition" );
			Emit( PicassoFxOps.JumpIfTrue, body, 0 );
		}

		_at = after;
		_previous = afterPrevious;
		CloseLoop( step );
		_code.EndBlock( mark );
		_blockDepth--;
	}

	// Past the tokens up to the next 'symbol' outside brackets, and past it
	void SkipTo( string symbol, string why )
	{
		var depth = 0;
		while ( Ok )
		{
			var token = Peek;
			if ( token.Kind == PicassoFxToken.End )
			{
				Expect( symbol, why );
				return;
			}

			if ( token.Kind == PicassoFxToken.Symbol )
			{
				var v = token.Value;
				if ( depth == 0 && v == symbol )
				{
					Next();
					return;
				}

				if ( v == "(" || v == "[" || v == "{" ) depth++;
				else if ( v == ")" || v == "]" || v == "}" )
				{
					depth--;
					if ( depth < 0 )
					{
						Expect( symbol, why );
						return;
					}
				}
			}

			Next();
		}
	}

	// foreach ( var x in list ) body: the list and a counter in hidden locals
	void Foreach()
	{
		Expect( "(", "after 'foreach'" );
		if ( Peek.Kind == PicassoFxToken.Name && IsTypeName( Peek.Value ) ) Next();
		else Fail( Peek, "Expected var (or a type) before the foreach's name" );
		var name = ExpectName( "a name for each item" );
		Expect( "in", "after the foreach's name" );
		if ( !Ok || IsReserved( name ) ) return;

		var mark = _code.BlockMark;
		_blockDepth++;
		Expression();
		Expect( ")", "after the foreach's list" );
		var list = _code.DeclareLocal( "(list)" );
		var index = _code.DeclareLocal( "(index)" );
		var item = _code.DeclareLocal( name.Value );
		if ( item < 0 )
		{
			Fail( name, $"A function has at most {PicassoFxCode.MaxLocals} locals" );
			return;
		}

		Emit( PicassoFxOps.StoreLocal, list, 0 );
		Emit( PicassoFxOps.Number, _code.Number( 0 ), 0 );
		Emit( PicassoFxOps.StoreLocal, index, 0 );
		var toCondition = Emit( PicassoFxOps.Jump, 0, 0 );
		var body = _code.Here;
		Emit( PicassoFxOps.LoadLocal, list, 0 );
		Emit( PicassoFxOps.LoadLocal, index, 0 );
		Emit( PicassoFxOps.GetIndex, 0, 0 );
		Emit( PicassoFxOps.StoreLocal, item, 0 );
		OpenLoop();
		Body( "the foreach" );
		var step = _code.Here;
		Emit( PicassoFxOps.IncrementLocal, index, 1 );
		_code.PatchA( toCondition, _code.Here );
		Emit( PicassoFxOps.LoadLocal, index, 0 );
		Emit( PicassoFxOps.LoadLocal, list, 0 );
		Emit( PicassoFxOps.GetMember, PicassoFxLibrary.Count, 0 );
		Emit( PicassoFxOps.Less, 0, 0 );
		Emit( PicassoFxOps.JumpIfTrue, body, 0 );
		CloseLoop( step );
		_code.EndBlock( mark );
		_blockDepth--;
	}

	void OpenLoop()
	{
		_breaks.Add( new List<int>() );
		_continues.Add( new List<int>() );
	}

	// The loop's breaks go to here, its continues to 'next'
	void CloseLoop( int next )
	{
		if ( _breaks.Count == 0 ) return;
		foreach ( var jump in _breaks[_breaks.Count - 1] ) _code.PatchA( jump, _code.Here );
		foreach ( var jump in _continues[_continues.Count - 1] ) _code.PatchA( jump, next );
		_breaks.RemoveAt( _breaks.Count - 1 );
		_continues.RemoveAt( _continues.Count - 1 );
	}

	void Jump( PicassoFxToken start, List<List<int>> loops, string what )
	{
		if ( loops.Count == 0 )
		{
			Fail( start, $"'{what}' is only inside a loop" );
			return;
		}

		loops[loops.Count - 1].Add( Emit( PicassoFxOps.Jump, 0, 0 ) );
	}

	void Return()
	{
		if ( IsSymbol( Peek, ";" ) || IsSymbol( Peek, "}" ) || Peek.Kind == PicassoFxToken.End )
		{
			Emit( PicassoFxOps.ReturnNothing, 0, 0 );
			return;
		}

		Expression();
		Emit( PicassoFxOps.Return, 0, 0 );
	}

	// x = e, x += e, x++, ++x, or a call (no ';')
	void SimpleStatement()
	{
		var start = Peek;
		if ( IsSymbol( start, "++" ) || IsSymbol( start, "--" ) )
		{
			Next();
			Suffixed();
			if ( !Ok ) return;
			if ( _target == IsValue )
			{
				Fail( start, $"Only a variable, a member or a list item can take {start.Value}" );
				return;
			}

			Increment( start.Value == "++" ? 1 : -1 );
			return;
		}

		Suffixed();
		if ( !Ok ) return;

		if ( Peek.Kind == PicassoFxToken.Symbol && IsAssignment( Peek.Value ) )
		{
			if ( _target == IsValue )
			{
				Fail( start, "Only a variable, a member or a list item can be set" );
				return;
			}

			var op = Next();
			var target = _target;
			var arg = _targetArg;
			var name = _targetName;
			if ( op.Value != "=" ) LoadTarget( target, arg, name );
			Expression();
			if ( op.Value != "=" ) _code.Emit( OpOf( op.Value.Substring( 0, 1 ) ), 0, 0, op.Line );
			Store( target, arg, name );
			return;
		}

		if ( IsSymbol( Peek, "++" ) || IsSymbol( Peek, "--" ) )
		{
			var op = Next();
			if ( _target == IsValue )
			{
				Fail( op, $"Only a variable, a member or a list item can take {op.Value}" );
				return;
			}

			Increment( op.Value == "++" ? 1 : -1 );
			return;
		}

		if ( !_wasCall || _target != IsValue )
		{
			Fail( start, "This does nothing: a statement sets something, or calls something" );
			return;
		}

		Emit( PicassoFxOps.Pop, 0, 0 );
	}

	// Adds 'by' to the target read last: one instruction for a local
	void Increment( int by )
	{
		if ( _target == IsLocal )
		{
			Emit( PicassoFxOps.IncrementLocal, _targetArg, by );
			return;
		}

		var target = _target;
		var arg = _targetArg;
		var name = _targetName;
		LoadTarget( target, arg, name );
		Emit( PicassoFxOps.Number, _code.Number( 1 ), 0 );
		Emit( by > 0 ? PicassoFxOps.Add : PicassoFxOps.Subtract, 0, 0 );
		Store( target, arg, name );
	}

	// Pushes the target's value for a compound assignment, keeping its object (and index) under it for the store
	void LoadTarget( int target, int arg, PicassoFxToken name )
	{
		switch ( target )
		{
			case IsLocal: Emit( PicassoFxOps.LoadLocal, arg, 0 ); break;
			case IsGlobal: Emit( PicassoFxOps.LoadGlobal, arg, 0 ); break;
			case IsPending: _code.Pending( Emit( PicassoFxOps.LoadGlobal, 0, 0 ), name ); break;
			case IsMember:
				Emit( PicassoFxOps.Dup, 0, 0 );
				Emit( PicassoFxOps.GetMember, arg, 0 );
				break;
			case IsIndex:
				Emit( PicassoFxOps.Dup2, 0, 0 );
				Emit( PicassoFxOps.GetIndex, 0, 0 );
				break;
		}
	}

	void Store( int target, int arg, PicassoFxToken name )
	{
		switch ( target )
		{
			case IsLocal: Emit( PicassoFxOps.StoreLocal, arg, 0 ); break;
			case IsGlobal: Emit( PicassoFxOps.StoreGlobal, arg, 0 ); break;
			case IsPending: _code.Pending( Emit( PicassoFxOps.StoreGlobal, 0, 0 ), name ); break;
			case IsMember: Emit( PicassoFxOps.SetMember, arg, 0 ); break;
			case IsIndex: Emit( PicassoFxOps.SetIndex, 0, 0 ); break;
		}
	}

	// ---- Expressions

	public void Expression()
	{
		if ( !Enter() ) return;
		Binary( 1 );
		if ( Ok && IsSymbol( Peek, "?" ) )
		{
			Next();
			var skip = Emit( PicassoFxOps.JumpIfFalse, 0, 0 );
			Expression();
			Expect( ":", "between the two values of ? :" );
			var end = Emit( PicassoFxOps.Jump, 0, 0 );
			_code.PatchA( skip, _code.Here );
			Expression();
			_code.PatchA( end, _code.Here );
		}

		_target = IsValue;
		Leave();
	}

	static int Precedence( PicassoFxToken token )
	{
		if ( token.Kind != PicassoFxToken.Symbol ) return 0;
		switch ( token.Value )
		{
			case "||": return 1;
			case "&&": return 2;
			case "==": case "!=": return 3;
			case "<": case "<=": case ">": case ">=": return 4;
			case "+": case "-": return 5;
			case "*": case "/": case "%": return 6;
		}

		return 0;
	}

	// Precedence climbing: one loop per level, so a long sum doesn't nest calls
	void Binary( int lowest )
	{
		Unary();
		while ( Ok )
		{
			var op = Peek;
			if ( op.Kind == PicassoFxToken.Name && (op.Value == "and" || op.Value == "or") )
			{
				Fail( op, OldKeyword( op.Value ) );
				return;
			}

			var precedence = Precedence( op );
			if ( precedence < lowest || precedence == 0 ) return;
			Next();

			if ( op.Value == "&&" || op.Value == "||" )
			{
				var jump = Emit( op.Value == "&&" ? PicassoFxOps.AndJump : PicassoFxOps.OrJump, 0, 0 );
				Binary( precedence + 1 );
				_code.PatchA( jump, _code.Here );
				continue;
			}

			Binary( precedence + 1 );
			_code.Emit( OpOf( op.Value ), 0, 0, op.Line );
		}
	}

	static int OpOf( string symbol )
	{
		switch ( symbol )
		{
			case "+": return PicassoFxOps.Add;
			case "-": return PicassoFxOps.Subtract;
			case "*": return PicassoFxOps.Multiply;
			case "/": return PicassoFxOps.Divide;
			case "%": return PicassoFxOps.Modulo;
			case "==": return PicassoFxOps.Equal;
			case "<": return PicassoFxOps.Less;
			case "<=": return PicassoFxOps.LessEqual;
			case ">": return PicassoFxOps.Greater;
			case ">=": return PicassoFxOps.GreaterEqual;
		}

		return PicassoFxOps.NotEqual;
	}

	void Unary()
	{
		if ( IsSymbol( Peek, "!" ) || IsSymbol( Peek, "-" ) )
		{
			var op = Next();
			if ( !Enter() ) return;
			Unary();
			Leave();
			_code.Emit( op.Value == "!" ? PicassoFxOps.Not : PicassoFxOps.Negate, 0, 0, op.Line );
			return;
		}

		if ( IsSymbol( Peek, "not" ) )
		{
			Fail( Peek, OldKeyword( "not" ) );
			return;
		}

		Suffixed();
		Discharge();
	}

	// Pushes the value of the suffixed expression just read, if it isn't pushed yet
	void Discharge()
	{
		switch ( _target )
		{
			case IsLocal: Emit( PicassoFxOps.LoadLocal, _targetArg, 0 ); break;
			case IsGlobal: Emit( PicassoFxOps.LoadGlobal, _targetArg, 0 ); break;
			case IsPending: _code.Pending( Emit( PicassoFxOps.LoadGlobal, 0, 0 ), _targetName ); break;
			case IsMember: Emit( PicassoFxOps.GetMember, _targetArg, 0 ); break;
			case IsIndex: Emit( PicassoFxOps.GetIndex, 0, 0 ); break;
		}

		_target = IsValue;
	}

	// A primary expression and its suffixes (.member, [index], ( call )), leaving the last one unread in _target
	void Suffixed()
	{
		Primary();
		while ( Ok )
		{
			if ( Peek.Kind == PicassoFxToken.Symbol && Peek.Value == "." )
			{
				Next();
				var member = ExpectName( "a member name after '.'" );
				if ( !Ok ) return;
				Discharge();
				if ( Peek.Kind == PicassoFxToken.Symbol && Peek.Value == "(" )
				{
					if ( !_library.Methods.ContainsKey( member.Value ) )
					{
						Fail( member, $"'{member.Value}' isn't something a value can do" + Suggest( member.Value, _library.Methods.Keys ) );
						return;
					}

					var id = _library.Methods[member.Value];
					var count = Arguments();
					if ( !CheckCount( member, 1000 + id, count ) ) return;
					_code.Emit( PicassoFxOps.Method, id, count, member.Line );
					_wasCall = true;
					continue;
				}

				if ( !_library.Properties.ContainsKey( member.Value ) )
				{
					Fail( member, $"'{member.Value}' isn't a member of anything" + Suggest( member.Value, _library.Properties.Keys ) );
					return;
				}

				_target = IsMember;
				_targetArg = _library.Properties[member.Value];
				_wasCall = false;
				continue;
			}

			if ( Peek.Kind == PicassoFxToken.Symbol && Peek.Value == "[" )
			{
				Next();
				Discharge();
				Expression();
				Expect( "]", "to close the index" );
				_target = IsIndex;
				_wasCall = false;
				continue;
			}

			if ( Peek.Kind == PicassoFxToken.Symbol && Peek.Value == "(" )
			{
				var at = Peek;
				Discharge();
				var count = Arguments();
				_code.Emit( PicassoFxOps.Call, count, 0, at.Line );
				_wasCall = true;
				continue;
			}

			return;
		}
	}

	// ( a, b, ... ): pushes them, returns how many
	int Arguments()
	{
		Expect( "(", "" );
		var count = 0;
		while ( Ok && !IsSymbol( Peek, ")" ) )
		{
			Expression();
			count++;
			if ( !Accept( "," ) ) break;
		}

		Expect( ")", "to close the call" );
		return count;
	}

	bool CheckCount( PicassoFxToken name, int id, int count )
	{
		var fewest = _library.FewestArguments[id];
		var most = _library.MostArguments[id];
		if ( count >= fewest && count <= most ) return true;
		var wanted = fewest == most ? $"{fewest}" : $"{fewest} to {most}";
		Fail( name, $"'{name.Value}' takes {wanted} argument{(most == 1 ? "" : "s")}, not {count}" );
		return false;
	}

	void Primary()
	{
		_target = IsValue;
		_wasCall = false;
		var token = Peek;

		switch ( token.Kind )
		{
			case PicassoFxToken.Number:
				Next();
				Emit( PicassoFxOps.Number, _code.Number( token.Amount ), 0 );
				return;

			case PicassoFxToken.Text:
				Next();
				Emit( PicassoFxOps.Text, _code.Text( token.Value ), 0 );
				return;

			case PicassoFxToken.Symbol:
				if ( token.Value == "(" )
				{
					if ( LambdaAhead() )
					{
						Lambda( Parameters() );
						return;
					}

					Next();
					Expression();
					Expect( ")", "to close the bracket" );
					_target = IsValue;
					_wasCall = false;
					return;
				}

				if ( token.Value == "{" )
				{
					Fail( token, "Write a list as new[] { a, b }" );
					return;
				}

				break;

			case PicassoFxToken.Name:
				Name();
				return;
		}

		Fail( token, token.Kind == PicassoFxToken.End ? "The script ended in the middle of an expression" : $"Expected a value, found '{token.Value}'" );
	}

	// ( a, b ) => ... ahead: a bracket of names (types allowed) followed by =>
	bool LambdaAhead()
	{
		for ( int i = _at + 1; i < _tokens.Count && i < _at + 24; i++ )
		{
			var token = _tokens[i];
			if ( token.Kind == PicassoFxToken.Name || IsSymbol( token, "," ) ) continue;
			return IsSymbol( token, ")" ) && i + 1 < _tokens.Count && IsSymbol( _tokens[i + 1], "=>" );
		}

		return false;
	}

	// ( p ) => { ... } or p => ...: a function value; only at the top of the script, where it can use the script's names
	void Lambda( List<string> arguments )
	{
		var at = Peek;
		if ( !Ok ) return;
		if ( _inFunction )
		{
			Fail( at, "A lambda ( p ) => { } is written at the top of the script, not inside a function" );
			return;
		}

		if ( !IsSymbol( Peek, "=>" ) )
		{
			Expect( "=>", "after the lambda's arguments" );
			return;
		}

		var function = FunctionBody( $"lambda (line {at.Line})", arguments, true );
		Emit( PicassoFxOps.Function, function, 0 );
		_target = IsValue;
		_wasCall = false;
	}

	void Name()
	{
		var token = Next();
		switch ( token.Value )
		{
			case "true": Emit( PicassoFxOps.True, 0, 0 ); return;
			case "false": Emit( PicassoFxOps.False, 0, 0 ); return;
			case "new": New( token ); return;
		}

		if ( IsKeyword( token.Value ) )
		{
			var old = OldKeyword( token.Value );
			Fail( token, old ?? $"'{token.Value}' can't be used as a value" );
			return;
		}

		// p => ...: one argument without brackets
		if ( IsSymbol( Peek, "=>" ) )
		{
			var arguments = new List<string>();
			arguments.Add( token.Value );
			Lambda( arguments );
			return;
		}

		// Skin.Color = …: Skin is also the held weapon's whole skin when the name after it isn't one of Skin's own (Part, Revert)
		if ( token.Value == "Skin" && IsSymbol( Peek, "." ) && PeekNext.Kind == PicassoFxToken.Name && !_library.Functions.ContainsKey( "Skin." + PeekNext.Value ) )
		{
			_code.Emit( PicassoFxOps.Native, PicassoFxLibrary.WeaponWhole, 0, token.Line );
			return;
		}

		if ( _library.Namespaces.Contains( token.Value ) && IsSymbol( Peek, "." ) )
		{
			Library( token );
			return;
		}

		if ( _library.Functions.ContainsKey( token.Value ) )
		{
			Call( token );
			return;
		}

		if ( _library.Inputs.ContainsKey( token.Value ) )
		{
			Emit( PicassoFxOps.Input, _library.Inputs[token.Value], 0 );
			return;
		}

		LocateName( token );
	}

	// A library function by name: Sprite(), Vector3( 1, 2, 3 ), ...
	void Call( PicassoFxToken token )
	{
		var id = _library.Functions[token.Value];
		if ( !IsSymbol( Peek, "(" ) )
		{
			Fail( token, $"'{token.Value}' is a function: call it with ( )" );
			return;
		}

		var count = Arguments();
		if ( !CheckCount( token, id, count ) ) return;
		_code.Emit( PicassoFxOps.Native, id, count, token.Line );
		_wasCall = true;
	}

	// new[] { a, b }, new Vector3( x, y, z ), new Color( r, g, b )
	void New( PicassoFxToken token )
	{
		if ( IsSymbol( Peek, "[" ) )
		{
			Next();
			Expect( "]", "in new[]" );
			ListLiteral();
			return;
		}

		if ( Peek.Kind == PicassoFxToken.Name && (Peek.Value == "Vector3" || Peek.Value == "Color") )
		{
			Call( Next() );
			return;
		}

		Fail( Peek, "After new comes [] { a list }, Vector3( x, y, z ) or Color( r, g, b )" );
	}

	void ListLiteral()
	{
		Expect( "{", "to open the list" );
		var count = 0;
		while ( Ok && !IsSymbol( Peek, "}" ) )
		{
			Expression();
			if ( ++count > MaxListLiteral )
			{
				Fail( Peek, $"A list written out has at most {MaxListLiteral} values: make bigger ones with List.Create" );
				return;
			}

			if ( !Accept( "," ) ) break;
		}

		Expect( "}", "to close the list" );
		Emit( PicassoFxOps.MakeList, count, 0 );
		_target = IsValue;
		_wasCall = false;
	}

	// Finds a variable: a local of this function, a global, or (inside a function) a global declared further down
	void LocateName( PicassoFxToken token )
	{
		_targetName = token;
		var local = _code.FindLocal( token.Value );
		if ( local >= 0 )
		{
			_target = IsLocal;
			_targetArg = local;
			return;
		}

		var global = _code.FindGlobal( token.Value );
		if ( global >= 0 )
		{
			_target = IsGlobal;
			_targetArg = global;
			return;
		}

		if ( _inFunction )
		{
			_target = IsPending;
			return;
		}

		Fail( token, Unknown( token.Value ) );
	}

	string Unknown( string name ) => $"'{name}' isn't declared" + Suggest( name, Candidates() );

	List<string> Candidates()
	{
		var names = _code.NamesInScope();
		names.AddRange( _library.Inputs.Keys );
		names.AddRange( _library.Namespaces );
		foreach ( var function in _library.Functions.Keys )
		{
			if ( function.IndexOf( '.' ) < 0 ) names.Add( function );
		}

		return names;
	}

	// Math.Sin( x ), Color.Red, Joint.Head, Shapes.Heart, ...
	void Library( PicassoFxToken space )
	{
		Next();
		var member = ExpectName( $"a name after '{space.Value}.'" );
		if ( !Ok ) return;
		var full = space.Value + "." + member.Value;

		if ( _library.Functions.ContainsKey( full ) )
		{
			var id = _library.Functions[full];
			// Stock shapes (Shapes.Heart) take no ( ); ids past them (Key.Held, Face.Set, Shapes.Slash) are calls
			var stock = id >= PicassoFxLibrary.StockShape && id < PicassoFxLibrary.StockShape + _library.StockNames.Count;
			var count = stock ? 0 : Arguments();
			if ( !CheckCount( member, id, count ) ) return;
			_code.Emit( PicassoFxOps.Native, id, count, member.Line );
			_wasCall = !stock;
			return;
		}

		if ( _library.Numbers.ContainsKey( full ) )
		{
			Emit( PicassoFxOps.Number, _code.Number( _library.Numbers[full] ), 0 );
			return;
		}

		if ( _library.Colours.ContainsKey( full ) )
		{
			var c = _library.Colours[full];
			Emit( PicassoFxOps.Colour, _code.Quad( c.r, c.g, c.b, c.a ), 0 );
			return;
		}

		if ( _library.Vectors.ContainsKey( full ) )
		{
			var v = _library.Vectors[full];
			Emit( PicassoFxOps.Vector, _code.Quad( v.x, v.y, v.z, 0 ), 0 );
			return;
		}

		if ( _library.ChoiceKinds.ContainsKey( full ) )
		{
			Emit( PicassoFxOps.Choice, _library.ChoiceValues[full], _library.ChoiceKinds[full] );
			return;
		}

		Fail( member, $"'{full}' doesn't exist" + Suggest( member.Value, _library.MembersOf( space.Value ) ) );
	}

	/// <summary>": did you mean 'X'?" for the closest name within two edits, else "".</summary>
	public static string Suggest( string name, IEnumerable<string> candidates )
	{
		var best = "";
		var bestDistance = 3;
		foreach ( var candidate in candidates )
		{
			if ( candidate.StartsWith( "(" ) ) continue;
			var distance = Distance( name.ToLowerInvariant(), candidate.ToLowerInvariant() );
			if ( distance < bestDistance )
			{
				best = candidate;
				bestDistance = distance;
			}
		}

		return best == "" ? "" : $": did you mean '{best}'?";
	}

	static int Distance( string a, string b )
	{
		if ( Math.Abs( a.Length - b.Length ) > 2 ) return 3;
		var previous = new int[b.Length + 1];
		var current = new int[b.Length + 1];
		for ( int j = 0; j <= b.Length; j++ ) previous[j] = j;
		for ( int i = 1; i <= a.Length; i++ )
		{
			current[0] = i;
			for ( int j = 1; j <= b.Length; j++ )
			{
				var cost = a[i - 1] == b[j - 1] ? 0 : 1;
				current[j] = Math.Min( Math.Min( current[j - 1] + 1, previous[j] + 1 ), previous[j - 1] + cost );
			}

			var swap = previous;
			previous = current;
			current = swap;
		}

		return previous[b.Length];
	}
}
