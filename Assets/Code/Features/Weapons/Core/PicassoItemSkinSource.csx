/// <summary>
/// A skin as code, and back (see <see cref="PicassoItemCode"/> for the syntax). Every skin is kept as this code; the
/// editors rewrite it, the IDE may edit it by hand, and sharing carries it. The statements:
/// <code>
/// Skin.Color = Color.Parse( "#ffcc00" );          // the whole item's colour
/// Skin.Finish = "Gold";                           // a stock finish or one of yours
/// Skin.Pattern = "Camo";                          // see PicassoItemPatterns
/// Skin.PatternColor = Color.Parse( "#202020" );
/// Part( "Barrel" ).Color = Color.Parse( "#e11103" );
/// Part( "Barrel" ).Finish = "Chrome";             // .Pattern, .PatternColor and every field below too
/// Skin.PatternScroll = 0.5;                       // tiles a second the pattern scrolls, either way
/// Skin.Motion = "Rainbow";                        // see PicassoSkinAnimator: Rainbow Rain Cycl Cyln Pulse Glow Shimmer Palette
/// Skin.Speed = 2;                                 // 1 is the clan tags' pace, at most 10
/// Skin.Bands = 8;                                 // bands along the item, 2 to 32
/// Skin.Palette = "#ff3333 #00ff00 #ffff00";       // up to 8 colours the motion goes through
/// Skin.Metalness = 0.8;                           // over the finish's own, 0 to 1: Roughness and Glow too
/// Skin.PatternScale = 2;                          // the pattern's tiles drawn bigger, 0.25 to 8
/// Part( "Magazine" ).Hidden = true;               // a part not drawn (parts only)
/// Part( "Magazine" ).Prop = "Soda can";           // a prop in the part's place (parts only, see PicassoItemProps)
/// Part( "Magazine" ).PropOffset = new Vector3( 0, 0, -1.5 );  // inches from the part's middle, the model's own axes
/// Part( "Magazine" ).PropAngles = new Angles( 0, 90, 0 );     // pitch, yaw, roll in degrees
/// Part( "Magazine" ).PropScale = 1.2;             // times its fitted size (1 fills the part's longest side)
/// Effects.Add( "Ember hands" );                   // an effect from your effects library
/// Part( "Front" ).Paint( Brush.Spray, Color.Parse( "#e11103" ), 0.5, 1907, "AbCdEf…" );  // a brush stroke
/// Part( "Grip" ).Paint( Brush.Fill, Color.Parse( "#295fc4" ) );                         // the whole part filled
/// Sticker( "Picasso holo" ).At( 4.2, 0, 1.5, 0, 0, 1 ).Size( 2.5 ).Turn( 15 ).Wear( 0.2 ).Mirror().Material( "Gold" ).Tint( Color.Parse( "#ffcc00" ) ).Seed( 7 );
/// </code>
/// These are the look: statements at the top level (never inside braces) with plain values (text, numbers, colours,
/// true or false). Everything else, a <c>Skin.</c> or <c>Part( … ).</c> set to anything but a plain value included,
/// is the skin's script (<see cref="PicassoItemLook.Script"/>): effect code run while the item is held, never reported
/// here. A sticker (a design's name, then where on the item's model in its own space: a point and the outward normal,
/// and how wide in inches; maybe turned, worn, mirrored, printed on a material and seeded) needs At and Size.
/// <c>Skin.Tint</c> is read as <c>Skin.Color</c>. A brush stroke (painted in the Paint section) names its tool
/// (<c>Brush.Brush</c>, <c>Airbrush</c>, <c>Spray</c>, <c>Marker</c>, <c>Glow</c>, <c>Eraser</c>, <c>Fill</c>), its colour, its edge's
/// softness (0 to 1), the seed of its spray dots and its points (<see cref="PicassoItemPaintPoints"/>); strokes lie
/// in the order written, at most <see cref="PicassoItemLook.MostPaint"/> characters of them. The skin's name isn't in
/// its code, so the same look has the same fingerprint whatever it is called.
/// </summary>
public sealed class PicassoItemSkinSource
{
	PicassoItemCode _code = new PicassoItemCode();

	/// <summary>What the last <see cref="Read"/> (or any other reading of code here) couldn't use: look statements only.</summary>
	public List<string> Errors => _code.Errors;

	public PicassoItemCode Code => _code;

