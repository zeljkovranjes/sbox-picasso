/// <summary>
/// The View model page in the menu's page frame: while it is open your view model (arms and weapon, exactly as the
/// game shows them in first person) stands on the studio stage in place of your character, the camera round it, so
/// every change is seen live; the header's camera icon (or F) looks through your eyes in the studio instead, the page
/// docked left. In reading order:
/// - a help line: what to do next (the held weapon's name in it);
/// - Looks: one row of the presets (Default, Classic, Minimal, Competitive) and your saved skins after them (click to
///   use; a skin: double-click renames, right-click for Rename, Save over, Publish, Delete with Undo);
/// - Basic (open): field of view, size, forward, left, up;
/// - Advanced (folded, flat with small headings): Tilt, Motion, Show (your model's arms, hide arms, hide everything),
///   Arms (colour and finish, kept for this arms model only) and Effects (your hand effects on the arms).
/// Footer: "Apply to: Every weapon | This weapon" while a weapon is held (its own settings in place of the ones every
/// weapon takes), then Reset (secondary) and Save as skin (primary, named in place). The … menu holds the code
/// (the appearance code at the view model) and the skin in use. Nothing here is sent to anyone: your view model is
/// yours alone.
/// </summary>
public sealed class PicassoViewModelPage : Sandbox.UI.Panel
{
	const string StyleSheetPath = "/Code/Features/ViewModel/PicassoViewModelPage.scss";
	const string ControlsPath = "/Code/Core/Controls/PicassoControls.scss";
	const string Kind = "viewmodel";
	const string LooksWords = "looks skins presets";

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
	List<Sandbox.UI.Label> _subheads = new List<Sandbox.UI.Label>();
	Sandbox.UI.Panel _looksBlock;
	List<Sandbox.UI.Panel> _lookChips = new List<Sandbox.UI.Panel>();
	List<string> _lookValues = new List<string>();
	List<string> _lookNames = new List<string>();
	Sandbox.UI.Label _lookHint;
	PicassoIconButton _eyeButton;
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
		System.Action toggleEye = ToggleEye;
		_eyeButton = _frame.Tools.AddChild( new PicassoIconButton( "camera", "First person", "F", toggleEye ) );
		System.Action<PicassoContextMenu> fillMore = FillMore;
		_frame.AddMore( fillMore );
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
		if ( _system.EyeView != _eyeShown ) ShowEye();
	}

	// F: first person in the studio, or back to the stage
	void Key( PicassoKey key )
	{
		if ( key.Button != "f" || key.Ctrl || key.Alt || key.Shift || _system is null || _key == "" ) return;
		key.Used = true;
		_system.EyeView = !_system.EyeView;
	}

	void ToggleEye()
	{
		if ( _system is null || _key == "" ) return;
		_system.EyeView = !_system.EyeView;
	}

	// The camera icon: lit while you look through your eyes
	void ShowEye()
	{
		_eyeShown = _system is not null && _system.EyeView;
		_eyeButton.Active = _eyeShown;
		_eyeButton.Rename( _eyeShown ? "Back to the stage" : "First person" );
	}

	void OpenCode()
	{
		var code = _scene.GetSystem<PicassoAppearanceCodeSystem>();
		if ( code is not null ) code.Open( "viewmodel" );
	}

	// The header's … menu: the code, and the skin you wear
	void FillMore( PicassoContextMenu menu )
	{
		System.Action openCode = OpenCode;
		menu.Add( "code", "Edit as code", "", true, "", openCode );
		if ( _system is null ) return;
		var index = _system.Library.IndexOf( _system.Using );
		if ( index < 0 ) return;
		menu.AddSeparator();
		int skin = index;
		System.Action<PicassoContextMenu> fill = sub => FillSkinMenu( sub, skin );
		menu.AddSubmenu( "edit", "Skin in use: " + _system.SkinName( index ), fill );
	}

	// ------------------------------------------------------------------ building

	void Rebuild()
	{
		_key = _system is null ? "" : _system.HeldKey;
		_armsShown = _system is null ? "" : _system.ArmsModel;
		_versionShown = _system is null ? 0 : _system.Version;
		_sections.Clear();
		_subheads.Clear();
		_lookChips.Clear();
		_lookValues.Clear();
		_lookNames.Clear();
		_looksBlock = null;
		_lookHint = null;
		_body.DeleteChildren( true );
		_frame.Footer.DeleteChildren( true );
		ShowEye();
		_eyeButton.SetEnabled( _system is not null && _key != "", "Hold a weapon first" );
		if ( _system is null ) return;

		var look = _system.Look;
		var own = look.Own( _key );
		var settings = look.For( _key );
		var held = _system.HeldName();
		_frame.SetHelp( _key == ""
			? "Hold a weapon to see your view model, then pick a look and fine tune it below."
			: "Pick a look for your " + (held == "" ? "weapon" : held) + ", then fine tune it below." );

		LooksRow();

		var basic = Section( "Basic", true );
		var game = _system.GameFov > 0f ? _system.GameFov : 90f;
		var fov = SliderRow( basic, "Field of view", "°", PicassoViewModelSettings.MinFov, PicassoViewModelSettings.MaxFov, 1f, 0,
			game, settings.Fov == 0f ? game : settings.Fov, "Its own, apart from your view's; double-click: the weapon's own" );
		System.Action<float> setFov = v =>
		{
			var target = Target();
			var gameFov = _system.GameFov > 0f ? _system.GameFov : 90f;
			target.Fov = MathF.Abs( v - gameFov ) < 0.01f ? 0f : v;
			Edited();
		};
		fov.Changed = setFov;
		System.Action<float> setScale = v => { Target().Scale = v; Edited(); };
		SliderRow( basic, "Size", "", PicassoViewModelSettings.MinScale, PicassoViewModelSettings.MaxScale, 0.01f, 2, 1f, settings.Scale, "1 is the original size" ).Changed = setScale;
		var most = PicassoViewModelSettings.MostOffset;
		System.Action<float> setForward = v => { Target().Forward = v; Edited(); };
		SliderRow( basic, "Forward", " in", -most, most, 0.05f, 2, 0f, settings.Forward, "Inches towards (or away from) where you look" ).Changed = setForward;
		System.Action<float> setLeft = v => { Target().Left = v; Edited(); };
		SliderRow( basic, "Left", " in", -most, most, 0.05f, 2, 0f, settings.Left, "Inches to the left; negative is right" ).Changed = setLeft;
		System.Action<float> setUp = v => { Target().Up = v; Edited(); };
		SliderRow( basic, "Up", " in", -most, most, 0.05f, 2, 0f, settings.Up, "Inches up; negative is down" ).Changed = setUp;

		var advanced = Section( "Advanced", false );
		Subhead( advanced, "Tilt" );
		var turn = PicassoViewModelSettings.MostTilt;
		System.Action<float> setPitch = v => { Target().Pitch = v; Edited(); };
		SliderRow( advanced, "Pitch", "°", -turn, turn, 0.5f, 1, 0f, settings.Pitch, "Muzzle down (positive) or up" ).Changed = setPitch;
		System.Action<float> setYaw = v => { Target().Yaw = v; Edited(); };
		SliderRow( advanced, "Yaw", "°", -turn, turn, 0.5f, 1, 0f, settings.Yaw, "Turned left (positive) or right" ).Changed = setYaw;
		System.Action<float> setRoll = v => { Target().Roll = v; Edited(); };
		SliderRow( advanced, "Roll", "°", -turn, turn, 0.5f, 1, 0f, settings.Roll, "Canted" ).Changed = setRoll;

		Subhead( advanced, "Motion" );
		var motionMost = PicassoViewModelSettings.MostMotion;
		System.Action<float> setBob = v => { Target().Bob = v; Edited(); };
		SliderRow( advanced, "Bob", "", 0f, motionMost, 0.05f, 2, 1f, settings.Bob, "With your stride: 1 the game's own, 0 none" ).Changed = setBob;
		System.Action<float> setSway = v => { Target().Sway = v; Edited(); };
		SliderRow( advanced, "Sway", "", 0f, motionMost, 0.05f, 2, 1f, settings.Sway, "As you turn: 1 the game's own, 0 none" ).Changed = setSway;
		System.Action<float> setLag = v => { Target().Lag = v; Edited(); };
		SliderRow( advanced, "Lag", "", 0f, 1f, 0.01f, 2, 0f, settings.Lag, "How far it trails a turn: 0 none" ).Changed = setLag;

		Subhead( advanced, "Show" );
		var ownArmsRow = advanced.Add( new PicassoPropertyRow( "Use my model's arms", Kind ) );
		var ownArms = ownArmsRow.AddToggle();
		ownArms.Set( look.ModelArms, false );
		ownArmsRow.SetHint( "Your picked model's arms where it has them; off: the stock hands" );
		System.Action<bool> setOwnArms = on => { look.ModelArms = on; Edited(); };
		ownArms.Changed = setOwnArms;
		var armsRow = advanced.Add( new PicassoPropertyRow( "Hide arms", Kind ) );
		var hideArms = armsRow.AddToggle();
		hideArms.Set( settings.HideArms, false );
		armsRow.SetHint( "The weapon only" );
		System.Action<bool> setHideArms = on => { Target().HideArms = on; Edited(); };
		hideArms.Changed = setHideArms;
		var hideRow = advanced.Add( new PicassoPropertyRow( "Hide everything", Kind ) );
		var hide = hideRow.AddToggle();
		hide.Set( settings.Hide, false );
		hideRow.SetHint( "Nothing in your hands; the crosshair stays" );
		System.Action<bool> setHide = on => { Target().Hide = on; Edited(); };
		hide.Changed = setHide;

		ArmsRows( advanced, look );
		EffectsRows( advanced, look );

		FooterRows( own is not null, held );
		Filter();
	}

	// The presets, then your saved skins, as one row of picks; what you wear is lit
	void LooksRow()
	{
		_looksBlock = _body.AddChild<Sandbox.UI.Panel>( "vm-looks-block" );
		_looksBlock.AddChild( new Sandbox.UI.Label( "Looks" ) ).AddClass( "vm-subhead" );
		var row = _looksBlock.AddChild<Sandbox.UI.Panel>( "vm-looks" );
		foreach ( var preset in _system.Presets.All )
		{
			var chip = LookChip( row, "preset:" + preset.Name, preset.Name, preset.Summary );
			string name = preset.Name;
			System.Action pick = () => PickPreset( name );
			chip.AddEventListener( "onclick", pick );
		}
		for ( int i = 0; i < _system.SkinCount(); i++ ) SkinChip( row, i, _system.SkinName( i ) );
		_lookHint = Hint( _looksBlock, "" );
		ShowPicked();
	}

	Sandbox.UI.Panel LookChip( Sandbox.UI.Panel row, string value, string label, string tip )
	{
		var chip = row.AddChild<Sandbox.UI.Panel>( "vm-look" );
		chip.AddChild( new Sandbox.UI.Label( label ) ).AddClass( "vm-look-label" );
		if ( tip != "" )
		{
			chip.Tooltip = tip;
			chip.TooltipClass = "picasso-tooltip";
		}
		_lookChips.Add( chip );
		_lookValues.Add( value );
		_lookNames.Add( label.ToLowerInvariant() );
		return chip;
	}

	void SkinChip( Sandbox.UI.Panel row, int index, string name )
	{
		if ( index == _renaming )
		{
			var field = row.AddChild<Sandbox.UI.Panel>( "vm-look renaming" );
			_lookChips.Add( field );
			_lookValues.Add( "skin:" + name );
			_lookNames.Add( name.ToLowerInvariant() );
			var entry = field.AddChild( new Sandbox.UI.TextEntry() );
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

		var chip = LookChip( row, "skin:" + name, name, "Your skin: double-click to rename, right-click for more" );
		chip.AddClass( "skin" );
		System.Action use = () => UseSkin( index );
		chip.AddEventListener( "onclick", use );
		System.Action rename = () =>
		{
			_renaming = index;
			Rebuild();
		};
		chip.AddEventListener( "ondoubleclick", rename );
		System.Action<Sandbox.UI.PanelEvent> right = e => SkinMenu( index );
		chip.AddEventListener( "onrightclick", right );
	}

	// Lights the skin you wear, else the preset your settings match; the hint under the row says what it is
	void ShowPicked()
	{
		if ( _lookHint is null ) return;
		var skin = _system.Library.IndexOf( _system.Using ) >= 0 ? _system.Using : "";
		var preset = skin == "" ? _system.Presets.Matching( Target() ) : null;
		var picked = skin != "" ? "skin:" + skin : (preset is null ? "" : "preset:" + preset.Name);
		for ( int i = 0; i < _lookChips.Count; i++ ) _lookChips[i].SetClass( "active", _lookValues[i] == picked );
		_lookHint.Text = skin != "" ? "Your skin " + skin
			: preset is not null ? preset.Summary
			: "Your own settings: Save as skin keeps them";
	}

	void PickPreset( string name )
	{
		var preset = _system.Presets.Find( name );
		if ( preset is null ) return;
		// A weapon with its own settings takes the preset alone; else every weapon does
		if ( _system.Look.Own( _key ) is not null ) _system.Look.Own( _key ).Settings = preset.Settings.Copy();
		else _system.UsePreset( name );
		_system.Changed();
		Rebuild();
	}

	// Footer: whose settings the page edits (while a weapon is held), then Reset and Save as skin
	void FooterRows( bool own, string held )
	{
		if ( _key != "" )
		{
			var scopeRow = _frame.Footer.AddChild<Sandbox.UI.Panel>( "vm-scope" );
			scopeRow.AddChild( new Sandbox.UI.Label( "Apply to" ) ).AddClass( "vm-caption" );
			var scope = new PicassoSegmented();
			scopeRow.AddChild( scope );
			scope.Add( "all", "Every weapon", "", "These settings go on every weapon" );
			scope.Add( "own", "This weapon", "", "Only the " + (held == "" ? "weapon you hold" : held) + " keeps these; other weapons take the rest" );
			scope.Set( own ? "own" : "all", false );
			System.Action<string> flip = value =>
			{
				_system.Look.SetOwn( _key, value == "own" );
				_system.Changed();
				Rebuild();
			};
			scope.Changed = flip;
		}

		var actions = _frame.Footer.AddChild<Sandbox.UI.Panel>( "vm-actions" );
		System.Action reset = ResetToOriginal;
		var resetButton = actions.AddChild( new PicassoButton( "Reset", "secondary", reset ) );
		resetButton.SetEnabled( !_system.Look.IsOriginal(), "It is the game's own already" );
		System.Action saveAs = () => StartSaveAs();
		actions.AddChild( new PicassoButton( "Save as skin", "primary", saveAs ) );
	}

	void ArmsRows( PicassoPropertySection section, PicassoViewModelLook look )
	{
		Subhead( section, "Arms" );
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

	void EffectsRows( PicassoPropertySection section, PicassoViewModelLook look )
	{
		var effects = _scene.GetSystem<PicassoEffectsSystem>();
		if ( effects is null ) return;
		Subhead( section, "Effects" );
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

	void SkinMenu( int index )
	{
		var menu = PicassoContextMenu.OpenAt( this, Mouse.Position );
		FillSkinMenu( menu, index );
	}

	void FillSkinMenu( PicassoContextMenu menu, int index )
	{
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
		_system.UseSkin( index );
		System.Action undo = () =>
		{
			_system.SetCode( before );
			_system.Library.Using = usingBefore;
		};
		PicassoToasts.Show( this, _system.SkinName( index ) + " is on", "ok", "Undo", undo );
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
		// Named in place: the new skin's chip opens as a field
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
		ShowPicked();
	}

	PicassoPropertySection Section( string title, bool open )
	{
		var section = _body.AddChild( new PicassoPropertySection( title, open ) );
		_sections.Add( section );
		return section;
	}

	// A small heading inside a section (Advanced stays one flat section; no sections inside it)
	void Subhead( PicassoPropertySection section, string text )
	{
		var label = section.Content.AddChild( new Sandbox.UI.Label( text ) );
		label.AddClass( "vm-subhead" );
		_subheads.Add( label );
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
		// Headings only make sense over the whole run of rows
		foreach ( var subhead in _subheads ) subhead.SetClass( "hidden", _query != "" );
		var all = _query == "" || LooksWords.Contains( _query );
		var shown = 0;
		for ( int i = 0; i < _lookChips.Count; i++ )
		{
			var match = all || _lookNames[i].Contains( _query );
			_lookChips[i].SetClass( "hidden", !match );
			if ( match ) shown++;
		}
		_looksBlock?.SetClass( "hidden", shown == 0 );
	}
}
