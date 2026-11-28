/// <summary>
/// Shapes as code, C#-style and declarative (nothing runs), read from the effects language's tokens
/// (<see cref="PicassoFxLexer"/>) so they sit inside sticker and appearance code:
/// <code>
/// Shape.Rect( 1.6, 1 )  Shape.RoundRect( 1.6, 1, 0.2 )  Shape.Circle( 0.8 )  Shape.Ellipse( 0.9, 0.6 )
/// Shape.Polygon( 6, 0.9 )  Shape.Star( 5, 0.95, 0.4 )  Shape.Star( 5, 0.5 )      // tips, outer, inner (outer 1)
/// Shape.Path( "M 0 1 L 1 -1 L -1 -1 Z" )  Shape.Line( "M -1 0 Q 0 1 1 0", 0.1 )  Shape.Stock( "Skull" )
/// Shape.Text( "PICASSO", Font.Bold )  Text( "PICASSO", Font.Sans )  Shape.Group( a, b, c )
/// a.Union( b )  a.Subtract( b )  a.Intersect( b )  a.Outline( 0.08 )  a.Stroke( 0.04 )
/// a.Move( 0.2, -0.1 )  a.Turn( 30 )  a.Scale( 0.5 )  a.Scale( 1, 0.5 )  a.Mirror()  a.Flip()
/// </code>
/// A variable declared earlier (<c>var star = Shape.Star( 5, 0.5 );</c>, kept in <see cref="Variables"/>) stands for its
/// shape. Long texts may be joined with <c>+</c>. A mistake is reported with its line and column and thrown, so the
/// reader of the statement can skip it.
/// </summary>
public sealed class PicassoShapeCode
{
	public Dictionary<string, PicassoShape> Variables { get; set; } = new Dictionary<string, PicassoShape>();
	public List<PicassoFxError> Errors { get; set; } = new List<PicassoFxError>();
	/// <summary>The token being read.</summary>
	public int At { get; set; }

	List<PicassoFxToken> _tokens;
	PicassoAppearanceNumbers _numbers = new PicassoAppearanceNumbers();
	PicassoFxLexer _lexer = new PicassoFxLexer();

	/// <summary>Reads from these tokens on (<see cref="At"/> is set to 0).</summary>
	public void Begin( List<PicassoFxToken> tokens )
	{
		_tokens = tokens;
		At = 0;
	}

	/// <summary>Reads one shape on its own ("" or a mistake: null, with <see cref="Errors"/>).</summary>
	public PicassoShape Parse( string code )
	{
		Errors = new List<PicassoFxError>();
		if ( !_lexer.Read( code ?? "" ) )
		{
			Error( _lexer.Error.Line, _lexer.Error.Column, _lexer.Error.Message );
			return null;
		}

		Begin( _lexer.Tokens );
		try
		{
			var shape = Expression();
			if ( Peek().Kind != PicassoFxToken.End ) Fail( Peek(), "Expected the end of the shape" );
			return shape;
		}
		catch ( Exception )
		{
			return null;
		}
	}

	/// <summary>Whether the token at <paramref name="at"/> starts a shape (Shape., Text( or a shape variable).</summary>
	public bool Starts( int at )
	{
		var t = _tokens[at];
		if ( t.Kind != PicassoFxToken.Name ) return false;
		return t.Value == "Shape" || t.Value == "Text" || Variables.ContainsKey( t.Value );
	}

	/// <summary>Reads a shape expression and its method calls.</summary>
	public PicassoShape Expression()
	{
		var shape = Primary();
		while ( Peek().Is( "." ) )
		{
			Next();
			var method = Next();
			if ( method.Kind != PicassoFxToken.Name ) Fail( method, "Expected a shape method after '.': Union, Subtract, Intersect, Outline, Stroke, Move, Turn, Scale, Mirror, Flip" );
			shape = Method( shape, method );
		}

		if ( shape.NodeCount() > PicassoShape.MostNodes ) Fail( Peek(), $"A shape has at most {PicassoShape.MostNodes} parts" );
		return shape;
	}

