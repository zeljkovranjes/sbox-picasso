/// <summary>
/// Still pictures of dressed models, rendered once and kept: a card asks <see cref="Still"/> for a key (what the
/// picture shows: a model and how it is dressed, e.g. a skin code's fingerprint) and gets the picture, or null while it
/// waits its turn. One picture is made at a time, off-screen, far below the world: a stand-in renderer carrying the
/// model, dressed by the owner (<see cref="Dress"/>, called every frame until it says the look is on, at most
/// <see cref="WaitSeconds"/>), lit by a key, fill and rim light, framed by its bounds and then by the alpha box of what
/// was drawn (the Sandbox ThumbnailCamera's way, as Models' stills do; framed again while a draw comes out cut or off its
/// middle), and drawn into a <see cref="Size"/> × <see cref="Height"/> bitmap (<see cref="Aspect"/>) with a clear
/// background. With a folder, the PNG is kept on disk (<c>FileSystem.Data</c>) and read back the next time, so a
/// picture is rendered once per machine. Pictures are freed by <see cref="Hold"/> / <see cref="Sweep"/> around a
/// list's build (the ones not asked for again go) and by <see cref="Destroy"/>. One render-to-texture camera and no
/// scene of its own: preview scenes a card each grew the editor by GBs.
/// </summary>
public sealed class PicassoStillCache
{
	const float Fov = 24f;
	// How much of the picture the model fills, the pixels the alpha scan steps over, the least alpha that counts
	const float Fill = 0.9f;
	const int ScanStep = 4;
	const int DrawnAlpha = 8;
	// How many times a picture may be framed again by what it drew (a draw that came out cut off or small: the toolgun's
	// view model while the stand-in still let go of the model before it, 2026-12-05); how far off a fitted picture may
	// be (its share of the picture, and its middle in pixels: the scan's step leaves this much slack)
	const int MostReframes = 6;
	const float FillSlack = 0.12f;
	const float MiddleSlack = 10f;

	string _tag;
	string _folder;
	Dictionary<string, Texture> _pictures = new Dictionary<string, Texture>();
	// Pictures made here (ours to free); the others came from Texture.Load, the engine's copies
	Dictionary<string, bool> _made = new Dictionary<string, bool>();
	List<string> _failed = new List<string>();
	// Keys asked for since Hold, and the queue: key, model, the owner's dress data
	List<string> _used = new List<string>();
	List<string> _queueKeys = new List<string>();
	List<string> _queueModels = new List<string>();
	List<string> _queueData = new List<string>();
	List<string> _gone = new List<string>();

	string _making = "";
	string _makingData = "";
	int _step;
	float _since;
	int _reframes;
	bool _focused;
	Vector3 _centre;
	GameObject _holder;
	SkinnedModelRenderer _stand;
	CameraComponent _camera;
	List<PointLight> _lamps = new List<PointLight>();
	Bitmap _bitmap;

	/// <param name="tag">The render tag only the pictures' objects carry (the stand-in, its lights; the camera draws only it).</param>
	/// <param name="folder">Where PNGs are kept under <c>FileSystem.Data</c> ("" keeps none).</param>
	/// <param name="size">The pictures' width in pixels (their height is it over <see cref="Aspect"/>).</param>
	public PicassoStillCache( string tag, string folder, int size )
	{
		_tag = tag;
		_folder = folder ?? "";
		Size = Math.Clamp( size, 32, 512 );
	}

	/// <summary>The pictures' width in pixels.</summary>
	public int Size { get; private set; }

	/// <summary>The pictures' width over their height (1 square, 2 twice as wide): set before the first picture is asked for.</summary>
	public float Aspect { get; set; } = 1f;

	/// <summary>The pictures' height in pixels.</summary>
	public int Height => Math.Max( 16, (int)MathF.Round( Size / MathF.Max( Aspect, 0.25f ) ) );

	/// <summary>The most PNGs kept in the folder: past it, the least recently used go first (about 50 KB each).</summary>
	public int MostFiles { get; set; } = 400;

