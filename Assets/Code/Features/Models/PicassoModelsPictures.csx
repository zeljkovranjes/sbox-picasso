/// <summary>
/// The pictures of the Models window's cards that sbox.game and the games don't give. A mounted or local model gets a
/// still made once and kept on this machine (<c>picasso/model-stills/…png</c>): its game mounted the game's way, the
/// model loaded (one at a time, as a mount loads on the main thread), stood far below the world facing the way the
/// citizen does, with its own key, fill and rim lights and camera (all tagged <see cref="Tag"/>, so that camera draws
/// nothing else) on a clear background, seen from the front three quarters, framed by its bounds, then by what was
/// drawn, drawn again and written as PNG. A workshop card without a thumbnail (an old recent) gets its package's.
/// Cards ask with <see cref="Still"/> and <see cref="Thumb"/>, only those in view: <see cref="Forget"/> drops the asks
/// first. <see cref="Step"/> makes one still at a time, a step a frame, rests after each as long as its load took, and
/// takes the stand-in and its bitmap away once nothing is asked. <see cref="Destroy"/> frees the stills made here
/// (pictures read from disk are the engine's own, kept for the session).
/// </summary>
public sealed class PicassoModelsPictures
{
	public const string Tag = "picasso-model-still";
	public const string Folder = "picasso/model-stills";
	/// <summary>A still's width and height (pixels).</summary>
	public const int Size = 192;
	const string CitizenPath = "models/citizen/citizen.vmdl";
	const float Fov = 24f;
	// Share of the picture the drawn model fills
	const float Fill = 0.86f;
	// Far below the world, beside the Poses page's stand-in
	const float SideX = 8000f;
	const float DepthZ = -30000f;
	// Pictures read from disk in one look at the cards
	const int ReadsPerLook = 4;
	// A load that hasn't come back by then has failed (seconds)
	const float LoadSeconds = 20f;
	// Pixels a drawn-shape scan steps over, and the least alpha that counts as drawn
	const int ScanStep = 3;
	const int DrawnAlpha = 8;

	Dictionary<string, Texture> _pictures = new Dictionary<string, Texture>();
	// Stills made this session from a bitmap (ours to free); those read from disk are the engine's
	List<Texture> _made = new List<Texture>();
	List<string> _failed = new List<string>();
	List<string> _queue = new List<string>();
	List<string> _games = new List<string>();
	// Package thumbnails by ident: "?" while asked, "" for none
	Dictionary<string, string> _thumbs = new Dictionary<string, string>();
	int _reads;

	// The still being made: its model path, its load (a ticket per load, so a late answer is dropped), and the step
	string _making = "";
	int _ticket;
	bool _loaded;
	Model _model;
	float _loadAt;
	float _loadTook;
	float _restUntil;
	int _step;
	Vector3 _centre;
	GameObject _holder;
	ModelRenderer _stand;
	CameraComponent _camera;
	List<PointLight> _lamps = new List<PointLight>();
	Bitmap _bitmap;

	/// <summary>Stills made this session (probes).</summary>
	public int Made => _made.Count;

	/// <summary>Stills waiting to be made, the one being made included (probes).</summary>
	public int Queued => _queue.Count + (_making != "" ? 1 : 0);

	/// <summary>Whether the stand-in is in the scene now (probes).</summary>
	public bool Standing => _holder.IsValid();

	/// <summary>The file a model's still is kept in.</summary>
	public static string PathOf( string model )
	{
		var lower = (model ?? "").ToLowerInvariant();
		var name = new System.Text.StringBuilder();
		foreach ( var c in lower ) name.Append( char.IsLetterOrDigit( c ) ? c : '_' );
		var text = name.ToString();
		if ( text.Length > 120 ) text = text.Substring( text.Length - 120 );
		return Folder + "/" + text + ".png";
	}

	/// <summary>
	/// The still of model <paramref name="path"/> (from mounted game <paramref name="game"/>, "" for a local model), or
	/// null while there is none yet: one kept on disk is read (a few a look), else it is queued to be made.
	/// </summary>
	public Texture Still( string path, string game )
	{
		if ( _pictures.ContainsKey( path ) ) return _pictures[path];
		if ( _failed.Contains( path ) ) return null;
		var file = PathOf( path );
		if ( FileSystem.Data.FileExists( file ) )
		{
			if ( _reads >= ReadsPerLook ) return null;
			_reads++;
			var read = Read( file );
			if ( read is not null )
			{
				_pictures[path] = read;
				return read;
			}
		}
		if ( path != _making && !_queue.Contains( path ) )
		{
			_queue.Add( path );
			_games.Add( game ?? "" );
		}
		return null;
	}

