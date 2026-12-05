/// <summary>
/// Which texels of an item part's canvas the part covers: its triangles drawn in texture space (each a texel wider at
/// its rim, so filtering at a seam still finds the part's own paint; coordinates past 0 to 1 wrapped round as the
/// texture wraps), red 1 inside, 0 outside. A canvas keeps dabs and fills to its part's texels, so paint can't spill
/// onto another part sharing the texture, and a fill covers exactly the part. Texels the body skin an item brings uses
/// (a garment's legs) are left out of its other parts' masks: one copy of the whole model shows the canvas on every part
/// (PicassoItemPaintOverlay), so paint there would show on that skin too. Drawn a few thousand triangles a frame
/// (<see cref="Step"/>), kept by shape and part for every canvas of that part.
/// </summary>
public sealed class PicassoItemPaintMasks
{
	const int TrianglesPerStep = 1500;
	// Masks no canvas has asked for in a while go first once there are more than this many
	const int MostKept = 48;

	Dictionary<string, Color32[]> _masks = new Dictionary<string, Color32[]>();
	List<string> _order = new List<string>();

	// The mask being drawn
	string _drawingKey = "";
	PicassoItemShape _drawingShape;
	int _drawingPart;
	int _drawingAt;
	Bitmap _bitmap;
	Vector2[] _points = new Vector2[3];
	List<string> _waitingKeys = new List<string>();
	List<PicassoItemShape> _waitingShapes = new List<PicassoItemShape>();
	List<int> _waitingParts = new List<int>();
	Color32 _outside = Color.Transparent.ToColor32();

	/// <summary>The key of part <paramref name="part"/> of <paramref name="shape"/>'s mask.</summary>
	public static string KeyOf( PicassoItemShape shape, int part ) => shape.Path + "#" + part;

	/// <summary>Part <paramref name="part"/>'s mask once drawn (asking starts it), else null.</summary>
	public Color32[] Of( PicassoItemShape shape, int part )
	{
		if ( shape is null || !shape.Ready || part < 0 || part >= shape.Parts.Count ) return null;
		var key = KeyOf( shape, part );
		if ( _masks.ContainsKey( key ) )
		{
			Touch( key );
			return _masks[key];
		}
		if ( _drawingKey != key && !_waitingKeys.Contains( key ) )
		{
			_waitingKeys.Add( key );
			_waitingShapes.Add( shape );
			_waitingParts.Add( part );
		}
		return null;
	}

	/// <summary>
	/// Part <paramref name="part"/>'s mask, drawn now in one go when it isn't yet (null only for a part that isn't
	/// there): a first stroke on a part always lands.
	/// </summary>
	public Color32[] Now( PicassoItemShape shape, int part )
	{
		var found = Of( shape, part );
		if ( found is not null || shape is null || !shape.Ready || part < 0 || part >= shape.Parts.Count ) return found;
		var key = KeyOf( shape, part );
		var staged = _bitmap;
		var size = PicassoItemPaintPoints.Size;
		_bitmap = new Bitmap( size, size );
		_bitmap.Clear( Color.Transparent );
		_bitmap.SetAntialias( false );
		var inside = new Color( 1f / 255f, 0f, 0f, 1f );
		_bitmap.SetPen( inside, 2f );
		_bitmap.SetFill( inside );
		foreach ( var triangle in shape.Parts[part].Triangles ) Draw( shape, triangle, (float)size );
		var mask = _bitmap.GetPixels32();
		_bitmap.Dispose();
		_bitmap = staged;
		mask = Bare( shape, part, mask );
		_masks[key] = mask;
		Touch( key );
		Trim();

		var waiting = _waitingKeys.IndexOf( key );
		if ( waiting >= 0 )
		{
			_waitingKeys.RemoveAt( waiting );
			_waitingShapes.RemoveAt( waiting );
			_waitingParts.RemoveAt( waiting );
		}
		if ( _drawingKey == key )
		{
			_bitmap?.Dispose();
			_bitmap = null;
			_drawingShape = null;
			_drawingKey = "";
		}
		return mask;
	}