	/// <summary>
	/// Where the stand-in stands: far below the world, so nothing of the game is near (only what carries the tag is drawn
	/// anyway). Each cache its own spot and tag (Models' stills use 8000, 0, -30000).
	/// </summary>
	public Vector3 Spot { get; set; } = new Vector3( -8000f, 0f, -30000f );

	/// <summary>Which way the camera looks at the model (yaw 0 looks along +x).</summary>
	public Angles View { get; set; } = new Angles( 12f, 215f, 0f );

	/// <summary>The most seconds a model waits for <see cref="Dress"/> to say its look is on before it is drawn anyway.</summary>
	public float WaitSeconds { get; set; } = 3f;

	/// <summary>
	/// Dresses the stand-in for the picture being made (its dress data: <see cref="DressData"/>, the owner's, e.g. a
	/// skin's code), every frame while it waits; true once the look is fully on. Null: drawn as the model comes.
	/// (One parameter: scripts get only Func&lt;T, TResult&gt;.)
	/// </summary>
	public System.Func<SkinnedModelRenderer, bool> Dress { get; set; }

	/// <summary>
	/// Frames part of the stand-in instead of all of it (e.g. one eye of a body): the world centre in xyz and the radius
	/// to fit in w, asked once the look is on. A w of 0 or less, or null: framed by its bounds and then by what was
	/// drawn. A focused picture is not framed again by what was drawn (see-through parts round it would count).
	/// </summary>
	public System.Func<SkinnedModelRenderer, Vector4> Focus { get; set; }

	/// <summary>
	/// Keeps glowing parts (Picasso's effects and additive sprites add light with alpha 0, which on the transparent
	/// background would be cut by the framing and drawn as nothing): right after each render, before the alpha-box
	/// scan, the picture is made straight-alpha with any pixel brighter than its alpha taking its brightness as alpha.
	/// Off by default (other stills unchanged); only for pictures up to <see cref="GlowMostSize"/>², so one pass stays far
	/// under a script call's instruction limit.
	/// </summary>
	public bool KeepsGlow { get; set; }
	public const int GlowMostSize = 256;

	/// <summary>The dress data of the picture being made ("" for none).</summary>
	public string DressData => _makingData;

	/// <summary>Takes the owner's dressing off the stand-in (after each picture).</summary>
	public System.Action<SkinnedModelRenderer> Undress { get; set; }

	/// <summary>How many pictures it keeps, and how many wait (for checks).</summary>
	public int Count => _pictures.Count;
	public int Waiting => _queueKeys.Count + (_making != "" ? 1 : 0);

	/// <summary>
	/// The picture for <paramref name="key"/>: kept, read from disk, or (null) queued to be made of
	/// <paramref name="model"/> dressed with <paramref name="data"/>. Also marks it in use (see <see cref="Sweep"/>).
	/// </summary>
	public Texture Still( string key, string model, string data )
	{
		if ( string.IsNullOrEmpty( key ) ) return null;
		if ( !_used.Contains( key ) ) _used.Add( key );
		if ( _pictures.ContainsKey( key ) ) return _pictures[key];
		if ( _failed.Contains( key ) ) return null;
		var kept = Read( key );
		if ( kept is not null )
		{
			_pictures[key] = kept;
			return kept;
		}
		if ( key != _making && !_queueKeys.Contains( key ) )
		{
			_queueKeys.Add( key );
			_queueModels.Add( model ?? "" );
			_queueData.Add( data ?? "" );
		}
		return null;
	}

	/// <summary>Whether the picture for <paramref name="key"/> couldn't be made (its model didn't load or drew nothing).</summary>
	public bool Failed( string key ) => _failed.Contains( key ?? "" );

	/// <summary>Before a list is built: nothing is in use until asked for again.</summary>
	public void Hold() => _used.Clear();

