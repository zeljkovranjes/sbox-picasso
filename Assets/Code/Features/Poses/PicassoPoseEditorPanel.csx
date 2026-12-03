/// <summary>
/// The pose editor's panel in the Poses window (editing itself is on your character in the 3D view): what to do (or
/// what a drag is doing), the tools (back to the poses, Mirror, Stand straight, Look at, and Pins: a popover with a
/// labelled switch per hand and foot), the name, Shape (open: Start from a saved pose, Blend towards another), Face
/// (folded: the common expressions), All expressions (folded: every morph your model has, 10 a page), and Props in the
/// scene. Undo and Redo are the window's. Footer: Use (holds it on your character), Save pose (keeps it for this
/// character with a picture). A slider's moves become one undo step once it rests.
/// </summary>
public sealed class PicassoPoseEditorPanel : Sandbox.UI.Panel
{
	const float SliderRestSeconds = 0.6f;
	const int MorphsPerPage = 10;
	// The common expressions first (ARKit names the citizen's face has)
	string[] BasicMorphs = new string[] { "mouthSmileLeft", "mouthSmileRight", "jawOpen", "eyeBlinkLeft", "eyeBlinkRight", "browInnerUp", "mouthFrownLeft", "mouthFrownRight" };

	Scene _scene;
	PicassoPoseSystem _poses;
	PicassoPoseEditor _editor;
	PicassoPoseThumbs _thumbs;
	Sandbox.UI.Panel _footer;
	Sandbox.UI.Panel _tools;
	PicassoPoseFile _start;
	int _savedIndex;
	System.Action _done;
	Sandbox.UI.Label _status;
	PicassoIconButton _look;
	PicassoIconButton _pinsButton;
	List<PicassoToggle> _pins = new List<PicassoToggle>();
	PicassoPopover _pinsPopover;
	Sandbox.UI.TextEntry _name;
	PicassoPropertySection _advanced;
	PicassoPoseScene _props;
	int _morphPage;
	int _versionShown = -1;
	// A slider's moves waiting to become one undo step
	string _sliderLabel = "";
	string _sliderBefore = "";
	float _sliderAt;
	// Blend: the pose it started from and the one it goes to
	string _blendFrom = "";
	PicassoPoseFile _blendTo;
	PicassoSlider _blendSlider;
	// Saving: the picture is drawn a frame or two later
	PicassoPoseFile _saving;

	/// <param name="tools">Where its tools go (the window's strip, under the title).</param>
	/// <param name="footer">Where Use pose and Save pose go (the window's footer).</param>
	public PicassoPoseEditorPanel( Scene scene, PicassoPoseSystem poses, PicassoPoseEditor editor, PicassoPoseThumbs thumbs, Sandbox.UI.Panel tools, Sandbox.UI.Panel footer, PicassoPoseFile start, int savedIndex, System.Action done )
	{
		_scene = scene;
		_poses = poses;
		_editor = editor;
		_thumbs = thumbs;
		_footer = footer;
		_tools = tools;
		_start = start;
		_savedIndex = savedIndex;
		_done = done;
		AddClass( "pose-editor" );
		Build();
	}

	/// <summary>The scene's props (the page routes world clicks and keys to them first).</summary>
	public PicassoPoseScene Props => _props;

	public override void Tick()
	{
		base.Tick();
		if ( !_editor.IsOpen ) return;
		var status = _editor.Status != "" ? _editor.Status
			: _editor.LookMode ? "Click where the head should look."
			: "Drag a dot to bend a joint, a hand or foot to reach. Click a hand or foot to pin it.";
		if ( _status.Text != status ) _status.Text = status;
		if ( _sliderLabel != "" && RealTime.Now - _sliderAt > SliderRestSeconds && !Input.Down( "attack1" ) ) FlushSlider();
		if ( _editor.Version != _versionShown )
		{
			_versionShown = _editor.Version;
			_look.Active = _editor.LookMode;
			ShowPins();
		}
		if ( _saving is not null && _thumbs.PictureReady() ) FinishSave();
	}

