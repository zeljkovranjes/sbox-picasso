/// <summary>
/// One edit of one finished stroke in a canvas's stroke list (remove, recolour, finish, opacity, size, bring to front,
/// send to back, duplicate), worked out without touching any pixels: the list after it (<see cref="Strokes"/>), how
/// the texels' stroke ids are renumbered (<see cref="Map"/>, old id → new id), and the rectangle whose texels must be
/// played again (<see cref="Left"/> … <see cref="Bottom"/>, texels inclusive; the whole canvas for a fill). Made by
/// the static methods; null when the place given isn't a stroke. Engine-free.
/// </summary>
public sealed class PicassoPaintStrokeEdit
{
	/// <summary>How far a duplicate is laid from the stroke it copies, as a share of the canvas.</summary>
	public const float DuplicateShift = 0.03f;

	public List<PicassoItemPaintStroke> Strokes { get; private set; } = new List<PicassoItemPaintStroke>();
	public int[] Map { get; private set; }
	public int Left { get; private set; }
	public int Top { get; private set; }
	public int Right { get; private set; } = -1;
	public int Bottom { get; private set; } = -1;

	/// <summary>How the History list names the edit ("Stroke colour").</summary>
	public string Label { get; private set; } = "";

	/// <summary>Where the edited stroke stands after the edit (-1 once removed).</summary>
	public int Index { get; private set; } = -1;

	// ---- Bounds

	/// <summary>
	/// The texels stroke <paramref name="stroke"/> can touch on a canvas <paramref name="size"/> texels square, laid as
	/// it is now (width included): left, top, right, bottom (texels inclusive); a fill, or a stroke wrapping round an
	/// edge, covers that whole way. Null when it touches nothing.
	/// </summary>
	public static int[] Bounds( PicassoItemPaintStroke stroke, int size )
	{
		if ( stroke is null ) return null;
		if ( stroke.Fills ) return new int[] { 0, 0, size - 1, size - 1 };

		var points = stroke.Points ?? "";
		var count = PicassoItemPaintPoints.Count( points );
		if ( count == 0 ) return null;
		var scale = PicassoItemPaintPlayer.Scale( stroke );
		var minX = float.MaxValue;
		var minY = float.MaxValue;
		var maxX = float.MinValue;
		var maxY = float.MinValue;
		for ( int i = 0; i < count; i++ )
		{
			var u = PicassoItemPaintPoints.Read( points, i, 0 );
			var v = PicassoItemPaintPoints.Read( points, i, 1 );
			var r = PicassoItemPaintPoints.Read( points, i, 2 );
			if ( u < 0 || v < 0 || r < 0 ) continue;
			var x = PicassoItemPaintPoints.CoordinateOf( u ) * size;
			var y = PicassoItemPaintPoints.CoordinateOf( v ) * size;
			// The glow's halo and the spray's dots stay inside the radius; a dot or the soft rim adds a texel or two
			var reach = PicassoItemPaintPoints.RadiusOf( r ) * scale + 2f;
			minX = MathF.Min( minX, x - reach );
			minY = MathF.Min( minY, y - reach );
			maxX = MathF.Max( maxX, x + reach );
			maxY = MathF.Max( maxY, y + reach );
		}
		if ( minX > maxX ) return null;
		var wrapsAcross = minX < 0f || maxX >= size;
		var wrapsDown = minY < 0f || maxY >= size;
		return new int[] {
			wrapsAcross ? 0 : (int)MathF.Floor( minX ),
			wrapsDown ? 0 : (int)MathF.Floor( minY ),
			wrapsAcross ? size - 1 : (int)MathF.Ceiling( maxX ),
			wrapsDown ? size - 1 : (int)MathF.Ceiling( maxY ) };
	}

	/// <summary>
	/// The places of the strokes in <paramref name="strokes"/> whose texels may lie in the rectangle (texels
	/// inclusive), oldest first: the ones to play again there.
	/// </summary>
	public static List<int> Touching( List<PicassoItemPaintStroke> strokes, int size, int left, int top, int right, int bottom )
	{
		var places = new List<int>();
		for ( int i = 0; i < strokes.Count; i++ )
		{
			var at = Bounds( strokes[i], size );
			if ( at is null || at[2] < left || at[0] > right || at[3] < top || at[1] > bottom ) continue;
			places.Add( i );
		}
		return places;
	}

	// ---- Edits

	/// <summary>Takes stroke <paramref name="index"/> away.</summary>
	public static PicassoPaintStrokeEdit Remove( List<PicassoItemPaintStroke> strokes, int index, int size )
	{
		if ( !Valid( strokes, index ) ) return null;
		var edit = Start( strokes, index, size );
		edit.Strokes.RemoveAt( index );
		var map = Identity( strokes.Count );
		map[index + 1] = 0;
		edit.Label = "Remove stroke";
		for ( int id = index + 2; id <= strokes.Count; id++ ) map[id] = id - 1;
		edit.Map = map;
		edit.Index = -1;
		return edit;
	}

	/// <summary>Stroke <paramref name="index"/> in another colour ("#rrggbb").</summary>
	public static PicassoPaintStrokeEdit Recolour( List<PicassoItemPaintStroke> strokes, int index, string colour, int size )
	{
		if ( !Valid( strokes, index ) ) return null;
		var edit = Start( strokes, index, size );
		edit.Strokes[index].Colour = colour;
		edit.Label = "Stroke colour";
		return edit;
	}