	/// <summary>After a list is built: pictures and queued requests nothing asked for since <see cref="Hold"/> go (made ones freed).</summary>
	public void Sweep()
	{
		_gone.Clear();
		foreach ( var key in _pictures.Keys )
			if ( !_used.Contains( key ) ) _gone.Add( key );
		foreach ( var key in _gone ) Drop( key );
		for ( int i = _queueKeys.Count - 1; i >= 0; i-- )
		{
			if ( _used.Contains( _queueKeys[i] ) ) continue;
			_queueKeys.RemoveAt( i );
			_queueModels.RemoveAt( i );
			_queueData.RemoveAt( i );
		}
	}

	void Drop( string key )
	{
		var texture = _pictures[key];
		_pictures.Remove( key );
		if ( _made.ContainsKey( key ) && texture is not null ) texture.Dispose();
		_made.Remove( key );
	}

	/// <summary>Every frame: one stage of the picture being made (dress, frame, draw), or the next one started.</summary>
	public void Step()
	{
		if ( _making == "" )
		{
			if ( _queueKeys.Count == 0 )
			{
				Rest();
				return;
			}
			Begin();
			return;
		}

		var dress = Dress;
		var ready = dress is null || dress( _stand );
		if ( _step == 0 )
		{
			if ( !ready && RealTime.Now - _since < WaitSeconds ) return;
			_step = 1;
			FirstLook();
			return;
		}
		Finish();
	}

	// The next queued picture: its model on the stand-in (dressed from the next frame on)
	void Begin()
	{
		_making = _queueKeys[0];
		var path = _queueModels[0];
		_makingData = _queueData[0];
		_queueKeys.RemoveAt( 0 );
		_queueModels.RemoveAt( 0 );
		_queueData.RemoveAt( 0 );
		var model = path == "" ? null : Model.Load( path );
		if ( model is null || model.IsError )
		{
			Fail();
			return;
		}
		if ( _holder is null || !_holder.IsValid() ) Make();
		_stand.Model = model;
		_stand.LocalPosition = Vector3.Zero;
		var size = MathF.Max( model.Bounds.Size.Length, 8f );
		Lamp( 0, new Vector3( size * 1.2f, size * 0.6f, size * 1.1f ), size );
		Lamp( 1, new Vector3( size * 1.1f, -size * 0.9f, size * 0.5f ), size );
		Lamp( 2, new Vector3( -size * 0.9f, 0f, size * 1.2f ), size );
		_step = 0;
		_reframes = 0;
		_since = RealTime.Now;
	}

	// Framed by its bounds from far enough that nothing is cut, drawn, then framed again by what was drawn
	void FirstLook()
	{
		var focusOn = Focus;
		var focus = focusOn is null ? Vector4.Zero : focusOn( _stand );
		var bounds = _stand.Bounds;
		if ( focus.w <= 0f && bounds.Size.Length < 0.5f )
		{
			Fail();
			return;
		}
		_centre = focus.w > 0f ? new Vector3( focus.x, focus.y, focus.z ) : bounds.Center;
		_focused = focus.w > 0f;
		var view = Rotation.From( View );
		var tan = MathF.Tan( Fov * 0.5f * MathF.PI / 180f );
		// A focus fits its diameter in the picture (Fill of it); bounds fit their diagonal from further out
		var reach = focus.w > 0f ? focus.w * 2f / Fill : bounds.Size.Length;
		var distance = focus.w > 0f ? reach * 0.5f / tan : reach * 0.65f / tan;
		_camera.WorldRotation = view;
		_camera.WorldPosition = _centre - view.Forward * distance;
		_camera.ZNear = focus.w > 0f ? MathF.Max( 0.05f, distance * 0.2f ) : 0.5f;
		_camera.ZFar = distance + reach * 2f;
		if ( !Draw() )
		{
			Fail();
			return;
		}
		if ( _focused ) return;
		var drawn = Drawn();
		if ( drawn.Width <= 0f )
		{
			Fail();
			return;
		}
		FrameDrawn( drawn );
	}

