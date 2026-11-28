/// <summary>
/// The paint over one skin material (the citizen's body, or one head): a picture laid out as that material's
/// texture, transparent where nothing is painted, shown through a copy of the addon's paint material
/// (<c>materials/picasso_paint.vmat</c>, Picasso's paint shader: lit and translucent, with the finish maps' slots and
/// the shaders' level of detail; drawn over the skin the way a hair cap is). It is kept as strokes (<see cref="Strokes"/>, the same vector strokes items
/// keep, each on its body part) over a base picture (<see cref="PicassoPaintRaster.Base"/>: paint saved before strokes
/// were kept, or an imported picture), played into the pixels (<see cref="PicassoPaintRaster"/>, where every dab lands)
/// and copied to a bitmap the texture is uploaded from, the changed rectangle only, once a frame at most. A stroke
/// edited is drawn again over its rectangle only (<see cref="Rerender"/>), a share a frame, the picture shown unchanged
/// until done. Strokes are kept to one part by the part mask: each texel's part, drawn from the body's triangles (see
/// <see cref="PicassoBodyMesh.DrawParts"/>). Strokes with a finish add the finish maps
/// (<see cref="PicassoPaintFinishMaps"/>).
/// </summary>
public sealed class PicassoPaintLayer
{
	/// <summary>The picture's width and height, in texels.</summary>
	public const int Size = 512;
	// Picasso's lit, translucent paint material whose metalness, glow and normal maps are slots of its own: a texture
	// set at run time only reaches the shader for slots the material file declares
	const string PaintMaterial = "materials/picasso_paint.vmat";
	// The engine's own hair cap material, the paint material's model: what paint is drawn with (without finishes) where
	// the addon's material isn't (a player whose game lacks the addon's files), never the error material
	const string CapMaterial = "models/citizen_clothes/hair/hair_longbob/textures/hair_longbob_cap.vmat";

	string _key;
	PicassoPaintRaster _raster;
	PicassoPaintReplay _replay = new PicassoPaintReplay();
	PicassoPaintFinishMaps _maps;
	Bitmap _bitmap;
	Texture _texture;
	Material _material;
	// Strokes waiting for the part mask before they are played (a layer loaded before the body was read); meanwhile
	// the saved finished picture shows, and its surface is what is saved and sent
	bool _waiting;
	byte[] _waitingChannels;

	/// <param name="key">The material's file name, lower case (e.g. "body_mode_dark_03").</param>
	public PicassoPaintLayer( string key )
	{
		_key = key;
		_raster = new PicassoPaintRaster( Size );
		_bitmap = new Bitmap( Size, Size );
		_bitmap.Clear( Color.Transparent );
		_texture = _bitmap.ToTexture( false );
		_material = Translucent( _texture );
	}

	public string Key => _key;

	/// <summary>The material that shows it, put over the skin by <see cref="PicassoPaintOverlay"/>.</summary>
	public Material Look => _material;

	/// <summary>Where its dabs land: the pixels, stroke ids, surface and the part mask.</summary>
	public PicassoPaintRaster Raster => _raster;

	/// <summary>Its strokes, oldest first (each one's id in <see cref="PicassoPaintRaster.Ids"/> is its place plus one).</summary>
	public List<PicassoItemPaintStroke> Strokes { get; set; } = new List<PicassoItemPaintStroke>();

	/// <summary>Whether it has its part mask yet: strokes wait for it.</summary>
	public bool HasMask => _raster.Mask is not null;

	/// <summary>Whether anything is painted: set by every stroke, worked out again by <see cref="Recount"/>.</summary>
	public bool HasPaint => _raster.HasPaint || Strokes.Count > 0;

	/// <summary>Whether strokes are being drawn again (an edit, an undo, a load).</summary>
	public bool Busy => _replay.Busy || _waiting;

	/// <summary>The pixels, for reading.</summary>
	public Color[] Pixels => _raster.Pixels;

