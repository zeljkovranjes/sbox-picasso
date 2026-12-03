/// <summary>
/// Photo mode's left dock, "In the shot": you and what you add to the photo on this machine only (stand-in characters,
/// props, lights; see <see cref="PicassoPhotoSet"/>), at most a few of each, gone when photo mode closes. A row or a
/// click in the view picks one (outlined in white; a light shows a small ring); its gizmo moves, turns or sizes it
/// (drag a handle; G, R, S switch between them; while dragging X, Y, Z lock an axis, Ctrl snaps, Shift is finer and
/// Escape or a right click puts it back).
/// The picked one's panel below: a character's pose (an emote or pose, its frame, or "Pose by hand": the pose editor's
/// dots on that body, Mirror, Stand straight, Done), a light's shape, colour, brightness and reach, Duplicate and
/// Remove (Delete). Every change is one step of photo mode's undo (<see cref="Changed"/>, <see cref="Before"/>).
/// Photo mode drives it: <see cref="Step"/> each frame, presses and clicks in the view, keys, <see cref="Quiet"/>
/// while a photo or clip is taken.
/// </summary>
public sealed class PicassoPhotoSetPanel : Sandbox.UI.Panel
{
	// What is picked: a thing's index, You, or nothing
	const int PickYou = -2;
	const int PickNone = -1;
	const float RestSeconds = 0.6f;
	const float ChestHeight = 45f;

	Scene _scene;
	PicassoPoseSystem _poses;
	PicassoPhotoSet _set = new PicassoPhotoSet();
	PicassoPhotoStaging _staging;
	PicassoPoseEditor _editor;
	PicassoTransformGizmo _gizmo = new PicassoTransformGizmo();
	PicassoGizmoFrame _frame = new PicassoGizmoFrame();
	PicassoLines _gizmoLines = new PicassoLines( "Picasso photo gizmo", "" );
	PicassoLines _marks = new PicassoLines( "Picasso photo marks", "" );
	PicassoGizmoOperation _operation;
	int _hovered;
	string _operationBefore = "";
	int _version;
	int _shownVersion = -1;
	bool _rebuildWanted;
	bool _quiet;
	int _picked = PickNone;
	// What the pose editor is on (a thing's index or You), PickNone while closed
	int _posing = PickNone;
	bool _editorPressed;
	string _restLabel = "";
	string _restBefore = "";
	float _restAt;
	GameObject _outlined;
	HighlightOutline _outline;
	Sandbox.UI.Panel _list;
	Sandbox.UI.Panel _detail;
	Sandbox.UI.Label _status;
	Color _markColour = new Color( 1f, 1f, 1f, 0.7f );
	Color _edgeColour = new Color( 0f, 0f, 0f, 0.55f );

	/// <param name="origin">Where your character stood and faced when photo mode opened: the set's own frame.</param>
	public PicassoPhotoSetPanel( Scene scene, PicassoPoseSystem poses, Transform origin )
	{
		_scene = scene;
		_poses = poses;
		_staging = new PicassoPhotoStaging( scene, poses );
		_staging.Origin = origin;
		_editor = new PicassoPoseEditor( scene, poses );
		AddClass( "photo-set" );
		_list = AddChild( new PicassoPropertySection( "In the shot", true ) ).Content;
		_detail = AddChild<Sandbox.UI.Panel>( "photo-set-detail" );
		Rebuild();
	}

	/// <summary>Told after each change (its label); <see cref="Before"/> holds the set as it was.</summary>
	public System.Action<string> Changed { get; set; }

	/// <summary>The set before the last change (<see cref="Snapshot"/> text).</summary>
	public string Before { get; private set; } = "";

	/// <summary>Whether a gizmo move or a pose drag is under way (the camera stays put).</summary>
	public bool Busy => _operation is not null || _editor.Busy;

	/// <summary>Whether the pose editor is open.</summary>
	public bool Posing => _posing != PickNone;

	/// <summary>How many things are in the shot (you not counted).</summary>
	public int Count => _set.Things.Count;

	/// <summary>What is picked: a thing's index, -2 for you, -1 for nothing.</summary>
	public int Picked => _picked;

	/// <summary>The world side (for checks: what each thing is in the scene).</summary>
	public PicassoPhotoStaging Staging => _staging;

	/// <summary>The set as it is now (read it; change it through the panel).</summary>
	public PicassoPhotoSet Set => _set;

	/// <summary>The set as text: what undo keeps.</summary>
	public string Snapshot() => Json.Serialize( _set );

