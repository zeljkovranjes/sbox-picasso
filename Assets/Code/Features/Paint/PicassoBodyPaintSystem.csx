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
	// At most about this many texels of dabs are laid live a frame (on a dense texture, like the eyes', every dab is the
	// widest and a few pixels of drag lay many): the rest of the drag is painted on the next frames
	const float LiveTexelsPerFrame = 24000f;
	float _liveSpent;
	// A dab is kept between these many texels across
	const float MinDabTexels = 0.6f;
	const float MaxDabTexels = 48f;
	const string SkinTarget = "skin";
	const string FaceTarget = "face";
	const string EyesTarget = PicassoBodyMesh.EyesTarget;

	PicassoBodyMesh _mesh = new PicassoBodyMesh();
	PicassoPaintOverlay _overlay = new PicassoPaintOverlay();
	PicassoPaintEyes _eyes = new PicassoPaintEyes();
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
	// Texels of body strokes drawn again a frame (an edit, an undo, a load), over every layer: watercolour, the dearest,
	// lays 12000 in about 2.5M script instructions of the frame's 10M
	const float ReplayTexelsPerFrame = 12000f;
	// The body layer a stroke is highlighted on ("" for none)
	string _highlightLayer = "";
	// Why the last stroke couldn't start ("" when it could): its layer is hidden or locked
	string _refused = "";
	// How the History list will name the step being painted
	string _stepLabel = "";

	// The shape being drawn: what it is on (a body canvas, or an item part's live canvas), its first corner and the
	// one being dragged (texture coordinates), a curve's bend, its outline's width (texels) and whether it is shown
	bool _shaping;
	bool _bending;
	bool _shapeShown;
	PicassoPaintTarget _shapeTarget;
	bool _shapeOnBody;
	string _shapeLayer = "";
	int _shapePart;
	PicassoPaintRaster _shapeRaster;
	float _shapeRadius;
	int _shapeSeed;
	float _au;
	float _av;
	float _bu;
	float _bv;
	float _cu;
	float _cv;
	Vector2 _shapeMouse;
	PicassoPaintStrokeRun _shapeRun = new PicassoPaintStrokeRun();
	PicassoPaintBrush _shapeBrush = new PicassoPaintBrush();
	// The widest a shape is drawn across, in texels of its canvas (filling more would cost a large share of the frame)
	const float MostShapeTexels = 192f;

	/// <summary>Your paint layers (the Layers list), bottom first, and the one new paint goes on.</summary>
	public PicassoPaintSheets Sheets { get; private set; } = new PicassoPaintSheets();

	/// <summary>Goes up whenever the layers list changes (the page shows it).</summary>
	public int SheetsVersion { get; private set; }

	/// <summary>Goes up whenever the undo history changes (the page's History list shows it).</summary>
	public int HistoryVersion { get; private set; }

	/// <summary>Whether a shape is being drawn (dragged, or a curve waiting to be bent).</summary>
	public bool Shaping => _shaping;

	/// <summary>Whether a curve waits to be bent: moving the mouse bends it, a click keeps it.</summary>
	public bool Bending => _bending;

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

	/// <summary>What the last stroke couldn't do, in words (its layer is hidden or locked, the item's paint is full); "" when fine.</summary>
	public string Refused => _refused != "" ? _refused : _items.Refused;

	/// <summary>Whether there is a step to undo, or to redo.</summary>
	public bool CanUndo => !_guest && _undo.Count > 0;
	public bool CanRedo => !_guest && _redo.Count > 0;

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

	// ---- Props (any ModelRenderer with a texture layout): painted here, kept and networked by whoever hands them over

	// Paint shown on props, by renderer, on every machine
	// (parallel lists: scripts can't read a dictionary's pairs when a value is a script type)
	List<ModelRenderer> _objectRenderers = new List<ModelRenderer>();
	List<PicassoPropPaintOverlay> _objectOverlays = new List<PicassoPropPaintOverlay>();
	List<string> _objectCodes = new List<string>();

	/// <summary>
	/// Hands a prop to Paint: from now on it is hit by the brush, listed with what you paint on and can be isolated,
	/// like a cosmetic. <paramref name="key"/> names it (unique to the caller); <paramref name="code"/> is its paint
	/// code as kept now (the strokes items keep; "" for none). After each stroke, shape, edit, undo or clear on it,
	/// <paramref name="changed"/> hears its new code (at most <see cref="PicassoItemPainter.ObjectMostPaint"/>
	/// characters): the caller keeps it, sends it to other players and shows it with <see cref="ShowObjectPaint"/>.
	/// Calling it again updates it (a new code from the network, a new renderer).
	/// </summary>
	public void PaintObject( ModelRenderer renderer, string key, string title, string code, System.Action<string> changed )
	{
		if ( renderer is null || key is null || key == "" ) return;
		_items.Register( renderer, key, title, code, changed );
	}

	/// <summary>Takes a prop back from Paint (it was removed, or isn't yours to paint any more); its isolation and undo steps go.</summary>
	public void StopPaintingObject( string key )
	{
		if ( Isolated is not null && Isolated.Kind == PicassoPaintTarget.Prop && Isolated.Item == key ) Isolate( null );
		_items.Unregister( key );
		for ( int i = _undo.Count - 1; i >= 0; i-- )
			if ( _undo[i].Target.Kind == PicassoPaintTarget.Prop && _undo[i].Target.Item == key ) _undo.RemoveAt( i );
		for ( int i = _redo.Count - 1; i >= 0; i-- )
			if ( _redo[i].Target.Kind == PicassoPaintTarget.Prop && _redo[i].Target.Item == key ) _redo.RemoveAt( i );
		HistoryVersion++;
	}

	/// <summary>Strokes go only on the prop handed over as <paramref name="key"/> (Paint opened to paint it); false when there is none.</summary>
	public bool IsolateObject( string key )
	{
		var thing = _items.ObjectOf( key );
		if ( thing is null ) return false;
		var target = new PicassoPaintTarget();
		target.Kind = PicassoPaintTarget.Prop;
		target.Item = key;
		target.Title = thing.Title;
		Isolate( target );
		return true;
	}

	/// <summary>The renderer of the prop isolated now (Paint aimed at a prop), or null.</summary>
	public ModelRenderer IsolatedObject
	{
		get
		{
			if ( Isolated is null || Isolated.Kind != PicassoPaintTarget.Prop ) return null;
			var thing = _items.ObjectOf( Isolated.Item );
			return thing is null || thing.Renderer is null || !thing.Renderer.IsValid() ? null : thing.Renderer;
		}
	}

	/// <summary>
	/// Why <paramref name="renderer"/>'s model can't be painted, in words for players ("" when it can, or while it is
	/// still being read): no texture layout, or a model that can't be read.
	/// </summary>
	public string ObjectPaintProblem( ModelRenderer renderer ) => _items.Problem( renderer );

	/// <summary>The problem (<see cref="ObjectPaintProblem"/>) of a prop handed to Paint under screen pixel <paramref name="screen"/>, or "".</summary>
	public string ObjectProblemAt( Vector2 screen )
	{
		var camera = Scene.Camera;
		if ( camera is null || _items.Objects.Count == 0 ) return "";
		var ray = camera.ScreenPixelToRay( screen );
		foreach ( var thing in _items.Objects )
		{
			var drawn = thing.Renderer;
			if ( drawn is null || !drawn.IsValid() || !drawn.Enabled ) continue;
			if ( PicassoItemShape.Enters( ray.Position, ray.Forward, drawn.Bounds.Mins, drawn.Bounds.Maxs ) < 0f ) continue;
			var problem = _items.Problem( drawn );
			if ( problem != "" ) return problem;
		}
		return "";
	}

	/// <summary>
	/// Shows paint code <paramref name="code"/> on <paramref name="renderer"/> ("" for none), on every machine: call it
	/// whenever the code may have changed (every frame is fine: nothing is done while it is the same). A prop handed to
	/// Paint shows the stroke being painted on it live.
	/// </summary>
	public void ShowObjectPaint( ModelRenderer renderer, string code )
	{
		if ( renderer is null ) return;
		var at = _objectRenderers.IndexOf( renderer );
		if ( at >= 0 )
		{
			_objectCodes[at] = code ?? "";
			return;
		}
		_objectRenderers.Add( renderer );
		_objectOverlays.Add( new PicassoPropPaintOverlay() );
		_objectCodes.Add( code ?? "" );
	}

	/// <summary>Takes the paint shown on <paramref name="renderer"/> off (the prop is going).</summary>
	public void ForgetObjectPaint( ModelRenderer renderer )
	{
		var at = renderer is null ? -1 : _objectRenderers.IndexOf( renderer );
		if ( at < 0 ) return;
		_objectOverlays[at].Clear( Scene.GetSystem<PicassoWeaponSystem>() );
		_objectRenderers.RemoveAt( at );
		_objectOverlays.RemoveAt( at );
		_objectCodes.RemoveAt( at );
	}

	// Every frame: each prop's paint kept on it (yours shows its live strokes); props gone are let go
	void KeepObjectPaint()
	{
		if ( _objectRenderers.Count == 0 ) return;
		var weapons = Scene.GetSystem<PicassoWeaponSystem>();
		for ( int i = _objectRenderers.Count - 1; i >= 0; i-- )
		{
			var renderer = _objectRenderers[i];
			if ( renderer is not null && renderer.IsValid() )
			{
				_objectOverlays[i].Show( renderer, _objectCodes[i], Mine( renderer ), weapons );
				continue;
			}
			_objectOverlays[i].Clear( weapons );
			_objectRenderers.RemoveAt( i );
			_objectOverlays.RemoveAt( i );
			_objectCodes.RemoveAt( i );
		}
	}

	// Whether renderer is a prop handed to Paint here (its live strokes show)
	bool Mine( ModelRenderer renderer )
	{
		foreach ( var thing in _items.Objects )
			if ( thing.Renderer == renderer ) return true;
		return false;
	}

	/// <summary>The local player's body as drawn now, or null (see <see cref="PicassoCharacterWatch"/>).</summary>
	public SkinnedModelRenderer Body => _guest ? _guestBody : Scene.GetSystem<PicassoCharacterWatch>().Body;

	// ---- Painting together (CoEdit, see Features/CoEdit/CLAUDE.md)

	// A guest paints the owner's body: its own canvases hold only a preview of the strokes it sent, under this key (never
	// saved, never sent as its own paint); the owner keeps them as its own steps
	const string GuestPrefix = "guest|";
	const string CoFeature = "paint";
	// How often a part being painted is taken again while painting it (the host lets it go 8 s after the last)
	const float LockRenewSeconds = 3f;
	bool _coRegistered;
	bool _guest;
	SkinnedModelRenderer _guestBody;
	bool _coOwner;
	// Whether your own body had paint when you became a guest (what the network keeps saying meanwhile)
	bool _ownHadPaint;
	// The owner's paint heard (counted) and seen, and strokes sent since the preview was last cleared
	int _ownerPaint;
	int _ownerPaintSeen;
	int _sent;
	// The part taken while painting it ("" for none) and when it was last taken
	string _lockedPart = "";
	float _lockedAt;

	/// <summary>Whether you paint another player's body as their guest: strokes go to them; they keep them.</summary>
	public bool Guest => _guest;

	/// <summary>Whether guests paint your body now (it stays worked on while Paint is closed, so their strokes show).</summary>
	public bool CoOwner => _coOwner;

	// Paint works on your body: the page is open, or guests paint it
	bool Working => Active || _coOwner;

	// Who you paint with and how, once a frame; the owner's side registered once
	void CoEditState()
	{
		var co = Scene.GetSystem<PicassoCoEditSystem>();
		if ( co is null ) return;
		if ( !_coRegistered )
		{
			System.Action<PicassoCoEditEdit> apply = Apply;
			co.Register( CoFeature, apply );
			_coRegistered = true;
		}
		var joined = co.Joined;
		var guest = joined is not null && joined.Feature == CoFeature;
		if ( guest && !_guest ) _ownHadPaint = AnyPaint();
		if ( guest != _guest )
		{
			Lift();
			Isolate( null );
		}
		_guest = guest;
		_guestBody = guest ? co.TargetBody() : null;
		var mine = co.Mine;
		_coOwner = !guest && mine is not null && mine.Feature == CoFeature && mine.Guests.Count > 0;

		// The part painted is held while painting it, and let go after
		var painting = _stroking || _shaping;
		if ( !painting && _lockedPart != "" )
		{
			co.Unlock( _lockedPart );
			_lockedPart = "";
		}
		else if ( painting && _lockedPart != "" && RealTime.Now - _lockedAt > LockRenewSeconds )
		{
			co.Lock( _lockedPart, null );
			_lockedAt = RealTime.Now;
		}

		// A guest's preview goes once the owner's paint comes back with the strokes sent
		if ( _guest && _ownerPaint != _ownerPaintSeen )
		{
			_ownerPaintSeen = _ownerPaint;
			if ( _sent > 0 && !painting )
			{
				_sent = 0;
				foreach ( var layer in _layers.Values ) layer.ClearAll();
				DropBodySteps();
			}
		}
	}

	// Whether the body part may be painted now: not while another member of your session holds it (Refused says who);
	// when it may, it is taken while painting it
	bool CoPart( int part )
	{
		var co = Scene.GetSystem<PicassoCoEditSystem>();
		if ( co is null || co.Session is null ) return true;
		var name = Parts.Name( part );
		var words = co.LockWords( name );
		if ( words != "" )
		{
			_refused = words;
			return false;
		}
		co.Lock( name, null );
		_lockedPart = name;
		_lockedAt = RealTime.Now;
		return true;
	}

	// Your cursor on the body for the others painting with you
	void CoCursor( PicassoPaintHit hit )
	{
		if ( hit is null || hit.Kind != PicassoPaintTarget.Body ) return;
		var co = Scene.GetSystem<PicassoCoEditSystem>();
		if ( co is null || !co.Together ) return;
		co.Cursor( hit.Position, Parts.Name( hit.Part ) );
	}

	// A guest's strokes, sent to the owner as they are kept (the preview stays until the owner's paint comes back)
	void SendStrokes( string layer, List<PicassoItemPaintStroke> strokes )
	{
		var co = Scene.GetSystem<PicassoCoEditSystem>();
		if ( co is null ) return;
		foreach ( var stroke in strokes )
		{
			var sent = new PicassoPaintGuestStroke();
			sent.Layer = layer;
			sent.Stroke = stroke;
			if ( co.Send( "paint.stroke", Parts.Name( stroke.Part ), Json.Serialize( sent ) ) ) _sent++;
		}
	}

	// The owner's side: a guest's stroke, checked as strictly as your own input and kept on your active paint layer as
	// your own step (undo, saving and the network as for your strokes)
	void Apply( PicassoCoEditEdit edit )
	{
		var co = Scene.GetSystem<PicassoCoEditSystem>();
		if ( edit.Kind != "paint.stroke" ) return;
		var body = Body;
		if ( _guest || !body.IsValid() || body.Model is null ) return;
		PicassoPaintGuestStroke sent = null;
		try
		{
			sent = Json.Deserialize<PicassoPaintGuestStroke>( edit.Payload );
		}
		catch ( Exception )
		{
			sent = null;
		}
		var problem = sent is null ? "a stroke Paint can't read" : sent.Problem( Tools, MaxDabTexels );
		_mesh.UseLayers( body.Model );
		if ( problem == "" && _mesh.TargetOf( sent.Layer ) == "" ) problem = "a part your character doesn't have";
		if ( problem == "" && edit.Part != Parts.Name( sent.Stroke.Part ) ) problem = "a stroke on another part than it said";
		var sheet = Sheets.Active;
		if ( problem == "" && (!sheet.Visible || sheet.Locked) ) problem = sheet.Name + " is " + (sheet.Locked ? "locked" : "hidden");
		if ( problem != "" )
		{
			if ( co is not null ) co.Tell( edit.FromName + "'s stroke wasn't kept: " + problem );
			return;
		}
		// Kept once you aren't painting yourself and its layer isn't being drawn (a frame or so)
		_guestStrokes.Add( sent );
		_guestNames.Add( edit.FromName );
	}

	// Guests' strokes waiting to be kept, and who painted each (parallel lists: script types)
	List<PicassoPaintGuestStroke> _guestStrokes = new List<PicassoPaintGuestStroke>();
	List<string> _guestNames = new List<string>();
	// When the first waiting stroke started waiting for its layer's parts (-1 when none waits), and how long it may
	float _guestWaitSince = -1f;
	const float GuestWaitSeconds = 10f;

	// The next guest's stroke, kept on your active paint layer as your own step, once nothing is painted live and its layer
	// isn't being drawn again (a stroke laid over it then would be drawn again with the rest)
	void KeepGuestStroke()
	{
		if ( _guestStrokes.Count == 0 || _stroking || _shaping || _guest ) return;
		var sent = _guestStrokes[0];
		var layer = MakeLayer( sent.Layer );
		if ( layer.Awake && layer.Drawing ) return;
		// Its parts are worked out while guests paint (a few frames after they join); a stroke laid before would spill
		if ( !layer.HasMask )
		{
			if ( _guestWaitSince < 0f ) _guestWaitSince = RealTime.Now;
			if ( RealTime.Now - _guestWaitSince < GuestWaitSeconds ) return;
			var co = Scene.GetSystem<PicassoCoEditSystem>();
			if ( co is not null ) co.Tell( _guestNames[0] + "'s stroke wasn't kept: that part of your character isn't ready to paint" );
			_guestStrokes.RemoveAt( 0 );
			_guestNames.RemoveAt( 0 );
			_guestWaitSince = -1f;
			return;
		}
		_guestWaitSince = -1f;
		var name = _guestNames[0];
		_guestStrokes.RemoveAt( 0 );
		_guestNames.RemoveAt( 0 );

		var stroke = sent.Stroke;
		stroke.Layer = Sheets.ActiveId;
		var target = new PicassoPaintTarget();
		target.BodyPart = stroke.Part;
		target.Part = Title( Parts.Name( stroke.Part ) );
		var before = StateOf( layer, target );
		var strokes = new List<PicassoItemPaintStroke>();
		strokes.Add( stroke );
		var asleep = !layer.Awake;
		KeepAll( layer, strokes, false );
		// Asleep, its pixels are played again from every stroke, this one with them
		if ( asleep ) layer.Wake();
		var tool = Tools.Find( stroke.Tool );
		Push( before, tool.Title + " by " + name + " on " + target.Label().ToLowerInvariant() );
		LastLayer = sent.Layer;
		Changed();
	}

	/// <summary>A painted layer by its key (the material's file name), or null.</summary>
	public PicassoPaintLayer Layer( string key ) => _layers.ContainsKey( key ) ? _layers[key] : null;

	/// <summary>The layers the body shows on its skin and its face ("" for none): the ones its paint goes on.</summary>
	public string SkinLayerShown => _ready ? _mesh.LayerShown( SkinTarget, _shown ) : "";
	public string FaceLayerShown => _ready ? _mesh.LayerShown( FaceTarget, _shown ) : "";
	public string EyesLayerShown => _ready ? _mesh.LayerShown( EyesTarget, _shown ) : "";

	/// <summary>Draws a layer's shade past part <paramref name="keep"/> into <paramref name="picture"/>, a share a call; true once done (see <see cref="PicassoBodyMesh.DrawShade"/>).</summary>
	public bool DrawShade( string layer, int keep, Bitmap picture, Color shade ) => _mesh.DrawShade( layer, keep, picture, shade );

	// The part mask being drawn, a share a frame, and its layer ("" for none)
	Bitmap _maskPicture;
	string _maskLayer = "";

	void Update()
	{
		// Every scene gets this system: only the game's scene has your character
		if ( !PicassoGameScene.Is( Scene ) ) return;

		_retired.Tick();
		_liveSpent = 0f;
		CoEditState();
		UpdateLocal();
		KeepGuestStroke();
		if ( Active )
		{
			_wasActive = true;
			if ( !_guest ) _items.Tick( Body );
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

		KeepObjectPaint();

		if ( _remotes.Count == 0 ) return;
		var network = Scene.GetSystem<PicassoAppearanceSystem>();
		for ( int i = 0; i < _remotes.Count; i++ ) ShowOn( _remotes[i], network );
	}

	void UpdateLocal()
	{
		var body = Body;
		if ( !body.IsValid() || body.Model is null ) return;

		// A guest paints the owner's body on canvases of its own (a preview, never saved)
		var path = (_guest ? GuestPrefix : "") + (body.Model.ResourcePath ?? "");
		if ( path != _loadedFor ) Load( path );

		// Saved before anything else, once no layer is being drawn again (saving one mid-way would finish it in this frame)
		if ( _unsaved && RealTime.Now - _changedAt >= SaveDelaySeconds && !Redrawing() ) Save();
		// Nothing paints while the page is closed: the layers let their pixels go (the pictures keep showing)
		if ( !Working && !_stroking ) SleepLayers();

		if ( _tryOn is not null && !_guest )
		{
			_overlay.Hide();
			_eyes.Hide();
			_tryOn.Body = body;
			if ( _tryOn.Unloaded ) _tryOn.Take( MaxRemoteLayers, _pictures );
			if ( _tryOn.Looks.Count == 0 )
			{
				_tryOn.Overlay.Hide();
				_tryOn.Eyes.Hide();
			}
			else ShowOn( _tryOn, null );
			return;
		}

		var painted = AnyPaint();
		if ( !Working && !painted )
		{
			_overlay.Hide();
			_eyes.Hide();
			return;
		}

		// Closed, only which layer the body shows is needed (no vertices); open, the whole mesh to bind and hit
		if ( Working ) _mesh.Use( body.Model );
		else _mesh.UseLayers( body.Model );
		_mesh.NewFrame( body );
		_shown = _overlay.Showing( body );
		if ( Working ) _ready = _mesh.Prepare( _shown ) && Masked();
		// Only the eyes take strokes while they are what you paint on: through the lids, whatever else is in front
		_mesh.HitOnly = EyesIsolated ? EyesTarget : "";

		// One layer drawn again a frame: the frame's share of script work is shared, not given to each
		var stepped = false;
		foreach ( var layer in _layers.Values )
		{
			// Open, every layer has its pixels to paint on (asleep, they are played again a share a frame)
			if ( Working ) layer.Wake();
			if ( layer.Busy && !stepped )
			{
				layer.Step( ReplayTexelsPerFrame );
				stepped = true;
			}
			layer.Upload();
		}
		var skin = Shown( _mesh.LayerShown( SkinTarget, _shown ) );
		// A body with no Head group shows one layer over all of it (PicassoPaintOverlay): the one you last painted, so a
		// stroke on its fur shows even when another of its materials (whiskers) comes first; never the eyes' own
		if ( PicassoPaintOverlay.HeadOf( body.Model ) == 0UL && LastLayer != "" && Painted( LastLayer ) is not null && _mesh.TargetOf( LastLayer ) != EyesTarget ) skin = Shown( PicassoBodyMesh.BaseOf( LastLayer ) );
		var face = Shown( _mesh.LayerShown( FaceTarget, _shown ) );
		_overlay.Show( body, skin is null ? "" : skin.Key, skin is null ? null : skin.Look, face is null ? "" : face.Key, face is null ? null : face.Look, true );
		var eyes = Painted( _mesh.LayerShown( EyesTarget, _shown ) );
		_eyes.Show( body, eyes is null ? null : eyes.Look );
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
			if ( remote.Looks.Count == 0 || !sight.OnScreen )
			{
				remote.Overlay.Hide();
				remote.Eyes.Hide();
			}
		}
		if ( remote.Looks.Count == 0 ) remote.Eyes.Hide();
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
			remote.EyesKey = remote.Known( mesh.LayerShown( EyesTarget, shown ) );
			remote.SkinLook = remote.LookOf( remote.SkinKey );
			remote.FaceLook = remote.LookOf( remote.FaceKey );
			remote.EyesLook = remote.LookOf( remote.EyesKey );
		}

		remote.StepMaps();
		remote.Overlay.Show( body, remote.SkinKey, remote.SkinLook, remote.FaceKey, remote.FaceLook, remote.FaceKey != "" );
		remote.Eyes.Show( body, remote.EyesLook );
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
		// A guest's preview goes once the owner's paint comes back (with the strokes it sent)
		if ( _guest && body == _guestBody ) _ownerPaint++;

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
	public bool HasPaint => _guest ? _ownHadPaint : AnyPaint();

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
		// Painting the eyes, nothing in front of them takes the stroke (the lids, a hat's brim, glasses)
		if ( EyesIsolated || _guest )
		{
			CoverNote = "";
			return body;
		}
		var item = OnSkin( _items.Hit( ray ) );
		var best = Nearer( body, item );
		// The game's garments that aren't cosmetics hide what is under them and take no paint (their bare skin takes the
		// body's); and a worn thing still being read would hide it too: nothing is painted through them
		var cover = _items.Cover( ray, Body );
		if ( cover is not null && cover.SkinTarget != "" )
		{
			best = Nearer( best, OnSkin( cover ) );
			cover = null;
		}
		if ( cover is not null && (best is null || cover.Distance < best.Distance) )
		{
			CoverNote = cover.Title + " is the game's clothing: Paint can't paint it";
			return null;
		}
		if ( _items.PendingAt < float.MaxValue && (best is null || _items.PendingAt < best.Distance) )
		{
			CoverNote = "Getting your clothes ready to paint";
			return null;
		}
		CoverNote = "";
		return best;
	}

	static PicassoPaintHit Nearer( PicassoPaintHit a, PicassoPaintHit b )
	{
		if ( b is null ) return a;
		if ( a is null ) return b;
		return b.Distance < a.Distance ? b : a;
	}

	// A hit on a garment's bare skin (SkinTarget set) as a hit on the body's layer that shows there (PicassoPaintOverlay
	// puts the body's skin and face layers on a garment's skin), its texture coordinate kept (a garment's skin has the
	// body's texture layout) and its part the body's at that texel, the part a dab may touch there (a garment's own groups
	// say nothing of the body: boxers' legs sit in their "Body" group, read as the chest); null while the body's layers
	// aren't ready or it shows none there. Any other hit comes back as it is
	PicassoPaintHit OnSkin( PicassoPaintHit hit )
	{
		if ( hit is null || hit.SkinTarget == "" ) return hit;
		var layer = _ready ? _mesh.LayerShown( hit.SkinTarget == FaceTarget ? FaceTarget : SkinTarget, _shown ) : "";
		if ( layer == "" ) return null;
		hit.Kind = PicassoPaintTarget.Body;
		// A garment's skin has the body's texture layout, mirrored side included
		hit.Layer = PicassoBodyMesh.IsMirror( hit.Layer ) ? layer + PicassoBodyMesh.MirrorSuffix : layer;
		var shown = Layer( hit.Layer );
		var part = shown is null ? -1 : shown.PartAt( Texel( hit.Uv.x ), Texel( hit.Uv.y ) );
		if ( part > PicassoPaintParts.None ) hit.Part = part;
		hit.Item = "";
		hit.Index = -1;
		hit.Title = "";
		hit.PartName = "";
		hit.Triangle = -1;
		return hit;
	}

	// A texture coordinate's texel on a body layer, wrapped round as the texture wraps
	static int Texel( float coordinate ) => Math.Clamp( (int)((coordinate - MathF.Floor( coordinate )) * PicassoPaintLayer.Size), 0, PicassoPaintLayer.Size - 1 );

	/// <summary>Why the last ray painted nothing although something was under it (clothing that takes no paint, clothes still being read); "" otherwise.</summary>
	public string CoverNote { get; private set; } = "";

	/// <summary>Whether the eyes are what you paint on (isolated): only they are hit, through the lids.</summary>
	public bool EyesIsolated => Isolated is not null && Isolated.Kind == PicassoPaintTarget.Body && Isolated.BodyPart == PicassoPaintParts.Eyes;

	/// <summary>Whether your body's eyes share one picture (the citizen's: what is painted on one shows on the other, mirrored).</summary>
	public bool EyesShared
	{
		get
		{
			var body = Body;
			return body.IsValid() && _eyes.SharedOn( body.Model );
		}
	}

	/// <summary>Whether the body as drawn has eyes to paint (an eye material, see <see cref="PicassoBodyMesh.IsEye"/>).</summary>
	public bool HasEyes
	{
		get
		{
			var body = Body;
			if ( !body.IsValid() || body.Model is null ) return false;
			foreach ( var material in body.Model.Materials )
				if ( PicassoBodyMesh.IsEye( PicassoBodyMesh.NameOf( material ) ) ) return true;
			return false;
		}
	}

	/// <summary>The eyes as a target (a body part listed on its own): both share one picture on the citizen, mirrored.</summary>
	public PicassoPaintTarget EyesPart()
	{
		var target = new PicassoPaintTarget();
		target.BodyPart = PicassoPaintParts.Eyes;
		target.Part = Title( Parts.Name( PicassoPaintParts.Eyes ) );
		return target;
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
		CoCursor( hit );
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

	/// <summary>The body, its eyes (when it has any), each cosmetic you wear and the weapon in your hands: what can be isolated.</summary>
	public List<PicassoPaintTarget> Targets()
	{
		var targets = new List<PicassoPaintTarget>();
		targets.Add( new PicassoPaintTarget() );
		if ( HasEyes ) targets.Add( EyesPart() );
		// A guest paints only the owner's body
		if ( _guest ) return targets;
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
		foreach ( var thing in _items.Objects )
		{
			if ( thing.Renderer is null || !thing.Renderer.IsValid() ) continue;
			var target = new PicassoPaintTarget();
			target.Kind = PicassoPaintTarget.Prop;
			target.Item = thing.Key;
			target.Title = thing.Title;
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
			// The eyes are listed on their own (see Targets), with no parts
			if ( target.BodyPart == PicassoPaintParts.Eyes ) return parts;
			for ( int part = 1; part < PicassoPaintParts.Eyes; part++ )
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
	/// The left button pressed at screen pixel <paramref name="screen"/>: a stroke (or, with a shape picked, a shape)
	/// starts there when what is under it may be painted (anything, or only the isolated target); a click (released
	/// without moving off) picks what is under it instead. While a curve waits to be bent, the press keeps it and holds
	/// nothing. True: the press is held (follow it with <see cref="StrokeTo"/> and <see cref="EndStroke"/>).
	/// </summary>
	public bool BeginStrokeAt( Vector2 screen )
	{
		if ( _bending )
		{
			CommitShape();
			return false;
		}
		_mouse = screen;
		_pressed = true;
		_pressAt = screen;
		_pressTime = RealTime.Now;
		_dragged = false;
		_pressHit = HitAt( screen );
		_mayPaint = _pressHit is not null && Allows( _pressHit );
		if ( !_mayPaint ) return true;
		if ( Brush.ShapeKind != "" ) BeginShape( _pressHit );
		else BeginStroke( _pressHit );
		return true;
	}

	/// <summary>Carries the press to screen pixel <paramref name="screen"/>, painting along the way every few pixels (a shape follows it).</summary>
	public void StrokeTo( Vector2 screen )
	{
		if ( !_pressed ) return;
		if ( (screen - _pressAt).Length > ClickPixels ) _dragged = true;
		if ( _shaping )
		{
			ShapeTo( screen );
			return;
		}

		var gap = (screen - _mouse).Length;
		if ( gap < SampleStepPixels ) return;
		var samples = Math.Min( MaxSamplesPerFrame, (int)(gap / SampleStepPixels) );
		var start = _mouse;
		var from = _mouse;
		for ( int i = 1; i <= samples; i++ )
		{
			var planned = Vector2.Lerp( start, screen, (float)i / samples );
			var at = planned;
			var hit = HitAt( at );
			if ( !_stroking )
			{
				if ( _mayPaint && hit is not null && Allows( hit ) && Brush.ShapeKind == "" ) BeginStroke( hit );
				from = planned;
				continue;
			}
			// A step too dear for what is left of the frame is shortened (a few times); what is left is painted next frame
			var cost = LiveCost( hit );
			for ( int tries = 0; tries < 4 && _liveSpent + cost > LiveTexelsPerFrame && (at - from).Length > 1f; tries++ )
			{
				at = Vector2.Lerp( from, at, 0.5f );
				hit = HitAt( at );
				cost = LiveCost( hit );
			}
			if ( _liveSpent > 0f && _liveSpent + cost > LiveTexelsPerFrame )
			{
				_mouse = from;
				return;
			}
			_liveSpent += cost;
			ContinueStroke( hit );
			from = at;
			if ( at != planned )
			{
				_mouse = at;
				return;
			}
		}
		_mouse = screen;
	}

	// Roughly how many texels carrying the stroke to hit would lay (0 when it lays nothing there)
	float LiveCost( PicassoPaintHit hit )
	{
		if ( !_stroking || hit is null ) return 0f;
		if ( hit.Kind != PicassoPaintTarget.Body ) return _items.Cost( hit, Brush );
		if ( hit.Layer != _strokeLayer || hit.Part != _strokePart ) return 0f;
		var u = PicassoItemPaintPoints.CoordinateOf( PicassoItemPaintPoints.Coordinate( hit.Uv.x ) );
		var v = PicassoItemPaintPoints.CoordinateOf( PicassoItemPaintPoints.Coordinate( hit.Uv.y ) );
		var r = PicassoItemPaintPoints.RadiusOf( PicassoItemPaintPoints.Radius( DabTexels( hit ) ) );
		return _run.Cost( u, v, r );
	}

	/// <summary>
	/// The button released: the stroke's step is kept (saved shortly after); a shape is kept (a curve then waits to be
	/// bent). A click picks what was under it as the target to paint (its dab taken back when it was something new); a
	/// click on nothing lets go of the isolation.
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
		if ( _shaping )
		{
			if ( click || !_shapeShown ) CancelShape();
			else if ( Brush.ShapeKind == PicassoPaintShapes.Curve ) _bending = true;
			else CommitShape();
		}
		else if ( picks && _stroking && !Brush.Tool.Fills ) CancelStroke();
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

	// Whether the layer you paint on takes paint; when not, why (shown as Refused)
	bool SheetTakesPaint()
	{
		var sheet = Sheets.Active;
		_refused = !sheet.Visible ? sheet.Name + " is hidden: show it to paint on it"
			: sheet.Locked ? sheet.Name + " is locked: unlock it to paint on it"
			: "";
		return _refused == "";
	}

	// Whether layer can be painted on now: not while its paint is drawn again (after opening, a load or an undo; finishing
	// that at once would be far too much for a frame), when Refused says so
	bool Paintable( PicassoPaintLayer layer )
	{
		layer.Wake();
		if ( layer.Drawing )
		{
			_refused = "Your paint is being drawn again: paint in a moment";
			return false;
		}
		layer.Painting();
		return true;
	}

	/// <summary>
	/// Starts a stroke where <paramref name="hit"/> is: its layer and part (or item part) are the stroke's from now on.
	/// The fill fills the part at once and ends there. False when the hit takes no paint (none, the eyes, a part not
	/// worked out yet, your layer hidden or locked: <see cref="Refused"/> says so).
	/// </summary>
	public bool BeginStroke( PicassoPaintHit hit )
	{
		FinishStep();
		_refused = "";
		var target = TargetOf( hit );
		if ( target is null ) return false;
		_stepLabel = Brush.Tool.Fills ? "Fill " + target.Label().ToLowerInvariant() : Brush.Tool.Title + " on " + target.Label().ToLowerInvariant();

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

		if ( !SheetTakesPaint() ) return false;
		var layer = MakeLayer( hit.Layer );
		if ( !layer.HasMask ) return false;

		if ( !Paintable( layer ) || !CoPart( hit.Part ) ) return false;
		LastTarget = target;
		LastLayer = hit.Layer;
		_bodyStep = StateOf( layer, target );

		// Recorded as it is laid, so it can be played again (and edited) later
		_bodyStroke = BodyStroke( Brush.Tool.Name, Brush.Colour(), _seeds.Next( 1, 1000000 ), hit.Part );
		_bodyPoints.Clear();
		var played = new PicassoPaintBrush();
		PicassoItemPaintPlayer.Dress( played, _bodyStroke, Tools );
		layer.Raster.BeginStroke( layer.Strokes.Count + 1, _bodyStroke.Opacity * Sheets.Active.Opacity, _bodyStroke.Finish );

		// A fill is too much to lay in one frame: kept now, it is laid a band of rows a frame (see PicassoItemPaintPlayer)
		if ( Brush.Tool.Fills )
		{
			Keep( layer, _bodyStroke, false );
			_bodyStroke = null;
			Push( _bodyStep, "" );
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

	// A body stroke as the brush paints it now, on the layer you paint on
	PicassoItemPaintStroke BodyStroke( string tool, Color colour, int seed, int part )
	{
		var stroke = new PicassoItemPaintStroke();
		stroke.Tool = tool;
		stroke.Colour = HexOf( colour.r, colour.g, colour.b );
		stroke.Softness = MathF.Round( Brush.Softness * 1000f ) / 1000f;
		stroke.Seed = seed;
		stroke.Part = part;
		stroke.Opacity = Math.Clamp( MathF.Round( Brush.Opacity * 100f ) / 100f, PicassoPaintBrush.MinOpacity, 1f );
		stroke.Finish = PicassoPaintFinishes.Canonical( Brush.Finish ?? "" );
		stroke.Layer = Sheets.ActiveId;
		return stroke;
	}

	// Keeps a stroke laid live on top of layer's canvas in its place: after the strokes of its paint layer and those under
	// it. Under other layers' strokes, the ids after it are renumbered and where it lies drawn again, so they cover it
	void Keep( PicassoPaintLayer layer, PicassoItemPaintStroke stroke, bool laid )
	{
		var strokes = new List<PicassoItemPaintStroke>();
		strokes.Add( stroke );
		KeepAll( layer, strokes, laid );
	}

	void KeepAll( PicassoPaintLayer layer, List<PicassoItemPaintStroke> strokes, bool laid )
	{
		// A guest's strokes go to the owner; its own canvas keeps them only as a preview
		if ( _guest ) SendStrokes( layer.Key, strokes );
		var count = layer.Strokes.Count;
		var at = Sheets.InsertAt( layer.Strokes, Sheets.ActiveId );
		if ( at >= count )
		{
			layer.Strokes.AddRange( strokes );
			// Not laid live (a fill, a guest's stroke): laid over the picture a share a frame, or with the rest when the
			// layer is being drawn again anyway
			if ( !laid )
			{
				if ( layer.Drawing ) layer.Rebuild();
				else layer.Append( count );
			}
			return;
		}
		var map = new int[count + strokes.Count + 2];
		for ( int id = 0; id < map.Length; id++ ) map[id] = id <= at ? id : id + strokes.Count;
		// The live stroke's dabs (numbered after every other) take its place
		if ( laid ) for ( int k = 0; k < strokes.Count; k++ ) map[count + 1 + k] = at + 1 + k;
		layer.Strokes.InsertRange( at, strokes );
		layer.Renumber( map );
		foreach ( var stroke in strokes )
		{
			var bounds = PicassoPaintStrokeEdit.Bounds( stroke, PicassoPaintLayer.Size );
			if ( bounds is not null ) layer.Rerender( bounds[0], bounds[1], bounds[2], bounds[3] );
		}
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
		CoCursor( hit );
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

	// Ends the step being painted (the brush lifted, or held still; a shape is kept as it is): it can be undone on its own
	void FinishStep()
	{
		if ( _shaping ) CommitShape();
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
			if ( _bodyStroke.Points != "" ) Keep( layer, _bodyStroke, true );
			else _bodyStep = null;
			// Only the eraser can take the last paint away; a look over every texel costs a large share of the frame
			if ( Brush.Tool.Erases ) layer.Recount();
		}
		_bodyStroke = null;
		if ( _bodyStep is not null ) Push( _bodyStep, "" );
		_bodyStep = null;
		Changed();
	}

	/// <summary>Ends the stroke without a release (the page closing, another tool picked); a shape is kept as it is.</summary>
	public void Lift()
	{
		_pressed = false;
		FinishStep();
	}

	void TakeFinished()
	{
		var step = _items.Finished;
		_items.Finished = null;
		if ( step is not null ) Push( step, "" );
	}

	// ---- Shapes (dragged from one corner to the other on the part they start on)

	// Starts a shape at hit: the canvas it is drawn on and its first corner
	void BeginShape( PicassoPaintHit hit )
	{
		FinishStep();
		_refused = "";
		var target = TargetOf( hit );
		if ( target is null ) return;
		if ( hit.Kind == PicassoPaintTarget.Body )
		{
			if ( !SheetTakesPaint() ) return;
			var layer = MakeLayer( hit.Layer );
			if ( !layer.HasMask ) return;
			if ( !Paintable( layer ) || !CoPart( hit.Part ) ) return;
			_shapeRaster = layer.Raster;
			_shapeLayer = hit.Layer;
			_shapePart = hit.Part;
			_shapeOnBody = true;
			_shapeRadius = DabTexels( hit );
			LastLayer = hit.Layer;
		}
		else
		{
			_shapeRaster = _items.BeginShape( hit, target );
			if ( _shapeRaster is null ) return;
			_shapeLayer = "";
			_shapePart = hit.Part;
			_shapeOnBody = false;
			_shapeRadius = Math.Clamp( Brush.Radius() * hit.UvPerInch * PicassoItemPaintPoints.Size, 0.5f, 32f );
		}
		LastTarget = target;
		_shapeTarget = target;
		_shaping = true;
		_bending = false;
		_shapeShown = false;
		_shapeSeed = _seeds.Next( 1, 1000000 );
		_shapeMouse = _pressAt;
		_au = Wrapped( hit.Uv.x );
		_av = Wrapped( hit.Uv.y );
		_bu = _au;
		_bv = _av;
		_cu = _au;
		_cv = _av;
		_stepLabel = PicassoPaintShapes.Title( Brush.ShapeKind ) + " on " + target.Label().ToLowerInvariant();
	}

	static float Wrapped( float value ) => value - MathF.Floor( value );

	// The dragged corner (or a curve's bend) follows the mouse while it stays on the shape's part
	void ShapeTo( Vector2 screen )
	{
		if ( (screen - _shapeMouse).Length < 2f ) return;
		_shapeMouse = screen;
		var hit = HitAt( screen );
		var target = TargetOf( hit );
		if ( target is null || !_shapeTarget.Same( target ) ) return;
		if ( _shapeOnBody && (hit.Layer != _shapeLayer || hit.Part != _shapePart) ) return;
		if ( !_shapeOnBody && hit.Part != _shapePart ) return;

		var u = Wrapped( hit.Uv.x );
		var v = Wrapped( hit.Uv.y );
		var kind = Brush.ShapeKind;
		if ( _bending )
		{
			_cu = u;
			_cv = v;
		}
		else
		{
			// Kept to the widest a shape is drawn, and even (square, or an eighth of a turn) while Shift is held
			var most = MostShapeTexels / _shapeRaster.Size;
			u = Math.Clamp( u, _au - most, _au + most );
			v = Math.Clamp( v, _av - most, _av + most );
			if ( Input.Keyboard.Down( "shift" ) )
			{
				var evenU = PicassoPaintShapes.Constrained( kind, _au, _av, u, v, 0 );
				var evenV = PicassoPaintShapes.Constrained( kind, _au, _av, u, v, 1 );
				u = evenU;
				v = evenV;
			}
			_bu = u;
			_bv = v;
			_cu = (_au + _bu) * 0.5f;
			_cv = (_av + _bv) * 0.5f;
		}
		DrawShape();
	}

	/// <summary>While a curve waits to be bent: its bend follows screen pixel <paramref name="screen"/>.</summary>
	public void BendTo( Vector2 screen )
	{
		if ( _bending ) ShapeTo( screen );
	}

	// The shape as strokes: filled (in the second colour when drawn with both) and outlined, as picked
	List<PicassoItemPaintStroke> ShapeStrokes()
	{
		var strokes = new List<PicassoItemPaintStroke>();
		var kind = Brush.ShapeKind;
		var mode = PicassoPaintShapes.Open( kind ) ? PicassoPaintBrush.OutlineMode : Brush.ShapeMode;
		if ( mode != PicassoPaintBrush.OutlineMode )
		{
			var points = PicassoPaintShapes.Points( kind, _au, _av, _bu, _bv, _cu, _cv, Brush.Sides, 1f );
			if ( points != "" ) strokes.Add( ShapeStroke( "shape", mode == PicassoPaintBrush.BothMode ? Brush.Second() : Brush.Colour(), points ) );
		}
		if ( mode != PicassoPaintBrush.FillMode )
		{
			var points = PicassoPaintShapes.Points( kind, _au, _av, _bu, _bv, _cu, _cv, Brush.Sides, _shapeRadius );
			if ( points != "" ) strokes.Add( ShapeStroke( "outline", Brush.Colour(), points ) );
		}
		return strokes;
	}

	PicassoItemPaintStroke ShapeStroke( string tool, Color colour, string points )
	{
		var stroke = _shapeOnBody ? BodyStroke( tool, colour, _shapeSeed, _shapePart ) : _items.Recorded( Brush, tool, colour, _shapeSeed );
		stroke.Points = points;
		return stroke;
	}

	// Draws the shape as it is now on its canvas, over what the last drawing kept
	void DrawShape()
	{
		_shapeRaster.PutBack();
		var strokes = ShapeStrokes();
		if ( strokes.Count == 0 )
		{
			_shapeShown = false;
			return;
		}
		var size = _shapeRaster.Size;
		var left = size;
		var top = size;
		var right = -1;
		var bottom = -1;
		foreach ( var stroke in strokes )
		{
			var at = PicassoPaintStrokeEdit.Bounds( stroke, size );
			if ( at is null ) continue;
			left = Math.Min( left, at[0] );
			top = Math.Min( top, at[1] );
			right = Math.Max( right, at[2] );
			bottom = Math.Max( bottom, at[3] );
		}
		_shapeRaster.Keep( left, top, right, bottom );
		LayShape( strokes );
		_shapeShown = true;
	}

	// Lays the shape's strokes on its canvas over everything, as play-back lays them (numbered after the canvas's strokes)
	void LayShape( List<PicassoItemPaintStroke> strokes )
	{
		var first = _shapeOnBody ? MakeLayer( _shapeLayer ).Strokes.Count + 1 : _items.StrokesBefore + 1;
		var opacity = _shapeOnBody ? Sheets.Active.Opacity : 1f;
		var part = _shapeOnBody ? 0 : 1;
		for ( int k = 0; k < strokes.Count; k++ )
			PicassoPaintShapeLay.Lay( _shapeRaster, strokes[k], first + k, part, opacity, Tools, _shapeRun, _shapeBrush );
	}

	// Keeps the shape drawn as one step
	void CommitShape()
	{
		if ( !_shaping ) return;
		_shaping = false;
		_bending = false;
		_shapeRaster.PutBack();
		var strokes = _shapeShown ? ShapeStrokes() : new List<PicassoItemPaintStroke>();
		if ( strokes.Count == 0 )
		{
			if ( !_shapeOnBody ) _items.Cancel();
			return;
		}
		if ( !_shapeOnBody )
		{
			LayShape( strokes );
			var step = _items.EndShape( strokes );
			if ( step is not null ) Push( step, "" );
			return;
		}
		var layer = MakeLayer( _shapeLayer );
		var before = StateOf( layer, _shapeTarget );
		LayShape( strokes );
		KeepAll( layer, strokes, true );
		Push( before, "" );
		Changed();
	}

	// Drops the shape being drawn (a click, or nothing dragged)
	void CancelShape()
	{
		if ( !_shaping ) return;
		_shaping = false;
		_bending = false;
		_shapeRaster.PutBack();
		if ( !_shapeOnBody ) _items.Cancel();
	}

	// ---- Undo and redo

	/// <summary>Undoes the last step (a stroke, a fill, a clear), whatever it was on; false when there is none.</summary>
	public bool Undo()
	{
		FinishStep();
		// A guest's steps are the owner's: only they undo them
		if ( _guest || _undo.Count == 0 ) return false;
		var step = _undo[_undo.Count - 1];
		_undo.RemoveAt( _undo.Count - 1 );
		var now = Now( step );
		HistoryVersion++;
		if ( !Restore( step ) ) return false;
		_redo.Add( now );
		return true;
	}

	/// <summary>Does again the last step undone; false when there is none (a new stroke drops them).</summary>
	public bool Redo()
	{
		FinishStep();
		if ( _guest || _redo.Count == 0 ) return false;
		var step = _redo[_redo.Count - 1];
		_redo.RemoveAt( _redo.Count - 1 );
		var now = Now( step );
		HistoryVersion++;
		if ( !Restore( step ) ) return false;
		_undo.Add( now );
		return true;
	}

	/// <summary>How many steps the History list shows: the ones done, then the ones undone (redo).</summary>
	public int HistoryCount => _undo.Count + _redo.Count;

	/// <summary>How many steps are done: the History list's steps before this one stand, the rest are undone.</summary>
	public int HistoryDone => _undo.Count;

	/// <summary>History step <paramref name="index"/>'s name, oldest first.</summary>
	public string HistoryLabel( int index )
	{
		var step = index < _undo.Count ? _undo[index] : _redo[_redo.Count - 1 - (index - _undo.Count)];
		return step.Label is null || step.Label == "" ? "Paint" : step.Label;
	}

	/// <summary>Undoes or redoes until <paramref name="done"/> steps are done (a click in the History list).</summary>
	public void HistoryTo( int done )
	{
		FinishStep();
		done = Math.Clamp( done, 0, HistoryCount );
		while ( _undo.Count > done && Undo() ) { }
		while ( _undo.Count < done && Redo() ) { }
	}

	// The step that brings step's target back to how it is now (with the layers list and every canvas it keeps)
	PicassoPaintUndo Now( PicassoPaintUndo step )
	{
		PicassoPaintUndo now;
		if ( step.Target.Kind != PicassoPaintTarget.Body ) now = _items.Snapshot( step.Target, step.Skin );
		else if ( step.Layer != "" ) now = StateOf( MakeLayer( step.Layer ), step.Target );
		else
		{
			now = new PicassoPaintUndo();
			now.Target = step.Target;
		}
		if ( step.Sheets is not null )
		{
			now.Sheets = Sheets.Snapshot();
			now.ActiveSheet = Sheets.ActiveId;
		}
		if ( step.Also is not null )
		{
			now.Also = new List<PicassoPaintUndo>();
			foreach ( var also in step.Also ) now.Also.Add( StateOf( MakeLayer( also.Layer ), also.Target ) );
		}
		now.Label = step.Label;
		return now;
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
		if ( step.Sheets is not null )
		{
			Sheets.Load( step.Sheets, step.ActiveSheet );
			SheetsVersion++;
		}
		if ( step.Layer != "" ) RestoreCanvas( step );
		if ( step.Also is not null )
			foreach ( var also in step.Also ) RestoreCanvas( also );
		// Which layers show and how opaque changes every canvas
		if ( step.Sheets is not null )
			foreach ( var layer in _layers.Values ) layer.Rebuild();
		Changed();
		return true;
	}

	void RestoreCanvas( PicassoPaintUndo step )
	{
		var layer = MakeLayer( step.Layer );
		layer.Base = step.Base;
		layer.BaseChannels = step.BaseChannels;
		layer.Strokes = new List<PicassoItemPaintStroke>( step.Strokes ?? new List<PicassoItemPaintStroke>() );
		layer.Rebuild();
	}

	// A new step, named label (or the step being painted's name): redo goes, and each target keeps its last
	// UndoPerTarget steps
	void Push( PicassoPaintUndo step, string label )
	{
		step.Label = label != "" ? label : _stepLabel;
		_undo.Add( step );
		_redo.Clear();
		HistoryVersion++;
		var key = step.Target.Key();
		var count = 0;
		for ( int i = _undo.Count - 1; i >= 0; i-- )
		{
			if ( _undo[i].Target.Key() != key ) continue;
			count++;
			if ( count > UndoPerTarget ) _undo.RemoveAt( i );
		}
	}

	// ---- Paint layers (the Layers list)

	/// <summary>
	/// The step that puts the layers list back as it is now (with every canvas's strokes when
	/// <paramref name="canvases"/>), named <paramref name="label"/>; not kept until <see cref="KeepStep"/> (a live
	/// change, such as dragging a layer's opacity, keeps it once done).
	/// </summary>
	public PicassoPaintUndo SheetStep( string label, bool canvases )
	{
		FinishStep();
		var step = new PicassoPaintUndo();
		step.Label = label;
		step.Sheets = Sheets.Snapshot();
		step.ActiveSheet = Sheets.ActiveId;
		if ( !canvases ) return step;
		step.Also = new List<PicassoPaintUndo>();
		foreach ( var layer in _layers.Values ) step.Also.Add( StateOf( layer, new PicassoPaintTarget() ) );
		return step;
	}

	// The layers list changed: shown again, saved soon; with pixels true every canvas is drawn again and sent
	void SheetsChanged( bool pixels )
	{
		SheetsVersion++;
		// A refusal about a layer (hidden, locked) no longer holds once the layers change
		_refused = "";
		if ( pixels )
		{
			foreach ( var layer in _layers.Values ) layer.Rebuild();
			Changed();
			return;
		}
		_unsaved = true;
		_changedAt = RealTime.Now;
	}

	/// <summary>New paint goes on layer <paramref name="id"/> from now on.</summary>
	public void PickSheet( int id )
	{
		if ( !Sheets.Has( id ) || Sheets.ActiveId == id ) return;
		FinishStep();
		Sheets.ActiveId = id;
		SheetsChanged( false );
	}

	/// <summary>A new empty layer over the one you paint on, painted on from now on; false when there are as many as can be.</summary>
	public bool AddSheet()
	{
		var step = SheetStep( "Add layer", false );
		if ( Sheets.Add() is null ) return false;
		Push( step, step.Label );
		SheetsChanged( false );
		return true;
	}

	/// <summary>A copy of layer <paramref name="id"/> and its paint over it; false when there are as many as can be.</summary>
	public bool DuplicateSheet( int id )
	{
		var step = SheetStep( "Duplicate layer", true );
		var source = Sheets.Of( id ).Id;
		var copy = Sheets.Duplicate( id );
		if ( copy is null ) return false;
		foreach ( var layer in _layers.Values )
		{
			var strokes = new List<PicassoItemPaintStroke>( layer.Strokes );
			foreach ( var stroke in layer.Strokes )
			{
				if ( Sheets.Of( stroke.Layer ).Id != source ) continue;
				var twin = stroke.Copy();
				twin.Layer = copy.Id;
				strokes.Add( twin );
			}
			layer.Strokes = Sheets.Sorted( strokes );
		}
		Push( step, step.Label );
		SheetsChanged( true );
		return true;
	}

	/// <summary>Deletes layer <paramref name="id"/> and its paint (never the last layer); false when it can't.</summary>
	public bool RemoveSheet( int id )
	{
		if ( Sheets.All.Count <= 1 || !Sheets.Has( id ) ) return false;
		var step = SheetStep( "Delete " + Sheets.Of( id ).Name, true );
		foreach ( var layer in _layers.Values ) layer.Strokes = Without( layer.Strokes, id );
		Sheets.Remove( id );
		Push( step, step.Label );
		SheetsChanged( true );
		return true;
	}

	// The strokes not on layer id (an unknown layer's count as the bottom one's)
	List<PicassoItemPaintStroke> Without( List<PicassoItemPaintStroke> strokes, int id )
	{
		var kept = new List<PicassoItemPaintStroke>( strokes.Count );
		foreach ( var stroke in strokes )
			if ( Sheets.Of( stroke.Layer ).Id != id ) kept.Add( stroke );
		return kept;
	}

	/// <summary>Moves layer <paramref name="id"/> to place <paramref name="to"/> in the list (0 at the bottom); its paint goes over or under the others'.</summary>
	public bool MoveSheet( int id, int to )
	{
		var step = SheetStep( "Move " + Sheets.Of( id ).Name, true );
		if ( !Sheets.Move( id, to ) ) return false;
		foreach ( var layer in _layers.Values ) layer.Strokes = Sheets.Sorted( layer.Strokes );
		Push( step, step.Label );
		SheetsChanged( true );
		return true;
	}

	/// <summary>Shows or hides layer <paramref name="id"/>'s paint (other players see what shows).</summary>
	public void ShowSheet( int id, bool visible )
	{
		var sheet = Sheets.Of( id );
		if ( sheet.Id != id || sheet.Visible == visible ) return;
		FinishStep();
		sheet.Visible = visible;
		SheetsChanged( true );
	}

	/// <summary>Locks layer <paramref name="id"/> against painting and stroke edits, or unlocks it.</summary>
	public void LockSheet( int id, bool locked )
	{
		var sheet = Sheets.Of( id );
		if ( sheet.Id != id || sheet.Locked == locked ) return;
		FinishStep();
		sheet.Locked = locked;
		SheetsChanged( false );
	}

	/// <summary>Layer <paramref name="id"/> as opaque as <paramref name="opacity"/> (0 to 1), drawn again (keep a <see cref="SheetStep"/> once done).</summary>
	public void SetSheetOpacity( int id, float opacity )
	{
		var sheet = Sheets.Of( id );
		opacity = Math.Clamp( MathF.Round( opacity * 100f ) / 100f, 0f, 1f );
		if ( sheet.Id != id || sheet.Opacity == opacity ) return;
		FinishStep();
		sheet.Opacity = opacity;
		SheetsChanged( true );
	}

	/// <summary>Renames layer <paramref name="id"/> (one step); an empty name changes nothing.</summary>
	public void RenameSheet( int id, string name )
	{
		var sheet = Sheets.Of( id );
		name = (name ?? "").Trim();
		if ( name.Length > PicassoPaintSheets.MostName ) name = name.Substring( 0, PicassoPaintSheets.MostName );
		if ( sheet.Id != id || name == "" || name == sheet.Name ) return;
		var step = SheetStep( "Rename layer", false );
		sheet.Name = name;
		Push( step, step.Label );
		SheetsChanged( false );
	}

	/// <summary>Whether layer <paramref name="id"/> can be merged into the one under it (both showing); "" when it can, else why.</summary>
	public string MergeBlocked( int id )
	{
		var below = Sheets.Below( id );
		if ( below is null ) return "It is the bottom layer";
		if ( !Sheets.Of( id ).Visible || !below.Visible ) return "Show both layers to merge them";
		if ( Sheets.Of( id ).Locked || below.Locked ) return "Unlock both layers to merge them";
		return "";
	}

	/// <summary>Merges layer <paramref name="id"/>'s paint into the layer under it, looking the same; false when it can't (<see cref="MergeBlocked"/>).</summary>
	public bool MergeDown( int id )
	{
		if ( MergeBlocked( id ) != "" ) return false;
		var below = Sheets.Below( id );
		var upper = Sheets.Of( id );
		var step = SheetStep( "Merge " + upper.Name + " down", true );
		// Laid at the lower layer's opacity from now on, so each stroke's own is scaled to look as it did
		var scale = below.Opacity <= 0f ? 1f : upper.Opacity / below.Opacity;
		foreach ( var layer in _layers.Values )
		{
			var strokes = new List<PicassoItemPaintStroke>( layer.Strokes.Count );
			foreach ( var stroke in layer.Strokes )
			{
				if ( Sheets.Of( stroke.Layer ).Id != id )
				{
					strokes.Add( stroke );
					continue;
				}
				var moved = stroke.Copy();
				moved.Layer = below.Id;
				moved.Opacity = Math.Clamp( stroke.Opacity * scale, 0f, 1f );
				strokes.Add( moved );
			}
			layer.Strokes = strokes;
		}
		Sheets.Remove( id );
		Sheets.ActiveId = below.Id;
		foreach ( var layer in _layers.Values ) layer.Strokes = Sheets.Sorted( layer.Strokes );
		Push( step, step.Label );
		SheetsChanged( true );
		return true;
	}

	/// <summary>How many strokes lie on layer <paramref name="id"/> across your body's canvases.</summary>
	public int StrokesOnSheet( int id )
	{
		var count = 0;
		foreach ( var layer in _layers.Values )
			foreach ( var stroke in layer.Strokes )
				if ( Sheets.Of( stroke.Layer ).Id == id ) count++;
		return count;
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
		// A guest's strokes are only a preview: clearing stays the owner's
		if ( _guest ) return false;
		var target = ClearTarget;
		if ( target is null ) return false;
		if ( target.Kind != PicassoPaintTarget.Body )
		{
			var step = _items.ClearPart( target );
			if ( step is null ) return false;
			Push( step, "Clear " + target.Label().ToLowerInvariant() );
			return true;
		}

		var key = target.Same( LastTarget ) && LastLayer != "" ? LastLayer : SkinLayerShown;
		if ( target.BodyPart == PicassoPaintParts.Face && FaceLayerShown != "" ) key = FaceLayerShown;
		if ( target.BodyPart == PicassoPaintParts.Eyes && EyesLayerShown != "" ) key = EyesLayerShown;
		// Both sides of a mirrored layer: the part is one part (an arm is the arms), whichever side was painted last
		key = PicassoBodyMesh.BaseOf( key );
		var layer = Layer( key );
		var mirror = Layer( key + PicassoBodyMesh.MirrorSuffix );
		if ( layer is null )
		{
			layer = mirror;
			mirror = null;
		}
		if ( layer is null ) return false;
		var before = StateOf( layer, target );
		if ( mirror is not null )
		{
			before.Also = new List<PicassoPaintUndo>();
			before.Also.Add( StateOf( mirror, target ) );
		}
		var cleared = layer.ClearPart( target.BodyPart );
		if ( mirror is not null && mirror.ClearPart( target.BodyPart ) ) cleared = true;
		if ( !cleared ) return false;
		Push( before, "Clear " + target.Label().ToLowerInvariant() );
		Changed();
		return true;
	}

	/// <summary>Whether <see cref="ClearTarget"/> has paint to clear.</summary>
	public bool CanClear
	{
		get
		{
			var target = ClearTarget;
			if ( _guest ) return false;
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
		if ( _stroking || _shaping ) return null;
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
		_refused = "";
		if ( pick is null || edit is null ) return null;
		PicassoPaintUndo undo;
		if ( pick.OnBody )
		{
			var layer = Layer( pick.Layer );
			if ( layer is null ) return null;
			var sheet = Sheets.Of( pick.Stroke.Layer );
			if ( sheet.Locked )
			{
				_refused = sheet.Name + " is locked: unlock it to change its strokes";
				return null;
			}
			undo = StateOf( layer, pick.Target );
			// An edit that moved a stroke past its paint layer's (to the front, a duplicate) is put back in layer order
			if ( Sheets.InOrder( edit.Strokes ) )
			{
				layer.Strokes = edit.Strokes;
				layer.Renumber( edit.Map );
				layer.Rerender( edit.Left, edit.Top, edit.Right, edit.Bottom );
			}
			else
			{
				layer.Strokes = Sheets.Sorted( edit.Strokes );
				layer.Rebuild();
			}
			Changed();
		}
		else
		{
			undo = _items.Edit( pick, edit );
			if ( undo is null ) return null;
		}
		undo.Label = edit.Label;
		if ( step ) Push( undo, edit.Label );
		return undo;
	}

	/// <summary>Keeps <paramref name="step"/> (from a preview's first <see cref="EditStroke"/>, or a <see cref="SheetStep"/>) as one undo step.</summary>
	public void KeepStep( PicassoPaintUndo step )
	{
		if ( step is not null ) Push( step, step.Label ?? "" );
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
		Push( step, "Clear paint on " + target.Title );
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
	/// pictures plus what editing needs, so this is about half of it and never smaller pictures. Null while a layer is
	/// drawn again (a fill, an undo, a load): the network asks again later and sends the finished pictures.
	/// </summary>
	public string ExportShown()
	{
		// Painting someone else's body: your own paint is sent again once you stop
		if ( _guest ) return null;
		foreach ( var layer in _layers.Values )
			if ( layer.Replaying ) return null;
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
		Sheets.Reset();
		SheetsVersion++;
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
		if ( _guest ) return false;
		var cleared = false;
		foreach ( var layer in _layers.Values )
		{
			if ( !layer.HasPaint ) continue;
			Push( StateOf( layer, new PicassoPaintTarget() ), "Clear body" );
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
		if ( _loadedFor is null || _loadedFor == "" || _loadedFor.StartsWith( GuestPrefix ) ) return;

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
		_guestStrokes.Clear();
		_guestNames.Clear();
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
		_eyes.Hide();
		Sheets.Reset();
		_shaping = false;
		_bending = false;
		SheetsVersion++;

		if ( path == "" || path.StartsWith( GuestPrefix ) ) return;
		var file = SavePath( path );
		if ( !FileSystem.Data.FileExists( file ) ) return;
		Read( FileSystem.Data.ReadAllText( file ), $"your saved paint ({file})" );
	}

	// The body's layers were replaced: its steps no longer fit them (the items' stay)
	void DropBodySteps()
	{
		for ( int i = _undo.Count - 1; i >= 0; i-- )
			if ( _undo[i].Target.Kind == PicassoPaintTarget.Body ) _undo.RemoveAt( i );
		for ( int i = _redo.Count - 1; i >= 0; i-- )
			if ( _redo[i].Target.Kind == PicassoPaintTarget.Body ) _redo.RemoveAt( i );
		HistoryVersion++;
	}

	// Paint saved before strokes were kept (its pictures) becomes each layer's base: nothing is lost, and new strokes
	// go over it
	void Apply( PicassoPaintSave record )
	{
		// Saves made before layers have none: one layer holds every stroke
		Sheets.Load( record.Sheets, record.ActiveSheet );
		SheetsVersion++;
		foreach ( var saved in record.Layers )
		{
			if ( saved is null || saved.Key is null || saved.Key == "" ) continue;
			var layer = MakeLayer( saved.Key );
			var good = saved.KeepsStrokes( record.Version )
				? layer.Load( saved.Base, saved.BaseChannels, Sheets.Sorted( saved.Strokes ), saved.Png, saved.Channels )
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
		if ( strokes )
		{
			record.Sheets = Sheets.Snapshot();
			record.ActiveSheet = Sheets.ActiveId;
		}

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

	// The layer shown on a skin target (its key from the mesh, "" for none) with its mirrored side on its material: null
	// when neither side is painted. A layer with only its mirrored side painted is made (empty) to carry it
	PicassoPaintLayer Shown( string key )
	{
		if ( key == "" ) return null;
		var mirror = Painted( key + PicassoBodyMesh.MirrorSuffix );
		var layer = mirror is null ? Painted( key ) : MakeLayer( key );
		if ( layer is not null ) layer.ShowMirror( mirror );
		return layer;
	}

	PicassoPaintLayer MakeLayer( string key )
	{
		if ( !_layers.ContainsKey( key ) )
		{
			var layer = new PicassoPaintLayer( key );
			layer.Sheets = Sheets;
			_layers[key] = layer;
		}
		return _layers[key];
	}

	// Draws the part mask of one shown layer (or its mirrored side), a share a frame, once its pieces are bound; true when
	// every shown layer has one
	bool Masked()
	{
		foreach ( var piece in _mesh.Pieces )
		{
			if ( piece.Layer == "" || !piece.ShownBy( _shown ) ) continue;
			if ( !HasMask( piece.Layer ) ) return false;
			if ( piece.Mirrored && !HasMask( piece.Layer + PicassoBodyMesh.MirrorSuffix ) ) return false;
		}
		return true;
	}

	// Whether layer key has its part mask; else draws a share of it (false, also on the frame it is finished)
	bool HasMask( string key )
	{
		var layer = MakeLayer( key );
		if ( layer.HasMask ) return true;
		if ( !_mesh.LayerReady( key ) ) return false;

		if ( _maskLayer != key || _maskPicture is null )
		{
			DropMask();
			_maskPicture = new Bitmap( PicassoPaintLayer.Size, PicassoPaintLayer.Size );
			_maskPicture.Clear( Color.Transparent );
			_maskLayer = key;
		}
		if ( !_mesh.DrawParts( key, _maskPicture ) ) return false;
		layer.SetMask( _maskPicture );
		DropMask();
		return false;
	}

	void DropMask()
	{
		if ( _maskPicture is not null ) _maskPicture.Dispose();
		_maskPicture = null;
		_maskLayer = "";
	}

	float DabTexels( PicassoPaintHit hit ) => Math.Clamp( Brush.Radius() * hit.UvPerInch * PicassoPaintLayer.Size, MinDabTexels, MaxDabTexels );
}
