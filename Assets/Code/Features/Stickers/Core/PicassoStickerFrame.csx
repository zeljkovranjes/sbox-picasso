/// <summary>
/// Where a placed sticker is, as the shader reads it: three rows (x, y, z, w each) taking a point in the model's own
/// space to the sticker's box, -0.5 to 0.5 each way: x into the surface (the box is half the art's width deep, centred
/// on the surface), y across and z up the sticker. The box is the whole canvas (<see cref="PicassoStickerRaster.Extent"/>
/// units each way from the middle, so the border fits). Up starts as the model's up (or its forward on a face that looks
/// up or down) laid onto the surface, then turns by the placement's turn; a mirrored sticker runs y the other way.
/// </summary>
public sealed class PicassoStickerFrame
{
	/// <summary>How deep the box is, as a share of the sticker's width.</summary>
	public const float Depth = 0.5f;

	/// <summary>The rows as 12 floats: X (x, y, z, w), Y, Z.</summary>
	public static float[] Rows( PicassoStickerPlacement p )
	{
		var nx = p.Nx;
		var ny = p.Ny;
		var nz = p.Nz;
		var n = Normalised( nx, ny, nz );
		nx = n[0]; ny = n[1]; nz = n[2];
		// Up: the model's up laid on the surface, or its forward where the surface faces up or down
		float rx = 0f, ry = 0f, rz = 1f;
		if ( Math.Abs( nz ) > 0.9f ) { rx = 1f; rz = 0f; }
		var d = rx * nx + ry * ny + rz * nz;
		var u0 = Normalised( rx - d * nx, ry - d * ny, rz - d * nz );
		// Across = up × out
		var a0 = Normalised( u0[1] * nz - u0[2] * ny, u0[2] * nx - u0[0] * nz, u0[0] * ny - u0[1] * nx );
		var t = p.Turn * (float)Math.PI / 180f;
		var c = (float)Math.Cos( t );
		var s = (float)Math.Sin( t );
		var ax = a0[0] * c + u0[0] * s;
		var ay = a0[1] * c + u0[1] * s;
		var az = a0[2] * c + u0[2] * s;
		var ux = -a0[0] * s + u0[0] * c;
		var uy = -a0[1] * s + u0[1] * c;
		var uz = -a0[2] * s + u0[2] * c;
		if ( p.Mirror ) { ax = -ax; ay = -ay; az = -az; }

		var size = Math.Max( p.Size, PicassoStickerPlacement.MinSize );
		var side = size * PicassoStickerRaster.Extent;
		var depth = size * Depth;
		var rows = new float[12];
		// x: into the surface
		rows[0] = -nx / depth; rows[1] = -ny / depth; rows[2] = -nz / depth;
		rows[3] = ( nx * p.Px + ny * p.Py + nz * p.Pz ) / depth;
		rows[4] = ax / side; rows[5] = ay / side; rows[6] = az / side;
		rows[7] = -( ax * p.Px + ay * p.Py + az * p.Pz ) / side;
		rows[8] = ux / side; rows[9] = uy / side; rows[10] = uz / side;
		rows[11] = -( ux * p.Px + uy * p.Py + uz * p.Pz ) / side;
		return rows;
	}

	/// <summary>
	/// Rows for another model of the same thing (a weapon's first-person view model) whose bounds stand for these: a
	/// point there is taken to its place in these bounds (the same share of the way along each axis) before the rows.
	/// Bounds as min x, y, z then max x, y, z.
	/// </summary>
	public static float[] Mapped( float[] rows, float[] from, float[] to )
	{
		var result = new float[12];
		for ( var r = 0; r < 3; r++ )
		{
			var w = rows[r * 4 + 3];
			for ( var axis = 0; axis < 3; axis++ )
			{
				var span = to[axis + 3] - to[axis];
				var scale = Math.Abs( span ) < 0.0001f ? 1f : ( from[axis + 3] - from[axis] ) / span;
				var offset = from[axis] - to[axis] * scale;
				result[r * 4 + axis] = rows[r * 4 + axis] * scale;
				w += rows[r * 4 + axis] * offset;
			}

			result[r * 4 + 3] = w;
		}

		return result;
	}

	/// <summary>A point of the sticker (its units, -1 to 1 the art, y up) in the model's space, on the surface's plane, as x, y, z.</summary>
	public static float[] PointOf( PicassoStickerPlacement p, float x, float y )
	{
		var rows = Rows( p );
		var side = Math.Max( p.Size, PicassoStickerPlacement.MinSize ) * PicassoStickerRaster.Extent;
		// The box's y and z axes in model space are the rows' directions scaled back by the side squared
		var k = side * side;
		var by = x / ( 2f * PicassoStickerRaster.Extent );
		var bz = y / ( 2f * PicassoStickerRaster.Extent );
		return new float[]
		{
			p.Px + ( rows[4] * by + rows[8] * bz ) * k,
			p.Py + ( rows[5] * by + rows[9] * bz ) * k,
			p.Pz + ( rows[6] * by + rows[10] * bz ) * k,
		};
	}

	static float[] Normalised( float x, float y, float z )
	{
		var length = (float)Math.Sqrt( x * x + y * y + z * z );
		if ( length < 0.000001f ) return new float[] { 0f, 0f, 1f };
		return new float[] { x / length, y / length, z / length };
	}
}
