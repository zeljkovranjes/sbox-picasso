/// <summary>
/// Reads appearance code (as <see cref="PicassoAppearanceWriter"/> writes it, or as you edit it) into an appearance.
/// The code is C#-style but declarative: nothing runs. It is split into tokens by the effects language's own
/// <see cref="PicassoFxLexer"/> (comments, texts, numbers), and only these statements are read:
/// <code>
/// Outfit.Name( "Night runner" );  Outfit.Character( "models/citizen/citizen.vmdl" );  Outfit.Created( "638…" );
/// Look.Skin( "skin02" );  Look.BodyGroup( "head", 1 );  Look.Morph( "brow_raise", 0.4 );
/// Look.Colour( "face", Finish.Gold, 0.12, 0.8 );                 // part, finish, hue, tint
/// var hat = Wear( "models/citizen_clothes/hat/beanie/beanie.clothing" );
/// hat.Move( 0.5, 0, -1 );  hat.Turn( 0, 15, 0 );  hat.Size( 1.1 );
/// hat.Colour( Finish.Clay, "#e11103", 1 );  hat.Part( "beanie_trim", Finish.Chrome, 0.1, 0.5 );
/// Paint.Model( "models/citizen/citizen.vmdl" );  Paint.Picture( "skin", new[] { "iVBOR…", "…" } );
/// Effects.Wear( "Halo" );  Effects.Code( "Glow", "Effect.Name = \"Glow\";\n" + "…" );
/// Weapon( "weapons/pistol/w_pistol.vmdl" ).Skin( "Gold rush" );  Weapon( "…" ).Code( "Skin.Finish = \"Gold\";" );
/// </code>
/// A hue may be a colour (<c>"#rrggbb"</c>, <c>Color.Parse( … )</c>, <c>new Color( r, g, b )</c>): its hue is taken.
/// Anything else (loops, functions, other names) is a mistake, as is a name the catalog doesn't know: every mistake
/// is reported with its line and column, and reading goes on at the next statement.
/// </summary>
public sealed class PicassoAppearanceReader
{
	/// <summary>The most code read: the outfit share's cap.</summary>
	public const int MostLength = 96 * 1024;
	/// <summary>The most mistakes reported.</summary>
	public const int MostErrors = 20;

	// Words a cosmetic's variable can't be: the code's own names and C#'s keywords
	const string Reserved = " Outfit Look Paint Effects Weapon Wear Finish Color var new true false null if else for foreach while do return void int float double bool string class in is as switch case break continue default this base using static public private protected internal object char long byte short decimal event fixed lock out ref params const operator sizeof typeof checked unchecked goto try catch finally throw namespace struct enum interface delegate uint ulong ushort sbyte unsafe virtual override abstract sealed readonly volatile extern implicit explicit stackalloc ";

	PicassoFxLexer _lexer = new PicassoFxLexer();
	List<PicassoFxToken> _tokens;
	int _at;
	PicassoAppearanceCatalog _catalog;
	PicassoAppearanceResult _result;
	Dictionary<string, PicassoCosmetic> _cosmetics;
	// The colour the last .Colour / .Part / Look.Colour set, which a .Motion after it moves
	PicassoPaint _lastPaint;

	/// <summary>Reads <paramref name="code"/>, checking names against <paramref name="catalog"/> (null: a default one).</summary>
	public PicassoAppearanceResult Read( string code, PicassoAppearanceCatalog catalog )
	{
		_result = new PicassoAppearanceResult();
		_catalog = catalog ?? new PicassoAppearanceCatalog();
		_cosmetics = new Dictionary<string, PicassoCosmetic>();
		code = code ?? "";
		if ( code.Length > MostLength )
		{
			Error( 1, 1, $"Appearance code is at most {MostLength / 1024} KB ({MostLength} characters); this is {code.Length}" );
			return Done();
		}

		if ( !_lexer.Read( code ) )
		{
			var error = _lexer.Error;
			Error( error.Line, error.Column, error.Message );
			return Done();
		}

		_tokens = _lexer.Tokens;
		_at = 0;
		while ( Peek().Kind != PicassoFxToken.End && _result.Errors.Count < MostErrors )
		{
			try
			{
				Statement();
			}
			catch ( Exception )
			{
				SkipStatement();
			}
		}

		return Done();
	}

