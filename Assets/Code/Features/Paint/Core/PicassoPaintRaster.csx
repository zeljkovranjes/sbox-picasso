/// <summary>
/// A square picture of paint being painted: its pixels (colour and how much covers, 0 to 1, transparent where nothing
/// is painted) and, optionally, a part mask (each texel's part in its red channel) that keeps dabs, fills and clears
/// to one part. Every tool's dab lands here the same way, whether a stroke is painted live or played back from its
/// recorded points (<see cref="PicassoPaintStrokeRun"/>), so the body's layers and the items' canvases share it.
/// Beside the pixels:
/// - <see cref="Ids"/>: each texel's topmost stroke (its place in the canvas's stroke list plus one, 0 for none),
///   written by every dab that mostly covers the texel, so a click finds its stroke in one lookup;
/// - <see cref="Channels"/> (made once a stroke has a finish, null till then): each texel's surface, red gloss
///   (1 - roughness), green metalness, blue light given off, 0 to 1, blended in with the stroke's colour; a fresh
///   (all zero) array is all matte, so making or resetting one needs no pass over its texels;
/// - <see cref="Base"/> / <see cref="BaseChannels"/>: paint under every stroke (body paint saved before strokes were
///   kept, an imported picture), what <see cref="ResetRect"/> puts back before strokes are played again;
/// - a clip rectangle that keeps play-back to the texels being redrawn, and <see cref="Highlight"/>, the stroke shown
///   outlined (see <see cref="PicassoPaintPicture"/>).
/// Engine-free: only the intrinsic colour types.
/// </summary>
public sealed class PicassoPaintRaster
{
	/// <summary>Below this much cover a texel counts as unpainted.</summary>
	public const float PaintedAlpha = 0.004f;
	// A dab owns a texel (its id) once its colour is at least this share of the texel's, or it lays at least this much
	// (a brush building up over other paint, an airbrush's mist)
	const float OwnShare = 0.5f;
	const float OwnAmount = 0.08f;

	public PicassoPaintRaster( int size )
	{
		Size = size;
		Pixels = new Color[size * size];
		Ids = new int[size * size];
	}

	/// <summary>Its width and height, in texels.</summary>
	public int Size { get; private set; }

	/// <summary>The pixels, row by row from the top.</summary>
	public Color[] Pixels { get; set; }

	/// <summary>Each texel's part in its red channel (0 where none), or null: every texel belongs to every part.</summary>
	public Color32[] Mask { get; set; }

	/// <summary>Each texel's topmost stroke: its place in the stroke list plus one; 0 for none (or base paint).</summary>
	public int[] Ids { get; set; }

	/// <summary>Each texel's surface (red gloss, green metalness, blue glow, 0 to 1), or null: all matte (all zero).</summary>
	public Color[] Channels { get; set; }

	/// <summary>Paint under every stroke, or null for none.</summary>
	public Color[] Base { get; set; }

	/// <summary>The base paint's surface, or null: matte.</summary>
	public Color[] BaseChannels { get; set; }

	/// <summary>The stroke being laid: its id (written into <see cref="Ids"/>), opacity and surface.</summary>
	public int StrokeId { get; set; }
	public float StrokeOpacity { get; set; } = 1f;
	float _gloss;
	float _metal;
	float _glow;

	/// <summary>The stroke shown outlined (its id), 0 for none, and the rectangle it lies in.</summary>
	public int Highlight { get; private set; }
	public int HighlightLeft { get; private set; }
	public int HighlightTop { get; private set; }
	public int HighlightRight { get; private set; } = -1;
	public int HighlightBottom { get; private set; } = -1;

	// Play-back kept inside this rectangle while clipping
	bool _clipping;
	int _clipLeft;
	int _clipTop;
	int _clipRight;
	int _clipBottom;

	/// <summary>
	/// Set by every change to the pixels, with the rectangle changed (<see cref="DirtyLeft"/> to <see cref="DirtyRight"/>,
	/// <see cref="DirtyTop"/> to <see cref="DirtyBottom"/>, texels, inclusive); whoever shows the pixels copies that
	/// rectangle and calls <see cref="Shown"/>.
	/// </summary>
	public bool Changed { get; set; }
	public int DirtyLeft { get; private set; }
	public int DirtyTop { get; private set; }
	public int DirtyRight { get; private set; } = -1;
	public int DirtyBottom { get; private set; } = -1;

	/// <summary>Whether the change since last shown covers the whole picture (or most of it).</summary>
	public bool DirtyEverywhere => (DirtyRight - DirtyLeft + 1) * (DirtyBottom - DirtyTop + 1) * 4 >= Size * Size;

