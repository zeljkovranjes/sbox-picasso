/// <summary>
/// Another player's paint as this client shows it: whose (their connection id), the body it is on, their paint
/// (<see cref="Record"/>, and its content hash), each painted layer's material by key (pictures from
/// <see cref="PicassoPaintPictures"/>, nothing kept to paint with), the copies showing it
/// (<see cref="PicassoPaintOverlay"/>, and <see cref="PicassoPaintEyes"/> for the eyes), and which layers the body
/// shows on its skin, face and eyes, worked out again only when <see cref="Stale"/> or what the body shows changes. Let
/// go (<see cref="Unload"/>) while the player is far away and when they go: the pictures it showed are released, its
/// finish maps freed.
/// </summary>
public sealed class PicassoPaintRemote
{
	public string Id { get; set; } = "";
	public SkinnedModelRenderer Body { get; set; }
	public PicassoAppearanceSight Sight { get; set; }
	public PicassoPaintSave Record { get; set; }
	public string Hash { get; set; } = "";
	public Dictionary<string, Material> Looks { get; set; } = new Dictionary<string, Material>();

	// The finish maps of layers with finished strokes, by layer key (made at a quarter of a layer's texels)
	Dictionary<string, PicassoPaintFinishMaps> _maps = new Dictionary<string, PicassoPaintFinishMaps>();
	const int MapSize = 256;
	// The picture each layer's material shows, by layer key: its key in the pictures (one use of it each)
	Dictionary<string, string> _pictures = new Dictionary<string, string>();
	// The texture each layer's picture is, by layer key: a mirrored side's shows on its layer's material
	Dictionary<string, Texture> _colours = new Dictionary<string, Texture>();
	public PicassoPaintOverlay Overlay { get; set; } = new PicassoPaintOverlay();
	public PicassoPaintEyes Eyes { get; set; } = new PicassoPaintEyes();

	/// <summary>Whether its materials were let go (far away): <see cref="Take"/> makes them again.</summary>
	public bool Unloaded { get; set; } = true;

	/// <summary>Whether the layers shown must be worked out again (new paint came).</summary>
	public bool Stale { get; set; } = true;

	/// <summary>The body groups shown when they were last worked out.</summary>
	public ulong Groups { get; set; }

	public string SkinKey { get; set; } = "";
	public Material SkinLook { get; set; }
	public string FaceKey { get; set; } = "";
	public Material FaceLook { get; set; }
	public string EyesKey { get; set; } = "";
	public Material EyesLook { get; set; }

	/// <summary><paramref name="key"/> when one of the layers has it, else "" (nothing painted there).</summary>
	public string Known( string key ) => key != "" && Looks.ContainsKey( key ) ? key : "";

	/// <summary>The material of layer <paramref name="key"/>, or null.</summary>
	public Material LookOf( string key ) => key != "" && Looks.ContainsKey( key ) ? Looks[key] : null;

	/// <summary>
	/// Makes the materials of <see cref="Record"/>'s layers (at most <paramref name="most"/>), pictures shared through
	/// <paramref name="pictures"/>: a layer already shown gets its new picture in place, so the copies keep their
	/// material (the same picture again costs nothing); a layer no longer painted goes.
	/// </summary>
	public void Take( int most, PicassoPaintPictures pictures )
	{
		var kept = new List<string>();
		if ( Record is not null && Record.Layers is not null )
		{
			foreach ( var saved in Record.Layers )
			{
				if ( kept.Count >= most ) break;
				if ( saved is null || saved.Key is null || saved.Key == "" || kept.Contains( saved.Key ) ) continue;

				var picture = Hash + "/" + saved.Key;
				var held = _pictures.ContainsKey( saved.Key ) ? _pictures[saved.Key] : null;
				if ( held == picture && Looks.ContainsKey( saved.Key ) )
				{
					// The same paint: its material, picture and finish stay as they are
					kept.Add( saved.Key );
					continue;
				}
				var texture = pictures.Take( picture, saved.Png );
				if ( texture is null ) continue;
				if ( Looks.ContainsKey( saved.Key ) ) Looks[saved.Key].Set( "g_tColor", texture );
				else Looks[saved.Key] = PicassoPaintLayer.Translucent( texture );
				if ( held is not null ) pictures.Release( held );
				_pictures[saved.Key] = picture;
				_colours[saved.Key] = texture;
				ShowFinish( saved );
				kept.Add( saved.Key );
			}
		}
		Mirror( kept );

		var gone = new List<string>();
		foreach ( var key in Looks.Keys )
			if ( !kept.Contains( key ) ) gone.Add( key );
		foreach ( var key in gone )
		{
			Looks.Remove( key );
			_colours.Remove( key );
		}
		ReleasePictures( kept, pictures );
		DropMaps( kept, pictures.Retired );
		Unloaded = false;
		Stale = true;
	}

