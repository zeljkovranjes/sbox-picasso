/// <summary>
/// The props of the pose being edited (the editor panel's Props section): a row per prop (its name, what it rides,
/// More: Attach to ▸, Animation ▸ for a prop with bones, Duplicate, Remove with Undo), Add a prop (the
/// <see cref="PicassoPosePropBrowser"/>), at most <see cref="PicassoPoseLimits.MostProps"/>. A prop picked in its
/// row or clicked in the world gets the Dresser's gizmo: drag its handles, or G, R, S to move, turn or size it with the
/// mouse (X, Y, Z for an axis, Ctrl snaps, Shift finer, Enter keeps, Escape puts it back). Each change is one step of
/// its own undo list (Ctrl+Z / Ctrl+Y while a prop is picked).
/// </summary>
public sealed class PicassoPoseScene : Sandbox.UI.Panel
{
	const float ClickPixels = 5f;
	string[] Anchors = new string[] { "", "hand_R", "hand_L", "head", "spine_2", "pelvis", "ankle_R", "ankle_L" };
	string[] AnchorNames = new string[] { "The ground", "Right hand", "Left hand", "Head", "Chest", "Hips", "Right foot", "Left foot" };

	Scene _scene;
	PicassoPoseSystem _poses;
	List<PicassoPoseProp> _props = new List<PicassoPoseProp>();
	PicassoPoseProps _shown = new PicassoPoseProps();
	PicassoTransformGizmo _gizmo = new PicassoTransformGizmo();
	PicassoGizmoFrame _frame = new PicassoGizmoFrame();
	PicassoLines _lines = new PicassoLines( "Picasso prop gizmo", PicassoLines.StudioTag );
	PicassoGizmoOperation _operation;
	PicassoUndoHistory _history = new PicassoUndoHistory();
	PicassoPropertySection _section;
	int _hovered;
	string _before = "";
	bool _picking;
	Vector2 _pressedAt;
	string _shownKey = "";

	public PicassoPoseScene( Scene scene, PicassoPoseSystem poses, PicassoPoseFile start )
	{
		_scene = scene;
		_poses = poses;
		AddClass( "pose-scene" );
		if ( start is not null )
			foreach ( var prop in start.Props ) _props.Add( Copy( prop ) );
		_section = AddChild( new PicassoPropertySection( "Props", _props.Count > 0 ) );
		Rebuild();
	}

	/// <summary>The prop picked (its place in the list), -1 for none.</summary>
	public int Picked { get; private set; } = -1;

	/// <summary>Whether a gizmo operation is under way.</summary>
	public bool Busy => _operation is not null;

	/// <summary>Puts the scene's props into <paramref name="pose"/>.</summary>
	public void WriteInto( PicassoPoseFile pose )
	{
		pose.Props.Clear();
		foreach ( var prop in _props ) pose.Props.Add( Copy( prop ) );
	}

	/// <summary>Takes the props away (the editor closed).</summary>
	public void Clear()
	{
		_shown.Clear();
		_lines.Destroy();
	}

	public override void OnDeleted()
	{
		base.OnDeleted();
		Clear();
	}

	public override void Tick()
	{
		base.Tick();
		var body = _poses.Body;
		if ( body is null || !body.IsValid() || body.Model is null ) return;
		var key = Json.Serialize( _props );
		if ( key != _shownKey )
		{
			_shownKey = key;
			_shown.Show( body, _poses.RigOf( body.Model ), _props, key );
		}
		_shown.Update();
		Gizmo();
	}

	// ------------------------------------------------------------------ the world (the page routes these here first)

	/// <summary>A mouse button over the world; true when the props took it.</summary>
	public bool Pressed( string button )
	{
		if ( _operation is not null )
		{
			if ( button == "left" ) Confirm();
			else Cancel();
			return true;
		}
		// Right-click a prop: its menu (Remove first)
		if ( button == "right" )
		{
			var under = PropAt();
			if ( under < 0 ) return false;
			Pick( under );
			RowMenu( under );
			return true;
		}
		if ( button != "left" ) return false;
		if ( _hovered != PicassoTransformGizmo.None && Frame() )
		{
			Begin( _gizmo.Grab( _hovered, Mouse.Position, Pose() ) );
			return true;
		}
		var hit = PropAt();
		if ( hit < 0 )
		{
			if ( Picked < 0 ) return false;
			Pick( -1 );
			return false;
		}
		_picking = true;
		_pressedAt = Mouse.Position;
		Pick( hit );
		return true;
	}

