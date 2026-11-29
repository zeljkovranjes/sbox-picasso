/// <summary>
/// Your paint: on your character's body, layers of paint over its skin materials (<see cref="PicassoPaintLayer"/>),
/// shown over whatever Customize did to the skin (<see cref="PicassoPaintOverlay"/>); on the weapon in your hands and
/// each cosmetic you wear, brush strokes on their parts (<see cref="PicassoItemPainter"/>). Painted by strokes from the
/// Paint page, each kept to the part it started on, or only on the target you isolated (a click on it; a click on
/// empty space or Escape lets go). One undo history for all of it: a step is a stroke until the brush lifts or pauses
/// (<see cref="PauseSeconds"/>), a fill or a clear, at least <see cref="UndoPerTarget"/> kept per target; redo until a
/// new stroke. The body's paint is saved per character (<c>picasso/characters/&lt;md5&gt;/paint.json</c>, see
/// <see cref="PicassoCharacterFiles"/>) half a second after the last change; outfits and the network take it with
/// <see cref="Export"/> / <see cref="Import"/>. Item paint is kept with the item (the weapon's skin, the cosmetic you
/// wear) and travels with it. Other players' body paint, heard over the network (see
/// <see cref="PicassoAppearanceSystem"/>), is shown on their bodies the same way (<see cref="ShowRemote"/>).
/// </summary>
public sealed class PicassoBodyPaintSystem : GameObjectSystem
{
	const float SaveDelaySeconds = 0.5f;
	/// <summary>Undo steps kept for each target at least.</summary>
	public const int UndoPerTarget = 32;
	/// <summary>A brush held still (no new paint) this long ends the step: the next paint is a new one.</summary>
	public const float PauseSeconds = 0.4f;
	// A press released within this many pixels and seconds is a click (it picks what to paint), not a stroke
	const float ClickPixels = 5f;
	const float ClickSeconds = 0.35f;
	// An outfit record must stay under 64 KB; the paint keeps to this many characters of it
	const int ExportBudget = 46000;
	// Along a drag, the mouse is sampled every few pixels, at most a few times a frame (each sample is a ray test)
	const float SampleStepPixels = 6f;
	const int MaxSamplesPerFrame = 4;
	// A dab is kept between these many texels across
	const float MinDabTexels = 0.6f;
	const float MaxDabTexels = 48f;
	const string SkinTarget = "skin";
	const string FaceTarget = "face";

	PicassoBodyMesh _mesh = new PicassoBodyMesh();
	PicassoPaintOverlay _overlay = new PicassoPaintOverlay();
	PicassoItemPainter _items;
	PicassoPaintFocus _focus;
	// Other players' paint, their pictures (shared by content), and the body models' pieces read to tell which of their
	// layers a body shows (only for the models of players shown now)
	List<PicassoPaintRemote> _remotes = new List<PicassoPaintRemote>();
	PicassoPaintPictures _pictures;
	Dictionary<string, PicassoBodyMesh> _remoteMeshes = new Dictionary<string, PicassoBodyMesh>();
	// Textures let go of, disposed once nothing can draw them
	PicassoPaintRetired _retired = new PicassoPaintRetired();
	// The most layers shown of another player's paint (a body and a few heads)
	const int MaxRemoteLayers = 8;
	Dictionary<string, PicassoPaintLayer> _layers = new Dictionary<string, PicassoPaintLayer>();
	// Paint shown instead of yours, unsaved (previews, the code editor's live preview), shown the way another player's
	// is (pictures only, your layers and undo untouched); null when none
	PicassoPaintRemote _tryOn;
	string _tryOnJson = "";
	List<PicassoPaintUndo> _undo = new List<PicassoPaintUndo>();
	List<PicassoPaintUndo> _redo = new List<PicassoPaintUndo>();
	System.Random _seeds = new System.Random( 1907 );
	string _loadedFor = null;
	bool _unsaved;
	float _changedAt;
	ulong _shown;
	bool _ready;
	// Whether the Paint page was open last frame (its closing frees what only painting needs)
	bool _wasActive;

	// The press: where and when, what was under it, whether it moved off as a drag, and whether it may paint
	bool _pressed;
	Vector2 _pressAt;
	float _pressTime;
	PicassoPaintHit _pressHit;
	bool _dragged;
	bool _mayPaint;
	Vector2 _mouse;
	// The stroke: its target, the body layer and part it keeps to, its run of dabs, when it last laid paint
	bool _stroking;
	PicassoPaintTarget _strokeTarget;
	string _strokeLayer = "";
	int _strokePart;
	PicassoPaintStrokeRun _run = new PicassoPaintStrokeRun();
	PicassoPaintUndo _bodyStep;
	float _paintedAt;
	// The body stroke being laid, as it is recorded (its points packed as they are laid)
	PicassoItemPaintStroke _bodyStroke;
	System.Text.StringBuilder _bodyPoints = new System.Text.StringBuilder();
	// Texels drawn again a frame when body strokes are replayed (an edit, an undo, a load)
	const float ReplayTexelsPerFrame = 40000f;
	// The body layer a stroke is highlighted on ("" for none)
	string _highlightLayer = "";

	/// <summary>What you paint with.</summary>
	public PicassoPaintBrush Brush { get; private set; } = new PicassoPaintBrush();

	public PicassoPaintTools Tools { get; private set; } = new PicassoPaintTools();

	public PicassoPaintParts Parts { get; private set; } = new PicassoPaintParts();

	/// <summary>Painting on items (for checks: strokes and hits on the held weapon and worn cosmetics).</summary>
	public PicassoItemPainter Items => _items;

	/// <summary>Set while the Paint page is open: the body's mesh is read and kept ready to hit.</summary>
	public bool Active { get; set; }

