/// <summary>
/// Your paint on your character: layers of paint over the body's skin materials (<see cref="PicassoPaintLayer"/>),
/// shown over whatever Customize did to the skin (<see cref="PicassoPaintOverlay"/>), painted by strokes from the
/// Paint page, each kept to the body part it started on. Saved per character to your local data
/// (<c>picasso/characters/&lt;md5 of the model path&gt;/paint.json</c>, see <see cref="PicassoCharacterFiles"/>) half a
/// second after the last change; outfits and the network take it with <see cref="Export"/> / <see cref="Import"/>.
/// Other players' paint, heard over the network (see <see cref="PicassoAppearanceSystem"/>), is shown on their bodies
/// the same way, from their layers' pictures only (<see cref="ShowRemote"/>).
/// </summary>
public sealed class PicassoBodyPaintSystem : GameObjectSystem
{
	const float SaveDelaySeconds = 0.5f;
	const int UndoDepth = 16;
	// An outfit record must stay under 64 KB; the paint keeps to this many characters of it
	const int ExportBudget = 46000;
	// Along a drag, the mouse is sampled every few pixels, at most a few times a frame (each sample is a ray test)
	const float SampleStepPixels = 6f;
	const int MaxSamplesPerFrame = 4;
	// A dab is kept between these many texels across, and consecutive dabs further apart than this many radii lie
	// on different islands of the texture: no line is drawn between them
	const float MinDabTexels = 0.6f;
	const float MaxDabTexels = 48f;
	const float IslandJumpRadii = 4f;
	const string SkinTarget = "skin";
	const string FaceTarget = "face";

	PlayerController _player;
	PicassoBodyMesh _mesh = new PicassoBodyMesh();
	PicassoPaintOverlay _overlay = new PicassoPaintOverlay();
	// Other players' paint, their pictures (shared by content), and the body models' meshes read to tell which of their
	// layers a body shows
	List<PicassoPaintRemote> _remotes = new List<PicassoPaintRemote>();
	PicassoPaintPictures _pictures = new PicassoPaintPictures();
	Dictionary<string, PicassoBodyMesh> _remoteMeshes = new Dictionary<string, PicassoBodyMesh>();
	// The most layers shown of another player's paint (a body and a few heads)
	const int MaxRemoteLayers = 8;
	Dictionary<string, PicassoPaintLayer> _layers = new Dictionary<string, PicassoPaintLayer>();
	// Paint shown instead of yours, unsaved (previews, the code editor's live preview), shown the way another player's
	// is (pictures only, your layers and undo untouched); null when none
	PicassoPaintRemote _tryOn;
	string _tryOnJson = "";
	List<PicassoPaintUndo> _undo = new List<PicassoPaintUndo>();
	System.Random _random = new System.Random( 1907 );
	string _loadedFor = null;
	bool _unsaved;
	float _changedAt;
	ulong _shown;
	bool _ready;

	// The stroke: its layer and part, the mouse and the last dab
	bool _stroking;
	string _strokeLayer = "";
	int _strokePart;
	Vector2 _mouse;
	PicassoPaintHit _lastDab;

	/// <summary>What you paint with.</summary>
	public PicassoPaintBrush Brush { get; private set; } = new PicassoPaintBrush();

	public PicassoPaintTools Tools { get; private set; } = new PicassoPaintTools();

	public PicassoPaintParts Parts { get; private set; } = new PicassoPaintParts();

	/// <summary>Set while the Paint page is open: the body's mesh is read and kept ready to hit.</summary>
	public bool Active { get; set; }

	/// <summary>Whether strokes can land: the shown body is read, bound and its layers masked.</summary>
	public bool Ready => _ready;

	/// <summary>The layer and part the last stroke painted ("" / 0 before any), for "Clear part".</summary>
	public string LastLayer { get; private set; } = "";
	public int LastPart { get; private set; }

	/// <summary>Whether there is a step to undo.</summary>
	public bool CanUndo => _undo.Count > 0;