	public bool Released( string button )
	{
		if ( button != "left" ) return false;
		if ( _operation is not null && _operation.FromHandle )
		{
			Confirm();
			return true;
		}
		var was = _picking;
		_picking = false;
		return was;
	}

	/// <summary>A key; true when used (only while a prop is picked).</summary>
	public bool Key( PicassoKey key )
	{
		if ( Picked < 0 ) return false;
		var name = key.Button;
		if ( key.Ctrl && name == "z" ) return Restore( _history.Undo() ) || true;
		if ( key.Ctrl && name == "y" ) return Restore( _history.Redo() ) || true;
		if ( _operation is not null )
		{
			if ( name == "escape" ) Cancel();
			else if ( name == "enter" || name == "space" ) Confirm();
			else if ( name == "x" || name == "y" || name == "z" )
			{
				var axis = name == "x" ? 0 : name == "y" ? 1 : 2;
				_operation.Axis = _operation.Axis == axis ? -1 : axis;
			}
			else return _gizmo.Type( _operation, name );
			return true;
		}
		if ( name == "g" || name == "r" || name == "s" )
		{
			if ( !Frame() ) return true;
			var operation = new PicassoGizmoOperation();
			operation.Kind = name == "g" ? PicassoTransformGizmo.Move : name == "r" ? PicassoTransformGizmo.Rotate : PicassoTransformGizmo.Scale;
			operation.StartMouse = Mouse.Position;
			operation.Start = Pose();
			Begin( operation );
			return true;
		}
		if ( name == "delete" )
		{
			Remove( Picked );
			return true;
		}
		if ( name == "escape" )
		{
			Pick( -1 );
			return true;
		}
		return false;
	}

	// ------------------------------------------------------------------ rows

	void Rebuild()
	{
		var rows = _section.Content;
		rows.DeleteChildren( true );
		for ( int i = 0; i < _props.Count; i++ ) Row( rows, i );
		if ( _props.Count == 0 ) rows.AddChild( new Sandbox.UI.Label( "Chairs, cups, guitars: props from the game, your mounted games and sbox.game, posed with you. Only you see them unless shown in play." ) ).AddClass( "picasso-hint" );
		System.Action add = () => PicassoPosePropBrowser.Open( this, _poses, AddProp );
		var button = rows.AddChild( new PicassoButton( "Add a prop", "secondary", add ) );
		if ( _props.Count >= PicassoPoseLimits.MostProps ) button.SetEnabled( false, "A scene holds at most " + PicassoPoseLimits.MostProps + " props" );
	}

	void Row( Sandbox.UI.Panel rows, int index )
	{
		var prop = _props[index];
		var row = rows.AddChild<Sandbox.UI.Panel>( "pose-prop" );
		row.SetClass( "selected", Picked == index );
		var label = row.AddChild( new Sandbox.UI.Label( PropName( prop ) ) );
		label.AddClass( "pose-prop-name" );
		PicassoText.Clip( label );
		row.AddChild( new Sandbox.UI.Label( AnchorName( prop.Bone ) ) ).AddClass( "pose-prop-anchor" );
		var go = index < _shown.Objects.Count ? _shown.Objects[index] : null;
		if ( go is null ) row.AddChild( new Sandbox.UI.Label( "Loading" ) ).AddClass( "pose-prop-anchor" );
		// A click on the row picks the prop; one on its ... button only opens the menu (the row would pick it and
		// build its list again under the menu)
		System.Action<Sandbox.UI.PanelEvent> pick = e =>
		{
			for ( var p = e.Target; p is not null && p != row; p = p.Parent )
				if ( p.HasClass( "pose-prop-more" ) ) return;
			Pick( index );
		};
		row.AddEventListener( "onclick", pick );
		System.Action more = () => RowMenu( index );
		row.AddChild( new PicassoIconButton( "more", "More", "", more ) ).AddClass( "pose-prop-more" );
		System.Action<Sandbox.UI.PanelEvent> right = e => RowMenu( index );
		row.AddEventListener( "onrightclick", right );
	}

