/// <summary>
/// The pictures stickers are drawn with (<see cref="PicassoStickerRaster"/>: print and field), one pair per design,
/// shared by every sticker and player showing the same design (keyed by its packed text), and the pickers' pictures
/// (<see cref="Thumb"/>: the print alone, smaller, kept on disk so a picker shows them at once the next time). Drawn in
/// the background, a few milliseconds a frame (<see cref="BudgetTicks"/>: the raster is interpreted script, a 256²
/// design is about a second of it all told), the latest asked first. Whoever shows a picture takes it with
/// <see cref="Use"/> and lets it go with <see cref="Release"/>; past <see cref="Kept"/> pictures, the oldest nobody
/// shows have their textures freed, and a picker's picture nobody shows any more isn't drawn.
/// </summary>
public sealed class PicassoStickerTextures
{
	public const int Size = 256;
	public const int ThumbSize = 128;
	public const int Kept = 64;
	/// <summary>How long a frame draws pictures (ticks of 100 ns): 3 ms, the work checked every <see cref="ChunkPixels"/>.</summary>
	public const long BudgetTicks = 30000;
	const int ChunkPixels = 1000;
	// A picture let go this recently keeps its textures a moment: copies taken away this frame may still draw it
	const float ReleaseGraceSeconds = 1f;
	// How often pictures over the cap are looked over again (seconds)
	const float TrimSeconds = 0.5f;
	// Where pickers' pictures are kept (FileSystem.Data), and how many before the folder is emptied to start again
	const string ThumbFolder = "picasso/sticker-thumbs";
	const int MostThumbFiles = 500;

	Dictionary<string, PicassoStickerTexture> _all = new Dictionary<string, PicassoStickerTexture>();
	List<string> _order = new List<string>();
	List<PicassoStickerTexture> _waiting = new List<PicassoStickerTexture>();
	PicassoStickerRaster _raster;
	PicassoStickerTexture _drawing;
	PicassoShapePack _pack = new PicassoShapePack();
	int _ids;
	float _trimmedAt;

	/// <summary>How many are drawn, and how many wait.</summary>
	public int Count => _all.Count;
	public int Waiting => _waiting.Count + ( _drawing is null ? 0 : 1 );

	/// <summary>
	/// The pictures of a design (asked again: the same entry, moved to the front of the queue while not ready). Take it
	/// with <see cref="Use"/> while showing its textures.
	/// </summary>
	public PicassoStickerTexture Of( PicassoStickerDesign design ) => Find( _pack.PackDesign( design ), design, false );

	/// <summary>
	/// A picker's picture of a design: its front print alone, <see cref="ThumbSize"/> square, the same for designs
	/// differing only in material, tint or reactions; read from disk when it was drawn before. Ask once and take it
	/// with <see cref="Use"/>: one nobody shows is dropped before it is drawn.
	/// </summary>
	public PicassoStickerTexture Thumb( PicassoStickerDesign design )
	{
		var pictured = PicassoStickerDesigns.Pictured( design );
		return Find( "thumb\n" + _pack.PackDesign( pictured ), pictured, true );
	}

	PicassoStickerTexture Find( string key, PicassoStickerDesign design, bool thumb )
	{
		if ( _all.ContainsKey( key ) )
		{
			var known = _all[key];
			known.TouchedAt = RealTime.Now;
			Touch( key );
			if ( !known.Ready && _drawing is not null && _drawing.Id != known.Id )
			{
				var at = _waiting.IndexOf( known );
				if ( at > 0 )
				{
					_waiting.RemoveAt( at );
					_waiting.Insert( 0, known );
				}
			}

			return known;
		}

		var entry = new PicassoStickerTexture();
		entry.Id = ++_ids;
		entry.Key = key;
		entry.Thumb = thumb;
		entry.Design = design.Copy();
		entry.HasBack = !thumb && design.HasBack();
		entry.TouchedAt = RealTime.Now;
		_all[key] = entry;
		_order.Add( key );
		if ( !thumb || !Read( entry ) ) _waiting.Insert( 0, entry );
		Trim();
		return entry;
	}

	/// <summary>One more shows <paramref name="pictures"/> (null: nothing): its textures stay until all let it go.</summary>
	public void Use( PicassoStickerTexture pictures )
	{
		if ( pictures is null ) return;
		pictures.Users++;
		pictures.TouchedAt = RealTime.Now;
	}

	/// <summary>One less shows <paramref name="pictures"/> (null: nothing).</summary>
	public void Release( PicassoStickerTexture pictures )
	{
		if ( pictures is null ) return;
		pictures.Users = Math.Max( 0, pictures.Users - 1 );
		pictures.TouchedAt = RealTime.Now;
	}

