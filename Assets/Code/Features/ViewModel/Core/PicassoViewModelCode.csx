/// <summary>
/// View model code: a view model look (<see cref="PicassoViewModelLook"/>) as C#-style statements, read and written
/// the same way every time, numbers culture-free (read back exactly). Declarative: nothing runs.
/// <code>
/// ViewModel.Fov = 68;                                   // degrees; 0 keeps each weapon's own
/// ViewModel.Offset = new Vector3( 2, -1, -0.5 );        // inches: forward, left, up
/// ViewModel.Tilt = new Angles( 0, 0, 5 );               // degrees: pitch, yaw, roll
/// ViewModel.Scale = 0.9;  ViewModel.Bob = 0;  ViewModel.Sway = 0.5;  ViewModel.Lag = 0.3;
/// ViewModel.HideArms = true;  ViewModel.Hide = false;  ViewModel.ModelArms = true;   // your model's arms, not the stock hands
/// ViewModel.Arms = "weapons/shared/first_person/v_first_person_arms_human.vmdl";   // the arms model the arms look is for
/// ViewModel.ArmsColor = Color.Parse( "#c08060" );  ViewModel.ArmsFinish = "Gold";
/// ViewModel.Effects.Add( "Ember hands" );               // one of your effects, on the arms
/// ViewModel.Effect( "Glow", "Effect.Name = \"Glow\";\n" + "…" );   // an effect brought along with its script
/// Weapon( "weapons/m4a1/w_m4a1.vmdl" ).ViewModel.Offset = new Vector3( 0, 1, 0 );   // that weapon's own
/// </code>
/// The appearance code reads the same statements through <see cref="Member"/>.
/// </summary>
public sealed class PicassoViewModelCode
{
	/// <summary>The most view model code read: a share's cap.</summary>
	public const int MostLength = 16000;
	const int MostPiece = 200;
	const int MostErrors = 20;

	PicassoFxLexer _lexer = new PicassoFxLexer();
	PicassoAppearanceNumbers _numbers = new PicassoAppearanceNumbers();
	PicassoFinishes _finishes = new PicassoFinishes();
	List<PicassoFxToken> _tokens;
	int _at;
	System.Text.StringBuilder _out;

	/// <summary>Where the last <see cref="Member"/> went wrong, and why (null when it didn't).</summary>
	public PicassoFxToken ErrorAt { get; private set; }
	public string ErrorMessage { get; private set; } = "";

	// ---- Reading

	/// <summary>Reads <paramref name="code"/>; every mistake is reported and reading goes on at the next statement.</summary>
	public PicassoViewModelResult Read( string code )
	{
		var result = new PicassoViewModelResult();
		Begin();
		code = code ?? "";
		if ( code.Length > MostLength )
		{
			Add( result, 1, 1, $"View model code is at most {MostLength} characters; this is {code.Length}" );
			return result;
		}
		if ( !_lexer.Read( code ) )
		{
			Add( result, _lexer.Error.Line, _lexer.Error.Column, _lexer.Error.Message );
			return result;
		}

		var tokens = _lexer.Tokens;
		var at = 0;
		while ( tokens[at].Kind != PicassoFxToken.End && result.Errors.Count < MostErrors )
		{
			var next = Statement( tokens, at, result.Look );
			if ( next < 0 )
			{
				Add( result, ErrorAt.Line, ErrorAt.Column, ErrorMessage );
				at = Skip( tokens, at );
				continue;
			}
			at = next;
		}
		result.Look.Settings.Clamp();
		foreach ( var weapon in result.Look.Weapons ) weapon.Settings.Clamp();
		return result;
	}

