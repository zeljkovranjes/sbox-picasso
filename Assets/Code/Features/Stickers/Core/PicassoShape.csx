/// <summary>
/// A vector shape for stickers: a tree of primitives (rectangle, rounded rectangle, circle, ellipse, regular polygon,
/// star, a path of lines and curves, a stroked line, text in the built-in vector font, a stock outline) combined with
/// boolean operations (union, subtract, intersect, group), outline offsets (grow or shrink, for die-cut edges) and
/// strokes (a band round its outline), each with its own transforms (move, turn, scale, mirror) applied in the order
/// written. Units: the sticker's square from -1 to 1 each way, y up. Engine-free; drawn by <see cref="PicassoShapeRaster"/>,
/// written and read as code by <see cref="PicassoShapeCode"/>, packed by <see cref="PicassoShapePack"/>.
/// </summary>
public sealed class PicassoShape
{
	public const int KindEmpty = 0;
	public const int KindRect = 1;
	public const int KindRoundRect = 2;
	public const int KindCircle = 3;
	public const int KindEllipse = 4;
	public const int KindPolygon = 5;
	public const int KindStar = 6;
	public const int KindPath = 7;
	public const int KindLine = 8;
	public const int KindText = 9;
	public const int KindStock = 10;
	public const int KindUnion = 20;
	public const int KindSubtract = 21;
	public const int KindIntersect = 22;
	public const int KindGroup = 23;
	public const int KindOutline = 24;
	public const int KindStroke = 25;

	public const int OpMove = 1;
	public const int OpTurn = 2;
	public const int OpScale = 3;
	public const int OpMirror = 4;
	public const int OpFlip = 5;

	/// <summary>The most nodes a shape may have (every primitive and operation counts).</summary>
	public const int MostNodes = 96;
	/// <summary>The most transforms on one node.</summary>
	public const int MostTransforms = 16;
	/// <summary>The longest path text and the longest text a shape writes.</summary>
	public const int MostPathLength = 4096;
	public const int MostTextLength = 32;
	/// <summary>Sizes and offsets are held to this, in sticker units.</summary>
	public const float MostSize = 8f;

	public int Kind { get; set; }
	/// <summary>The primitive's numbers (sizes, sides, tips), or an operation's amount (outline offset, stroke width).</summary>
	public List<float> Numbers { get; set; } = new List<float>();
	/// <summary>A path's or line's path text, a text's letters, a stock outline's name.</summary>
	public string Text { get; set; } = "";
	/// <summary>A text's font ("Sans", "Bold", "Thin").</summary>
	public string Font { get; set; } = "";
	/// <summary>An operation's shapes, in order (subtract takes the rest away from the first).</summary>
	public List<PicassoShape> Children { get; set; } = new List<PicassoShape>();
	/// <summary>Transforms as triples (op, a, b), applied in order to this node and everything under it.</summary>
	public List<float> Transforms { get; set; } = new List<float>();

	// ---- Primitives

	public static PicassoShape Rect( float width, float height ) => Leaf( KindRect, width, height, 0f, 2 );
	public static PicassoShape RoundRect( float width, float height, float radius ) => Leaf( KindRoundRect, width, height, radius, 3 );
	public static PicassoShape Circle( float radius ) => Leaf( KindCircle, radius, 0f, 0f, 1 );
	public static PicassoShape Ellipse( float radiusX, float radiusY ) => Leaf( KindEllipse, radiusX, radiusY, 0f, 2 );
	public static PicassoShape Polygon( float sides, float radius ) => Leaf( KindPolygon, sides, radius, 0f, 2 );
	public static PicassoShape Star( float tips, float outer, float inner ) => Leaf( KindStar, tips, outer, inner, 3 );

	/// <summary>A filled path: <c>M x y</c>, <c>L x y</c>, <c>H x</c>, <c>V y</c>, <c>Q cx cy x y</c>, <c>C c1x c1y c2x c2y x y</c>, <c>Z</c> (lower case: relative).</summary>
	public static PicassoShape Path( string path )
	{
		var shape = new PicassoShape();
		shape.Kind = KindPath;
		shape.Text = path ?? "";
		return shape;
	}