	void RowMenu( int index )
	{
		if ( index < 0 || index >= _props.Count ) return;
		var menu = PicassoContextMenu.OpenAt( this, Mouse.Position );
		System.Action<PicassoContextMenu> attach = sub =>
		{
			for ( int a = 0; a < Anchors.Length; a++ )
			{
				var anchor = Anchors[a];
				System.Action put = () => Change( "Attach to " + AnchorName( anchor ), () =>
				{
					_props[index].Bone = anchor;
					_props[index].Place( Vector3.Zero, new Angles( 0f, 0f, 0f ) );
				} );
				sub.Add( "prop", AnchorNames[a], "", _props[index].Bone != anchor, "It is there", put );
			}
		};
		// Remove and Duplicate first: the submenus after them open beside their row as the mouse passes over it
		System.Action remove = () => Remove( index );
		menu.Add( "delete", "Remove", "Delete", true, "", remove );
		System.Action duplicate = () => Change( "Duplicate prop", () =>
		{
			var copy = Copy( _props[index] );
			copy.Place( copy.At() + new Vector3( 0f, 8f, 0f ), copy.Turn() );
			_props.Insert( index + 1, copy );
		} );
		menu.Add( "duplicate", "Duplicate", "", _props.Count < PicassoPoseLimits.MostProps, "A scene holds at most " + PicassoPoseLimits.MostProps + " props", duplicate );
		menu.AddSubmenu( "prop", "Attach to", attach );
		var go = index < _shown.Objects.Count ? _shown.Objects[index] : null;
		var skinned = go is not null && go.IsValid() ? go.GetComponent<SkinnedModelRenderer>() : null;
		if ( skinned is not null )
		{
			System.Action<PicassoContextMenu> animations = sub =>
			{
				var count = 0;
				System.Action none = () => Change( "No animation", () => _props[index].Sequence = "" );
				sub.Add( "reset", "None", "", _props[index].Sequence != "", "", none );
				foreach ( var sequence in skinned.Sequence.SequenceNames )
				{
					if ( count++ >= 24 || sequence.Length > 64 ) break;
					var name = sequence;
					System.Action hold = () => Change( "Animation " + name, () =>
					{
						_props[index].Sequence = name;
						_props[index].Frame = 0.5f;
					} );
					sub.Add( "play", name, "", _props[index].Sequence != name, "Held now", hold );
				}
			};
			menu.AddSubmenu( "play", "Animation", animations );
			if ( _props[index].Sequence != "" )
				for ( int f = 0; f <= 4; f++ )
				{
					var at = f / 4f;
					System.Action frame = () => Change( "Frame", () => _props[index].Frame = at );
					menu.Add( "pause", "Hold at " + (f * 25) + "%", "", true, "", frame );
				}
		}
	}

	void AddProp( PicassoPoseProp prop )
	{
		if ( _props.Count >= PicassoPoseLimits.MostProps || PicassoPoseLimits.PropRefusal( prop ) != "" ) return;
		Change( "Add " + PropName( prop ), () =>
		{
			// In front of the character, on the ground
			prop.Place( new Vector3( 24f, 0f, 0f ), new Angles( 0f, 180f, 0f ) );
			_props.Add( prop );
		} );
		Pick( _props.Count - 1 );
		_section.SetOpen( true );
	}

	void Remove( int index )
	{
		if ( index < 0 || index >= _props.Count ) return;
		var name = PropName( _props[index] );
		Change( "Remove " + name, () => _props.RemoveAt( index ) );
		Pick( -1 );
		System.Action undo = () => Restore( _history.Undo() );
		PicassoToasts.Show( this, "Removed " + name, "ok", "Undo", undo );
	}

	void Pick( int index )
	{
		if ( _operation is not null ) Cancel();
		Picked = index >= 0 && index < _props.Count ? index : -1;
		Rebuild();
	}

	void Change( string label, System.Action change )
	{
		var before = Json.Serialize( _props );
		change();
		_history.Record( label, before, Json.Serialize( _props ) );
		Rebuild();
	}

	bool Restore( string snapshot )
	{
		if ( snapshot is null ) return false;
		var props = Json.Deserialize<List<PicassoPoseProp>>( snapshot );
		if ( props is null ) return false;
		_props = props;
		if ( Picked >= _props.Count ) Picked = -1;
		Rebuild();
		return true;
	}

	// ------------------------------------------------------------------ the gizmo

	void Gizmo()
	{
		var camera = _scene.Camera;
		if ( camera is null || !camera.IsValid() || !Frame() )
		{
			if ( _operation is not null ) Cancel();
			_hovered = PicassoTransformGizmo.None;
			_lines.Hide();
			return;
		}
		if ( _operation is not null ) Write( _gizmo.Apply( _operation, _frame, camera, Mouse.Position, Input.Keyboard.Down( "ctrl" ), Input.Keyboard.Down( "shift" ) ) );
		else _hovered = _gizmo.HandleAt( _frame, camera, Mouse.Position );
		_lines.Begin();
		_gizmo.Draw( _lines, _frame, camera, _hovered, _operation );
		_lines.End();
	}