	/// <summary>Puts back a set kept by <see cref="Snapshot"/> (undo, redo).</summary>
	public void Load( string text )
	{
		PicassoPhotoSet set = null;
		try
		{
			set = text is null || text == "" ? new PicassoPhotoSet() : Json.Deserialize<PicassoPhotoSet>( text );
		}
		catch ( Exception )
		{
			set = null;
		}
		if ( set is null ) return;
		CancelOperation();
		if ( _posing >= 0 ) StopPosing( false );
		set.Tidy( PicassoSceneCatalog.Bodies() );
		_set = set;
		if ( _picked >= _set.Things.Count ) _picked = PickNone;
		_version++;
		_rebuildWanted = true;
	}

	/// <summary>Everything taken away (photo mode closing).</summary>
	public void Clear()
	{
		CancelOperation();
		if ( _posing != PickNone ) StopPosing( false );
		_editor.Destroy();
		Unoutline();
		_staging.Clear();
		_gizmoLines.Destroy();
		_marks.Destroy();
	}

	public override void OnDeleted()
	{
		base.OnDeleted();
		Clear();
	}

	/// <summary>While a photo or clip is taken: no gizmo, rings, dots or outline (and nothing drawn until it ends).</summary>
	public void Quiet( bool quiet )
	{
		_quiet = quiet;
		if ( !quiet ) return;
		_gizmoLines.Hide();
		_marks.Hide();
		Unoutline();
	}

	// ------------------------------------------------------------------ each frame

	/// <summary>Every frame (photo mode's): the world matches the set, poses move by <paramref name="delta"/>, the gizmo and marks are drawn.</summary>
	public void Step( float delta )
	{
		if ( _version != _shownVersion )
		{
			_shownVersion = _version;
			_staging.Show( _set );
		}
		_staging.Update( delta );
		if ( _restLabel != "" && RealTime.Now - _restAt > RestSeconds && !Input.Down( "attack1" ) ) FlushRest();
		if ( _quiet ) return;
		var camera = _scene.Camera;
		if ( camera is null || !camera.IsValid() ) return;
		if ( _posing != PickNone )
		{
			_editor.Tick();
			if ( !_editor.IsOpen ) StopPosing( false );
			else if ( _status is not null && _status.IsValid() )
			{
				var said = _editor.Status != "" ? _editor.Status : "Drag a dot to bend a joint, a hand or foot to reach. Click a hand or foot to pin it.";
				if ( _status.Text != said ) _status.Text = said;
			}
		}
		Gizmo( camera );
		Marks( camera );
		Outline();
	}

	public override void Tick()
	{
		base.Tick();
		if ( _rebuildWanted ) Rebuild();
	}

	void Gizmo( CameraComponent camera )
	{
		if ( _posing != PickNone || !Frame() )
		{
			if ( _operation is not null ) CancelOperation();
			_hovered = PicassoTransformGizmo.None;
			_gizmoLines.Hide();
			return;
		}
		if ( _operation is not null ) Write( _gizmo.Apply( _operation, _frame, camera, Mouse.Position, Input.Keyboard.Down( "ctrl" ), Input.Keyboard.Down( "shift" ) ) );
		else _hovered = _gizmo.HandleAt( _frame, camera, Mouse.Position );
		_gizmo.Draw( _gizmoLines, _frame, camera, _hovered, _operation );
	}

	// Each light's place: a small ring facing the camera (white when picked), a spot's aim as a short line
	void Marks( CameraComponent camera )
	{
		_marks.Begin();
		for ( int i = 0; i < _set.Things.Count; i++ )
		{
			var thing = _set.Things[i];
			if ( thing.Kind != PicassoPhotoThing.Light ) continue;
			var staged = _staging.At( i );
			if ( staged is null || !staged.Root.IsValid() ) continue;
			var at = staged.Root.WorldPosition;
			var size = (at - camera.WorldPosition).Length * 0.012f;
			var colour = i == _picked ? Color.White : _markColour;
			_marks.Ring( at, camera.WorldRotation.Forward, size * 1.15f, _edgeColour, size * 0.3f, 20 );
			_marks.Ring( at, camera.WorldRotation.Forward, size, colour, size * 0.2f, 20 );
			if ( thing.Shape == "spot" ) _marks.Line( at, at + staged.Root.WorldRotation.Forward * size * 4f, colour, size * 0.2f );
		}
		_marks.End();
	}