	/// <summary>
	/// The look <paramref name="source"/> describes, its stickers and its script included; look statements it can't
	/// read are skipped (see <see cref="Errors"/>).
	/// </summary>
	public PicassoItemLook Read( string source )
	{
		var look = new PicassoItemLook();
		var statements = Statements( source );
		foreach ( var statement in statements )
			if ( IsLook( statement ) ) Use( look, statement );
		look.Tidy();
		look.Script = Script( source ?? "", statements );
		return look;
	}

	/// <summary>
	/// <paramref name="source"/>'s script: the code with every look statement taken out, line breaks kept so each line
	/// is where it was; "" when nothing but comments and spaces is left.
	/// </summary>
	public string ScriptOf( string source ) => Script( source ?? "", Statements( source ) );

	/// <summary><paramref name="source"/> with its script taken out: its look statements alone (the code as it was when it has no script).</summary>
	public string WithoutScript( string source )
	{
		var text = source ?? "";
		var statements = Statements( text );
		if ( !HasScript( statements ) ) return text;

		var code = new System.Text.StringBuilder();
		foreach ( var statement in statements )
		{
			if ( !IsLook( statement ) ) continue;
			var start = Math.Clamp( statement.Start, 0, text.Length );
			var end = Math.Clamp( statement.End, start, text.Length );
			var written = text.Substring( start, end - start ).Trim();
			code.Append( written.EndsWith( ";" ) ? written : written + ";" );
			code.Append( "\n" );
		}
		return code.ToString();
	}

	/// <summary>
	/// <paramref name="source"/> rewritten to show <paramref name="look"/>: the look's statements (<see cref="Write"/>)
	/// first, then the rest of the old code with its look statements taken out (script and comments as they were, in
	/// order). Every change to a skin's look goes through here, so its script is never lost.
	/// </summary>
	public string Rewrite( string source, PicassoItemLook look )
	{
		var head = Write( look );
		var rest = Rest( source ?? "" );
		if ( rest == "" ) return head;
		return head == "" ? rest + "\n" : head + "\n" + rest + "\n";
	}

	// The statements of source, script kept
	List<PicassoItemCodeStatement> Statements( string source )
	{
		_code.Scripts = true;
		return _code.Read( source ?? "" );
	}

	// Whether a top-level statement is the look's (read here) rather than the script's (run as an effect)
	bool IsLook( PicassoItemCodeStatement statement )
	{
		if ( statement.IsScript ) return false;
		var target = statement.Target;
		if ( target == "Sticker" ) return true;
		if ( target == "Effects" ) return statement.IsCall && statement.Field == "Add";
		if ( target != "Skin" && target != "Part" ) return false;
		if ( statement.IsCall ) return statement.Field == "Paint";
		return _code.Plain( statement.Value );
	}

	bool HasScript( List<PicassoItemCodeStatement> statements )
	{
		foreach ( var statement in statements )
			if ( !IsLook( statement ) ) return true;
		return false;
	}

	// source's script (its look statements cut out, line breaks kept); "" when it has none
	string Script( string source, List<PicassoItemCodeStatement> statements ) => HasScript( statements ) ? Cut( source, statements ) : "";

	// source with its look statements cut out, the line breaks inside them kept
	string Cut( string source, List<PicassoItemCodeStatement> statements )
	{
		var kept = new System.Text.StringBuilder();
		var at = 0;
		foreach ( var statement in statements )
		{
			if ( !IsLook( statement ) ) continue;
			var start = Math.Clamp( statement.Start, at, source.Length );
			var end = Math.Clamp( statement.End, start, source.Length );
			kept.Append( source.Substring( at, start - at ) );
			for ( int i = start; i < end; i++ )
				if ( source[i] == '\n' ) kept.Append( "\n" );
			at = end;
		}
		kept.Append( source.Substring( at ) );
		return kept.ToString();
	}

	// source's script and comments: its look statements cut out, with the lines that leaves empty, and the blank lines
	// at either end; "" for none
	string Rest( string source )
	{
		if ( source.Trim() == "" || source.Length > PicassoItemCode.MaxSource ) return "";
		var before = source.Split( '\n' );
		var after = Cut( source, Statements( source ) ).Split( '\n' );
		var lines = new List<string>();
		for ( int i = 0; i < after.Length; i++ )
		{
			var line = after[i];
			if ( i < before.Length && line != before[i] )
			{
				if ( line.Trim() == "" ) continue;
				line = Indent( before[i] ) + line.Trim();
			}
			lines.Add( line );
		}
		while ( lines.Count > 0 && lines[0].Trim() == "" ) lines.RemoveAt( 0 );
		while ( lines.Count > 0 && lines[lines.Count - 1].Trim() == "" ) lines.RemoveAt( lines.Count - 1 );
		return string.Join( "\n", lines );
	}