	PicassoShape Primary()
	{
		var first = Next();
		if ( first.Is( "(" ) )
		{
			var inner = Expression();
			Expect( ")" );
			return inner;
		}

		if ( first.Kind == PicassoFxToken.Name && Variables.ContainsKey( first.Value ) ) return Variables[first.Value].Copy();
		if ( first.Is( "Text" ) ) return Make( first, "Text" );
		if ( !first.Is( "Shape" ) ) Fail( first, "A shape starts with Shape. (Shape.Circle( 0.8 ), Shape.Star( 5, 0.5 ), …) or Text( \"…\" )" );
		Expect( "." );
		var kind = Next();
		if ( kind.Kind != PicassoFxToken.Name ) Fail( kind, "Expected a shape after Shape." );
		return Make( kind, kind.Value );
	}

	PicassoShape Make( PicassoFxToken at, string kind )
	{
		Expect( "(" );
		switch ( kind )
		{
			case "Rect":
			{
				var w = Number(); Comma(); var h = Number(); Expect( ")" );
				return PicassoShape.Rect( w, h );
			}
			case "RoundRect":
			{
				var w = Number(); Comma(); var h = Number(); Comma(); var r = Number(); Expect( ")" );
				return PicassoShape.RoundRect( w, h, r );
			}
			case "Circle":
			{
				var r = Number(); Expect( ")" );
				return PicassoShape.Circle( r );
			}
			case "Ellipse":
			{
				var rx = Number(); Comma(); var ry = Number(); Expect( ")" );
				return PicassoShape.Ellipse( rx, ry );
			}
			case "Polygon":
			{
				var sides = Number(); Comma(); var r = Number(); Expect( ")" );
				return PicassoShape.Polygon( sides, r );
			}
			case "Star":
			{
				var tips = Number(); Comma(); var a = Number();
				if ( Peek().Is( ")" ) )
				{
					Next();
					return PicassoShape.Star( tips, 1f, a );
				}

				Comma(); var b = Number(); Expect( ")" );
				return PicassoShape.Star( tips, a, b );
			}
			case "Path":
			{
				var path = Text(); Expect( ")" );
				return Checked( at, PicassoShape.Path( path ) );
			}
			case "Line":
			{
				var path = Text(); Comma(); var w = Number(); Expect( ")" );
				return Checked( at, PicassoShape.Line( path, w ) );
			}
			case "Text":
			{
				var text = Text();
				var font = "Sans";
				if ( Peek().Is( "," ) )
				{
					Next();
					font = FontName();
				}

				Expect( ")" );
				if ( text.Length > PicassoShape.MostTextLength ) Fail( at, $"Text on a shape is at most {PicassoShape.MostTextLength} letters" );
				return PicassoShape.Lettering( text, font );
			}
			case "Stock":
			{
				var name = Text(); Expect( ")" );
				if ( PicassoShapeStock.CodeOf( name ) == "" ) Fail( at, $"No stock shape called \"{name}\": {PicassoShapeStock.Names}" );
				return PicassoShape.Stock( name );
			}
			case "Group":
			{
				var shapes = new List<PicassoShape>();
				shapes.Add( Expression() );
				while ( Peek().Is( "," ) )
				{
					Next();
					shapes.Add( Expression() );
				}

				Expect( ")" );
				return PicassoShape.Group( shapes );
			}
		}

		Fail( at, $"No shape called '{kind}': Rect, RoundRect, Circle, Ellipse, Polygon, Star, Path, Line, Text, Stock, Group" );
		return null;
	}

	PicassoShape Checked( PicassoFxToken at, PicassoShape shape )
	{
		var path = new PicassoShapePath();
		if ( !path.Read( shape.Text ) ) Fail( at, path.Error );
		return shape;
	}