	/// <summary>The changes are shown: nothing is dirty now.</summary>
	public void Shown()
	{
		Changed = false;
		DirtyLeft = 0;
		DirtyTop = 0;
		DirtyRight = -1;
		DirtyBottom = -1;
	}

	/// <summary>Marks the whole picture changed.</summary>
	public void Touched() => Dirty( 0, 0, Size - 1, Size - 1 );

	/// <summary>
	/// Set when the surface (<see cref="Channels"/>) changed, with the rectangle (<see cref="SurfaceLeft"/> to
	/// <see cref="SurfaceRight"/>, <see cref="SurfaceTop"/> to <see cref="SurfaceBottom"/>, texels inclusive): only what
	/// changed is drawn into the finish maps, which costs script time per texel. Whoever shows it calls
	/// <see cref="SurfaceShown"/>.
	/// </summary>
	public bool SurfaceChanged { get; private set; }
	public int SurfaceLeft { get; private set; }
	public int SurfaceTop { get; private set; }
	public int SurfaceRight { get; private set; } = -1;
	public int SurfaceBottom { get; private set; } = -1;
	// Where the surface may differ from matte: every rectangle it changed in since it was last reset whole
	int _finishedLeft;
	int _finishedTop;
	int _finishedRight = -1;
	int _finishedBottom = -1;

	/// <summary>The surface changes are shown: nothing is marked now.</summary>
	public void SurfaceShown()
	{
		SurfaceChanged = false;
		SurfaceLeft = 0;
		SurfaceTop = 0;
		SurfaceRight = -1;
		SurfaceBottom = -1;
	}

	// Marks a rectangle of the surface changed (already clamped)
	void SurfaceDirty( int left, int top, int right, int bottom )
	{
		if ( right < left || bottom < top ) return;
		if ( !SurfaceChanged )
		{
			SurfaceLeft = left;
			SurfaceTop = top;
			SurfaceRight = right;
			SurfaceBottom = bottom;
		}
		else
		{
			SurfaceLeft = Math.Min( SurfaceLeft, left );
			SurfaceTop = Math.Min( SurfaceTop, top );
			SurfaceRight = Math.Max( SurfaceRight, right );
			SurfaceBottom = Math.Max( SurfaceBottom, bottom );
		}
		SurfaceChanged = true;
	}

	// Marks where the surface may differ from matte changed, and forgets it (the surface reset whole, or dropped)
	void SurfaceForget()
	{
		SurfaceDirty( _finishedLeft, _finishedTop, _finishedRight, _finishedBottom );
		_finishedLeft = 0;
		_finishedTop = 0;
		_finishedRight = -1;
		_finishedBottom = -1;
	}

	/// <summary>
	/// Marks a rectangle changed (texels, inclusive, clamped to the picture and, while play-back is clipped, to the clip:
	/// nothing outside it changes), its surface too when it has one.
	/// </summary>
	public void Dirty( int left, int top, int right, int bottom )
	{
		left = Math.Max( _clipping ? _clipLeft : 0, left );
		top = Math.Max( _clipping ? _clipTop : 0, top );
		right = Math.Min( _clipping ? _clipRight : Size - 1, right );
		bottom = Math.Min( _clipping ? _clipBottom : Size - 1, bottom );
		if ( right < left || bottom < top ) return;
		if ( !Changed || DirtyRight < DirtyLeft )
		{
			DirtyLeft = left;
			DirtyTop = top;
			DirtyRight = right;
			DirtyBottom = bottom;
		}
		else
		{
			DirtyLeft = Math.Min( DirtyLeft, left );
			DirtyTop = Math.Min( DirtyTop, top );
			DirtyRight = Math.Max( DirtyRight, right );
			DirtyBottom = Math.Max( DirtyBottom, bottom );
		}
		Changed = true;
		if ( Channels is null ) return;
		SurfaceDirty( left, top, right, bottom );
		if ( _finishedRight < _finishedLeft )
		{
			_finishedLeft = left;
			_finishedTop = top;
			_finishedRight = right;
			_finishedBottom = bottom;
			return;
		}
		_finishedLeft = Math.Min( _finishedLeft, left );
		_finishedTop = Math.Min( _finishedTop, top );
		_finishedRight = Math.Max( _finishedRight, right );
		_finishedBottom = Math.Max( _finishedBottom, bottom );
	}