	PicassoAppearanceResult Done()
	{
		var result = _result;
		_result = null;
		_tokens = null;
		_cosmetics = null;
		return result;
	}

	// ---- Statements

	void Statement()
	{
		_lastPaint = null;
		var first = Next();
		if ( first.Kind != PicassoFxToken.Name ) Fail( first, "A statement starts with Look, Wear, a cosmetic's name, Paint, Effects, Weapon or Outfit" );

		var name = first.Value;
		if ( name == "var" )
		{
			var variable = Next();
			if ( variable.Kind != PicassoFxToken.Name || IsReserved( variable.Value ) ) Fail( variable, "Name the cosmetic: var hat = Wear( \"…\" );" );
			if ( _cosmetics.ContainsKey( variable.Value ) ) Fail( variable, $"'{variable.Value}' is already a cosmetic: pick another name" );
			Expect( "=" );
			var wear = Next();
			if ( !wear.Is( "Wear" ) ) Fail( wear, "A var here is a cosmetic: var hat = Wear( \"…\" );" );
			var cosmetic = Wear( wear, Arguments() );
			_cosmetics[variable.Value] = cosmetic;
			CosmeticCalls( cosmetic, false );
		}
		else if ( name == "Wear" ) CosmeticCalls( Wear( first, Arguments() ), false );
		else if ( _cosmetics.ContainsKey( name ) ) CosmeticCalls( _cosmetics[name], true );
		else if ( name == "Weapon" ) WeaponCalls( first, Arguments() );
		else if ( name == "Outfit" || name == "Look" || name == "Paint" || name == "Effects" )
		{
			Expect( "." );
			var member = Next();
			if ( member.Kind != PicassoFxToken.Name ) Fail( member, $"Expected a name after {name}." );
			var args = Arguments();
			if ( name == "Outfit" ) Outfit( member, args );
			else if ( name == "Look" )
			{
				Look( member, args );
				if ( _lastPaint is not null ) PaintMotions();
			}
			else if ( name == "Paint" ) Paint( member, args );
			else Effects( member, args );
		}
		else if ( IsReserved( name ) ) Fail( first, $"'{name}' isn't read in appearance code: it only describes a look, nothing runs" );
		else Fail( first, $"Nothing called '{name}': declare a cosmetic first (var {name} = Wear( \"…\" );)" );

		Expect( ";" );
	}

	void Outfit( PicassoFxToken member, List<PicassoAppearanceValue> args )
	{
		var outfit = _result.Appearance.Outfit;
		switch ( member.Value )
		{
			case "Name":
				Count( member, args, 1, "Outfit.Name( name )" );
				outfit.Name = Text( args, 0 );
				return;
			case "Character":
				Count( member, args, 1, "Outfit.Character( model )" );
				outfit.Model = Text( args, 0 );
				return;
			case "Created":
				Count( member, args, 1, "Outfit.Created( \"ticks\" )" );
				outfit.Created = Ticks( args[0] );
				return;
		}

		Fail( member, $"Outfit has no '{member.Value}': Name, Character or Created" );
	}

	void Look( PicassoFxToken member, List<PicassoAppearanceValue> args )
	{
		var look = _result.Appearance.Outfit.Look;
		// A look for another character isn't worn here, so its names aren't this character's to check
		var model = _result.Appearance.Outfit.Model;
		var mine = _catalog.Character is null || model == "" || model == _catalog.Character;
		switch ( member.Value )
		{
			case "Skin":
			{
				Count( member, args, 1, "Look.Skin( skin )" );
				var skin = Text( args, 0 );
				if ( mine && skin != "" && !PicassoAppearanceCatalog.Allows( _catalog.Skins, skin ) ) Fail( args[0], $"This character has no skin called \"{skin}\"" );
				look.Skin = skin;
				return;
			}
			case "BodyGroup":
			{
				Count( member, args, 2, "Look.BodyGroup( group, choice )" );
				var group = Text( args, 0 );
				if ( mine && !PicassoAppearanceCatalog.Allows( _catalog.BodyGroups, group ) ) Fail( args[0], $"This character has no body group called \"{group}\"" );
				var choice = Whole( args, 1 );
				var choices = mine ? _catalog.ChoicesOf( group ) : -1;
				if ( choices >= 0 && choice >= choices ) Fail( args[1], $"Body group \"{group}\" has choices 0 to {choices - 1}" );
				look.SetBodyGroup( group, choice );
				return;
			}
			case "Morph":
			{
				Count( member, args, 2, "Look.Morph( morph, weight )" );
				var morph = Text( args, 0 );
				if ( mine && !PicassoAppearanceCatalog.Allows( _catalog.Morphs, morph ) ) Fail( args[0], $"This character's face has no morph called \"{morph}\"" );
				look.SetMorph( morph, Fraction( args, 1, "A morph's weight" ) );
				return;
			}
			case "Colour":
			case "Color":
			{
				Count( member, args, 4, "Look.Colour( part, finish, hue, tint )" );
				var part = Text( args, 0 );
				if ( part == "" || !PicassoAppearanceCatalog.Allows( _catalog.LookParts, part ) ) Fail( args[0], $"No piece called \"{part}\": {string.Join( ", ", _catalog.LookParts )}" );
				SetPaint( look.Paint( part ), args, 1 );
				return;
			}
		}

		Fail( member, $"Look has no '{member.Value}': Skin, BodyGroup, Morph or Colour" );
	}

