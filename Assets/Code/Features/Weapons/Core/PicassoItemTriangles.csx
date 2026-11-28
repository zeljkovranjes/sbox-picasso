/// <summary>
/// Triangle maths for picking and painting items: where a ray meets a triangle (Möller–Trumbore, either face), a
/// point's barycentric weights in a triangle, the texture coordinate there, and how many texture units one inch of
/// the surface takes (from the triangle's texture area against its area in space: what sizes a dab).
/// </summary>
public static class PicassoItemTriangles
{
	/// <summary>How far along the ray from <paramref name="from"/> (along unit <paramref name="along"/>) it meets triangle a, b, c; -1 when it misses.</summary>
	public static float Meets( Vector3 from, Vector3 along, Vector3 a, Vector3 b, Vector3 c )
	{
		var ab = b - a;
		var ac = c - a;
		var p = Vector3.Cross( along, ac );
		var determinant = Vector3.Dot( ab, p );
		if ( MathF.Abs( determinant ) < 0.0000001f ) return -1f;

		var inverse = 1f / determinant;
		var s = from - a;
		var u = Vector3.Dot( s, p ) * inverse;
		if ( u < 0f || u > 1f ) return -1f;

		var q = Vector3.Cross( s, ab );
		var v = Vector3.Dot( along, q ) * inverse;
		if ( v < 0f || u + v > 1f ) return -1f;

		return Vector3.Dot( ac, q ) * inverse;
	}

	/// <summary>The weights of corners a, b, c (x, y, z; they add up to 1) at <paramref name="point"/>, a point on the triangle's plane.</summary>
	public static Vector3 Weights( Vector3 point, Vector3 a, Vector3 b, Vector3 c )
	{
		var ab = b - a;
		var ac = c - a;
		var ap = point - a;
		var d00 = Vector3.Dot( ab, ab );
		var d01 = Vector3.Dot( ab, ac );
		var d11 = Vector3.Dot( ac, ac );
		var d20 = Vector3.Dot( ap, ab );
		var d21 = Vector3.Dot( ap, ac );
		var denominator = d00 * d11 - d01 * d01;
		if ( MathF.Abs( denominator ) < 0.000000001f ) return new Vector3( 1f, 0f, 0f );
		var v = (d11 * d20 - d01 * d21) / denominator;
		var w = (d00 * d21 - d01 * d20) / denominator;
		return new Vector3( 1f - v - w, v, w );
	}

	/// <summary>The texture coordinate at <paramref name="weights"/> (from <see cref="Weights"/>) of corners with coordinates ta, tb, tc.</summary>
	public static Vector2 Uv( Vector3 weights, Vector2 ta, Vector2 tb, Vector2 tc ) => ta * weights.x + tb * weights.y + tc * weights.z;

	/// <summary>Texture units per inch on triangle a, b, c (in inches) with coordinates ta, tb, tc; 0 for a flat one.</summary>
	public static float UvPerInch( Vector3 a, Vector3 b, Vector3 c, Vector2 ta, Vector2 tb, Vector2 tc )
	{
		var area = Vector3.Cross( b - a, c - a ).Length;
		var e1 = tb - ta;
		var e2 = tc - ta;
		var uvArea = MathF.Abs( e1.x * e2.y - e1.y * e2.x );
		return area > 0.0000001f ? MathF.Sqrt( uvArea / area ) : 0f;
	}
}