	// The picked character's or prop's outline (made once its object is there)
	void Outline()
	{
		var staged = _picked >= 0 ? _staging.At( _picked ) : null;
		GameObject wanted = null;
		if ( staged is not null && staged.Kind == PicassoPhotoThing.StandIn && staged.Body.IsValid() ) wanted = PicassoModelsStillBody.Shown( staged.Body ).GameObject;
		else if ( staged is not null && staged.Kind == PicassoPhotoThing.Prop && staged.Props is not null && staged.Props.Objects.Count > 0 ) wanted = staged.Props.Objects[0];
		if ( wanted is not null && !wanted.IsValid() ) wanted = null;
		if ( wanted == _outlined && (_outline.IsValid() || wanted is null) ) return;
		Unoutline();
		if ( wanted is null ) return;
		_outlined = wanted;
		_outline = wanted.Components.Create<HighlightOutline>();
		_outline.Color = Color.White;
		_outline.Width = 0.14f;
	}

	void Unoutline()
	{
		if ( _outline.IsValid() ) _outline.Destroy();
		_outline = null;
		_outlined = null;
	}

	// ------------------------------------------------------------------ the view's mouse and keys

	/// <summary>A press in the view; true when it is the set's (a gizmo handle, a dot of the pose being made).</summary>
	public bool Pressed( string button )
	{
		if ( button == "left" )
		{
			if ( _posing != PickNone && _editor.Hovering )
			{
				_editor.Pressed( "left" );
				_editorPressed = true;
				return true;
			}
			if ( _operation is not null )
			{
				Confirm();
				return true;
			}
			if ( _picked >= 0 && _hovered != PicassoTransformGizmo.None && Frame() )
			{
				Begin( _gizmo.Grab( _hovered, Mouse.Position, PoseOf( _set.Things[_picked] ) ) );
				return true;
			}
			return false;
		}
		if ( _operation is not null )
		{
			CancelOperation();
			return true;
		}
		if ( _editor.Busy )
		{
			_editor.Pressed( button );
			return true;
		}
		return false;
	}

	/// <summary>A press the set took came up.</summary>
	public void Released( string button )
	{
		if ( button != "left" ) return;
		if ( _editorPressed )
		{
			_editorPressed = false;
			_editor.Released( "left" );
			return;
		}
		if ( _operation is not null && _operation.FromHandle ) Confirm();
	}

	/// <summary>A click in the view (no drag): picks what is under the mouse (you included); true when it did anything.</summary>
	public bool Clicked()
	{
		var camera = _scene.Camera;
		if ( camera is null || !camera.IsValid() ) return false;
		var ray = camera.ScreenPixelToRay( Mouse.Position );
		var hit = _staging.Hit( ray );
		if ( hit < 0 && OnYou( ray ) ) hit = PickYou;
		if ( hit == PickNone && _picked == PickNone ) return false;
		// While posing, only another pick ends it
		if ( _posing != PickNone && (hit == _posing || hit == PickNone) ) return true;
		Pick( hit );
		return true;
	}

	/// <summary>How far along <paramref name="ray"/> the nearest thing in the shot is, -1 for none (the focus pick).</summary>
	public float Distance( Ray ray )
	{
		var hit = _staging.Hit( ray );
		return hit < 0 ? -1f : _staging.DistanceTo( hit, ray );
	}

	/// <summary>A key; true when the set used it.</summary>
	public bool Key( string button, bool ctrl )
	{
		if ( _posing != PickNone )
		{
			if ( ctrl && button == "z" ) return _editor.Undo() || true;
			if ( ctrl && button == "y" ) return _editor.Redo() || true;
			if ( button == "m" && !ctrl )
			{
				_editor.Mirror();
				return true;
			}
			return false;
		}
		if ( _operation is not null )
		{
			if ( button == "enter" || button == "space" ) Confirm();
			else if ( button == "x" || button == "y" || button == "z" )
			{
				var axis = button == "x" ? 0 : button == "y" ? 1 : 2;
				_operation.Axis = _operation.Axis == axis ? -1 : axis;
			}
			else return _gizmo.Type( _operation, button );
			return true;
		}
		if ( _picked < 0 || ctrl ) return false;
		if ( button == "g" || button == "r" || button == "s" )
		{
			SetMode( button == "g" ? PicassoTransformGizmo.Move : button == "r" ? PicassoTransformGizmo.Rotate : PicassoTransformGizmo.Scale );
			return true;
		}
		if ( button == "delete" )
		{
			Remove( _picked );
			return true;
		}
		return false;
	}

	/// <summary>Escape: a drag given up, the pose editor closed (its pose kept), a gizmo move put back, the pick let go; false when there was nothing.</summary>
	public bool Escape()
	{
		if ( _editor.Busy )
		{
			var key = new PicassoKey();
			key.Button = "escape";
			_editor.Key( key );
			return true;
		}
		if ( _posing != PickNone )
		{
			StopPosing( true );
			return true;
		}
		if ( _operation is not null )
		{
			CancelOperation();
			return true;
		}
		if ( _picked != PickNone )
		{
			Pick( PickNone );
			return true;
		}
		return false;
	}

