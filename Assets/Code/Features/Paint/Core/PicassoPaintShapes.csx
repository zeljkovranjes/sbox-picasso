/// <summary>
/// The shapes Paint draws, worked out as a stroke's points (<see cref="PicassoItemPaintPoints"/>) on a canvas: Line and
/// Curve (open; a curve passes through its bend point), and the closed Rectangle, Rounded rectangle, Ellipse, Triangle,
/// Polygon (3 to 12 sides), Star (3 to 12 points), Arrow (a block arrow from its tail to its tip) and Heart. A box shape
/// fills the box between the two corners dragged; the line, curve and arrow run from the first to the second. A closed
/// shape's last point is its first again, so the outline tool joins it round and the solid tool knows it is closed
/// (<see cref="PicassoPaintStrokeRun"/>). Points are kept inside the canvas (no wrapping round). Engine-free.
/// </summary>
public static class PicassoPaintShapes
{
	public const string Line = "line";
	public const string Curve = "curve";
	public const string Rectangle = "rectangle";
	public const string Rounded = "rounded";
	public const string Ellipse = "ellipse";
	public const string Triangle = "triangle";
	public const string Polygon = "polygon";
	public const string Star = "star";
	public const string Arrow = "arrow";
	public const string Heart = "heart";

	public const int MinSides = 3;
	public const int MaxSides = 12;
	// Points round the round shapes, and a curve's
	const int RoundPoints = 48;
	const int CurvePoints = 24;
	const int CornerPoints = 6;
	// A star's inner corners against its outer ones
	const float StarInner = 0.45f;

	/// <summary>Every shape, in the order the tool column shows them.</summary>
	public static List<string> Kinds()
	{
		return new List<string> { Line, Curve, Rectangle, Rounded, Ellipse, Triangle, Polygon, Star, Arrow, Heart };
	}

	/// <summary>A shape's name for players.</summary>
	public static string Title( string kind )
	{
		switch ( kind )
		{
			case "line": return "Line";
			case "curve": return "Curve";
			case "rectangle": return "Rectangle";
			case "rounded": return "Rounded rectangle";
			case "ellipse": return "Ellipse";
			case "triangle": return "Triangle";
			case "polygon": return "Polygon";
			case "star": return "Star";
			case "arrow": return "Arrow";
			case "heart": return "Heart";
		}
		return "Shape";
	}

	/// <summary>Whether the shape is known.</summary>
	public static bool Known( string kind ) => Kinds().Contains( kind ?? "" );

	/// <summary>Whether it is open (a line or curve: never filled).</summary>
	public static bool Open( string kind ) => kind == Line || kind == Curve;

	/// <summary>Whether it runs from the first point to the second (line, curve, arrow) rather than filling a box.</summary>
	public static bool Directed( string kind ) => kind == Line || kind == Curve || kind == Arrow;

	/// <summary>Whether its corners can be counted (polygon sides, star points).</summary>
	public static bool Counted( string kind ) => kind == Polygon || kind == Star;

	/// <summary>
	/// The second point held to an even shape (Shift): a box shape's box made square, a directed shape's direction kept
	/// to the nearest eighth of a turn. <paramref name="axis"/> 0 gives u, 1 gives v.
	/// </summary>
	public static float Constrained( string kind, float au, float av, float bu, float bv, int axis )
	{
		var du = bu - au;
		var dv = bv - av;
		if ( Directed( kind ) )
		{
			var length = MathF.Sqrt( du * du + dv * dv );
			var angle = MathF.Atan2( dv, du );
			var eighth = MathF.PI / 4f;
			angle = MathF.Round( angle / eighth ) * eighth;
			return axis == 0 ? au + MathF.Cos( angle ) * length : av + MathF.Sin( angle ) * length;
		}
		var side = MathF.Max( MathF.Abs( du ), MathF.Abs( dv ) );
		return axis == 0 ? au + (du < 0f ? -side : side) : av + (dv < 0f ? -side : side);
	}

