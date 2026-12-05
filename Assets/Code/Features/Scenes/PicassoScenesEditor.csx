/// <summary>
/// The Scenes workspace's 3D editing, Blender's way, on real objects in the world:
/// - hover outlines what a click would pick; a click picks it (Ctrl or Shift adds), on nothing lets go. Picking takes
///   the object's edit lock from the host (others see it as theirs and can't move it, physgun included); a prop or NPC
///   spawned in the game first joins your scene; in the World, the map's own objects can be picked too;
/// - the gizmo (Blender colours, white on hover) or G, R, S moves, turns or sizes everything picked; X, Y, Z keep to an
///   axis, digits type an amount, Ctrl snaps, Shift is finer, Enter or a click keeps, Escape or a right click puts back;
///   while dragging, the host moves it for everyone (unreliable, 20 a second), the end is sent reliably;
/// - placing (after Add): the object follows the cursor on surfaces, a click places it, Shift places more;
/// - paint and sticker modes: drag paints dabs onto any surface (the map, props, characters), a click stamps a sticker;
/// - F frames what is picked, Ctrl+D duplicates, Delete deletes, Ctrl+A picks the whole scene, Ctrl+Z / Ctrl+Y undo and
///   redo your own changes.
/// Your cursor and picks go to the other editors (<see cref="PicassoScenesPresence"/>).
/// </summary>
public sealed class PicassoScenesEditor
{
	const float ClickPixels = 5f;
	const float DragSeconds = 0.05f;
	const float GridUnits = 8f;
	const int MostUndo = 64;
	const float RayReach = 30000f;
	const int MostPicked = 64;

	public const string Select = "select";
	public const string Place = "place";
	public const string PaintMode = "paint";
	public const string StickerMode = "sticker";
	public const string CopyMaterial = "material";

	PicassoScenesSystem _system;
	Scene _scene;
	PicassoTransformGizmo _gizmo = new PicassoTransformGizmo();
	PicassoGizmoFrame _frame = new PicassoGizmoFrame();
	PicassoLines _lines = new PicassoLines( "Picasso scene gizmo", "" );
	PicassoGizmoOperation _operation;
	int _handle;
	bool _picking;
	Vector2 _pressedAt;
	float _dragSentAt;
	float _hoverAt = -10f;
	Vector2 _hoverMouse = new Vector2( -1f, -1f );
	HighlightOutline _hoverOutline;
	GameObject _hoverObject;
	List<HighlightOutline> _pickOutlines = new List<HighlightOutline>();
	string _pickedText = "";
	// Where each picked object started an operation
	List<Vector3> _startPositions = new List<Vector3>();
	List<Rotation> _startRotations = new List<Rotation>();
	List<float> _startScales = new List<float>();
	List<string> _startRecords = new List<string>();
	List<PicassoScenesStep> _undo = new List<PicassoScenesStep>();
	float _keptAt = -10f;
	List<PicassoScenesStep> _redo = new List<PicassoScenesStep>();
	// A stroke being painted: its dabs (world tenths, normal thousandths), the last dab, what it rides, its live decals
	bool _painting;
	System.Text.StringBuilder _dabs = new System.Text.StringBuilder();
	int _dabCount;
	Vector3 _lastDab;
	string _strokeOn = "";
	GameObject _strokePreview;

	public PicassoScenesEditor( PicassoScenesSystem system, Scene scene )
	{
		_system = system;
		_scene = scene;
	}

	/// <summary>What is picked: Picasso objects' keys, and "map:" and a map object's key in the World.</summary>
	public List<string> Picked { get; private set; } = new List<string>();

	/// <summary>What a click would pick now: a Picasso key, "go:" and an object id (a spawned prop or NPC not yet in a scene), "map:" and a key, or "".</summary>
	public string Hover { get; private set; } = "";

	/// <summary>Where the mouse meets the world, and the surface there.</summary>
	public Vector3 HitPosition { get; private set; }
	public Vector3 HitNormal { get; private set; } = Vector3.Up;
	public bool HasHit { get; private set; }

	public string Mode { get; private set; } = Select;

	/// <summary>What Add is placing (its kind, source and name), null otherwise.</summary>
	public PicassoSceneItem Placing { get; private set; }

	/// <summary>Grid snapping (8 inches, 15 degrees) without holding Ctrl.</summary>
	public bool Snap { get; set; }

	public string BrushColour { get; set; } = "#ff4d4d";
	public float BrushSize { get; set; } = 6f;
	public string Sticker { get; set; } = "graffiti_peace";
	public float StickerSize { get; set; } = 16f;

	/// <summary>A cosmetic standing on the one picked prop that the gizmo moves instead of the prop (-1 for none).</summary>
	public int Cosmetic { get; set; } = -1;

	/// <summary>What an operation under way is doing; empty otherwise.</summary>
	public string Status { get; private set; } = "";

	public bool Busy => _operation is not null || _painting;

	public bool CanUndo => _undo.Count > 0;
	public bool CanRedo => _redo.Count > 0;
	public string UndoLabel => _undo.Count > 0 ? _undo[_undo.Count - 1].Label : "";
	public string RedoLabel => _redo.Count > 0 ? _redo[_redo.Count - 1].Label : "";

	/// <summary>Told when the picks change (the inspector rebuilds), and with words to show in place.</summary>
	public System.Action PickChanged { get; set; }
	public System.Action<string> Told { get; set; }

	/// <summary>A panel of the page's, for toasts with an action (Back to original's Undo).</summary>
	public Sandbox.UI.Panel ToastHost { get; set; }

	void Tell( string text )
	{
		var told = Told;
		if ( told is not null && text != "" ) told.Invoke( text );
	}

	void Changed()
	{
		_pickedText = "";
		for ( int i = 0; i < Picked.Count; i++ )
			if ( !Picked[i].StartsWith( "map:" ) ) _pickedText += (_pickedText == "" ? "" : ",") + Picked[i];
		Outline();
		var changed = PickChanged;
		if ( changed is not null ) changed.Invoke();
	}

	// ---- Every frame

	public void Tick()
	{
		var camera = _scene.Camera;
		if ( camera is null || !camera.IsValid() )
		{
			_lines.Hide();
			return;
		}
		Prune();
		var mouse = Mouse.Position;
		var flying = Flying();
		if ( !flying && ((mouse - _hoverMouse).LengthSquared > 1f || RealTime.Now - _hoverAt > 0.1f) )
		{
			_hoverMouse = mouse;
			_hoverAt = RealTime.Now;
			Look( camera, mouse );
		}
		_system.Presence.Send( HitPosition, HasHit, _pickedText );

		if ( _operation is not null )
		{
			Operate( camera, mouse, false );
			_gizmo.Draw( _lines, _frame, camera, PicassoTransformGizmo.None, _operation );
			return;
		}
		if ( _painting ) Stroke();
		if ( Mode == PaintMode || Mode == StickerMode || Mode == Place )
		{
			DrawCursor( camera );
			return;
		}
		if ( Frame() )
		{
			_handle = flying ? PicassoTransformGizmo.None : _gizmo.HandleAt( _frame, camera, mouse );
			_gizmo.Draw( _lines, _frame, camera, _handle, null );
		}
		else
		{
			_handle = PicassoTransformGizmo.None;
			_lines.Hide();
		}
	}

