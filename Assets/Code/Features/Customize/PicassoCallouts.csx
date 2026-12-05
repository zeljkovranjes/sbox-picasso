/// <summary>
/// Customize's callouts over your character: each body part labelled with an anchor, a leader line and a tag in the
/// hairline style. Built to fit any player model:
/// - anchors sit on the model's own attachments or bones, found by name once per model (see
///   <see cref="PicassoCalloutParts"/>); a part the model lacks shows no callout;
/// - a callout whose anchor is round the far side of the body from the camera (further away than the spine at its
///   height) hides; a paired part anchors on the side the camera can see;
/// - tags stand in two columns just outside the body's outline on screen (its bounds, projected), each on the side
///   of the spine its anchor is on, stacked by their anchors' heights so none overlap
///   (<see cref="PicassoCalloutStack"/>), and kept clear of the screen's edges.
/// Everything is projected through the camera every frame, so orbiting moves the callouts with the body. The mouse
/// passes through them to the camera.
/// </summary>
public sealed class PicassoCallouts : Sandbox.UI.Panel
{
	const string StyleSheetPath = "/Code/Features/Customize/PicassoCallouts.scss";
	// The height the parts' anchor offsets are measured at: the citizen's, in inches
	const float MeasuredHeight = 72f;
	// How far the body's outline reaches past its bones (a limb's half thickness, clothes included), in inches at that height
	const float OutlinePad = 5f;

	Scene _scene;
	PicassoCalloutSettings _settings;
	PicassoCalloutStack _stack = new PicassoCalloutStack();
	List<PicassoCalloutPart> _parts;
	List<PicassoCallout> _callouts = new List<PicassoCallout>();
	// "rotate( Ndeg )" for every whole degree, made once: whole numbers read the same in every culture
	string[] _rotations = new string[360];

	// What the current model has for each part, found once per model: the point's name ("" for none), and whether
	// it is an attachment rather than a bone. [i] is the part's own side, [i + count] its mirror.
	// Scripts can't compare engine objects with ==, so the model is known by its path
	string _resolvedFor = "";
	float _modelScale = 1f;
	string[] _points;
	bool[] _onAttachment;

	// The spine's ends, for the middle line labels pick their side by: "" when the model has none
	string _pelvis = "";
	bool _pelvisOnAttachment;
	string _head = "";
	bool _headOnAttachment;
	// The bone each point name is read from, found once per model: a bone's own index, an attachment's bone (the one
	// carrying it), -1 for none. Points are read through the look's posed bones, so they sit where the body is drawn
	Dictionary<string, int> _carriers = new Dictionary<string, int>();

	// Each part's label column right now: starts on the part's own, and moves to whichever side of the body its
	// anchor is on, so leader lines don't cross the body
	int[] _columns;

	// This frame's layout, reused every frame
	Vector2[] _anchors;
	Vector3[] _worlds;
	int[] _slots;
	bool[] _shown;
	int[] _order;
	float[] _centres;
	float[] _tops;
	// Each part's tracker half size on screen (UI units) this frame
	float[] _trackers;
	// A part asked for by name before the layout knew where it was (the 3D context menu opens Customize on it)
	string _pendingPart = "";

	// The open part: its index (-1 for none) and its panel. Opening one flies the camera to it; closing flies back.
	PicassoCalloutParts _partList;
	PicassoPartOptions _options;
	PicassoLookSystem _looks;
	// Flies the camera to a part
	System.Action<PicassoCalloutFocus> _focusCamera;
	System.Action _unfocusCamera;
	int _focused = -1;
	PicassoPartPanel _panel;
	// The open part's body dials as handles on the body (with its panel)
	PicassoBodyHandles _handles;
	// A sculpting part (the Face) opens this instead: the face itself to shape, and a drawn head beside it
	PicassoFaceSculpt _sculpt;
	// This panel's top left on screen (screen pixels): projected points are made relative to it (Customize's stands in
	// its workspace's stage, below the bar)
	Vector2 _origin;
	PicassoFaceHandles _faceHandles = new PicassoFaceHandles();
	System.Action<bool> _hideCosmetics;
	// Picking instead of opening (the Dresser's shelves): told the clicked part's index; null opens the part
	System.Action<int> _picked;
	string _focusPoint = "";
	bool _focusOnAttachment;
	PicassoPaintParts _paintParts = new PicassoPaintParts();

	// The face's features are measured from this attachment: a model without it has its face shaped in the panel
	const string FaceOrigin = "eyes";