	/// <summary>Whether model <paramref name="path"/> wouldn't load or draw (this session): its card shows the placeholder.</summary>
	public bool Failed( string path ) => _failed.Contains( path );

	/// <summary>Workshop package <paramref name="ident"/>'s thumbnail URL: "?" while it is asked for, "" when it has none.</summary>
	public string Thumb( string ident )
	{
		if ( _thumbs.ContainsKey( ident ) ) return _thumbs[ident];
		_thumbs[ident] = "?";
		var task = FetchThumb( ident );
		return "?";
	}

	async Task FetchThumb( string ident )
	{
		// Breen: no await inside try; sbox.game's not answering is a null package
		var package = await Package.FetchAsync( ident, false );
		_thumbs[ident] = package is null ? "" : package.Thumb ?? "";
	}

	/// <summary>Drops the asks (before each look at the cards in view): a card scrolled away isn't made.</summary>
	public void Forget()
	{
		_queue.Clear();
		_games.Clear();
		_reads = 0;
	}

	/// <summary>Makes the queued stills, a step a frame; while <paramref name="busy"/> (the window in use) no new load starts.</summary>
	public void Step( bool busy )
	{
		if ( _making == "" )
		{
			if ( _queue.Count == 0 )
			{
				Rest();
				return;
			}
			if ( busy || RealTime.Now < _restUntil ) return;
			_making = _queue[0];
			var game = _games[0];
			_queue.RemoveAt( 0 );
			_games.RemoveAt( 0 );
			_ticket++;
			_loaded = false;
			_model = null;
			_step = 0;
			_loadAt = RealTime.Now;
			var task = Load( _making, game, _ticket );
			return;
		}
		if ( !_loaded )
		{
			if ( RealTime.Now - _loadAt > LoadSeconds ) Fail();
			return;
		}
		if ( _model is null || _model.IsError )
		{
			Fail();
			return;
		}
		_step++;
		if ( _step == 1 ) Stand( _model );
		else if ( _step == 2 ) FirstLook();
		else Finish();
	}

	// Mounts its game the game's way (nothing when it is mounted), then loads the model; the result goes in the fields
	// (script tasks give no results), dropped when the ticket has moved on. No await inside try (Breen): a load that
	// throws never answers, and Step gives it up after LoadSeconds
	async Task Load( string path, string game, int ticket )
	{
		if ( game != "" )
		{
			var mounting = new MountPrefabSpawner( "mount://" + game + "/picasso_mount.prefab" );
			await mounting.Loading;
		}
		if ( ticket != _ticket ) return;
		var model = await Model.LoadAsync( path );
		if ( ticket != _ticket ) return;
		_model = model;
		_loadTook = RealTime.Now - _loadAt;
		_loaded = true;
	}

	// The model on the stand-in, turned to face the way the citizen does (+x; Half-Life 2's face -y), its lights round it
	void Stand( Model model )
	{
		if ( !_holder.IsValid() ) Make();
		_stand.Model = model;
		var reader = PicassoModelsReader.Read( model );
		_stand.WorldRotation = PicassoModelsBody.Facing( reader.Armature, model, Model.Load( CitizenPath ) );
		_stand.LocalPosition = Vector3.Zero;
		var height = MathF.Max( model.Bounds.Size.Length, 16f );
		Lamp( 0, new Vector3( height * 1.2f, height * 0.6f, height * 1.1f ), height );
		Lamp( 1, new Vector3( height * 1.1f, -height * 0.9f, height * 0.5f ), height );
		Lamp( 2, new Vector3( -height * 0.9f, 0f, height * 1.2f ), height );
	}

	// Framed by its bounds from far enough that nothing is cut, drawn, then framed again by what was drawn
	void FirstLook()
	{
		var bounds = _stand.Bounds;
		if ( bounds.Size.Length < 1f )
		{
			Fail();
			return;
		}
		_centre = bounds.Center;
		var view = Rotation.From( new Angles( 12f, 215f, 0f ) );
		var tan = MathF.Tan( Fov * 0.5f * MathF.PI / 180f );
		var reach = bounds.Size.Length;
		_camera.WorldRotation = view;
		_camera.WorldPosition = _centre - view.Forward * (reach * 0.65f / tan);
		_camera.ZNear = 1f;
		_camera.ZFar = reach * 0.65f / tan + reach * 2f;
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
		var depth = Vector3.Dot( _centre - _camera.WorldPosition, view.Forward );
		var perPixel = 2f * depth * tan / Size;
		var offset = drawn.Center - new Vector2( Size * 0.5f, Size * 0.5f );
		var scale = MathF.Max( drawn.Width, drawn.Height ) / Size / Fill;
		var at = _camera.WorldPosition + view.Right * (offset.x * perPixel) - view.Up * (offset.y * perPixel);
		_camera.WorldPosition = at + view.Forward * (depth * (1f - scale));
	}