	// The spaces a line starts with
	static string Indent( string line )
	{
		var n = 0;
		while ( n < line.Length && (line[n] == ' ' || line[n] == '\t') ) n++;
		return line.Substring( 0, n );
	}

	void Use( PicassoItemLook look, PicassoItemCodeStatement statement )
	{
		var line = statement.Line;
		if ( statement.Target == "Sticker" )
		{
			UseSticker( look, statement );
			return;
		}
		if ( statement.Target == "Effects" )
		{
			var name = _code.Text( statement.Value );
			if ( statement.Field != "Add" || !statement.IsCall || name is null )
			{
				_code.Fail( line, "write plain values here: Effects.Add( \"name\" )" );
				return;
			}
			if ( look.Effects.Count >= PicassoItemLook.MaxEffects )
			{
				_code.Fail( line, "a skin carries at most " + PicassoItemLook.MaxEffects + " effects" );
				return;
			}
			look.Effects.Add( name );
			return;
		}

		PicassoItemPaint paint = null;
		if ( statement.Target == "Skin" ) paint = look.Whole;
		else if ( statement.Target == "Part" ) paint = look.Part( statement.PartName );
		else
		{
			_code.Fail( line, "unknown name '" + statement.Target + "': use Skin, Part( \"…\" ) or Effects" );
			return;
		}
		if ( paint is null )
		{
			_code.Fail( line, "a skin has at most " + PicassoItemLook.MaxParts + " parts" );
			return;
		}
		if ( statement.Field == "Paint" )
		{
			if ( statement.Target != "Part" || !statement.IsCall )
			{
				_code.Fail( line, "paint lands on a part: Part( \"Body\" ).Paint( Brush.Spray, Color.Parse( \"#e11103\" ), 0.5, 1, \"…\" )" );
				return;
			}
			var args = _code.Arguments( statement.Value );
			for ( int i = 1; i < args.Count; i++ )
			{
				if ( _code.Plain( args[i] ) ) continue;
				_code.Fail( line, "write plain values here: Part( \"Grip\" ).Paint( Brush.Fill, Color.Parse( \"#295fc4\" ) )" );
				return;
			}
			var stroke = Stroke( statement.Value, line );
			if ( stroke is null ) return;
			if ( look.PaintLength() + (stroke.Points ?? "").Length + 80 > PicassoItemLook.MostPaint )
			{
				_code.Fail( line, "a skin holds at most " + PicassoItemLook.MostPaint + " characters of brush strokes" );
				return;
			}
			paint.Strokes.Add( stroke );
			return;
		}
		if ( statement.IsCall )
		{
			_code.Fail( line, statement.Target + "." + statement.Field + " isn't something to call: give it a value with =" );
			return;
		}

		var field = statement.Field;
		if ( field == "Color" || field == "Colour" || field == "Tint" || field == "PatternColor" || field == "PatternColour" )
		{
			var colour = _code.Colour( statement.Value );
			if ( colour is null )
			{
				_code.Fail( line, field + " takes a colour, like Color.Parse( \"#ffcc00\" )" );
				return;
			}
			if ( field.StartsWith( "Pattern" ) ) paint.PatternColour = colour;
			else paint.Colour = colour;
			return;
		}

		if ( field == "Finish" || field == "Pattern" || field == "Motion" )
		{
			var text = _code.Text( statement.Value );
			if ( text is null )
			{
				_code.Fail( line, field + " takes a name in quotes, like \"Gold\"" );
				return;
			}
			if ( field == "Finish" ) paint.Finish = text.Trim();
			else if ( field == "Pattern" ) paint.Pattern = text.Trim();
			else paint.Motion = text.Trim();
			return;
		}

		if ( field == "Palette" )
		{
			var text = _code.Text( statement.Value );
			if ( text is null )
			{
				_code.Fail( line, "Palette takes colours in quotes, like \"#ff3333 #00ff00\"" );
				return;
			}
			paint.Palette = Palette( text, line );
			return;
		}

		if ( field == "Hidden" )
		{
			var value = statement.Value.Trim();
			if ( statement.Target != "Part" )
			{
				_code.Fail( line, "only a part hides: Part( \"Magazine\" ).Hidden = true" );
				return;
			}
			if ( value != "true" && value != "false" )
			{
				_code.Fail( line, "Hidden takes true or false" );
				return;
			}
			paint.Hidden = value == "true";
			return;
		}

		if ( field.StartsWith( "Prop" ) )
		{
			UseProp( look, paint, statement );
			return;
		}

		if ( field == "Speed" || field == "Bands" || field == "PatternScroll" || field == "PatternScale" || field == "Metalness" || field == "Roughness" || field == "Glow" )
		{
			var number = _code.Number( statement.Value );
			if ( float.IsNaN( number ) )
			{
				_code.Fail( line, field + " takes a number" );
				return;
			}
			if ( field == "Speed" ) paint.Speed = Math.Clamp( number, 0.01f, PicassoSkinAnimator.MaxSpeed );
			else if ( field == "Bands" ) paint.Bands = Math.Clamp( (int)MathF.Round( number ), PicassoSkinAnimator.MinBands, PicassoSkinAnimator.MaxBands );
			else if ( field == "PatternScroll" ) paint.PatternScroll = Math.Clamp( number, -MaxScroll, MaxScroll );
			else if ( field == "PatternScale" ) paint.PatternScale = Math.Clamp( number, MinScale, MaxScale );
			else if ( field == "Metalness" ) paint.Metalness = Math.Clamp( number, 0f, 1f );
			else if ( field == "Roughness" ) paint.Roughness = Math.Clamp( number, 0f, 1f );
			else paint.Glow = Math.Clamp( number, 0f, 1f );
			return;
		}

		_code.Fail( line, "unknown field '" + field + "': use " + Fields );
	}