	PicassoCosmetic Wear( PicassoFxToken at, List<PicassoAppearanceValue> args )
	{
		Count( at, args, 1, "Wear( item )" );
		var item = Text( args, 0 );
		if ( item == "" || !PicassoAppearanceCatalog.Allows( _catalog.Items, item ) ) Fail( args[0], $"No cosmetic \"{item}\" to wear" );
		var worn = _result.Appearance.Outfit.Cosmetics;
		if ( _catalog.MostCosmetics > 0 && worn.Count >= _catalog.MostCosmetics ) Fail( at, $"At most {_catalog.MostCosmetics} cosmetics are worn at once" );

		var cosmetic = new PicassoCosmetic();
		cosmetic.Item = item;
		worn.Add( cosmetic );
		return cosmetic;
	}

	// .Move( … ).Turn( … ) … after a cosmetic; one at least when it stands alone
	void CosmeticCalls( PicassoCosmetic cosmetic, bool needsOne )
	{
		var calls = 0;
		while ( Peek().Is( "." ) )
		{
			Next();
			var member = Next();
			if ( member.Kind != PicassoFxToken.Name ) Fail( member, "Expected Move, Turn, Size, Colour, Part or Motion" );
			var args = Arguments();
			if ( member.Is( "Motion" ) ) Motion( member, args );
			else
			{
				_lastPaint = null;
				CosmeticCall( cosmetic, member, args );
			}
			calls++;
		}

		if ( needsOne && calls == 0 ) Fail( Peek(), "Say what to do with it: .Move, .Turn, .Size, .Colour or .Part" );
	}

	void CosmeticCall( PicassoCosmetic cosmetic, PicassoFxToken member, List<PicassoAppearanceValue> args )
	{
		switch ( member.Value )
		{
			case "Move":
				Count( member, args, 3, ".Move( forward, left, up )" );
				cosmetic.Forward = Float( args, 0 );
				cosmetic.Left = Float( args, 1 );
				cosmetic.Up = Float( args, 2 );
				return;
			case "Turn":
				Count( member, args, 3, ".Turn( pitch, yaw, roll )" );
				cosmetic.Pitch = Float( args, 0 );
				cosmetic.Yaw = Float( args, 1 );
				cosmetic.Roll = Float( args, 2 );
				return;
			case "Size":
			{
				Count( member, args, 1, ".Size( scale )" );
				var scale = Float( args, 0 );
				if ( scale <= 0f ) Fail( args[0], "A size is more than 0 (1 is the size it was made)" );
				cosmetic.Scale = scale;
				return;
			}
			case "Colour":
			case "Color":
				Count( member, args, 3, ".Colour( finish, hue, tint )" );
				SetPaint( cosmetic.Paint, args, 0 );
				return;
			case "Part":
			{
				Count( member, args, 4, ".Part( material, finish, hue, tint )" );
				var material = Text( args, 0 );
				if ( material == "" ) Fail( args[0], "Name the part: the material's name" );
				var part = cosmetic.FindPart( material );
				if ( part is null )
				{
					part = new PicassoPaint();
					part.Part = material;
					cosmetic.Parts.Add( part );
				}

				SetPaint( part, args, 1 );
				return;
			}
		}

		Fail( member, $"A cosmetic has no '{member.Value}': Move, Turn, Size, Colour or Part" );
	}

