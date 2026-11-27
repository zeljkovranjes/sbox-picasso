/// <summary>
/// The paint over one skin material (the citizen's body, or one head): a picture laid out as that material's
/// texture, transparent where nothing is painted, shown through a translucent material copied from a hair cap's (lit,
/// drawn over the skin the way a cap is). The pixels live in script memory for blending and in a bitmap the texture
/// is uploaded from, once a frame at most. Strokes are kept to one part by the part mask: each texel's part, drawn
/// from the body's triangles (see <see cref="PicassoBodyMesh.DrawParts"/>).
/// </summary>
public sealed class PicassoPaintLayer
{
	/// <summary>The picture's width and height, in texels.</summary>
	public const int Size = 512;
	// A lit, translucent skin-side material: the citizen's hair caps lie on the scalp exactly this way
	const string CapMaterial = "models/citizen_clothes/hair/hair_longbob/textures/hair_longbob_cap.vmat";
	const float PaintedAlpha = 0.004f;

	string _key;
	Color[] _pixels;
	Bitmap _bitmap;
	Texture _texture;
	Material _material;
	Color32[] _mask;
	bool _dirty;

	/// <param name="key">The material's file name, lower case (e.g. "body_mode_dark_03").</param>
	public PicassoPaintLayer( string key )
	{
		_key = key;
		_pixels = new Color[Size * Size];
		_bitmap = new Bitmap( Size, Size );
		_bitmap.Clear( Color.Transparent );
		_texture = _bitmap.ToTexture( false );
		_material = Translucent( _texture );
	}

	public string Key => _key;

	/// <summary>The material that shows it, put over the skin by <see cref="PicassoPaintOverlay"/>.</summary>
	public Material Look => _material;

	/// <summary>Whether it has its part mask yet: strokes wait for it.</summary>
	public bool HasMask => _mask is not null;

	/// <summary>Whether anything is painted: set by every stroke, worked out again by <see cref="Recount"/>.</summary>
	public bool HasPaint { get; private set; }

	/// <summary>The pixels, for reading (a copy is <see cref="Snapshot"/>).</summary>
	public Color[] Pixels => _pixels;

	/// <summary>Each texel's part in its red channel (see <see cref="PartAt"/>), or null without a mask. For reading.</summary>
	public Color32[] PartMask => _mask;

	/// <summary>The part of the texel at <paramref name="x"/>, <paramref name="y"/> (0 where no triangle lies), or -1 without a mask.</summary>
	public int PartAt( int x, int y ) => _mask is null ? -1 : _mask[y * Size + x].r;

	/// <summary>Takes the part mask, drawn into a bitmap of <see cref="Size"/>.</summary>
	public void SetMask( Bitmap parts ) => _mask = parts.GetPixels32();