	/// <summary>Stroke <paramref name="index"/> with another finish (<see cref="PicassoPaintFinishes"/>).</summary>
	public static PicassoPaintStrokeEdit Refinish( List<PicassoItemPaintStroke> strokes, int index, string finish, int size )
	{
		if ( !Valid( strokes, index ) ) return null;
		var edit = Start( strokes, index, size );
		edit.Strokes[index].Finish = PicassoPaintFinishes.Canonical( finish );
		edit.Label = "Stroke finish";
		return edit;
	}

	/// <summary>Stroke <paramref name="index"/> laid more or less opaque (0.05 to 1).</summary>
	public static PicassoPaintStrokeEdit Fade( List<PicassoItemPaintStroke> strokes, int index, float opacity, int size )
	{
		if ( !Valid( strokes, index ) ) return null;
		var edit = Start( strokes, index, size );
		edit.Strokes[index].Opacity = Math.Clamp( opacity, 0.05f, 1f );
		edit.Label = "Stroke opacity";
		return edit;
	}

	/// <summary>Stroke <paramref name="index"/> laid wider or narrower (its dabs' radii times <paramref name="scale"/>, 0.25 to 4).</summary>
	public static PicassoPaintStrokeEdit Resize( List<PicassoItemPaintStroke> strokes, int index, float scale, int size )
	{
		if ( !Valid( strokes, index ) ) return null;
		var edit = Start( strokes, index, size );
		edit.Strokes[index].Scale = Math.Clamp( scale, 0.25f, 4f );
		edit.Label = "Stroke size";
		edit.Grow( edit.Strokes[index], size );
		return edit;
	}

	/// <summary>Stroke <paramref name="index"/> laid last (over every other) or, <paramref name="front"/> false, first.</summary>
	public static PicassoPaintStrokeEdit Reorder( List<PicassoItemPaintStroke> strokes, int index, bool front, int size )
	{
		if ( !Valid( strokes, index ) ) return null;
		var edit = Start( strokes, index, size );
		var moved = edit.Strokes[index];
		edit.Label = front ? "Bring stroke to front" : "Send stroke to back";
		edit.Strokes.RemoveAt( index );
		var map = Identity( strokes.Count );
		var id = index + 1;
		if ( front )
		{
			edit.Strokes.Add( moved );
			for ( int other = id + 1; other <= strokes.Count; other++ ) map[other] = other - 1;
			map[id] = strokes.Count;
			edit.Index = strokes.Count - 1;
		}
		else
		{
			edit.Strokes.Insert( 0, moved );
			for ( int other = 1; other < id; other++ ) map[other] = other + 1;
			map[id] = 1;
			edit.Index = 0;
		}
		edit.Map = map;
		return edit;
	}

	/// <summary>A copy of stroke <paramref name="index"/> laid over everything, a little down and right of it (a fill isn't moved).</summary>
	public static PicassoPaintStrokeEdit Duplicate( List<PicassoItemPaintStroke> strokes, int index, int size )
	{
		if ( !Valid( strokes, index ) ) return null;
		var edit = Start( strokes, index, size );
		var copy = strokes[index].Copy();
		copy.Seed = copy.Seed + 1;
		edit.Label = "Duplicate stroke";
		copy.Points = Shift( copy.Points ?? "", DuplicateShift );
		edit.Strokes.Add( copy );
		edit.Index = edit.Strokes.Count - 1;
		edit.Left = 0;
		edit.Top = 0;
		edit.Right = -1;
		edit.Bottom = -1;
		edit.Grow( copy, size );
		return edit;
	}

	/// <summary>Packed points moved by <paramref name="by"/> of the canvas along u and v (wrapping round).</summary>
	public static string Shift( string points, float by )
	{
		var count = PicassoItemPaintPoints.Count( points );
		var shifted = new System.Text.StringBuilder();
		var steps = (int)(by * PicassoItemPaintPoints.CoordinateSteps);
		for ( int i = 0; i < count; i++ )
		{
			var u = PicassoItemPaintPoints.Read( points, i, 0 );
			var v = PicassoItemPaintPoints.Read( points, i, 1 );
			var r = PicassoItemPaintPoints.Read( points, i, 2 );
			if ( u < 0 || v < 0 || r < 0 ) continue;
			PicassoItemPaintPoints.Add( shifted, (u + steps) % PicassoItemPaintPoints.CoordinateSteps, (v + steps) % PicassoItemPaintPoints.CoordinateSteps, r );
		}
		return shifted.ToString();
	}

	static bool Valid( List<PicassoItemPaintStroke> strokes, int index ) => strokes is not null && index >= 0 && index < strokes.Count;

	// A copy of the list (the edited stroke copied too), the map unchanged, the rectangle the stroke covers now
	static PicassoPaintStrokeEdit Start( List<PicassoItemPaintStroke> strokes, int index, int size )
	{
		var edit = new PicassoPaintStrokeEdit();
		for ( int i = 0; i < strokes.Count; i++ ) edit.Strokes.Add( i == index ? strokes[i].Copy() : strokes[i] );
		edit.Map = Identity( strokes.Count );
		edit.Index = index;
		edit.Grow( strokes[index], size );
		return edit;
	}

	static int[] Identity( int count )
	{
		var map = new int[count + 2];
		for ( int i = 0; i < map.Length; i++ ) map[i] = i;
		return map;
	}

	// The rectangle grown to hold where stroke lies
	void Grow( PicassoItemPaintStroke stroke, int size )
	{
		var at = Bounds( stroke, size );
		if ( at is null ) return;
		if ( Right < Left )
		{
			Left = at[0];
			Top = at[1];
			Right = at[2];
			Bottom = at[3];
			return;
		}
		Left = Math.Min( Left, at[0] );
		Top = Math.Min( Top, at[1] );
		Right = Math.Max( Right, at[2] );
		Bottom = Math.Max( Bottom, at[3] );
	}
}