	/// <param name="parts">The parts to show (the Dresser adds its accessories).</param>
	/// <param name="picked">Told the clicked part's index instead of opening it (the Dresser); null to open parts.</param>
	/// <param name="focusCamera">Flies the camera to look at a part.</param>
	/// <param name="unfocusCamera">Flies the camera back to where it was.</param>
	/// <param name="hideCosmetics">Hides your clothing and accessories from the menu's view (true) or shows them.</param>
	public PicassoCallouts( Scene scene, PicassoCalloutSettings settings, PicassoLookSystem looks, PicassoCalloutParts parts,
		System.Action<int> picked, System.Action<PicassoCalloutFocus> focusCamera, System.Action unfocusCamera, System.Action<bool> hideCosmetics )
	{
		_scene = scene;
		_settings = settings;
		_looks = looks;
		_picked = picked;
		_focusCamera = focusCamera;
		_unfocusCamera = unfocusCamera;
		_hideCosmetics = hideCosmetics;
		StyleSheet.Load( StyleSheetPath );
		AddClass( "picasso-callouts" );

		for ( int i = 0; i < _rotations.Length; i++ ) _rotations[i] = $"rotate( {i}deg )";

		_partList = parts;
		_options = new PicassoPartOptions( _partList );
		_parts = _partList.All;
		for ( int i = 0; i < _parts.Count; i++ )
		{
			var part = _parts[i];
			var kind = _picked is not null ? "shelf" : part.Sculpts ? "face" : "body";
			var callout = AddChild( new PicassoCallout( part, i + 1, kind ) );
			int index = i;
			System.Action open = () => OpenPart( index );
			System.Action pick = () => _picked( index );
			callout.Clicked = _picked is not null ? pick : open;
			_callouts.Add( callout );
		}

		var count = _parts.Count;
		_points = new string[count * 2];
		_onAttachment = new bool[count * 2];
		_anchors = new Vector2[count];
		_worlds = new Vector3[count];
		_slots = new int[count];
		_columns = new int[count];
		for ( int i = 0; i < count; i++ ) _columns[i] = _parts[i].Column;
		_shown = new bool[count];
		_order = new int[count];
		_centres = new float[count];
		_tops = new float[count];
		_trackers = new float[count];

		// A colour picker or list opened from the open part stands clear of it
		System.Func<Rect> keepClear = OpenPartOnScreen;
		PicassoKeepClear.Set( this, keepClear );
	}

	public override void OnDeleted()
	{
		base.OnDeleted();
		PicassoKeepClear.Clear( this );
	}

	// The open part on screen (screen pixels): its bones (both sides of a pair) and its centre, each grown by the
	// part's own half size (the tracker's). Empty when no part is open.
	Rect OpenPartOnScreen()
	{
		var none = new Rect( 0f, 0f, 0f, 0f );
		var camera = _scene.Camera;
		var body = _scene.GetSystem<PicassoCharacterWatch>().Body;
		if ( _focused < 0 || !camera.IsValid() || !body.IsValid() || body.SceneModel is null ) return none;

		var part = _parts[_focused];
		var pad = part.FocusDistance * 0.16f * _modelScale;
		var wanted = PaintPartOf( part.Name );
		System.Func<string, bool> takes = bone => TakesBone( wanted, bone );
		var rect = wanted != PicassoPaintParts.None ? PicassoScreenBounds.OfBones( camera, body, takes, pad ) : none;

		var centre = PartCentre( body, _focused );
		if ( Vector3.Dot( camera.WorldRotation.Forward, centre - camera.WorldPosition ) <= 0f ) return rect;
		var at = camera.PointToScreenPixels( centre );
		var reach = (camera.PointToScreenPixels( centre + camera.WorldRotation.Up * pad ) - at).Length;
		if ( rect.Width <= 0f ) return new Rect( at.x - reach, at.y - reach, reach * 2f, reach * 2f );
		var left = MathF.Min( rect.Left, at.x - reach );
		var top = MathF.Min( rect.Top, at.y - reach );
		var right = MathF.Max( rect.Right, at.x + reach );
		var bottom = MathF.Max( rect.Bottom, at.y + reach );
		return new Rect( left, top, right - left, bottom - top );
	}

	// Which of the paint's body parts a callout part is (its bones are found by name); none for the accessories
	int PaintPartOf( string name )
	{
		switch ( name )
		{
			case "Head": return PicassoPaintParts.Face;
			case "Face": return PicassoPaintParts.Face;
			case "Eyes": return PicassoPaintParts.Face;
			case "Torso": return PicassoPaintParts.Chest;
			case "Arms": return PicassoPaintParts.Arms;
			case "Hands": return PicassoPaintParts.Hands;
			case "Legs": return PicassoPaintParts.Legs;
			case "Feet": return PicassoPaintParts.Feet;
		}
		return PicassoPaintParts.None;
	}

