/// <summary>
/// The View model page in the menu's page frame: while it is open your view model (arms and weapon, exactly as the
/// game shows them in first person) stands on the studio stage in place of your character, the camera round it, so
/// every change is seen live; View: First person (or F) looks through your eyes in the studio instead, the page
/// docked left. In reading order:
/// - the held weapon, View (Orbit, First person), and "Only for this weapon" (its own settings in place of the ones
///   every weapon takes);
/// - Presets (Default, Classic, Minimal, Competitive);
/// - Position (open): field of view, forward, left, up, size;
/// - Tilt and Motion (folded): pitch, yaw, roll; bob, sway, lag;
/// - Show: hide the arms, hide the view model (the crosshair stays);
/// - Arms (folded): colour and finish, kept for this arms model only;
/// - Effects (folded): your hand effects on the arms;
/// - Skins: Original and your saved ones (click to use, right-click or ⋯ for Rename, Save over, Publish, Delete with Undo).
/// Footer: Reset to original (secondary), Save as skin (primary). The code icon opens the appearance code at the view
/// model. Nothing here is sent to anyone: your view model is yours alone.
/// </summary>
public sealed class PicassoViewModelPage : Sandbox.UI.Panel
{
	const string StyleSheetPath = "/Code/Features/ViewModel/PicassoViewModelPage.scss";
	const string ControlsPath = "/Code/Core/Controls/PicassoControls.scss";
	const string Kind = "viewmodel";

	Scene _scene;
	PicassoViewModelSystem _system;
	PicassoPageFrame _frame;
	Sandbox.UI.Panel _body;
	string _query = "";
	string _key = "";
	int _versionShown = -1;
	int _renaming = -1;
	string _armsShown = "";
	List<PicassoPropertySection> _sections = new List<PicassoPropertySection>();
	List<Sandbox.UI.Panel> _skinRows = new List<Sandbox.UI.Panel>();
	List<string> _skinNames = new List<string>();
	PicassoSegmented _presets;
	Sandbox.UI.Label _presetHint;
	PicassoSegmented _view;
	bool _eyeShown;

	public PicassoViewModelPage( Scene scene )
	{
		_scene = scene;
		_system = scene.GetSystem<PicassoViewModelSystem>();
		StyleSheet.Load( ControlsPath );
		StyleSheet.Load( StyleSheetPath );
		AddClass( "picasso-viewmodel" );

		_frame = AddChild( new PicassoPageFrame( "View model", "Search settings and skins" ) );
		_body = _frame.Body;
		System.Action fold = () => PicassoMenuSection.Fold( this );
		_frame.AddClose( fold );
		System.Action openCode = OpenCode;
		_frame.Tools.AddChild( new PicassoIconButton( "code", "Edit as code", "", openCode ) );
		System.Action<string> searched = query =>
		{
			_query = query;
			Filter();
		};
		_frame.SearchChanged = searched;
		World = new PicassoWorldInput();
		System.Action<PicassoKey> key = Key;
		World.Key = key;
		Rebuild();
	}

	/// <summary>The page takes the mouse over all of it.</summary>
	public Sandbox.UI.Panel MouseOwner => this;

	/// <summary>No clicks on the world are used; F switches between the stage and first person.</summary>
	public PicassoWorldInput World { get; private set; }

	/// <summary>Go back: a rename in progress first, then first person back to the stage; false when there is nothing to go back from.</summary>
	public bool Back()
	{
		if ( _renaming >= 0 )
		{
			_renaming = -1;
			Rebuild();
			return true;
		}
		if ( _system is null || !_system.EyeView ) return false;
		_system.EyeView = false;
		return true;
	}

	public override void Tick()
	{
		base.Tick();
		if ( _system is null ) return;
		// Another weapon in your hands, other arms, or a change from elsewhere (code, the workshop): shown again
		// (the page's own edits keep the version they made: a slider isn't rebuilt under the mouse)
		if ( _system.HeldKey != _key || _system.ArmsModel != _armsShown || (_system.Version != _versionShown && _renaming < 0) ) Rebuild();
		if ( _system.EyeView != _eyeShown )
		{
			_eyeShown = _system.EyeView;
			_view?.Set( _eyeShown ? "eye" : "orbit", false );
		}
	}

