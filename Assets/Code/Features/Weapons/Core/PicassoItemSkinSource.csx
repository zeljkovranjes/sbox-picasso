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
/// Effects.Add( "Ember hands" );                   // an effect from your effects library
/// Part( "Front" ).Paint( Brush.Spray, Color.Parse( "#e11103" ), 0.5, 1907, "AbCdEf…" );  // a brush stroke
/// Part( "Grip" ).Paint( Brush.Fill, Color.Parse( "#295fc4" ) );                         // the whole part filled
/// </code>
/// <c>Skin.Tint</c> is read as <c>Skin.Color</c>. A brush stroke (painted in the Paint section) names its tool
/// (<c>Brush.Brush</c>, <c>Airbrush</c>, <c>Spray</c>, <c>Marker</c>, <c>Glow</c>, <c>Eraser</c>, <c>Fill</c>), its colour, its edge's
/// softness (0 to 1), the seed of its spray dots and its points (<see cref="PicassoItemPaintPoints"/>); strokes lie
/// in the order written, at most <see cref="PicassoItemLook.MostPaint"/> characters of them. The skin's name isn't in
/// its code, so the same look has the same fingerprint whatever it is called.
/// </summary>
public sealed class PicassoItemSkinSource
{
	PicassoItemCode _code = new PicassoItemCode();

	/// <summary>What the last <see cref="Read"/> couldn't use.</summary>
	public List<string> Errors => _code.Errors;

	public PicassoItemCode Code => _code;

	/// <summary>The look <paramref name="source"/> describes; statements it can't read are skipped (see <see cref="Errors"/>).</summary>
	public PicassoItemLook Read( string source )
	{
		var look = new PicassoItemLook();
		foreach ( var statement in _code.Read( source ) ) Use( look, statement );
		look.Tidy();
		return look;
	}

	void Use( PicassoItemLook look, PicassoItemCodeStatement statement )
	{
		var line = statement.Line;
		if ( statement.Target == "Effects" )
		{
			var name = _code.Text( statement.Value );
			if ( statement.Field != "Add" || !statement.IsCall || name is null )
			{
				_code.Fail( line, "write an effect as Effects.Add( \"name\" )" );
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

		if ( field == "Speed" || field == "Bands" || field == "PatternScroll" )
		{
			var number = _code.Number( statement.Value );
			if ( float.IsNaN( number ) )
			{
				_code.Fail( line, field + " takes a number" );
				return;
			}
			if ( field == "Speed" ) paint.Speed = Math.Clamp( number, 0.01f, PicassoSkinAnimator.MaxSpeed );
			else if ( field == "Bands" ) paint.Bands = Math.Clamp( (int)MathF.Round( number ), PicassoSkinAnimator.MinBands, PicassoSkinAnimator.MaxBands );
			else paint.PatternScroll = Math.Clamp( number, -MaxScroll, MaxScroll );
			return;
		}

		_code.Fail( line, "unknown field '" + field + "': use Color, Finish, Pattern, PatternColor, PatternScroll, Motion, Speed, Bands or Palette" );
	}

	const float MaxScroll = 4f;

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
		return Write( look );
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

	/// <summary><paramref name="look"/> as code: the whole item, then each part, then the effects; "" for a look that changes nothing.</summary>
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

		if ( look.Effects.Count > 0 && code.Length > 0 ) code.Append( "\n" );
		foreach ( var effect in look.Effects ) code.Append( "Effects.Add( " + _code.Quote( effect ) + " );\n" );
		return code.ToString();
	}

	void WritePaint( System.Text.StringBuilder code, string target, PicassoItemPaint paint )
	{
		if ( paint.Colour != "" ) code.Append( target + ".Color = " + _code.WriteColour( paint.Colour ) + ";\n" );
		if ( paint.Finish != "" ) code.Append( target + ".Finish = " + _code.Quote( paint.Finish ) + ";\n" );
		if ( paint.Pattern != "" ) code.Append( target + ".Pattern = " + _code.Quote( paint.Pattern ) + ";\n" );
		if ( paint.PatternColour != "" ) code.Append( target + ".PatternColor = " + _code.WriteColour( paint.PatternColour ) + ";\n" );
		if ( paint.PatternScroll != 0f ) code.Append( target + ".PatternScroll = " + _code.Write( paint.PatternScroll ) + ";\n" );
		if ( paint.Motion != "" ) code.Append( target + ".Motion = " + _code.Quote( paint.Motion ) + ";\n" );
		if ( paint.Speed != 0f ) code.Append( target + ".Speed = " + _code.Write( paint.Speed ) + ";\n" );
		if ( paint.Bands != 0 ) code.Append( target + ".Bands = " + paint.Bands + ";\n" );
		if ( paint.Palette != "" ) code.Append( target + ".Palette = " + _code.Quote( paint.Palette ) + ";\n" );
		foreach ( var stroke in paint.Strokes ) code.Append( WriteStroke( target, stroke ) + ";\n" );
	}
}
