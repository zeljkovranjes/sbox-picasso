/// <summary>
/// A path a sprite layer's sprites ride (<c>layer.Path = Shapes.Heart;</c> or a list of points): at most
/// <see cref="PicassoFxCaps.PathMostPoints"/> finite points, each within <see cref="PicassoFxCaps.PathMostReach"/> of
/// the joint once scaled, in the layer's frame (x right, y up, z out). A shape is taken evenly along its outline (its
/// units times the layer's Spread, as a formation is) and loops when its first stroke is closed; a list is in inches
/// and runs open. <see cref="At"/> reads a point by how far along (0 to 1, wrapped when it loops). Engine-free.
/// </summary>
public sealed class PicassoFxPath
{
	const int Most = PicassoFxCaps.PathMostPoints;

	public float[] X { get; set; } = new float[Most];
	public float[] Y { get; set; } = new float[Most];
	public float[] Z { get; set; } = new float[Most];
	public int Count { get; private set; }
	/// <summary>Whether its end joins its start (a shape's closed outline).</summary>
	public bool Loops { get; private set; }
	/// <summary>Whether its points are shape units (times the layer's Spread) rather than inches.</summary>
	public bool InShapeUnits { get; private set; }

	/// <summary>The point last read by <see cref="At"/>, and the way the path runs there (length 1).</summary>
	public float PX { get; private set; }
	public float PY { get; private set; }
	public float PZ { get; private set; }
	public float WX { get; private set; }
	public float WY { get; private set; }
	public float WZ { get; private set; }

	/// <summary>Takes <paramref name="shape"/>'s outline, evenly, through <paramref name="geometry"/>. False when it has none.</summary>
	public bool FromShape( PicassoFxShape shape, PicassoFxShapeGeometry geometry )
	{
		Count = 0;
		if ( shape is null || !geometry.Use( shape ) ) return false;
		InShapeUnits = true;
		Loops = shape.StrokeCount > 0 && shape.StrokeKinds[0] != PicassoFxShape.Open;
		var n = Loops ? Most : Most - 1;
		for ( int i = 0; i < Most; i++ )
		{
			geometry.Along( Math.Clamp( (float)i / n, 0f, 1f ) );
			Add( geometry.X, geometry.Y, geometry.Z );
		}
		return Count >= 2;
	}

	/// <summary>Starts a path of points in inches (add them with <see cref="Add"/>).</summary>
	public void Begin()
	{
		Count = 0;
		Loops = false;
		InShapeUnits = false;
	}

	/// <summary>Adds a point (not finite: left out; past the most: left out); held within reach.</summary>
	public void Add( float x, float y, float z )
	{
		if ( Count >= Most || !float.IsFinite( x ) || !float.IsFinite( y ) || !float.IsFinite( z ) ) return;
		var r = PicassoFxCaps.PathMostReach;
		var d = MathF.Sqrt( x * x + y * y + z * z );
		var f = d > r ? r / d : 1f;
		X[Count] = x * f;
		Y[Count] = y * f;
		Z[Count] = z * f;
		Count++;
	}

	/// <summary>Reads the point <paramref name="share"/> of the way along (wrapped when it loops, else held to 0..1).</summary>
	public void At( float share )
	{
		if ( Count == 0 )
		{
			PX = 0f;
			PY = 0f;
			PZ = 0f;
			WX = 0f;
			WY = 1f;
			WZ = 0f;
			return;
		}
		if ( !float.IsFinite( share ) ) share = 0f;
		var spans = Loops ? Count : Count - 1;
		if ( spans <= 0 )
		{
			PX = X[0];
			PY = Y[0];
			PZ = Z[0];
			return;
		}
		share = Loops ? share - MathF.Floor( share ) : Math.Clamp( share, 0f, 1f );
		var along = share * spans;
		var a = Math.Min( (int)along, spans - 1 );
		var f = along - a;
		var b = (a + 1) % Count;
		PX = X[a] + (X[b] - X[a]) * f;
		PY = Y[a] + (Y[b] - Y[a]) * f;
		PZ = Z[a] + (Z[b] - Z[a]) * f;
		var wx = X[b] - X[a];
		var wy = Y[b] - Y[a];
		var wz = Z[b] - Z[a];
		var length = MathF.Sqrt( wx * wx + wy * wy + wz * wz );
		WX = length > 0.0001f ? wx / length : 0f;
		WY = length > 0.0001f ? wy / length : 1f;
		WZ = length > 0.0001f ? wz / length : 0f;
	}
}