	// The picked prop's frame: its place, its anchor's axes
	bool Frame()
	{
		if ( Picked < 0 || Picked >= _props.Count || Picked >= _shown.Objects.Count ) return false;
		var go = _shown.Objects[Picked];
		var body = _poses.Body;
		if ( go is null || !go.IsValid() || body is null || !body.IsValid() ) return false;
		_frame.Pivot = go.WorldPosition;
		_frame.Axes = Anchor( _props[Picked] ).Rotation;
		_frame.Scale = body.WorldScale.x;
		return true;
	}

	Transform Anchor( PicassoPoseProp prop )
	{
		var body = _poses.Body;
		var rig = _poses.RigOf( body.Model );
		if ( prop.Bone != "" && rig is not null && body.SceneModel is not null )
		{
			var name = rig.BoneForRole.Invoke( prop.Bone );
			var at = name == "" ? -1 : rig.Skeleton.IndexOf( name );
			if ( at >= 0 ) return body.SceneModel.GetBoneWorldTransform( at );
		}
		return body.WorldTransform;
	}

	PicassoGizmoPose Pose()
	{
		var prop = _props[Picked];
		var pose = new PicassoGizmoPose();
		pose.Offset = prop.At();
		pose.Turn = Rotation.From( prop.Turn() );
		pose.Size = prop.Scale;
		return pose;
	}

	void Write( PicassoGizmoPose pose )
	{
		if ( Picked < 0 ) return;
		var prop = _props[Picked];
		var at = pose.Offset;
		// Within reach of the character
		if ( at.Length > PicassoPoseLimits.MostPropReach ) at = at.Normal * PicassoPoseLimits.MostPropReach;
		prop.Place( at, pose.Turn.Angles() );
		prop.Scale = Math.Clamp( pose.Size, PicassoPoseLimits.LeastPropScale, PicassoPoseLimits.MostPropScale );
	}

	void Begin( PicassoGizmoOperation operation )
	{
		_operation = operation;
		_before = Json.Serialize( _props );
		_hovered = PicassoTransformGizmo.None;
	}

	void Confirm()
	{
		var camera = _scene.Camera;
		if ( camera is not null && Frame() ) Write( _gizmo.Apply( _operation, _frame, camera, Mouse.Position, Input.Keyboard.Down( "ctrl" ), Input.Keyboard.Down( "shift" ) ) );
		var kind = _operation.Kind == PicassoTransformGizmo.Move ? "Move" : _operation.Kind == PicassoTransformGizmo.Rotate ? "Turn" : "Size";
		_operation = null;
		_history.Record( kind + " prop", _before, Json.Serialize( _props ) );
	}

	void Cancel()
	{
		_operation = null;
		Restore( _before );
	}

	// The prop under the mouse: the nearest whose bounds' screen circle holds it
	int PropAt()
	{
		var camera = _scene.Camera;
		if ( camera is null ) return -1;
		var mouse = Mouse.Position;
		var best = -1;
		var bestDistance = float.MaxValue;
		for ( int i = 0; i < _shown.Objects.Count; i++ )
		{
			var go = _shown.Objects[i];
			if ( go is null || !go.IsValid() ) continue;
			var bounds = go.GetBounds();
			var centre = bounds.Center;
			if ( Vector3.Dot( camera.WorldRotation.Forward, centre - camera.WorldPosition ) <= 0f ) continue;
			var at = camera.PointToScreenPixels( centre );
			var edge = camera.PointToScreenPixels( centre + camera.WorldRotation.Right * (bounds.Size.Length * 0.5f) );
			var radius = MathF.Max( 12f, (edge - at).Length );
			if ( (at - mouse).Length > radius ) continue;
			var distance = (centre - camera.WorldPosition).Length;
			if ( distance < bestDistance )
			{
				bestDistance = distance;
				best = i;
			}
		}
		return best;
	}

	string AnchorName( string bone )
	{
		for ( int a = 0; a < Anchors.Length; a++ )
			if ( Anchors[a] == bone ) return AnchorNames[a];
		return bone;
	}

	/// <summary>"chair02a" from its path or package.</summary>
	public static string PropName( PicassoPoseProp prop )
	{
		if ( prop.Package != "" ) return prop.Package;
		var path = prop.Model;
		var start = path.LastIndexOf( '/' ) + 1;
		var end = path.LastIndexOf( '.' );
		// A mounted game's model keeps its own extension inside (props_vents/vent_small.mdl.vmdl)
		if ( end > start && path.Substring( start, end - start ).EndsWith( ".mdl" ) ) end -= 4;
		return end > start ? path.Substring( start, end - start ).Replace( "_", " " ) : path;
	}

	static PicassoPoseProp Copy( PicassoPoseProp prop ) => Json.Deserialize<PicassoPoseProp>( Json.Serialize( prop ) );
}
