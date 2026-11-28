/// <summary>
/// A sticker design as code (what the sticker editor shows, what the workshop and appearance code carry), C#-style and
/// declarative:
/// <code>
/// var star = Shape.Star( 5, 0.95, 0.4 );
/// Sticker.Name( "Lucky star" );
/// Sticker.Material( Material.Holo );   Sticker.Tint( "#ffffff" );   Sticker.Strength( 0.8 );   Sticker.Pattern( 1.5 );
/// Sticker.Flakes( 0.6 );   Sticker.Edge( 0.4 );   Sticker.Border( 0.06, "#ffffff" );
/// Sticker.Layer( star.Union( Shape.Circle( 0.3 ) ), "#e11103" ).Foil();
/// Sticker.Layer( Text( "PICASSO", Font.Bold ).Scale( 0.5 ).Move( 0, -0.7 ), "#ffffff" ).Opacity( 0.9 ).Back();
/// Sticker.On( Event.Shoot, React.Flash, 0.4 );   Sticker.On( Event.Key( "f" ), React.Material( Material.Gold ), 2 );
/// Sticker.On( Event.Hit, React.Effect( "Sparks", Along.Border ), 1 );   Sticker.On( Event.Jump, React.Colour( "#00ff88" ), 1 );
/// Sticker.Effect( "Sparks", Along.Border );   Sticker.Effect( "Glow", 0.2, -0.3 );
/// </code>
/// Calls chain (<c>Sticker.Name( "A" ).Material( Material.Gold );</c>); Foil, Back and Opacity apply to the layer just
/// added. Inside appearance code the receiver is a sticker variable instead of <c>Sticker</c> (see
/// <see cref="Calls"/>). Every mistake comes with its line and column.
/// </summary>
public sealed class PicassoStickerCode
{
	public const int MostLength = 24 * 1024;

	public PicassoShapeCode Shapes { get; private set; } = new PicassoShapeCode();
	public List<PicassoFxError> Errors => Shapes.Errors;

	PicassoFxLexer _lexer = new PicassoFxLexer();
	PicassoAppearanceNumbers _numbers = new PicassoAppearanceNumbers();
	PicassoStickerLayer _layer;

	/// <summary>Reads a design's own code ("Sticker." statements and shape variables).</summary>
	public PicassoStickerDesign Read( string code )
	{
		Shapes.Errors = new List<PicassoFxError>();
		Shapes.Variables = new Dictionary<string, PicassoShape>();
		var design = new PicassoStickerDesign();
		code = code ?? "";
		if ( code.Length > MostLength )
		{
			AddError( 1, 1, $"Sticker code is at most {MostLength / 1024} KB" );
			return design;
		}

		if ( !_lexer.Read( code ) )
		{
			AddError( _lexer.Error.Line, _lexer.Error.Column, _lexer.Error.Message );
			return design;
		}

		Shapes.Begin( _lexer.Tokens );
		while ( Shapes.Peek().Kind != PicassoFxToken.End && Errors.Count < 20 )
		{
			try
			{
				var first = Shapes.Peek();
				if ( first.Is( "var" ) ) Variable();
				else if ( first.Is( "Sticker" ) )
				{
					Shapes.Next();
					Calls( design );
				}
				else Shapes.Fail( first, "A sticker's code has shape variables (var star = Shape.Star( 5, 0.5 );) and Sticker. statements" );
				Shapes.Expect( ";" );
			}
			catch ( Exception )
			{
				Skip();
			}
		}

		return design;
	}

	/// <summary>Reads <c>var name = shape</c> at the current token (the ; is left).</summary>
	public void Variable()
	{
		Shapes.Expect( "var" );
		var name = Shapes.Next();
		if ( name.Kind != PicassoFxToken.Name || IsWord( name.Value ) ) Shapes.Fail( name, "Name the shape: var star = Shape.Star( 5, 0.5 );" );
		Shapes.Expect( "=" );
		Shapes.Variables[name.Value] = Shapes.Expression();
	}

