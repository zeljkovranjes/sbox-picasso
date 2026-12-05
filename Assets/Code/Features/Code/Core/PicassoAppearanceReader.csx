/// <summary>
/// Reads appearance code (as <see cref="PicassoAppearanceWriter"/> writes it, or as you edit it) into an appearance.
/// The code is C#-style but declarative: nothing runs. It is split into tokens by the effects language's own
/// <see cref="PicassoFxLexer"/> (comments, texts, numbers), and only these statements are read:
/// <code>
/// Outfit.Name( "Night runner" );  Outfit.Character( "models/citizen/citizen.vmdl" );  Outfit.Created( "638…" );
/// Look.Skin( "skin02" );  Look.BodyGroup( "head", 1 );  Look.Morph( "brow_raise", 0.4 );
/// Look.Colour( "face", Finish.Gold, 0.12, 0.8 );                 // part, finish, hue, tint
/// Look.Body( "height", 0.5 );  Look.Eyes( "#3a6ea5", 1.1, 0.9 );  Look.EyeRight( "#6d8065" );  Look.EyeWhite( "#f2e3c4" );  Look.EyeGlow( "#ffd400", 0.6 );  Look.EyePattern( 42 );
/// Look.EyeIris( "#e0141c", "#9a0a10", 0.15, 1, 0.15 );  Look.EyeLimbal( "#1a0000", 0.07 );  Look.EyePupil( "slit", 1, "#000000" );
/// Look.EyeLayer( "tomoe", 3, 0.6, 0.13, "#0a0000" );  Look.EyeMotion( 30 );  Look.EyeSide( "right" );  Look.EyeAnim( "Rinnegan", 2, 1, "loop" );
/// var hat = Wear( "models/citizen_clothes/hat/beanie/beanie.clothing" );
/// hat.Move( 0.5, 0, -1 );  hat.Turn( 0, 15, 0 );  hat.Size( 1.1 );
/// hat.Colour( Finish.Clay, "#e11103", 1 );  hat.Part( "beanie_trim", Finish.Chrome, 0.1, 0.5 );
/// hat.Paint( "Body", Brush.Spray, Color.Parse( "#e11103" ), 0.5, 1907, "AbCdEf…" );  hat.Paint( "Body", Brush.Fill, Color.Parse( "#295fc4" ) );
/// Paint.Model( "models/citizen/citizen.vmdl" );  Paint.Layer( 2, "Shading", 0.5, false, true );   // id, name, opacity, hidden, locked
/// Paint.Picture( "skin", new[] { "iVBOR…", "…" } );
/// Effects.Wear( "Halo" );  Effects.Code( "Glow", "Effect.Name = \"Glow\";\n" + "…" );
/// Weapon( "weapons/pistol/w_pistol.vmdl" ).Skin( "Gold rush" );  Weapon( "…" ).Code( "Skin.Finish = \"Gold\";" );
/// Weapon( "…" ).Skin( "Painted" ).Paint( "Front", Brush.Spray, Color.Parse( "#e11103" ), 0.5, 1907, "AbCdEf…", "Metal", 0.8, 1 );
/// Weapon( "…" ).Original();  Weapon( "…" ).Skin( "Gold rush" ).Original();  hat.Original();  Character.Original();
/// Paint.Finish( "skin", new[] { … } );  Paint.Base( "skin", new[] { … } );  Paint.BaseFinish( "skin", new[] { … } );
/// Paint.Stroke( "skin", "chest", Brush.Spray, Color.Parse( "#e11103" ), 0.5, 1907, "AbCdEf…", "Glow", 1, 1, layer: 2 );
/// ViewModel.Fov = 68;  ViewModel.Offset = new Vector3( 1, 2, -1 );  Weapon( "…" ).ViewModel.Scale = 0.9;   // see PicassoViewModelCode
/// </code>
/// <c>.Original()</c> puts a thing back as made: a weapon with no skin in use (your skins kept), a named skin's code
/// emptied, a cosmetic's colours, parts and paint cleared, your character's look and body paint cleared.
/// A hue may be a colour (<c>"#rrggbb"</c>, <c>Color.Parse( … )</c>, <c>new Color( r, g, b )</c>): its hue is taken.
/// Anything else (loops, functions, other names) is a mistake, as is a name the catalog doesn't know: every mistake
/// is reported with its line and column, and reading goes on at the next statement. Paint.Layer lines list your paint's
/// layers bottom first; a stroke without <c>layer:</c>, or naming a layer not listed, is on the bottom one, and code
/// without Paint.Layer lines has its strokes on one layer, as paint made before layers.
/// </summary>
public sealed class PicassoAppearanceReader
{
	/// <summary>The most code read: the outfit share's cap.</summary>
	public const int MostLength = 96 * 1024;
	/// <summary>The most mistakes reported.</summary>
	public const int MostErrors = 20;

	// Words a cosmetic's variable can't be: the code's own names and C#'s keywords
	const string Reserved = " Outfit Look Paint Effects Weapon ViewModel Sticker Wear Avatar Character Finish Brush Color var new true false null if else for foreach while do return void int float double bool string class in is as switch case break continue default this base using static public private protected internal object char long byte short decimal event fixed lock out ref params const operator sizeof typeof checked unchecked goto try catch finally throw namespace struct enum interface delegate uint ulong ushort sbyte unsafe virtual override abstract sealed readonly volatile extern implicit explicit stackalloc ";

	PicassoFxLexer _lexer = new PicassoFxLexer();
	List<PicassoFxToken> _tokens;
	int _at;
	PicassoAppearanceCatalog _catalog;
	PicassoAppearanceResult _result;
	Dictionary<string, PicassoCosmetic> _cosmetics;
	// The colour the last .Colour / .Part / Look.Colour set, which a .Motion after it moves
	PicassoPaint _lastPaint;
	// Item brush strokes are kept as item code (the weapons' skin code), read and written by this
	PicassoItemSkinSource _itemCode = new PicassoItemSkinSource();
	// The cosmetics' brush strokes while reading: a painted cosmetic's PaintCode is PaintMark and the index of its look
	// here (with the length its code has), written as item code once, at the end (WritePaint). Reading and writing a
	// cosmetic's whole paint again for every stroke ran past Breen's instruction limit on a painted shirt
	const string PaintMark = "\u0001paint ";
	List<PicassoItemLook> _paintLooks = new List<PicassoItemLook>();
	List<int> _paintLengths = new List<int>();
	// The body proportions Look.Body names
	PicassoBodyDials _dials = new PicassoBodyDials();
	PicassoPaintTools _brushes = new PicassoPaintTools();
	// The view model's statements, read by its own code into one look, written back as its code
	PicassoViewModelCode _viewModelCode = new PicassoViewModelCode();
	PicassoViewModelLook _viewModel = new PicassoViewModelLook();
	// The named argument (layer: id) of the statement being read; only Paint.Stroke takes it
	PicassoAppearanceValue _named;
	// Which eye Look.Eye… lines are for after Look.EyeSide: false both (or the left), true the right's own
	bool _rightEye;