	// Each layer's material shows its mirrored side (the right limbs of a body reusing the left ones' texture), made
	// clear for a layer with only that side painted; a layer without one shows nothing there
	void Mirror( List<string> kept )
	{
		var count = kept.Count;
		for ( int i = 0; i < count; i++ )
		{
			var key = kept[i];
			if ( !PicassoBodyMesh.IsMirror( key ) ) continue;
			var main = PicassoBodyMesh.BaseOf( key );
			if ( !Looks.ContainsKey( main ) ) Looks[main] = PicassoPaintLayer.Translucent( Texture.Transparent );
			if ( !kept.Contains( main ) ) kept.Add( main );
		}
		foreach ( var key in kept )
		{
			if ( PicassoBodyMesh.IsMirror( key ) ) continue;
			var mirror = key + PicassoBodyMesh.MirrorSuffix;
			var shown = kept.Contains( mirror );
			PicassoPaintLayer.Mirror( Looks[key], shown && _colours.ContainsKey( mirror ) ? _colours[mirror] : null, shown && _maps.ContainsKey( mirror ) ? _maps[mirror] : null );
		}
	}

	// A layer's strokes' finishes (metal, gloss, glow) on its material, when it has any
	void ShowFinish( PicassoPaintLayerSave saved )
	{
		var channels = PicassoPaintFinishMaps.FromPng( saved.Channels, MapSize );
		if ( channels is null ) return;
		if ( !_maps.ContainsKey( saved.Key ) ) _maps[saved.Key] = new PicassoPaintFinishMaps( MapSize );
		var maps = _maps[saved.Key];
		maps.Mark( channels, 0, 0, MapSize - 1, MapSize - 1 );
		maps.Attach( Looks[saved.Key] );
	}

	/// <summary>Draws a frame's share of each finished layer's finish maps (their surface comes in whole).</summary>
	public void StepMaps()
	{
		foreach ( var maps in _maps.Values ) maps.Step();
	}

	// Releases the pictures of layers not kept
	void ReleasePictures( List<string> kept, PicassoPaintPictures pictures )
	{
		var gone = new List<string>();
		foreach ( var key in _pictures.Keys )
			if ( !kept.Contains( key ) ) gone.Add( key );
		foreach ( var key in gone )
		{
			pictures.Release( _pictures[key] );
			_pictures.Remove( key );
		}
	}

	void DropMaps( List<string> kept, PicassoPaintRetired retired )
	{
		var gone = new List<string>();
		foreach ( var key in _maps.Keys )
			if ( !kept.Contains( key ) ) gone.Add( key );
		foreach ( var key in gone )
		{
			_maps[key].Release( retired );
			_maps.Remove( key );
		}
	}

	/// <summary>Takes the paint off the body and lets its materials go, keeping the record to make them again.</summary>
	public void Unload( PicassoPaintPictures pictures )
	{
		Overlay.Hide();
		Eyes.Hide();
		Looks.Clear();
		_colours.Clear();
		var none = new List<string>();
		ReleasePictures( none, pictures );
		DropMaps( none, pictures.Retired );
		Unloaded = true;
		Stale = true;
	}
}