	/// <summary>Reads a chain of design calls (<c>.Name( … ).Layer( … ).Foil()</c>) into <paramref name="design"/>.</summary>
	public void Calls( PicassoStickerDesign design )
	{
		_layer = null;
		if ( !Shapes.Peek().Is( "." ) ) Shapes.Fail( Shapes.Peek(), "Expected '.' and a call: Sticker.Layer( shape, \"#ffffff\" )" );
		while ( Shapes.Peek().Is( "." ) )
		{
			Shapes.Next();
			var call = Shapes.Next();
			if ( call.Kind != PicassoFxToken.Name ) Shapes.Fail( call, "Expected a call after '.'" );
			Call( design, call );
		}
	}

	void Call( PicassoStickerDesign design, PicassoFxToken call )
	{
		Shapes.Expect( "(" );
		switch ( call.Value )
		{
			case "Name":
				design.Name = Shapes.Text();
				if ( design.Name.Length > PicassoStickerDesign.MostNameLength ) Shapes.Fail( call, $"A sticker's name is at most {PicassoStickerDesign.MostNameLength} letters" );
				break;
			case "Material":
				design.Material = MaterialValue();
				break;
			case "Tint":
				design.Tint = Colour();
				break;
			case "Strength":
				design.Strength = Ranged( 0f, 1f );
				break;
			case "Pattern":
				design.Pattern = Ranged( 0.25f, 4f );
				break;
			case "Flakes":
				design.Flakes = Ranged( 0f, 1f );
				break;
			case "Edge":
				design.Edge = Ranged( 0f, 1f );
				break;
			case "Border":
				design.Border = Ranged( 0f, PicassoStickerDesign.MostBorder );
				Shapes.Comma();
				design.BorderColour = Colour();
				break;
			case "Layer":
			{
				if ( design.Layers.Count >= PicassoStickerDesign.MostLayers ) Shapes.Fail( call, $"A sticker has at most {PicassoStickerDesign.MostLayers} layers" );
				var shape = Shapes.Expression();
				Shapes.Comma();
				_layer = design.AddLayer( shape, Colour() );
				break;
			}
			case "Foil":
				NeedLayer( call ).Foil = true;
				break;
			case "Back":
				NeedLayer( call ).Back = true;
				break;
			case "Opacity":
			{
				var layer = NeedLayer( call );
				layer.Opacity = Ranged( 0f, 1f );
				break;
			}
			case "On":
				if ( design.Reactions.Count >= PicassoStickerDesign.MostReactions ) Shapes.Fail( call, $"A sticker has at most {PicassoStickerDesign.MostReactions} reactions" );
				design.Reactions.Add( Reaction() );
				break;
			case "Effect":
			{
				if ( design.Effects.Count >= PicassoStickerDesign.MostEffects ) Shapes.Fail( call, $"A sticker wears at most {PicassoStickerDesign.MostEffects} effects" );
				var attach = new PicassoStickerAttach();
				attach.Effect = Shapes.Text();
				Shapes.Comma();
				if ( Shapes.Peek().Is( "Along" ) )
				{
					Along();
					attach.Border = true;
				}
				else
				{
					attach.X = Shapes.Number();
					Shapes.Comma();
					attach.Y = Shapes.Number();
				}

				design.Effects.Add( attach );
				break;
			}
			default:
				Shapes.Fail( call, $"Stickers have no '{call.Value}': Name, Material, Tint, Strength, Pattern, Flakes, Edge, Border, Layer, Foil, Back, Opacity, On, Effect" );
				break;
		}

		Shapes.Expect( ")" );
	}

	PicassoStickerLayer NeedLayer( PicassoFxToken call )
	{
		if ( _layer is null ) Shapes.Fail( call, $"{call.Value}() follows a Layer( … ) in the same statement" );
		return _layer;
	}