	void Build()
	{
		_status = AddChild( new Sandbox.UI.Label( "" ) );
		_status.AddClass( "picasso-hint" );
		_status.AddClass( "pose-status" );

		var tools = _tools;
		tools.DeleteChildren( true );
		System.Action back = Leave;
		tools.AddChild( new PicassoIconButton( "arrow-left", "Back to poses", "Esc", back ) ).AddClass( "pose-back" );
		System.Action mirror = () => _editor.Mirror();
		tools.AddChild( new PicassoIconButton( "mirror", "Mirror left and right", "M", mirror ) );
		System.Action reset = () => _editor.Reset();
		tools.AddChild( new PicassoIconButton( "reset", "Stand straight", "", reset ) );
		System.Action look = () =>
		{
			_editor.LookMode = !_editor.LookMode;
			_look.Active = _editor.LookMode;
		};
		_look = tools.AddChild( new PicassoIconButton( "look", "Look at: click a point", "", look ) );
		System.Action pins = OpenPins;
		_pinsButton = tools.AddChild( new PicassoIconButton( "pin", "Pins: hands and feet that stay put", "", pins ) );

		// The name, first: Save needs it
		var naming = AddChild<Sandbox.UI.Panel>( "pose-name-field" );
		_name = naming.AddChild( new Sandbox.UI.TextEntry() );
		_name.AddClass( "picasso-field" );
		_name.MaxLength = PicassoPoseLimits.MostName;
		_name.Placeholder = "Name this pose";
		_name.Text = _start is not null ? _start.Name : "";

		// Start from and blend: your saved poses
		var library = _poses.Library;
		var shape = AddChild( new PicassoPropertySection( "Shape", true ) );
		if ( library.Poses.Count > 0 )
		{
			var from = shape.Add( new PicassoPropertyRow( "Start from", "dropdown" ) );
			from.SetTip( "Takes a saved pose whole (one undo step)" );
			var fromList = from.AddDropdown();
			fromList.Add( "", "Pick a pose" );
			for ( int i = 0; i < library.Poses.Count; i++ ) fromList.Add( i.ToString(), library.Poses[i].Name );
			fromList.Set( "", false );
			System.Action<string> took = value =>
			{
				var at = value.ToInt( -1 );
				if ( at >= 0 && at < library.Poses.Count ) _editor.Take( library.Poses[at], "Start from " + library.Poses[at].Name );
			};
			fromList.Changed = took;

			var blend = shape.Add( new PicassoPropertyRow( "Blend towards", "dropdown" ) );
			blend.SetTip( "Pick a pose, then slide from yours (0%) to it (100%)" );
			var blendList = blend.AddDropdown();
			blendList.Add( "", "Pick a pose" );
			for ( int i = 0; i < library.Poses.Count; i++ ) blendList.Add( i.ToString(), library.Poses[i].Name );
			blendList.Set( "", false );
			var amount = shape.Add( new PicassoPropertyRow( "Blend", "slider" ) );
			_blendSlider = amount.AddSlider();
			_blendSlider.DisplayScale = 100f;
			_blendSlider.Decimals = 0;
			_blendSlider.Unit = "%";
			System.Action<string> blendPicked = value =>
			{
				FlushSlider();
				var at = value.ToInt( -1 );
				_blendTo = at >= 0 && at < library.Poses.Count ? library.Poses[at] : null;
				_blendFrom = _editor.Snapshot();
				_blendSlider.Set( 0f, false );
			};
			blendList.Changed = blendPicked;
			System.Action<float> blended = t =>
			{
				if ( _blendTo is null ) return;
				if ( _blendFrom == "" ) _blendFrom = _editor.Snapshot();
				Slid( "Blend", () => _editor.BlendLive( _blendFrom.Substring( 0, _blendFrom.IndexOf( '\n' ) ), _blendTo, t ) );
			};
			_blendSlider.Changed = blended;
		}
		else shape.Content.AddChild( new Sandbox.UI.Label( "Save poses to start from them or blend between them." ) ).AddClass( "picasso-hint" );

		// The face
		var names = _editor.MorphNames;
		var face = AddChild( new PicassoPropertySection( "Face", false ) );
		if ( names.Count == 0 ) face.Content.AddChild( new Sandbox.UI.Label( "This model's face has no expressions." ) ).AddClass( "picasso-hint" );
		foreach ( var basic in BasicMorphs )
			if ( names.Contains( basic ) ) MorphRow( face, basic );
		if ( names.Count > 0 )
		{
			_advanced = AddChild( new PicassoPropertySection( "All expressions", false ) );
			FillAdvanced();
		}

		// Props in the scene
		_props = AddChild( new PicassoPoseScene( _scene, _poses, _start ) );

		_footer.DeleteChildren( true );
		_footer.AddChild<Sandbox.UI.Panel>( "pose-foot-spacer" );
		System.Action use = () =>
		{
			FlushSlider();
			_poses.UsePose( Made() );
			PicassoToasts.Show( this, "Holding it on your character", "ok", "", null );
		};
		var useButton = _footer.AddChild( new PicassoButton( "Use pose", "secondary", use ) );
		useButton.Tooltip = "Holds it on your character without saving";
		System.Action save = Save;
		_footer.AddChild( new PicassoButton( _savedIndex >= 0 ? "Save changes" : "Save pose", "primary", save ) );
	}