	/// <summary>A path drawn as a line <paramref name="width"/> wide (round ends and joins), not filled.</summary>
	public static PicassoShape Line( string path, float width )
	{
		var shape = Path( path );
		shape.Kind = KindLine;
		shape.Numbers.Add( width );
		return shape;
	}

	/// <summary>Text in the built-in vector font, fitted 1.8 wide (at most 0.7 tall), centred.</summary>
	public static PicassoShape Lettering( string text, string font )
	{
		var shape = new PicassoShape();
		shape.Kind = KindText;
		shape.Text = text ?? "";
		shape.Font = PicassoShapeFont.Known( font );
		return shape;
	}

	/// <summary>A stock outline by name (see <see cref="PicassoShapeStock"/>).</summary>
	public static PicassoShape Stock( string name )
	{
		var shape = new PicassoShape();
		shape.Kind = KindStock;
		shape.Text = name ?? "";
		return shape;
	}

	/// <summary>Several shapes as one (their union), transformed together.</summary>
	public static PicassoShape Group( List<PicassoShape> shapes )
	{
		var shape = new PicassoShape();
		shape.Kind = KindGroup;
		foreach ( var child in shapes ) shape.Children.Add( child );
		return shape;
	}

	static PicassoShape Leaf( int kind, float a, float b, float c, int count )
	{
		var shape = new PicassoShape();
		shape.Kind = kind;
		shape.Numbers.Add( a );
		if ( count > 1 ) shape.Numbers.Add( b );
		if ( count > 2 ) shape.Numbers.Add( c );
		return shape;
	}

	// ---- Operations (each returns a new shape; this one is kept as it is)

	public PicassoShape Union( PicassoShape other ) => Combined( KindUnion, other );
	public PicassoShape Subtract( PicassoShape other ) => Combined( KindSubtract, other );
	public PicassoShape Intersect( PicassoShape other ) => Combined( KindIntersect, other );

	/// <summary>Grown (positive) or shrunk (negative) by <paramref name="amount"/> all round: a die-cut edge.</summary>
	public PicassoShape Outline( float amount ) => Around( KindOutline, amount );

	/// <summary>A band <paramref name="width"/> wide along its outline.</summary>
	public PicassoShape Stroke( float width ) => Around( KindStroke, width );

	public PicassoShape Move( float x, float y ) => Transformed( OpMove, x, y );
	public PicassoShape Turn( float degrees ) => Transformed( OpTurn, degrees, 0f );
	public PicassoShape ScaleBy( float x, float y ) => Transformed( OpScale, x, y );
	/// <summary>Mirrored left to right.</summary>
	public PicassoShape Mirror() => Transformed( OpMirror, 0f, 0f );
	/// <summary>Mirrored top to bottom.</summary>
	public PicassoShape Flip() => Transformed( OpFlip, 0f, 0f );

	PicassoShape Combined( int kind, PicassoShape other )
	{
		// a.Union( b ).Union( c ) stays one union of three, as long as nothing transforms the first union
		if ( Kind == kind && Transforms.Count == 0 && kind != KindSubtract )
		{
			var grown = Copy();
			grown.Children.Add( other.Copy() );
			return grown;
		}

		var shape = new PicassoShape();
		shape.Kind = kind;
		shape.Children.Add( Copy() );
		shape.Children.Add( other.Copy() );
		return shape;
	}

	PicassoShape Around( int kind, float amount )
	{
		var shape = new PicassoShape();
		shape.Kind = kind;
		shape.Numbers.Add( amount );
		shape.Children.Add( Copy() );
		return shape;
	}

	PicassoShape Transformed( int op, float a, float b )
	{
		var shape = Copy();
		shape.Transforms.Add( op );
		shape.Transforms.Add( a );
		shape.Transforms.Add( b );
		return shape;
	}

	/// <summary>A deep copy.</summary>
	public PicassoShape Copy()
	{
		var shape = new PicassoShape();
		shape.Kind = Kind;
		shape.Text = Text;
		shape.Font = Font;
		foreach ( var n in Numbers ) shape.Numbers.Add( n );
		foreach ( var t in Transforms ) shape.Transforms.Add( t );
		foreach ( var child in Children ) shape.Children.Add( child.Copy() );
		return shape;
	}