	bool Flying()
	{
		var menus = _scene.GetSystem<PicassoMenuSystem>();
		return menus is not null && menus.Flying;
	}

	// Picks whose objects went (deleted, cleaned up) are let go; a just-adopted object may reach this machine a moment
	// after the host's answer, so a pick has 2 s to show up
	void Prune()
	{
		var gone = false;
		var now = RealTime.Now;
		for ( int i = Picked.Count - 1; i >= 0; i-- )
		{
			var key = Picked[i];
			if ( ObjectOf( key ) is not null )
			{
				if ( _missing.Count > 0 && _missing.ContainsKey( key ) )
				{
					_missing.Remove( key );
					gone = true;
				}
				continue;
			}
			if ( !_missing.ContainsKey( key ) ) _missing[key] = now;
			if ( now - _missing[key] < 2f ) continue;
			_missing.Remove( key );
			Picked.RemoveAt( i );
			gone = true;
		}
		if ( gone ) Changed();
	}

	Dictionary<string, float> _missing = new Dictionary<string, float>();

	/// <summary>The world object of a pick key, or null.</summary>
	public GameObject ObjectOf( string key )
	{
		if ( string.IsNullOrEmpty( key ) ) return null;
		if ( key.StartsWith( "map:" ) ) return _system.World.ObjectOf( key.Substring( 4 ) );
		if ( key.StartsWith( "go:" ) ) return FindObject( key.Substring( 3 ) );
		var o = _system.ObjectOf( key );
		return o is null ? null : o.GameObject;
	}

	GameObject FindObject( string id )
	{
		if ( _hoverObject is not null && _hoverObject.IsValid() && _hoverObject.Id.ToString() == id ) return _hoverObject;
		foreach ( var go in _scene.GetAllObjects( true ) )
			if ( go.Id.ToString() == id ) return go;
		return null;
	}

	// What the mouse is over: a trace, then (for Picasso objects that don't collide) their bounds
	void Look( CameraComponent camera, Vector2 mouse )
	{
		var ray = camera.ScreenPixelToRay( mouse );
		var trace = _scene.Trace.Ray( ray, RayReach ).Run();
		HasHit = trace.Hit;
		HitPosition = trace.Hit ? trace.HitPosition : ray.Position + ray.Forward * 500f;
		HitNormal = trace.Hit ? trace.Normal : Vector3.Up;
		var key = "";
		GameObject over = null;
		var nearest = trace.Hit ? trace.Distance : RayReach;
		if ( trace.Hit && trace.GameObject is not null )
		{
			var root = trace.GameObject.Root;
			var o = PicassoScenesSystem.OnObject( trace.GameObject );
			if ( o is not null )
			{
				key = o.Key;
				over = o.GameObject;
			}
			else if ( root.Network.Active && root.Components.Get<PlayerController>( FindMode.EverythingInSelfAndDescendants ) is null
				&& root.Components.Get<ModelRenderer>( FindMode.EverythingInSelfAndDescendants ) is not null )
			{
				key = "go:" + root.Id.ToString();
				over = root;
			}
			else if ( _system.Working == PicassoScenesHost.WorldId )
			{
				var map = _system.World.KeyOf( trace.GameObject );
				if ( map != "" )
				{
					key = "map:" + map;
					over = _system.World.ObjectOf( map );
				}
			}
		}
		var objects = _system.Objects;
		for ( int i = 0; i < objects.Count; i++ )
		{
			var o = objects[i];
			if ( !o.IsValid() ) continue;
			var r = o.GameObject.Components.Get<ModelRenderer>( FindMode.EverythingInSelfAndDescendants );
			if ( r is null ) continue;
			var at = PicassoCosmeticRack.Enters( ray, r.Bounds );
			if ( at < 0f || at >= nearest - 1f ) continue;
			nearest = at;
			key = o.Key;
			over = o.GameObject;
		}
		if ( Mode != Select && Mode != CopyMaterial ) key = "";
		Hover = key;
		HoverOutline( key == "" || Picked.Contains( key ) ? null : over );
	}

	void HoverOutline( GameObject over )
	{
		if ( over == _hoverObject && (over is null || (_hoverOutline is not null && _hoverOutline.IsValid())) ) return;
		if ( _hoverOutline is not null && _hoverOutline.IsValid() ) _hoverOutline.Destroy();
		_hoverOutline = null;
		_hoverObject = over;
		if ( over is null || !over.IsValid() ) return;
		_hoverOutline = over.Components.Create<HighlightOutline>();
		_hoverOutline.Color = new Color( 1f, 1f, 1f, 0.45f );
		_hoverOutline.Width = 0.12f;
	}

	void Outline()
	{
		for ( int i = 0; i < _pickOutlines.Count; i++ )
			if ( _pickOutlines[i] is not null && _pickOutlines[i].IsValid() ) _pickOutlines[i].Destroy();
		_pickOutlines.Clear();
		for ( int i = 0; i < Picked.Count; i++ )
		{
			var go = ObjectOf( Picked[i] );
			if ( go is null ) continue;
			var outline = go.Components.Create<HighlightOutline>();
			outline.Color = Color.White;
			outline.Width = 0.25f;
			_pickOutlines.Add( outline );
		}
	}

	// ---- Picking

	/// <summary>Picks <paramref name="key"/> (<paramref name="add"/> keeps the others), taking its edit lock first.</summary>
	public void Pick( string key, bool add )
	{
		if ( !add ) LetGo();
		if ( string.IsNullOrEmpty( key ) || Picked.Contains( key ) || Picked.Count >= MostPicked ) return;
		if ( key.StartsWith( "map:" ) )
		{
			Picked.Add( key );
			Changed();
			return;
		}
		if ( key.StartsWith( "go:" ) )
		{
			// A prop or NPC spawned in the game joins your scene first
			System.Action<string> adopted = answer =>
			{
				if ( !Good( answer ) ) return;
				Lock( Id( answer ) );
			};
			_system.Send( "op=adopt;id=" + PicassoSceneText.Escape( key.Substring( 3 ) ) + ";scene=" + PicassoSceneText.Escape( _system.Working ) + ";", adopted );
			return;
		}
		Lock( key );
	}