	/// <summary>Reads <paramref name="code"/>, checking names against <paramref name="catalog"/> (null: a default one).</summary>
	public PicassoAppearanceResult Read( string code, PicassoAppearanceCatalog catalog )
	{
		_result = new PicassoAppearanceResult();
		_catalog = catalog ?? new PicassoAppearanceCatalog();
		_cosmetics = new Dictionary<string, PicassoCosmetic>();
		_viewModel = new PicassoViewModelLook();
		_viewModelCode.Begin();
		_rightEye = false;
		_paintLooks.Clear();
		_paintLengths.Clear();
		code = code ?? "";
		if ( code.Length > MostLength )
		{
			Error( 1, 1, $"Appearance code is at most {MostLength / 1024} KB ({MostLength} characters); this is {code.Length}" );
			return Done();
		}

		// A traced eye path's points are one text of up to PicassoEyePath.MostText characters (texts joined with + were
		// never capped)
		_lexer.MostText = PicassoEyePath.MostText;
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
		result.Appearance.ViewModel = _viewModel.IsOriginal() ? "" : _viewModelCode.Write( _viewModel );
		WritePaint( result.Appearance );
		SettleSheets( result.Appearance );
		_result = null;
		_tokens = null;
		_cosmetics = null;
		_named = null;
		return result;
	}

	// Each painted cosmetic's strokes written as its item code (see PaintMark)
	void WritePaint( PicassoAppearance appearance )
	{
		foreach ( var cosmetic in appearance.Outfit.Cosmetics )
		{
			var code = cosmetic.PaintCode ?? "";
			if ( code.StartsWith( PaintMark ) ) cosmetic.PaintCode = _itemCode.Write( _paintLooks[int.Parse( code.Substring( PaintMark.Length ) )] );
		}
		_paintLooks.Clear();
		_paintLengths.Clear();
	}

	// The index of the look holding the cosmetic's strokes, made from its paint code on its first stroke
	int PaintIndex( PicassoCosmetic cosmetic )
	{
		var code = cosmetic.PaintCode ?? "";
		if ( code.StartsWith( PaintMark ) ) return int.Parse( code.Substring( PaintMark.Length ) );
		var look = _itemCode.Read( code );
		_paintLooks.Add( look );
		_paintLengths.Add( _itemCode.Write( look ).Length );
		cosmetic.PaintCode = PaintMark + (_paintLooks.Count - 1);
		return _paintLooks.Count - 1;
	}

	// Each stroke onto a layer listed (the bottom one for an id none has) and in layer order; with no layers listed,
	// every stroke on the one layer of paint made before layers
	static void SettleSheets( PicassoAppearance appearance )
	{
		var listed = appearance.PaintSheets;
		PicassoPaintSheets sheets = null;
		if ( listed is not null )
		{
			sheets = new PicassoPaintSheets();
			sheets.Load( listed, appearance.PaintActiveSheet );
			appearance.PaintSheets = sheets.All;
		}
		foreach ( var picture in appearance.Pictures )
		{
			if ( picture.Strokes is null ) continue;
			foreach ( var stroke in picture.Strokes )
				stroke.Layer = sheets is null ? 0 : sheets.Of( stroke.Layer ).Id;
			if ( sheets is not null ) picture.Strokes = sheets.Sorted( picture.Strokes );
		}
	}

	// ---- Statements