	/// <summary>
	/// Lays one dab of <paramref name="brush"/> at texture coordinate <paramref name="uv"/>, <paramref name="radius"/>
	/// texels wide, only on texels of <paramref name="part"/>: a covering disc, or for the spray a scatter of fine dots
	/// over it; the eraser takes paint away instead.
	/// </summary>
	public void Stamp( Vector2 uv, float radius, PicassoPaintBrush brush, int part, System.Random random )
	{
		if ( _mask is null ) return;

		var x = Wrap( uv.x ) * Size;
		var y = Wrap( uv.y ) * Size;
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

	/// <summary>Paints the whole of <paramref name="part"/> in <paramref name="colour"/>.</summary>
	public void Fill( int part, Color colour )
	{
		if ( _mask is null ) return;
		var solid = new Color( colour.r, colour.g, colour.b, 1f );
		for ( int i = 0; i < _pixels.Length; i++ )
			if ( _mask[i].r == part ) _pixels[i] = solid;
		Refresh();
		HasPaint = true;
	}

	/// <summary>Takes all paint off <paramref name="part"/>; true when there was some.</summary>
	public bool ClearPart( int part )
	{
		if ( _mask is null ) return false;

		// One pass over the texels (the instruction budget allows few): clears the part and sees what paint is left
		var cleared = false;
		var left = false;
		for ( int i = 0; i < _pixels.Length; i++ )
		{
			var alpha = _pixels[i].a;
			if ( alpha <= 0f ) continue;
			if ( _mask[i].r != part )
			{
				if ( alpha > PaintedAlpha ) left = true;
				continue;
			}
			_pixels[i] = Color.Transparent;
			cleared = true;
		}
		if ( cleared ) Refresh();
		HasPaint = left;
		return cleared;
	}

	/// <summary>Takes all paint off.</summary>
	public void ClearAll()
	{
		_pixels = new Color[Size * Size];
		Refresh();
		HasPaint = false;
	}

	/// <summary>A copy of the pixels, to undo back to.</summary>
	public Color[] Snapshot() => _pixels.ToArray();

	/// <summary>Puts back pixels from <see cref="Snapshot"/>.</summary>
	public void Restore( Color[] pixels )
	{
		_pixels = pixels;
		Refresh();
		Recount();
	}

	/// <summary>Works out again whether anything is painted (a stroke of the eraser may have taken it all).</summary>
	public void Recount()
	{
		HasPaint = false;
		for ( int i = 0; i < _pixels.Length; i++ )
		{
			if ( _pixels[i].a <= PaintedAlpha ) continue;
			HasPaint = true;
			return;
		}
	}

	/// <summary>Uploads the picture to the texture if it changed since.</summary>
	public void Upload()
	{
		if ( !_dirty ) return;
		_dirty = false;
		_texture.Update( _bitmap );
	}

	/// <summary>The picture as a PNG, <paramref name="size"/> texels square (smaller than <see cref="Size"/> to save room).</summary>
	public byte[] ToPng( int size ) => size >= Size ? _bitmap.ToPng() : _bitmap.Resize( size, size, true ).ToPng();

	/// <summary>Takes the picture from a PNG of any size (scaled to <see cref="Size"/>); false when it can't be read.</summary>
	public bool FromPng( byte[] png )
	{
		if ( png is null || png.Length == 0 ) return false;

		var loaded = Bitmap.CreateFromBytes( png );
		if ( loaded is null || !loaded.IsValid ) return false;
		if ( loaded.Width != Size || loaded.Height != Size ) loaded = loaded.Resize( Size, Size, true );

		_bitmap.Dispose();
		_bitmap = loaded;
		_pixels = _bitmap.GetPixels();
		_dirty = true;
		Recount();
		return true;
	}

	// Blends a disc into the pixels: over them, or out of them for the eraser; covered fully inside <paramref name="core"/>
	// and eased out to the rim (a core as wide as the disc: a hard dot)
	void Disc( float cx, float cy, float radius, float core, Color colour, float flow, bool erases, int part )
	{
		var left = (int)MathF.Floor( cx - radius );
		var right = (int)MathF.Ceiling( cx + radius );
		var top = (int)MathF.Floor( cy - radius );
		var bottom = (int)MathF.Ceiling( cy + radius );

		for ( int ty = top; ty <= bottom; ty++ )
		{
			var wy = ((ty % Size) + Size) % Size;
			var dy = ty + 0.5f - cy;
			for ( int tx = left; tx <= right; tx++ )
			{
				var dx = tx + 0.5f - cx;
				var distance = MathF.Sqrt( dx * dx + dy * dy );
				if ( distance >= radius ) continue;
				var t = distance <= core ? 1f : (radius - distance) / (radius - core);
				var cover = t * t * (3f - 2f * t);
				if ( cover <= 0f ) continue;

				var wx = ((tx % Size) + Size) % Size;
				var i = wy * Size + wx;
				if ( _mask[i].r != part ) continue;

				var amount = cover * flow;
				var old = _pixels[i];
				Color blended;
				if ( erases ) blended = new Color( old.r, old.g, old.b, old.a * (1f - amount) );
				else
				{
					var alpha = amount + old.a * (1f - amount);
					var keep = old.a * (1f - amount) / alpha;
					var lay = amount / alpha;
					blended = new Color( colour.r * lay + old.r * keep, colour.g * lay + old.g * keep, colour.b * lay + old.b * keep, alpha );
					HasPaint = true;
				}

				_pixels[i] = blended;
				_bitmap.SetPixel( wx, wy, blended );
				_dirty = true;
			}
		}
	}

	// After a change to many pixels: the bitmap takes them all at once
	void Refresh()
	{
		_bitmap.SetPixels( _pixels );
		_dirty = true;
	}

	static float Wrap( float value ) => value - MathF.Floor( value );

	/// <summary>A lit translucent material showing <paramref name="texture"/> over the skin (its alpha: how much shows).</summary>
	public static Material Translucent( Texture texture )
	{
		var made = Material.Load( CapMaterial )?.CreateCopy();
		if ( made is null )
		{
			Log.Warning( $"Picasso paint: {CapMaterial} is missing; paint is drawn with a plain translucent material" );
			made = Material.Create( "picasso_paint_layer", "shaders/complex.shader" );
			made.SetFeature( "F_TRANSLUCENT", 1 );
		}
		made.Set( "g_tColor", texture );
		return made;
	}
}