	/// <summary>The fields a skin sets on the whole item or a part, as an error lists them.</summary>
	public const string Fields = "Color, Finish, Metalness, Roughness, Glow, Pattern, PatternColor, PatternScale, PatternScroll, Motion, Speed, Bands, Palette, or for parts only Hidden, Prop, PropOffset, PropAngles and PropScale";

	/// <summary>How far a prop sits from its part's middle, inches along each axis at most.</summary>
	public const float MaxPropOffset = 32f;
	/// <summary>The smallest and largest a prop is drawn, times its fitted size.</summary>
	public const float MinPropScale = 0.1f;
	public const float MaxPropScale = 8f;

	// Part( "x" ).Prop, .PropOffset, .PropAngles or .PropScale
	void UseProp( PicassoItemLook look, PicassoItemPaint paint, PicassoItemCodeStatement statement )
	{
		var line = statement.Line;
		var field = statement.Field;
		if ( statement.Target != "Part" )
		{
			_code.Fail( line, "only a part takes a prop: Part( \"Magazine\" ).Prop = \"Soda can\"" );
			return;
		}
		if ( field == "Prop" )
		{
			var text = _code.Text( statement.Value );
			var name = text is null ? "" : text.Trim() == "" ? "" : PicassoItemProps.Find( text );
			if ( text is null || (text.Trim() != "" && name == "") )
			{
				_code.Fail( line, "Prop takes one of \"" + string.Join( "\", \"", PicassoItemProps.Names() ) + "\"" );
				return;
			}
			if ( name != "" && paint.Prop == "" && look.PropCount() >= PicassoItemLook.MaxProps )
			{
				_code.Fail( line, "a skin replaces at most " + PicassoItemLook.MaxProps + " parts with props" );
				return;
			}
			paint.Prop = name;
			return;
		}
		if ( field == "PropOffset" || field == "PropAngles" )
		{
			var offset = field == "PropOffset";
			var numbers = _code.Triple( statement.Value, offset ? "Vector3" : "Angles" );
			if ( numbers is null )
			{
				_code.Fail( line, offset ? "PropOffset takes new Vector3( x, y, z ) in inches" : "PropAngles takes new Angles( pitch, yaw, roll ) in degrees" );
				return;
			}
			if ( offset )
			{
				paint.PropX = Math.Clamp( numbers[0], -MaxPropOffset, MaxPropOffset );
				paint.PropY = Math.Clamp( numbers[1], -MaxPropOffset, MaxPropOffset );
				paint.PropZ = Math.Clamp( numbers[2], -MaxPropOffset, MaxPropOffset );
				return;
			}
			paint.PropPitch = Degrees( numbers[0] );
			paint.PropYaw = Degrees( numbers[1] );
			paint.PropRoll = Degrees( numbers[2] );
			return;
		}
		if ( field == "PropScale" )
		{
			var number = _code.Number( statement.Value );
			if ( float.IsNaN( number ) )
			{
				_code.Fail( line, "PropScale takes a number" );
				return;
			}
			paint.PropScale = Math.Clamp( number, MinPropScale, MaxPropScale );
			return;
		}
		_code.Fail( line, "unknown field '" + field + "': use " + Fields );
	}