	// Whether a bone is in the part. The chest is what no other part names, so only its trunk's own bones count
	// (not the root at the feet, nor helpers)
	bool TakesBone( int part, string bone )
	{
		if ( _paintParts.FromBone( bone ) != part ) return false;
		if ( part != PicassoPaintParts.Chest ) return true;
		var name = bone.ToLowerInvariant();
		return name.Contains( "spine" ) || name.Contains( "pelvis" ) || name.Contains( "neck" ) || name.Contains( "clavicle" ) || name.Contains( "chest" );
	}

	/// <summary>
	/// Room kept free above the screen's bottom edge on top of the settings' margin, in this panel's units: a page's
	/// own bar there (the Dresser's worn bar and gizmo keys).
	/// </summary>
	public float BottomClear { get; set; }

	/// <summary>Whether a part is open.</summary>
	public bool HasOpenPart => _focused >= 0;

	/// <summary>Where part <paramref name="index"/>'s badge is on screen, in screen pixels.</summary>
	public Rect TagRect( int index ) => _callouts[index].TagRect;

	/// <summary>
	/// The open part's panel, cycler or drawn head, or null: the mouse over it is its own, not the camera's. (Your
	/// character's face, when shaping it, still turns and zooms the camera with the middle mouse and the wheel.)
	/// </summary>
	public Sandbox.UI.Panel OpenPanel => _sculpt is not null ? _sculpt.Sketch : _panel;

	/// <summary>Whether a handle on the body is being dragged (the camera leaves the mouse alone).</summary>
	public bool Dragging => _handles is not null && _handles.IsValid() && _handles.Dragging;

	/// <summary>
	/// While a part is open, how far right of the screen's middle (screen pixels; negative is left) the part should
	/// sit, so the part and its panel stand together in the middle.
	/// </summary>
	public float FocusShift { get; private set; }

	// Opens a part: its panel beside it and its dials' handles on the body (for a sculpting part, the face to shape and
	// its drawing), the other callouts away, the camera flying to it. Not "Focus": a script method overloading the
	// engine's Panel.Focus breaks the reload.
	void OpenPart( int index )
	{
		var body = _scene.GetSystem<PicassoCharacterWatch>().Body;
		// A part this model gives nothing to adjust doesn't open, however it is asked for (a click, the 3D menu)
		if ( !body.IsValid() || HasOpenPart || _callouts[index].IsInert ) return;

		var part = _parts[index];
		_focused = index;
		_callouts[index].AddClass( "focused" );

		var shot = new PicassoCalloutFocus();
		shot.Target = _worlds[index];
		shot.Distance = part.FocusDistance * _modelScale;
		shot.Yaw = float.NaN;
		shot.Pitch = _settings.FocusPitch;

		var faceHandles = part.Sculpts && body.GetAttachment( FaceOrigin ).HasValue ? _faceHandles.For( body.Morphs.Names ) : null;
		if ( faceHandles is not null && _faceHandles.AnyMoves( faceHandles ) )
		{
			_sculpt = AddChild( new PicassoFaceSculpt( part, faceHandles, _looks, _settings.FaceReach, _hideCosmetics ) );
			LookStraightAt( part, body, shot );
		}
		else
		{
			_panel = AddChild( new PicassoPartPanel( part, _options, _looks, body, _partList ) );
			System.Action close = ClosePart;
			_panel.Closed = close;
			var rig = _looks.RigOf( body.Model );
			if ( _panel.Dials.Count > 0 && rig is not null ) _handles = AddChild( new PicassoBodyHandles( _looks, _panel.Dials, rig ) );
			if ( part.LooksStraight ) LookStraightAt( part, body, shot );
			else if ( part.FrontOnly )
			{
				// The camera looks back along the part's front, a little round to one side
				var front = FrontOf( body, body.WorldRotation, _slots[index] );
				shot.Yaw = MathF.Atan2( -front.y, -front.x ) * 180f / MathF.PI + _settings.FocusYaw;
			}
		}

		// A part the morpher grew (or shrank) is framed as big as it is now
		shot.Distance *= PartSize( body, index );
		_focusCamera( shot );
	}