	// Whether the ray meets your character
	bool OnYou( Ray ray )
	{
		var body = _poses.Body;
		if ( body is null || !body.IsValid() || !body.Enabled ) return false;
		var bounds = body.Bounds;
		return PicassoPhotoStaging.RayBox( ray, bounds.Mins, bounds.Maxs ) >= 0f;
	}

	// ------------------------------------------------------------------ the gizmo

	// The picked thing's frame: where it stands, the set's own axes
	bool Frame()
	{
		if ( _picked < 0 || _picked >= _set.Things.Count ) return false;
		var staged = _staging.At( _picked );
		if ( staged is null || !staged.Root.IsValid() ) return false;
		_frame.Pivot = staged.Root.WorldPosition;
		_frame.Axes = _staging.Origin.Rotation;
		_frame.Scale = 1f;
		if ( _set.Things[_picked].Kind == PicassoPhotoThing.Light && _gizmo.Mode == PicassoTransformGizmo.Scale ) _gizmo.Mode = PicassoTransformGizmo.Move;
		return true;
	}

	static PicassoGizmoPose PoseOf( PicassoPhotoThing thing )
	{
		var pose = new PicassoGizmoPose();
		pose.Offset = thing.At();
		pose.Turn = Rotation.From( thing.Turn() );
		pose.Size = thing.Scale;
		return pose;
	}

	void Write( PicassoGizmoPose pose )
	{
		if ( _picked < 0 || _picked >= _set.Things.Count ) return;
		var thing = _set.Things[_picked];
		var at = pose.Offset;
		if ( at.Length > PicassoPhotoSet.MostReach ) at = at.Normal * PicassoPhotoSet.MostReach;
		thing.Place( at, pose.Turn.Angles() );
		if ( thing.Kind == PicassoPhotoThing.StandIn ) thing.Scale = Math.Clamp( pose.Size, PicassoPhotoSet.LeastStandInScale, PicassoPhotoSet.MostStandInScale );
		else if ( thing.Kind == PicassoPhotoThing.Prop ) thing.Scale = Math.Clamp( pose.Size, PicassoPoseLimits.LeastPropScale, PicassoPoseLimits.MostPropScale );
		_staging.Place( _picked, thing );
	}

	void Begin( PicassoGizmoOperation operation )
	{
		_operation = operation;
		_operationBefore = Snapshot();
		_hovered = PicassoTransformGizmo.None;
	}

	void Confirm()
	{
		if ( _operation is null ) return;
		var camera = _scene.Camera;
		if ( camera is not null && camera.IsValid() && Frame() ) Write( _gizmo.Apply( _operation, _frame, camera, Mouse.Position, Input.Keyboard.Down( "ctrl" ), Input.Keyboard.Down( "shift" ) ) );
		var kind = _operation.Kind == PicassoTransformGizmo.Move ? "Move" : _operation.Kind == PicassoTransformGizmo.Rotate ? "Turn" : "Size";
		_operation = null;
		Told( kind + " " + NameOf( _picked ), _operationBefore );
	}

	void CancelOperation()
	{
		if ( _operation is null ) return;
		_operation = null;
		var set = _operationBefore;
		Load( set );
	}

	void SetMode( int mode )
	{
		if ( _operation is not null ) CancelOperation();
		_gizmo.Mode = mode;
		_rebuildWanted = true;
	}

	// ------------------------------------------------------------------ changes

	// One undo step: the change, the set put right, the world told
	void Change( string label, System.Action change )
	{
		FlushRest();
		var before = Snapshot();
		change();
		_set.Tidy( PicassoSceneCatalog.Bodies() );
		if ( _picked >= _set.Things.Count ) _picked = PickNone;
		Told( label, before );
		_rebuildWanted = true;
	}

	// A slider's change: live, one undo step once it rests
	void Rest( string label, System.Action change )
	{
		if ( _restLabel != label ) FlushRest();
		if ( _restLabel == "" )
		{
			_restLabel = label;
			_restBefore = Snapshot();
		}
		change();
		_version++;
		_restAt = RealTime.Now;
	}

	/// <summary>A slider still moving becomes its undo step now (before another change is recorded).</summary>
	public void FlushRest()
	{
		if ( _restLabel == "" ) return;
		var label = _restLabel;
		_restLabel = "";
		Told( label, _restBefore );
	}

	void Told( string label, string before )
	{
		_version++;
		if ( before == Snapshot() ) return;
		Before = before;
		var changed = Changed;
		if ( changed is not null ) changed( label );
	}