	/// <summary>An angle from -180 to 180 degrees, the same turn as <paramref name="degrees"/>.</summary>
	public static float Degrees( float degrees )
	{
		var turned = degrees % 360f;
		if ( turned > 180f ) turned -= 360f;
		if ( turned <= -180f ) turned += 360f;
		return turned;
	}

	const float MaxScroll = 4f;
	/// <summary>The smallest and largest a pattern's tiles are scaled.</summary>
	public const float MinScale = 0.25f;
	public const float MaxScale = 8f;

	const string StickerExample = "Sticker( \"Picasso holo\" ).At( 4.2, 0, 1.5, 0, 0, 1 ).Size( 2.5 )";

	// One sticker from Sticker( "name" ).At( … ).Size( … ) and its other calls
	void UseSticker( PicassoItemLook look, PicassoItemCodeStatement statement )
	{
		var line = statement.Line;
		var calls = _code.Calls( statement.Text );
		if ( calls is null || calls.Count == 0 || calls[0].Field != "Sticker" )
		{
			_code.Fail( line, "write a sticker as " + StickerExample );
			return;
		}
		var name = _code.Text( calls[0].Value );
		if ( name is null || name.Trim() == "" )
		{
			_code.Fail( line, "write plain values here: Sticker( \"name\" ) takes the design's name in quotes" );
			return;
		}

		var sticker = new PicassoStickerPlacement();
		sticker.Sticker = name.Trim();
		sticker.Target = PicassoStickerPlacement.TargetWeapon;
		sticker.Key = "";
		var placed = false;
		var sized = false;
		for ( int i = 1; i < calls.Count; i++ )
		{
			var call = calls[i].Field;
			var args = _code.Arguments( calls[i].Value );
			foreach ( var arg in args )
			{
				if ( _code.Plain( arg ) ) continue;
				_code.Fail( line, "write plain values here: " + call + "( … ) takes numbers or a name in quotes" );
				return;
			}

			if ( call == "Mirror" )
			{
				if ( args.Count != 0 )
				{
					_code.Fail( line, "Mirror() takes nothing" );
					return;
				}
				sticker.Mirror = true;
				continue;
			}
			if ( call == "Material" )
			{
				var material = args.Count == 1 ? _code.Text( args[0] ) : null;
				var index = material is null ? -1 : PicassoStickerMaterials.Find( material );
				if ( index < 0 )
				{
					_code.Fail( line, "Material( … ) takes one of \"" + PicassoStickerMaterials.Names.Replace( " ", "\", \"" ) + "\"" );
					return;
				}
				sticker.Material = index;
				continue;
			}
			if ( call == "Tint" )
			{
				var tint = args.Count == 1 ? _code.Colour( args[0] ) : null;
				if ( tint is null )
				{
					_code.Fail( line, "Tint( … ) takes a colour, like Color.Parse( \"#ffcc00\" )" );
					return;
				}
				sticker.Tint = tint;
				continue;
			}

			var count = call == "At" ? 6 : 1;
			if ( call != "At" && call != "Size" && call != "Turn" && call != "Wear" && call != "Seed" )
			{
				_code.Fail( line, "a sticker doesn't have '" + call + "': use At, Size, Turn, Wear, Mirror, Material, Tint or Seed" );
				return;
			}
			if ( args.Count != count )
			{
				_code.Fail( line, call == "At" ? "At( … ) takes a point and its outward normal: At( x, y, z, nx, ny, nz )" : call + "( … ) takes one number" );
				return;
			}
			var numbers = new List<float>();
			foreach ( var arg in args )
			{
				var number = _code.Number( arg );
				if ( float.IsNaN( number ) )
				{
					_code.Fail( line, call + "( … ) takes numbers" );
					return;
				}
				numbers.Add( number );
			}

			if ( call == "At" )
			{
				sticker.Px = numbers[0];
				sticker.Py = numbers[1];
				sticker.Pz = numbers[2];
				sticker.Nx = numbers[3];
				sticker.Ny = numbers[4];
				sticker.Nz = numbers[5];
				placed = true;
			}
			else if ( call == "Size" )
			{
				sticker.Size = Math.Clamp( numbers[0], PicassoStickerPlacement.MinSize, PicassoStickerPlacement.MaxSize );
				sized = true;
			}
			else if ( call == "Turn" ) sticker.Turn = numbers[0];
			else if ( call == "Wear" ) sticker.Wear = Math.Clamp( numbers[0], 0f, 1f );
			else
			{
				if ( numbers[0] != MathF.Floor( numbers[0] ) || MathF.Abs( numbers[0] ) > 1000000000f )
				{
					_code.Fail( line, "Seed( … ) takes a whole number" );
					return;
				}
				sticker.Seed = (int)numbers[0];
			}
		}

		if ( !placed || !sized )
		{
			_code.Fail( line, "a sticker needs .At( x, y, z, nx, ny, nz ) and .Size( inches ): " + StickerExample );
			return;
		}
		var clean = sticker.Sanitized();
		if ( clean is null )
		{
			_code.Fail( line, "a sticker's normal (the last three numbers of At) can't be 0, 0, 0" );
			return;
		}
		if ( look.Stickers.Count >= PicassoItemLook.MaxStickers )
		{
			_code.Fail( line, "a skin carries at most " + PicassoItemLook.MaxStickers + " stickers" );
			return;
		}
		look.Stickers.Add( clean );
	}