	public PicassoBodyPaintSystem( Scene scene ) : base( scene )
	{
		Brush.Tool = Tools.Default;
		// Only in a game's scene: a reload in the editor can't carry a script listener across, and the editor scene's
		// would then fail every frame
		if ( scene.IsEditor ) return;
		// After Customize has dressed the body for the frame (PicassoLookSystem listens at 0)
		Listen( GameObjectSystem.Stage.FinishUpdate, 1, Update, "PicassoBodyPaint" );
	}

	/// <summary>The local player's body, or null while there is none.</summary>
	public SkinnedModelRenderer Body
	{
		get
		{
			if ( !_player.IsValid() ) _player = Scene.GetAllComponents<PlayerController>().FirstOrDefault( x => !x.IsProxy );
			return _player.IsValid() ? _player.Renderer : null;
		}
	}

	/// <summary>A painted layer by its key (the material's file name), or null.</summary>
	public PicassoPaintLayer Layer( string key ) => _layers.ContainsKey( key ) ? _layers[key] : null;

	void Update()
	{
		// Every scene gets this system: only the game's scene has your character
		if ( !Game.IsPlaying || Scene != Game.ActiveScene ) return;

		UpdateLocal();
		if ( _remotes.Count == 0 ) return;
		var network = Scene.GetSystem<PicassoAppearanceSystem>();
		for ( int i = 0; i < _remotes.Count; i++ ) ShowOn( _remotes[i], network );
	}

	void UpdateLocal()
	{
		var body = Body;
		if ( !body.IsValid() || body.Model is null ) return;

		var path = body.Model.ResourcePath ?? "";
		if ( path != _loadedFor ) Load( path );

		// Saved before anything else: clearing the last paint with the page closed returns below
		if ( _unsaved && RealTime.Now - _changedAt >= SaveDelaySeconds ) Save();

		if ( _tryOn is not null )
		{
			_overlay.Hide();
			_tryOn.Body = body;
			if ( _tryOn.Unloaded ) _tryOn.Take( MaxRemoteLayers, _pictures );
			if ( _tryOn.Looks.Count == 0 ) _tryOn.Overlay.Hide();
			else ShowOn( _tryOn, null );
			return;
		}

		var painted = AnyPaint();
		if ( !Active && !painted )
		{
			_overlay.Hide();
			return;
		}

		_mesh.Use( body.Model );
		_mesh.NewFrame( body );
		_shown = _overlay.Showing( body );
		if ( Active ) _ready = _mesh.Prepare( _shown ) && Masked();

		foreach ( var layer in _layers.Values ) layer.Upload();
		var skin = Painted( _mesh.LayerShown( SkinTarget, _shown ) );
		var face = Painted( _mesh.LayerShown( FaceTarget, _shown ) );
		_overlay.Show( body, skin is null ? "" : skin.Key, skin is null ? null : skin.Look, face is null ? "" : face.Key, face is null ? null : face.Look, true );
	}

	// Another player's paint on their body. Beyond the detail range it is let go; coming back, its materials are made
	// again as the frame's heavy step for other players. Off screen, nothing is done. Which of their layers the body
	// shows is worked out again only when what it shows changes (a re-dress, another head, new paint); otherwise only
	// the copies are kept on it
	void ShowOn( PicassoPaintRemote remote, PicassoAppearanceSystem network )
	{
		var body = remote.Body;
		if ( !body.IsValid() || body.Model is null ) return;

		var sight = remote.Sight;
		if ( !sight.Kept )
		{
			if ( remote.Looks.Count > 0 ) remote.Unload();
			return;
		}
		if ( remote.Unloaded && network.TakeHeavy() )
		{
			remote.Take( MaxRemoteLayers, _pictures );
			if ( remote.Looks.Count == 0 ) remote.Overlay.Hide();
		}
		if ( !sight.OnScreen || remote.Looks.Count == 0 ) return;

		var groups = remote.Overlay.ShownGroups( body );
		if ( remote.Stale || groups != remote.Groups )
		{
			remote.Stale = false;
			remote.Groups = groups;
			var mesh = MeshOf( body.Model );
			var shown = remote.Overlay.Showing( body );
			remote.SkinKey = remote.Known( mesh.LayerShown( SkinTarget, shown ) );
			remote.FaceKey = remote.Known( mesh.LayerShown( FaceTarget, shown ) );
			remote.SkinLook = remote.LookOf( remote.SkinKey );
			remote.FaceLook = remote.LookOf( remote.FaceKey );
		}

		remote.Overlay.Show( body, remote.SkinKey, remote.SkinLook, remote.FaceKey, remote.FaceLook, remote.FaceKey != "" );
	}