	// F: first person in the studio, or back to the stage
	void Key( PicassoKey key )
	{
		if ( key.Button != "f" || key.Ctrl || key.Alt || key.Shift || _system is null || _key == "" ) return;
		key.Used = true;
		_system.EyeView = !_system.EyeView;
	}

	void OpenCode()
	{
		var code = _scene.GetSystem<PicassoAppearanceCodeSystem>();
		if ( code is not null ) code.Open( "viewmodel" );
	}

	// ------------------------------------------------------------------ building

	void Rebuild()
	{
		_key = _system is null ? "" : _system.HeldKey;
		_armsShown = _system is null ? "" : _system.ArmsModel;
		_versionShown = _system is null ? 0 : _system.Version;
		_view = null;
		_sections.Clear();
		_skinRows.Clear();
		_skinNames.Clear();
		_body.DeleteChildren( true );
		_frame.Footer.DeleteChildren( true );
		if ( _system is null ) return;

		var look = _system.Look;
		var own = look.Own( _key );
		var settings = look.For( _key );

		WeaponRow( own is not null );
		PresetRow();

		var position = Section( "Position", true );
		var fov = SliderRow( position, "Field of view", "°", PicassoViewModelSettings.MinFov, PicassoViewModelSettings.MaxFov, 1f, 0,
			_system.GameFov > 0f ? _system.GameFov : 90f, settings.Fov == 0f ? (_system.GameFov > 0f ? _system.GameFov : 90f) : settings.Fov,
			"Its own, apart from your view's; double-click: the weapon's own" );
		System.Action<float> setFov = v =>
		{
			var target = Target();
			var game = _system.GameFov > 0f ? _system.GameFov : 90f;
			target.Fov = MathF.Abs( v - game ) < 0.01f ? 0f : v;
			Edited();
		};
		fov.Changed = setFov;
		var most = PicassoViewModelSettings.MostOffset;
		System.Action<float> setForward = v => { Target().Forward = v; Edited(); };
		SliderRow( position, "Forward", " in", -most, most, 0.05f, 2, 0f, settings.Forward, "Inches towards (or away from) where you look" ).Changed = setForward;
		System.Action<float> setLeft = v => { Target().Left = v; Edited(); };
		SliderRow( position, "Left", " in", -most, most, 0.05f, 2, 0f, settings.Left, "Inches to the left; negative is right" ).Changed = setLeft;
		System.Action<float> setUp = v => { Target().Up = v; Edited(); };
		SliderRow( position, "Up", " in", -most, most, 0.05f, 2, 0f, settings.Up, "Inches up; negative is down" ).Changed = setUp;
		System.Action<float> setScale = v => { Target().Scale = v; Edited(); };
		SliderRow( position, "Size", "", PicassoViewModelSettings.MinScale, PicassoViewModelSettings.MaxScale, 0.01f, 2, 1f, settings.Scale, "1 is as made" ).Changed = setScale;

		var tilt = Section( "Tilt", false );
		var turn = PicassoViewModelSettings.MostTilt;
		System.Action<float> setPitch = v => { Target().Pitch = v; Edited(); };
		SliderRow( tilt, "Pitch", "°", -turn, turn, 0.5f, 1, 0f, settings.Pitch, "Muzzle down (positive) or up" ).Changed = setPitch;
		System.Action<float> setYaw = v => { Target().Yaw = v; Edited(); };
		SliderRow( tilt, "Yaw", "°", -turn, turn, 0.5f, 1, 0f, settings.Yaw, "Turned left (positive) or right" ).Changed = setYaw;
		System.Action<float> setRoll = v => { Target().Roll = v; Edited(); };
		SliderRow( tilt, "Roll", "°", -turn, turn, 0.5f, 1, 0f, settings.Roll, "Canted" ).Changed = setRoll;

		var motion = Section( "Motion", false );
		var motionMost = PicassoViewModelSettings.MostMotion;
		System.Action<float> setBob = v => { Target().Bob = v; Edited(); };
		SliderRow( motion, "Bob", "", 0f, motionMost, 0.05f, 2, 1f, settings.Bob, "With your stride: 1 the game's own, 0 none" ).Changed = setBob;
		System.Action<float> setSway = v => { Target().Sway = v; Edited(); };
		SliderRow( motion, "Sway", "", 0f, motionMost, 0.05f, 2, 1f, settings.Sway, "As you turn: 1 the game's own, 0 none" ).Changed = setSway;
		System.Action<float> setLag = v => { Target().Lag = v; Edited(); };
		SliderRow( motion, "Lag", "", 0f, 1f, 0.01f, 2, 0f, settings.Lag, "How far it trails a turn: 0 none" ).Changed = setLag;

		var show = Section( "Show", true );
		var ownArmsRow = show.Add( new PicassoPropertyRow( "Model's own arms", Kind ) );
		var ownArms = ownArmsRow.AddToggle();
		ownArms.Set( look.ModelArms, false );
		ownArmsRow.SetHint( "Your picked model's arms where it has them; off: the stock hands" );
		System.Action<bool> setOwnArms = on => { look.ModelArms = on; Edited(); };
		ownArms.Changed = setOwnArms;
		var armsRow = show.Add( new PicassoPropertyRow( "Hide arms", Kind ) );
		var hideArms = armsRow.AddToggle();
		hideArms.Set( settings.HideArms, false );
		armsRow.SetHint( "The weapon only" );
		System.Action<bool> setHideArms = on => { Target().HideArms = on; Edited(); };
		hideArms.Changed = setHideArms;
		var hideRow = show.Add( new PicassoPropertyRow( "Hide view model", Kind ) );
		var hide = hideRow.AddToggle();
		hide.Set( settings.Hide, false );
		hideRow.SetHint( "Nothing in your hands; the crosshair stays" );
		System.Action<bool> setHide = on => { Target().Hide = on; Edited(); };
		hide.Changed = setHide;

		ArmsSection( look );
		EffectsSection( look );
		SkinsSection();

		System.Action reset = ResetToOriginal;
		var resetButton = _frame.Footer.AddChild( new PicassoButton( "Reset to original", "secondary", reset ) );
		resetButton.SetEnabled( !look.IsOriginal(), "It is the game's own already" );
		System.Action saveAs = () => StartSaveAs();
		_frame.Footer.AddChild( new PicassoButton( "Save as skin", "primary", saveAs ) );
		Filter();
	}