	/// <summary>One sticker as a statement, without its line end; "" for one that can't be written (a packed design).</summary>
	public string WriteSticker( PicassoStickerPlacement sticker )
	{
		if ( sticker is null || sticker.Packed || string.IsNullOrEmpty( sticker.Sticker ) ) return "";
		var code = "Sticker( " + _code.Quote( sticker.Sticker ) + " ).At( " + _code.Write( sticker.Px ) + ", " + _code.Write( sticker.Py ) + ", "
			+ _code.Write( sticker.Pz ) + ", " + _code.Write( sticker.Nx ) + ", " + _code.Write( sticker.Ny ) + ", " + _code.Write( sticker.Nz )
			+ " ).Size( " + _code.Write( sticker.Size ) + " )";
		if ( sticker.Turn != 0f ) code += ".Turn( " + _code.Write( sticker.Turn ) + " )";
		if ( sticker.Wear > 0f ) code += ".Wear( " + _code.Write( sticker.Wear ) + " )";
		if ( sticker.Mirror ) code += ".Mirror()";
		if ( sticker.Material >= 0 ) code += ".Material( " + _code.Quote( PicassoStickerMaterials.NameOf( sticker.Material ) ) + " )";
		if ( PicassoStickerMaterials.IsColour( sticker.Tint ) ) code += ".Tint( " + _code.WriteColour( sticker.Tint ) + " )";
		if ( sticker.Seed != 0 ) code += ".Seed( " + sticker.Seed + " )";
		return code;
	}

	// The valid colours of a palette, normalised, at most eight
	string Palette( string text, int line )
	{
		var kept = new List<string>();
		foreach ( var word in text.Split( ' ' ) )
		{
			if ( word == "" ) continue;
			var hex = _code.Hex( word );
			if ( hex is null ) _code.Fail( line, "'" + word + "' isn't a colour like #ff3333" );
			else if ( kept.Count < PicassoSkinFrame.MaxPalette ) kept.Add( hex );
		}
		return string.Join( " ", kept );
	}

	/// <summary>
	/// <paramref name="source"/> with the effect <paramref name="from"/> attached as <paramref name="to"/> instead (an
	/// imported effect the library already had under another name); the code as it was when it doesn't attach it.
	/// </summary>
	public string RenameEffect( string source, string from, string to )
	{
		if ( string.IsNullOrEmpty( source ) || from == to || string.IsNullOrEmpty( to ) ) return source ?? "";
		var look = Read( source );
		var at = look.Effects.IndexOf( from );
		if ( at < 0 ) return source;
		if ( look.Effects.Contains( to ) ) look.Effects.RemoveAt( at );
		else look.Effects[at] = to;
		return Rewrite( source, look );
	}

	PicassoPaintTools _tools = new PicassoPaintTools();