	/// <summary>
	/// The packed points of <paramref name="kind"/> between (<paramref name="au"/>, <paramref name="av"/>) and
	/// (<paramref name="bu"/>, <paramref name="bv"/>) (texture coordinates), a curve bent through (<paramref name="cu"/>,
	/// <paramref name="cv"/>), with <paramref name="sides"/> corners for a polygon or star, each point's dab
	/// <paramref name="radius"/> texels wide; "" for an unknown shape or one with no size.
	/// </summary>
	public static string Points( string kind, float au, float av, float bu, float bv, float cu, float cv, int sides, float radius )
	{
		var us = new List<float>();
		var vs = new List<float>();
		Outline( kind, au, av, bu, bv, cu, cv, sides, us, vs );
		if ( us.Count < 2 ) return "";
		var r = PicassoItemPaintPoints.Radius( radius );
		var packed = new System.Text.StringBuilder();
		var lastU = -1;
		var lastV = -1;
		for ( int i = 0; i < us.Count; i++ )
		{
			var u = Steps( us[i] );
			var v = Steps( vs[i] );
			if ( u == lastU && v == lastV ) continue;
			PicassoItemPaintPoints.Add( packed, u, v, r );
			lastU = u;
			lastV = v;
		}
		return PicassoItemPaintPoints.Count( packed.ToString() ) < 2 ? "" : packed.ToString();
	}

	/// <summary>The shape's corners (texture coordinates, a closed shape ending on its first) into <paramref name="us"/>, <paramref name="vs"/>.</summary>
	public static void Outline( string kind, float au, float av, float bu, float bv, float cu, float cv, int sides, List<float> us, List<float> vs )
	{
		var left = MathF.Min( au, bu );
		var right = MathF.Max( au, bu );
		var top = MathF.Min( av, bv );
		var bottom = MathF.Max( av, bv );
		var width = right - left;
		var height = bottom - top;
		var midU = (left + right) * 0.5f;
		var midV = (top + bottom) * 0.5f;
		var count = Math.Clamp( sides, MinSides, MaxSides );

		switch ( kind )
		{
			case "line":
				Point( us, vs, au, av );
				Point( us, vs, bu, bv );
				return;
			case "curve":
				// The control point that makes the curve pass through the bend halfway along
				var qu = 2f * cu - (au + bu) * 0.5f;
				var qv = 2f * cv - (av + bv) * 0.5f;
				for ( int i = 0; i <= CurvePoints; i++ )
				{
					var t = (float)i / CurvePoints;
					var a = (1f - t) * (1f - t);
					var b = 2f * (1f - t) * t;
					var c = t * t;
					Point( us, vs, a * au + b * qu + c * bu, a * av + b * qv + c * bv );
				}
				return;
			case "arrow":
				ArrowOf( au, av, bu, bv, us, vs );
				break;
			case "rectangle":
				Point( us, vs, left, top );
				Point( us, vs, right, top );
				Point( us, vs, right, bottom );
				Point( us, vs, left, bottom );
				break;
			case "rounded":
				var round = MathF.Min( width, height ) * 0.25f;
				Corner( us, vs, right - round, top + round, round, -90f );
				Corner( us, vs, right - round, bottom - round, round, 0f );
				Corner( us, vs, left + round, bottom - round, round, 90f );
				Corner( us, vs, left + round, top + round, round, 180f );
				break;
			case "ellipse":
				for ( int i = 0; i < RoundPoints; i++ )
				{
					var angle = i * MathF.PI * 2f / RoundPoints - MathF.PI * 0.5f;
					Point( us, vs, midU + MathF.Cos( angle ) * width * 0.5f, midV + MathF.Sin( angle ) * height * 0.5f );
				}
				break;
			case "triangle":
				Point( us, vs, midU, top );
				Point( us, vs, right, bottom );
				Point( us, vs, left, bottom );
				break;
			case "polygon":
				for ( int i = 0; i < count; i++ )
				{
					var angle = i * MathF.PI * 2f / count - MathF.PI * 0.5f;
					Point( us, vs, midU + MathF.Cos( angle ) * width * 0.5f, midV + MathF.Sin( angle ) * height * 0.5f );
				}
				break;
			case "star":
				for ( int i = 0; i < count * 2; i++ )
				{
					var angle = i * MathF.PI / count - MathF.PI * 0.5f;
					var reach = i % 2 == 0 ? 0.5f : 0.5f * StarInner;
					Point( us, vs, midU + MathF.Cos( angle ) * width * reach, midV + MathF.Sin( angle ) * height * reach );
				}
				break;
			case "heart":
				HeartOf( left, top, width, height, us, vs );
				break;
			default:
				return;
		}
		// Closed: back to the first corner
		if ( us.Count > 0 ) Point( us, vs, us[0], vs[0] );
	}