	// How big the part is against its model's own (its bone's posed size; a part on an attachment takes the head's):
	// the morpher's growth of it and of everything above it
	float PartSize( SkinnedModelRenderer body, int index )
	{
		var slot = _slots[index];
		var bone = _onAttachment[slot] ? (_headOnAttachment ? "" : _head) : _points[slot];
		if ( bone == "" || body.SceneModel is null ) return 1f;
		var carrier = CarrierOf( body, bone );
		if ( carrier < 0 ) return 1f;
		var size = _looks.BonePosed( body, carrier ).Scale;
		var own = body.WorldScale.x > 0.0001f ? body.WorldScale.x : 1f;
		return Math.Clamp( MathF.Max( size.x, MathF.Max( size.y, size.z ) ) / own, 0.5f, 3f );
	}

	// Aims the shot straight at the open part (the Head and Face: the eyes; a pair: between its two sides), square on,
	// looking down by the part's own angle (the feet from above)
	void LookStraightAt( PicassoCalloutPart part, SkinnedModelRenderer body, PicassoCalloutFocus shot )
	{
		var bones = new HashSet<string>();
		for ( int b = 0; b < body.Model.BoneCount; b++ ) bones.Add( body.Model.GetBoneName( b ) );
		_focusPoint = Find( body, part.FocusPoints, bones );
		_focusOnAttachment = OnAttachment( body, _focusPoint );
		shot.Target = PartCentre( body, _focused );

		var front = _focusOnAttachment ? body.GetAttachment( _focusPoint ).Value.Rotation.Forward : body.WorldRotation.Forward;
		shot.Yaw = MathF.Atan2( -front.y, -front.x ) * 180f / MathF.PI;
		shot.Pitch = part.FocusDown;
	}

	// The middle of the open part: its focus point, or for a pair (both hands, both feet) halfway between its two sides,
	// or its anchor
	Vector3 PartCentre( SkinnedModelRenderer body, int index )
	{
		if ( _focusPoint != "" ) return PointOf( body, _focusPoint, _focusOnAttachment );

		var part = _parts[index];
		var mirror = index + _parts.Count;
		if ( _points[index] != "" && _points[mirror] != "" )
			return (AnchorAt( body, part, body.WorldRotation, index ) + AnchorAt( body, part, body.WorldRotation, mirror )) * 0.5f;
		return _worlds[index];
	}

	/// <summary>Opens a part by its name ("Head", "Torso" …) as soon as it is on screen.</summary>
	public void OpenPartNamed( string name )
	{
		if ( HasOpenPart ) ClosePart();
		_pendingPart = name ?? "";
	}

	/// <summary>Closes the open part: its panel goes, the callouts come back, the camera flies back.</summary>
	public void ClosePart()
	{
		if ( !HasOpenPart ) return;

		_callouts[_focused].RemoveClass( "focused" );
		_focused = -1;
		if ( _panel is not null && _panel.IsValid() ) _panel.Delete( true );
		_panel = null;
		if ( _handles is not null && _handles.IsValid() ) _handles.Delete( true );
		_handles = null;
		// Takes the clothing it hid with it
		if ( _sculpt is not null && _sculpt.IsValid() ) _sculpt.Delete( true );
		_sculpt = null;
		_focusPoint = "";
		FocusShift = 0f;
		_unfocusCamera();
	}