	// The back arrow: back to the poses list, the scene's props cleared
	void Leave()
	{
		FlushSlider();
		_props.Clear();
		var done = _done;
		done();
	}

	void MorphRow( PicassoPropertySection section, string name )
	{
		var row = section.Add( new PicassoPropertyRow( MorphTitle( name ), "slider" ) );
		var slider = row.AddSlider();
		slider.DisplayScale = 100f;
		slider.Decimals = 0;
		slider.Unit = "%";
		slider.Set( _editor.MorphOf( name ), false );
		System.Action<float> moved = weight => Slid( "Face", () => _editor.SetMorph( name, weight ) );
		slider.Changed = moved;
	}

	void FillAdvanced()
	{
		_advanced.Content.DeleteChildren( true );
		_advanced.Rows.Clear();
		var names = _editor.MorphNames;
		names.Sort( string.CompareOrdinal );
		var pages = Math.Max( 1, (names.Count + MorphsPerPage - 1) / MorphsPerPage );
		_morphPage = Math.Clamp( _morphPage, 0, pages - 1 );
		for ( int i = _morphPage * MorphsPerPage; i < Math.Min( names.Count, (_morphPage + 1) * MorphsPerPage ); i++ ) MorphRow( _advanced, names[i] );
		if ( pages <= 1 ) return;
		var pager = _advanced.Content.AddChild( new PicassoPager() );
		pager.Set( _morphPage, pages );
		System.Action<int> turned = page =>
		{
			_morphPage = page;
			FillAdvanced();
		};
		pager.Changed = turned;
	}

	// The Pins popover: a labelled toggle per hand and foot; a pinned one stays put while you drag the rest
	void OpenPins()
	{
		if ( _pinsPopover is not null && _pinsPopover.IsOpen )
		{
			_pinsPopover.Close();
			return;
		}
		_pinsPopover = PicassoPopover.Below( _pinsButton );
		_pinsPopover.StyleSheet.Load( "/Code/Features/Poses/PicassoPoses.scss" );
		_pinsPopover.AddClass( "pose-pins" );
		_pinsPopover.AddChild( new Sandbox.UI.Label( "Pins" ) ).AddClass( "popover-title" );
		_pins.Clear();
		string[] ends = new string[] { "Left hand", "Right hand", "Left foot", "Right foot" };
		for ( int i = 0; i < ends.Length; i++ )
		{
			var end = i;
			var row = _pinsPopover.AddChild( new PicassoPropertyRow( ends[i], "toggle" ) );
			var toggle = row.AddToggle();
			System.Action<bool> pinned = on =>
			{
				if ( _editor.Editing is not null ) _editor.SetPinned( end, on );
			};
			toggle.Changed = pinned;
			_pins.Add( toggle );
		}
		_pinsPopover.AddChild( new Sandbox.UI.Label( "A pinned hand or foot stays put while you drag the rest." ) ).AddClass( "picasso-hint" );
		ShowPins();
	}