	/// <summary>Each texel's part in its red channel (see <see cref="PartAt"/>), or null without a mask. For reading.</summary>
	public Color32[] PartMask => _raster.Mask;

	/// <summary>The part of the texel at <paramref name="x"/>, <paramref name="y"/> (0 where no triangle lies), or -1 without a mask.</summary>
	public int PartAt( int x, int y ) => _raster.Mask is null ? -1 : _raster.Mask[y * Size + x].r;

	/// <summary>Takes the part mask, drawn into a bitmap of <see cref="Size"/>; strokes waiting for it are played.</summary>
	public void SetMask( Bitmap parts )
	{
		_raster.Mask = parts.GetPixels32();
		if ( _waiting ) Rebuild();
	}

	/// <summary>Takes all paint off <paramref name="part"/>: its strokes and its base paint; true when there was some.</summary>
	public bool ClearPart( int part )
	{
		if ( _raster.Mask is null ) return false;
		var had = false;
		for ( int i = Strokes.Count - 1; i >= 0; i-- )
		{
			if ( Strokes[i].Part != part ) continue;
			had = true;
		}
		if ( had )
		{
			var kept = new List<PicassoItemPaintStroke>();
			foreach ( var stroke in Strokes )
				if ( stroke.Part != part ) kept.Add( stroke );
			Strokes = kept;
		}
		var cleared = _raster.ClearPart( part );
		if ( had ) Rebuild();
		return had || cleared;
	}

	/// <summary>Takes all paint off, base and strokes.</summary>
	public void ClearAll()
	{
		_replay.Stop();
		_waiting = false;
		Strokes = new List<PicassoItemPaintStroke>();
		_raster.ClearAll();
	}

	/// <summary>Works out again whether anything is painted (a stroke of the eraser may have taken it all).</summary>
	public void Recount() => _raster.Recount();

	/// <summary>Draws the whole layer again from its base and strokes (a share a frame; at once without strokes).</summary>
	public void Rebuild()
	{
		if ( _raster.Mask is null && Strokes.Count > 0 )
		{
			_waiting = true;
			return;
		}
		_waiting = false;
		_waitingChannels = null;
		_replay.Whole( _raster, Strokes, 0 );
	}

	/// <summary>Draws the rectangle (texels inclusive) again from the strokes as they are now.</summary>
	public void Rerender( int left, int top, int right, int bottom )
	{
		if ( _raster.Mask is null ) return;
		_replay.Rect( _raster, Strokes, 0, left, top, right, bottom );
	}

	/// <summary>Gives the stroke ids new numbers after an edit removed or moved a stroke (a share a frame, before <see cref="Rerender"/>'s drawing).</summary>
	public void Renumber( int[] map ) => _replay.Renumber( _raster, map );

	/// <summary>A frame's drawing again, about <paramref name="texels"/> texels.</summary>
	public void Step( float texels ) => _replay.Step( texels );

	/// <summary>Draws everything waiting now.</summary>
	public void Finish()
	{
		if ( !_waiting ) _replay.Finish();
	}

	/// <summary>
	/// Uploads what changed of the picture since (nothing while strokes are drawn again) and draws a frame's share of
	/// the finish maps.
	/// </summary>
	public void Upload()
	{
		_maps?.Step();
		if ( Busy ) return;
		if ( _raster.Channels is not null && _maps is null )
		{
			_maps = new PicassoPaintFinishMaps( Size );
			_maps.Attach( _material );
		}
		if ( PicassoPaintPicture.Copy( _raster, _bitmap, _maps ) ) _texture.Update( _bitmap );
	}

	/// <summary>The picture as a PNG, <paramref name="size"/> texels square (smaller than <see cref="Size"/> to save room).</summary>
	public byte[] ToPng( int size )
	{
		_replay.Finish();
		Upload();
		return size >= Size ? _bitmap.ToPng() : _bitmap.Resize( size, size, true ).ToPng();
	}