	public override void Tick()
	{
		base.Tick();
		// Another overlay (a colour picker, a context menu) is open: the labels step back
		SetClass( "dimmed", PicassoLayer.AnyOpen( PicassoLayer.Host( this ) ) );

		var camera = _scene.Camera;
		var body = _scene.GetSystem<PicassoCharacterWatch>().Body;

		var ready = camera.IsValid() && body.IsValid() && body.Model is not null && body.SceneModel is not null;
		SetClass( "hidden", !ready );
		if ( !ready ) return;

		if ( _resolvedFor != (body.Model.ResourcePath ?? "") ) Resolve( body );

		var scale = ScaleFromScreen;
		var origin = Box.Rect.Position;
		_origin = origin;
		var facing = body.WorldRotation;
		var count = _parts.Count;

		// The body's outline on screen: its bones, projected, padded by a limb's thickness each side (its bounds when it
		// has no posed bones: a bind-pose box turned with the body reaches well past one side and short of the other)
		var bounds = body.Bounds;
		var left = float.MaxValue;
		var right = float.MinValue;
		var model = body.SceneModel;
		var bones = body.Model.BoneCount;
		if ( model is not null && bones > 0 )
		{
			var pad = camera.WorldRotation.Right * (OutlinePad * _modelScale);
			for ( int b = 0; b < bones; b++ )
			{
				var at = _looks.BonePosed( body, b ).Position;
				var x = camera.PointToScreenPixels( at ).x;
				var reach = MathF.Abs( camera.PointToScreenPixels( at + pad ).x - x );
				left = MathF.Min( left, (x - reach - origin.x) * scale );
				right = MathF.Max( right, (x + reach - origin.x) * scale );
			}
		}
		else
		{
			for ( int c = 0; c < 8; c++ )
			{
				var corner = new Vector3( (c & 1) == 0 ? bounds.Mins.x : bounds.Maxs.x, (c & 2) == 0 ? bounds.Mins.y : bounds.Maxs.y, (c & 4) == 0 ? bounds.Mins.z : bounds.Maxs.z );
				var x = (camera.PointToScreenPixels( corner ).x - origin.x) * scale;
				left = MathF.Min( left, x );
				right = MathF.Max( right, x );
			}
		}

		// The spine, from the pelvis to the head: the character's own middle line, however it stands or leans
		var feet = body.WorldPosition;
		var pelvis = _pelvis != "" ? PointOf( body, _pelvis, _pelvisOnAttachment ) : feet + Vector3.Up * (bounds.Size.z * 0.5f);
		var head = _head != "" ? PointOf( body, _head, _headOnAttachment ) : feet + Vector3.Up * bounds.Size.z;
		var margin = _settings.SideSwitchMargin;
		// Sides are read along the camera's right, not off the screen: with a part open the camera stands to one side by
		// its panel's width (FocusShift), which moves points nearer the camera further across the screen than the spine
		// behind them, so a hand in front of the body crossed the spine whenever its panel changed sides, and the panel
		// and camera swapped sides every few frames at some angles. Along the camera's right that shift changes nothing.
		var across = camera.WorldRotation.Right;

		for ( int i = 0; i < count; i++ )
		{
			var part = _parts[i];
			_shown[i] = false;
			if ( _points[i] == "" ) continue;

			// The anchor: on the part's own side, or its mirror. One the camera can see beats one it can't; of two it
			// can see, the one facing the label's column wins.
			var slot = i;
			var world = AnchorAt( body, part, facing, i );
			var visible = Visible( camera, world, SpineAt( pelvis, head, world.z ) )
				&& (!part.FrontOnly || FacesCamera( camera, world, FrontOf( body, facing, i ) ));
			var anchor = camera.PointToScreenPixels( world );
			if ( _points[i + count] != "" )
			{
				var mirrorWorld = AnchorAt( body, part, facing, i + count );
				var mirror = camera.PointToScreenPixels( mirrorWorld );
				var mirrorFaces = _columns[i] > 0 ? Vector3.Dot( across, mirrorWorld - world ) > 0f : Vector3.Dot( across, mirrorWorld - world ) < 0f;
				if ( Visible( camera, mirrorWorld, SpineAt( pelvis, head, mirrorWorld.z ) ) && (mirrorFaces || !visible) )
				{
					slot = i + count;
					world = mirrorWorld;
					anchor = mirror;
					visible = true;
				}
			}

			// The open part stays, whatever the camera does on its way there
			if ( i == _focused ) visible = Vector3.Dot( camera.WorldRotation.Forward, world - camera.WorldPosition ) > 0f;

			_worlds[i] = world;
			_slots[i] = slot;
			_shown[i] = visible;
			if ( !visible ) continue;
			_anchors[i] = (anchor - origin) * scale;
			// The tracker frames the part: its size, projected at its distance
			var reach = _parts[i].FocusDistance * 0.16f * _modelScale;
			_trackers[i] = MathF.Max( 14f, (camera.PointToScreenPixels( world + camera.WorldRotation.Up * reach ) - anchor).Length * scale );

			// The label goes on whichever side of the spine (at the anchor's own height) the anchor is, so its leader
			// runs away from the body, not across it: a face turned right labels on the right. The margin keeps one
			// right on the line from flicking between sides. How far across is measured in this panel's units at the
			// spine's distance from the camera.
			if ( part.KeepsColumn ) continue;
			var spine = SpineAt( pelvis, head, world.z );
			var spineAt = camera.PointToScreenPixels( spine ).x;
			var unit = MathF.Abs( camera.PointToScreenPixels( spine + across ).x - spineAt ) * scale;
			var side = Vector3.Dot( across, world - spine ) * unit;
			if ( _columns[i] > 0 && side < -margin ) _columns[i] = -1;
			else if ( _columns[i] < 0 && side > margin ) _columns[i] = 1;
		}

		var width = Box.Rect.Width * scale;
		var height = Box.Rect.Height * scale;

		if ( _sculpt is not null )
		{
			// A sculpting part: no callouts at all, its features on the face and the drawn head beside it
			for ( int i = 0; i < count; i++ ) _shown[i] = false;
			PlaceSculpt( camera, body, scale );
		}
		else if ( HasOpenPart )
		{
			// Only the open part: its leader runs to its panel; its dials' handles on the body
			for ( int i = 0; i < count; i++ )
				if ( i != _focused ) _shown[i] = false;
			if ( _shown[_focused] ) PlacePanel( width, height );
			// The handles stand on the side away from the panel (it is on the label's side)
			if ( _handles is not null ) _handles.Place( camera, body, origin, scale, -_columns[_focused] );
		}
		else
		{
			LayOut( -1, left - _settings.ColumnGap, width, height );
			LayOut( 1, right + _settings.ColumnGap, width, height );
		}

		for ( int i = 0; i < count; i++ ) _callouts[i].Show( _shown[i] );

		// A part asked for by name opens once the layout has placed it
		if ( _pendingPart != "" && !HasOpenPart )
		{
			for ( int i = 0; i < count; i++ )
			{
				if ( _parts[i].Name != _pendingPart || !_shown[i] ) continue;
				_pendingPart = "";
				// In picker mode (the Dresser) a label opens its owner's picker, never Customize's part
				if ( _picked is not null ) _picked( i );
				else OpenPart( i );
				break;
			}
		}
	}