	void Lock( string key )
	{
		System.Action<string> locked = answer =>
		{
			if ( !Good( answer ) || Picked.Contains( key ) ) return;
			Picked.Add( key );
			Changed();
		};
		_system.Send( "op=lock;id=" + PicassoSceneText.Escape( key ) + ";", locked );
	}

	/// <summary>Lets go of everything picked (their edit locks too).</summary>
	public void LetGo()
	{
		if ( _operation is not null ) Cancel();
		for ( int i = 0; i < Picked.Count; i++ )
			if ( !Picked[i].StartsWith( "map:" ) ) _system.Send( "op=unlock;id=" + PicassoSceneText.Escape( Picked[i] ) + ";", null );
		Cosmetic = -1;
		if ( Picked.Count == 0 ) return;
		Picked.Clear();
		Changed();
	}

	/// <summary>Whether an answer says yes; a no is told in place.</summary>
	public bool Good( string answer )
	{
		var f = PicassoSceneText.Fields( answer );
		if ( PicassoSceneText.Get( f, "r" ) == "ok" ) return true;
		Tell( PicassoSceneText.Get( f, "t" ) );
		return false;
	}

	public static string Id( string answer ) => PicassoSceneText.Get( PicassoSceneText.Fields( answer ), "id" );

	// ---- Modes

	public void SetMode( string mode )
	{
		if ( _operation is not null ) Cancel();
		EndStroke( false );
		Mode = mode;
		if ( mode != Place ) Placing = null;
		Hover = "";
		HoverOutline( null );
	}

	/// <summary>Places <paramref name="item"/> (kind, source, name) where the next click lands.</summary>
	public void StartPlacing( PicassoSceneItem item )
	{
		SetMode( Place );
		Placing = item;
	}

	// ---- Mouse

	public void Pressed( string button )
	{
		if ( Flying() ) return;
		if ( _operation is not null )
		{
			if ( button == "left" ) Confirm();
			else Cancel();
			return;
		}
		if ( button != "left" ) return;
		if ( Mode == Place )
		{
			PlaceHere( Input.Keyboard.Down( "shift" ) );
			return;
		}
		if ( Mode == PaintMode )
		{
			BeginStroke();
			return;
		}
		if ( Mode == StickerMode )
		{
			Stamp();
			return;
		}
		if ( Mode == CopyMaterial )
		{
			Eyedrop();
			return;
		}
		if ( _handle != PicassoTransformGizmo.None && Frame() )
		{
			Begin( _gizmo.Grab( _handle, Mouse.Position, PoseNow() ) );
			return;
		}
		_picking = true;
		_pressedAt = Mouse.Position;
	}

	public void Released( string button )
	{
		if ( button != "left" ) return;
		if ( _painting )
		{
			EndStroke( true );
			return;
		}
		if ( _operation is not null && _operation.FromHandle ) Confirm();
		if ( !_picking ) return;
		_picking = false;
		if ( (Mouse.Position - _pressedAt).Length > ClickPixels ) return;
		var add = Input.Keyboard.Down( "ctrl" ) || Input.Keyboard.Down( "shift" );
		if ( add && Picked.Contains( Hover ) )
		{
			if ( !Hover.StartsWith( "map:" ) ) _system.Send( "op=unlock;id=" + PicassoSceneText.Escape( Hover ) + ";", null );
			Picked.Remove( Hover );
			Changed();
			return;
		}
		if ( Hover == "" && !add )
		{
			LetGo();
			return;
		}
		Pick( Hover, add );
	}

	// ---- Keys

	public bool Key( PicassoKey key )
	{
		if ( Flying() ) return false;
		return _operation is not null ? KeyDuringOperation( key ) : KeyAtRest( key );
	}

	bool KeyDuringOperation( PicassoKey key )
	{
		var name = key.Button;
		if ( name == "x" || name == "y" || name == "z" )
		{
			var axis = name == "x" ? 0 : name == "y" ? 1 : 2;
			var plane = key.Shift && _operation.Kind == PicassoTransformGizmo.Move;
			var same = _operation.Axis == axis && _operation.Plane == plane;
			_operation.Axis = same ? -1 : axis;
			_operation.Plane = !same && plane;
			return true;
		}
		if ( name == "enter" || name == "pad_enter" || name == "kp_enter" || name == "space" )
		{
			Confirm();
			return true;
		}
		if ( name == "escape" )
		{
			Cancel();
			return true;
		}
		return _gizmo.Type( _operation, name );
	}

	bool KeyAtRest( PicassoKey key )
	{
		var name = key.Button;
		if ( key.Ctrl && name == "z" )
		{
			if ( key.Shift ) Redo();
			else Undo();
			return true;
		}
		if ( key.Ctrl && name == "y" )
		{
			Redo();
			return true;
		}
		if ( key.Ctrl && name == "a" )
		{
			PickScene();
			return true;
		}
		if ( name == "escape" )
		{
			if ( Mode != Select )
			{
				SetMode( Select );
				return true;
			}
			if ( Picked.Count > 0 )
			{
				LetGo();
				return true;
			}
			return false;
		}
		if ( Picked.Count == 0 ) return false;
		if ( (name == "g" || name == "r" || name == "s") && !key.Ctrl && !key.Alt )
		{
			Start( name == "g" ? PicassoTransformGizmo.Move : name == "r" ? PicassoTransformGizmo.Rotate : PicassoTransformGizmo.Scale );
			return true;
		}
		if ( name == "f" && !key.Ctrl )
		{
			FramePicked();
			return true;
		}
		if ( key.Ctrl && name == "d" )
		{
			Duplicate();
			return true;
		}
		if ( name == "delete" || name == "del" )
		{
			Delete();
			return true;
		}
		return false;
	}

	/// <summary>Picks every object of the scene you work in.</summary>
	public void PickScene()
	{
		LetGo();
		var objects = _system.Objects;
		for ( int i = 0; i < objects.Count && i < MostPicked; i++ )
			if ( objects[i].IsValid() && objects[i].SceneId == _system.Working ) Lock( objects[i].Key );
	}

	public void FramePicked()
	{
		if ( Picked.Count == 0 ) return;
		var go = ObjectOf( Picked[0] );
		if ( go is null ) return;
		var r = go.Components.Get<ModelRenderer>( FindMode.EverythingInSelfAndDescendants );
		var centre = r is not null ? r.Bounds.Center : go.WorldPosition;
		var size = r is not null ? r.Bounds.Size.Length : 48f;
		var menus = _scene.GetSystem<PicassoMenuSystem>();
		if ( menus is not null ) menus.FrameWorld( centre, MathF.Max( size * 1.6f, 64f ) );
	}

	// ---- The gizmo

