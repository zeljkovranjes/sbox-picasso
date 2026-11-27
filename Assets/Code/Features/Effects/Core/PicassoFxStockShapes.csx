/// <summary>
/// The stock shapes scripts get as <c>Shapes.Name</c> (see <see cref="PicassoFxLibrary.StockNames"/>), drawn into a
/// fresh <see cref="PicassoFxShape"/> spanning -1 to 1, so a script can change its copy freely.
/// </summary>
public sealed class PicassoFxStockShapes
{
	/// <summary>Draws stock shape <paramref name="index"/> into <paramref name="shape"/>.</summary>
	public void Draw( int index, PicassoFxShape shape )
	{
		switch ( index )
		{
			case 0: shape.Circle( 1f, 48 ); return;
			case 1: shape.Rect( 1.6f, 1.6f ); return;
			case 2: shape.Polygon( 3, 1f ); return;
			case 3: shape.Polygon( 4, 1f ); return;
			case 4: shape.Polygon( 6, 1f ); return;
			case 5: shape.Star( 5, 1f, 0.42f ); return;
			case 6: Heart( shape ); return;
			case 7: Cross( shape ); return;
			case 8: Spiral( shape ); return;
			case 9: Moon( shape ); return;
			case 10: Points( shape, PicassoFxShape.Loop, new float[] { 0.25f, 1f, -0.45f, 0.05f, -0.02f, 0.05f, -0.3f, -1f, 0.45f, -0.05f, 0.02f, -0.05f } ); return;
			case 11: Points( shape, PicassoFxShape.Loop, new float[] { 1f, 0f, 0.1f, 0.8f, 0.1f, 0.3f, -1f, 0.3f, -1f, -0.3f, 0.1f, -0.3f, 0.1f, -0.8f } ); return;
			case 12: Wave( shape ); return;
			case 13: shape.Line( new Vector3( -1f, 0f, 0f ), new Vector3( 1f, 0f, 0f ) ); return;
		}
	}

	static void Heart( PicassoFxShape shape )
	{
		var steps = 48;
		for ( int k = 0; k < steps; k++ )
		{
			var a = k * MathF.PI * 2f / steps;
			var s = MathF.Sin( a );
			var x = 16f * s * s * s;
			var y = 13f * MathF.Cos( a ) - 5f * MathF.Cos( 2f * a ) - 2f * MathF.Cos( 3f * a ) - MathF.Cos( 4f * a );
			shape.Point( x / 17f, (y + 2.5f) / 17f, 0f );
		}

		shape.EndLoop();
	}

	static void Cross( PicassoFxShape shape )
	{
		var w = 0.3f;
		Points( shape, PicassoFxShape.Loop, new float[] { -w, 1f, w, 1f, w, w, 1f, w, 1f, -w, w, -w, w, -1f, -w, -1f, -w, -w, -1f, -w, -1f, w, -w, w } );
	}

	static void Spiral( PicassoFxShape shape )
	{
		var steps = 72;
		for ( int k = 0; k <= steps; k++ )
		{
			var f = k / (float)steps;
			var a = f * MathF.PI * 6f;
			shape.Point( f * MathF.Cos( a ), f * MathF.Sin( a ), 0f );
		}

		shape.EndLine();
	}

	static void Moon( PicassoFxShape shape )
	{
		var steps = 24;
		for ( int k = 0; k <= steps; k++ )
		{
			var a = MathF.PI * 0.5f + k * MathF.PI / steps;
			shape.Point( MathF.Cos( a ), MathF.Sin( a ), 0f );
		}

		for ( int k = steps - 1; k > 0; k-- )
		{
			var a = MathF.PI * 0.5f + k * MathF.PI / steps;
			shape.Point( MathF.Cos( a ) * 0.45f - 0.1f, MathF.Sin( a ) * 0.85f, 0f );
		}

		shape.EndLoop();
	}

	static void Wave( PicassoFxShape shape )
	{
		var steps = 48;
		for ( int k = 0; k <= steps; k++ )
		{
			var x = k * 2f / steps - 1f;
			shape.Point( x, 0.4f * MathF.Sin( x * MathF.PI * 2f ), 0f );
		}

		shape.EndLine();
	}

	static void Points( PicassoFxShape shape, int kind, float[] xy )
	{
		for ( int i = 0; i + 1 < xy.Length; i += 2 ) shape.Point( xy[i], xy[i + 1], 0f );
		if ( kind == PicassoFxShape.Loop ) shape.EndLoop();
		else shape.EndLine();
	}
}