	// The camera moved so what was drawn fills the picture (Fill of it) in its middle: a picture cut at an edge steps
	// well back first (its box is smaller than the model), and is framed again by the next draw
	void FrameDrawn( Rect drawn )
	{
		var view = _camera.WorldRotation;
		var tan = MathF.Tan( Fov * 0.5f * MathF.PI / 180f );
		var height = Height;
		var depth = Vector3.Dot( _centre - _camera.WorldPosition, view.Forward );
		var perPixel = 2f * depth * tan / height;
		var offset = drawn.Center - new Vector2( Size * 0.5f, height * 0.5f );
		var scale = MathF.Max( drawn.Width / Size, drawn.Height / height ) / Fill;
		if ( Cut( drawn ) ) scale = MathF.Max( scale, 1.6f );
		var at = _camera.WorldPosition + view.Right * (offset.x * perPixel) - view.Up * (offset.y * perPixel);
		_camera.WorldPosition = at + view.Forward * (depth * (1f - scale));
	}

	// Whether what was drawn touches an edge of the picture (part of it lies outside)
	bool Cut( Rect drawn ) => drawn.Left <= 0f || drawn.Top <= 0f || drawn.Right >= Size || drawn.Bottom >= Height;

	// Whether what was drawn fills the picture as framing meant (not cut, about Fill of it, in its middle)
	bool Fits( Rect drawn )
	{
		if ( Cut( drawn ) ) return false;
		var fill = MathF.Max( drawn.Width / Size, drawn.Height / Height );
		if ( MathF.Abs( fill - Fill ) > FillSlack ) return false;
		var offset = drawn.Center - new Vector2( Size * 0.5f, Height * 0.5f );
		return MathF.Abs( offset.x ) <= MiddleSlack && MathF.Abs( offset.y ) <= MiddleSlack;
	}

	// Drawn again in its frame (framed again while what it draws doesn't fit, a few times at most), kept on disk and in memory
	void Finish()
	{
		if ( !Draw() )
		{
			Fail();
			return;
		}
		var drawn = Drawn();
		if ( drawn.Width <= 0f )
		{
			Fail();
			return;
		}
		if ( !_focused && _reframes < MostReframes && !Fits( drawn ) )
		{
			_reframes++;
			FrameDrawn( drawn );
			return;
		}
		if ( _folder != "" )
		{
			var png = _bitmap.ToPng();
			if ( png is not null && png.Length > 0 )
			{
				try
				{
					FileSystem.Data.CreateDirectory( _folder );
					FileSystem.Data.WriteAllBytes( PathOf( _making ), png );
					Used( _making );
					Trim();
					SaveIndex();
				}
				catch ( Exception e )
				{
					Log.Warning( $"Picasso stills: couldn't keep a picture: {e.Message}" );
				}
			}
		}
		// Kept from the bitmap in hand (Texture.Load keeps a file's first picture for the session)
		if ( _pictures.ContainsKey( _making ) ) Drop( _making );
		_pictures[_making] = _bitmap.ToTexture( false );
		_made[_making] = true;
		Done();
	}

	bool Draw()
	{
		if ( _camera is null || !_camera.IsValid() ) return false;
		if ( _bitmap is null ) _bitmap = new Bitmap( Size, Height );
		_bitmap.Clear( Color.Transparent );
		_camera.RenderToBitmap( _bitmap, false );
		if ( KeepsGlow && Size <= GlowMostSize ) KeepGlow();
		return true;
	}

	// The render is premultiplied (added light has rgb over alpha 0): made straight, alpha raised to the brightness.
	// Fixed in place in the array the bitmap hands out (one per render) and written back only when something changed.
	void KeepGlow()
	{
		var pixels = _bitmap.GetPixels();
		var changed = false;
		for ( int i = 0; i < pixels.Length; i++ )
		{
			var c = pixels[i];
			var bright = MathF.Max( c.r, MathF.Max( c.g, c.b ) );
			if ( bright <= 0.002f || (c.a >= 0.998f && bright <= 1f) ) continue;
			var alpha = MathF.Min( 1f, MathF.Max( c.a, bright ) );
			pixels[i] = new Color( MathF.Min( 1f, c.r / alpha ), MathF.Min( 1f, c.g / alpha ), MathF.Min( 1f, c.b / alpha ), alpha );
			changed = true;
		}
		if ( changed ) _bitmap.SetPixels( pixels );
	}