	// One statement from tokens[at] (ViewModel.… or Weapon( … ).ViewModel.…), through its ;: the index after, or -1
	int Statement( List<PicassoFxToken> tokens, int at, PicassoViewModelLook look )
	{
		var first = tokens[at];
		var weapon = "";
		var next = at + 1;
		if ( first.Is( "Weapon" ) )
		{
			if ( !tokens[next].Is( "(" ) ) return Wrong( tokens[next], "Weapon( \"…\" ).ViewModel.… = …;" );
			var key = tokens[next + 1];
			if ( key.Kind != PicassoFxToken.Text || key.Value == "" ) return Wrong( key, "Name the weapon: Weapon( \"weapons/…/w_….vmdl\" )" );
			if ( !tokens[next + 2].Is( ")" ) ) return Wrong( tokens[next + 2], "Expected )" );
			if ( !tokens[next + 3].Is( "." ) || !tokens[next + 4].Is( "ViewModel" ) ) return Wrong( tokens[next + 3], "Expected .ViewModel after Weapon( … )" );
			weapon = key.Value;
			next += 5;
		}
		else if ( !first.Is( "ViewModel" ) ) return Wrong( first, "A statement starts with ViewModel or Weapon( … ).ViewModel" );

		next = Member( tokens, next, look, weapon );
		if ( next < 0 ) return -1;
		if ( !tokens[next].Is( ";" ) ) return Wrong( tokens[next], "Expected ;" );
		return next + 1;
	}

	/// <summary>
	/// Reads one member from <paramref name="at"/> (the "." after ViewModel) up to, not including, its ";", into
	/// <paramref name="look"/> (weapon <paramref name="weapon"/>'s own settings when not ""). Returns the index of the
	/// token after it, or -1 with <see cref="ErrorAt"/> and <see cref="ErrorMessage"/> set.
	/// </summary>
	public int Member( List<PicassoFxToken> tokens, int at, PicassoViewModelLook look, string weapon )
	{
		ErrorAt = null;
		ErrorMessage = "";
		_tokens = tokens;
		_at = at;
		try
		{
			ReadMember( look, weapon ?? "" );
			return _at;
		}
		catch ( Exception )
		{
			return -1;
		}
		finally
		{
			_tokens = null;
		}
	}