	// The weapon in your hands and whether it keeps its own settings
	void WeaponRow( bool own )
	{
		var name = _system.HeldName();
		var head = _body.AddChild<Sandbox.UI.Panel>( "vm-weapon" );
		head.AddChild( new Sandbox.UI.Label( "Holding" ) ).AddClass( "vm-caption" );
		head.AddChild( new Sandbox.UI.Label( name == "" ? "Nothing" : name ) ).AddClass( "vm-weapon-name" );
		// Whose settings the page edits, at the row's right end
		var scope = head.AddChild( new Sandbox.UI.Label( own && _key != "" ? "Its own settings" : "Every weapon" ) );
		scope.AddClass( "vm-caption" );
		scope.AddClass( "vm-scope" );
		if ( _key == "" )
		{
			Hint( _body, "Hold a weapon to see your view model; the settings below go on every weapon." );
			return;
		}
		ViewRow();
		var row = _body.AddChild( new PicassoPropertyRow( "Only for this weapon", Kind ) );
		var toggle = row.AddToggle();
		toggle.Set( own, false );
		row.SetHint( own ? "The " + name + " keeps these; other weapons take the rest" : "Off: these settings go on every weapon" );
		System.Action<bool> flip = on =>
		{
			_system.Look.SetOwn( _key, on );
			_system.Changed();
			Rebuild();
		};
		toggle.Changed = flip;
	}

	// How the stage shows it: round your view model, or through your eyes (F)
	void ViewRow()
	{
		var row = _body.AddChild( new PicassoPropertyRow( "View", Kind ) );
		_view = new PicassoSegmented();
		row.AddControl( _view );
		_view.Add( "orbit", "Orbit", "camera", "Your arms and weapon on the stage; drag to turn round them" );
		_view.Add( "eye", "First person", "look", "Through your eyes, as in play, in the studio; drag to look round" );
		_eyeShown = _system.EyeView;
		_view.Set( _eyeShown ? "eye" : "orbit", false );
		row.SetHint( "F switches; Escape goes back to the stage" );
		System.Action<string> pick = value => { _system.EyeView = value == "eye"; };
		_view.Changed = pick;
	}