	void Paint( PicassoFxToken member, List<PicassoAppearanceValue> args )
	{
		var appearance = _result.Appearance;
		switch ( member.Value )
		{
			case "Model":
				Count( member, args, 1, "Paint.Model( model )" );
				appearance.PaintModel = Text( args, 0 );
				return;
			case "Picture":
			{
				Count( member, args, 2, "Paint.Picture( layer, new[] { \"base64\", … } )" );
				var picture = new PicassoAppearancePicture();
				picture.Key = Text( args, 0 );
				picture.Png = Joined( args[1] );
				appearance.Pictures.Add( picture );
				return;
			}
		}

		Fail( member, $"Paint has no '{member.Value}': Model or Picture" );
	}

	void Effects( PicassoFxToken member, List<PicassoAppearanceValue> args )
	{
		var effects = _result.Appearance.Effects;
		var share = new PicassoEffectShare();
		switch ( member.Value )
		{
			case "Wear":
			{
				Count( member, args, 1, "Effects.Wear( name )" );
				var name = Text( args, 0 );
				var mine = _catalog.Effect( name );
				if ( mine is null ) Fail( args[0], $"None of your effects is called \"{name}\"" );
				share.Name = mine.Name;
				share.Source = mine.Source;
				break;
			}
			case "Code":
				Count( member, args, 2, "Effects.Code( name, script )" );
				share.Name = Text( args, 0 );
				share.Source = Text( args, 1 );
				if ( share.Source.Length > PicassoFxCompiler.MaxSourceLength ) Fail( args[1], $"An effect's script is at most {PicassoFxCompiler.MaxSourceLength} characters" );
				break;
			default:
				Fail( member, $"Effects has no '{member.Value}': Wear or Code" );
				break;
		}

		if ( effects.Count >= PicassoEffectLibrary.MaxWorn ) Fail( member, $"At most {PicassoEffectLibrary.MaxWorn} effects are worn at once" );
		effects.Add( share );
	}

	void WeaponCalls( PicassoFxToken at, List<PicassoAppearanceValue> args )
	{
		Count( at, args, 1, "Weapon( weapon )" );
		var weapon = new PicassoAppearanceWeapon();
		weapon.Weapon = Text( args, 0 );
		if ( weapon.Weapon == "" || !PicassoAppearanceCatalog.Allows( _catalog.Weapons, weapon.Weapon ) ) Fail( args[0], $"No weapon \"{weapon.Weapon}\"" );

		var calls = 0;
		while ( Peek().Is( "." ) )
		{
			Next();
			var member = Next();
			var callArgs = Arguments();
			if ( member.Is( "Skin" ) )
			{
				Count( member, callArgs, 1, ".Skin( name )" );
				weapon.Skin = Text( callArgs, 0 );
				if ( !_catalog.HasWeaponSkin( weapon.Weapon, weapon.Skin ) ) Fail( callArgs[0], $"You have no skin called \"{weapon.Skin}\" for this weapon" );
			}
			else if ( member.Is( "Code" ) )
			{
				Count( member, callArgs, 1, ".Code( skin )" );
				weapon.Source = Text( callArgs, 0 );
			}
			else Fail( member, "A weapon takes .Skin( name ) or .Code( skin )" );
			calls++;
		}

		if ( calls == 0 ) Fail( Peek(), "Give the weapon a skin: .Skin( name ) or .Code( skin )" );
		_result.Appearance.Weapons.Add( weapon );
	}

	// finish, hue, tint from args[first]
	void SetPaint( PicassoPaint paint, List<PicassoAppearanceValue> args, int first )
	{
		paint.Finish = FinishOf( args[first] );
		paint.Hue = Hue( args[first + 1] );
		paint.Tint = Fraction( args, first + 2, "A tint" );
		_lastPaint = paint;
	}

	// .Motion( … ) after Look.Colour( … )
	void PaintMotions()
	{
		while ( Peek().Is( "." ) )
		{
			Next();
			var member = Next();
			if ( !member.Is( "Motion" ) ) Fail( member, "A colour takes .Motion( motion, speed, palette )" );
			Motion( member, Arguments() );
		}
	}

