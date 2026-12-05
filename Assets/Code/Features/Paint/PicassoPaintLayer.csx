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
/// Memory: while nothing paints on it (the Paint page closed) it sleeps (<see cref="Sleep"/>): the pixels and stroke
/// ids go, the bitmap keeps showing the picture, and <see cref="Wake"/> plays them again from the base and strokes. A
/// saved layer loaded before the page opens reads its base only when its strokes are played. The PNGs it is asked for
/// (saving, sending, outfits) are kept per size while it is unchanged.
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
	// A saved base picture and surface not read yet (read when the strokes are played, or the base is asked for)
	bool _pending;
	byte[] _basePng;
	byte[] _baseChannelsPng;
	// Goes up whenever the picture changes; the PNGs made of it at each size while it, the surface and the base
	// stayed as they are
	int _version;
	int _pngsVersion = -1;
	Color[] _pngsBase;
	Color[] _pngsBaseChannels;
	Color[] _pngsChannels;
	Dictionary<int, byte[]> _pngs = new Dictionary<int, byte[]>();
	Dictionary<int, byte[]> _channelPngs = new Dictionary<int, byte[]>();
	Dictionary<int, byte[]> _basePngs = new Dictionary<int, byte[]>();
	Dictionary<int, byte[]> _baseChannelPngs = new Dictionary<int, byte[]>();
	// What the material shows on its mirrored side (ShowMirror): the mirror layer's picture and finish maps
	bool _mirrorShown;
	Texture _mirrorColour;
	PicassoPaintFinishMaps _mirrorMaps;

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

	/// <summary>Your paint layers its strokes lie on: strokes on hidden ones are skipped, the rest laid as opaque as their layer.</summary>
	public PicassoPaintSheets Sheets
	{
		get => _replay.Sheets;
		set => _replay.Sheets = value;
	}

	public string Key => _key;

	/// <summary>The material that shows it, put over the skin by <see cref="PicassoPaintOverlay"/>.</summary>
	public Material Look => _material;

	/// <summary>
	/// Shows <paramref name="mirror"/> (this layer's mirrored side, <see cref="PicassoBodyMesh.MirrorSuffix"/>; null for
	/// none painted) where the model's texture coordinates run below 0: the right side of a body whose right limbs reuse
	/// the left limbs' texture. Sets the material only when what it shows there changes.
	/// </summary>
	public void ShowMirror( PicassoPaintLayer mirror )
	{
		var colour = mirror is null ? null : mirror._texture;
		var maps = mirror is null ? null : mirror._maps;
		if ( _mirrorShown && colour == _mirrorColour && maps == _mirrorMaps ) return;
		_mirrorShown = true;
		_mirrorColour = colour;
		_mirrorMaps = maps;
		Mirror( _material, colour, maps );
	}

	/// <summary>
	/// Makes <paramref name="material"/> show <paramref name="colour"/> (null: nothing) and <paramref name="maps"/>
	/// (null: no finish) where texture coordinates run below 0, read one texture width to the right, instead of the
	/// edge of its own picture.
	/// </summary>
	public static void Mirror( Material material, Texture colour, PicassoPaintFinishMaps maps )
	{
		if ( material is null ) return;
		material.Set( "g_flPaintMirror", 1f );
		material.Set( "g_tColorMirror", colour ?? Texture.Transparent );
		if ( maps is not null ) maps.AttachMirror( material );
		else PicassoPaintFinishMaps.ClearMirror( material );
	}

	/// <summary>Where its dabs land: the pixels, stroke ids, surface and the part mask (no pixels while it sleeps: <see cref="Awake"/>).</summary>
	public PicassoPaintRaster Raster => _raster;

	/// <summary>Whether its pixels and stroke ids are there to paint on (not asleep, see <see cref="Sleep"/>).</summary>
	public bool Awake => _raster.Pixels is not null;

	/// <summary>Its strokes, oldest first (each one's id in <see cref="PicassoPaintRaster.Ids"/> is its place plus one).</summary>
	public List<PicassoItemPaintStroke> Strokes { get; set; } = new List<PicassoItemPaintStroke>();

	/// <summary>Whether it has its part mask yet: strokes wait for it.</summary>
	public bool HasMask => _raster.Mask is not null;

	/// <summary>Whether anything is painted: set by every stroke, worked out again by <see cref="Recount"/>.</summary>
	public bool HasPaint => _raster.HasPaint || Strokes.Count > 0;

	/// <summary>Whether strokes are being drawn again (an edit, an undo, a load) or the paint counted after.</summary>
	public bool Busy => _replay.Busy || _waiting;

	/// <summary>Whether its pixels are being drawn again (not just counted): nothing may be painted on it meanwhile.</summary>
	public bool Drawing => _replay.Drawing || _waiting;

	/// <summary>Whether strokes are being drawn again or the paint counted now (not waiting for the part mask: the saved picture shows meanwhile).</summary>
	public bool Replaying => _replay.Busy;

	/// <summary>The pixels, for reading (null while asleep).</summary>
	public Color[] Pixels => _raster.Pixels;

	/// <summary>Each texel's part in its red channel (see <see cref="PartAt"/>), or null without a mask. For reading.</summary>
	public Color32[] PartMask => _raster.Mask;

	/// <summary>The base paint under every stroke (read now if it was saved and not read yet), or null for none.</summary>
	public Color[] Base
	{
		get
		{
			DecodeLate();
			return _raster.Base;
		}
		set
		{
			DecodeLate();
			_raster.Base = value;
		}
	}

	/// <summary>The base paint's surface (read now if it was saved and not read yet), or null: matte.</summary>
	public Color[] BaseChannels
	{
		get
		{
			DecodeLate();
			return _raster.BaseChannels;
		}
		set
		{
			DecodeLate();
			_raster.BaseChannels = value;
		}
	}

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
		Wake();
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
		Drop();
		Strokes = new List<PicassoItemPaintStroke>();
		_raster.ClearAll();
	}

	/// <summary>Works out again whether anything is painted (a stroke of the eraser may have taken it all), a share a frame.</summary>
	public void Recount()
	{
		if ( Awake ) _replay.Recount( _raster );
	}

	/// <summary>A stroke starts being painted live: a count of the paint under way stops (the stroke paints; an eraser's end counts again).</summary>
	public void Painting() => _replay.Interrupt();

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
		DecodeLate();
		_replay.Whole( _raster, Strokes, 0 );
	}

	/// <summary>Draws the rectangle (texels inclusive) again from the strokes as they are now.</summary>
	public void Rerender( int left, int top, int right, int bottom )
	{
		if ( _raster.Mask is null ) return;
		// Asleep, the whole of it is played again, this rectangle with it
		if ( !Awake )
		{
			Wake();
			return;
		}
		_replay.Rect( _raster, Strokes, 0, left, top, right, bottom );
	}

	/// <summary>Gives the stroke ids new numbers after an edit removed or moved a stroke (a share a frame, before <see cref="Rerender"/>'s drawing).</summary>
	public void Renumber( int[] map )
	{
		// Asleep there are no ids: playing the strokes again numbers them anew
		if ( Awake ) _replay.Renumber( _raster, map );
	}

	/// <summary>A frame's drawing again, about <paramref name="texels"/> texels.</summary>
	public void Step( float texels ) => _replay.Step( texels );

	/// <summary>
	/// Lays the strokes from place <paramref name="from"/> on (just kept at the end of <see cref="Strokes"/>) over the
	/// picture as it is, a share a frame: for a stroke too much to lay at once, like a fill.
	/// </summary>
	public void Append( int from )
	{
		if ( !Awake || _waiting ) return;
		var places = new List<int>();
		for ( int i = from; i < Strokes.Count; i++ ) places.Add( i );
		_replay.Append( _raster, Strokes, 0, places );
	}

	/// <summary>
	/// Plays its pixels and stroke ids again from its base and strokes when it sleeps (a share a frame, see
	/// <see cref="Busy"/>; the picture shown meanwhile is the one it slept with). Nothing while it is awake or waits
	/// for its part mask.
	/// </summary>
	public void Wake()
	{
		if ( Awake || _waiting ) return;
		Rebuild();
	}

	/// <summary>
	/// Lets its pixels and stroke ids go (5 MB) while nothing paints on it, once its picture shows all of them: the
	/// bitmap, texture, finish maps, base, surface and part mask stay, so it looks the same, saves and sends the same,
	/// and <see cref="Wake"/> plays the same pixels again from its strokes.
	/// </summary>
	public void Sleep()
	{
		if ( !Awake || Busy ) return;
		if ( HasPaint && (_raster.Changed || _raster.SurfaceChanged) ) return;
		_raster.Pixels = null;
		_raster.Ids = null;
	}

	/// <summary>
	/// Uploads what changed of the picture since (nothing while strokes are drawn again) and draws a frame's share of
	/// the finish maps.
	/// </summary>
	public void Upload()
	{
		_maps?.Step();
		Refresh();
	}

	// Copies what changed of the pixels into the picture and uploads it (nothing while strokes are drawn again or asleep)
	void Refresh()
	{
		if ( Drawing || !Awake ) return;
		if ( _raster.Channels is not null && _maps is null )
		{
			_maps = new PicassoPaintFinishMaps( Size );
			_maps.Attach( _material );
		}
		if ( !PicassoPaintPicture.Copy( _raster, _bitmap, _maps ) ) return;
		_texture.Update( _bitmap );
		_version++;
	}

	// Forgets the PNGs made when the picture, its surface or its base changed since
	void CheckPngs()
	{
		if ( _pngsVersion == _version && _pngsBase == _raster.Base && _pngsBaseChannels == _raster.BaseChannels && _pngsChannels == _raster.Channels ) return;
		_pngs.Clear();
		_channelPngs.Clear();
		_basePngs.Clear();
		_baseChannelPngs.Clear();
		_pngsVersion = _version;
		_pngsBase = _raster.Base;
		_pngsBaseChannels = _raster.BaseChannels;
		_pngsChannels = _raster.Channels;
	}

	/// <summary>The picture as a PNG, <paramref name="size"/> texels square (smaller than <see cref="Size"/> to save room).</summary>
	public byte[] ToPng( int size )
	{
		// Being drawn again, the picture as shown (the network asks again once it is done, see the paint system's ExportShown)
		Refresh();
		CheckPngs();
		var at = Math.Min( size, Size );
		if ( _pngs.ContainsKey( at ) ) return _pngs[at];
		var png = at >= Size ? _bitmap.ToPng() : PicassoPaintFinishMaps.SmallPng( _bitmap, at );
		_pngs[at] = png;
		return png;
	}

	/// <summary>The base paint as a PNG (<paramref name="size"/> texels square), or null for none.</summary>
	public byte[] BaseToPng( int size )
	{
		DecodeLate();
		if ( _raster.Base is null ) return null;
		CheckPngs();
		var at = Math.Min( size, Size );
		if ( _basePngs.ContainsKey( at ) ) return _basePngs[at];
		var picture = new Bitmap( Size, Size );
		picture.SetPixels( _raster.Base );
		var png = at >= Size ? picture.ToPng() : PicassoPaintFinishMaps.SmallPng( picture, at );
		picture.Dispose();
		_basePngs[at] = png;
		return png;
	}

	/// <summary>The base paint's surface as a PNG (<paramref name="size"/> texels square), or null when it is matte.</summary>
	public byte[] BaseChannelsToPng( int size )
	{
		DecodeLate();
		if ( _raster.BaseChannels is null ) return null;
		CheckPngs();
		var at = Math.Min( size, Size );
		if ( _baseChannelPngs.ContainsKey( at ) ) return _baseChannelPngs[at];
		var png = PicassoPaintFinishMaps.ToPng( _raster.BaseChannels, Size, at );
		_baseChannelPngs[at] = png;
		return png;
	}

	/// <summary>The surface (finish channels) as a PNG, or null when every stroke is matte.</summary>
	public byte[] ChannelsToPng( int size )
	{
		if ( _waiting ) return _waitingChannels;
		Refresh();
		if ( _raster.Channels is null ) return null;
		CheckPngs();
		var at = Math.Min( size, Size );
		if ( _channelPngs.ContainsKey( at ) ) return _channelPngs[at];
		var png = PicassoPaintFinishMaps.ToPng( _raster.Channels, Size, at );
		_channelPngs[at] = png;
		return png;
	}

	/// <summary>
	/// Takes a saved layer: its base picture (<paramref name="basePng"/>, null for none) and surface
	/// (<paramref name="channelsPng"/>), then its strokes played over them. Until they can be played (the body's part
	/// mask is drawn once the Paint page opens), the saved finished picture (<paramref name="shownPng"/>) and surface
	/// (<paramref name="shownChannels"/>) show, and the base is read only then. False when the base can't be read.
	/// </summary>
	public bool Load( byte[] basePng, byte[] channelsPng, List<PicassoItemPaintStroke> strokes, byte[] shownPng, byte[] shownChannels )
	{
		_replay.Stop();
		_waiting = false;
		_waitingChannels = null;
		_raster.Base = null;
		_raster.BaseChannels = null;
		_raster.Channels = null;
		_version++;
		_pending = true;
		_basePng = basePng;
		_baseChannelsPng = channelsPng;
		Strokes = strokes is null ? new List<PicassoItemPaintStroke>() : new List<PicassoItemPaintStroke>( strokes );
		if ( Strokes.Count > 0 && _raster.Mask is null )
		{
			// Nothing to play on yet: the pixels come with the mask
			_waiting = true;
			_raster.Pixels = null;
			_raster.Ids = null;
			Show( shownPng, shownChannels );
			return true;
		}

		var good = Decode();
		if ( Strokes.Count == 0 )
		{
			_raster.ResetRect( 0, 0, Size - 1, Size - 1 );
			// Counted a share a frame; till then the base is taken as paint
			_raster.HasPaint = _raster.Base is not null;
			_replay.Recount( _raster );
		}
		else Rebuild();
		return good;
	}

	// Reads the saved base picture and surface not read yet; false when the base can't be read
	bool Decode()
	{
		if ( !_pending ) return true;
		var basePng = _basePng;
		var channelsPng = _baseChannelsPng;
		Drop();
		var good = true;
		if ( basePng is not null && basePng.Length > 0 )
		{
			var loaded = Bitmap.CreateFromBytes( basePng );
			if ( loaded is null || !loaded.IsValid ) good = false;
			else
			{
				if ( loaded.Width != Size || loaded.Height != Size ) loaded = PicassoPaintFinishMaps.Resized( loaded, Size );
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
		return good;
	}

	// Reads a saved base later than its load (its strokes played, or the base asked for)
	void DecodeLate()
	{
		if ( !Decode() ) Log.Warning( $"Picasso paint: the paint for {_key} couldn't be read; that layer starts bare" );
	}

	// Forgets a saved base not read yet (the base is replaced)
	void Drop()
	{
		_pending = false;
		_basePng = null;
		_baseChannelsPng = null;
	}

	// Shows a saved finished picture and surface while the strokes wait to be played
	void Show( byte[] png, byte[] channels )
	{
		_waitingChannels = channels;
		if ( png is null || png.Length == 0 ) return;
		var loaded = Bitmap.CreateFromBytes( png );
		if ( loaded is null || !loaded.IsValid ) return;
		var whole = loaded.Width == Size && loaded.Height == Size;
		if ( !whole ) loaded = PicassoPaintFinishMaps.Resized( loaded, Size );
		_bitmap.Dispose();
		_bitmap = loaded;
		_texture.Update( _bitmap );
		_version++;
		// The picture is this PNG's pixels: asked for at full size, the PNG itself
		if ( whole )
		{
			CheckPngs();
			_pngs[Size] = png;
		}
		var surface = PicassoPaintFinishMaps.FromPng( channels, Size );
		if ( surface is null ) return;
		_maps ??= new PicassoPaintFinishMaps( Size );
		_maps.Attach( _material );
		_maps.Mark( surface, 0, 0, Size - 1, Size - 1 );
	}

	/// <summary>
	/// Frees it for good (its paint was replaced): the bitmaps now, the textures through <paramref name="retired"/>
	/// once nothing can draw them.
	/// </summary>
	public void Dispose( PicassoPaintRetired retired )
	{
		_replay.Stop();
		_waiting = false;
		Drop();
		_bitmap?.Dispose();
		_bitmap = null;
		retired.Add( _texture );
		_texture = null;
		_maps?.Release( retired );
		_maps = null;
		_raster.Pixels = null;
		_raster.Ids = null;
		_raster.Base = null;
		_raster.BaseChannels = null;
		_raster.Channels = null;
		_raster.Mask = null;
		_pngs.Clear();
		_channelPngs.Clear();
		_basePngs.Clear();
		_baseChannelPngs.Clear();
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