	/// <summary>Draws a few thousand more triangles of the mask being drawn (starting the next waiting one).</summary>
	public void Step()
	{
		if ( _drawingShape is null )
		{
			if ( _waitingKeys.Count == 0 ) return;
			_drawingKey = _waitingKeys[0];
			_drawingShape = _waitingShapes[0];
			_drawingPart = _waitingParts[0];
			_waitingKeys.RemoveAt( 0 );
			_waitingShapes.RemoveAt( 0 );
			_waitingParts.RemoveAt( 0 );
			_drawingAt = 0;
			var size = PicassoItemPaintPoints.Size;
			_bitmap = new Bitmap( size, size );
			_bitmap.Clear( Color.Transparent );
			_bitmap.SetAntialias( false );
			var inside = new Color( 1f / 255f, 0f, 0f, 1f );
			_bitmap.SetPen( inside, 2f );
			_bitmap.SetFill( inside );
		}

		var shape = _drawingShape;
		if ( !shape.Ready || _drawingPart >= shape.Parts.Count )
		{
			Finish( null );
			return;
		}
		var triangles = shape.Parts[_drawingPart].Triangles;
		var end = Math.Min( _drawingAt + TrianglesPerStep, triangles.Count );
		var scale = (float)PicassoItemPaintPoints.Size;
		for ( int i = _drawingAt; i < end; i++ ) Draw( shape, triangles[i], scale );
		_drawingAt = end;
		if ( _drawingAt < triangles.Count ) return;
		Finish( Bare( shape, _drawingPart, _bitmap.GetPixels32() ) );
	}

	void Finish( Color32[] mask )
	{
		if ( mask is not null )
		{
			_masks[_drawingKey] = mask;
			Touch( _drawingKey );
			Trim();
		}
		_bitmap?.Dispose();
		_bitmap = null;
		_drawingShape = null;
		_drawingKey = "";
	}

	// <paramref name="mask"/> of a part that isn't skin with the texels of its shape's skin parts taken out. Skin an item
	// brings has the body's texture layout over the item's own (boxers' legs read 30% of the cloth's texels), and no
	// material override tells one part of the overlay's copy from another (a whole override, or a target with value 0,
	// beats the "skin" target; per-material overrides are closed to scripts), so the cloth keeps no paint where its skin
	// reads. Each skin part's mask is drawn in one go when it isn't yet
	Color32[] Bare( PicassoItemShape shape, int part, Color32[] mask )
	{
		if ( IsSkin( shape, part ) ) return mask;
		for ( int p = 0; p < shape.Parts.Count; p++ )
		{
			if ( !IsSkin( shape, p ) ) continue;
			var skin = Now( shape, p );
			if ( skin is null ) continue;
			for ( int i = 0; i < mask.Length; i++ )
				if ( skin[i].a > 0 ) mask[i] = _outside;
		}
		return mask;
	}

	static bool IsSkin( PicassoItemShape shape, int part ) => PicassoPaintOverlay.IsSkin( shape.Parts[part].Material );

	// The masks no canvas has asked for longest go beyond the cap (plain arrays: nothing to free)
	void Trim()
	{
		while ( _order.Count > MostKept )
		{
			_masks.Remove( _order[0] );
			_order.RemoveAt( 0 );
		}
	}

	void Touch( string key )
	{
		_order.Remove( key );
		_order.Add( key );
	}

	// One triangle in texture space, wrapped round: drawn again one texture over where it runs past an edge
	void Draw( PicassoItemShape shape, int triangle, float size )
	{
		var a = shape.CornerUv( triangle, 0 );
		var b = shape.CornerUv( triangle, 1 );
		var c = shape.CornerUv( triangle, 2 );
		var shiftU = -MathF.Floor( MathF.Min( a.x, MathF.Min( b.x, c.x ) ) );
		var shiftV = -MathF.Floor( MathF.Min( a.y, MathF.Min( b.y, c.y ) ) );
		var acrossU = MathF.Max( a.x, MathF.Max( b.x, c.x ) ) + shiftU > 1f;
		var acrossV = MathF.Max( a.y, MathF.Max( b.y, c.y ) ) + shiftV > 1f;
		DrawAt( a, b, c, shiftU, shiftV, size );
		if ( acrossU ) DrawAt( a, b, c, shiftU - 1f, shiftV, size );
		if ( acrossV ) DrawAt( a, b, c, shiftU, shiftV - 1f, size );
		if ( acrossU && acrossV ) DrawAt( a, b, c, shiftU - 1f, shiftV - 1f, size );
	}

	void DrawAt( Vector2 a, Vector2 b, Vector2 c, float shiftU, float shiftV, float size )
	{
		_points[0] = new Vector2( (a.x + shiftU) * size, (a.y + shiftV) * size );
		_points[1] = new Vector2( (b.x + shiftU) * size, (b.y + shiftV) * size );
		_points[2] = new Vector2( (c.x + shiftU) * size, (c.y + shiftV) * size );
		_bitmap.DrawPolygon( _points );
	}
}