	// The face's features at their places on the face (measured from the eyes, turned with the head), projected, each
	// moved by its pull; the zone you take hold of spread over them; and your character moved into the space right of
	// the drawn head
	void PlaceSculpt( CameraComponent camera, SkinnedModelRenderer body, float scale )
	{
		var eyes = body.GetAttachment( FaceOrigin );
		if ( !eyes.HasValue ) return;

		var origin = eyes.Value.Position;
		var turn = eyes.Value.Rotation;
		var size = _modelScale;
		var middle = camera.PointToScreenPixels( origin );
		var left = (camera.PointToScreenPixels( origin + turn.Left * size ) - middle) * scale;
		var up = (camera.PointToScreenPixels( origin + turn.Up * size ) - middle) * scale;
		_sculpt.Axes( left, up, Vector3.Dot( turn.Forward, camera.WorldPosition - origin ) < 0f );

		for ( int i = 0; i < _sculpt.Count; i++ )
		{
			var handle = _sculpt.Handle( i );
			var across = handle.Side == "R" ? -handle.Across : handle.Across;
			var world = origin + turn.Up * (handle.Up * size) + turn.Forward * (handle.Forward * size) + turn.Left * (across * size);
			_sculpt.Place( i, (camera.PointToScreenPixels( world ) - _origin) * scale );
		}
		_sculpt.Fit( left.Length * _settings.FaceMargin );

		// Half the drawn head's right edge: the middle of the space between it and the screen's right edge
		FocusShift = _sculpt.Sketch.Box.Rect.Right * 0.5f;
	}

	// The open part's panel beside it, on screen, with the leader from the anchor to the panel's near edge; and the
	// shift that brings the part and panel together into the middle of the screen
	void PlacePanel( float width, float height )
	{
		var anchor = _anchors[_focused];
		var size = _panel.Box.Rect.Size * ScaleFromScreen;
		var tail = _settings.TailLength;

		// On the side its label stood, away from the body
		var onLeft = _columns[_focused] < 0;
		var wanted = onLeft ? anchor.x - _settings.FocusGap - size.x : anchor.x + _settings.FocusGap;
		var left = MathF.Max( _settings.LeftMargin, MathF.Min( wanted, width - _settings.RightMargin - size.x ) );
		var top = MathF.Max( _settings.TopMargin, MathF.Min( anchor.y - size.y * 0.3f, height - (_settings.BottomMargin + BottomClear) - size.y ) );
		var elbowY = MathF.Max( top + 24f, MathF.Min( anchor.y, top + size.y - 24f ) );

		_panel.Style.Left = Sandbox.UI.Length.Pixels( left );
		_panel.Style.Top = Sandbox.UI.Length.Pixels( top );
		// Its side tools stand on its far side, away from the body: the leader keeps its near side
		if ( _panel.SideTools is not null ) _panel.SideTools.Prefer = onLeft ? "left" : "right";
		// The leader's tail runs to the panel's near edge (the callout measures it from its hidden label's width)
		var elbow = new Vector2( onLeft ? left + size.x + tail : left - tail, elbowY );
		var corner = new Vector2( onLeft ? left + size.x - _callouts[_focused].TagSize.x : left, top );
		_callouts[_focused].Place( anchor, elbow, corner, _settings.LineThickness, _trackers[_focused], _rotations );

		// The part and its panel together in the middle of the screen
		var shift = (_settings.FocusGap + size.x) * 0.5f / ScaleFromScreen;
		FocusShift = onLeft ? shift : -shift;
	}