	// The frame: at the first pick (or the picked cosmetic), along the world's axes
	bool Frame()
	{
		if ( Picked.Count == 0 ) return false;
		if ( Cosmetic >= 0 && Picked.Count == 1 )
		{
			var dresser = _scene.GetSystem<PicassoDresserSystem>();
			var worn = dresser is null ? null : dresser.ObjectWornAt( "scene-" + Picked[0], Cosmetic );
			if ( worn is null )
			{
				Cosmetic = -1;
				return false;
			}
			_frame.Pivot = worn.Pivot;
			_frame.Axes = worn.Heading;
			var holder = ObjectOf( Picked[0] );
			_frame.Scale = holder is null ? 1f : holder.WorldScale.x;
			return true;
		}
		var go = ObjectOf( Picked[0] );
		if ( go is null ) return false;
		if ( _operation is null ) _frame.Pivot = go.WorldPosition;
		_frame.Axes = Rotation.Identity;
		_frame.Scale = 1f;
		return true;
	}

	PicassoGizmoPose PoseNow()
	{
		var pose = new PicassoGizmoPose();
		if ( Cosmetic >= 0 )
		{
			var c = CosmeticNow();
			if ( c is null ) return pose;
			pose.Offset = new Vector3( c.Forward, c.Left, c.Up );
			pose.Turn = Rotation.From( c.Pitch, c.Yaw, c.Roll );
			pose.Size = c.Scale;
			return pose;
		}
		var go = ObjectOf( Picked[0] );
		pose.Turn = go is null ? Rotation.Identity : go.WorldRotation;
		pose.Size = go is null ? 1f : go.WorldScale.x;
		return pose;
	}

	PicassoCosmetic CosmeticNow()
	{
		var list = Picked.Count == 1 ? _system.View.CosmeticsOf( Picked[0] ) : null;
		return list is not null && Cosmetic >= 0 && Cosmetic < list.Count ? list[Cosmetic] : null;
	}

	void Start( int kind )
	{
		if ( !Frame() ) return;
		var operation = new PicassoGizmoOperation();
		operation.Kind = kind;
		operation.StartMouse = Mouse.Position;
		operation.Start = PoseNow();
		Begin( operation );
	}

	void Begin( PicassoGizmoOperation operation )
	{
		_operation = operation;
		_startPositions.Clear();
		_startRotations.Clear();
		_startScales.Clear();
		_startRecords.Clear();
		for ( int i = 0; i < Picked.Count; i++ )
		{
			var go = ObjectOf( Picked[i] );
			_startPositions.Add( go is null ? Vector3.Zero : go.WorldPosition );
			_startRotations.Add( go is null ? Rotation.Identity : go.WorldRotation );
			_startScales.Add( go is null ? 1f : go.WorldScale.x );
			_startRecords.Add( RecordOf( Picked[i] ) );
		}
		_handle = PicassoTransformGizmo.None;
	}

	// Moves everything picked as the operation says now; sends the host the live place (not for a cosmetic or the map)
	void Operate( CameraComponent camera, Vector2 mouse, bool final )
	{
		var snap = Input.Keyboard.Down( "ctrl" ) != Snap;
		var pose = _gizmo.Apply( _operation, _frame, camera, mouse, snap, Input.Keyboard.Down( "shift" ) );
		Status = _gizmo.Describe( _operation, pose );
		if ( Cosmetic >= 0 )
		{
			var c = CosmeticNow();
			if ( c is null ) return;
			c.Forward = pose.Offset.x;
			c.Left = pose.Offset.y;
			c.Up = pose.Offset.z;
			var angles = pose.Turn.Angles();
			c.Pitch = angles.pitch;
			c.Yaw = angles.yaw;
			c.Roll = angles.roll;
			c.Scale = pose.Size;
			return;
		}
		var start = _operation.Start;
		var turn = pose.Turn * start.Turn.Inverse;
		var factor = pose.Size / MathF.Max( start.Size, 0.01f );
		var pivot = _frame.Pivot;
		var send = final || RealTime.Now - _dragSentAt >= DragSeconds;
		if ( send ) _dragSentAt = RealTime.Now;
		var net = _system.Net;
		for ( int i = 0; i < Picked.Count && i < _startPositions.Count; i++ )
		{
			var position = pivot + turn * (_startPositions[i] - pivot) + pose.Offset;
			if ( snap && _operation.Kind == PicassoTransformGizmo.Move && Snap ) position = new Vector3( Round( position.x ), Round( position.y ), Round( position.z ) );
			var rotation = turn * _startRotations[i];
			var scale = _startScales[i] * factor;
			var key = Picked[i];
			if ( key.StartsWith( "map:" ) )
			{
				var go = ObjectOf( key );
				if ( go is null ) continue;
				go.WorldPosition = position;
				go.WorldRotation = rotation;
				go.WorldScale = scale;
				continue;
			}
			if ( !send || net is null ) continue;
			if ( _system.IsHost ) _system.Host.Drag( Connection.Local, key, position, rotation, scale );
			else net.Drag( key, position, rotation, scale );
		}
	}

	static float Round( float value ) => MathF.Round( value / GridUnits ) * GridUnits;

	void Confirm()
	{
		if ( _operation is null ) return;
		var camera = _scene.Camera;
		if ( camera is not null && camera.IsValid() ) Operate( camera, Mouse.Position, true );
		var cosmetic = Cosmetic >= 0;
		_operation = null;
		Status = "";
		if ( cosmetic )
		{
			SendCosmetics( "Moved a cosmetic" );
			return;
		}
		var step = new PicassoScenesStep();
		step.Label = "Move";
		step.SceneId = _system.Working;
		for ( int i = 0; i < Picked.Count && i < _startRecords.Count; i++ )
		{
			var key = Picked[i];
			var go = ObjectOf( key );
			if ( go is null ) continue;
			var after = Moved( _startRecords[i], go );
			if ( key.StartsWith( "map:" ) )
			{
				step.Add( key, "map", "", _startRecords[i], after );
				SendMap( after );
			}
			else
			{
				step.Add( key, "move", "", _startRecords[i], after );
				_system.Send( "op=move;id=" + PicassoSceneText.Escape( key ) + ";item=" + PicassoSceneText.Escape( after ) + ";", Answer() );
			}
		}
		Keep( step );
	}

	void Cancel()
	{
		if ( _operation is null ) return;
		var start = _operation.Start;
		if ( Cosmetic >= 0 )
		{
			var c = CosmeticNow();
			if ( c is not null )
			{
				c.Forward = start.Offset.x;
				c.Left = start.Offset.y;
				c.Up = start.Offset.z;
				var angles = start.Turn.Angles();
				c.Pitch = angles.pitch;
				c.Yaw = angles.yaw;
				c.Roll = angles.roll;
				c.Scale = start.Size;
			}
			_operation = null;
			Status = "";
			return;
		}
		_operation = null;
		Status = "";
		for ( int i = 0; i < Picked.Count && i < _startRecords.Count; i++ )
		{
			var key = Picked[i];
			if ( key.StartsWith( "map:" ) )
			{
				var go = ObjectOf( key );
				if ( go is null ) continue;
				go.WorldPosition = _startPositions[i];
				go.WorldRotation = _startRotations[i];
				go.WorldScale = _startScales[i];
			}
			else _system.Send( "op=move;id=" + PicassoSceneText.Escape( key ) + ";item=" + PicassoSceneText.Escape( _startRecords[i] ) + ";", Answer() );
		}
	}