	// The body model's meshes, read once per model, to tell which layer a body shows: yours when it is the same model
	PicassoBodyMesh MeshOf( Model model )
	{
		var path = model.ResourcePath ?? "";
		if ( _mesh.Path == path ) return _mesh;
		if ( !_remoteMeshes.ContainsKey( path ) )
		{
			var mesh = new PicassoBodyMesh();
			mesh.Use( model );
			_remoteMeshes[path] = mesh;
		}
		return _remoteMeshes[path];
	}

	/// <summary>
	/// Shows another player's paint (<paramref name="record"/>, from their <see cref="Export"/>; <paramref name="hash"/>
	/// its content's, so players with the same paint share pictures) on their <paramref name="body"/> from now on, in
	/// place of the last shown for <paramref name="id"/>; null takes it off. Its pictures are made on a later frame (one
	/// heavy step), while <paramref name="sight"/> (theirs, kept up by the network) has them near.
	/// </summary>
	public void ShowRemote( string id, SkinnedModelRenderer body, PicassoPaintSave record, string hash, PicassoAppearanceSight sight )
	{
		var index = RemoteIndex( id );
		if ( index >= 0 && (record is null || sight is null || !body.IsValid() || _remotes[index].Body != body) )
		{
			_remotes[index].Overlay.Hide();
			_remotes.RemoveAt( index );
			index = -1;
		}
		if ( record is null || sight is null || !body.IsValid() ) return;

		var remote = index >= 0 ? _remotes[index] : new PicassoPaintRemote();
		remote.Id = id;
		remote.Body = body;
		remote.Sight = sight;
		remote.Record = record;
		remote.Hash = hash ?? "";
		remote.Unloaded = true;
		if ( index < 0 ) _remotes.Add( remote );
	}

	/// <summary>Takes <paramref name="id"/>'s paint off their body (they left, or changed character).</summary>
	public void ForgetRemote( string id ) => ShowRemote( id, null, null, null, null );

	/// <summary>How many other players' paint pictures are kept, for checks.</summary>
	public int RemotePictures => _pictures.Count;

	/// <summary>How many other players' paint is shown, for checks.</summary>
	public int RemoteCount => _remotes.Count;

	int RemoteIndex( string id )
	{
		for ( int i = 0; i < _remotes.Count; i++ )
			if ( _remotes[i].Id == id ) return i;
		return -1;
	}

	/// <summary>Whether paint is being tried on (<see cref="TryOn"/>).</summary>
	public bool IsTryingOn => _tryOn is not null;

	/// <summary>
	/// Shows paint from <see cref="Export"/>'s JSON on your character instead of yours, saving nothing and keeping your
	/// layers and undo; empty JSON tries on no paint. Each call replaces the last try-on; the same JSON again costs
	/// nothing. Local only.
	/// </summary>
	public void TryOn( string json )
	{
		json = json ?? "";
		if ( _tryOn is not null && json == _tryOnJson ) return;

		PicassoPaintSave record = null;
		if ( json.Trim() != "" )
		{
			try
			{
				record = Json.Deserialize<PicassoPaintSave>( json );
			}
			catch ( Exception e )
			{
				Log.Warning( $"Picasso paint: couldn't read the paint to try on, showing none: {e.Message}" );
			}
		}

		if ( _tryOn is null )
		{
			_tryOn = new PicassoPaintRemote();
			_tryOn.Id = "try-on";
			_tryOn.Sight = new PicassoAppearanceSight();
		}
		_tryOn.Record = record ?? new PicassoPaintSave();
		_tryOn.Hash = "try-on/" + json.Md5();
		_tryOn.Unloaded = true;
		_tryOnJson = json;
	}