	PicassoStickerReaction Reaction()
	{
		var reaction = new PicassoStickerReaction();
		var e = Shapes.Next();
		if ( !e.Is( "Event" ) ) Shapes.Fail( e, "Expected an event: Event.Shoot, Event.Hit, Event.Key( \"f\" ), …" );
		Shapes.Expect( "." );
		var name = Shapes.Next();
		if ( !PicassoStickerReaction.IsEvent( name.Value ) ) Shapes.Fail( name, $"Events: {PicassoStickerReaction.Events}" );
		reaction.Event = name.Value;
		if ( name.Value == "Key" )
		{
			Shapes.Expect( "(" );
			var key = Shapes.Text().ToLowerInvariant();
			if ( key.Length != 1 || !( ( key[0] >= 'a' && key[0] <= 'z' ) || ( key[0] >= '0' && key[0] <= '9' ) ) ) Shapes.Fail( name, "A key is one letter or digit: Event.Key( \"f\" )" );
			reaction.Key = key;
			Shapes.Expect( ")" );
		}

		Shapes.Comma();
		var r = Shapes.Next();
		if ( !r.Is( "React" ) ) Shapes.Fail( r, "Expected what happens: React.Flash, React.Glow, React.BorderRun, React.Material( … ), React.Colour( … ), React.Effect( … )" );
		Shapes.Expect( "." );
		var action = Shapes.Next();
		if ( !PicassoStickerReaction.IsAction( action.Value ) ) Shapes.Fail( action, $"Reactions: {PicassoStickerReaction.Actions}" );
		reaction.Action = action.Value;
		if ( action.Value == "Material" || action.Value == "Colour" || action.Value == "Effect" )
		{
			Shapes.Expect( "(" );
			if ( action.Value == "Material" ) reaction.Value = PicassoStickerMaterials.NameOf( MaterialValue() );
			else if ( action.Value == "Colour" ) reaction.Value = Colour();
			else
			{
				reaction.Value = Shapes.Text();
				if ( Shapes.Peek().Is( "," ) )
				{
					Shapes.Next();
					Along();
					reaction.Border = true;
				}
			}

			Shapes.Expect( ")" );
		}

		Shapes.Comma();
		reaction.Seconds = Ranged( 0.05f, PicassoStickerReaction.MostSeconds );
		return reaction;
	}

	void Along()
	{
		Shapes.Expect( "Along" );
		Shapes.Expect( "." );
		var t = Shapes.Next();
		if ( !t.Is( "Border" ) ) Shapes.Fail( t, "Along.Border runs the effect round the sticker's border" );
	}

	int MaterialValue()
	{
		var t = Shapes.Next();
		string name;
		if ( t.Kind == PicassoFxToken.Text ) name = t.Value;
		else
		{
			if ( !t.Is( "Material" ) ) Shapes.Fail( t, "Expected a material: Material.Holo" );
			Shapes.Expect( "." );
			name = Shapes.Next().Value;
		}

		var material = PicassoStickerMaterials.Find( name );
		if ( material < 0 ) Shapes.Fail( t, $"Materials: {PicassoStickerMaterials.Names}" );
		return material;
	}

	string Colour()
	{
		var t = Shapes.Peek();
		string text;
		if ( t.Is( "Color" ) )
		{
			Shapes.Next();
			Shapes.Expect( "." );
			var parse = Shapes.Next();
			if ( !parse.Is( "Parse" ) ) Shapes.Fail( parse, "Write a colour as \"#e11103\" or Color.Parse( \"#e11103\" )" );
			Shapes.Expect( "(" );
			text = Shapes.Text();
			Shapes.Expect( ")" );
		}
		else text = Shapes.Text();

		if ( !PicassoStickerMaterials.IsColour( text ) ) Shapes.Fail( t, "A colour is \"#rrggbb\"" );
		return text.ToLowerInvariant();
	}