	PicassoShape Method( PicassoShape shape, PicassoFxToken method )
	{
		Expect( "(" );
		switch ( method.Value )
		{
			case "Union":
			{
				var other = Expression(); Expect( ")" );
				return shape.Union( other );
			}
			case "Subtract":
			{
				var other = Expression(); Expect( ")" );
				return shape.Subtract( other );
			}
			case "Intersect":
			{
				var other = Expression(); Expect( ")" );
				return shape.Intersect( other );
			}
			case "Outline":
			{
				var d = Number(); Expect( ")" );
				return shape.Outline( d );
			}
			case "Stroke":
			{
				var w = Number(); Expect( ")" );
				return shape.Stroke( w );
			}
			case "Move":
			{
				var x = Number(); Comma(); var y = Number(); Expect( ")" );
				return shape.Move( x, y );
			}
			case "Turn":
			{
				var a = Number(); Expect( ")" );
				return shape.Turn( a );
			}
			case "Scale":
			{
				var x = Number();
				var y = x;
				if ( Peek().Is( "," ) )
				{
					Next();
					y = Number();
				}

				Expect( ")" );
				return shape.ScaleBy( x, y );
			}
			case "Mirror":
				Expect( ")" );
				return shape.Mirror();
			case "Flip":
				Expect( ")" );
				return shape.Flip();
		}

		Fail( method, $"Shapes have no '{method.Value}': Union, Subtract, Intersect, Outline, Stroke, Move, Turn, Scale, Mirror, Flip" );
		return null;
	}

	// ---- Values

	/// <summary>A number, with an optional minus.</summary>
	public float Number()
	{
		var t = Next();
		var negative = false;
		if ( t.Is( "-" ) )
		{
			negative = true;
			t = Next();
		}

		if ( t.Kind != PicassoFxToken.Number ) Fail( t, "Expected a number" );
		var value = (float)t.Amount;
		return negative ? -value : value;
	}

	/// <summary>A text in quotes; pieces may be joined with +.</summary>
	public string Text()
	{
		var t = Next();
		if ( t.Kind != PicassoFxToken.Text ) Fail( t, "Expected a text in quotes" );
		var text = t.Value;
		while ( Peek().Is( "+" ) )
		{
			Next();
			var more = Next();
			if ( more.Kind != PicassoFxToken.Text ) Fail( more, "Only texts join with + here" );
			text += more.Value;
		}

		return text;
	}

	string FontName()
	{
		var t = Next();
		if ( t.Kind == PicassoFxToken.Text ) return PicassoShapeFont.Known( t.Value );
		if ( !t.Is( "Font" ) ) Fail( t, "Expected a font: Font.Sans, Font.Bold or Font.Thin" );
		Expect( "." );
		var name = Next();
		if ( !name.Is( "Sans" ) && !name.Is( "Bold" ) && !name.Is( "Thin" ) ) Fail( name, "Fonts: Font.Sans, Font.Bold, Font.Thin" );
		return name.Value;
	}

	public void Comma() => Expect( "," );

	public PicassoFxToken Peek() => At < _tokens.Count ? _tokens[At] : _tokens[_tokens.Count - 1];

	public PicassoFxToken Next()
	{
		var t = Peek();
		if ( At < _tokens.Count - 1 ) At++;
		return t;
	}

	public void Expect( string symbol )
	{
		var t = Next();
		if ( !t.Is( symbol ) ) Fail( t, $"Expected '{symbol}'" );
	}

	public void Fail( PicassoFxToken at, string message )
	{
		Error( at.Line, at.Column, message );
		throw new Exception( message );
	}

	void Error( int line, int column, string message )
	{
		var error = new PicassoFxError();
		error.Line = line;
		error.Column = column;
		error.Message = message;
		Errors.Add( error );
	}

	// ---- Writing

	/// <summary>A shape as code (reads back to the same shape).</summary>
	public string Write( PicassoShape shape )
	{
		var s = Primitive( shape );
		var t = shape.Transforms;
		for ( var i = 0; i + 2 < t.Count; i += 3 )
		{
			int op = (int)t[i];
			if ( op == PicassoShape.OpMove ) s += $".Move( {N( t[i + 1] )}, {N( t[i + 2] )} )";
			else if ( op == PicassoShape.OpTurn ) s += $".Turn( {N( t[i + 1] )} )";
			else if ( op == PicassoShape.OpScale ) s += t[i + 1] == t[i + 2] ? $".Scale( {N( t[i + 1] )} )" : $".Scale( {N( t[i + 1] )}, {N( t[i + 2] )} )";
			else if ( op == PicassoShape.OpMirror ) s += ".Mirror()";
			else if ( op == PicassoShape.OpFlip ) s += ".Flip()";
		}

		return s;
	}