	// ---- Records

	/// <summary>A pick's record now: a Picasso object's light record with where it stands, or a map object's edit.</summary>
	public string RecordOf( string key )
	{
		if ( key.StartsWith( "map:" ) )
		{
			var mapKey = key.Substring( 4 );
			var had = _system.World.Edits.Find( mapKey );
			if ( had is not null ) return had.Write();
			var go = _system.World.ObjectOf( mapKey );
			var fresh = new PicassoSceneMapEdit();
			fresh.Key = mapKey;
			fresh.Name = go is null ? "" : go.Name;
			return fresh.Write();
		}
		var o = _system.ObjectOf( key );
		return o is null ? "" : PicassoScenesHost.Snapshot( o );
	}

	// A record with where the object stands now
	static string Moved( string record, GameObject go )
	{
		var angles = go.WorldRotation.Angles();
		if ( record.StartsWith( "key=" ) )
		{
			var edit = PicassoSceneMapEdit.Read( record );
			edit.Moved = true;
			edit.X = go.WorldPosition.x;
			edit.Y = go.WorldPosition.y;
			edit.Z = go.WorldPosition.z;
			edit.Pitch = angles.pitch;
			edit.Yaw = angles.yaw;
			edit.Roll = angles.roll;
			edit.Scale = go.WorldScale.x;
			return edit.Write();
		}
		var item = PicassoSceneText.ReadItem( record );
		item.X = go.WorldPosition.x;
		item.Y = go.WorldPosition.y;
		item.Z = go.WorldPosition.z;
		item.Pitch = angles.pitch;
		item.Yaw = angles.yaw;
		item.Roll = angles.roll;
		item.Scale = go.WorldScale.x;
		return PicassoSceneText.WriteItem( item, false );
	}

	System.Action<string> Answer()
	{
		System.Action<string> told = answer => { Good( answer ); };
		return told;
	}

	public void SendMap( string edit )
	{
		_system.Send( "op=map;edit=" + PicassoSceneText.Escape( edit ) + ";", Answer() );
	}

	/// <summary>Changes the picked objects' light records by <paramref name="change"/> (one undo step), as the inspector does.</summary>
	public void SetEach( string label, System.Action<PicassoSceneItem> change )
	{
		var step = new PicassoScenesStep();
		step.Label = label;
		step.SceneId = _system.Working;
		for ( int i = 0; i < Picked.Count; i++ )
		{
			var key = Picked[i];
			if ( key.StartsWith( "map:" ) ) continue;
			var before = RecordOf( key );
			if ( before == "" ) continue;
			var item = PicassoSceneText.ReadItem( before );
			change.Invoke( item );
			var after = PicassoSceneText.WriteItem( item, false );
			if ( after == before ) continue;
			step.Add( key, "set", "", before, after );
			_system.Send( "op=set;id=" + PicassoSceneText.Escape( key ) + ";item=" + PicassoSceneText.Escape( after ) + ";", Answer() );
		}
		Keep( step );
	}

	/// <summary>Sets one heavy text (look, anim, fx, skin, cos) on every picked object it fits (one undo step).</summary>
	public void SetText( string label, string field, string text, string name )
	{
		_startStamp = _system.HostMs;
		var step = new PicassoScenesStep();
		step.Label = label;
		step.SceneId = _system.Working;
		for ( int i = 0; i < Picked.Count; i++ )
		{
			var o = _system.ObjectOf( Picked[i] );
			if ( o is null ) continue;
			var before = TextOf( o, field );
			if ( before == text ) continue;
			step.Add( o.Key, "text", field, before, text );
			SendText( o.Key, field, text, name );
		}
		Keep( step );
	}

	/// <summary>Sets one heavy text on object <paramref name="key"/> only (the code window's Save).</summary>
	public void SetTextOn( string key, string label, string field, string text )
	{
		var o = _system.ObjectOf( key );
		if ( o is null ) return;
		var before = TextOf( o, field );
		if ( before == text ) return;
		var step = new PicassoScenesStep();
		step.Label = label;
		step.SceneId = o.SceneId;
		step.Add( key, "text", field, before, text );
		SendText( key, field, text, "" );
		Keep( step );
	}

	public static string TextOf( PicassoSceneObject o, string field )
	{
		if ( field == "look" ) return o.Look ?? "";
		if ( field == "anim" ) return o.Animation ?? "";
		if ( field == "fx" ) return o.Effects ?? "";
		if ( field == "skin" ) return o.Skin ?? "";
		if ( field == "cos" ) return o.Cosmetics ?? "";
		if ( field == "paint" ) return o.PaintCode ?? "";
		return o.Dabs ?? "";
	}

	void SendText( string key, string field, string text, string name )
	{
		// An animation carries one start for everything picked now, so characters started together play in step
		var start = field == "anim" ? "st=" + _startStamp + ";" : "";
		_system.Send( "op=text;id=" + PicassoSceneText.Escape( key ) + ";f=" + field + ";t=" + PicassoSceneText.Escape( text ) + ";n=" + PicassoSceneText.Escape( name ?? "" ) + ";" + start, Answer() );
	}

	long _startStamp;

	/// <summary>Restarts the picked characters' animations on one shared beat (Play together).</summary>
	public void PlayTogether()
	{
		var start = _system.HostMs;
		for ( int i = 0; i < Picked.Count; i++ )
		{
			var o = _system.ObjectOf( Picked[i] );
			if ( o is null || (o.Animation ?? "") == "" ) continue;
			_system.Send( "op=anim.start;id=" + PicassoSceneText.Escape( o.Key ) + ";st=" + start + ";", Answer() );
		}
	}

	/// <summary>Sends the picked prop's cosmetics as shown now (after the gizmo or the inspector changed them).</summary>
	public void SendCosmetics( string label )
	{
		if ( Picked.Count != 1 ) return;
		var list = _system.View.CosmeticsOf( Picked[0] );
		if ( list is null ) return;
		SetText( label, "cos", list.Count == 0 ? "" : Json.Serialize( list ), "" );
	}

	// ---- Placing, painting

	void PlaceHere( bool more )
	{
		if ( Placing is null || !HasHit ) return;
		SpawnAt( Placing, HitPosition, !more );
		if ( !more ) SetMode( Select );
	}