	// A quarter circle round (cu, cv) from the angle given (degrees), clockwise on the canvas
	static void Corner( List<float> us, List<float> vs, float cu, float cv, float radius, float from )
	{
		for ( int i = 0; i <= CornerPoints; i++ )
		{
			var angle = (from + 90f * i / CornerPoints) * MathF.PI / 180f;
			Point( us, vs, cu + MathF.Cos( angle ) * radius, cv + MathF.Sin( angle ) * radius );
		}
	}

	// A block arrow from (au, av) to its tip (bu, bv): a shaft and a head
	static void ArrowOf( float au, float av, float bu, float bv, List<float> us, List<float> vs )
	{
		var du = bu - au;
		var dv = bv - av;
		var length = MathF.Sqrt( du * du + dv * dv );
		if ( length <= 0f ) return;
		var alongU = du / length;
		var alongV = dv / length;
		var acrossU = -alongV;
		var acrossV = alongU;
		var head = length * 0.4f;
		var wing = head * 0.6f;
		var shaft = wing * 0.4f;
		var neckU = bu - alongU * head;
		var neckV = bv - alongV * head;
		Point( us, vs, au + acrossU * shaft, av + acrossV * shaft );
		Point( us, vs, neckU + acrossU * shaft, neckV + acrossV * shaft );
		Point( us, vs, neckU + acrossU * wing, neckV + acrossV * wing );
		Point( us, vs, bu, bv );
		Point( us, vs, neckU - acrossU * wing, neckV - acrossV * wing );
		Point( us, vs, neckU - acrossU * shaft, neckV - acrossV * shaft );
		Point( us, vs, au - acrossU * shaft, av - acrossV * shaft );
	}

	// The classic heart curve, fitted to the box, point up at the bottom
	static void HeartOf( float left, float top, float width, float height, List<float> us, List<float> vs )
	{
		var xs = new float[RoundPoints];
		var ys = new float[RoundPoints];
		var minX = float.MaxValue;
		var maxX = float.MinValue;
		var minY = float.MaxValue;
		var maxY = float.MinValue;
		for ( int i = 0; i < RoundPoints; i++ )
		{
			var t = i * MathF.PI * 2f / RoundPoints;
			var s = MathF.Sin( t );
			xs[i] = 16f * s * s * s;
			ys[i] = 13f * MathF.Cos( t ) - 5f * MathF.Cos( 2f * t ) - 2f * MathF.Cos( 3f * t ) - MathF.Cos( 4f * t );
			minX = MathF.Min( minX, xs[i] );
			maxX = MathF.Max( maxX, xs[i] );
			minY = MathF.Min( minY, ys[i] );
			maxY = MathF.Max( maxY, ys[i] );
		}
		for ( int i = 0; i < RoundPoints; i++ )
			Point( us, vs, left + (xs[i] - minX) / (maxX - minX) * width, top + (maxY - ys[i]) / (maxY - minY) * height );
	}

	static void Point( List<float> us, List<float> vs, float u, float v )
	{
		us.Add( u );
		vs.Add( v );
	}

	// A coordinate in whole steps, kept inside the canvas (a shape never wraps round)
	static int Steps( float value ) => Math.Clamp( (int)(value * PicassoItemPaintPoints.CoordinateSteps), 0, PicassoItemPaintPoints.CoordinateSteps - 1 );
}