	string Primitive( PicassoShape shape )
	{
		var n = shape.Numbers;
		int kind = shape.Kind;
		switch ( kind )
		{
			case 1: return $"Shape.Rect( {Ns( n, 2 )} )";
			case 2: return $"Shape.RoundRect( {Ns( n, 3 )} )";
			case 3: return $"Shape.Circle( {Ns( n, 1 )} )";
			case 4: return $"Shape.Ellipse( {Ns( n, 2 )} )";
			case 5: return $"Shape.Polygon( {Ns( n, 2 )} )";
			case 6: return $"Shape.Star( {Ns( n, 3 )} )";
			case 7: return $"Shape.Path( {Quote( shape.Text )} )";
			case 8: return $"Shape.Line( {Quote( shape.Text )}, {Ns( n, 1 )} )";
			case 9: return $"Shape.Text( {Quote( shape.Text )}, Font.{PicassoShapeFont.Known( shape.Font )} )";
			case 10: return $"Shape.Stock( {Quote( shape.Text )} )";
			case 23:
			{
				var parts = new List<string>();
				foreach ( var child in shape.Children ) parts.Add( Write( child ) );
				return $"Shape.Group( {string.Join( ", ", parts )} )";
			}
			case 24: return $"{Inner( shape, 0 )}.Outline( {Ns( n, 1 )} )";
			case 25: return $"{Inner( shape, 0 )}.Stroke( {Ns( n, 1 )} )";
		}

		if ( kind == PicassoShape.KindUnion || kind == PicassoShape.KindSubtract || kind == PicassoShape.KindIntersect )
		{
			if ( shape.Children.Count == 0 ) return "Shape.Rect( 0, 0 )";
			var name = PicassoShape.KindName( kind );
			var s = Inner( shape, 0 );
			for ( var i = 1; i < shape.Children.Count; i++ ) s += $".{name}( {Write( shape.Children[i] )} )";
			// A subtract of several reads back as one subtract after another
			return s;
		}

		return "Shape.Rect( 0, 0 )";
	}

	// The first shape of an operation, bracketed when it is itself an operation of the same kind written as calls
	// (a.Union( b ).Subtract( c ) must not read as a.Union( b.Subtract( c ) ))
	string Inner( PicassoShape shape, int index )
	{
		if ( index >= shape.Children.Count ) return "Shape.Rect( 0, 0 )";
		var child = shape.Children[index];
		var text = Write( child );
		int kind = child.Kind;
		var chained = kind == PicassoShape.KindUnion || kind == PicassoShape.KindSubtract || kind == PicassoShape.KindIntersect;
		return chained && child.Transforms.Count == 0 && kind != shape.Kind ? "( " + text + " )" : text;
	}

	string Ns( List<float> n, int count )
	{
		var parts = new List<string>();
		for ( var i = 0; i < count; i++ ) parts.Add( N( i < n.Count ? n[i] : 0f ) );
		return string.Join( ", ", parts );
	}

	string N( float value ) => _numbers.Write( value );

	/// <summary>A text in quotes, escaped, long texts as pieces joined with + (the reader takes 256 at most a piece).</summary>
	public static string Quote( string text )
	{
		text = text ?? "";
		var pieces = new List<string>();
		var at = 0;
		do
		{
			var length = Math.Min( 200, text.Length - at );
			pieces.Add( "\"" + Escape( text.Substring( at, length ) ) + "\"" );
			at += length;
		}
		while ( at < text.Length );
		return string.Join( " + ", pieces );
	}

	static string Escape( string text ) => text.Replace( "\\", "\\\\" ).Replace( "\"", "\\\"" ).Replace( "\n", "\\n" ).Replace( "\t", "\\t" );
}