	void ReadMember( PicassoViewModelLook look, string weapon )
	{
		Expect( "." );
		var member = Next();
		if ( member.Kind != PicassoFxToken.Name ) Fail( member, "Expected a name after ViewModel." );
		var name = member.Value;

		if ( weapon == "" && name == "Effects" )
		{
			Expect( "." );
			var add = Next();
			if ( !add.Is( "Add" ) ) Fail( add, "ViewModel.Effects.Add( \"name\" )" );
			Expect( "(" );
			var effect = Text();
			Expect( ")" );
			if ( effect == "" ) Fail( add, "Name the effect: one of yours" );
			if ( look.Effects.Count + look.Carried.Count >= PicassoViewModelLook.MostEffects ) Fail( add, $"At most {PicassoViewModelLook.MostEffects} effects on the arms" );
			if ( !look.Effects.Contains( effect ) ) look.Effects.Add( effect );
			return;
		}
		if ( weapon == "" && name == "Effect" )
		{
			Expect( "(" );
			var share = new PicassoEffectShare();
			share.Name = Text();
			Expect( "," );
			share.Source = Text();
			Expect( ")" );
			if ( share.Name == "" ) Fail( member, "Name the effect" );
			if ( share.Source.Length > PicassoFxCompiler.MaxSourceLength ) Fail( member, $"An effect's script is at most {PicassoFxCompiler.MaxSourceLength} characters" );
			if ( look.Effects.Count + look.Carried.Count >= PicassoViewModelLook.MostEffects ) Fail( member, $"At most {PicassoViewModelLook.MostEffects} effects on the arms" );
			look.Carried.Add( share );
			return;
		}

		Expect( "=" );
		if ( weapon == "" && name == "Arms" )
		{
			look.Arms.Model = Text();
			return;
		}
		if ( weapon == "" && name == "ModelArms" )
		{
			look.ModelArms = Bool();
			return;
		}
		if ( weapon == "" && (name == "ArmsColor" || name == "ArmsColour") )
		{
			look.Arms.Colour = Colour();
			return;
		}
		if ( weapon == "" && name == "ArmsFinish" )
		{
			var at = Peek();
			var finish = Text();
			if ( finish != "" && _finishes.Find( finish ) is null ) Fail( at, $"No finish called \"{finish}\": {FinishList()}" );
			look.Arms.Finish = finish;
			return;
		}

		PicassoViewModelSettings settings;
		if ( weapon == "" ) settings = look.Settings;
		else
		{
			var own = look.SetOwn( weapon, true );
			if ( own is null ) Fail( member, $"At most {PicassoViewModelLook.MostWeapons} weapons have their own view model" );
			// A weapon's own starts as the original, whatever the look's: it is written whole
			if ( !_started.Contains( weapon ) )
			{
				own.Settings = new PicassoViewModelSettings();
				_started.Add( weapon );
			}
			settings = own.Settings;
		}

		switch ( name )
		{
			case "Fov":
			{
				var at = Peek();
				var fov = Number();
				if ( fov != 0f && (fov < PicassoViewModelSettings.MinFov || fov > PicassoViewModelSettings.MaxFov) )
					Fail( at, $"A field of view goes from {PicassoViewModelSettings.MinFov} to {PicassoViewModelSettings.MaxFov} degrees (0 keeps the weapon's own)" );
				settings.Fov = fov;
				return;
			}
			case "Offset":
			{
				var values = Constructor( "Vector3", "new Vector3( forward, left, up )" );
				settings.Forward = values[0];
				settings.Left = values[1];
				settings.Up = values[2];
				return;
			}
			case "Tilt":
			{
				var values = Constructor( "Angles", "new Angles( pitch, yaw, roll )" );
				settings.Pitch = values[0];
				settings.Yaw = values[1];
				settings.Roll = values[2];
				return;
			}
			case "Scale":
			{
				var at = Peek();
				var scale = Number();
				if ( scale < PicassoViewModelSettings.MinScale || scale > PicassoViewModelSettings.MaxScale ) Fail( at, $"A scale goes from {PicassoViewModelSettings.MinScale} to {PicassoViewModelSettings.MaxScale} (1 is as made)" );
				settings.Scale = scale;
				return;
			}
			case "Bob":
				settings.Bob = Amount( "Bob", PicassoViewModelSettings.MostMotion );
				return;
			case "Sway":
				settings.Sway = Amount( "Sway", PicassoViewModelSettings.MostMotion );
				return;
			case "Lag":
				settings.Lag = Amount( "Lag", 1f );
				return;
			case "HideArms":
				settings.HideArms = Bool();
				return;
			case "Hide":
				settings.Hide = Bool();
				return;
		}

		Fail( member, weapon == ""
			? $"ViewModel has no '{name}': Fov, Offset, Tilt, Scale, Bob, Sway, Lag, HideArms, Hide, ModelArms, Arms, ArmsColor, ArmsFinish, Effects.Add, Effect"
			: $"A weapon's ViewModel has no '{name}': Fov, Offset, Tilt, Scale, Bob, Sway, Lag, HideArms or Hide" );
	}

	// Weapons whose own settings this read has started (each starts from the original once)
	List<string> _started = new List<string>();

	/// <summary>Starts a new read for <see cref="Member"/> calls (the appearance code calls it once per read).</summary>
	public void Begin() => _started.Clear();

	float Amount( string what, float most )
	{
		var at = Peek();
		var value = Number();
		if ( value < 0f || value > most ) Fail( at, $"{what} goes from 0 to {most}" );
		return value;
	}

	float[] Constructor( string type, string signature )
	{
		var first = Next();
		if ( !first.Is( "new" ) || !Peek().Is( type ) ) Fail( first, "Expected " + signature );
		Next();
		Expect( "(" );
		var values = new float[3];
		for ( int i = 0; i < 3; i++ )
		{
			if ( i > 0 ) Expect( "," );
			values[i] = Number();
		}
		Expect( ")" );
		var most = type == "Vector3" ? PicassoViewModelSettings.MostOffset : PicassoViewModelSettings.MostTilt;
		for ( int i = 0; i < 3; i++ )
			if ( values[i] < -most || values[i] > most ) Fail( first, $"Each value goes from {-most} to {most}" );
		return values;
	}