	void Statement()
	{
		_lastPaint = null;
		_named = null;
		var first = Next();
		if ( first.Kind != PicassoFxToken.Name ) Fail( first, "A statement starts with Look, Wear, a cosmetic's name, Paint, Effects, Weapon, ViewModel or Outfit" );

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
		else if ( name == "Avatar" ) AvatarCall();
		else if ( name == "Weapon" ) WeaponCalls( first, Arguments() );
		else if ( name == "Sticker" ) StickerCalls( first, Arguments() );
		else if ( name == "Character" )
		{
			Expect( "." );
			var member = Next();
			if ( !member.Is( "Original" ) ) Fail( member, "Character takes .Original(): the model's own look, no body paint" );
			Count( member, Arguments(), 0, "Character.Original()" );
			_result.Appearance.Outfit.Look = new PicassoLook();
			_result.Appearance.PaintModel = "";
			_result.Appearance.Pictures = new List<PicassoAppearancePicture>();
			_result.Appearance.PaintSheets = null;
		}
		else if ( name == "ViewModel" ) ViewModelMember( "" );
		else if ( name == "Outfit" || name == "Look" || name == "Paint" || name == "Effects" )
		{
			Expect( "." );
			var member = Next();
			if ( member.Kind != PicassoFxToken.Name ) Fail( member, $"Expected a name after {name}." );
			var args = Arguments();
			if ( _named is not null && !(name == "Paint" && member.Is( "Stroke" )) ) Fail( _named, "Only Paint.Stroke( … ) takes layer:" );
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

		if ( _named is not null ) Fail( _named, "Only Paint.Stroke( … ) takes layer:" );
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
			case "Body":
			{
				Count( member, args, 2, "Look.Body( proportion, amount )" );
				var dial = Text( args, 0 );
				if ( _dials.Find( dial ) is null ) Fail( args[0], $"No body proportion called \"{dial}\": {DialNames()}" );
				var amount = Float( args, 1 );
				if ( amount < -1f || amount > 1f ) Fail( args[1], "A body proportion goes from -1 to 1" );
				look.SetBodyAmount( dial, amount );
				return;
			}
			case "Eyes":
			{
				Count( member, args, 3, "Look.Eyes( colour, iris, pupil )" );
				if ( _rightEye ) Fail( member, "Look.Eyes is both eyes': after Look.EyeSide( \"right\" ) give the right eye its colour with Look.EyeIris" );
				var eyes = look.EyesOrNew();
				eyes.Colour = EyeColour( args[0], true );
				eyes.IrisSize = Between( args, 1, PicassoEyes.LeastIris, PicassoEyes.MostIris, "The iris size" );
				eyes.PupilSize = Between( args, 2, PicassoEyes.LeastPupil, PicassoEyes.MostPupil, "The pupil size" );
				return;
			}
			case "EyeRight":
			{
				Count( member, args, 1, "Look.EyeRight( colour )" );
				look.EyesOrNew().RightColour = EyeColour( args[0], true );
				return;
			}
			case "EyeWhite":
			{
				CountBetween( member, args, 1, 3, "Look.EyeWhite( colour [, \"paint\" or \"tint\" [, outer colour]] )" );
				var colour = EyeColour( args[0], true );
				if ( args.Count >= 2 || _rightEye )
				{
					var mode = args.Count >= 2 ? Text( args, 1 ).ToLowerInvariant() : "tint";
					if ( mode != "paint" && mode != "tint" ) Fail( args[1], "The white is \"paint\" (a solid colour) or \"tint\" (keeps its shading)" );
					var design = EyeLook( look );
					design.White = colour;
					design.WhitePaint = mode == "paint";
					// A second colour: the white blends from the first at the iris's edge to it at the eyeball's edge
					design.White2 = args.Count == 3 ? EyeColour( args[2], false ) : "";
					return;
				}
				look.EyesOrNew().Sclera = colour;
				return;
			}
			case "EyeCover":
			{
				Count( member, args, 1, "Look.EyeCover( true or false )" );
				EyeLook( look ).Cover = Flag( args, 0 );
				return;
			}
			case "EyeGlow":
			{
				Count( member, args, 2, "Look.EyeGlow( colour, strength )" );
				if ( _rightEye )
				{
					var right = EyeLook( look );
					right.GlowColour = EyeColour( args[0], true );
					right.GlowStrength = Fraction( args, 1, "A glow's strength" );
					return;
				}
				var eyes = look.EyesOrNew();
				eyes.Glow = EyeColour( args[0], true );
				eyes.GlowStrength = Fraction( args, 1, "A glow's strength" );
				return;
			}
			case "EyeSide":
			{
				Count( member, args, 1, "Look.EyeSide( \"both\" or \"right\" )" );
				var side = Text( args, 0 ).ToLowerInvariant();
				if ( side != "both" && side != "right" ) Fail( args[0], "Look.EyeSide takes \"both\" (or the left eye, when the right has its own) or \"right\"" );
				_rightEye = side == "right";
				// The right eye's own drawing starts plain: the lines after this say all of it
				var both = look.EyesOrNew();
				if ( _rightEye && both.Right is null ) both.Right = new PicassoEyeLook();
				return;
			}
			case "EyeIris":
			{
				CountBetween( member, args, 2, 5, "Look.EyeIris( inner, outer [, from, to, texture] )" );
				var design = EyeLook( look );
				design.Inner = EyeColour( args[0], true );
				design.Outer = EyeColour( args[1], true );
				if ( args.Count > 2 ) design.From = Fraction( args, 2, "Where the gradient starts" );
				if ( args.Count > 3 ) design.To = Fraction( args, 3, "Where the gradient ends" );
				if ( args.Count > 4 ) design.Texture = Fraction( args, 4, "The iris texture (0 drawn, 1 real)" );
				return;
			}
			case "EyeGradient":
			{
				if ( args.Count < 6 || args.Count > 2 + 2 * PicassoEyeLook.MostStops || args.Count % 2 != 0 )
					Fail( member, $"Look.EyeGradient( kind, angle, colour1, position1, colour2, position2 [, more colours and positions] ): 2 to {PicassoEyeLook.MostStops} colours, each with its position" );
				var design = EyeLook( look );
				var kind = Text( args, 0 );
				if ( PicassoEyeLook.GradientIndexOf( kind ) == 0 ) Fail( args[0], "A gradient is \"radial\", \"angular\" or \"linear\"" );
				design.Gradient = kind.Trim().ToLowerInvariant();
				design.GradientAngle = Angle( args, 1 );
				design.Stops.Clear();
				for ( int i = 2; i < args.Count; i += 2 )
				{
					var stop = new PicassoEyeStop();
					stop.Colour = EyeColour( args[i], false );
					stop.Position = Fraction( args, i + 1, "A gradient colour's position" );
					design.Stops.Add( stop );
				}
				return;
			}
			case "EyeStreaks":
			{
				CountBetween( member, args, 1, 2, "Look.EyeStreaks( amount [, scale] )" );
				var design = EyeLook( look );
				design.Streaks = Fraction( args, 0, "The streaks' amount" );
				if ( args.Count > 1 ) design.StreakScale = Between( args, 1, PicassoEyeLook.LeastStreakScale, PicassoEyeLook.MostStreakScale, "The streaks' scale" );
				return;
			}
			case "EyeLimbal":
			{
				CountBetween( member, args, 1, 3, "Look.EyeLimbal( colour [, width, softness] )" );
				var design = EyeLook( look );
				design.Limbal = EyeColour( args[0], true );
				if ( args.Count > 1 ) design.LimbalWidth = Between( args, 1, 0f, PicassoEyeLook.MostLimbal, "The limbal ring's width" );
				if ( args.Count > 2 ) design.LimbalSoftness = Fraction( args, 2, "The limbal ring's softness" );
				return;
			}
			case "EyePupil":
			{
				CountBetween( member, args, 1, 4, "Look.EyePupil( shape [, size, colour, turn] )" );
				var design = EyeLook( look );
				var shape = Text( args, 0 );
				if ( PicassoEyeShapes.PupilIndexOf( shape ) < 0 ) Fail( args[0], $"No pupil shape \"{shape}\": {PicassoEyeShapes.PupilAll()}" );
				design.PupilShape = shape.Trim().ToLowerInvariant();
				if ( args.Count > 1 ) design.PupilSize = Between( args, 1, PicassoEyeLook.LeastPupil, PicassoEyeLook.MostPupil, "The pupil's size" );
				if ( args.Count > 2 ) design.PupilColour = EyeColour( args[2], true );
				if ( args.Count > 3 ) design.PupilTurn = Angle( args, 3 );
				return;
			}
			case "EyeVeins":
			{
				Count( member, args, 2, "Look.EyeVeins( colour, amount )" );
				var design = EyeLook( look );
				design.Veins = EyeColour( args[0], true );
				design.VeinAmount = Fraction( args, 1, "The veins' amount" );
				return;
			}
			case "EyeShine":
			{
				CountBetween( member, args, 1, 3, "Look.EyeShine( size [, strength, angle] )" );
				var design = EyeLook( look );
				design.ShineSize = Fraction( args, 0, "The shine's size" );
				if ( args.Count > 1 ) design.ShineStrength = Between( args, 1, 0f, PicassoEyeLook.MostShine, "The shine's strength" );
				if ( args.Count > 2 ) design.ShineAngle = Angle( args, 2 );
				return;
			}
			case "EyeShine2":
			{
				CountBetween( member, args, 1, 3, "Look.EyeShine2( size [, strength, angle] )" );
				var design = EyeLook( look );
				design.Shine2Size = Fraction( args, 0, "The second shine's size" );
				if ( args.Count > 1 ) design.Shine2Strength = Between( args, 1, 0f, PicassoEyeLook.MostShine, "The second shine's strength" );
				if ( args.Count > 2 ) design.Shine2Angle = Angle( args, 2 );
				return;
			}
			case "EyeOutlineEach":
			{
				Count( member, args, 0, "Look.EyeOutlineEach()" );
				LastLayer( member, look, "Look.EyeOutlineEach" ).OutlineEach = true;
				return;
			}
			case "EyeGloss":
			{
				Count( member, args, 1, "Look.EyeGloss( amount )" );
				EyeLook( look ).Gloss = Between( args, 0, 0f, PicassoEyeLook.MostGloss, "The gloss" );
				return;
			}
			case "EyeTurn":
			{
				Count( member, args, 1, "Look.EyeTurn( degrees )" );
				EyeLook( look ).Turn = Angle( args, 0 );
				return;
			}
			case "EyeLayer":
			{
				CountBetween( member, args, 5, 10, "Look.EyeLayer( shape, count, radius, size, colour [, thickness, turn, bend, detail, angle] )" );
				var design = EyeLook( look );
				if ( design.Layers.Count >= PicassoEyeLook.MostLayers ) Fail( member, $"An eye has at most {PicassoEyeLook.MostLayers} layers" );
				var layer = new PicassoEyeLayer();
				var shape = Text( args, 0 );
				if ( PicassoEyeShapes.IndexOf( shape ) < 0 ) Fail( args[0], $"No eye shape \"{shape}\": {PicassoEyeShapes.All()}" );
				if ( PicassoEyeShapes.IndexOf( shape ) == PicassoEyeLayer.PathShape ) Fail( args[0], "A traced path is drawn with Look.EyePath( colour, count, angle, thickness, \"x,y x,y ...\" )" );
				layer.Shape = shape.Trim().ToLowerInvariant();
				layer.Count = (int)Between( args, 1, 1f, PicassoEyeLayer.MostCount, "A layer's count" );
				if ( layer.Count != (float)args[1].Number ) Fail( args[1], "A layer's count is a whole number" );
				layer.Radius = Between( args, 2, 0f, PicassoEyeLayer.MostRadius, "A layer's radius" );
				layer.Size = Between( args, 3, PicassoEyeLayer.LeastSize, PicassoEyeLayer.MostSize, "A layer's size" );
				layer.Colour = LayerColour( args[4] );
				if ( args.Count > 5 ) layer.Thickness = Between( args, 5, 0f, PicassoEyeLayer.MostThickness, "A layer's thickness" );
				if ( args.Count > 6 ) layer.Turn = Angle( args, 6 );
				if ( args.Count > 7 ) layer.Bend = Between( args, 7, -1f, 1f, "A layer's bend" );
				if ( args.Count > 8 ) layer.Detail = Between( args, 8, 0f, 360f, "A layer's detail" );
				if ( args.Count > 9 ) layer.Angle = Angle( args, 9 );
				design.Layers.Add( layer );
				return;
			}
			case "EyePath":
			{
				Count( member, args, 5, "Look.EyePath( colour, count, angle, thickness, \"x,y x,y ...\" )" );
				var design = EyeLook( look );
				if ( design.Layers.Count >= PicassoEyeLook.MostLayers ) Fail( member, $"An eye has at most {PicassoEyeLook.MostLayers} layers" );
				var paths = 0;
				foreach ( var other in design.Layers )
					if ( other is not null && other.ShapeIndex() == PicassoEyeLayer.PathShape ) paths++;
				if ( paths >= PicassoEyePath.MostPaths ) Fail( member, $"An eye has at most {PicassoEyePath.MostPaths} paths: put contours of one colour in one path, split by \" | \"" );
				var layer = new PicassoEyeLayer();
				layer.Shape = "path";
				layer.Colour = LayerColour( args[0] );
				layer.Count = (int)Between( args, 1, 1f, PicassoEyeLayer.MostCount, "A path's count" );
				if ( layer.Count != (float)args[1].Number ) Fail( args[1], "A path's count is a whole number" );
				layer.Angle = Angle( args, 2 );
				layer.Thickness = Between( args, 3, 0f, PicassoEyePath.MostThickness, "A path's outline" );
				var points = Text( args, 4 );
				var mistake = PicassoEyePath.Mistake( points );
				if ( mistake != "" ) Fail( args[4], mistake );
				layer.Points = PicassoEyePath.Clean( points );
				layer.Size = 1f;
				design.Layers.Add( layer );
				return;
			}
			case "EyeMotion":
			{
				CountBetween( member, args, 1, 4, "Look.EyeMotion( spin [, pulse, pulseRate, hue] )" );
				var layer = LastLayer( member, look, "Look.EyeMotion" );
				layer.Spin = Between( args, 0, -PicassoEyeLayer.MostSpin, PicassoEyeLayer.MostSpin, "A layer's spin" );
				if ( args.Count > 1 ) layer.Pulse = Fraction( args, 1, "A layer's pulse" );
				if ( args.Count > 2 ) layer.PulseRate = Between( args, 2, 0f, PicassoEyeLayer.MostPulseRate, "A pulse's rate" );
				if ( args.Count > 3 ) layer.Hue = Between( args, 3, 0f, PicassoEyeLayer.MostHue, "A colour cycle's speed" );
				return;
			}
			case "EyeMorph":
			{
				Count( member, args, 2, "Look.EyeMorph( shape, amount )" );
				var layer = LastLayer( member, look, "Look.EyeMorph" );
				var shape = Text( args, 0 );
				if ( PicassoEyeShapes.IndexOf( shape ) < 0 ) Fail( args[0], $"No eye shape \"{shape}\": {PicassoEyeShapes.All()}" );
				layer.MorphShape = shape.Trim().ToLowerInvariant();
				layer.Morph = Fraction( args, 1, "A morph's amount" );
				return;
			}
			case "EyeLayerGradient":
			{
				CountBetween( member, args, 1, 3, "Look.EyeLayerGradient( colour2 [, colour3] [, \"along\", \"out\" or \"round\"] )" );
				var layer = LastLayer( member, look, "Look.EyeLayerGradient" );
				var colours = args.Count;
				var last = args[args.Count - 1];
				if ( last.Kind == PicassoAppearanceValue.KindText && !last.Text.StartsWith( "#" ) )
				{
					var along = last.Text.Trim().ToLowerInvariant();
					if ( along != "along" && along != "out" && along != "round" ) Fail( last, "A layer's gradient runs \"along\" each copy, \"out\" from the centre or \"round\" the eye" );
					layer.Along = along;
					colours--;
				}
				if ( colours < 1 ) Fail( member, "Look.EyeLayerGradient needs the colour the layer's colour fades into" );
				if ( colours > 2 ) Fail( args[2], "A layer's gradient has at most 3 colours: its own and 2 more" );
				layer.Colour2 = EyeColour( args[0], false );
				layer.Colour3 = colours > 1 ? EyeColour( args[1], false ) : "";
				return;
			}
			case "EyeMirror":
			{
				Count( member, args, 0, "Look.EyeMirror()" );
				LastLayer( member, look, "Look.EyeMirror" ).Mirror = true;
				return;
			}
			case "EyeAnim":
			{
				CountBetween( member, args, 1, 4, "Look.EyeAnim( design [, hold, blend, \"loop\"] )" );
				var design = Text( args, 0 );
				if ( !PicassoEyePresets.Has( design ) ) Fail( args[0], $"No eye design called \"{design}\"" );
				var anim = new PicassoEyeAnim();
				anim.Target = PicassoEyePresets.NameOf( PicassoEyePresets.IndexOf( design ) );
				if ( args.Count > 1 ) anim.Hold = Between( args, 1, 0f, PicassoEyeAnim.MostSeconds, "The hold" );
				if ( args.Count > 2 ) anim.Blend = Between( args, 2, 0f, PicassoEyeAnim.MostSeconds, "The blend" );
				if ( args.Count > 3 )
				{
					if ( Text( args, 3 ).ToLowerInvariant() != "loop" ) Fail( args[3], "The last value is \"loop\" (or leave it out to stay)" );
					anim.Loop = true;
				}
				look.EyesOrNew().Anim = anim;
				return;
			}
			case "EyePattern":
			{
				Count( member, args, 1, "Look.EyePattern( pattern )" );
				var pattern = Float( args, 0 );
				if ( pattern < 0f || pattern > PicassoEyes.MostPattern ) Fail( args[0], "An eye pattern goes from 0 to 100" );
				look.EyesOrNew().Pattern = pattern;
				return;
			}
		}

		Fail( member, $"Look has no '{member.Value}': Skin, BodyGroup, Morph, Colour, Body, Eyes, EyeRight, EyeWhite, EyeGlow, EyePattern, EyeSide, EyeIris, EyeLimbal, EyePupil, EyeVeins, EyeShine, EyeGloss, EyeTurn, EyeLayer, EyeMotion, EyeMorph, EyeMirror, EyeGradient, EyeStreaks, EyeLayerGradient, EyeShine2, EyeOutlineEach, EyePath or EyeAnim" );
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
			if ( member.Kind != PicassoFxToken.Name ) Fail( member, "Expected Move, Turn, Size, Colour, Part, Shown, Paint, Motion, Avatar or Free" );
			var args = Arguments();
			if ( member.Is( "Motion" ) ) Motion( member, args );
			else
			{
				_lastPaint = null;
				CosmeticCall( cosmetic, member, args );
			}
			calls++;
		}