	void PresetRow()
	{
		var row = _body.AddChild( new PicassoPropertyRow( "Preset", Kind ) );
		row.AddClass( "stacked" );
		_presets = new PicassoSegmented();
		row.AddControl( _presets );
		foreach ( var preset in _system.Presets.All ) _presets.Add( preset.Name, preset.Name, "", preset.Summary );
		var shown = _system.Presets.Matching( _system.Look.For( _key ) );
		_presets.Set( shown is null ? "" : shown.Name, false );
		_presetHint = _body.AddChild( new Sandbox.UI.Label( shown is null ? "Your own settings" : shown.Summary ) );
		_presetHint.AddClass( "picasso-hint" );
		System.Action<string> pick = name =>
		{
			var preset = _system.Presets.Find( name );
			if ( preset is null ) return;
			// A weapon with its own settings takes the preset alone; else every weapon does
			if ( _system.Look.Own( _key ) is not null ) _system.Look.Own( _key ).Settings = preset.Settings.Copy();
			else _system.UsePreset( name );
			_system.Changed();
			Rebuild();
		};
		_presets.Changed = pick;
	}

	void ArmsSection( PicassoViewModelLook look )
	{
		var section = Section( "Arms", false );
		var arms = look.Arms;
		var model = _system.ArmsModel;
		var note = "";
		if ( model == "" ) note = "No arms in view: hold a weapon in first person to colour them";
		else if ( _system.ArmsElsewhere ) note = "Arms made for " + PicassoCharacterName.Of( arms.Model ) + ": settings still apply";
		if ( note != "" ) Hint( section.Content, note ).AddClass( "warning" );
		else if ( _system.ModelArmsShown ) Hint( section.Content, "Your model's own arms (" + PicassoCharacterName.Of( model ) + "): colour and finish are kept for this model" );

		var colourRow = section.Add( new PicassoPropertyRow( "Colour", Kind ) );
		var colour = new PicassoWeaponColour( true );
		colourRow.AddControl( colour );
		colour.Set( arms.Fits( model ) ? arms.Colour : "" );
		colourRow.SetHint( "Over their own colours; these arms only" );
		System.Action<string> setColour = hex =>
		{
			ArmsFor( model ).Colour = hex ?? "";
			Edited();
		};
		colour.Changed = setColour;

		var finishRow = section.Add( new PicassoPropertyRow( "Finish", Kind ) );
		var finish = finishRow.AddDropdown();
		finish.Add( "", "None" );
		foreach ( var each in new PicassoFinishes().All ) finish.Add( each.Name, each.Name );
		finish.Set( arms.Fits( model ) ? arms.Finish : "", false );
		var inert = _system.ArmsInert;
		finishRow.SetHint( inert != "" ? inert : "Made from the arms' own material, keeping its detail" );
		if ( inert != "" ) finishRow.AddClass( "inert" );
		System.Action<string> setFinish = name =>
		{
			ArmsFor( model ).Finish = name ?? "";
			Edited();
		};
		finish.Changed = setFinish;
		Hint( section.Content, "Your body paint stays on your body: the arms are their own model, with their own textures, so paint made for your character can't line up on them." );
	}

	// The arms look, made for the arms shown now (another model's is replaced: it couldn't show here)
	PicassoViewModelArms ArmsFor( string model )
	{
		var arms = _system.Look.Arms;
		if ( !arms.Fits( model ) )
		{
			arms.Colour = "";
			arms.Finish = "";
		}
		arms.Model = model ?? "";
		return arms;
	}

