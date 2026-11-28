/// <summary>
/// Makes a sprite picture from a shape (<c>layer.Picture = Picture.Heart;</c>, or any shape): its strokes drawn white
/// on clear into a small texture, the shape fitted to the middle (filled strokes filled, open and closed ones as
/// lines), so the sprite's colour tints it. Made once when the picture or its shape changes, never per frame.
/// </summary>
public static class PicassoFxPictures
{
	/// <summary>The texture's side, pixels.</summary>
	public const int Size = 64;
	// The margin round the shape, and a line's width, pixels
	const float Margin = 4f;
	const float LineWidth = 4f;

	/// <summary>A texture of <paramref name="shape"/>, white on clear.</summary>
	public static Texture Draw( PicassoFxShape shape )
	{
		var bitmap = new Bitmap( Size, Size );
		bitmap.Clear( Color.Transparent );
		bitmap.SetAntialias( true );
		var count = shape.PointCount;
		if ( count > 0 )
		{
			// Fitted by its bounds, keeping its shape, y up
			var minX = shape.Xs[0];
			var maxX = minX;
			var minY = shape.Ys[0];
			var maxY = minY;
			for ( int i = 1; i < count; i++ )
			{
				minX = MathF.Min( minX, shape.Xs[i] );
				maxX = MathF.Max( maxX, shape.Xs[i] );
				minY = MathF.Min( minY, shape.Ys[i] );
				maxY = MathF.Max( maxY, shape.Ys[i] );
			}
			var span = MathF.Max( maxX - minX, maxY - minY );
			var scale = span > 0.0001f ? (Size - Margin * 2f) / span : 1f;
			var midX = (minX + maxX) * 0.5f;
			var midY = (minY + maxY) * 0.5f;

			bitmap.SetPen( Color.White, LineWidth );
			bitmap.SetFill( Color.White );
			for ( int stroke = 0; stroke < shape.StrokeCount; stroke++ )
			{
				var from = shape.StrokeStarts[stroke];
				var to = Math.Min( shape.StrokeEnd( stroke ), count );
				if ( to - from < 2 ) continue;
				var points = new Vector2[to - from];
				for ( int i = from; i < to; i++ )
					points[i - from] = new Vector2( Size * 0.5f + (shape.Xs[i] - midX) * scale, Size * 0.5f - (shape.Ys[i] - midY) * scale );
				var kind = shape.StrokeKinds[stroke];
				if ( kind == PicassoFxShape.Filled ) bitmap.DrawPolygon( points );
				else
				{
					for ( int i = 1; i < points.Length; i++ ) bitmap.DrawLine( points[i - 1], points[i] );
					if ( kind == PicassoFxShape.Loop ) bitmap.DrawLine( points[points.Length - 1], points[0] );
				}
			}
		}

		return bitmap.ToTexture( false );
	}
}