	/// <summary>Whether it is an operation over other shapes.</summary>
	public bool IsOperation() => Kind >= KindUnion;

	/// <summary>How many nodes it has, itself included.</summary>
	public int NodeCount()
	{
		var count = 1;
		foreach ( var child in Children ) count += child.NodeCount();
		return count;
	}

	/// <summary>The name a kind is written with in code (<c>Shape.Star</c> → "Star").</summary>
	public static string KindName( int kind )
	{
		switch ( kind )
		{
			case 1: return "Rect";
			case 2: return "RoundRect";
			case 3: return "Circle";
			case 4: return "Ellipse";
			case 5: return "Polygon";
			case 6: return "Star";
			case 7: return "Path";
			case 8: return "Line";
			case 9: return "Text";
			case 10: return "Stock";
			case 20: return "Union";
			case 21: return "Subtract";
			case 22: return "Intersect";
			case 23: return "Group";
			case 24: return "Outline";
			case 25: return "Stroke";
		}

		return "Empty";
	}

	/// <summary>
	/// A copy held to the limits: numbers finite and within <see cref="MostSize"/> (sides and tips 3 to 32), texts cut,
	/// transforms at most <see cref="MostTransforms"/> a node, and nothing past <see cref="MostNodes"/> nodes (an
	/// operation that loses all its shapes becomes empty).
	/// </summary>
	public PicassoShape Sanitized()
	{
		var left = new List<int>();
		left.Add( MostNodes );
		return SanitizedWithin( left );
	}

	PicassoShape SanitizedWithin( List<int> left )
	{
		var shape = new PicassoShape();
		if ( left[0] <= 0 ) return shape;
		left[0] = left[0] - 1;
		shape.Kind = KnownKind( Kind ) ? Kind : KindEmpty;
		shape.Font = PicassoShapeFont.Known( Font );
		shape.Text = Text ?? "";
		var mostText = shape.Kind == KindText ? MostTextLength : MostPathLength;
		if ( shape.Text.Length > mostText ) shape.Text = shape.Text.Substring( 0, mostText );
		for ( var i = 0; i < Numbers.Count && i < 3; i++ )
		{
			var n = Numbers[i];
			if ( float.IsNaN( n ) || float.IsInfinity( n ) ) n = 0f;
			if ( ( shape.Kind == KindPolygon || shape.Kind == KindStar ) && i == 0 ) n = Math.Clamp( (float)Math.Round( n ), 3f, 32f );
			else n = Math.Clamp( n, -MostSize, MostSize );
			shape.Numbers.Add( n );
		}

		for ( var i = 0; i + 2 < Transforms.Count && i < MostTransforms * 3; i += 3 )
		{
			var op = (int)Transforms[i];
			if ( op < OpMove || op > OpFlip ) continue;
			var a = Transforms[i + 1];
			var b = Transforms[i + 2];
			if ( float.IsNaN( a ) || float.IsInfinity( a ) ) a = 0f;
			if ( float.IsNaN( b ) || float.IsInfinity( b ) ) b = 0f;
			if ( op == OpTurn ) a = Math.Clamp( a, -3600f, 3600f );
			else
			{
				a = Math.Clamp( a, -MostSize, MostSize );
				b = Math.Clamp( b, -MostSize, MostSize );
			}

			shape.Transforms.Add( op );
			shape.Transforms.Add( a );
			shape.Transforms.Add( b );
		}

		if ( shape.IsOperation() )
		{
			foreach ( var child in Children )
			{
				if ( left[0] <= 0 ) break;
				shape.Children.Add( child.SanitizedWithin( left ) );
			}

			if ( shape.Children.Count == 0 ) shape.Kind = KindEmpty;
		}

		return shape;
	}

	static bool KnownKind( int kind ) => ( kind >= KindRect && kind <= KindStock ) || ( kind >= KindUnion && kind <= KindStroke );
}