	/// <summary>Your own paint back, exactly as it was.</summary>
	public void StopTryOn()
	{
		if ( _tryOn is null ) return;
		_tryOn.Overlay.Hide();
		_tryOn = null;
		_tryOnJson = "";
	}

	/// <summary>Whether anything is painted on your character.</summary>
	public bool HasPaint => AnyPaint();

	/// <summary>Bumped by every change of your paint (a stroke ended, a fill, undo, an import, another character's paint loaded), so the network knows to send it again.</summary>
	public int Changes { get; private set; }

	/// <summary>Where the ray through screen pixel <paramref name="screen"/> meets the body, or null.</summary>
	public PicassoPaintHit HitAt( Vector2 screen )
	{
		var camera = Scene.Camera;
		if ( camera is null ) return null;
		return HitRay( camera.ScreenPixelToRay( screen ) );
	}

	/// <summary>Where <paramref name="ray"/> meets the body as it stands this frame, or null (also until <see cref="Ready"/>).</summary>
	public PicassoPaintHit HitRay( Ray ray ) => _ready ? _mesh.Hit( ray, _shown ) : null;

	/// <summary>Starts a stroke at screen pixel <paramref name="screen"/>; false when it isn't over paintable skin.</summary>
	public bool BeginStrokeAt( Vector2 screen )
	{
		_mouse = screen;
		return BeginStroke( HitAt( screen ) );
	}

	/// <summary>Carries the stroke to screen pixel <paramref name="screen"/>, sampling the way there every few pixels.</summary>
	public void StrokeTo( Vector2 screen )
	{
		if ( !_stroking ) return;

		var gap = (screen - _mouse).Length;
		if ( gap < SampleStepPixels ) return;

		var samples = Math.Min( MaxSamplesPerFrame, (int)(gap / SampleStepPixels) );
		for ( int i = 1; i <= samples; i++ ) ContinueStroke( HitAt( Vector2.Lerp( _mouse, screen, (float)i / samples ) ) );
		_mouse = screen;
	}

	/// <summary>
	/// Starts a stroke where <paramref name="hit"/> is: its layer and part are the stroke's from now on. The fill fills
	/// the part at once and ends there. False when the hit takes no paint (none, the eyes, a part not masked yet).
	/// </summary>
	public bool BeginStroke( PicassoPaintHit hit )
	{
		_stroking = false;
		if ( hit is null || hit.Layer == "" || hit.Part == PicassoPaintParts.None ) return false;

		var layer = MakeLayer( hit.Layer );
		if ( !layer.HasMask ) return false;

		Remember( layer );
		LastLayer = hit.Layer;
		LastPart = hit.Part;

		if ( Brush.Tool.Fills )
		{
			layer.Fill( hit.Part, Brush.Colour() );
			Changed();
			return true;
		}

		_stroking = true;
		_strokeLayer = hit.Layer;
		_strokePart = hit.Part;
		_lastDab = null;
		Dab( layer, hit );
		return true;
	}

