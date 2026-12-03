/// <summary>
/// Lays one recorded stroke on a canvas at once, exactly as play-back lays it (<see cref="PicassoItemPaintPlayer"/>):
/// the same brush, the same run of dabs over the same whole-step points, numbered <c>id</c>. Shapes are drawn with it
/// while dragged and when kept, so what you see is what is saved and what other players' play-back lays. Engine-free.
/// </summary>
public static class PicassoPaintShapeLay
{
	/// <summary>
	/// Lays <paramref name="stroke"/> on <paramref name="raster"/> as stroke <paramref name="id"/>, on its own body part
	/// or <paramref name="part"/>, its opacity times <paramref name="opacity"/> (its paint layer's), with
	/// <paramref name="run"/> and <paramref name="brush"/> (kept by the caller, so nothing is made a frame).
	/// </summary>
	public static void Lay( PicassoPaintRaster raster, PicassoItemPaintStroke stroke, int id, int part, float opacity, PicassoPaintTools tools, PicassoPaintStrokeRun run, PicassoPaintBrush brush )
	{
		PicassoItemPaintPlayer.Dress( brush, stroke, tools );
		raster.BeginStroke( id, Math.Clamp( stroke.Opacity * opacity, 0f, 1f ), stroke.Finish );
		var on = stroke.Part > 0 ? stroke.Part : part;
		if ( stroke.Fills )
		{
			raster.Fill( on, brush.Colour() );
			return;
		}
		run.Begin( raster, brush, on, stroke.Seed );
		var points = stroke.Points ?? "";
		var count = PicassoItemPaintPoints.Count( points );
		var scale = PicassoItemPaintPlayer.Scale( stroke );
		for ( int i = 0; i < count; i++ )
		{
			var u = PicassoItemPaintPoints.Read( points, i, 0 );
			var v = PicassoItemPaintPoints.Read( points, i, 1 );
			var r = PicassoItemPaintPoints.Read( points, i, 2 );
			if ( u < 0 || v < 0 || r < 0 ) continue;
			run.Add( PicassoItemPaintPoints.CoordinateOf( u ), PicassoItemPaintPoints.CoordinateOf( v ), PicassoItemPaintPoints.RadiusOf( r ) * scale );
		}
	}
}