	float Number()
	{
		var token = Next();
		var negative = token.Is( "-" );
		var number = negative ? Next() : token;
		if ( number.Kind != PicassoFxToken.Number ) Fail( number, "Expected a number" );
		if ( number.Amount > 1e6 ) Fail( number, "That number is too big" );
		return (float)(negative ? -number.Amount : number.Amount);
	}

	bool Bool()
	{
		var token = Next();
		if ( token.Is( "true" ) ) return true;
		if ( token.Is( "false" ) ) return false;
		Fail( token, "Expected true or false" );
		return false;
	}

	// A text, or texts joined with +
	string Text()
	{
		var token = Next();
		if ( token.Kind != PicassoFxToken.Text ) Fail( token, "Expected a text in quotes" );
		var text = new System.Text.StringBuilder();
		text.Append( token.Value );
		while ( Peek().Is( "+" ) )
		{
			Next();
			var piece = Next();
			if ( piece.Kind != PicassoFxToken.Text ) Fail( piece, "Only texts are joined with +" );
			text.Append( piece.Value );
		}
		return text.ToString();
	}

	// "#rrggbb", Color.Parse( "#rrggbb" ), or "" for none
	string Colour()
	{
		var token = Peek();
		string hex;
		if ( token.Is( "Color" ) )
		{
			Next();
			Expect( "." );
			var parse = Next();
			if ( !parse.Is( "Parse" ) ) Fail( parse, "A colour is written Color.Parse( \"#rrggbb\" )" );
			Expect( "(" );
			hex = Text();
			Expect( ")" );
		}
		else hex = Text();
		if ( hex == "" ) return "";
		var rgb = PicassoFxColourLiterals.ParseHex( hex );
		if ( rgb is null ) Fail( token, "A colour is written \"#rrggbb\"" );
		return PicassoFxColourLiterals.Hex( rgb[0], rgb[1], rgb[2] );
	}

	string FinishList()
	{
		var names = new List<string>();
		foreach ( var finish in _finishes.All ) names.Add( finish.Name );
		return string.Join( ", ", names );
	}

	PicassoFxToken Peek() => _tokens[_at];

	PicassoFxToken Next()
	{
		var token = _tokens[_at];
		if ( token.Kind != PicassoFxToken.End ) _at++;
		return token;
	}

	void Expect( string symbol )
	{
		var token = Next();
		if ( !token.Is( symbol ) ) Fail( token, token.Kind == PicassoFxToken.End ? $"Expected {symbol} before the end" : $"Expected {symbol}" );
	}

	void Fail( PicassoFxToken token, string message )
	{
		ErrorAt = token;
		ErrorMessage = message;
		throw new Exception( message );
	}

	int Wrong( PicassoFxToken token, string message )
	{
		ErrorAt = token;
		ErrorMessage = message;
		return -1;
	}

	// Past the statement that went wrong: after its ;, or at the end
	static int Skip( List<PicassoFxToken> tokens, int at )
	{
		var depth = 0;
		while ( tokens[at].Kind != PicassoFxToken.End )
		{
			var token = tokens[at];
			at++;
			if ( token.Is( "(" ) || token.Is( "{" ) || token.Is( "[" ) ) depth++;
			else if ( token.Is( ")" ) || token.Is( "}" ) || token.Is( "]" ) ) depth = Math.Max( 0, depth - 1 );
			else if ( token.Is( ";" ) && depth == 0 ) return at;
		}
		return at;
	}

	static void Add( PicassoViewModelResult result, int line, int column, string message )
	{
		var error = new PicassoFxError();
		error.Line = line;
		error.Column = column;
		error.Message = message;
		result.Errors.Add( error );
	}

	// ---- Writing