	/// <summary>Places <paramref name="item"/> at <paramref name="at"/> at once, facing you, and picks it (the add palette opened at the mouse).</summary>
	public void PlaceAt( PicassoSceneItem item, Vector3 at )
	{
		SetMode( Select );
		SpawnAt( item, at, true );
	}

	void SpawnAt( PicassoSceneItem placing, Vector3 at, bool pick )
	{
		var camera = _scene.Camera;
		var item = placing.Copy();
		item.X = at.x;
		item.Y = at.y;
		item.Z = at.z;
		item.Yaw = camera is null ? 0f : camera.WorldRotation.Angles().yaw + 180f;
		if ( Snap )
		{
			item.X = Round( item.X );
			item.Y = Round( item.Y );
			item.Yaw = MathF.Round( item.Yaw / 15f ) * 15f;
		}
		Spawn( item, true, "", pick );
	}

	/// <summary>Asks the host to spawn <paramref name="item"/> (world place) into the scene you work in; picks it when <paramref name="pick"/>.</summary>
	public void Spawn( PicassoSceneItem item, bool sit, string attach, bool pick )
	{
		var step = new PicassoScenesStep();
		step.Label = "Add " + (item.Name != "" ? item.Name : item.Kind);
		step.SceneId = _system.Working;
		System.Action<string> placed = answer =>
		{
			if ( !Good( answer ) ) return;
			var key = Id( answer );
			step.Add( key, "spawn", "", "", "" );
			Keep( step );
			if ( pick ) Pick( key, false );
		};
		_system.Send( "op=spawn;scene=" + PicassoSceneText.Escape( _system.Working ) + ";sit=" + (sit ? "1" : "0") + ";at=" + PicassoSceneText.Escape( attach )
			+ ";item=" + PicassoSceneText.Escape( PicassoSceneText.WriteItem( item, true ) ) + ";", placed );
	}

	void BeginStroke()
	{
		if ( !HasHit ) return;
		_painting = true;
		_dabs.Clear();
		_dabCount = 0;
		var o = HitObject();
		_strokeOn = o is null ? "" : o.Key;
		AddDab();
	}

	PicassoSceneObject HitObject()
	{
		var camera = _scene.Camera;
		if ( camera is null ) return null;
		var trace = _scene.Trace.Ray( camera.ScreenPixelToRay( Mouse.Position ), RayReach ).Run();
		return trace.Hit && trace.GameObject is not null ? PicassoScenesSystem.OnObject( trace.GameObject ) : null;
	}

	void Stroke()
	{
		if ( !HasHit ) return;
		if ( (HitPosition - _lastDab).Length < MathF.Max( BrushSize * 0.35f, 0.5f ) ) return;
		AddDab();
		if ( _dabCount >= PicassoSceneRules.MostDabs )
		{
			EndStroke( true );
			BeginStroke();
		}
	}

	void AddDab()
	{
		_lastDab = HitPosition;
		var n = HitNormal.Normal;
		if ( _dabCount > 0 ) _dabs.Append( '|' );
		_dabs.Append( PicassoSceneText.Number( HitPosition.x, 10f ) ).Append( ',' ).Append( PicassoSceneText.Number( HitPosition.y, 10f ) ).Append( ',' )
			.Append( PicassoSceneText.Number( HitPosition.z, 10f ) ).Append( ',' ).Append( PicassoSceneText.Number( n.x, 1000f ) ).Append( ',' )
			.Append( PicassoSceneText.Number( n.y, 1000f ) ).Append( ',' ).Append( PicassoSceneText.Number( n.z, 1000f ) );
		_dabCount++;
		// The live stroke: local decals until the host's object stands in its place
		if ( _strokePreview is null || !_strokePreview.IsValid() )
		{
			_strokePreview = new GameObject( true, "Picasso stroke" );
			_strokePreview.NetworkMode = NetworkMode.Never;
			_strokePreview.Flags = _strokePreview.Flags | GameObjectFlags.NotSaved;
		}
		var dab = new GameObject( _strokePreview, true, "dab" );
		dab.NetworkMode = NetworkMode.Never;
		dab.WorldPosition = HitPosition + n;
		dab.WorldRotation = Rotation.LookAt( -n );
		var decal = dab.Components.Create<Decal>();
		decal.Decals = _system.View.Dab();
		decal.LifeTime = 0f;
		decal.ColorTint = PicassoScenesView.ColourOf( BrushColour, Color.White );
		decal.Size = new Vector2( BrushSize, BrushSize );
	}

	void EndStroke( bool keep )
	{
		if ( !_painting ) return;
		_painting = false;
		var preview = _strokePreview;
		_strokePreview = null;
		if ( !keep || _dabCount == 0 )
		{
			if ( preview is not null && preview.IsValid() ) preview.Destroy();
			return;
		}
		var item = new PicassoSceneItem();
		item.Kind = PicassoSceneRules.Paint;
		item.Colour = BrushColour;
		item.Size = BrushSize;
		item.Dabs = _dabs.ToString();
		var step = new PicassoScenesStep();
		step.Label = "Paint";
		step.SceneId = _system.Working;
		System.Action<string> placed = answer =>
		{
			if ( preview is not null && preview.IsValid() ) preview.Destroy();
			if ( !Good( answer ) ) return;
			step.Add( Id( answer ), "spawn", "", "", "" );
			Keep( step );
		};
		_system.Send( "op=spawn;scene=" + PicassoSceneText.Escape( _system.Working ) + ";at=" + PicassoSceneText.Escape( _strokeOn )
			+ ";item=" + PicassoSceneText.Escape( PicassoSceneText.WriteItem( item, true ) ) + ";", placed );
	}

	void Stamp()
	{
		if ( !HasHit ) return;
		var n = HitNormal.Normal;
		var item = new PicassoSceneItem();
		item.Kind = PicassoSceneRules.Sticker;
		item.Decal = Sticker;
		item.Size = StickerSize;
		item.Colour = "#ffffff";
		item.Dabs = PicassoSceneText.Number( HitPosition.x, 10f ) + "," + PicassoSceneText.Number( HitPosition.y, 10f ) + "," + PicassoSceneText.Number( HitPosition.z, 10f )
			+ "," + PicassoSceneText.Number( n.x, 1000f ) + "," + PicassoSceneText.Number( n.y, 1000f ) + "," + PicassoSceneText.Number( n.z, 1000f );
		var o = HitObject();
		Spawn( item, false, o is null ? "" : o.Key, false );
	}