	/// <summary>Whether anything is painted: set by every dab or fill, worked out again by <see cref="Recount"/>.</summary>
	public bool HasPaint { get; set; }

	/// <summary>
	/// Readies the next dabs as stroke <paramref name="id"/>'s: how opaque it lays (0 to 1) and its finish (see
	/// <see cref="PicassoPaintFinishes"/>; channels are made for the first finished stroke).
	/// </summary>
	public void BeginStroke( int id, float opacity, string finish )
	{
		StrokeId = id;
		StrokeOpacity = Math.Clamp( opacity, 0f, 1f );
		_gloss = 1f - PicassoPaintFinishes.Rough( finish ) / 255f;
		_metal = PicassoPaintFinishes.Metal( finish ) / 255f;
		_glow = PicassoPaintFinishes.Glow( finish ) / 255f;
		if ( Channels is null && PicassoPaintFinishes.Special( finish ) ) Channels = new Color[Size * Size];
	}

	/// <summary>Keeps play-back inside a rectangle (texels, inclusive) until <see cref="Unclip"/>.</summary>
	public void Clip( int left, int top, int right, int bottom )
	{
		_clipping = true;
		_clipLeft = left;
		_clipTop = top;
		_clipRight = right;
		_clipBottom = bottom;
	}

	public void Unclip() => _clipping = false;

	/// <summary>
	/// Puts the base paint back over a rectangle (texels, inclusive): no stroke there, ready for strokes to be played
	/// again inside it.
	/// </summary>
	public void ResetRect( int left, int top, int right, int bottom )
	{
		left = Math.Max( 0, left );
		top = Math.Max( 0, top );
		right = Math.Min( Size - 1, right );
		bottom = Math.Min( Size - 1, bottom );
		if ( right < left || bottom < top ) return;
		var whole = left == 0 && top == 0 && right == Size - 1 && bottom == Size - 1;
		if ( whole )
		{
			Pixels = Base is null ? new Color[Size * Size] : Base.ToArray();
			Ids = new int[Size * Size];
			if ( Channels is not null )
			{
				// Only where it was finished (and everywhere under a finished base) changes on the surface
				Channels = BaseChannels is null ? new Color[Size * Size] : BaseChannels.ToArray();
				SurfaceForget();
				if ( BaseChannels is not null )
				{
					SurfaceDirty( 0, 0, Size - 1, Size - 1 );
					_finishedRight = Size - 1;
					_finishedBottom = Size - 1;
				}
				var channels = Channels;
				Channels = null;
				Dirty( 0, 0, Size - 1, Size - 1 );
				Channels = channels;
				return;
			}
		}
		else
		{
			var matte = new Color( 0f, 0f, 0f, 0f );
			for ( int y = top; y <= bottom; y++ )
			{
				var row = y * Size;
				for ( int x = left; x <= right; x++ )
				{
					var i = row + x;
					Pixels[i] = Base is null ? Color.Transparent : Base[i];
					Ids[i] = 0;
					if ( Channels is not null ) Channels[i] = BaseChannels is null ? matte : BaseChannels[i];
				}
			}
		}
		Dirty( left, top, right, bottom );
	}

	/// <summary>
	/// Gives every texel's stroke id a new number: <paramref name="map"/>[old] (0 beyond its end). An edit that keeps every
	/// stroke in its place (a colour, finish, opacity or size) changes no number, and costs no pass over the texels. A
	/// big canvas is renumbered a share a frame instead (<see cref="PicassoPaintReplay.Renumber"/>).
	/// </summary>
	public void Renumber( int[] map )
	{
		if ( Renumbers( map ) ) RenumberRange( map, 0, Ids.Length );
	}

	/// <summary>Whether <paramref name="map"/> gives any stroke another number.</summary>
	public static bool Renumbers( int[] map )
	{
		if ( map is null ) return false;
		for ( int id = 0; id < map.Length; id++ )
			if ( map[id] != id ) return true;
		return false;
	}

	/// <summary>Renumbers the stroke ids of texels <paramref name="from"/> to <paramref name="to"/> (exclusive) by <paramref name="map"/>.</summary>
	public void RenumberRange( int[] map, int from, int to )
	{
		var ids = Ids;
		to = Math.Min( to, ids.Length );
		for ( int i = from; i < to; i++ )
		{
			var id = ids[i];
			if ( id == 0 ) continue;
			ids[i] = id < map.Length ? map[id] : 0;
		}
	}

