/// <summary>
/// Copies what changed of a <see cref="PicassoPaintRaster"/> into the bitmap its texture is uploaded from: only the
/// rectangle dabs touched (a texel at a time), or every pixel at once when most of the picture changed (a fill, an
/// undo); its surface's changed rectangle is marked for the finish maps when it has any (drawn a share a frame). The
/// stroke the raster highlights is drawn lit up over it: its edge white, its inside brightened. Textures can only be
/// updated whole from scripts, so the caller then updates its texture once.
/// </summary>
public static class PicassoPaintPicture
{
	// A highlighted stroke's inside: this share of the way to white, and at least this opaque
	const float HighlightLift = 0.45f;
	const float HighlightAlpha = 0.75f;

	/// <summary>
	/// Copies <paramref name="raster"/>'s changes into <paramref name="bitmap"/> (and marks them for
	/// <paramref name="maps"/>, null for none); false when nothing changed.
	/// </summary>
	public static bool Copy( PicassoPaintRaster raster, Bitmap bitmap, PicassoPaintFinishMaps maps )
	{
		if ( maps is not null && raster.SurfaceChanged )
		{
			maps.Mark( raster.Channels, raster.SurfaceLeft, raster.SurfaceTop, raster.SurfaceRight, raster.SurfaceBottom );
			raster.SurfaceShown();
		}
		if ( !raster.Changed ) return false;
		var size = raster.Size;
		var pixels = raster.Pixels;
		var left = raster.DirtyLeft;
		var top = raster.DirtyTop;
		var right = raster.DirtyRight;
		var bottom = raster.DirtyBottom;
		if ( raster.DirtyEverywhere ) bitmap.SetPixels( pixels );
		else
		{
			for ( int y = top; y <= bottom; y++ )
			{
				var row = y * size;
				for ( int x = left; x <= right; x++ ) bitmap.SetPixel( x, y, pixels[row + x] );
			}
		}
		if ( raster.Highlight != 0 )
		{
			Lit( raster, bitmap, Math.Max( left, raster.HighlightLeft ), Math.Max( top, raster.HighlightTop ),
				Math.Min( right, raster.HighlightRight ), Math.Min( bottom, raster.HighlightBottom ) );
		}
		raster.Shown();
		return true;
	}

	// Draws the highlighted stroke's texels inside the rectangle lit up: white along its edge, brighter inside
	static void Lit( PicassoPaintRaster raster, Bitmap bitmap, int left, int top, int right, int bottom )
	{
		var size = raster.Size;
		var ids = raster.Ids;
		var pixels = raster.Pixels;
		var id = raster.Highlight;
		for ( int y = top; y <= bottom; y++ )
		{
			var row = y * size;
			for ( int x = left; x <= right; x++ )
			{
				var i = row + x;
				if ( ids[i] != id ) continue;
				var edge = x == 0 || y == 0 || x == size - 1 || y == size - 1
					|| ids[i - 1] != id || ids[i + 1] != id || ids[i - size] != id || ids[i + size] != id;
				if ( edge )
				{
					bitmap.SetPixel( x, y, Color.White );
					continue;
				}
				var p = pixels[i];
				bitmap.SetPixel( x, y, new Color( p.r + (1f - p.r) * HighlightLift, p.g + (1f - p.g) * HighlightLift, p.b + (1f - p.b) * HighlightLift, MathF.Max( p.a, HighlightAlpha ) ) );
			}
		}
	}
}