	// One brush stroke from Paint( … )'s arguments; null (with the mistake noted) when they don't read
	PicassoItemPaintStroke Stroke( string value, int line )
	{
		var args = _code.Arguments( value );
		var tool = args.Count > 0 ? ToolOf( args[0] ) : "";
		if ( tool == "" )
		{
			_code.Fail( line, "Paint( … ) starts with a tool: Brush.Brush, Brush.Airbrush, Brush.Spray, Brush.Marker, Brush.Glow, Brush.Eraser or Brush.Fill" );
			return null;
		}
		var colour = args.Count > 1 ? _code.Colour( args[1] ) : null;
		if ( colour is null )
		{
			_code.Fail( line, "Paint( … )'s second value is a colour, like Color.Parse( \"#e11103\" )" );
			return null;
		}

		var stroke = new PicassoItemPaintStroke();
		stroke.Tool = tool;
		stroke.Colour = colour;
		if ( stroke.Fills )
		{
			if ( args.Count != 2 && args.Count != 4 )
			{
				_code.Fail( line, "a fill takes the tool and the colour, then maybe its finish and opacity: Paint( Brush.Fill, Color.Parse( \"#…\" ), \"Metal\", 0.8 )" );
				return null;
			}
			return args.Count == 2 || Edits( stroke, args, 2, false, line ) ? stroke : null;
		}

		if ( args.Count != 5 && args.Count != 8 )
		{
			_code.Fail( line, "a stroke takes 5 values, then maybe 3 more: Paint( tool, colour, softness, seed, \"points\"[, finish, opacity, size] )" );
			return null;
		}
		var softness = _code.Number( args[2] );
		var seed = _code.Number( args[3] );
		var points = _code.Text( args[4] );
		if ( float.IsNaN( softness ) || softness < 0f || softness > 1f )
		{
			_code.Fail( line, "a stroke's softness is a number from 0 to 1" );
			return null;
		}
		if ( float.IsNaN( seed ) || seed < 0f || seed > 1000000000f || seed != MathF.Floor( seed ) )
		{
			_code.Fail( line, "a stroke's seed is a whole number, 0 or more" );
			return null;
		}
		if ( points is null || points == "" || !PicassoItemPaintPoints.Valid( points ) )
		{
			_code.Fail( line, "a stroke's points are text in quotes, " + PicassoItemPaintPoints.Width + " letters, digits, - or _ a point" );
			return null;
		}
		stroke.Softness = softness;
		stroke.Seed = (int)seed;
		stroke.Points = points;
		return args.Count == 5 || Edits( stroke, args, 5, true, line ) ? stroke : null;
	}

	// A stroke's finish, opacity and (for a stroke, not a fill) size from args[first] on; false (the mistake noted) when they don't read
	bool Edits( PicassoItemPaintStroke stroke, List<string> args, int first, bool sized, int line )
	{
		var finish = _code.Text( args[first] );
		if ( finish is null || !PicassoPaintFinishes.Known( finish ) )
		{
			_code.Fail( line, "a stroke's finish is one of \"" + PicassoPaintFinishes.TitleList + "\"" );
			return false;
		}
		var opacity = _code.Number( args[first + 1] );
		if ( float.IsNaN( opacity ) || opacity < 0.05f || opacity > 1f )
		{
			_code.Fail( line, "a stroke's opacity is a number from 0.05 to 1" );
			return false;
		}
		stroke.Finish = PicassoPaintFinishes.Canonical( finish );
		stroke.Opacity = opacity;
		if ( !sized ) return true;
		var size = _code.Number( args[first + 2] );
		if ( float.IsNaN( size ) || size < 0.25f || size > 4f )
		{
			_code.Fail( line, "a stroke's size is a number from 0.25 to 4 (1 as painted)" );
			return false;
		}
		stroke.Scale = size;
		return true;
	}

	// The tool a value names (Brush.Spray, or "spray"), lower case; "" for none
	string ToolOf( string value )
	{
		var v = value.Trim();
		var text = _code.Text( v );
		var name = text is not null ? text : v.StartsWith( "Brush." ) ? v.Substring( 6 ).Trim() : "";
		name = name.ToLowerInvariant();
		foreach ( var tool in _tools.All )
			if ( tool.Name == name ) return name;
		return "";
	}

	/// <summary>How a tool is named in code: <c>Brush.Spray</c>.</summary>
	public static string ToolCode( string tool )
	{
		var name = tool ?? "";
		return name == "" ? "Brush.Brush" : "Brush." + char.ToUpperInvariant( name[0] ) + name.Substring( 1 );
	}

	/// <summary>One brush stroke as a statement on <paramref name="target"/> (<c>Part( "Front" )</c>), without its line end.</summary>
	public string WriteStroke( string target, PicassoItemPaintStroke stroke )
	{
		var head = target + ".Paint( " + ToolCode( stroke.Tool ) + ", " + _code.WriteColour( stroke.Colour );
		var edits = stroke.Edited ? ", " + _code.Quote( PicassoPaintFinishes.Title( stroke.Finish ) ) + ", " + _code.Write( stroke.Opacity ) : "";
		if ( stroke.Fills ) return head + edits + " )";
		if ( stroke.Edited ) edits += ", " + _code.Write( stroke.Scale );
		return head + ", " + _code.Write( stroke.Softness ) + ", " + stroke.Seed + ", " + _code.Quote( stroke.Points ?? "" ) + edits + " )";
	}