	void EffectsSection( PicassoViewModelLook look )
	{
		var section = Section( "Effects", look.Effects.Count > 0 );
		var effects = _scene.GetSystem<PicassoEffectsSystem>();
		if ( effects is null ) return;
		Hint( section.Content, $"Your hand effects on the arms, at most {PicassoViewModelLook.MostEffects}; only you see them" );
		var parts = new PicassoEffectParts();
		var shown = 0;
		for ( int i = 0; i < effects.EffectCount; i++ )
		{
			var name = effects.EffectName( i );
			var part = parts.Of( effects.EffectSource( i ) );
			var on = look.Effects.Contains( name );
			if ( !on && part != "hands" && part != "arms" ) continue;
			shown++;
			var row = section.Add( new PicassoPropertyRow( name, Kind ) );
			var toggle = row.AddToggle();
			toggle.Set( on, false );
			var why = on ? _system.EffectNote( name ) : "";
			row.SetHint( why != "" ? why : "On the " + part );
			string effectName = name;
			System.Action<bool> flip = wear =>
			{
				var names = _system.Look.Effects;
				if ( wear && !names.Contains( effectName ) )
				{
					if ( names.Count >= PicassoViewModelLook.MostEffects )
					{
						PicassoToasts.Show( this, $"At most {PicassoViewModelLook.MostEffects} effects on the arms", "error", "", null );
						Rebuild();
						return;
					}
					names.Add( effectName );
				}
				if ( !wear ) names.Remove( effectName );
				_system.Changed();
			};
			toggle.Changed = flip;
		}
		if ( shown == 0 ) Hint( section.Content, "None of your effects is on the hands: make one in Effects (Joint.LeftHand, Joint.RightHand)." );
	}

	// ------------------------------------------------------------------ skins

	void SkinsSection()
	{
		// Not filtered as a section: its rows are, by name
		var section = _body.AddChild( new PicassoPropertySection( "Skins", true ) );
		var list = section.Content.AddChild<Sandbox.UI.Panel>( "vm-skins" );
		SkinRow( list, -1, "Original", _system.Look.IsOriginal() );
		for ( int i = 0; i < _system.SkinCount(); i++ )
			SkinRow( list, i, _system.SkinName( i ), _system.Using == _system.SkinName( i ) );
	}

	void SkinRow( Sandbox.UI.Panel list, int index, string name, bool used )
	{
		var row = list.AddChild<Sandbox.UI.Panel>( "list-row" );
		row.SetClass( "selected", used );
		_skinRows.Add( row );
		_skinNames.Add( name.ToLowerInvariant() );
		if ( index >= 0 && index == _renaming )
		{
			var entry = row.AddChild( new Sandbox.UI.TextEntry() );
			entry.AddClass( "picasso-field" );
			entry.Text = name;
			System.Action<Sandbox.UI.PanelEvent> done = e =>
			{
				if ( _renaming != index ) return;
				_renaming = -1;
				_system.RenameSkin( index, entry.Text );
				Rebuild();
			};
			entry.AddEventListener( "onsubmit", done );
			entry.AddEventListener( "onblur", done );
			entry.Focus();
			return;
		}

		row.AddChild( new Sandbox.UI.Label( name ) ).AddClass( "row-text" );
		if ( index < 0 ) row.AddChild( new Sandbox.UI.Label( "The game's own" ) ).AddClass( "row-value" );
		System.Action use = () => UseSkin( index );
		row.AddEventListener( "onclick", use );
		if ( index < 0 ) return;
		System.Action rename = () =>
		{
			_renaming = index;
			Rebuild();
		};
		row.AddEventListener( "ondoubleclick", rename );
		System.Action more = () => SkinMenu( index );
		row.AddChild( new PicassoIconButton( "more", "More", "", more ) ).AddClass( "row-more" );
		System.Action<Sandbox.UI.PanelEvent> right = e => SkinMenu( index );
		row.AddEventListener( "onrightclick", right );
	}