	// Stacks one column's tags beside the body, then places each callout. edge: the column's side nearest the body.
	void LayOut( int column, float edge, float width, float height )
	{
		var count = 0;
		var tag = Vector2.Zero;
		for ( int i = 0; i < _parts.Count; i++ )
		{
			if ( !_shown[i] || _columns[i] != column ) continue;

			// Top to bottom by anchor height, sorted as they come (a handful at most)
			var at = count;
			while ( at > 0 && _anchors[_order[at - 1]].y > _anchors[i].y )
			{
				_order[at] = _order[at - 1];
				at--;
			}
			_order[at] = i;
			count++;
			var size = _callouts[i].TagSize;
			tag = new Vector2( MathF.Max( tag.x, size.x ), MathF.Max( tag.y, size.y ) );
		}
		if ( count == 0 ) return;

		for ( int k = 0; k < count; k++ ) _centres[k] = _anchors[_order[k]].y;
		_stack.Spread( _centres, count, tag.y, _settings.LabelGap, _settings.TopMargin, height - (_settings.BottomMargin + BottomClear), _tops );

		// The column hugs the body, but stays on screen and clear of the buttons
		var tail = _settings.TailLength;
		var tagLeft = column < 0 ? edge - tag.x : edge;
		tagLeft = MathF.Max( _settings.LeftMargin, MathF.Min( tagLeft, width - _settings.RightMargin - tag.x ) );
		var elbowX = column < 0 ? tagLeft + tag.x + tail : tagLeft - tail;

		for ( int k = 0; k < count; k++ )
		{
			var i = _order[k];
			var top = _tops[k];
			var elbow = new Vector2( elbowX, top + tag.y * 0.5f );
			_callouts[i].Place( _anchors[i], elbow, new Vector2( tagLeft, top ), _settings.LineThickness, _trackers[i], _rotations );
		}
	}

	// Where a part's anchor is in the world. slot: the part's own side, or count + its mirror.
	Vector3 AnchorAt( SkinnedModelRenderer body, PicassoCalloutPart part, Rotation facing, int slot )
	{
		var point = PointOf( body, _points[slot], _onAttachment[slot] );
		return point + (facing.Forward * part.AnchorForward + facing.Up * part.AnchorUp) * _modelScale;
	}

	// Whether the camera sees the anchor: in front of the camera, and not round the far side of the body, i.e. no
	// more than a little further from the camera than the spine at its height. (Tracing the hitboxes instead hid
	// hands in plain sight: the ray to a wrist runs along its own forearm.)
	bool Visible( CameraComponent camera, Vector3 world, Vector3 spine )
	{
		var forward = camera.WorldRotation.Forward;
		var depth = Vector3.Dot( forward, world - camera.WorldPosition );
		if ( depth <= 0f ) return false;

		return depth - Vector3.Dot( forward, spine - camera.WorldPosition ) <= _settings.OcclusionTolerance * _modelScale;
	}

	// Whether a surface's front faces the camera, within the settings' angle
	bool FacesCamera( CameraComponent camera, Vector3 world, Vector3 front )
	{
		var toCamera = (camera.WorldPosition - world).Normal;
		return Vector3.Dot( front, toCamera ) >= MathF.Cos( _settings.FrontViewAngle * MathF.PI / 180f );
	}

	// Which way a front-only part faces: its attachment's own facing (the eyes look where the face points), or the
	// body's for a bone
	Vector3 FrontOf( SkinnedModelRenderer body, Rotation facing, int slot )
	{
		if ( !_onAttachment[slot] ) return facing.Forward;

		var attachment = body.GetAttachment( _points[slot] );
		return attachment.HasValue ? attachment.Value.Rotation.Forward : facing.Forward;
	}

	// The point on the spine, from the pelvis up to the head, at a height (the pelvis below it, the head above)
	static Vector3 SpineAt( Vector3 pelvis, Vector3 head, float z )
	{
		var along = head.z - pelvis.z;
		var t = along > 0f ? ((z - pelvis.z) / along).Clamp( 0f, 1f ) : 0f;
		var point = Vector3.Lerp( pelvis, head, t );
		return new Vector3( point.x, point.y, z );
	}