	/// <summary>
	/// <paramref name="look"/>'s look statements: the whole item, then each part (its strokes after its fields), then the
	/// stickers, then the effects; "" for a look that changes nothing. Its script isn't written (<see cref="Rewrite"/> keeps it).
	/// </summary>
	public string Write( PicassoItemLook look )
	{
		var code = new System.Text.StringBuilder();
		WritePaint( code, "Skin", look.Whole );

		foreach ( var part in look.Parts )
		{
			if ( part.IsEmpty ) continue;
			if ( code.Length > 0 ) code.Append( "\n" );
			WritePaint( code, "Part( " + _code.Quote( part.Name ) + " )", part );
		}

		var gap = code.Length > 0;
		foreach ( var sticker in look.Stickers )
		{
			var written = WriteSticker( sticker );
			if ( written == "" ) continue;
			if ( gap ) code.Append( "\n" );
			gap = false;
			code.Append( written + ";\n" );
		}

		if ( look.Effects.Count > 0 && code.Length > 0 ) code.Append( "\n" );
		foreach ( var effect in look.Effects ) code.Append( "Effects.Add( " + _code.Quote( effect ) + " );\n" );
		return code.ToString();
	}

	void WritePaint( System.Text.StringBuilder code, string target, PicassoItemPaint paint )
	{
		if ( paint.Colour != "" ) code.Append( target + ".Color = " + _code.WriteColour( paint.Colour ) + ";\n" );
		if ( paint.Finish != "" ) code.Append( target + ".Finish = " + _code.Quote( paint.Finish ) + ";\n" );
		if ( paint.Metalness >= 0f ) code.Append( target + ".Metalness = " + _code.Write( paint.Metalness ) + ";\n" );
		if ( paint.Roughness >= 0f ) code.Append( target + ".Roughness = " + _code.Write( paint.Roughness ) + ";\n" );
		if ( paint.Glow >= 0f ) code.Append( target + ".Glow = " + _code.Write( paint.Glow ) + ";\n" );
		if ( paint.Pattern != "" ) code.Append( target + ".Pattern = " + _code.Quote( paint.Pattern ) + ";\n" );
		if ( paint.PatternColour != "" ) code.Append( target + ".PatternColor = " + _code.WriteColour( paint.PatternColour ) + ";\n" );
		if ( paint.PatternScale != 0f ) code.Append( target + ".PatternScale = " + _code.Write( paint.PatternScale ) + ";\n" );
		if ( paint.PatternScroll != 0f ) code.Append( target + ".PatternScroll = " + _code.Write( paint.PatternScroll ) + ";\n" );
		if ( paint.Motion != "" ) code.Append( target + ".Motion = " + _code.Quote( paint.Motion ) + ";\n" );
		if ( paint.Speed != 0f ) code.Append( target + ".Speed = " + _code.Write( paint.Speed ) + ";\n" );
		if ( paint.Bands != 0 ) code.Append( target + ".Bands = " + paint.Bands + ";\n" );
		if ( paint.Palette != "" ) code.Append( target + ".Palette = " + _code.Quote( paint.Palette ) + ";\n" );
		if ( paint.Hidden ) code.Append( target + ".Hidden = true;\n" );
		if ( paint.Prop != "" )
		{
			code.Append( target + ".Prop = " + _code.Quote( paint.Prop ) + ";\n" );
			if ( paint.PropX != 0f || paint.PropY != 0f || paint.PropZ != 0f ) code.Append( target + ".PropOffset = " + _code.WriteTriple( "Vector3", paint.PropX, paint.PropY, paint.PropZ ) + ";\n" );
			if ( paint.PropPitch != 0f || paint.PropYaw != 0f || paint.PropRoll != 0f ) code.Append( target + ".PropAngles = " + _code.WriteTriple( "Angles", paint.PropPitch, paint.PropYaw, paint.PropRoll ) + ";\n" );
			if ( paint.PropScale != 0f ) code.Append( target + ".PropScale = " + _code.Write( paint.PropScale ) + ";\n" );
		}
		foreach ( var stroke in paint.Strokes ) code.Append( WriteStroke( target, stroke ) + ";\n" );
	}
}