	/// <summary>
	/// Carries the stroke to <paramref name="hit"/>: dabs along the way from the last one, only on the stroke's own
	/// part (a hit off it lifts the brush until the stroke comes back).
	/// </summary>
	public void ContinueStroke( PicassoPaintHit hit )
	{
		if ( !_stroking ) return;
		if ( hit is null || hit.Layer != _strokeLayer || hit.Part != _strokePart )
		{
			_lastDab = null;
			return;
		}

		var layer = _layers[_strokeLayer];
		if ( _lastDab is null )
		{
			Dab( layer, hit );
			return;
		}

		// Dabs every Spacing radii along the texture from the last dab, unless the two lie on different islands
		var radius = DabTexels( hit );
		var step = MathF.Max( 0.5f, radius * Brush.Tool.Spacing );
		var gap = (hit.Uv - _lastDab.Uv).Length * PicassoPaintLayer.Size;
		if ( gap > radius * IslandJumpRadii + 8f )
		{
			Dab( layer, hit );
			return;
		}
		if ( gap < step ) return;

		var from = _lastDab.Uv;
		var count = (int)(gap / step);
		for ( int i = 1; i <= count; i++ )
		{
			var between = new PicassoPaintHit();
			between.Layer = hit.Layer;
			between.Part = hit.Part;
			between.UvPerInch = hit.UvPerInch;
			between.Uv = Vector2.Lerp( from, hit.Uv, (float)i / count );
			Dab( layer, between );
		}
	}

	/// <summary>Ends the stroke; it is saved shortly after.</summary>
	public void EndStroke()
	{
		if ( !_stroking ) return;
		_stroking = false;
		_lastDab = null;
		if ( _layers.ContainsKey( _strokeLayer ) ) _layers[_strokeLayer].Recount();
		Changed();
	}

	/// <summary>Undoes the last stroke, fill or clear; false when there is nothing to undo.</summary>
	public bool Undo()
	{
		if ( _stroking || _undo.Count == 0 ) return false;

		var step = _undo[_undo.Count - 1];
		_undo.RemoveAt( _undo.Count - 1 );
		if ( _layers.ContainsKey( step.Layer ) ) _layers[step.Layer].Restore( step.Pixels );
		Changed();
		return true;
	}

	/// <summary>Takes the paint off the part last painted; false when there was none.</summary>
	public bool ClearPart()
	{
		var layer = Layer( LastLayer );
		if ( _stroking || layer is null || LastPart == PicassoPaintParts.None ) return false;

		var before = layer.Snapshot();
		if ( !layer.ClearPart( LastPart ) ) return false;

		Push( layer.Key, before );
		Changed();
		return true;
	}

	/// <summary>
	/// Your paint as JSON for an outfit (see <see cref="PicassoPaintSave"/>): each painted layer as a PNG, made smaller
	/// until the whole fits the outfit's share (about 46 KB).
	/// </summary>
	public string Export()
	{
		var json = "";
		for ( int size = PicassoPaintLayer.Size; size >= 32; size /= 2 )
		{
			json = Json.Serialize( Record( size ) );
			if ( json.Length <= ExportBudget ) return json;
		}
		Log.Warning( $"Picasso paint: your paint doesn't fit an outfit even at 32 texels ({json.Length} characters); the outfit keeps none" );
		return Json.Serialize( Record( 0 ) );
	}

	/// <summary>Wears paint from <see cref="Export"/>'s JSON in place of yours; empty or unreadable JSON takes all paint off.</summary>
	public void Import( string json )
	{
		ClearAll();
		_undo.Clear();
		if ( json is not null && json.Trim() != "" )
		{
			try
			{
				var record = Json.Deserialize<PicassoPaintSave>( json );
				if ( record is not null ) Apply( record );
			}
			catch ( Exception e )
			{
				Log.Warning( $"Picasso paint: couldn't read the outfit's paint, wearing none: {e.Message}" );
			}
		}
		Changed();
	}

	/// <summary>Writes the paint on the current model to your local data now.</summary>
	public void Save()
	{
		_unsaved = false;
		if ( _loadedFor is null || _loadedFor == "" ) return;

		FileSystem.Data.CreateDirectory( PicassoCharacterFiles.FolderOf( _loadedFor ) );
		FileSystem.Data.WriteAllText( SavePath( _loadedFor ), Json.Serialize( Record( PicassoPaintLayer.Size ) ) );
	}