	/// <summary>Picks a thing (its index), you (-2) or nothing (-1).</summary>
	public void Pick( int index )
	{
		if ( _operation is not null ) CancelOperation();
		if ( _posing != PickNone && index != _posing ) StopPosing( true );
		_picked = index >= 0 && index < _set.Things.Count ? index : index == PickYou ? PickYou : PickNone;
		_rebuildWanted = true;
	}

	void Add( PicassoPhotoThing thing )
	{
		var why = _set.WhyNotAdd( thing.Kind );
		if ( why != "" )
		{
			PicassoToasts.Show( this, why, "error", "", null );
			return;
		}
		Change( "Add " + thing.Name, () => _set.Things.Add( thing ) );
		Pick( _set.Things.Count - 1 );
	}

	/// <summary>Adds a stand-in: <paramref name="body"/> a catalog body or <see cref="PicassoPhotoThing.You"/> for a copy of you.</summary>
	public void AddStandIn( string body, string name )
	{
		var thing = new PicassoPhotoThing();
		thing.Kind = PicassoPhotoThing.StandIn;
		thing.Body = body;
		thing.Name = name;
		// Beside you, one more step out for each one there is, alternating sides
		var n = _set.Count( PicassoPhotoThing.StandIn );
		var side = n % 2 == 0 ? 1f : -1f;
		thing.Place( new Vector3( 0f, side * 40f * (n / 2 + 1), 0f ), new Angles( 0f, 0f, 0f ) );
		if ( body == PicassoPhotoThing.You )
		{
			// The copy starts as you stand now
			thing.Emote = _poses.State.Pose is null ? _poses.State.Emote : "";
			thing.Frame = _poses.State.Frame;
			if ( _poses.State.Pose is not null ) thing.Pose = Json.Deserialize<PicassoPoseFile>( Json.Serialize( _poses.State.Pose ) );
		}
		Add( thing );
	}

	public void AddProp( PicassoPoseProp prop )
	{
		if ( prop is null || PicassoPoseLimits.PropRefusal( prop ) != "" ) return;
		var thing = new PicassoPhotoThing();
		thing.Kind = PicassoPhotoThing.Prop;
		thing.Model = prop;
		thing.Name = PicassoPoseScene.PropName( prop );
		thing.Scale = prop.Scale;
		thing.Place( new Vector3( 32f, 0f, 0f ), new Angles( 0f, 180f, 0f ) );
		Add( thing );
	}

	/// <summary>Adds a light: "point" or "spot".</summary>
	public void AddLight( string shape )
	{
		var thing = new PicassoPhotoThing();
		thing.Kind = PicassoPhotoThing.Light;
		thing.Shape = shape;
		thing.Name = shape == "spot" ? "Spot light" : "Point light";
		thing.Brightness = shape == "spot" ? 4f : 2f;
		thing.Reach = shape == "spot" ? 500f : 300f;
		// Up round you, each one a step further round (front left, front right, behind left, ...), aimed at your chest
		var n = _set.Count( PicassoPhotoThing.Light );
		var round = (30f + n * 75f) * MathF.PI / 180f;
		var at = new Vector3( MathF.Cos( round ) * 80f, MathF.Sin( round ) * 80f, 90f );
		var aim = Rotation.LookAt( new Vector3( 0f, 0f, ChestHeight ) - at, Vector3.Up ).Angles();
		thing.Place( at, aim );
		Add( thing );
	}

	void Duplicate( int index )
	{
		if ( index < 0 || index >= _set.Things.Count ) return;
		var copy = Json.Deserialize<PicassoPhotoThing>( Json.Serialize( _set.Things[index] ) );
		copy.Place( copy.At() + new Vector3( 0f, 24f, 0f ), copy.Turn() );
		Add( copy );
	}

	public void Remove( int index )
	{
		if ( index < 0 || index >= _set.Things.Count ) return;
		var name = NameOf( index );
		if ( _posing == index ) StopPosing( false );
		Pick( PickNone );
		Change( "Remove " + name, () => _set.Things.RemoveAt( index ) );
	}

	string NameOf( int index )
	{
		if ( index == PickYou ) return "you";
		if ( index < 0 || index >= _set.Things.Count ) return "";
		var name = _set.Things[index].Name ?? "";
		return name == "" ? _set.Things[index].Kind : name;
	}

	// ------------------------------------------------------------------ posing by hand