	/// <summary>The stroke id at a texture coordinate (0 for none).</summary>
	public int IdAt( float u, float v )
	{
		var x = Math.Clamp( (int)Texel( u ), 0, Size - 1 );
		var y = Math.Clamp( (int)Texel( v ), 0, Size - 1 );
		return Ids[y * Size + x];
	}

	/// <summary>Outlines stroke <paramref name="id"/>, lying in the rectangle given (0: none); both old and new are redrawn.</summary>
	public void SetHighlight( int id, int left, int top, int right, int bottom )
	{
		if ( id == Highlight && (id == 0 || (left == HighlightLeft && top == HighlightTop && right == HighlightRight && bottom == HighlightBottom)) ) return;
		if ( Highlight != 0 ) Dirty( HighlightLeft - 1, HighlightTop - 1, HighlightRight + 1, HighlightBottom + 1 );
		Highlight = id;
		HighlightLeft = left;
		HighlightTop = top;
		HighlightRight = right;
		HighlightBottom = bottom;
		if ( id != 0 ) Dirty( left - 1, top - 1, right + 1, bottom + 1 );
	}

	/// <summary>
	/// Lays one dab of <paramref name="brush"/> at texel <paramref name="x"/>, <paramref name="y"/> (wrapping round),
	/// <paramref name="radius"/> texels wide, only on texels of <paramref name="part"/>: a covering disc, or for the
	/// spray a scatter of fine dots over it (from <paramref name="random"/>), or for the glow a soft halo and a bright
	/// core; the eraser takes paint away instead.
	/// </summary>
	public void Stamp( float x, float y, float radius, PicassoPaintBrush brush, int part, System.Random random )
	{
		var colour = brush.Colour();
		var tool = brush.Tool;

		if ( tool.Glows )
		{
			// A soft halo of the colour, then a bright core a third as wide
			Disc( x, y, radius, radius * 0.1f, colour, tool.Flow, false, part );
			var core = radius * 0.32f;
			Disc( x, y, core, core * 0.6f, brush.GlowCore(), 0.9f, false, part );
			return;
		}

		if ( !tool.Scatters )
		{
			Disc( x, y, radius, brush.Core( radius ), colour, tool.Flow, tool.Erases, part );
			return;
		}

		// The spray: dots thinning out toward the rim, each a texel or two wide
		var dots = (int)Math.Clamp( radius * radius * 0.12f, 3f, 80f );
		for ( int i = 0; i < dots; i++ )
		{
			var angle = (float)random.NextDouble() * MathF.PI * 2f;
			var along = radius * MathF.Sqrt( (float)random.NextDouble() );
			var size = 0.7f + (float)random.NextDouble() * 0.9f;
			Disc( x + MathF.Cos( angle ) * along, y + MathF.Sin( angle ) * along, size, size, colour, tool.Flow, false, part );
		}
	}

	/// <summary>Paints every texel of <paramref name="part"/> (every texel without a mask) in <paramref name="colour"/>, as opaque as the stroke.</summary>
	public void Fill( int part, Color colour )
	{
		var amount = StrokeOpacity;
		var mask = Mask;
		var channels = Channels;
		var size = Size;
		for ( int i = 0; i < Pixels.Length; i++ )
		{
			if ( mask is not null && mask[i].r != part ) continue;
			if ( _clipping && !Inside( i % size, i / size ) ) continue;
			var old = Pixels[i];
			var alpha = amount + old.a * (1f - amount);
			var lay = alpha <= 0f ? 1f : amount / alpha;
			var keep = 1f - lay;
			Pixels[i] = new Color( colour.r * lay + old.r * keep, colour.g * lay + old.g * keep, colour.b * lay + old.b * keep, alpha );
			if ( lay >= OwnShare || amount >= OwnAmount ) Ids[i] = StrokeId;
			if ( channels is not null ) channels[i] = Blend( channels[i], lay );
		}
		if ( _clipping ) Dirty( _clipLeft, _clipTop, _clipRight, _clipBottom );
		else Touched();
		HasPaint = true;
	}

	/// <summary>Takes all paint off <paramref name="part"/> (base paint too); true when there was some.</summary>
	public bool ClearPart( int part )
	{
		// One pass over the texels (the instruction budget allows few): clears the part and sees what paint is left
		var mask = Mask;
		var cleared = false;
		var left = false;
		var matte = new Color( 0f, 0f, 0f, 0f );
		if ( Base is not null ) Base = Base.ToArray();
		for ( int i = 0; i < Pixels.Length; i++ )
		{
			var alpha = Pixels[i].a;
			if ( alpha <= 0f ) continue;
			if ( mask is not null && mask[i].r != part )
			{
				if ( alpha > PaintedAlpha ) left = true;
				continue;
			}
			Pixels[i] = Color.Transparent;
			Ids[i] = 0;
			if ( Base is not null ) Base[i] = Color.Transparent;
			if ( Channels is not null ) Channels[i] = matte;
			cleared = true;
		}
		if ( cleared ) Touched();
		HasPaint = left;
		return cleared;
	}