	void SkinMenu( int index )
	{
		var menu = PicassoContextMenu.OpenAt( this, Mouse.Position );
		System.Action use = () => UseSkin( index );
		menu.Add( "check", "Use", "Click", true, "", use );
		System.Action rename = () =>
		{
			_renaming = index;
			Rebuild();
		};
		menu.Add( "edit", "Rename", "Double-click", true, "", rename );
		System.Action update = () =>
		{
			_system.UpdateSkin( index );
			PicassoToasts.Show( this, "Saved over " + _system.SkinName( index ), "ok", "", null );
		};
		menu.Add( "save", "Save what you wear over it", "", true, "", update );
		System.Action publish = () => Publish( "viewmodel", index.ToString() );
		var offline = PicassoWorkshopSystem.OfflineWhy();
		menu.Add( "upload", "Publish to the workshop", "", offline == "", offline, publish );
		menu.AddSeparator();
		System.Action remove = () => DeleteSkin( index );
		menu.Add( "delete", "Delete", "", true, "", remove );
	}

	void UseSkin( int index )
	{
		var before = _system.CurrentCode();
		var usingBefore = _system.Using;
		if ( index < 0 ) _system.UseOriginal();
		else _system.UseSkin( index );
		System.Action undo = () =>
		{
			_system.SetCode( before );
			_system.Library.Using = usingBefore;
		};
		PicassoToasts.Show( this, (index < 0 ? "Original" : _system.SkinName( index )) + " is on", "ok", "Undo", undo );
		Rebuild();
	}

	void DeleteSkin( int index )
	{
		var gone = _system.DeleteSkin( index );
		if ( gone is null ) return;
		System.Action undo = () => _system.RestoreSkin( gone, index );
		PicassoToasts.Show( this, "Deleted " + gone.Name, "ok", "Undo", undo );
		Rebuild();
	}

	void StartSaveAs()
	{
		var index = _system.SaveAs( "View model " + (_system.SkinCount() + 1) );
		if ( index < 0 )
		{
			PicassoToasts.Show( this, $"You have {PicassoViewModelLibrary.MostSkins} skins: delete one first", "error", "", null );
			return;
		}
		_renaming = index;
		Rebuild();
	}

	void ResetToOriginal()
	{
		var before = _system.CurrentCode();
		_system.UseOriginal();
		System.Action undo = () => _system.SetCode( before );
		PicassoToasts.Show( this, "Back to the game's own view model", "ok", "Undo", undo );
		Rebuild();
	}

	void Publish( string kind, string choice )
	{
		var menu = _scene.GetAllComponents<PicassoMenu>().FirstOrDefault();
		if ( menu is null ) return;
		menu.OpenPublish( kind, choice );
	}

	// ------------------------------------------------------------------ helpers

	// The settings being edited: the held weapon's own when it has them, else every weapon's
	PicassoViewModelSettings Target() => _system.Look.For( _key );

	// A change from a control: shown at once, saved soon; the page isn't rebuilt under the control
	void Edited()
	{
		_system.Changed();
		_versionShown = _system.Version;
		var shown = _system.Presets.Matching( Target() );
		_presets?.Set( shown is null ? "" : shown.Name, false );
		if ( _presetHint is not null ) _presetHint.Text = shown is null ? "Your own settings" : shown.Summary;
	}

	PicassoPropertySection Section( string title, bool open )
	{
		var section = _body.AddChild( new PicassoPropertySection( title, open ) );
		_sections.Add( section );
		return section;
	}

	PicassoSlider SliderRow( PicassoPropertySection section, string title, string unit, float min, float max, float step, int decimals, float start, float value, string hint )
	{
		var row = section.Add( new PicassoPropertyRow( title, Kind ) );
		var slider = row.AddSlider();
		slider.Min = min;
		slider.Max = max;
		slider.Step = step;
		slider.Decimals = decimals;
		slider.Unit = unit;
		slider.Default = start;
		slider.Set( value, false );
		if ( hint != "" ) row.SetHint( hint );
		return slider;
	}

	Sandbox.UI.Label Hint( Sandbox.UI.Panel into, string text )
	{
		var label = into.AddChild( new Sandbox.UI.Label( text ) );
		label.AddClass( "picasso-hint" );
		return label;
	}

	void Filter()
	{
		foreach ( var section in _sections ) section.SetClass( "hidden", section.Filter( _query ) == 0 && !section.Title.ToLowerInvariant().Contains( _query ) );
		for ( int i = 0; i < _skinRows.Count; i++ ) _skinRows[i].SetClass( "hidden", _query != "" && !_skinNames[i].Contains( _query ) && !"skins".Contains( _query ) );
	}
}