	/// <summary>Draws a frame's share of the waiting pictures (and now and then frees pictures over the cap).</summary>
	public void Step()
	{
		var now = RealTime.Now;
		if ( _order.Count > Kept && ( now - _trimmedAt >= TrimSeconds || now < _trimmedAt ) )
		{
			_trimmedAt = now;
			Trim();
		}

		var until = System.DateTime.UtcNow.Ticks + BudgetTicks;
		while ( true )
		{
			if ( _drawing is null )
			{
				_drawing = Next( now );
				if ( _drawing is null ) return;
				_raster = new PicassoStickerRaster();
				if ( _drawing.Thumb ) _raster.BeginPrint( _drawing.Design, ThumbSize );
				else _raster.Begin( _drawing.Design, Size );
			}

			if ( _raster.Step( ChunkPixels ) ) Finish();
			if ( System.DateTime.UtcNow.Ticks >= until ) return;
		}
	}

	// The next picture to draw: a picker's picture nobody has shown for a moment (its page turned) is forgotten instead
	PicassoStickerTexture Next( float now )
	{
		while ( _waiting.Count > 0 )
		{
			var next = _waiting[0];
			_waiting.RemoveAt( 0 );
			if ( !next.Thumb || next.Users > 0 || now - next.TouchedAt < ReleaseGraceSeconds ) return next;
			_all.Remove( next.Key );
			_order.Remove( next.Key );
		}

		return null;
	}

	void Finish()
	{
		var entry = _drawing;
		var raster = _raster;
		_drawing = null;
		_raster = null;
		entry.Colour = Texture.Create( raster.ColourWidth, raster.Size ).WithData( raster.Colour ).Finish();
		entry.Errors = raster.Errors;
		if ( !entry.Thumb )
		{
			entry.Info = Texture.Create( raster.Size, raster.Size ).WithData( raster.Info ).Finish();
			entry.BorderPath = raster.BorderPath;
		}

		entry.Ready = true;
		if ( entry.Thumb && entry.Errors.Count == 0 ) Write( entry );
	}

	static string ThumbPath( PicassoStickerTexture entry ) => ThumbFolder + "/" + entry.Key.Md5() + ".png";

	// A picker's picture drawn before, from disk (through the engine: scripts can't read a file's bytes)
	static bool Read( PicassoStickerTexture entry )
	{
		var path = ThumbPath( entry );
		try
		{
			if ( !FileSystem.Data.FileExists( path ) ) return false;
			var texture = Texture.Load( FileSystem.Data, path, false );
			if ( texture is null || texture.IsError ) return false;
			entry.Colour = texture;
			entry.Loaded = true;
			entry.Ready = true;
			return true;
		}
		catch ( Exception )
		{
			return false;
		}
	}

	// Keeps a picker's picture on disk; past MostThumbFiles the folder starts again (the pictures still shown stay drawn)
	static void Write( PicassoStickerTexture entry )
	{
		try
		{
			var bitmap = entry.Colour.GetBitmap( 0 );
			if ( bitmap is null ) return;
			var png = bitmap.ToPng();
			bitmap.Dispose();
			if ( png is null || png.Length == 0 ) return;
			FileSystem.Data.CreateDirectory( ThumbFolder );
			var files = FileSystem.Data.FindFile( ThumbFolder, "*.png", false ).ToList();
			if ( files.Count >= MostThumbFiles )
			{
				foreach ( var file in files ) FileSystem.Data.DeleteFile( ThumbFolder + "/" + file );
			}

			FileSystem.Data.WriteAllBytes( ThumbPath( entry ), png );
		}
		catch ( Exception e )
		{
			Log.Warning( $"Picasso stickers: couldn't keep a sticker picture: {e.Message}" );
		}
	}

	void Touch( string key )
	{
		var at = _order.IndexOf( key );
		if ( at >= 0 && at != _order.Count - 1 )
		{
			_order.RemoveAt( at );
			_order.Add( key );
		}
	}

	// Past the cap, the oldest pictures nobody shows (and none let go a moment ago, nor the one being drawn) go, their
	// textures freed; pictures in use stay whatever their number
	void Trim()
	{
		var now = RealTime.Now;
		var at = 0;
		while ( _order.Count > Kept && at < _order.Count )
		{
			var entry = _all[_order[at]];
			var drawing = _drawing is not null && _drawing.Id == entry.Id;
			if ( entry.Users > 0 || drawing || now - entry.TouchedAt < ReleaseGraceSeconds )
			{
				at++;
				continue;
			}

			_order.RemoveAt( at );
			_all.Remove( entry.Key );
			_waiting.Remove( entry );
			Free( entry );
		}
	}

	// A picture read from disk is the engine's (Texture.Load keeps a file's picture for the session): only let go
	static void Free( PicassoStickerTexture entry )
	{
		entry.Ready = false;
		if ( !entry.Loaded && entry.Colour is not null && entry.Colour.IsValid() ) entry.Colour.Dispose();
		if ( entry.Info is not null && entry.Info.IsValid() ) entry.Info.Dispose();
		entry.Colour = null;
		entry.Info = null;
	}
}