	// Drawn again in its frame, kept on disk and shown
	void Finish()
	{
		if ( !Draw() || Drawn().Width <= 0f )
		{
			Fail();
			return;
		}
		var png = _bitmap.ToPng();
		if ( png is not null && png.Length > 0 )
		{
			try
			{
				FileSystem.Data.CreateDirectory( Folder );
				FileSystem.Data.WriteAllBytes( PathOf( _making ), png );
			}
			catch ( Exception e )
			{
				Log.Warning( $"Picasso models: couldn't keep a still: {e.Message}" );
			}
		}
		// Kept from the bitmap in hand: the engine's Texture.Load keeps a file's first picture for the session
		var texture = _bitmap.ToTexture( false );
		_made.Add( texture );
		_pictures[_making] = texture;
		Done();
	}

	bool Draw()
	{
		if ( !_camera.IsValid() ) return false;
		if ( _bitmap is null ) _bitmap = new Bitmap( Size, Size );
		_bitmap.Clear( Color.Transparent );
		_camera.RenderToBitmap( _bitmap, false );
		return true;
	}

	// The drawn shape's box in the bitmap (pixels with alpha), every few pixels; empty when nothing was drawn
	Rect Drawn()
	{
		var pixels = _bitmap.GetPixels32();
		var minX = Size;
		var minY = Size;
		var maxX = -1;
		var maxY = -1;
		for ( int y = 0; y < Size; y += ScanStep )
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

	// The model let go; the next load waits as long as this one took
	void Done()
	{
		_ticket++;
		if ( _stand.IsValid() ) _stand.Model = null;
		_model = null;
		_loaded = false;
		_making = "";
		_restUntil = RealTime.Now + MathF.Max( _loadTook, 0.1f );
		_loadTook = 0f;
	}

	// Nothing asked: the stand-in and the bitmap go
	void Rest()
	{
		if ( _holder.IsValid() ) _holder.Destroy();
		_holder = null;
		_lamps.Clear();
		if ( _bitmap is not null ) _bitmap.Dispose();
		_bitmap = null;
	}

	// The stand-in, its lights and camera, far below the world
	void Make()
	{
		_holder = new GameObject( true, "Picasso model stills" );
		_holder.Flags = _holder.Flags | GameObjectFlags.NotSaved | GameObjectFlags.NotNetworked;
		_holder.NetworkMode = NetworkMode.Never;
		_holder.WorldPosition = new Vector3( SideX, 0f, DepthZ );

		var stand = new GameObject( _holder, true, "Stand-in" );
		stand.Tags.Add( Tag );
		_stand = stand.AddComponent<ModelRenderer>();

		// Key, fill and rim, each carrying the tag the camera draws (a light without it is left out)
		_lamps.Clear();
		_lamps.Add( MakeLamp( new Color( 3.2f, 3.1f, 3f ) ) );
		_lamps.Add( MakeLamp( new Color( 1.3f, 1.35f, 1.45f ) ) );
		_lamps.Add( MakeLamp( new Color( 2f, 2f, 2.1f ) ) );

		var eye = new GameObject( _holder, true, "Camera" );
		_camera = eye.AddComponent<CameraComponent>();
		_camera.FieldOfView = Fov;
		_camera.FovAxis = CameraComponent.Axis.Vertical;
		_camera.BackgroundColor = Color.Transparent;
		_camera.RenderTags.Add( Tag );
		_camera.Priority = -100;
		_camera.IsMainCamera = false;
		_camera.Enabled = false;
	}

	PointLight MakeLamp( Color colour )
	{
		var lamp = new GameObject( _holder, true, "Light" );
		lamp.Tags.Add( Tag );
		var point = lamp.AddComponent<PointLight>();
		point.LightColor = colour;
		point.Shadows = false;
		return point;
	}

	// Light `index` at `at` from the stand-in's feet, reaching six of the model's sizes
	void Lamp( int index, Vector3 at, float size )
	{
		var lamp = _lamps[index];
		lamp.LocalPosition = at;
		lamp.Radius = size * 6f;
	}

	/// <summary>Takes the stand-in away and frees the stills made here (the window closed: no card shows them).</summary>
	public void Destroy()
	{
		_ticket++;
		_making = "";
		_model = null;
		Forget();
		Rest();
		foreach ( var texture in _made ) texture.Dispose();
		_made.Clear();
		_pictures.Clear();
	}

	// A kept still through the engine (scripts can't read a file's bytes); null when it can't be read
	static Texture Read( string path )
	{
		try
		{
			var texture = Texture.Load( FileSystem.Data, path, false );
			return texture is null || texture.IsError ? null : texture;
		}
		catch ( Exception )
		{
			return null;
		}
	}
}