	/// <summary>Opens the pose editor on the picked character (you or a stand-in); Escape or another pick keeps the pose.</summary>
	public void PoseByHand()
	{
		if ( _picked == PickYou )
		{
			var why = _editor.WhyNot;
			if ( why != "" || !_editor.Open( null ) )
			{
				PicassoToasts.Show( this, why != "" ? why : "Your character can't be posed now", "error", "", null );
				return;
			}
			_posing = PickYou;
		}
		else
		{
			var staged = _staging.At( _picked );
			var thing = _picked >= 0 && _picked < _set.Things.Count ? _set.Things[_picked] : null;
			if ( staged is null || thing is null || !_editor.OpenOn( staged.Body, staged.Player, thing.Pose ) )
			{
				PicassoToasts.Show( this, "This character's bones can't be posed", "error", "", null );
				return;
			}
			_posing = _picked;
		}
		if ( _operation is not null ) CancelOperation();
		_gizmoLines.Hide();
		_rebuildWanted = true;
	}

	// Closes the pose editor: with <paramref name="keep"/>, the pose made stays (a stand-in's is kept in the set, yours goes to others)
	void StopPosing( bool keep )
	{
		var on = _posing;
		_posing = PickNone;
		_editorPressed = false;
		if ( keep && _editor.IsOpen )
		{
			var pose = new PicassoPoseFile();
			_editor.Write( pose );
			var staged = on >= 0 ? _staging.At( on ) : null;
			var shown = on == PickYou ? PicassoPoseSystem.Driven( _poses.Body ) : staged is not null ? PicassoPoseSystem.Driven( staged.Body ) : null;
			if ( shown is not null && shown.IsValid() && shown.Model is not null ) pose.Model = shown.Model.ResourcePath ?? "";
			PicassoPoseLimits.Tidy( pose );
			var refused = PicassoPoseLimits.Refusal( pose, false );
			if ( on == PickYou ) _poses.UsePose( pose );
			else if ( on >= 0 && on < _set.Things.Count && refused == "" )
			{
				var thing = _set.Things[on];
				Change( "Pose " + NameOf( on ) + " by hand", () =>
				{
					thing.Pose = pose;
					thing.Emote = "";
					thing.Frame = -1f;
				} );
			}
			else if ( on >= 0 )
			{
				PicassoToasts.Show( this, refused, "error", "", null );
				_staging.Repose( on );
				_version++;
			}
		}
		_editor.Close();
		// A stand-in's pose not kept: its own one again
		if ( on >= 0 && !keep )
		{
			_staging.Repose( on );
			_version++;
		}
		_rebuildWanted = true;
	}

	// ------------------------------------------------------------------ the dock

	void Rebuild()
	{
		_rebuildWanted = false;
		_status = null;
		_list.DeleteChildren( true );
		Row( PickYou, "person", "You" );
		for ( int i = 0; i < _set.Things.Count; i++ )
		{
			var thing = _set.Things[i];
			Row( i, thing.Kind == PicassoPhotoThing.StandIn ? "person" : thing.Kind == PicassoPhotoThing.Prop ? "prop" : "sun", NameOf( i ) );
		}
		System.Action add = OpenAdd;
		var button = _list.AddChild( new PicassoButton( "Add to the shot", "secondary", add ) );
		button.AddClass( "photo-set-add" );
		button.Tooltip = "Characters, props and lights for this photo only";
		Detail();
	}

	void Row( int index, string icon, string name )
	{
		var row = _list.AddChild<Sandbox.UI.Panel>( "photo-set-row" );
		row.SetClass( "picked", _picked == index );
		PicassoIcons.Add( row, icon );
		var label = row.AddChild( new Sandbox.UI.Label( name ) );
		label.AddClass( "photo-set-name" );
		PicassoText.Clip( label );
		var at = index;
		System.Action pick = () => Pick( _picked == at ? PickNone : at );
		row.AddEventListener( "onclick", pick );
	}

	void OpenAdd()
	{
		var menu = PicassoContextMenu.OpenAt( this, Mouse.Position );
		var characters = _set.WhyNotAdd( PicassoPhotoThing.StandIn );
		System.Action you = () => AddStandIn( PicassoPhotoThing.You, "Copy of you" );
		menu.Add( "person", "Copy of you", "", characters == "", characters, you );
		System.Action<PicassoContextMenu> bodies = sub =>
		{
			var paths = PicassoSceneCatalog.Bodies();
			var names = PicassoSceneCatalog.BodyNames();
			for ( int i = 0; i < paths.Length && i < names.Length; i++ )
			{
				var path = paths[i];
				var name = names[i];
				var model = Model.Load( path );
				if ( model is null || model.IsError ) continue;
				System.Action addBody = () => AddStandIn( path, name );
				sub.Add( "person", name, "", characters == "", characters, addBody );
			}
		};
		menu.AddSubmenu( "person", "Character", bodies );
		var props = _set.WhyNotAdd( PicassoPhotoThing.Prop );
		System.Action<PicassoPoseProp> picked = AddProp;
		System.Action prop = () => PicassoPosePropBrowser.Open( this, _poses, picked );
		menu.Add( "prop", "Prop", "", props == "", props, prop );
		var lights = _set.WhyNotAdd( PicassoPhotoThing.Light );
		System.Action point = () => AddLight( "point" );
		menu.Add( "sun", "Point light", "", lights == "", lights, point );
		System.Action spot = () => AddLight( "spot" );
		menu.Add( "sun", "Spot light", "", lights == "", lights, spot );
	}