	// The eyedropper: the material of what was clicked goes onto everything picked
	void Eyedrop()
	{
		var go = ObjectOf( Hover );
		SetMode( Select );
		if ( go is null ) return;
		var r = go.Components.Get<ModelRenderer>( FindMode.EverythingInSelfAndDescendants );
		var material = r is null ? null : r.MaterialOverride;
		if ( material is null && r is not null && r.Model is not null ) material = r.Model.Materials.FirstOrDefault();
		var path = material is null ? "" : material.ResourcePath ?? "";
		if ( !PicassoSceneRules.SafePath( path, ".vmat" ) )
		{
			Tell( "This material can't be copied: it was made in the game, not loaded from a file." );
			return;
		}
		System.Action<PicassoSceneItem> copy = item => { item.Material = path; };
		SetEach( "Copy material", copy );
	}

	void DrawCursor( CameraComponent camera )
	{
		_lines.Begin();
		if ( HasHit )
		{
			var size = Mode == PaintMode ? BrushSize * 0.5f : Mode == StickerMode ? StickerSize : 12f;
			var width = MathF.Max( (HitPosition - camera.WorldPosition).Length * 0.0016f, 0.05f );
			_lines.Ring( HitPosition + HitNormal * 0.2f, HitNormal, size, Color.White, width, 32 );
			if ( Mode == Place ) _lines.Line( HitPosition, HitPosition + HitNormal * 24f, Color.White, width );
		}
		_lines.End();
	}

	// ---- Duplicate, delete

	/// <summary>
	/// Dresses the picked characters like you (look, clothes, paint, head; not your effects). A look fits only the body it
	/// was made on, so a character with another body than yours is made again on yours: same place, name, animation and
	/// weapon. One undo step.
	/// </summary>
	public void DressLikeYou()
	{
		var look = PicassoScenesInspector.MyLook( _scene, false );
		var source = PicassoScenesInspector.MySource( _scene );
		var model = source.Substring( 4 );
		var step = new PicassoScenesStep();
		step.Label = "Dress like you";
		step.SceneId = _system.Working;
		var again = new List<PicassoSceneItem>();
		var olds = new List<string>();
		var keys = new List<string>();
		for ( int i = 0; i < Picked.Count; i++ ) keys.Add( Picked[i] );
		for ( int i = 0; i < keys.Count; i++ )
		{
			var o = _system.ObjectOf( keys[i] );
			if ( o is null ) continue;
			var body = o.GameObject.Components.Get<SkinnedModelRenderer>( FindMode.EverythingInSelfAndDescendants );
			var path = body is not null && body.Model is not null ? body.Model.ResourcePath ?? "" : "";
			if ( PicassoCharacterBinding.Same( path, model ) )
			{
				var before = TextOf( o, "look" );
				if ( before == look ) continue;
				step.Add( o.Key, "text", "look", before, look );
				SendText( o.Key, "look", look, "" );
				continue;
			}
			var item = PicassoSceneText.ReadItem( PicassoScenesHost.FullRecord( o ) );
			if ( item.Kind != PicassoSceneRules.Npc || PicassoSceneRules.Clean( item ) != "" )
			{
				Tell( "Your look is made for your body, and this one can't take it." );
				continue;
			}
			item.Source = source;
			item.Look = look;
			item.Pinned = false;
			again.Add( item );
			olds.Add( o.Key );
		}
		if ( again.Count == 0 )
		{
			Keep( step );
			return;
		}
		// Each made again on your body first; the old one goes only once the new one stands (a refused body keeps it).
		// They join the same step as they are placed, and the last answer keeps it
		LetGo();
		var answered = new List<string>();
		for ( int i = 0; i < again.Count; i++ )
		{
			var old = olds[i];
			System.Action<string> placed = answer =>
			{
				answered.Add( answer ?? "" );
				var o = _system.ObjectOf( old );
				if ( Good( answer ) && o is not null )
				{
					var key = Id( answer );
					step.Add( key, "spawn", "", "", "" );
					step.Add( old, "delete", "", PicassoScenesHost.FullRecord( o ), "" );
					_system.Send( "op=delete;id=" + PicassoSceneText.Escape( old ) + ";", Answer() );
					Pick( key, true );
				}
				if ( answered.Count == again.Count ) Keep( step );
			};
			_system.Send( "op=spawn;scene=" + PicassoSceneText.Escape( _system.Working ) + ";sit=0;at=;item=" + PicassoSceneText.Escape( PicassoSceneText.WriteItem( again[i], true ) ) + ";", placed );
		}
	}

	public void Duplicate()
	{
		var camera = _scene.Camera;
		var aside = camera is null ? Vector3.Forward * 16f : camera.WorldRotation.Right * 16f;
		var keys = new List<string>();
		for ( int i = 0; i < Picked.Count; i++ ) keys.Add( Picked[i] );
		LetGo();
		for ( int i = 0; i < keys.Count; i++ )
		{
			var o = _system.ObjectOf( keys[i] );
			if ( o is null ) continue;
			var item = PicassoSceneText.ReadItem( PicassoScenesHost.FullRecord( o ) );
			if ( PicassoSceneRules.Clean( item ) != "" )
			{
				Tell( "This object came from the game and can't be copied." );
				continue;
			}
			item.X += aside.x;
			item.Y += aside.y;
			item.Pinned = false;
			Spawn( item, false, "", true );
		}
	}

	public void Delete()
	{
		var step = new PicassoScenesStep();
		step.Label = "Delete";
		step.SceneId = _system.Working;
		var keys = new List<string>();
		for ( int i = 0; i < Picked.Count; i++ ) keys.Add( Picked[i] );
		LetGo();
		for ( int i = 0; i < keys.Count; i++ )
		{
			var key = keys[i];
			if ( key.StartsWith( "map:" ) )
			{
				var before = RecordOf( key );
				var edit = PicassoSceneMapEdit.Read( before );
				edit.Hidden = true;
				step.Add( key, "map", "", before, edit.Write() );
				SendMap( edit.Write() );
				continue;
			}
			var o = _system.ObjectOf( key );
			if ( o is null ) continue;
			step.Add( key, "delete", "", PicassoScenesHost.FullRecord( o ), "" );
			_system.Send( "op=delete;id=" + PicassoSceneText.Escape( key ) + ";", Answer() );
		}
		Keep( step );
	}

	// ---- Undo

	void Keep( PicassoScenesStep step )
	{
		if ( step.Keys.Count == 0 ) return;
		// A finish being worked on (its panel sends a change every 0.2 s) is one step: the first before, the latest after
		var now = RealTime.Now;
		var last = _undo.Count > 0 ? _undo[_undo.Count - 1] : null;
		if ( LiveLabel( step.Label ) && last is not null && last.Label == step.Label && now - _keptAt < 2f && string.Join( ",", last.Keys ) == string.Join( ",", step.Keys ) )
		{
			_keptAt = now;
			for ( int i = 0; i < last.Afters.Count && i < step.Afters.Count; i++ ) last.Afters[i] = step.Afters[i];
			_redo.Clear();
			return;
		}
		_keptAt = now;
		_undo.Add( step );
		while ( _undo.Count > MostUndo ) _undo.RemoveAt( 0 );
		_redo.Clear();
	}

