/// <summary>
/// The paint on one part of an item (or on several parts of an item drawn as one, see
/// <see cref="PicassoItemPaintOverlay"/>): a <see cref="PicassoItemPaintPoints.Size"/>-texel picture in the part's
/// texture layout, laid by playing its strokes back (a share a frame, once each part's mask is drawn) or painted live,
/// shown through a lit translucent material (a hair cap's, as the body's paint is) over the part; strokes with a finish
/// add the finish maps to that material (<see cref="PicassoPaintFinishMaps"/>). A stroke edited is drawn again only
/// over its rectangle (<see cref="Rerender"/>), the picture shown unchanged until that is done. Every item showing the
/// same paint on the same part shares one (see <see cref="PicassoItemCanvases"/>).
/// </summary>
public sealed class PicassoItemCanvas
{
	PicassoItemPaintPlayer _player = new PicassoItemPaintPlayer();
	PicassoPaintReplay _replay = new PicassoPaintReplay();
	PicassoPaintFinishMaps _maps;
	Bitmap _bitmap;
	Texture _texture;
	Material _material;
	// What is left to lay: each job a part (its mask) and its strokes
	List<int> _jobParts = new List<int>();
	List<List<PicassoItemPaintStroke>> _jobStrokes = new List<List<PicassoItemPaintStroke>>();
	bool _playing;

	public PicassoItemCanvas( string key, PicassoItemShape shape )
	{
		Key = key;
		Shape = shape;
		var size = PicassoItemPaintPoints.Size;
		Raster = new PicassoPaintRaster( size );
		_bitmap = new Bitmap( size, size );
		_bitmap.Clear( Color.Transparent );
		_texture = _bitmap.ToTexture( false );
		_material = PicassoPaintLayer.Translucent( _texture );
	}

	/// <summary>What it shows, by content: the shape, the parts and their strokes (see <see cref="PicassoItemCanvases.KeyOf"/>).</summary>
	public string Key { get; set; }

	/// <summary>Its number among the canvases made (script objects can't be compared).</summary>
	public int Id { get; set; }

	/// <summary>Whether its strokes have been given to it (a new canvas lays nothing until they are).</summary>
	public bool Laid { get; set; }

	/// <summary>The shape whose part masks keep its paint in place.</summary>
	public PicassoItemShape Shape { get; private set; }

	public PicassoPaintRaster Raster { get; private set; }

	/// <summary>The translucent material showing it.</summary>
	public Material Look => _material;

	/// <summary>How many renderers (and live strokes) use it now, and when the last let it go.</summary>
	public int Users { get; set; }
	public float LastUsed { get; set; }

	/// <summary>Whether every stroke has been laid.</summary>
	public bool Ready => _jobParts.Count == 0 && !_playing && !_replay.Busy;

	/// <summary>The one part its strokes lie on (the part painted live, or edited), -1 when several or none.</summary>
	public int Part { get; set; } = -1;

	/// <summary>Lays <paramref name="strokes"/> on part <paramref name="part"/> of its shape after whatever is waiting.</summary>
	public void Lay( int part, List<PicassoItemPaintStroke> strokes )
	{
		_jobParts.Add( part );
		_jobStrokes.Add( strokes );
		Part = _jobParts.Count == 1 && Part < 0 ? part : (Part == part ? part : -1);
	}

	/// <summary>
	/// Draws the rectangle (texels inclusive) again from <paramref name="strokes"/>, the part's whole list as it is now
	/// (its mask already in use): what a stroke edit needs. The picture shown stays as it was until that is done.
	/// </summary>
	public void Rerender( List<PicassoItemPaintStroke> strokes, int left, int top, int right, int bottom )
	{
		_replay.Rect( Raster, strokes, 1, left, top, right, bottom );
	}

	/// <summary>
	/// Lays strokes until about <paramref name="texels"/> texels are touched (none while a part's mask is still being
	/// drawn by <paramref name="masks"/>); how many it touched, roughly.
	/// </summary>
	public float Step( float texels, PicassoItemPaintMasks masks )
	{
		if ( _replay.Busy )
		{
			_replay.Step( texels );
			return texels;
		}
		if ( !_playing )
		{
			if ( _jobParts.Count == 0 ) return 0f;
			var mask = masks.Of( Shape, _jobParts[0] );
			if ( mask is null ) return 0f;
			Raster.Mask = mask;
			_player.Start( Raster, _jobStrokes[0], 1 );
			_jobParts.RemoveAt( 0 );
			_jobStrokes.RemoveAt( 0 );
			_playing = true;
		}
		if ( _player.Step( texels ) ) _playing = false;
		return texels;
	}

	/// <summary>Uses part <paramref name="part"/>'s mask for live painting; false until it is drawn.</summary>
	public bool UseMask( int part, PicassoItemPaintMasks masks )
	{
		var mask = masks.Now( Shape, part );
		if ( mask is null ) return false;
		Raster.Mask = mask;
		Part = part;
		return true;
	}

	/// <summary>Takes <paramref name="other"/>'s picture, stroke ids and surface (a live or edited copy starts as what shows).</summary>
	public void CopyFrom( PicassoItemCanvas other )
	{
		Raster.Pixels = other.Raster.Pixels.ToArray();
		Raster.Ids = other.Raster.Ids.ToArray();
		Raster.Channels = other.Raster.Channels is null ? null : other.Raster.Channels.ToArray();
		Raster.Recount();
		Raster.Touched();
		// Shown at once, before any edit drawn over it holds the picture
		Upload();
	}

	/// <summary>
	/// Uploads what changed of the picture, once (the frame's last change included; nothing while an edit is drawn),
	/// and draws a frame's share of the finish maps.
	/// </summary>
	public void Upload()
	{
		if ( _bitmap is null ) return;
		_maps?.Step();
		if ( _replay.Busy ) return;
		if ( Raster.Channels is not null && _maps is null )
		{
			_maps = new PicassoPaintFinishMaps( Raster.Size );
			_maps.Attach( _material );
		}
		if ( PicassoPaintPicture.Copy( Raster, _bitmap, _maps ) ) _texture.Update( _bitmap );
	}

	/// <summary>The picture as a PNG.</summary>
	public byte[] ToPng()
	{
		Upload();
		return _bitmap.ToPng();
	}

	/// <summary>
	/// Lets its pictures go (called once nothing uses it): its material lets go of the picture first, then the picture's
	/// bitmap and texture are freed.
	/// </summary>
	public void Dispose()
	{
		_material?.Set( "g_tColor", Texture.Transparent );
		if ( _texture is not null && _texture.IsValid() ) _texture.Dispose();
		_texture = null;
		_bitmap?.Dispose();
		_bitmap = null;
		_maps?.Dispose();
		_maps = null;
	}
}