	// .Motion( motion[, speed[, palette]] ): moves the colour just set
	void Motion( PicassoFxToken member, List<PicassoAppearanceValue> args )
	{
		if ( _lastPaint is null ) Fail( member, "A .Motion follows .Colour( … ) or .Part( … ), and moves that colour" );
		if ( args.Count < 1 || args.Count > 3 ) Fail( member, "Takes 1 to 3 values: .Motion( motion, speed, palette )" );

		var motion = Text( args, 0 );
		if ( motion != "" && !PicassoAppearanceCatalog.Allows( _catalog.Motions, motion ) ) Fail( args[0], $"No motion called \"{motion}\": {string.Join( ", ", _catalog.Motions )}" );

		var speed = 1f;
		if ( args.Count > 1 )
		{
			speed = Float( args, 1 );
			if ( speed < 0f || speed > PicassoSkinAnimator.MaxSpeed ) Fail( args[1], $"A motion's speed goes from 0 to {PicassoSkinAnimator.MaxSpeed} (1 is its own pace)" );
		}

		var palette = args.Count > 2 ? Text( args, 2 ) : "";
		var colours = 0;
		foreach ( var colour in palette.Split( ' ' ) )
		{
			if ( colour == "" ) continue;
			if ( PicassoFxColourLiterals.ParseHex( colour ) is null ) Fail( args[2], $"A palette is colours \"#rrggbb\" with spaces between; \"{colour}\" isn't one" );
			colours++;
		}

		if ( colours > 8 ) Fail( args[2], "A palette has at most 8 colours" );
		_lastPaint.Motion = motion;
		_lastPaint.Speed = speed;
		_lastPaint.Palette = palette;
	}

	// ---- Arguments

	List<PicassoAppearanceValue> Arguments()
	{
		Expect( "(" );
		var args = new List<PicassoAppearanceValue>();
		if ( Peek().Is( ")" ) )
		{
			Next();
			return args;
		}

		while ( true )
		{
			args.Add( Value() );
			var next = Next();
			if ( next.Is( ")" ) ) return args;
			if ( !next.Is( "," ) ) Fail( next, "Expected , or )" );
		}
	}

	PicassoAppearanceValue Value()
	{
		var token = Next();
		var value = new PicassoAppearanceValue();
		value.Line = token.Line;
		value.Column = token.Column;

		if ( token.Kind == PicassoFxToken.Text )
		{
			value.Kind = PicassoAppearanceValue.KindText;
			var text = new System.Text.StringBuilder();
			text.Append( token.Value );
			while ( Peek().Is( "+" ) )
			{
				Next();
				var piece = Next();
				if ( piece.Kind != PicassoFxToken.Text ) Fail( piece, "Only texts are joined with +" );
				text.Append( piece.Value );
			}

			value.Text = text.ToString();
			return value;
		}

		if ( token.Kind == PicassoFxToken.Number || token.Is( "-" ) )
		{
			var negative = token.Is( "-" );
			var number = negative ? Next() : token;
			if ( number.Kind != PicassoFxToken.Number ) Fail( number, "Expected a number after -" );
			value.Kind = PicassoAppearanceValue.KindNumber;
			value.Number = negative ? -number.Amount : number.Amount;
			return value;
		}

		if ( token.Is( "Finish" ) )
		{
			Expect( "." );
			var name = Next();
			if ( name.Kind != PicassoFxToken.Name ) Fail( name, "Expected a finish's name after Finish." );
			value.Kind = PicassoAppearanceValue.KindFinish;
			value.Text = FinishNamed( name );
			return value;
		}

		if ( token.Is( "Color" ) )
		{
			value.Kind = PicassoAppearanceValue.KindColour;
			if ( Peek().Is( "." ) )
			{
				Next();
				var parse = Next();
				if ( !parse.Is( "Parse" ) ) Fail( parse, "A colour is written Color.Parse( \"#rrggbb\" ) or new Color( r, g, b )" );
				var args = Arguments();
				if ( args.Count != 1 || args[0].Kind != PicassoAppearanceValue.KindText ) Fail( parse, "Color.Parse( \"#rrggbb\" )" );
				Hex( value, args[0] );
				return value;
			}

			Channels( value, token, Arguments() );
			return value;
		}

		if ( token.Is( "new" ) )
		{
			var next = Next();
			if ( next.Is( "Color" ) )
			{
				value.Kind = PicassoAppearanceValue.KindColour;
				Channels( value, next, Arguments() );
				return value;
			}

			if ( !next.Is( "[" ) ) Fail( next, "Expected new[] { … } or new Color( r, g, b )" );
			Expect( "]" );
			Expect( "{" );
			value.Kind = PicassoAppearanceValue.KindList;
			while ( !Peek().Is( "}" ) )
			{
				value.Items.Add( Value() );
				if ( Peek().Is( "," ) ) Next();
				else if ( !Peek().Is( "}" ) ) Fail( Peek(), "Expected , or }" );
			}

			Next();
			return value;
		}

		Fail( token, "Expected a text, a number, Finish.…, a colour or new[] { … }" );
		return value;
	}