	/// <summary>Puts the picked things back as they were before Picasso changed them: one undo step, an Undo toast.</summary>
	public void BackToOriginal()
	{
		var all = new PicassoScenesStep();
		all.Label = "Back to original";
		all.SceneId = _system.Working;
		for ( int i = 0; i < Picked.Count; i++ )
		{
			var step = _system.Restore( _system.ObjectOf( Picked[i] ) );
			if ( step is null ) continue;
			for ( int j = 0; j < step.Keys.Count; j++ ) all.Add( step.Keys[j], step.Ops[j], step.Fields[j], step.Befores[j], step.Afters[j] );
		}
		if ( all.Keys.Count == 0 ) return;
		Keep( all );
		System.Action undo = Undo;
		if ( ToastHost is not null ) PicassoToasts.Show( ToastHost, "Back to original", "info", "Undo", undo );
	}

	// Changes a control sends while it is dragged (a colour, a finish, a slider): a run of them is one undo step
	static bool LiveLabel( string label ) => label == "Finish" || label == "Own effects" || label == "Tint" || label == "Light colour" || label == "Brightness" || label == "Reach" || label == "Size";

	public void Undo()
	{
		if ( _undo.Count == 0 ) return;
		var step = _undo[_undo.Count - 1];
		_undo.RemoveAt( _undo.Count - 1 );
		Play( step, true );
		_redo.Add( step );
	}

	public void Redo()
	{
		if ( _redo.Count == 0 ) return;
		var step = _redo[_redo.Count - 1];
		_redo.RemoveAt( _redo.Count - 1 );
		Play( step, false );
		_undo.Add( step );
	}

	// One step backwards (or forwards again); an object made again answers with a new key, followed in every step
	void Play( PicassoScenesStep step, bool back )
	{
		for ( int j = 0; j < step.Keys.Count; j++ )
		{
			var i = back ? step.Keys.Count - 1 - j : j;
			string op = step.Ops[i];
			var key = step.Keys[i];
			var record = back ? step.Befores[i] : step.Afters[i];
			var makes = (op == "spawn" && !back) || (op == "delete" && back);
			var removes = (op == "spawn" && back) || (op == "delete" && !back);
			if ( op == "map" ) SendMap( record );
			else if ( op == "move" ) _system.Send( "op=move;id=" + PicassoSceneText.Escape( key ) + ";item=" + PicassoSceneText.Escape( record ) + ";", Answer() );
			else if ( op == "set" ) _system.Send( "op=set;id=" + PicassoSceneText.Escape( key ) + ";item=" + PicassoSceneText.Escape( record ) + ";", Answer() );
			else if ( op == "text" ) SendText( key, step.Fields[i], record, "" );
			else if ( removes )
			{
				// Keep everything about it, to make it again on the way back
				var o = _system.ObjectOf( key );
				if ( o is null ) continue;
				var full = PicassoScenesHost.FullRecord( o );
				if ( op == "spawn" ) step.Afters[i] = full;
				else step.Befores[i] = full;
				_system.Send( "op=unlock;id=" + PicassoSceneText.Escape( key ) + ";", null );
				_system.Send( "op=delete;id=" + PicassoSceneText.Escape( key ) + ";", Answer() );
			}
			else if ( makes && record != "" )
			{
				var old = key;
				System.Action<string> made = answer =>
				{
					if ( !Good( answer ) ) return;
					var fresh = Id( answer );
					for ( int s = 0; s < _undo.Count; s++ ) _undo[s].Remap( old, fresh );
					for ( int s = 0; s < _redo.Count; s++ ) _redo[s].Remap( old, fresh );
				};
				_system.Send( "op=spawn;scene=" + PicassoSceneText.Escape( step.SceneId ) + ";sit=0;item=" + PicassoSceneText.Escape( record ) + ";", made );
			}
		}
	}

	/// <summary>The 3D context menu's rows for what is under the mouse (or the picks).</summary>
	public void Menu( PicassoContextMenu menu )
	{
		if ( Hover != "" && !Picked.Contains( Hover ) ) Pick( Hover, false );
		var first = Picked.Count > 0 ? Picked[0] : Hover;
		if ( Picked.Count == 0 && Hover == "" )
		{
			if ( !HasHit ) return;
			MenuAt = HitPosition;
			menu.AddHeading( "Here" );
			System.Action prop = () => { Ask( "prop" ); };
			System.Action character = () => { Ask( "character" ); };
			System.Action light = () => { Ask( "light" ); };
			menu.Add( "prop", "Add a prop", "", true, "", prop );
			menu.Add( "person", "Add a character", "", true, "", character );
			menu.Add( "glow", "Add a light", "", true, "", light );
			return;
		}
		System.Action move = () => { Start( PicassoTransformGizmo.Move ); };
		System.Action turn = () => { Start( PicassoTransformGizmo.Rotate ); };
		System.Action size = () => { Start( PicassoTransformGizmo.Scale ); };
		System.Action frame = FramePicked;
		System.Action duplicate = Duplicate;
		System.Action delete = Delete;
		menu.Add( "select", "Move", "G", true, "", move );
		menu.Add( "restore", "Turn", "R", true, "", turn );
		menu.Add( "size", "Size", "S", true, "", size );
		menu.Add( "frame", "Frame", "F", true, "", frame );
		var askMenu = AskMenu;
		if ( askMenu is not null ) askMenu.Invoke( menu );
		menu.AddSeparator();
		menu.Add( "duplicate", "Duplicate", "Ctrl+D", !first.StartsWith( "map:" ), "The map's own objects can't be copied", duplicate );
		menu.Add( "delete", first.StartsWith( "map:" ) ? "Hide" : "Delete", "Delete", true, "", delete );
	}

	/// <summary>The page's own rows for the picked objects (lock, freeze, animation, weapon) in the 3D context menu.</summary>
	public System.Action<PicassoContextMenu> AskMenu { get; set; }

	/// <summary>The page opens its add palette (a "prop" or "character") or places a "light" at <see cref="MenuAt"/>.</summary>
	public System.Action<string> AddAt { get; set; }

	/// <summary>The spot under the mouse when the 3D view's menu opened on nothing (where its Add rows place).</summary>
	public Vector3 MenuAt { get; private set; }

	void Ask( string what )
	{
		var add = AddAt;
		if ( add is not null ) add.Invoke( what );
	}

	/// <summary>Lets go of everything (the page closed): picks, locks, lines, outlines, a stroke under way.</summary>
	public void Clear()
	{
		EndStroke( false );
		LetGo();
		HoverOutline( null );
		Outline();
		_lines.Destroy();
	}
}