	// The drawn shape's box in the bitmap (pixels with alpha), every few pixels; empty when nothing was drawn
	Rect Drawn()
	{
		var pixels = _bitmap.GetPixels32();
		var height = Height;
		var minX = Size;
		var minY = height;
		var maxX = -1;
		var maxY = -1;
		for ( int y = 0; y < height; y += ScanStep )
		{
			var row = y * Size;
			for ( int x = 0; x < Size; x += ScanStep )
			{
				if ( pixels[row + x].a < DrawnAlpha ) continue;
				if ( x < minX ) minX = x;
				if ( x > maxX ) maxX = x;
				if ( y < minY ) minY = y;
				if ( y > maxY ) maxY = y;
			}
		}
		if ( maxX < 0 ) return new Rect( 0f, 0f, 0f, 0f );
		return new Rect( minX, minY, maxX - minX + ScanStep, maxY - minY + ScanStep );
	}

	void Fail()
	{
		if ( _making != "" && !_failed.Contains( _making ) ) _failed.Add( _making );
		Done();
	}

	// The model and its dressing off the stand-in
	void Done()
	{
		var undress = Undress;
		if ( undress is not null && _stand is not null && _stand.IsValid() ) undress( _stand );
		if ( _stand is not null && _stand.IsValid() ) _stand.Model = null;
		_making = "";
		_makingData = "";
		_step = 0;
	}

	// Nothing asked: the stand-in and the bitmap go
	void Rest()
	{
		if ( _holder is not null && _holder.IsValid() ) _holder.Destroy();
		_holder = null;
		_stand = null;
		_camera = null;
		_lamps.Clear();
		if ( _bitmap is not null ) _bitmap.Dispose();
		_bitmap = null;
	}

	// The stand-in, its lights and camera, far below the world, each carrying the tag the camera draws
	void Make()
	{
		_holder = new GameObject( true, "Picasso stills" );
		_holder.Flags = _holder.Flags | GameObjectFlags.NotSaved | GameObjectFlags.NotNetworked;
		_holder.NetworkMode = NetworkMode.Never;
		_holder.WorldPosition = Spot;

		var stand = new GameObject( _holder, true, "Stand-in" );
		stand.Tags.Add( _tag );
		_stand = stand.AddComponent<SkinnedModelRenderer>();
		_stand.UseAnimGraph = false;

		_lamps.Clear();
		_lamps.Add( MakeLamp( new Color( 3.2f, 3.1f, 3f ) ) );
		_lamps.Add( MakeLamp( new Color( 1.3f, 1.35f, 1.45f ) ) );
		_lamps.Add( MakeLamp( new Color( 2f, 2f, 2.1f ) ) );

		var eye = new GameObject( _holder, true, "Camera" );
		_camera = eye.AddComponent<CameraComponent>();
		_camera.FieldOfView = Fov;
		_camera.FovAxis = CameraComponent.Axis.Vertical;
		_camera.BackgroundColor = Color.Transparent;
		_camera.RenderTags.Add( _tag );
		_camera.Priority = -100;
		_camera.IsMainCamera = false;
		_camera.Enabled = false;
	}

	PointLight MakeLamp( Color colour )
	{
		var lamp = new GameObject( _holder, true, "Light" );
		lamp.Tags.Add( _tag );
		var point = lamp.AddComponent<PointLight>();
		point.LightColor = colour;
		point.Shadows = false;
		return point;
	}

	// Light `index` at `at` from the stand-in, reaching six of the model's sizes
	void Lamp( int index, Vector3 at, float size )
	{
		var lamp = _lamps[index];
		lamp.LocalPosition = at;
		lamp.Radius = size * 6f;
	}