	/// <summary>Whether strokes can land on the body: the shown body is read, bound and its layers masked.</summary>
	public bool Ready => _ready;

	/// <summary>The target strokes are kept to (null: whatever is under the brush). A click on a target sets it.</summary>
	public PicassoPaintTarget Isolated { get; private set; }

	/// <summary>What the brush is over now (null for nothing), as the page last asked.</summary>
	public PicassoPaintTarget Hovered { get; private set; }

	/// <summary>The target last painted ("Clear part" clears it when nothing is isolated), or null.</summary>
	public PicassoPaintTarget LastTarget { get; private set; }

	/// <summary>The layer the last body stroke painted ("" before any).</summary>
	public string LastLayer { get; private set; } = "";

	/// <summary>Goes up whenever the isolation changes (the page shows it).</summary>
	public int IsolationVersion { get; private set; }

	/// <summary>What the last stroke couldn't do, in words (the item's paint is full); "" when fine.</summary>
	public string Refused => _items.Refused;

	/// <summary>Whether there is a step to undo, or to redo.</summary>
	public bool CanUndo => _undo.Count > 0;
	public bool CanRedo => _redo.Count > 0;

	/// <summary>How many steps there are to undo and redo (for checks).</summary>
	public int UndoCount => _undo.Count;
	public int RedoCount => _redo.Count;

	public PicassoBodyPaintSystem( Scene scene ) : base( scene )
	{
		Brush.Tool = Tools.Default;
		_items = new PicassoItemPainter( scene );
		_pictures = new PicassoPaintPictures( _retired );
		_focus = new PicassoPaintFocus( scene );
		// Only in a game's scene: a reload in the editor can't carry a script listener across, and the editor scene's
		// would then fail every frame
		if ( scene.IsEditor ) return;
		// After Customize has dressed the body for the frame (PicassoLookSystem listens at 0)
		Listen( GameObjectSystem.Stage.FinishUpdate, 1, Update, "PicassoBodyPaint" );
	}

	/// <summary>The local player's body as drawn now, or null (see <see cref="PicassoCharacterWatch"/>).</summary>
	public SkinnedModelRenderer Body => Scene.GetSystem<PicassoCharacterWatch>().Body;

	/// <summary>A painted layer by its key (the material's file name), or null.</summary>
	public PicassoPaintLayer Layer( string key ) => _layers.ContainsKey( key ) ? _layers[key] : null;

	/// <summary>The layers the body shows on its skin and its face ("" for none): the ones its paint goes on.</summary>
	public string SkinLayerShown => _ready ? _mesh.LayerShown( SkinTarget, _shown ) : "";
	public string FaceLayerShown => _ready ? _mesh.LayerShown( FaceTarget, _shown ) : "";

	/// <summary>Draws a layer's shade past part <paramref name="keep"/> into <paramref name="picture"/>, a share a call; true once done (see <see cref="PicassoBodyMesh.DrawShade"/>).</summary>
	public bool DrawShade( string layer, int keep, Bitmap picture, Color shade ) => _mesh.DrawShade( layer, keep, picture, shade );

	// The part mask being drawn, a share a frame, and its layer ("" for none)
	Bitmap _maskPicture;
	string _maskLayer = "";

	void Update()
	{
		// Every scene gets this system: only the game's scene has your character
		if ( !Game.IsPlaying || Scene != Game.ActiveScene ) return;

		_retired.Tick();
		UpdateLocal();
		if ( Active )
		{
			_wasActive = true;
			_items.Tick();
			// A brush held still ends the step: what comes next is another one to undo
			if ( _stroking && RealTime.Now - _paintedAt > PauseSeconds ) FinishStep();
			_focus.Show( Hovered, Isolated, this );
		}
		else if ( _wasActive )
		{
			// The page closed: the outlines, shades and clothes' meshes only painting needs go
			_wasActive = false;
			_ready = false;
			Hovered = null;
			_focus.Release( _retired );
			_items.Release();
		}
		else if ( _focus.Shading || Hovered is not null )
		{
			Hovered = null;
			_focus.Clear( true );
		}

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

		// Saved before anything else, once no layer is being drawn again (saving one mid-way would finish it in this frame)
		if ( _unsaved && RealTime.Now - _changedAt >= SaveDelaySeconds && !Redrawing() ) Save();
		// Nothing paints while the page is closed: the layers let their pixels go (the pictures keep showing)
		if ( !Active && !_stroking ) SleepLayers();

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

		// Closed, only which layer the body shows is needed (no vertices); open, the whole mesh to bind and hit
		if ( Active ) _mesh.Use( body.Model );
		else _mesh.UseLayers( body.Model );
		_mesh.NewFrame( body );
		_shown = _overlay.Showing( body );
		if ( Active ) _ready = _mesh.Prepare( _shown ) && Masked();

		foreach ( var layer in _layers.Values )
		{
			// Open, every layer has its pixels to paint on (asleep, they are played again a share a frame)
			if ( Active ) layer.Wake();
			if ( layer.Busy ) layer.Step( ReplayTexelsPerFrame );
			layer.Upload();
		}
		var skin = Painted( _mesh.LayerShown( SkinTarget, _shown ) );
		// A body with no Head group shows one layer over all of it (PicassoPaintOverlay): the one you last painted, so a
		// stroke on its fur shows even when another of its materials (whiskers, eyes) comes first
		if ( PicassoPaintOverlay.HeadOf( body.Model ) == 0UL && LastLayer != "" && Painted( LastLayer ) is not null ) skin = Painted( LastLayer );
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
			if ( remote.Looks.Count > 0 ) remote.Unload( _pictures );
			return;
		}
		if ( remote.Unloaded && network.TakeHeavy() )
		{
			remote.Take( MaxRemoteLayers, _pictures );
			// Off screen its copies would keep the materials let go of until it shows again: they go, made again then
			if ( remote.Looks.Count == 0 || !sight.OnScreen ) remote.Overlay.Hide();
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

		remote.StepMaps();
		remote.Overlay.Show( body, remote.SkinKey, remote.SkinLook, remote.FaceKey, remote.FaceLook, remote.FaceKey != "" );
	}