	/// <summary><paramref name="look"/> as view model code: only what differs from the game's own; "" for the original.</summary>
	public string Write( PicassoViewModelLook look )
	{
		_out = new System.Text.StringBuilder();
		WriteSettings( "ViewModel", look.Settings, false );
		var arms = look.Arms;
		if ( arms.Changes() && arms.Model != "" ) Line( "ViewModel.Arms = " + Quoted( arms.Model ) + ";" );
		if ( look.ModelArms ) Line( "ViewModel.ModelArms = true;" );
		if ( arms.Colour != "" ) Line( "ViewModel.ArmsColor = Color.Parse( " + Quoted( arms.Colour ) + " );" );
		if ( arms.Finish != "" ) Line( "ViewModel.ArmsFinish = " + Quoted( arms.Finish ) + ";" );
		foreach ( var effect in look.Effects ) Line( "ViewModel.Effects.Add( " + Quoted( effect ) + " );" );
		foreach ( var carried in look.Carried ) Line( "ViewModel.Effect( " + Quoted( carried.Name ) + "," + Long( carried.Source ) + " );" );
		foreach ( var weapon in look.Weapons ) WriteSettings( "Weapon( " + Quoted( weapon.Key ) + " ).ViewModel", weapon.Settings, true );
		var text = _out.ToString();
		_out = null;
		return text;
	}

	// The settings that differ from the original; a weapon's own always says at least its scale, so it reads back
	void WriteSettings( string target, PicassoViewModelSettings s, bool always )
	{
		if ( s.Fov != 0f ) Line( target + ".Fov = " + Number( s.Fov ) + ";" );
		if ( s.Forward != 0f || s.Left != 0f || s.Up != 0f ) Line( target + ".Offset = new Vector3( " + Number( s.Forward ) + ", " + Number( s.Left ) + ", " + Number( s.Up ) + " );" );
		if ( s.Pitch != 0f || s.Yaw != 0f || s.Roll != 0f ) Line( target + ".Tilt = new Angles( " + Number( s.Pitch ) + ", " + Number( s.Yaw ) + ", " + Number( s.Roll ) + " );" );
		if ( s.Scale != 1f || (always && s.IsOriginal()) ) Line( target + ".Scale = " + Number( s.Scale ) + ";" );
		if ( s.Bob != 1f ) Line( target + ".Bob = " + Number( s.Bob ) + ";" );
		if ( s.Sway != 1f ) Line( target + ".Sway = " + Number( s.Sway ) + ";" );
		if ( s.Lag != 0f ) Line( target + ".Lag = " + Number( s.Lag ) + ";" );
		if ( s.HideArms ) Line( target + ".HideArms = true;" );
		if ( s.Hide ) Line( target + ".Hide = true;" );
	}

	// Whole numbers as written by hand ("60", not the shortest "6e1"); the rest so they read back exactly
	string Number( float value )
	{
		if ( value == MathF.Floor( value ) && MathF.Abs( value ) < 100000f ) return ((int)value).ToString();
		return _numbers.Write( value );
	}

	void Line( string text )
	{
		_out.Append( text );
		_out.Append( '\n' );
	}

	// A script on the lines below, a literal a line
	static string Long( string value )
	{
		if ( value.Length <= MostPiece && value.IndexOf( '\n' ) < 0 ) return " " + Quoted( value );
		var pieces = new System.Text.StringBuilder();
		var start = 0;
		while ( start < value.Length )
		{
			var end = value.IndexOf( '\n', start );
			end = end < 0 ? value.Length : end + 1;
			if ( end - start > MostPiece ) end = start + MostPiece;
			pieces.Append( pieces.Length == 0 ? "\n\t" : " +\n\t" );
			pieces.Append( Quoted( value.Substring( start, end - start ) ) );
			start = end;
		}
		return pieces.ToString();
	}

	/// <summary><paramref name="value"/> as a text literal (quotes, backslashes, new lines and tabs escaped).</summary>
	public static string Quoted( string value )
	{
		var quoted = new System.Text.StringBuilder();
		quoted.Append( '"' );
		foreach ( var c in value ?? "" )
		{
			if ( c == '\\' ) quoted.Append( "\\\\" );
			else if ( c == '"' ) quoted.Append( "\\\"" );
			else if ( c == '\n' ) quoted.Append( "\\n" );
			else if ( c == '\t' ) quoted.Append( "\\t" );
			else quoted.Append( c );
		}
		quoted.Append( '"' );
		return quoted.ToString();
	}
}