	// The pins as they are: the toggles (when open) and the Pins icon lit while any is pinned
	void ShowPins()
	{
		var editing = _editor.Editing;
		var any = false;
		for ( int i = 0; i < 4; i++ )
		{
			var on = editing is not null && editing.IsPinned( i );
			any = any || on;
			if ( i < _pins.Count && _pins[i].IsValid() && _pins[i].Value != on ) _pins[i].Set( on, false );
		}
		_pinsButton.Active = any;
	}

	// "mouthSmileLeft" reads "Mouth smile left"
	static string MorphTitle( string name )
	{
		var text = "";
		for ( int i = 0; i < name.Length; i++ )
		{
			var c = name[i];
			if ( i > 0 && char.IsUpper( c ) ) text += " " + char.ToLowerInvariant( c );
			else text += i == 0 ? char.ToUpperInvariant( c ) : c;
		}
		return text.Replace( "_", " " );
	}

	// A slider moved: live, and one undo step once it rests
	void Slid( string label, System.Action change )
	{
		if ( _sliderLabel != label ) FlushSlider();
		if ( _sliderLabel == "" )
		{
			_sliderLabel = label;
			_sliderBefore = _editor.Snapshot();
		}
		change();
		_sliderAt = RealTime.Now;
	}

	void FlushSlider()
	{
		if ( _sliderLabel == "" ) return;
		_editor.Record( _sliderLabel, _sliderBefore );
		if ( _sliderLabel == "Blend" ) _blendFrom = _editor.Snapshot();
		_sliderLabel = "";
	}

	// The pose as made, with its name, props and the games they need
	PicassoPoseFile Made()
	{
		var pose = new PicassoPoseFile();
		_editor.Write( pose );
		pose.Name = (_name.Text ?? "").Trim();
		if ( _start is not null )
		{
			pose.Base = _start.Base;
			pose.BaseFrame = _start.BaseFrame;
		}
		_props.WriteInto( pose );
		PicassoPoseLimits.Tidy( pose );
		return pose;
	}

	void Save()
	{
		FlushSlider();
		var pose = Made();
		if ( pose.Name == "" )
		{
			PicassoToasts.Show( this, "Name it first.", "error", "", null );
			_name.Focus();
			return;
		}
		var why = PicassoPoseLimits.Refusal( pose, false );
		if ( why != "" )
		{
			PicassoToasts.Show( this, why, "error", "", null );
			return;
		}
		// The picture first (a frame or two): the pose on a stand-in of your body; without one it is kept without
		_saving = pose;
		if ( !_thumbs.Picture( _poses, _poses.Body, pose ) ) FinishSave();
	}

	void FinishSave()
	{
		var pose = _saving;
		_saving = null;
		pose.Picture = _thumbs.LastPicture;
		if ( _savedIndex >= 0 && _savedIndex < _poses.Library.Poses.Count )
		{
			_poses.Replace( _savedIndex, pose );
			PicassoToasts.Show( this, "Saved " + pose.Name, "ok", "", null );
			return;
		}
		var at = _poses.Save( pose );
		if ( at < 0 )
		{
			PicassoToasts.Show( this, "It couldn't be kept: you have " + PicassoPoseLibrary.MostPoses + " poses, or it breaks a limit.", "error", "", null );
			return;
		}
		_savedIndex = at;
		System.Action undo = () => _poses.Undo();
		PicassoToasts.Show( this, "Saved " + pose.Name + " for this character", "ok", "Undo", undo );
	}
}