	// ---- The folder's index: its files' names, least recently used first, in <folder>/index.json (rebuilt from the
	// folder's PNGs when it is missing), so the folder is trimmed to MostFiles

	List<string> _files;
	bool _indexChanged;

	string IndexPath => _folder + "/index.json";

	List<string> Files()
	{
		if ( _files is not null ) return _files;
		_files = new List<string>();
		try
		{
			if ( FileSystem.Data.FileExists( IndexPath ) )
			{
				var kept = Json.Deserialize<List<string>>( FileSystem.Data.ReadAllText( IndexPath ) );
				if ( kept is not null ) _files = kept;
			}
			else if ( FileSystem.Data.DirectoryExists( _folder ) )
			{
				foreach ( var file in FileSystem.Data.FindFile( _folder, "*.png", false ) )
				{
					// Found files may come with their folder: the name alone
					var name = file.Replace( '\\', '/' );
					var slash = name.LastIndexOf( '/' );
					_files.Add( slash >= 0 ? name.Substring( slash + 1 ) : name );
				}
				_indexChanged = true;
			}
		}
		catch ( Exception e )
		{
			Log.Warning( $"Picasso stills: couldn't read the index of {_folder}: {e.Message}" );
		}
		return _files;
	}

	// A picture's file used now: last in the index
	void Used( string key )
	{
		var name = Safe( key ) + ".png";
		var files = Files();
		var at = files.IndexOf( name );
		if ( at == files.Count - 1 && at >= 0 ) return;
		if ( at >= 0 ) files.RemoveAt( at );
		files.Add( name );
		_indexChanged = true;
	}

	// The least recently used files out, past MostFiles
	void Trim()
	{
		var files = Files();
		while ( files.Count > Math.Max( MostFiles, 1 ) )
		{
			var path = _folder + "/" + files[0];
			files.RemoveAt( 0 );
			_indexChanged = true;
			try
			{
				if ( FileSystem.Data.FileExists( path ) ) FileSystem.Data.DeleteFile( path );
			}
			catch ( Exception e )
			{
				Log.Warning( $"Picasso stills: couldn't remove {path}: {e.Message}" );
			}
		}
	}

	void SaveIndex()
	{
		if ( _folder == "" || !_indexChanged || _files is null ) return;
		_indexChanged = false;
		try
		{
			FileSystem.Data.CreateDirectory( _folder );
			FileSystem.Data.WriteAllText( IndexPath, Json.Serialize( _files ) );
		}
		catch ( Exception e )
		{
			Log.Warning( $"Picasso stills: couldn't keep the index of {_folder}: {e.Message}" );
		}
	}

	/// <summary>Takes the stand-in away and frees every picture made here (the list's window closed).</summary>
	public void Destroy()
	{
		if ( _folder != "" && _files is not null )
		{
			Trim();
			SaveIndex();
		}
		if ( _making != "" ) Done();
		_queueKeys.Clear();
		_queueModels.Clear();
		_queueData.Clear();
		Rest();
		_used.Clear();
		Sweep();
	}

	string PathOf( string key ) => _folder + "/" + Safe( key ) + ".png";

	// A key as a file name: letters, digits, '-' and '_' kept, the rest '_'
	static string Safe( string key )
	{
		var safe = new System.Text.StringBuilder();
		foreach ( var c in key )
			safe.Append( char.IsLetterOrDigit( c ) || c == '-' ? c : '_' );
		return safe.ToString();
	}

	// A kept picture through the engine (scripts can't read a file's bytes); null when there is none
	Texture Read( string key )
	{
		if ( _folder == "" ) return null;
		var path = PathOf( key );
		try
		{
			if ( !FileSystem.Data.FileExists( path ) ) return null;
			var texture = Texture.Load( FileSystem.Data, path, false );
			if ( texture is null || texture.IsError ) return null;
			Used( key );
			return texture;
		}
		catch ( Exception )
		{
			return null;
		}
	}
}