	float Ranged( float low, float high )
	{
		var t = Shapes.Peek();
		var value = Shapes.Number();
		if ( value < low || value > high ) Shapes.Fail( t, $"Between {_numbers.Write( low )} and {_numbers.Write( high )}" );
		return value;
	}

	void Skip()
	{
		var depth = 0;
		while ( Shapes.Peek().Kind != PicassoFxToken.End )
		{
			var t = Shapes.Next();
			if ( t.Is( "(" ) ) depth++;
			else if ( t.Is( ")" ) ) depth--;
			else if ( t.Is( ";" ) && depth <= 0 ) return;
		}
	}

	void AddError( int line, int column, string message )
	{
		var error = new PicassoFxError();
		error.Line = line;
		error.Column = column;
		error.Message = message;
		Errors.Add( error );
	}

	static bool IsWord( string name ) => " Sticker Shape Text Font Material Event React Along Color var new ".Contains( " " + name + " " );

	// ---- Writing

	/// <summary>A design as code, each call a statement on <paramref name="receiver"/> ("Sticker" for its own code).</summary>
	public string Write( PicassoStickerDesign design, string receiver )
	{
		var lines = new List<string>();
		lines.Add( $"{receiver}.Name( {PicassoShapeCode.Quote( design.Name )} );" );
		if ( design.Material != 0 ) lines.Add( $"{receiver}.Material( Material.{PicassoStickerMaterials.NameOf( design.Material )} );" );
		if ( design.Tint != "#ffffff" ) lines.Add( $"{receiver}.Tint( \"{design.Tint}\" );" );
		if ( design.Strength != 1f ) lines.Add( $"{receiver}.Strength( {N( design.Strength )} );" );
		if ( design.Pattern != 1f ) lines.Add( $"{receiver}.Pattern( {N( design.Pattern )} );" );
		if ( design.Flakes != 0.5f ) lines.Add( $"{receiver}.Flakes( {N( design.Flakes )} );" );
		if ( design.Edge != 0.3f ) lines.Add( $"{receiver}.Edge( {N( design.Edge )} );" );
		if ( design.Border != 0f || design.BorderColour != "#ffffff" ) lines.Add( $"{receiver}.Border( {N( design.Border )}, \"{design.BorderColour}\" );" );
		foreach ( var layer in design.Layers )
		{
			var line = $"{receiver}.Layer( {Shapes.Write( layer.Shape )}, \"{layer.Colour}\" )";
			if ( layer.Foil ) line += ".Foil()";
			if ( layer.Back ) line += ".Back()";
			if ( layer.Opacity != 1f ) line += $".Opacity( {N( layer.Opacity )} )";
			lines.Add( line + ";" );
		}

		foreach ( var r in design.Reactions )
		{
			var e = r.Event == "Key" ? $"Event.Key( {PicassoShapeCode.Quote( r.Key )} )" : "Event." + r.Event;
			var a = "React." + r.Action;
			if ( r.Action == "Material" ) a += $"( Material.{PicassoStickerMaterials.NameOf( PicassoStickerMaterials.Find( r.Value ) )} )";
			else if ( r.Action == "Colour" ) a += $"( \"{r.Value}\" )";
			else if ( r.Action == "Effect" ) a += r.Border ? $"( {PicassoShapeCode.Quote( r.Value )}, Along.Border )" : $"( {PicassoShapeCode.Quote( r.Value )} )";
			lines.Add( $"{receiver}.On( {e}, {a}, {N( r.Seconds )} );" );
		}

		foreach ( var effect in design.Effects )
		{
			var where = effect.Border ? "Along.Border" : $"{N( effect.X )}, {N( effect.Y )}";
			lines.Add( $"{receiver}.Effect( {PicassoShapeCode.Quote( effect.Effect )}, {where} );" );
		}

		return string.Join( "\n", lines ) + "\n";
	}

	string N( float value ) => _numbers.Write( value );
}
