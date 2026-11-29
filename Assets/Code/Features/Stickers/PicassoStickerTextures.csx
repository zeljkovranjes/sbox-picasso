/// <summary>
/// The pictures stickers are drawn with (<see cref="PicassoStickerRaster"/>: print and field), one pair per design,
/// shared by every sticker and player showing the same design (keyed by its packed text). Drawn in the background, a
/// share a frame (<see cref="PixelsPerFrame"/>: the raster is interpreted script, a 256² design is a few million
/// instructions all told), the latest asked first. Whoever shows a picture takes it with <see cref="Use"/> and lets it
/// go with <see cref="Release"/>; past <see cref="Kept"/> pictures, the oldest nobody shows have their textures freed.
/// </summary>
public sealed class PicassoStickerTextures
{
	public const int Size = 256;
	public const int PixelsPerFrame = 12000;
	public const int Kept = 64;
	// A picture let go this recently keeps its textures a moment: copies taken away this frame may still draw it
	const float ReleaseGraceSeconds = 1f;
	// How often pictures over the cap are looked over again (seconds)
	const float TrimSeconds = 0.5f;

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
	public PicassoStickerTexture Of( PicassoStickerDesign design )
	{
		var key = _pack.PackDesign( design );
		if ( _all.ContainsKey( key ) )
		{
			var known = _all[key];
			known.TouchedAt = RealTime.Now;
			Touch( key );
			if ( !known.Ready && _drawing is not null && _drawing.Id != known.Id )
			{
				for ( var i = 0; i < _waiting.Count; i++ )
				{
					if ( _waiting[i].Id != known.Id ) continue;
					_waiting.RemoveAt( i );
					_waiting.Insert( 0, known );
					break;
				}
			}

			return known;
		}

		var entry = new PicassoStickerTexture();
		entry.Id = ++_ids;
		entry.Key = key;
		entry.Design = design.Copy();
		entry.HasBack = design.HasBack();
		entry.TouchedAt = RealTime.Now;
		_all[key] = entry;
		_order.Add( key );
		_waiting.Insert( 0, entry );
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
		if ( _order.Count > Kept )
		{
			var now = RealTime.Now;
			if ( now - _trimmedAt >= TrimSeconds || now < _trimmedAt )
			{
				_trimmedAt = now;
				Trim();
			}
		}

		if ( _drawing is null )
		{
			if ( _waiting.Count == 0 ) return;
			_drawing = _waiting[0];
			_waiting.RemoveAt( 0 );
			_raster = new PicassoStickerRaster();
			_raster.Begin( _drawing.Design, Size );
		}

		if ( !_raster.Step( PixelsPerFrame ) ) return;
		var entry = _drawing;
		entry.Colour = Texture.Create( _raster.ColourWidth, Size ).WithData( _raster.Colour ).Finish();
		entry.Info = Texture.Create( Size, Size ).WithData( _raster.Info ).Finish();
		entry.BorderPath = _raster.BorderPath;
		entry.Errors = _raster.Errors;
		entry.Ready = true;
		_drawing = null;
		_raster = null;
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
			for ( var i = 0; i < _waiting.Count; i++ )
			{
				if ( _waiting[i].Id == entry.Id ) { _waiting.RemoveAt( i ); break; }
			}

			Free( entry );
		}
	}

	static void Free( PicassoStickerTexture entry )
	{
		entry.Ready = false;
		if ( entry.Colour is not null && entry.Colour.IsValid() ) entry.Colour.Dispose();
		if ( entry.Info is not null && entry.Info.IsValid() ) entry.Info.Dispose();
		entry.Colour = null;
		entry.Info = null;
	}
}