	// A point where the body is drawn: a bone as posed to the look's proportions, an attachment carried by its posed bone
	// (its place against its bone as the engine has them both, put on the bone as posed)
	Vector3 PointOf( SkinnedModelRenderer body, string name, bool onAttachment )
	{
		var carrier = CarrierOf( body, name );
		if ( onAttachment )
		{
			var attachment = body.GetAttachment( name );
			if ( !attachment.HasValue ) return body.WorldPosition;
			var at = attachment.Value.Position;
			if ( carrier < 0 ) return at;
			return _looks.BonePosed( body, carrier ).PointToWorld( body.SceneModel.GetBoneWorldTransform( carrier ).PointToLocal( at ) );
		}
		if ( carrier < 0 ) return body.SceneModel.GetBoneWorldTransform( name ).Position;
		return _looks.BonePosed( body, carrier ).Position;
	}

	// The bone a point is read from (see _carriers), found the first time it is asked for on this model. An attachment's
	// is the bone that, as posed now, carries the attachment's own place on it (Model.GetAttachment gives it in its bone's
	// space) onto where the attachment is now.
	int CarrierOf( SkinnedModelRenderer body, string name )
	{
		if ( _carriers.ContainsKey( name ) ) return _carriers[name];
		var model = body.Model;
		var carrier = -1;
		var posed = body.GetAttachment( name );
		var local = model.GetAttachment( name );
		if ( posed.HasValue && local.HasValue )
		{
			var miss = float.MaxValue;
			for ( int b = 0; b < model.BoneCount; b++ )
			{
				var off = (body.SceneModel.GetBoneWorldTransform( b ).PointToWorld( local.Value.Position ) - posed.Value.Position).LengthSquared;
				if ( off >= miss ) continue;
				miss = off;
				carrier = b;
			}
		}
		else
		{
			for ( int b = 0; b < model.BoneCount; b++ )
				if ( model.GetBoneName( b ) == name ) carrier = b;
		}
		_carriers[name] = carrier;
		return carrier;
	}

	// Finds which of each part's names this model has: attachments first, then bones. Scripts can't list a model's
	// attachments (ModelAttachments.All is unavailable), so each name is asked of the renderer.
	void Resolve( SkinnedModelRenderer body )
	{
		var model = body.Model;
		_resolvedFor = model.ResourcePath ?? "";
		_carriers.Clear();
		_modelScale = model.Bounds.Size.z > 0f ? model.Bounds.Size.z / MeasuredHeight : 1f;

		var bones = new HashSet<string>();
		for ( int b = 0; b < model.BoneCount; b++ ) bones.Add( model.GetBoneName( b ) );

		var count = _parts.Count;
		for ( int i = 0; i < count; i++ )
		{
			_points[i] = Find( body, _parts[i].Points, bones );
			_onAttachment[i] = OnAttachment( body, _points[i] );
			_points[i + count] = Find( body, _parts[i].MirrorPoints, bones );
			_onAttachment[i + count] = OnAttachment( body, _points[i + count] );
		}

		var spine = new PicassoCalloutParts();
		_pelvis = Find( body, spine.PelvisPoints, bones );
		_pelvisOnAttachment = OnAttachment( body, _pelvis );
		_head = Find( body, spine.HeadPoints, bones );
		_headOnAttachment = OnAttachment( body, _head );

		// A part this model gives nothing to adjust is dimmed and doesn't open; picking (the Dresser's shelves) has
		// something on every shelf
		// The Eyes only on a model whose eyes can be changed: elsewhere no callout at all
		for ( int i = 0; i < count; i++ )
			if ( _parts[i].EditsEyes && !PicassoEyesView.Supports( body ) )
			{
				_points[i] = "";
				_points[i + count] = "";
			}

		// A part without a callout here hands its body groups to the one taking the rest
		_options.Absent.Clear();
		for ( int i = 0; i < count; i++ )
			if ( _points[i] == "" && _points[i + count] == "" ) _options.Absent.Add( _parts[i].Name );

		var rig = _looks.RigOf( model );
		for ( int i = 0; i < count; i++ )
			_callouts[i].SetClass( "inert", _picked is null && !_options.Editable( _parts[i], body ) && !HasDials( _parts[i], rig ) );
	}

	// Whether the model has bones for any of the part's body dials
	bool HasDials( PicassoCalloutPart part, PicassoBodyRig rig )
	{
		if ( rig is null ) return false;
		foreach ( var dial in _looks.Dials.For( part.Name ) )
			if ( rig.TopOf( dial.Segments, 0 ) >= 0 ) return true;
		return false;
	}

	// The first of the names the model has as an attachment or a bone; "" for none
	static string Find( SkinnedModelRenderer body, List<string> names, HashSet<string> bones )
	{
		foreach ( var name in names )
			if ( OnAttachment( body, name ) || bones.Contains( name ) ) return name;
		return "";
	}

	static bool OnAttachment( SkinnedModelRenderer body, string name ) => name != "" && body.GetAttachment( name ).HasValue;
}