	void Channels( PicassoAppearanceValue value, PicassoFxToken at, List<PicassoAppearanceValue> args )
	{
		if ( args.Count < 3 || args.Count > 4 ) Fail( at, "A colour is new Color( red, green, blue ), each 0 to 1" );
		for ( int i = 0; i < args.Count; i++ )
			if ( args[i].Kind != PicassoAppearanceValue.KindNumber || args[i].Number < 0 || args[i].Number > 1 ) Fail( args[i], "A colour's channels are numbers from 0 to 1" );
		value.Red = args[0].Number;
		value.Green = args[1].Number;
		value.Blue = args[2].Number;
	}

	void Hex( PicassoAppearanceValue value, PicassoAppearanceValue text )
	{
		var rgb = PicassoFxColourLiterals.ParseHex( text.Text );
		if ( rgb is null ) Fail( text, "A colour is written \"#rrggbb\"" );
		value.Kind = PicassoAppearanceValue.KindColour;
		value.Red = rgb[0];
		value.Green = rgb[1];
		value.Blue = rgb[2];
	}

	string Text( List<PicassoAppearanceValue> args, int index )
	{
		var value = args[index];
		if ( value.Kind != PicassoAppearanceValue.KindText ) Fail( value, "Expected a text in quotes" );
		return value.Text;
	}

	// A text, or a list of texts, joined
	string Joined( PicassoAppearanceValue value )
	{
		if ( value.Kind == PicassoAppearanceValue.KindText ) return value.Text;
		if ( value.Kind != PicassoAppearanceValue.KindList ) Fail( value, "Expected new[] { \"…\", … }" );
		var text = new System.Text.StringBuilder();
		foreach ( var item in value.Items )
		{
			if ( item.Kind != PicassoAppearanceValue.KindText ) Fail( item, "A picture is written as texts" );
			text.Append( item.Text );
		}

		return text.ToString();
	}

	float Float( List<PicassoAppearanceValue> args, int index )
	{
		var value = args[index];
		if ( value.Kind != PicassoAppearanceValue.KindNumber ) Fail( value, "Expected a number" );
		if ( value.Number > 1e9 || value.Number < -1e9 ) Fail( value, "That number is too big" );
		return (float)value.Number;
	}

	float Fraction( List<PicassoAppearanceValue> args, int index, string what )
	{
		var number = Float( args, index );
		if ( number < 0f || number > 1f ) Fail( args[index], what + " goes from 0 to 1" );
		return number;
	}

	int Whole( List<PicassoAppearanceValue> args, int index )
	{
		var value = args[index];
		if ( value.Kind != PicassoAppearanceValue.KindNumber || value.Number != Math.Floor( value.Number ) || value.Number < 0 || value.Number > 1000000 ) Fail( value, "Expected a whole number, 0 or more" );
		return (int)value.Number;
	}

	// A hue, 0 to 1: a number, or a colour's
	float Hue( PicassoAppearanceValue value )
	{
		if ( value.Kind == PicassoAppearanceValue.KindText && value.Text.StartsWith( "#" ) ) Hex( value, value );
		if ( value.Kind == PicassoAppearanceValue.KindColour ) return HueOf( value.Red, value.Green, value.Blue );
		if ( value.Kind != PicassoAppearanceValue.KindNumber ) Fail( value, "A hue is a number from 0 to 1, or a colour (\"#rrggbb\")" );
		if ( value.Number < 0 || value.Number > 1 ) Fail( value, "A hue goes from 0 to 1 round the colour wheel" );
		return (float)value.Number;
	}