	// The picked one's controls
	void Detail()
	{
		_detail.DeleteChildren( true );
		if ( _picked == PickNone ) return;
		var section = _detail.AddChild( new PicassoPropertySection( _picked == PickYou ? "You" : NameOf( _picked ), true ) );
		var content = section.Content;
		if ( _posing != PickNone )
		{
			_status = content.AddChild( new Sandbox.UI.Label( "" ) );
			_status.AddClass( "photo-help" );
			var tools = content.AddChild<Sandbox.UI.Panel>( "photo-set-tools" );
			System.Action mirror = () => _editor.Mirror();
			tools.AddChild( new PicassoIconButton( "mirror", "Mirror left and right", "M", mirror ) );
			System.Action straight = () => _editor.Reset();
			tools.AddChild( new PicassoIconButton( "reset", "Stand straight", "", straight ) );
			System.Action undo = () => _editor.Undo();
			tools.AddChild( new PicassoIconButton( "undo", "Undo", "Ctrl+Z", undo ) );
			System.Action redo = () => _editor.Redo();
			tools.AddChild( new PicassoIconButton( "redo", "Redo", "Ctrl+Y", redo ) );
			System.Action done = () => StopPosing( true );
			var keep = content.AddChild( new PicassoButton( "Keep this pose", "secondary", done ) );
			keep.Tooltip = "Escape does the same";
			return;
		}
		if ( _picked == PickYou )
		{
			YouPose( section );
			return;
		}
		var thing = _set.Things[_picked];
		if ( thing.Kind != PicassoPhotoThing.Light || thing.Shape == "spot" ) Modes( content, thing.Kind != PicassoPhotoThing.Light );
		if ( thing.Kind == PicassoPhotoThing.StandIn ) StandInPose( section, thing );
		else if ( thing.Kind == PicassoPhotoThing.Light ) LightControls( section, thing );
		var foot = content.AddChild<Sandbox.UI.Panel>( "photo-set-foot" );
		var index = _picked;
		System.Action duplicate = () => Duplicate( index );
		var copy = foot.AddChild( new PicassoIconButton( "duplicate", "Duplicate", "", duplicate ) );
		var why = _set.WhyNotAdd( thing.Kind );
		if ( why != "" ) copy.SetEnabled( false, why );
		System.Action remove = () => Remove( index );
		var removing = foot.AddChild( new PicassoButton( "Remove", "destructive", remove ) );
		removing.Tooltip = "Remove from the shot (Delete)";
	}

	// Move, turn and size (keys G, R, S)
	void Modes( Sandbox.UI.Panel content, bool sizes )
	{
		var modes = content.AddChild( new PicassoSegmented() );
		modes.AddClass( "photo-set-modes" );
		modes.Add( "0", "Move", "", "Drag the arrows to move it (G)" );
		modes.Add( "1", "Turn", "", "Drag the rings to turn it (R)" );
		if ( sizes ) modes.Add( "2", "Size", "", "Drag the boxes to size it (S)" );
		modes.Set( _gizmo.Mode.ToString(), false );
		System.Action<string> picked = value => SetMode( value.ToInt( 0 ) );
		modes.Changed = picked;
	}

	void YouPose( PicassoPropertySection section )
	{
		var pick = section.Add( new PicassoPropertyRow( "Pose", "dropdown" ) );
		var list = PoseList( pick );
		list.Set( _poses.State.Pose is not null && _poses.State.Pose.Name != "" ? PicassoPosePrefs.SavedId( _poses.State.Pose.Name ) : _poses.State.Emote, false );
		System.Action<string> picked = id =>
		{
			if ( id == "" ) _poses.Stop();
			else PicassoEmoteWheelInput.PlaySlot( _poses, id );
			_rebuildWanted = true;
		};
		list.Changed = picked;
		if ( _poses.Mine.Active && _poses.Mine.Emote is not null )
		{
			var frame = section.Add( new PicassoPropertyRow( "Frame", "slider" ) );
			frame.SetTip( "Holds the emote at this moment" );
			var scrub = frame.AddSlider();
			scrub.DisplayScale = 100f;
			scrub.Decimals = 0;
			scrub.Unit = "%";
			scrub.Set( _poses.Mine.Frame, false );
			System.Action<float> scrubbed = t =>
			{
				if ( _poses.Mine.Active ) _poses.Mine.SetFrame( t );
			};
			scrub.Changed = scrubbed;
		}
		PoseByHand( section );
	}

