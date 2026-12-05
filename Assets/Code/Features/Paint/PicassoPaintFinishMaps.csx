/// <summary>
/// A painted canvas's surface on its material: what each texel's strokes are finished in
/// (<see cref="PicassoPaintRaster.Channels"/>: gloss, metalness, glow), drawn into three pictures the paint's material
/// (<c>materials/picasso_paint.vmat</c>, Picasso's paint shader; only slots its file declares take a texture set at
/// run time) reads, the same size as its colour: a metalness map (<c>g_tMetalness</c>, grey), a glow mask
/// (<c>g_tSelfIllumMask</c>, lit in the paint's own colour) and a flat normal map carrying the roughness
/// (<c>g_tNormal</c>, roughness in blue, as the shader reads it; at lower levels of detail the shader skips the
/// metalness map, then the roughness too). Made only for canvases with a finished stroke. Only the rectangles whose surface changed
/// are marked (<see cref="Mark"/>; a stroke, or after an undo where the surface was finished) and drawn a share a frame
/// (<see cref="Step"/>), the pictures updated once all are drawn: each texel costs script time, so a whole 512-texel
/// canvas takes 64 frames rather than one long one.
/// </summary>
public sealed class PicassoPaintFinishMaps
{
	/// <summary>How many texels are drawn into the maps a frame (about 6 ms of script).</summary>
	public const int TexelsPerStep = 4096;
	// How bright a glowing stroke is, over its own colour: the shader's self-illum brightness, a power of two (2 = 4x)
	const float GlowBrightness = 2f;

	int _size;
	Bitmap _metal;
	Bitmap _glow;
	Bitmap _normal;
	Texture _metalTexture;
	Texture _glowTexture;
	Texture _normalTexture;
	// The materials reading the maps (Attach), and those reading them as their mirrored side (AttachMirror), pointed
	// elsewhere before the textures are freed
	List<Material> _attached = new List<Material>();
	List<Material> _mirrored = new List<Material>();
	// The surface the marked rows are drawn from (null: all matte), each row's changed span (right < left: none),
	// how many rows wait, and the row the next step starts at
	Color[] _channels;
	int[] _rowLeft;
	int[] _rowRight;
	int _rows;
	int _row;

	public PicassoPaintFinishMaps( int size )
	{
		_size = size;
		_metal = new Bitmap( size, size );
		_metal.Clear( Color.Black );
		_glow = new Bitmap( size, size );
		_glow.Clear( Color.Black );
		_normal = new Bitmap( size, size );
		_normal.Clear( new Color( 0.5f, 0.5f, 1f, 1f ) );
		_metalTexture = _metal.ToTexture( false );
		_glowTexture = _glow.ToTexture( false );
		_normalTexture = _normal.ToTexture( false );
		_rowLeft = new int[size];
		_rowRight = new int[size];
		for ( int y = 0; y < size; y++ ) _rowRight[y] = -1;
	}

	/// <summary>Whether marked rows are still to be drawn.</summary>
	public bool Pending => _rows > 0;

	/// <summary>Makes <paramref name="material"/> read the maps.</summary>
	public void Attach( Material material )
	{
		if ( material is null ) return;
		if ( !_attached.Contains( material ) ) _attached.Add( material );
		material.Set( "g_tMetalness", _metalTexture );
		material.Set( "g_tSelfIllumMask", _glowTexture );
		material.Set( "g_tNormal", _normalTexture );
		material.Set( "g_flSelfIllumAlbedoFactor", 1f );
		material.Set( "g_flSelfIllumBrightness", GlowBrightness );
		material.Set( "g_flSelfIllumScale", 1f );
		material.Set( "g_vSelfIllumTint", Color.White );
		material.Set( "g_flRoughnessScaleFactor", 1f );
	}

	/// <summary>
	/// Makes <paramref name="material"/> read the maps as its mirrored side (<see cref="PicassoPaintLayer.Mirror"/>: a
	/// model's right side reusing its left side's texture at u - 1).
	/// </summary>
	public void AttachMirror( Material material )
	{
		if ( material is null ) return;
		if ( !_mirrored.Contains( material ) ) _mirrored.Add( material );
		material.Set( "g_tMetalnessMirror", _metalTexture );
		material.Set( "g_tSelfIllumMaskMirror", _glowTexture );
		material.Set( "g_tNormalMirror", _normalTexture );
		material.Set( "g_flSelfIllumAlbedoFactor", 1f );
		material.Set( "g_flSelfIllumBrightness", GlowBrightness );
		material.Set( "g_flSelfIllumScale", 1f );
		material.Set( "g_vSelfIllumTint", Color.White );
		material.Set( "g_flRoughnessScaleFactor", 1f );
	}

	/// <summary>Points <paramref name="material"/>'s mirrored side at no finish (matte, no metal, no glow).</summary>
	public static void ClearMirror( Material material )
	{
		if ( material is null ) return;
		material.Set( "g_tMetalnessMirror", Texture.Transparent );
		material.Set( "g_tSelfIllumMaskMirror", Texture.Transparent );
		material.Set( "g_tNormalMirror", Texture.White );
	}

	/// <summary>
	/// Marks the rectangle (texels inclusive) of <paramref name="channels"/> (the surface now, null: all matte) to be
	/// drawn into the maps by the next steps.
	/// </summary>
	public void Mark( Color[] channels, int left, int top, int right, int bottom )
	{
		_channels = channels;
		left = Math.Max( 0, left );
		top = Math.Max( 0, top );
		right = Math.Min( _size - 1, right );
		bottom = Math.Min( _size - 1, bottom );
		for ( int y = top; y <= bottom; y++ )
		{
			if ( _rowRight[y] < _rowLeft[y] )
			{
				_rowLeft[y] = left;
				_rowRight[y] = right;
				_rows++;
				continue;
			}
			_rowLeft[y] = Math.Min( _rowLeft[y], left );
			_rowRight[y] = Math.Max( _rowRight[y], right );
		}
	}