	static float HueOf( double red, double green, double blue )
	{
		var most = Math.Max( red, Math.Max( green, blue ) );
		var least = Math.Min( red, Math.Min( green, blue ) );
		var range = most - least;
		if ( range <= 0 ) return 0f;

		double hue;
		if ( most == red ) hue = (green - blue) / range;
		else if ( most == green ) hue = 2 + (blue - red) / range;
		else hue = 4 + (red - green) / range;
		hue /= 6;
		if ( hue < 0 ) hue += 1;
		return (float)hue;
	}

	string FinishOf( PicassoAppearanceValue value )
	{
		if ( value.Kind == PicassoAppearanceValue.KindFinish ) return value.Text;
		if ( value.Kind != PicassoAppearanceValue.KindText ) Fail( value, "Expected a finish: Finish.Gold, Finish.None, …" );
		if ( value.Text != "" && !PicassoAppearanceCatalog.Allows( _catalog.Finishes, value.Text ) ) Fail( value, $"No finish called \"{value.Text}\"" );
		return value.Text;
	}

	// Finish.MatteBlack → "Matte black"
	string FinishNamed( PicassoFxToken name )
	{
		if ( name.Value == "None" ) return "";
		if ( _catalog.Finishes is null ) return name.Value;
		foreach ( var finish in _catalog.Finishes )
			if ( FinishIdentifier( finish ) == name.Value ) return finish;
		Fail( name, $"No finish Finish.{name.Value}: {FinishList()}" );
		return "";
	}

	string FinishList()
	{
		var names = new List<string> { "None" };
		foreach ( var finish in _catalog.Finishes ) names.Add( FinishIdentifier( finish ) );
		return string.Join( ", ", names );
	}

	long Ticks( PicassoAppearanceValue value )
	{
		if ( value.Kind != PicassoAppearanceValue.KindText || value.Text == "" || value.Text.Length > 18 ) Fail( value, "Created is the time kept, in ticks, as a text: \"638…\"" );
		long ticks = 0;
		foreach ( var c in value.Text )
		{
			if ( c < '0' || c > '9' ) Fail( value, "Created is a whole number of ticks, as a text" );
			ticks = ticks * 10 + (c - '0');
		}

		return ticks;
	}

	// ---- Tokens and mistakes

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

	void Count( PicassoFxToken at, List<PicassoAppearanceValue> args, int count, string signature )
	{
		if ( args.Count != count ) Fail( at, $"Takes {count} value{(count == 1 ? "" : "s")}: {signature}" );
	}

	// Past the statement that went wrong: after its ;, or at the end
	void SkipStatement()
	{
		var depth = 0;
		while ( Peek().Kind != PicassoFxToken.End )
		{
			var token = Next();
			if ( token.Is( "(" ) || token.Is( "{" ) || token.Is( "[" ) ) depth++;
			else if ( token.Is( ")" ) || token.Is( "}" ) || token.Is( "]" ) ) depth = Math.Max( 0, depth - 1 );
			else if ( token.Is( ";" ) && depth == 0 ) return;
		}
	}

	void Fail( PicassoFxToken token, string message )
	{
		Error( token.Line, token.Column, message );
		throw new Exception( message );
	}

	void Fail( PicassoAppearanceValue value, string message )
	{
		Error( value.Line, value.Column, message );
		throw new Exception( message );
	}

	void Error( int line, int column, string message )
	{
		var error = new PicassoFxError();
		error.Line = line;
		error.Column = column;
		error.Message = message;
		_result.Errors.Add( error );
	}

	// ---- Names

	/// <summary>Whether <paramref name="name"/> can't name a cosmetic: one of the code's own names or a C# keyword.</summary>
	public static bool IsReserved( string name ) => Reserved.Contains( " " + name + " " );

	/// <summary>A finish's name as written after <c>Finish.</c>: "Matte black" → "MatteBlack"; "" when it has no letters.</summary>
	public static string FinishIdentifier( string name )
	{
		var written = new System.Text.StringBuilder();
		var upper = true;
		foreach ( var c in name )
		{
			var letter = (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z');
			var digit = c >= '0' && c <= '9';
			if ( !letter && !digit )
			{
				upper = true;
				continue;
			}

			if ( written.Length == 0 && digit ) written.Append( '_' );
			written.Append( upper ? char.ToUpperInvariant( c ) : c );
			upper = false;
		}

		return written.ToString();
	}
}