	/// <summary>Takes all paint off, the base paint too.</summary>
	public void ClearAll()
	{
		if ( Channels is not null ) SurfaceForget();
		Pixels = new Color[Size * Size];
		Ids = new int[Size * Size];
		Base = null;
		BaseChannels = null;
		Channels = null;
		Touched();
		HasPaint = false;
	}

	/// <summary>Works out again whether anything is painted (the eraser may have taken it all).</summary>
	public void Recount()
	{
		HasPaint = false;
		for ( int i = 0; i < Pixels.Length; i++ )
		{
			if ( Pixels[i].a <= PaintedAlpha ) continue;
			HasPaint = true;
			return;
		}
	}

	/// <summary>The texel a texture coordinate falls in, along one axis (wrapping round as the texture does).</summary>
	public float Texel( float coordinate ) => (coordinate - MathF.Floor( coordinate )) * Size;

	bool Inside( int x, int y ) => x >= _clipLeft && x <= _clipRight && y >= _clipTop && y <= _clipBottom;

	// The texel's surface with the stroke's laid over it at share lay (matte over matte stays exactly zero)
	Color Blend( Color old, float lay )
	{
		var keep = 1f - lay;
		return new Color( _gloss * lay + old.r * keep, _metal * lay + old.g * keep, _glow * lay + old.b * keep, 1f );
	}

	// Blends a disc into the pixels: over them, or out of them for the eraser; covered fully inside <paramref name="core"/>
	// and eased out to the rim (a core as wide as the disc: a hard dot)
	void Disc( float cx, float cy, float radius, float core, Color colour, float flow, bool erases, int part )
	{
		var size = Size;
		var mask = Mask;
		var pixels = Pixels;
		var ids = Ids;
		var channels = Channels;
		var opacity = StrokeOpacity;
		var left = (int)MathF.Floor( cx - radius );
		var right = (int)MathF.Ceiling( cx + radius );
		var top = (int)MathF.Floor( cy - radius );
		var bottom = (int)MathF.Ceiling( cy + radius );
		var touched = false;

		for ( int ty = top; ty <= bottom; ty++ )
		{
			var wy = ((ty % size) + size) % size;
			if ( _clipping && (wy < _clipTop || wy > _clipBottom) ) continue;
			var dy = ty + 0.5f - cy;
			for ( int tx = left; tx <= right; tx++ )
			{
				var dx = tx + 0.5f - cx;
				var distance = MathF.Sqrt( dx * dx + dy * dy );
				if ( distance >= radius ) continue;
				var t = distance <= core ? 1f : (radius - distance) / (radius - core);
				var cover = t * t * (3f - 2f * t);
				if ( cover <= 0f ) continue;

				var wx = ((tx % size) + size) % size;
				if ( _clipping && (wx < _clipLeft || wx > _clipRight) ) continue;
				var i = wy * size + wx;
				if ( mask is not null && mask[i].r != part ) continue;

				var amount = cover * flow * opacity;
				var old = pixels[i];
				if ( erases )
				{
					var remaining = old.a * (1f - amount);
					pixels[i] = new Color( old.r, old.g, old.b, remaining );
					if ( remaining < 0.05f ) ids[i] = 0;
				}
				else
				{
					var alpha = amount + old.a * (1f - amount);
					var keep = old.a * (1f - amount) / alpha;
					var lay = amount / alpha;
					pixels[i] = new Color( colour.r * lay + old.r * keep, colour.g * lay + old.g * keep, colour.b * lay + old.b * keep, alpha );
					if ( lay >= OwnShare || amount >= OwnAmount ) ids[i] = StrokeId;
					if ( channels is not null ) channels[i] = Blend( channels[i], lay );
					HasPaint = true;
				}
				touched = true;
			}
		}
		if ( !touched ) return;
		// A disc running over an edge wraps round: the whole width (or height) is marked
		var wraps = left < 0 || right >= size;
		var wrapsDown = top < 0 || bottom >= size;
		Dirty( wraps ? 0 : left, wrapsDown ? 0 : top, wraps ? size - 1 : right, wrapsDown ? size - 1 : bottom );
	}
}