	void Load( string path )
	{
		if ( _unsaved ) Save();
		_loadedFor = path;
		Changes++;
		_layers.Clear();
		_undo.Clear();
		_stroking = false;
		_ready = false;
		LastLayer = "";
		LastPart = PicassoPaintParts.None;
		_overlay.Hide();

		var file = SavePath( path );
		if ( path == "" || !FileSystem.Data.FileExists( file ) ) return;

		try
		{
			var saved = Json.Deserialize<PicassoPaintSave>( FileSystem.Data.ReadAllText( file ) );
			if ( saved is not null ) Apply( saved );
		}
		catch ( Exception e )
		{
			Log.Warning( $"Picasso paint: couldn't read your saved paint ({file}), starting bare: {e.Message}" );
		}
	}

	void Apply( PicassoPaintSave record )
	{
		foreach ( var saved in record.Layers )
		{
			if ( saved is null || saved.Key is null || saved.Key == "" ) continue;
			if ( !MakeLayer( saved.Key ).FromPng( saved.Png ) )
				Log.Warning( $"Picasso paint: the paint for {saved.Key} couldn't be read; that layer starts bare" );
		}
	}

	// The record of every painted layer, its PNG <paramref name="size"/> texels square (0: no layers)
	PicassoPaintSave Record( int size )
	{
		var record = new PicassoPaintSave();
		record.Model = _loadedFor ?? "";
		if ( size <= 0 ) return record;

		foreach ( var layer in _layers.Values )
		{
			if ( !layer.HasPaint ) continue;
			var saved = new PicassoPaintLayerSave();
			saved.Key = layer.Key;
			saved.Png = layer.ToPng( size );
			record.Layers.Add( saved );
		}
		return record;
	}

	static string SavePath( string model ) => PicassoCharacterFiles.PathOf( model, "paint.json" );

	void ClearAll()
	{
		foreach ( var layer in _layers.Values ) layer.ClearAll();
		_stroking = false;
		LastLayer = "";
		LastPart = PicassoPaintParts.None;
	}

	void Changed()
	{
		Changes++;
		_unsaved = true;
		_changedAt = RealTime.Now;
	}

	bool AnyPaint()
	{
		foreach ( var layer in _layers.Values )
			if ( layer.HasPaint ) return true;
		return false;
	}

	PicassoPaintLayer Painted( string key )
	{
		var layer = Layer( key );
		return layer is not null && layer.HasPaint ? layer : null;
	}

	PicassoPaintLayer MakeLayer( string key )
	{
		if ( !_layers.ContainsKey( key ) ) _layers[key] = new PicassoPaintLayer( key );
		return _layers[key];
	}

	// Draws the part mask of one shown layer a frame, once its pieces are bound; true when every shown layer has one
	bool Masked()
	{
		foreach ( var piece in _mesh.Pieces )
		{
			if ( piece.Layer == "" || !piece.ShownBy( _shown ) ) continue;

			var layer = MakeLayer( piece.Layer );
			if ( layer.HasMask ) continue;
			if ( !_mesh.LayerReady( piece.Layer ) ) return false;

			var parts = new Bitmap( PicassoPaintLayer.Size, PicassoPaintLayer.Size );
			parts.Clear( Color.Transparent );
			_mesh.DrawParts( piece.Layer, parts );
			layer.SetMask( parts );
			parts.Dispose();
			return false;
		}
		return true;
	}

	void Dab( PicassoPaintLayer layer, PicassoPaintHit hit )
	{
		layer.Stamp( hit.Uv, DabTexels( hit ), Brush, _strokePart, _random );
		_lastDab = hit;
	}

	float DabTexels( PicassoPaintHit hit ) => Math.Clamp( Brush.Radius() * hit.UvPerInch * PicassoPaintLayer.Size, MinDabTexels, MaxDabTexels );

	// Keeps the layer as it is now for one step back
	void Remember( PicassoPaintLayer layer ) => Push( layer.Key, layer.Snapshot() );

	void Push( string key, Color[] pixels )
	{
		var step = new PicassoPaintUndo();
		step.Layer = key;
		step.Pixels = pixels;
		_undo.Add( step );
		if ( _undo.Count > UndoDepth ) _undo.RemoveAt( 0 );
	}
}
