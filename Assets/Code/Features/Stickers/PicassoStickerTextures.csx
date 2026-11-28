/// <summary>
/// The pictures stickers are drawn with (<see cref="PicassoStickerRaster"/>: print and field), one pair per design,
/// shared by every sticker and player showing the same design (keyed by its packed text). Drawn in the background, a
/// share a frame (<see cref="PixelsPerFrame"/>: the raster is interpreted script, a 256² design is a few million
/// instructions all told), the latest asked first; kept while used and for the last <see cref="Kept"/> otherwise.
/// </summary>
public sealed class PicassoStickerTextures
{
	public const int Size = 256;
	public const int PixelsPerFrame = 12000;
	public const int Kept = 64;

	Dictionary<string, PicassoStickerTexture> _all = new Dictionary<string, PicassoStickerTexture>();
	List<string> _order = new List<string>();
	List<PicassoStickerTexture> _waiting = new List<PicassoStickerTexture>();
	PicassoStickerRaster _raster;
	PicassoStickerTexture _drawing;
	PicassoShapePack _pack = new PicassoShapePack();
	int _ids;

	/// <summary>How many are drawn, and how many wait.</summary>
	public int Count => _all.Count;
	public int Waiting => _waiting.Count + ( _drawing is null ? 0 : 1 );

	/// <summary>The pictures of a design (asked again: the same entry, moved to the front of the queue while not ready).</summary>
	public PicassoStickerTexture Of( PicassoStickerDesign design )
	{
		var key = _pack.PackDesign( design );
		if ( _all.ContainsKey( key ) )
		{
			var known = _all[key];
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
		_all[key] = entry;
		_order.Add( key );
		_waiting.Insert( 0, entry );
		Trim();
		return entry;
	}

	/// <summary>Draws a frame's share of the waiting pictures.</summary>
	public void Step()
	{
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

	// Lets the oldest go beyond the cap (their textures go with the last renderer using them)
	void Trim()
	{
		while ( _order.Count > Kept )
		{
			var key = _order[0];
			_order.RemoveAt( 0 );
			var entry = _all[key];
			_all.Remove( key );
			for ( var i = 0; i < _waiting.Count; i++ )
			{
				if ( _waiting[i].Id == entry.Id ) { _waiting.RemoveAt( i ); break; }
			}
		}
	}
}