	void StandInPose( PicassoPropertySection section, PicassoPhotoThing thing )
	{
		var pick = section.Add( new PicassoPropertyRow( "Pose", "dropdown" ) );
		var list = PoseList( pick );
		if ( thing.Pose is not null ) list.Add( "hand", "Posed by hand" );
		list.Set( thing.Pose is not null ? "hand" : thing.Emote, false );
		System.Action<string> picked = id =>
		{
			if ( id == "hand" ) return;
			Change( "Pose " + thing.Name, () =>
			{
				thing.Emote = id;
				thing.Pose = null;
				thing.Frame = -1f;
			} );
		};
		list.Changed = picked;
		var emote = thing.Pose is null && PicassoPosePrefs.SavedName( thing.Emote ) == "" ? _poses.Catalog.Find( thing.Emote ) : null;
		if ( emote is not null && !emote.IsPose )
		{
			var frame = section.Add( new PicassoPropertyRow( "Frame", "slider" ) );
			frame.SetTip( "Holds the emote at this moment; double-click to let it play" );
			var scrub = frame.AddSlider();
			scrub.DisplayScale = 100f;
			scrub.Decimals = 0;
			scrub.Unit = "%";
			scrub.Default = 0f;
			scrub.Set( thing.Frame < 0f ? 0f : thing.Frame, false );
			System.Action<float> scrubbed = t => Rest( "Frame", () => thing.Frame = t <= 0f ? -1f : t );
			scrub.Changed = scrubbed;
		}
		PoseByHand( section );
	}

	PicassoDropdown PoseList( PicassoPropertyRow row )
	{
		var list = row.AddDropdown();
		list.Add( "", "Standing" );
		foreach ( var emote in _poses.Catalog.All ) list.Add( emote.Id, emote.Name );
		foreach ( var saved in _poses.Library.Poses ) list.Add( PicassoPosePrefs.SavedId( saved.Name ), saved.Name );
		list.Default = "";
		return list;
	}

	void PoseByHand( PicassoPropertySection section )
	{
		System.Action start = PoseByHand;
		var button = section.Content.AddChild( new PicassoButton( "Pose by hand", "secondary", start ) );
		button.Tooltip = "Drag its joints in the view, as in the pose editor";
	}

	void LightControls( PicassoPropertySection section, PicassoPhotoThing thing )
	{
		var shape = section.Add( new PicassoPropertyRow( "Light", "dropdown" ) );
		var shapes = shape.AddDropdown();
		shapes.Add( "point", "Point: all round" );
		shapes.Add( "spot", "Spot: a cone" );
		shapes.Default = "point";
		shapes.Set( thing.Shape, false );
		System.Action<string> shaped = value => Change( "Light shape", () =>
		{
			thing.Shape = value;
			thing.Name = value == "spot" ? "Spot light" : "Point light";
		} );
		shapes.Changed = shaped;
		var colour = section.Add( new PicassoPropertyRow( "Colour", "dropdown" ) );
		var colours = colour.AddDropdown();
		for ( int i = 0; i < PicassoPhotoSet.ColourCount; i++ ) colours.Add( PicassoPhotoSet.ColourAt( i ), PicassoPhotoSet.ColourNameAt( i ) );
		colours.Default = PicassoPhotoSet.ColourAt( 0 );
		colours.Set( thing.Colour, false );
		System.Action<string> coloured = value => Change( "Light colour", () => thing.Colour = value );
		colours.Changed = coloured;
		LightSlider( section, "Brightness", 0f, PicassoPhotoSet.MostBrightness, 2f, "", thing.Brightness, v => thing.Brightness = v );
		LightSlider( section, "Reach", PicassoPhotoSet.LeastLightReach, PicassoPhotoSet.MostLightReach, 300f, " in", thing.Reach, v => thing.Reach = v );
	}

	void LightSlider( PicassoPropertySection section, string title, float min, float max, float byDefault, string unit, float value, System.Action<float> set )
	{
		var row = section.Add( new PicassoPropertyRow( title, "slider" ) );
		var slider = row.AddSlider();
		slider.Min = min;
		slider.Max = max;
		slider.Default = byDefault;
		slider.Decimals = unit == "" ? 1 : 0;
		slider.Unit = unit;
		slider.Set( value, false );
		System.Action<float> moved = v => Rest( title, () => set( v ) );
		slider.Changed = moved;
	}
}