	/// <summary>The base paint as a PNG (<paramref name="size"/> texels square), or null for none.</summary>
	public byte[] BaseToPng( int size )
	{
		if ( _raster.Base is null ) return null;
		var picture = new Bitmap( Size, Size );
		picture.SetPixels( _raster.Base );
		var png = size >= Size ? picture.ToPng() : picture.Resize( size, size, true ).ToPng();
		picture.Dispose();
		return png;
	}

	/// <summary>The surface (finish channels) as a PNG, or null when every stroke is matte.</summary>
	public byte[] ChannelsToPng( int size )
	{
		if ( _waiting ) return _waitingChannels;
		_replay.Finish();
		return PicassoPaintFinishMaps.ToPng( _raster.Channels, Size, size );
	}

	/// <summary>
	/// Takes a saved layer: its base picture (<paramref name="basePng"/>, null for none) and surface
	/// (<paramref name="channelsPng"/>), then its strokes played over them. Until they can be played (the body's part
	/// mask is drawn once the Paint page opens), the saved finished picture (<paramref name="shownPng"/>) and surface
	/// (<paramref name="shownChannels"/>) show. False when the base can't be read.
	/// </summary>
	public bool Load( byte[] basePng, byte[] channelsPng, List<PicassoItemPaintStroke> strokes, byte[] shownPng, byte[] shownChannels )
	{
		_replay.Stop();
		_waiting = false;
		_waitingChannels = null;
		var good = true;
		_raster.Base = null;
		_raster.BaseChannels = null;
		_raster.Channels = null;
		if ( basePng is not null && basePng.Length > 0 )
		{
			var loaded = Bitmap.CreateFromBytes( basePng );
			if ( loaded is null || !loaded.IsValid ) good = false;
			else
			{
				if ( loaded.Width != Size || loaded.Height != Size ) loaded = loaded.Resize( Size, Size, true );
				_raster.Base = loaded.GetPixels();
				loaded.Dispose();
			}
		}
		var channels = PicassoPaintFinishMaps.FromPng( channelsPng, Size );
		if ( channels is not null )
		{
			_raster.BaseChannels = channels;
			_raster.Channels = channels.ToArray();
		}
		Strokes = strokes is null ? new List<PicassoItemPaintStroke>() : new List<PicassoItemPaintStroke>( strokes );
		if ( Strokes.Count == 0 )
		{
			_raster.ResetRect( 0, 0, Size - 1, Size - 1 );
			_raster.Recount();
		}
		else
		{
			Rebuild();
			if ( _waiting ) Show( shownPng, shownChannels );
		}
		return good;
	}

	// Shows a saved finished picture and surface while the strokes wait to be played
	void Show( byte[] png, byte[] channels )
	{
		_waitingChannels = channels;
		if ( png is null || png.Length == 0 ) return;
		var loaded = Bitmap.CreateFromBytes( png );
		if ( loaded is null || !loaded.IsValid ) return;
		if ( loaded.Width != Size || loaded.Height != Size ) loaded = loaded.Resize( Size, Size, true );
		_bitmap.Dispose();
		_bitmap = loaded;
		_texture.Update( _bitmap );
		var surface = PicassoPaintFinishMaps.FromPng( channels, Size );
		if ( surface is null ) return;
		_maps ??= new PicassoPaintFinishMaps( Size );
		_maps.Attach( _material );
		_maps.Mark( surface, 0, 0, Size - 1, Size - 1 );
	}

	/// <summary>
	/// A lit translucent material showing <paramref name="texture"/> over the skin (its alpha: how much shows): the
	/// addon's paint material, or the engine's hair cap where the addon's files aren't here.
	/// </summary>
	public static Material Translucent( Texture texture )
	{
		var made = PicassoShipped.Copy( PaintMaterial ) ?? Material.Load( CapMaterial ).CreateCopy();
		made.Set( "g_tColor", texture );
		return made;
	}
}