	// The body model's mesh pieces, read once per model (no vertices), to tell which layer a body shows: yours when it is
	// the same model. Only the models of players shown now are kept
	PicassoBodyMesh MeshOf( Model model )
	{
		var path = model.ResourcePath ?? "";
		if ( _mesh.Path == path ) return _mesh;
		if ( !_remoteMeshes.ContainsKey( path ) )
		{
			ForgetMeshes();
			var mesh = new PicassoBodyMesh();
			mesh.UseLayers( model );
			_remoteMeshes[path] = mesh;
		}
		return _remoteMeshes[path];
	}

	// Lets go of the meshes of body models no player shown (nor the try-on) has now
	void ForgetMeshes()
	{
		if ( _remoteMeshes.Count == 0 ) return;
		var gone = new List<string>();
		foreach ( var path in _remoteMeshes.Keys )
			if ( !MeshShown( path ) ) gone.Add( path );
		foreach ( var path in gone ) _remoteMeshes.Remove( path );
	}

	bool MeshShown( string path )
	{
		for ( int i = 0; i < _remotes.Count; i++ )
			if ( ModelOf( _remotes[i].Body ) == path ) return true;
		return _tryOn is not null && ModelOf( _tryOn.Body ) == path;
	}

	static string ModelOf( SkinnedModelRenderer body ) => body.IsValid() && body.Model is not null ? body.Model.ResourcePath ?? "" : "";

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
			_remotes[index].Unload( _pictures );
			_remotes.RemoveAt( index );
			index = -1;
			ForgetMeshes();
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
		_tryOn.Unload( _pictures );
		_tryOn = null;
		_tryOnJson = "";
	}

	/// <summary>Whether anything is painted on your character's body.</summary>
	public bool HasPaint => AnyPaint();

	/// <summary>Bumped by every change of your body paint (a stroke ended, a fill, undo, an import, another character's paint loaded), so the network knows to send it again.</summary>
	public int Changes { get; private set; }

	// ---- What the brush is over

	/// <summary>
	/// What the ray through screen pixel <paramref name="screen"/> meets first: the body (once <see cref="Ready"/>), a
	/// worn cosmetic or the held weapon; null for nothing.
	/// </summary>
	public PicassoPaintHit HitAt( Vector2 screen )
	{
		var camera = Scene.Camera;
		if ( camera is null ) return null;
		return HitRay( camera.ScreenPixelToRay( screen ) );
	}

	/// <summary>What <paramref name="ray"/> meets first, as everything stands this frame, or null.</summary>
	public PicassoPaintHit HitRay( Ray ray )
	{
		var body = _ready ? _mesh.Hit( ray, _shown ) : null;
		var item = _items.Hit( ray );
		if ( body is null ) return item;
		if ( item is null ) return body;
		return item.Distance < body.Distance ? item : body;
	}

	/// <summary>The target a hit lies on (its part named), or null for none.</summary>
	public PicassoPaintTarget TargetOf( PicassoPaintHit hit )
	{
		if ( hit is null ) return null;
		var target = new PicassoPaintTarget();
		target.Kind = hit.Kind;
		if ( hit.Kind == PicassoPaintTarget.Body )
		{
			if ( hit.Layer == "" || hit.Part == PicassoPaintParts.None ) return null;
			target.BodyPart = hit.Part;
			target.Part = Title( Parts.Name( hit.Part ) );
			return target;
		}
		target.Item = hit.Item;
		target.Index = hit.Index;
		target.Title = hit.Title;
		target.Part = hit.PartName;
		return target;
	}

	/// <summary>Notes what the brush is over (<paramref name="hit"/>, null for nothing): it is outlined faintly.</summary>
	public void Hover( PicassoPaintHit hit )
	{
		var target = TargetOf( hit );
		if ( target is null )
		{
			Hovered = null;
			return;
		}
		if ( Hovered is null || !Hovered.Same( target ) ) Hovered = target;
	}

	/// <summary>Whether a stroke at <paramref name="hit"/> may land: on what is isolated, or anything when nothing is.</summary>
	public bool Allows( PicassoPaintHit hit )
	{
		var target = TargetOf( hit );
		return target is not null && (Isolated is null || Isolated.Holds( target ));
	}

	// ---- Isolation

	/// <summary>Keeps strokes to <paramref name="target"/> (a whole thing, or one part) from now on; null lets go.</summary>
	public void Isolate( PicassoPaintTarget target )
	{
		if ( target is null && Isolated is null ) return;
		if ( target is not null && Isolated is not null && target.Same( Isolated ) ) return;
		Isolated = target is null ? null : target.Copy();
		IsolationVersion++;
	}

	/// <summary>Lets go of what is isolated; false when nothing was.</summary>
	public bool Unisolate()
	{
		if ( Isolated is null ) return false;
		Isolate( null );
		return true;
	}

	/// <summary>The body, each cosmetic you wear and the weapon in your hands: what can be isolated.</summary>
	public List<PicassoPaintTarget> Targets()
	{
		var targets = new List<PicassoPaintTarget>();
		targets.Add( new PicassoPaintTarget() );
		var dresser = Scene.GetSystem<PicassoDresserSystem>();
		if ( dresser is not null )
		{
			for ( int i = 0; i < dresser.Cosmetics.Worn.Count; i++ )
			{
				var on = dresser.WornAt( i );
				if ( on is null || on.Item is null || on.Model is null ) continue;
				var target = new PicassoPaintTarget();
				target.Kind = PicassoPaintTarget.Cosmetic;
				target.Item = on.Cosmetic.Item ?? "";
				target.Index = i;
				target.Title = on.Item.Title;
				targets.Add( target );
			}
		}
		var weapons = Scene.GetSystem<PicassoWeaponSystem>();
		if ( weapons is not null && weapons.Held != "" && weapons.HeldRenderer is not null )
		{
			var target = new PicassoPaintTarget();
			target.Kind = PicassoPaintTarget.Weapon;
			target.Item = weapons.Held;
			target.Title = weapons.WeaponName( weapons.Held );
			targets.Add( target );
		}
		return targets;
	}

	/// <summary>The parts of <paramref name="target"/>'s thing that can be isolated (empty while an item's are worked out).</summary>
	public List<PicassoPaintTarget> PartsOf( PicassoPaintTarget target )
	{
		var parts = new List<PicassoPaintTarget>();
		if ( target is null ) return parts;
		if ( target.Kind == PicassoPaintTarget.Body )
		{
			for ( int part = 1; part < PicassoPaintParts.Count; part++ )
			{
				var piece = target.WholeThing();
				piece.BodyPart = part;
				piece.Part = Title( Parts.Name( part ) );
				parts.Add( piece );
			}
			return parts;
		}
		var shape = _items.ShapeOf( target );
		if ( shape is null || !shape.Ready ) return parts;
		foreach ( var each in shape.Parts )
		{
			var piece = target.WholeThing();
			piece.Part = each.Name;
			parts.Add( piece );
		}
		return parts;
	}

	static string Title( string name ) => name == "" ? "" : char.ToUpperInvariant( name[0] ) + name.Substring( 1 );

	// ---- Strokes (the page's press, drag and release)

	/// <summary>
	/// The left button pressed at screen pixel <paramref name="screen"/>: a stroke starts there when what is under it
	/// may be painted (anything, or only the isolated target); a click (released without moving off) picks what is
	/// under it instead. True: the press is held (follow it with <see cref="StrokeTo"/> and <see cref="EndStroke"/>).
	/// </summary>
	public bool BeginStrokeAt( Vector2 screen )
	{
		_mouse = screen;
		_pressed = true;
		_pressAt = screen;
		_pressTime = RealTime.Now;
		_dragged = false;
		_pressHit = HitAt( screen );
		_mayPaint = _pressHit is not null && Allows( _pressHit );
		if ( _mayPaint ) BeginStroke( _pressHit );
		return true;
	}

	/// <summary>Carries the press to screen pixel <paramref name="screen"/>, painting along the way every few pixels.</summary>
	public void StrokeTo( Vector2 screen )
	{
		if ( !_pressed ) return;
		if ( (screen - _pressAt).Length > ClickPixels ) _dragged = true;

		var gap = (screen - _mouse).Length;
		if ( gap < SampleStepPixels ) return;
		var samples = Math.Min( MaxSamplesPerFrame, (int)(gap / SampleStepPixels) );
		for ( int i = 1; i <= samples; i++ )
		{
			var hit = HitAt( Vector2.Lerp( _mouse, screen, (float)i / samples ) );
			if ( _stroking ) ContinueStroke( hit );
			else if ( _mayPaint && hit is not null && Allows( hit ) ) BeginStroke( hit );
		}
		_mouse = screen;
	}

	/// <summary>
	/// The button released: the stroke's step is kept (saved shortly after). A click picks what was under it as the
	/// target to paint (its dab taken back when it was something new); a click on nothing lets go of the isolation.
	/// </summary>
	public void EndStroke()
	{
		if ( !_pressed )
		{
			FinishStep();
			return;
		}
		_pressed = false;

		var click = !_dragged && RealTime.Now - _pressTime <= ClickSeconds;
		var target = click ? TargetOf( _pressHit ) : null;
		// A click on something not isolated picks it: the dab it laid is dropped, not kept (a fill stays: a click is
		// what a fill takes)
		var picks = target is not null && (Isolated is null || !Isolated.Holds( target ));
		if ( picks && _stroking && !Brush.Tool.Fills ) CancelStroke();
		else FinishStep();

		if ( !click ) return;
		if ( target is null )
		{
			if ( _pressHit is null ) Unisolate();
			return;
		}
		if ( picks ) Isolate( target );
	}

	// Drops the stroke being laid, keeping nothing (the click that laid it picked a target instead)
	void CancelStroke()
	{
		if ( !_stroking ) return;
		_stroking = false;
		if ( _strokeTarget.Kind != PicassoPaintTarget.Body )
		{
			_items.Cancel();
			return;
		}
		var layer = Layer( _strokeLayer );
		if ( layer is not null && _bodyStroke is not null )
		{
			// The dabs laid are drawn over again from the strokes kept (this one isn't among them)
			_bodyStroke.Points = _bodyPoints.ToString();
			var at = PicassoPaintStrokeEdit.Bounds( _bodyStroke, PicassoPaintLayer.Size );
			if ( at is not null ) layer.Rerender( at[0], at[1], at[2], at[3] );
		}
		_bodyStep = null;
		_bodyStroke = null;
	}

	/// <summary>
	/// Starts a stroke where <paramref name="hit"/> is: its layer and part (or item part) are the stroke's from now on.
	/// The fill fills the part at once and ends there. False when the hit takes no paint (none, the eyes, a part not
	/// worked out yet).
	/// </summary>
	public bool BeginStroke( PicassoPaintHit hit )
	{
		FinishStep();
		var target = TargetOf( hit );
		if ( target is null ) return false;

		if ( hit.Kind != PicassoPaintTarget.Body )
		{
			if ( !_items.Begin( hit, Brush, target ) ) return false;
			LastTarget = target;
			if ( Brush.Tool.Fills )
			{
				TakeFinished();
				return true;
			}
			StartedStroke( target );
			return true;
		}

		var layer = MakeLayer( hit.Layer );
		if ( !layer.HasMask ) return false;

		layer.Wake();
		if ( layer.Busy ) layer.Finish();
		LastTarget = target;
		LastLayer = hit.Layer;
		_bodyStep = StateOf( layer, target );

		// Recorded as it is laid, so it can be played again (and edited) later
		_bodyStroke = new PicassoItemPaintStroke();
		_bodyStroke.Tool = Brush.Tool.Name;
		_bodyStroke.Colour = HexOf( Brush.Red, Brush.Green, Brush.Blue );
		_bodyStroke.Softness = MathF.Round( Brush.Softness * 1000f ) / 1000f;
		_bodyStroke.Seed = _seeds.Next( 1, 1000000 );
		_bodyStroke.Part = hit.Part;
		_bodyPoints.Clear();
		var played = new PicassoPaintBrush();
		PicassoItemPaintPlayer.Dress( played, _bodyStroke, Tools );
		layer.Raster.BeginStroke( layer.Strokes.Count + 1, 1f, "" );

		if ( Brush.Tool.Fills )
		{
			layer.Raster.Fill( hit.Part, played.Colour() );
			layer.Strokes.Add( _bodyStroke );
			_bodyStroke = null;
			Push( _bodyStep );
			_bodyStep = null;
			Changed();
			return true;
		}

		_strokeLayer = hit.Layer;
		_strokePart = hit.Part;
		_run.Begin( layer.Raster, played, hit.Part, _bodyStroke.Seed );
		StartedStroke( target );
		ContinueStroke( hit );
		return true;
	}

	void StartedStroke( PicassoPaintTarget target )
	{
		_stroking = true;
		_strokeTarget = target;
		_paintedAt = RealTime.Now;
	}

	/// <summary>
	/// Carries the stroke to <paramref name="hit"/>: dabs along the way from the last one, only on the stroke's own
	/// part (a hit off it lifts the brush until the stroke comes back).
	/// </summary>
	public void ContinueStroke( PicassoPaintHit hit )
	{
		if ( !_stroking || hit is null ) return;
		var target = TargetOf( hit );
		if ( target is null || !_strokeTarget.Same( target ) ) return;

		if ( hit.Kind != PicassoPaintTarget.Body )
		{
			_items.Continue( hit, Brush );
			_paintedAt = RealTime.Now;
			return;
		}
		if ( hit.Layer != _strokeLayer || hit.Part != _strokePart ) return;
		// Kept as the whole steps the points are recorded in, so the stroke played back is the stroke painted
		var u = PicassoItemPaintPoints.Coordinate( hit.Uv.x );
		var v = PicassoItemPaintPoints.Coordinate( hit.Uv.y );
		var r = PicassoItemPaintPoints.Radius( DabTexels( hit ) );
		if ( !_run.Add( PicassoItemPaintPoints.CoordinateOf( u ), PicassoItemPaintPoints.CoordinateOf( v ), PicassoItemPaintPoints.RadiusOf( r ) ) ) return;
		PicassoItemPaintPoints.Add( _bodyPoints, u, v, r );
		_paintedAt = RealTime.Now;
	}

	// Ends the step being painted (the brush lifted, or held still): it can be undone on its own
	void FinishStep()
	{
		if ( !_stroking ) return;
		_stroking = false;
		if ( _strokeTarget.Kind != PicassoPaintTarget.Body )
		{
			_items.End();
			TakeFinished();
			return;
		}
		var layer = Layer( _strokeLayer );
		if ( layer is not null && _bodyStroke is not null )
		{
			_bodyStroke.Points = _bodyPoints.ToString();
			if ( _bodyStroke.Points != "" ) layer.Strokes.Add( _bodyStroke );
			else _bodyStep = null;
			// Only the eraser can take the last paint away; a look over every texel costs a large share of the frame
			if ( Brush.Tool.Erases ) layer.Recount();
		}
		_bodyStroke = null;
		if ( _bodyStep is not null ) Push( _bodyStep );
		_bodyStep = null;
		Changed();
	}

	/// <summary>Ends the stroke without a release (the page closing).</summary>
	public void Lift()
	{
		_pressed = false;
		FinishStep();
	}

	void TakeFinished()
	{
		var step = _items.Finished;
		_items.Finished = null;
		if ( step is not null ) Push( step );
	}

	// ---- Undo and redo

	/// <summary>Undoes the last step (a stroke, a fill, a clear), whatever it was on; false when there is none.</summary>
	public bool Undo()
	{
		FinishStep();
		if ( _undo.Count == 0 ) return false;
		var step = _undo[_undo.Count - 1];
		_undo.RemoveAt( _undo.Count - 1 );
		var now = Now( step );
		if ( !Restore( step ) ) return false;
		_redo.Add( now );
		return true;
	}

	/// <summary>Does again the last step undone; false when there is none (a new stroke drops them).</summary>
	public bool Redo()
	{
		FinishStep();
		if ( _redo.Count == 0 ) return false;
		var step = _redo[_redo.Count - 1];
		_redo.RemoveAt( _redo.Count - 1 );
		var now = Now( step );
		if ( !Restore( step ) ) return false;
		_undo.Add( now );
		return true;
	}

	// The step that brings step's target back to how it is now
	PicassoPaintUndo Now( PicassoPaintUndo step )
	{
		if ( step.Target.Kind != PicassoPaintTarget.Body ) return _items.Snapshot( step.Target, step.Skin );
		return StateOf( MakeLayer( step.Layer ), step.Target );
	}

	// The step that brings layer back to how it is now: its strokes and base paint (kept as they are: both are
	// replaced, never changed in place)
	static PicassoPaintUndo StateOf( PicassoPaintLayer layer, PicassoPaintTarget target )
	{
		var step = new PicassoPaintUndo();
		step.Target = target;
		step.Layer = layer.Key;
		step.Strokes = new List<PicassoItemPaintStroke>( layer.Strokes );
		step.Base = layer.Base;
		step.BaseChannels = layer.BaseChannels;
		return step;
	}

	bool Restore( PicassoPaintUndo step )
	{
		if ( step.Target.Kind != PicassoPaintTarget.Body ) return _items.Restore( step );
		var layer = MakeLayer( step.Layer );
		layer.Base = step.Base;
		layer.BaseChannels = step.BaseChannels;
		layer.Strokes = new List<PicassoItemPaintStroke>( step.Strokes ?? new List<PicassoItemPaintStroke>() );
		layer.Rebuild();
		Changed();
		return true;
	}

	// A new step: redo goes, and each target keeps its last UndoPerTarget steps
	void Push( PicassoPaintUndo step )
	{
		_undo.Add( step );
		_redo.Clear();
		var key = step.Target.Key();
		var count = 0;
		for ( int i = _undo.Count - 1; i >= 0; i-- )
		{
			if ( _undo[i].Target.Key() != key ) continue;
			count++;
			if ( count > UndoPerTarget ) _undo.RemoveAt( i );
		}
	}

	// ---- Clearing

	/// <summary>What "Clear part" clears: the isolated part, else the part last painted; null for nothing.</summary>
	public PicassoPaintTarget ClearTarget
	{
		get
		{
			var target = Isolated is not null && !Isolated.Whole ? Isolated : LastTarget;
			return target is null || target.Whole ? null : target;
		}
	}

	/// <summary>Takes the paint off <see cref="ClearTarget"/>; false when there was none.</summary>
	public bool ClearPart()
	{
		FinishStep();
		var target = ClearTarget;
		if ( target is null ) return false;
		if ( target.Kind != PicassoPaintTarget.Body )
		{
			var step = _items.ClearPart( target );
			if ( step is null ) return false;
			Push( step );
			return true;
		}

		var key = target.Same( LastTarget ) && LastLayer != "" ? LastLayer : SkinLayerShown;
		if ( target.BodyPart == PicassoPaintParts.Face && FaceLayerShown != "" ) key = FaceLayerShown;
		var layer = Layer( key );
		if ( layer is null ) return false;
		var before = StateOf( layer, target );
		if ( !layer.ClearPart( target.BodyPart ) ) return false;
		Push( before );
		Changed();
		return true;
	}

	/// <summary>Whether <see cref="ClearTarget"/> has paint to clear.</summary>
	public bool CanClear
	{
		get
		{
			var target = ClearTarget;
			if ( target is null ) return false;
			if ( target.Kind != PicassoPaintTarget.Body ) return _items.HasPaint( target );
			return AnyPaint();
		}
	}

	// ---- Single strokes (right-click on paint)

	/// <summary>
	/// The finished stroke on top under screen pixel <paramref name="screen"/> (the body, a cosmetic or the held weapon),
	/// found from its canvas's stroke ids (one lookup); null for none, or while that paint is still being laid.
	/// </summary>
	public PicassoPaintStrokePick StrokeAt( Vector2 screen )
	{
		if ( _stroking ) return null;
		var hit = HitAt( screen );
		var target = TargetOf( hit );
		if ( target is null ) return null;
		if ( hit.Kind != PicassoPaintTarget.Body ) return _items.StrokeAt( hit, target );

		var layer = Layer( hit.Layer );
		if ( layer is null || layer.Busy || !layer.Awake ) return null;
		var id = layer.Raster.IdAt( hit.Uv.x, hit.Uv.y );
		if ( id <= 0 || id > layer.Strokes.Count ) return null;
		var pick = new PicassoPaintStrokePick();
		pick.Layer = layer.Key;
		pick.Index = id - 1;
		pick.Count = layer.Strokes.Count;
		pick.Stroke = layer.Strokes[id - 1];
		pick.Target = target;
		if ( pick.Stroke.Part > 0 )
		{
			pick.Target.BodyPart = pick.Stroke.Part;
			pick.Target.Part = Title( Parts.Name( pick.Stroke.Part ) );
		}
		return pick;
	}

	/// <summary>The strokes on <paramref name="pick"/>'s canvas now, oldest first (what an edit is worked out from).</summary>
	public List<PicassoItemPaintStroke> StrokesOf( PicassoPaintStrokePick pick )
	{
		if ( pick is null ) return new List<PicassoItemPaintStroke>();
		if ( !pick.OnBody ) return _items.StrokesOf( pick );
		var layer = Layer( pick.Layer );
		return layer is null ? new List<PicassoItemPaintStroke>() : new List<PicassoItemPaintStroke>( layer.Strokes );
	}

	/// <summary>
	/// Keeps <paramref name="edit"/> of <paramref name="pick"/>'s stroke: the canvas's stroke list replaced, its stroke
	/// ids renumbered and only the edit's rectangle drawn again. With <paramref name="step"/> it is one undo step;
	/// without (a live preview), the step that undoes it is returned to keep later (<see cref="KeepStep"/>). Null when it
	/// couldn't be kept (<see cref="Refused"/> may say why).
	/// </summary>
	public PicassoPaintUndo EditStroke( PicassoPaintStrokePick pick, PicassoPaintStrokeEdit edit, bool step )
	{
		FinishStep();
		if ( pick is null || edit is null ) return null;
		PicassoPaintUndo undo;
		if ( pick.OnBody )
		{
			var layer = Layer( pick.Layer );
			if ( layer is null ) return null;
			undo = StateOf( layer, pick.Target );
			layer.Strokes = edit.Strokes;
			layer.Renumber( edit.Map );
			layer.Rerender( edit.Left, edit.Top, edit.Right, edit.Bottom );
			Changed();
		}
		else
		{
			undo = _items.Edit( pick, edit );
			if ( undo is null ) return null;
		}
		if ( step ) Push( undo );
		return undo;
	}

	/// <summary>Keeps <paramref name="step"/> (from a preview's first <see cref="EditStroke"/>) as one undo step.</summary>
	public void KeepStep( PicassoPaintUndo step )
	{
		if ( step is not null ) Push( step );
	}

	/// <summary>Puts <paramref name="step"/> back without keeping a step (a preview cancelled).</summary>
	public void Revert( PicassoPaintUndo step )
	{
		if ( step is not null ) Restore( step );
	}

	/// <summary>Outlines <paramref name="pick"/>'s stroke where it is painted (null: no stroke outlined).</summary>
	public void HighlightStroke( PicassoPaintStrokePick pick )
	{
		var body = pick is not null && pick.OnBody;
		if ( _highlightLayer != "" && (!body || pick.Layer != _highlightLayer) )
		{
			Layer( _highlightLayer )?.Raster.SetHighlight( 0, 0, 0, -1, -1 );
			_highlightLayer = "";
		}
		_items.Highlight( pick is null || body ? null : pick.Target, pick is null || body ? -1 : pick.Index );
		if ( !body ) return;
		var layer = Layer( pick.Layer );
		if ( layer is null || pick.Index >= layer.Strokes.Count ) return;
		var at = PicassoPaintStrokeEdit.Bounds( layer.Strokes[pick.Index], PicassoPaintLayer.Size );
		if ( at is null ) return;
		layer.Raster.SetHighlight( pick.Index + 1, at[0], at[1], at[2], at[3] );
		_highlightLayer = layer.Key;
	}

	/// <summary>Takes every stroke off every part of the item <paramref name="target"/> names (one undo step); false when it had none.</summary>
	public bool ClearItemPaint( PicassoPaintTarget target )
	{
		FinishStep();
		if ( target is null || target.Kind == PicassoPaintTarget.Body ) return false;
		var step = _items.ClearItem( target );
		if ( step is null ) return false;
		Push( step );
		return true;
	}

	/// <summary>Whether the item <paramref name="target"/> names has strokes on any part.</summary>
	public bool ItemHasPaint( PicassoPaintTarget target ) => target is not null && target.Kind != PicassoPaintTarget.Body && _items.HasPaint( target.WholeThing() );

	// "#rrggbb" of a colour's channels (0 to 1)
	static string HexOf( float red, float green, float blue )
	{
		return "#" + Channel( red ) + Channel( green ) + Channel( blue );
	}

	static string Channel( float value ) => ((int)MathF.Round( Math.Clamp( value, 0f, 1f ) * 255f )).ToString( "x2" );

	// ---- Saving and outfits

	/// <summary>
	/// Your body paint as JSON for an outfit and appearance code (see <see cref="PicassoPaintSave"/>): each
	/// painted layer's picture and surface as PNGs, with its base and strokes when they fit (so it can be edited again
	/// where it is worn), made smaller until the whole fits the outfit's share (about 46 KB); else the pictures alone.
	/// Item paint travels with the items. Other players get <see cref="ExportShown"/>.
	/// </summary>
	public string Export()
	{
		var json = "";
		for ( int pass = 0; pass < 2; pass++ )
		{
			for ( int size = PicassoPaintLayer.Size; size >= 32; size /= 2 )
			{
				json = Json.Serialize( Record( size, pass == 0 ) );
				if ( json.Length <= ExportBudget ) return json;
			}
		}
		Log.Warning( $"Picasso paint: your paint doesn't fit an outfit even at 32 texels ({json.Length} characters); the outfit keeps none" );
		return Json.Serialize( Record( 0, false ) );
	}

	/// <summary>
	/// Your body paint as other players get it: each painted layer's finished picture and surface only (they show it and
	/// never edit it, so no base or strokes), as compact JSON (<see cref="PicassoNetJson"/>), at full size and made smaller
	/// only when even that doesn't fit the same share as <see cref="Export"/>. <see cref="Export"/> carries the same
	/// pictures plus what editing needs, so this is about half of it and never smaller pictures.
	/// </summary>
	public string ExportShown()
	{
		var json = "";
		for ( int size = PicassoPaintLayer.Size; size >= 32; size /= 2 )
		{
			json = PicassoNetJson.Compact( Json.Serialize( Record( size, false ) ) );
			if ( json.Length <= ExportBudget ) return json;
		}
		Log.Warning( $"Picasso paint: your paint doesn't fit what other players get even at 32 texels ({json.Length} characters); they see none" );
		return PicassoNetJson.Compact( Json.Serialize( Record( 0, false ) ) );
	}

	/// <summary>Wears body paint from <see cref="Export"/>'s JSON in place of yours; empty or unreadable JSON takes all paint off.</summary>
	public void Import( string json )
	{
		ClearAll();
		DropBodySteps();
		Read( json, "the outfit's paint" );
		Changed();
	}

	/// <summary>Your body paint as it is now, whole (to put back with <see cref="Restore( string )"/>).</summary>
	public string Snapshot() => Json.Serialize( Record( PicassoPaintLayer.Size, true ) );

	/// <summary>Puts back body paint from <see cref="Snapshot"/> (a reset's Undo); its undo steps go, as after an import.</summary>
	public void RestoreSnapshot( string json ) => Import( json );

	/// <summary>Takes every stroke and all base paint off your body, one undo step per painted layer; false when there was none.</summary>
	public bool ClearBody()
	{
		FinishStep();
		var cleared = false;
		foreach ( var layer in _layers.Values )
		{
			if ( !layer.HasPaint ) continue;
			Push( StateOf( layer, new PicassoPaintTarget() ) );
			layer.ClearAll();
			cleared = true;
		}
		if ( cleared ) Changed();
		return cleared;
	}

	void Read( string json, string what )
	{
		if ( json is null || json.Trim() == "" ) return;
		try
		{
			var record = Json.Deserialize<PicassoPaintSave>( json );
			if ( record is not null ) Apply( record );
		}
		catch ( Exception e )
		{
			Log.Warning( $"Picasso paint: couldn't read {what}, wearing none: {e.Message}" );
		}
	}

	/// <summary>Writes the paint on the current model to your local data now.</summary>
	public void Save()
	{
		_unsaved = false;
		if ( _loadedFor is null || _loadedFor == "" ) return;

		FileSystem.Data.CreateDirectory( PicassoCharacterFiles.FolderOf( _loadedFor ) );
		FileSystem.Data.WriteAllText( SavePath( _loadedFor ), Json.Serialize( Record( PicassoPaintLayer.Size, true ) ) );
	}

	void Load( string path )
	{
		// A try-on was for the last model
		StopTryOn();
		if ( _unsaved ) Save();
		_loadedFor = path;
		Changes++;
		// The last model's layers are freed (their textures once the copies showing them are gone)
		foreach ( var layer in _layers.Values ) layer.Dispose( _retired );
		_layers.Clear();
		DropMask();
		DropBodySteps();
		_stroking = false;
		_pressed = false;
		_ready = false;
		LastLayer = "";
		LastTarget = null;
		_highlightLayer = "";
		Isolate( null );
		_overlay.Hide();

		var file = SavePath( path );
		if ( path == "" || !FileSystem.Data.FileExists( file ) ) return;
		Read( FileSystem.Data.ReadAllText( file ), $"your saved paint ({file})" );
	}

	// The body's layers were replaced: its steps no longer fit them (the items' stay)
	void DropBodySteps()
	{
		for ( int i = _undo.Count - 1; i >= 0; i-- )
			if ( _undo[i].Target.Kind == PicassoPaintTarget.Body ) _undo.RemoveAt( i );
		for ( int i = _redo.Count - 1; i >= 0; i-- )
			if ( _redo[i].Target.Kind == PicassoPaintTarget.Body ) _redo.RemoveAt( i );
	}

	// Paint saved before strokes were kept (its pictures) becomes each layer's base: nothing is lost, and new strokes
	// go over it
	void Apply( PicassoPaintSave record )
	{
		foreach ( var saved in record.Layers )
		{
			if ( saved is null || saved.Key is null || saved.Key == "" ) continue;
			var layer = MakeLayer( saved.Key );
			var good = saved.KeepsStrokes( record.Version )
				? layer.Load( saved.Base, saved.BaseChannels, saved.Strokes, saved.Png, saved.Channels )
				: layer.Load( saved.Png, saved.Channels, null, null, null );
			if ( !good ) Log.Warning( $"Picasso paint: the paint for {saved.Key} couldn't be read; that layer starts bare" );
		}
	}

	// The record of every painted layer: its finished picture and surface as PNGs <paramref name="size"/> texels square
	// (0: no layers), and with <paramref name="strokes"/> its base (as large) and its strokes
	PicassoPaintSave Record( int size, bool strokes )
	{
		var record = new PicassoPaintSave();
		record.Version = strokes ? PicassoPaintSave.StrokesVersion : 1;
		record.Model = _loadedFor ?? "";
		if ( size <= 0 ) return record;

		foreach ( var layer in _layers.Values )
		{
			if ( !layer.HasPaint ) continue;
			var saved = new PicassoPaintLayerSave();
			saved.Key = layer.Key;
			saved.Png = layer.ToPng( size );
			saved.Channels = layer.ChannelsToPng( size );
			if ( strokes )
			{
				saved.Base = layer.BaseToPng( size );
				saved.BaseChannels = layer.BaseChannelsToPng( size );
				saved.Strokes = new List<PicassoItemPaintStroke>( layer.Strokes );
			}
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
		LastTarget = null;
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

	bool Redrawing()
	{
		foreach ( var layer in _layers.Values )
			if ( layer.Busy ) return true;
		return false;
	}

	// Every layer nothing paints on lets its pixels go (see PicassoPaintLayer.Sleep)
	void SleepLayers()
	{
		foreach ( var layer in _layers.Values ) layer.Sleep();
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

	// Draws the part mask of one shown layer, a share a frame, once its pieces are bound; true when every shown layer
	// has one
	bool Masked()
	{
		foreach ( var piece in _mesh.Pieces )
		{
			if ( piece.Layer == "" || !piece.ShownBy( _shown ) ) continue;

			var layer = MakeLayer( piece.Layer );
			if ( layer.HasMask ) continue;
			if ( !_mesh.LayerReady( piece.Layer ) ) return false;

			if ( _maskLayer != piece.Layer || _maskPicture is null )
			{
				DropMask();
				_maskPicture = new Bitmap( PicassoPaintLayer.Size, PicassoPaintLayer.Size );
				_maskPicture.Clear( Color.Transparent );
				_maskLayer = piece.Layer;
			}
			if ( !_mesh.DrawParts( piece.Layer, _maskPicture ) ) return false;
			layer.SetMask( _maskPicture );
			DropMask();
			return false;
		}
		return true;
	}

	void DropMask()
	{
		if ( _maskPicture is not null ) _maskPicture.Dispose();
		_maskPicture = null;
		_maskLayer = "";
	}

	float DabTexels( PicassoPaintHit hit ) => Math.Clamp( Brush.Radius() * hit.UvPerInch * PicassoPaintLayer.Size, MinDabTexels, MaxDabTexels );
}