	/// <summary>A frame's share: draws about <see cref="TexelsPerStep"/> marked texels, then updates the pictures.</summary>
	public void Step() => Draw( TexelsPerStep );

	/// <summary>Draws every marked texel now (small maps, a saved surface shown at once).</summary>
	public void CatchUp() => Draw( _size * _size );

	void Draw( int texels )
	{
		if ( _rows == 0 ) return;
		var channels = _channels;
		var matte = new Color( 0f, 0f, 0f, 0f );
		for ( int scanned = 0; scanned < _size && _rows > 0 && texels > 0; scanned++ )
		{
			var y = _row;
			_row = _row + 1 >= _size ? 0 : _row + 1;
			var left = _rowLeft[y];
			var right = _rowRight[y];
			if ( right < left ) continue;
			_rowLeft[y] = 0;
			_rowRight[y] = -1;
			_rows--;
			texels -= right - left + 1;
			var at = y * _size;
			for ( int x = left; x <= right; x++ )
			{
				var c = channels is null ? matte : channels[at + x];
				_metal.SetPixel( x, y, new Color( c.g, c.g, c.g, 1f ) );
				_glow.SetPixel( x, y, new Color( c.b, c.b, c.b, 1f ) );
				_normal.SetPixel( x, y, new Color( 0.5f, 0.5f, 1f - c.r, 1f ) );
			}
		}
		// Once everything marked is drawn: a texture update copies the whole picture, and the surface read from is let go
		// (the next mark brings it again)
		if ( _rows > 0 ) return;
		_channels = null;
		_metalTexture.Update( _metal );
		_glowTexture.Update( _glow );
		_normalTexture.Update( _normal );
	}

	/// <summary>
	/// The surface as one PNG (red gloss, green metalness, blue glow; black is matte), <paramref name="to"/> texels
	/// square, for saving and other players. Native calls only: no pass over the texels in script.
	/// </summary>
	public static byte[] ToPng( Color[] channels, int size, int to )
	{
		if ( channels is null ) return null;
		var picture = new Bitmap( size, size );
		picture.SetPixels( channels );
		// Laid over black so matte texels (all zero, transparent) don't thin their neighbours when it is made smaller
		var opaque = new Bitmap( size, size );
		opaque.Clear( Color.Black );
		opaque.DrawBitmap( picture, opaque.Rect );
		picture.Dispose();
		var png = to >= size ? opaque.ToPng() : SmallPng( opaque, to );
		opaque.Dispose();
		return png;
	}

	/// <summary><paramref name="picture"/> made <paramref name="to"/> texels square, as a PNG (the smaller copy freed).</summary>
	public static byte[] SmallPng( Bitmap picture, int to )
	{
		var small = picture.Resize( to, to, true );
		var png = small.ToPng();
		small.Dispose();
		return png;
	}

	/// <summary>A surface from <see cref="ToPng"/>'s PNG, scaled to <paramref name="size"/>; null when unreadable.</summary>
	public static Color[] FromPng( byte[] png, int size )
	{
		if ( png is null || png.Length == 0 ) return null;
		var loaded = Bitmap.CreateFromBytes( png );
		if ( loaded is null || !loaded.IsValid ) return null;
		if ( loaded.Width != size || loaded.Height != size ) loaded = Resized( loaded, size );
		var channels = loaded.GetPixels();
		loaded.Dispose();
		return channels;
	}

	/// <summary><paramref name="picture"/> made <paramref name="size"/> texels square; the original is freed.</summary>
	public static Bitmap Resized( Bitmap picture, int size )
	{
		var resized = picture.Resize( size, size, true );
		picture.Dispose();
		return resized;
	}

	/// <summary>
	/// Frees the pictures and their textures now; the materials reading them (<see cref="Attach"/>) are pointed at a
	/// clear texture first.
	/// </summary>
	public void Dispose()
	{
		Detach();
		_metalTexture?.Dispose();
		_glowTexture?.Dispose();
		_normalTexture?.Dispose();
		Forget();
	}

	/// <summary>
	/// Frees the pictures now and hands the textures to <paramref name="retired"/>, disposed once nothing can draw them
	/// (a copy wearing a material that read them may still be drawn this frame); the materials are pointed at a clear
	/// texture first.
	/// </summary>
	public void Release( PicassoPaintRetired retired )
	{
		Detach();
		retired.Add( _metalTexture );
		retired.Add( _glowTexture );
		retired.Add( _normalTexture );
		Forget();
	}

	// Points every material that read the maps at a clear texture instead
	void Detach()
	{
		foreach ( var material in _attached )
		{
			if ( material is null ) continue;
			material.Set( "g_tMetalness", Texture.Transparent );
			material.Set( "g_tSelfIllumMask", Texture.Transparent );
			material.Set( "g_tNormal", Texture.Transparent );
		}
		_attached.Clear();
		foreach ( var material in _mirrored ) ClearMirror( material );
		_mirrored.Clear();
	}

	// Frees the pictures and lets go of everything
	void Forget()
	{
		_metal?.Dispose();
		_glow?.Dispose();
		_normal?.Dispose();
		_metal = null;
		_glow = null;
		_normal = null;
		_metalTexture = null;
		_glowTexture = null;
		_normalTexture = null;
		_channels = null;
		_rows = 0;
	}
}