		if ( needsOne && calls == 0 ) Fail( Peek(), "Say what to do with it: .Move, .Turn, .Size, .Colour, .Part, .Shown or .Paint" );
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
			case "Original":
				Count( member, args, 0, ".Original()" );
				cosmetic.Paint = new PicassoPaint();
				cosmetic.Parts = new List<PicassoPaint>();
				cosmetic.PaintCode = "";
				cosmetic.HiddenParts = new List<string>();
				return;
			case "Avatar":
				// One of your s&box avatar's own items (see PicassoAvatarClothes)
				Count( member, args, 0, ".Avatar()" );
				cosmetic.Avatar = true;
				return;
			case "Free":
				// Placed freely: auto-fit no longer moves it (pinned items)
				Count( member, args, 0, ".Free()" );
				cosmetic.Free = true;
				return;
			case "Shown":
			{
				// A part shown (true) or hidden (false); every part shows unless told
				Count( member, args, 2, ".Shown( material, shown )" );
				var material = Text( args, 0 );
				if ( material == "" ) Fail( args[0], "Name the part: the material's name" );
				if ( material.Length > PicassoCosmetic.MostPartName ) Fail( args[0], $"A part's name is at most {PicassoCosmetic.MostPartName} characters" );
				var shown = Flag( args, 1 );
				if ( !shown && !cosmetic.Hides( material ) && cosmetic.HiddenParts.Count >= PicassoCosmetic.MostHidden ) Fail( member, $"A cosmetic hides at most {PicassoCosmetic.MostHidden} parts" );
				cosmetic.SetShown( material, shown );
				return;
			}
			case "Paint":
			{
				var stroke = Stroke( member, args );
				var at = PaintIndex( cosmetic );
				var look = _paintLooks[at];
				var name = Text( args, 0 );
				var had = look.Find( name );
				var part = look.Part( name );
				if ( part is null ) Fail( args[0], $"A cosmetic's paint names at most {PicassoItemLook.MaxParts} parts" );
				part.Strokes.Add( stroke );
				// A part already painted grows by the stroke's line; a new part is written whole (once a part)
				var length = had is not null
					? _paintLengths[at] + _itemCode.WriteStroke( "Part( " + _itemCode.Code.Quote( part.Name ) + " )", stroke ).Length + 2
					: _itemCode.Write( look ).Length;
				if ( length > PicassoCosmetic.MostPaint )
				{
					part.Strokes.RemoveAt( part.Strokes.Count - 1 );
					if ( had is null ) look.Parts.RemoveAt( look.Parts.Count - 1 );
					Fail( member, $"A cosmetic carries at most {PicassoCosmetic.MostPaint} characters of paint" );
				}
				_paintLengths[at] = length;
				return;
			}
		}

		Fail( member, $"A cosmetic has no '{member.Value}': Move, Turn, Size, Colour, Part, Shown, Paint, Original, Avatar or Free" );
	}

	// Avatar.TakeOff( item ): one of your s&box avatar's own items taken off
	void AvatarCall()
	{
		Expect( "." );
		var member = Next();
		if ( !member.Is( "TakeOff" ) ) Fail( member, "Avatar takes .TakeOff( item ): one of your avatar's own items taken off" );
		var args = Arguments();
		Count( member, args, 1, "Avatar.TakeOff( item )" );
		var item = Text( args, 0 );
		if ( item == "" ) Fail( args[0], "Name the item: its clothing path" );
		var removed = _result.Appearance.AvatarRemoved;
		if ( !removed.Contains( item ) ) removed.Add( item );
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
				Count( member, args, 2, "Paint.Picture( skin, new[] { \"base64\", … } )" );
				var picture = new PicassoAppearancePicture();
				picture.Key = Text( args, 0 );
				picture.Png = Joined( args[1] );
				var kept = PictureOf( picture.Key );
				if ( kept is null ) appearance.Pictures.Add( picture );
				else kept.Png = picture.Png;
				return;
			}
			case "Finish":
				Count( member, args, 2, "Paint.Finish( skin, new[] { \"base64\", … } )" );
				LayerOf( args ).Channels = Joined( args[1] );
				return;
			case "Base":
			{
				Count( member, args, 2, "Paint.Base( skin, new[] { \"base64\", … } )" );
				var layer = LayerOf( args );
				layer.Base = Joined( args[1] );
				layer.Strokes ??= new List<PicassoItemPaintStroke>();
				return;
			}
			case "BaseFinish":
			{
				Count( member, args, 2, "Paint.BaseFinish( skin, new[] { \"base64\", … } )" );
				var layer = LayerOf( args );
				layer.BaseChannels = Joined( args[1] );
				layer.Strokes ??= new List<PicassoItemPaintStroke>();
				return;
			}
			case "Layer":
			{
				Count( member, args, 5, "Paint.Layer( id, name, opacity, hidden, locked )" );
				var sheets = appearance.PaintSheets ??= new List<PicassoPaintSheet>();
				var id = Whole( args, 0 );
				if ( id < 1 ) Fail( args[0], "A layer's id is a whole number, 1 or more" );
				foreach ( var other in sheets )
					if ( other.Id == id ) Fail( args[0], $"Layer {id} is listed twice: each Paint.Layer has an id of its own" );
				if ( sheets.Count >= PicassoPaintSheets.MostSheets ) Fail( member, $"Paint has at most {PicassoPaintSheets.MostSheets} layers" );
				var name = Text( args, 1 ).Trim();
				if ( name.Length > PicassoPaintSheets.MostName ) Fail( args[1], $"A layer's name is at most {PicassoPaintSheets.MostName} characters" );
				var sheet = new PicassoPaintSheet();
				sheet.Id = id;
				sheet.Name = name == "" ? "Layer " + id : name;
				sheet.Opacity = Fraction( args, 2, "A layer's opacity" );
				sheet.Visible = !Flag( args, 3 );
				sheet.Locked = Flag( args, 4 );
				sheets.Add( sheet );
				return;
			}
			case "Stroke":
			{
				var on = StrokeLayer( args );
				if ( args.Count != 4 && args.Count != 6 && args.Count != 7 && args.Count != 10 )
					Fail( member, "Takes Paint.Stroke( skin, part, Brush.…, colour[, softness, seed, \"points\"][, finish, opacity[, size]][, layer: id] )" );
				var layer = LayerOf( args );
				var part = BodyPart( Text( args, 1 ) );
				if ( part <= 0 ) Fail( args[1], "Name the body part: face, chest, arms, hands, legs or feet" );
				var stroke = StrokeFrom( member, args, 2 );
				stroke.Part = part;
				stroke.Layer = on;
				layer.Strokes ??= new List<PicassoItemPaintStroke>();
				layer.Strokes.Add( stroke );
				return;
			}
		}

		Fail( member, $"Paint has no '{member.Value}': Model, Layer, Picture, Finish, Base, BaseFinish or Stroke" );
	}

	// The layer id a stroke's last argument names (layer: id), taken off the arguments; 0 (the bottom layer) without one
	int StrokeLayer( List<PicassoAppearanceValue> args )
	{
		if ( _named is null ) return 0;
		var last = args.Count - 1;
		if ( last < 0 || args[last] != _named ) Fail( _named, "layer: comes last in Paint.Stroke( … )" );
		var id = Whole( args, last );
		if ( id < 1 ) Fail( _named, "layer: is a layer's id, a whole number from 1, as Paint.Layer lists it" );
		args.RemoveAt( last );
		_named = null;
		return id;
	}

	// true or false
	bool Flag( List<PicassoAppearanceValue> args, int index )
	{
		var value = args[index];
		if ( value.Kind != PicassoAppearanceValue.KindFlag ) Fail( value, "Expected true or false" );
		return value.Number != 0;
	}

	PicassoPaintParts _bodyParts = new PicassoPaintParts();

	// A body part by name (any case), 0 for none
	int BodyPart( string name )
	{
		var wanted = (name ?? "").Trim().ToLowerInvariant();
		for ( int part = 1; part < PicassoPaintParts.Count; part++ )
			if ( _bodyParts.Name( part ).ToLowerInvariant() == wanted ) return part;
		return 0;
	}

	PicassoAppearancePicture PictureOf( string key )
	{
		foreach ( var picture in _result.Appearance.Pictures )
			if ( picture.Key == key ) return picture;
		return null;
	}

	// The layer args[0] names, made (with no picture yet) on first mention
	PicassoAppearancePicture LayerOf( List<PicassoAppearanceValue> args )
	{
		var key = Text( args, 0 );
		if ( key == "" ) Fail( args[0], "Name the skin painted: its material's name, as Paint.Picture names it" );
		var found = PictureOf( key );
		if ( found is not null ) return found;
		var made = new PicassoAppearancePicture();
		made.Key = key;
		_result.Appearance.Pictures.Add( made );
		return made;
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
				// Your library's knob overrides go with it (the code names the effect, not its knobs)
				share.Params = mine.Params ?? "";
				break;
			}
			case "Code":
				// The knobs (PicassoFxParams' text, "Size=2;Colour=#ff0000ff") are optional
				if ( args.Count != 2 && args.Count != 3 ) Fail( member, "Takes 2 or 3 values: Effects.Code( name, script ) or Effects.Code( name, script, knobs )" );
				share.Name = Text( args, 0 );
				share.Source = Text( args, 1 );
				if ( share.Source.Length > PicassoFxCompiler.MaxSourceLength ) Fail( args[1], $"An effect's script is at most {PicassoFxCompiler.MaxSourceLength} characters" );
				if ( args.Count == 3 )
				{
					share.Params = Text( args, 2 );
					if ( !PicassoEffectsNetLimits.ParamsFit( share.Params ) ) Fail( args[2], $"Knobs are written name=value;name=value (at most {PicassoFxCaps.ParamsMostText} characters, each name once)" );
				}
				break;
			default:
				Fail( member, $"Effects has no '{member.Value}': Wear or Code" );
				break;
		}

		if ( effects.Count >= PicassoEffectLibrary.MaxWorn ) Fail( member, $"At most {PicassoEffectLibrary.MaxWorn} effects are worn at once" );
		effects.Add( share );
	}

	// Sticker( "name" ).On( "Weapon", "model" ).At( x, y, z, nx, ny, nz ).Size( s )[.Turn( d )][.Wear( w )][.Mirror()][.Material( "Gold" )][.Seed( n )]
	void StickerCalls( PicassoFxToken at, List<PicassoAppearanceValue> args )
	{
		Count( at, args, 1, "Sticker( name )" );
		var p = new PicassoStickerPlacement();
		p.Sticker = Text( args, 0 );
		if ( p.Sticker == "" ) Fail( args[0], "Name the sticker, as the Stickers tool names it" );
		var placed = false;
		var on = false;
		while ( Peek().Is( "." ) )
		{
			Next();
			var member = Next();
			var callArgs = Arguments();
			if ( member.Is( "On" ) )
			{
				if ( callArgs.Count < 1 || callArgs.Count > 2 ) Fail( member, ".On( \"Body\" ) or .On( \"Weapon\", model ) or .On( \"Cosmetic\", item )" );
				var target = Text( callArgs, 0 );
				if ( target == "Body" ) p.Target = PicassoStickerPlacement.TargetBody;
				else if ( target == "Cosmetic" ) p.Target = PicassoStickerPlacement.TargetCosmetic;
				else if ( target == "Weapon" ) p.Target = PicassoStickerPlacement.TargetWeapon;
				else Fail( callArgs[0], "A sticker is on \"Body\", \"Cosmetic\" or \"Weapon\"" );
				if ( p.Target != PicassoStickerPlacement.TargetBody && callArgs.Count < 2 ) Fail( member, "Name the cosmetic or weapon it is on" );
				p.Key = callArgs.Count > 1 ? Text( callArgs, 1 ) : "";
				on = true;
			}
			else if ( member.Is( "At" ) )
			{
				Count( member, callArgs, 6, ".At( x, y, z, facingX, facingY, facingZ )" );
				p.Px = Float( callArgs, 0 );
				p.Py = Float( callArgs, 1 );
				p.Pz = Float( callArgs, 2 );
				p.Nx = Float( callArgs, 3 );
				p.Ny = Float( callArgs, 4 );
				p.Nz = Float( callArgs, 5 );
				placed = true;
			}
			else if ( member.Is( "Size" ) )
			{
				Count( member, callArgs, 1, ".Size( inches )" );
				p.Size = Float( callArgs, 0 );
			}
			else if ( member.Is( "Turn" ) )
			{
				Count( member, callArgs, 1, ".Turn( degrees )" );
				p.Turn = Float( callArgs, 0 );
			}
			else if ( member.Is( "Wear" ) )
			{
				Count( member, callArgs, 1, ".Wear( amount )" );
				p.Wear = Fraction( callArgs, 0, "Wear" );
			}
			else if ( member.Is( "Mirror" ) )
			{
				Count( member, callArgs, 0, ".Mirror()" );
				p.Mirror = true;
			}
			else if ( member.Is( "Material" ) )
			{
				Count( member, callArgs, 1, ".Material( name )" );
				p.Material = PicassoStickerMaterials.Find( Text( callArgs, 0 ) );
				if ( p.Material < 0 ) Fail( callArgs[0], "A sticker's material is Paper, Glossy, Holo, Glitter, GlitterHolo, Foil, Gold or Lenticular" );
			}
			else if ( member.Is( "Seed" ) )
			{
				Count( member, callArgs, 1, ".Seed( number )" );
				p.Seed = (int)Float( callArgs, 0 );
			}
			else Fail( member, "A sticker takes .On, .At, .Size, .Turn, .Wear, .Mirror, .Material or .Seed" );
		}

		if ( !on || !placed ) Fail( at, "Say where the sticker is: .On( … ).At( … )" );
		var clean = p.Sanitized();
		if ( clean is null ) Fail( at, "That sticker doesn't hold: check its size and facing" );
		if ( _result.Appearance.Stickers.Count >= PicassoStickerSet.MostPlacements ) Fail( at, $"At most {PicassoStickerSet.MostPlacements} stickers are worn" );
		_result.Appearance.Stickers.Add( clean );
	}

	void WeaponCalls( PicassoFxToken at, List<PicassoAppearanceValue> args )
	{
		Count( at, args, 1, "Weapon( weapon )" );
		var weapon = new PicassoAppearanceWeapon();
		weapon.Weapon = Text( args, 0 );
		if ( weapon.Weapon == "" || !PicassoAppearanceCatalog.Allows( _catalog.Weapons, weapon.Weapon ) ) Fail( args[0], $"No weapon \"{weapon.Weapon}\"" );

		var calls = 0;
		var painted = new PicassoItemLook();
		var strokes = 0;
		PicassoFxToken paintAt = null;
		while ( Peek().Is( "." ) )
		{
			Next();
			var member = Next();
			// Weapon( … ).ViewModel.…: the weapon's own view model, a statement of its own
			if ( member.Is( "ViewModel" ) && calls == 0 && strokes == 0 )
			{
				ViewModelMember( weapon.Weapon );
				return;
			}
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
			else if ( member.Is( "Original" ) )
			{
				Count( member, callArgs, 0, ".Original()" );
				// After .Skin( name ): that skin back to the plain look; alone: no skin in use
				if ( (weapon.Skin ?? "") != "" ) weapon.Plain = true;
				else weapon.Original = true;
				weapon.Source = "";
			}
			else if ( member.Is( "Paint" ) )
			{
				var stroke = Stroke( member, callArgs );
				var part = painted.Part( Text( callArgs, 0 ) );
				if ( part is null ) Fail( callArgs[0], $"A skin's paint names at most {PicassoItemLook.MaxParts} parts" );
				part.Strokes.Add( stroke );
				paintAt = member;
				strokes++;
				continue;
			}
			else Fail( member, "A weapon takes .Skin( name ), .Code( skin ), .Original() or .Paint( part, brush, colour, … )" );
			calls++;
		}

		if ( calls == 0 ) Fail( Peek(), "Give the weapon a skin: .Skin( name ), .Code( skin ) or .Original(), then any .Paint( … )" );
		if ( (weapon.Original || weapon.Plain) && strokes > 0 ) Fail( paintAt, "An original weapon has no paint: drop the .Paint( … ) lines or the .Original()" );
		if ( strokes > 0 ) PaintSkin( weapon, painted, paintAt );
		_result.Appearance.Weapons.Add( weapon );
	}

	// The rest of a ViewModel.… statement (up to its ;), for every weapon ("") or one weapon's own
	void ViewModelMember( string weapon )
	{
		var next = _viewModelCode.Member( _tokens, _at, _viewModel, weapon );
		if ( next < 0 ) Fail( _viewModelCode.ErrorAt, _viewModelCode.ErrorMessage );
		_at = next;
	}

	// The weapon's skin with the .Paint( … ) strokes on it: the code given, or the named skin's (its own strokes replaced
	// by those written, which the writer takes out of it); the named skin as it is when that changes nothing
	void PaintSkin( PicassoAppearanceWeapon weapon, PicassoItemLook painted, PicassoFxToken at )
	{
		var named = (weapon.Source ?? "") == "";
		var basis = named ? _catalog.WeaponSkinSource( weapon.Weapon, weapon.Skin ?? "" ) : weapon.Source;
		var look = _itemCode.Read( basis );
		if ( named )
			foreach ( var part in look.Parts ) part.Strokes.Clear();
		foreach ( var part in painted.Parts )
		{
			var into = look.Part( part.Name );
			if ( into is null ) Fail( at, $"A skin's paint names at most {PicassoItemLook.MaxParts} parts" );
			into.Strokes.AddRange( part.Strokes );
		}
		if ( look.PaintLength() > PicassoItemLook.MostPaint ) Fail( at, $"A skin holds at most {PicassoItemLook.MostPaint} characters of paint" );
		var made = _itemCode.Rewrite( basis, look );
		// Rewrite puts the look lines first: the named skin, written the same way, says whether anything changed
		if ( named && PicassoFingerprint.Of( made ) == PicassoFingerprint.Of( _itemCode.Rewrite( basis, _itemCode.Read( basis ) ) ) ) return;
		weapon.Source = made;
	}

	// One brush stroke from .Paint( part, brush, colour[, softness, seed, points][, finish, opacity[, size]] ): a fill takes
	// the brush and colour, then maybe its finish and opacity
	PicassoItemPaintStroke Stroke( PicassoFxToken member, List<PicassoAppearanceValue> args )
	{
		if ( args.Count != 3 && args.Count != 5 && args.Count != 6 && args.Count != 9 ) Fail( member, "Takes .Paint( part, Brush.…, colour[, finish, opacity] ) for a fill, or .Paint( part, Brush.…, colour, softness, seed, \"points\"[, finish, opacity, size] )" );
		if ( Text( args, 0 ) == "" ) Fail( args[0], "Name the part painted, as the Weapons page names it" );
		return StrokeFrom( member, args, 1 );
	}

	// A stroke from args[first] on: brush, colour[, softness, seed, points][, finish, opacity[, size]]
	PicassoItemPaintStroke StrokeFrom( PicassoFxToken member, List<PicassoAppearanceValue> args, int first )
	{
		var count = args.Count - first;
		if ( args[first].Kind != PicassoAppearanceValue.KindBrush ) Fail( args[first], $"Expected a brush: {BrushList()}" );
		if ( args[first + 1].Kind != PicassoAppearanceValue.KindColour ) Fail( args[first + 1], "Expected a colour: Color.Parse( \"#rrggbb\" )" );

		var stroke = new PicassoItemPaintStroke();
		stroke.Tool = args[first].Text;
		stroke.Colour = _itemCode.Code.HexOf( (float)args[first + 1].Red, (float)args[first + 1].Green, (float)args[first + 1].Blue );
		if ( stroke.Fills )
		{
			if ( count != 2 && count != 4 ) Fail( member, "A fill takes Brush.Fill and a colour, then maybe its finish and opacity" );
			if ( count == 4 ) StrokeEdits( stroke, args, first + 2, false );
			return stroke;
		}
		if ( count != 5 && count != 8 ) Fail( member, "A stroke takes brush, colour, softness, seed, \"points\", then maybe finish, opacity and size" );
		stroke.Softness = Fraction( args, first + 2, "A stroke's softness" );
		stroke.Seed = Whole( args, first + 3 );
		stroke.Points = Text( args, first + 4 );
		if ( stroke.Points == "" || !PicassoItemPaintPoints.Valid( stroke.Points ) ) Fail( args[first + 4], $"A stroke's points are a text of letters, digits, - and _, {PicassoItemPaintPoints.Width} a point" );
		if ( count == 8 ) StrokeEdits( stroke, args, first + 5, true );
		return stroke;
	}

	// A stroke's finish and opacity (and size) from args[first] on
	void StrokeEdits( PicassoItemPaintStroke stroke, List<PicassoAppearanceValue> args, int first, bool sized )
	{
		var finish = Text( args, first );
		if ( !PicassoPaintFinishes.Known( finish ) ) Fail( args[first], "A stroke's finish is one of \"" + PicassoPaintFinishes.TitleList + "\"" );
		stroke.Finish = PicassoPaintFinishes.Canonical( finish );
		var opacity = Float( args, first + 1 );
		if ( opacity < 0.05f || opacity > 1f ) Fail( args[first + 1], "A stroke's opacity is from 0.05 to 1" );
		stroke.Opacity = opacity;
		if ( !sized ) return;
		var size = Float( args, first + 2 );
		if ( size < 0.25f || size > 4f ) Fail( args[first + 2], "A stroke's size is from 0.25 to 4 (1 as painted)" );
		stroke.Scale = size;
	}

	string BrushList()
	{
		var names = new List<string>();
		foreach ( var tool in _brushes.All ) names.Add( PicassoItemSkinSource.ToolCode( tool.Name ) );
		return string.Join( ", ", names );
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
			args.Add( Argument() );
			var next = Next();
			if ( next.Is( ")" ) ) return args;
			if ( !next.Is( "," ) ) Fail( next, "Expected , or )" );
		}
	}

	// An argument, maybe named: layer: id (a stroke's layer), at most once a statement
	PicassoAppearanceValue Argument()
	{
		var name = Peek();
		if ( name.Kind != PicassoFxToken.Name || !_tokens[_at + 1].Is( ":" ) ) return Value();
		Next();
		Next();
		if ( name.Value != "layer" ) Fail( name, "Only a stroke's layer is written with a name: layer: id" );
		if ( _named is not null ) Fail( name, "layer: is given once" );
		var value = Value();
		value.Line = name.Line;
		value.Column = name.Column;
		value.Name = name.Value;
		_named = value;
		return value;
	}

	PicassoAppearanceValue Value()
	{
		var token = Next();
		var value = new PicassoAppearanceValue();
		value.Line = token.Line;
		value.Column = token.Column;

		if ( token.Is( "true" ) || token.Is( "false" ) )
		{
			value.Kind = PicassoAppearanceValue.KindFlag;
			value.Number = token.Is( "true" ) ? 1 : 0;
			return value;
		}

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

		if ( token.Is( "Brush" ) )
		{
			Expect( "." );
			var name = Next();
			if ( name.Kind != PicassoFxToken.Name ) Fail( name, "Expected a brush's name after Brush." );
			var tool = name.Value.ToLowerInvariant();
			var known = false;
			foreach ( var each in _brushes.All )
				if ( each.Name == tool ) known = true;
			if ( !known ) Fail( name, $"No brush Brush.{name.Value}: {BrushList()}" );
			value.Kind = PicassoAppearanceValue.KindBrush;
			value.Text = tool;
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

	// A number from <paramref name="least"/> to <paramref name="most"/>
	float Between( List<PicassoAppearanceValue> args, int index, float least, float most, string what )
	{
		var number = Float( args, index );
		if ( number < least || number > most ) Fail( args[index], $"{what} goes from {least} to {most}" );
		return number;
	}

	// An eye colour: "#rrggbb" (or "" when <paramref name="none"/> allows it, for your avatar's own), kept lower case
	string EyeColour( PicassoAppearanceValue value, bool none )
	{
		if ( value.Kind != PicassoAppearanceValue.KindText ) Fail( value, "An eye colour is written \"#rrggbb\"" );
		if ( none && value.Text == "" ) return "";
		if ( PicassoEyes.Rgb( value.Text ) is null || !value.Text.StartsWith( "#" ) ) Fail( value, "An eye colour is written \"#rrggbb\"" );
		return value.Text.ToLowerInvariant();
	}

	// The drawing the Look.Eye… lines write into: both eyes', or the right eye's own after Look.EyeSide( "right" )
	PicassoEyeLook EyeLook( PicassoLook look )
	{
		var eyes = look.EyesOrNew();
		if ( !_rightEye ) return eyes.DesignOrNew();
		if ( eyes.Right is null ) eyes.Right = new PicassoEyeLook();
		return eyes.Right;
	}

	// The last Look.EyeLayer's layer, for Look.EyeMotion and Look.EyeMorph
	PicassoEyeLayer LastLayer( PicassoFxToken member, PicassoLook look, string what )
	{
		var design = EyeLook( look );
		if ( design.Layers.Count == 0 ) Fail( member, what + " goes after a Look.EyeLayer: it changes that layer" );
		return design.Layers[design.Layers.Count - 1];
	}

	// An angle in degrees (wide: a spin written as a turn)
	float Angle( List<PicassoAppearanceValue> args, int index ) => Between( args, index, -PicassoEyeLayer.MostAngle, PicassoEyeLayer.MostAngle, "An angle" );

	// A layer's colour: "#rrggbb" or "#rrggbbaa", kept lower case
	string LayerColour( PicassoAppearanceValue value )
	{
		if ( value.Kind != PicassoAppearanceValue.KindText || PicassoEyes.Rgba( value.Text ) is null || !value.Text.StartsWith( "#" ) )
			Fail( value, "A layer's colour is written \"#rrggbb\" or \"#rrggbbaa\"" );
		return value.Text.ToLowerInvariant();
	}

	// Between <paramref name="least"/> and <paramref name="most"/> values
	void CountBetween( PicassoFxToken at, List<PicassoAppearanceValue> args, int least, int most, string signature )
	{
		if ( args.Count < least || args.Count > most ) Fail( at, $"Takes {least} to {most} values: {signature}" );
	}

	// The body proportions' names, for a mistake's message
	string DialNames()
	{
		var names = new List<string>();
		foreach ( var dial in _dials.All ) names.Add( dial.Name );
		return string.Join( ", ", names );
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
