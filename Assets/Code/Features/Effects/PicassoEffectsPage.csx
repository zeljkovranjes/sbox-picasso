/// <summary>
/// The Effects section: a workspace (<see cref="PicassoWorkspace"/>) for making and changing effects without code or
/// with it, your character in the middle. Two views, one at a time:
/// - Your effects (it opens here, nothing open): the left dock (<see cref="PicassoEffectsShelf"/>) lists them with
///   pictures and wear switches, New effect at its foot, or the presets as a gallery; a preset clicked is tried on and
///   the right dock shows it with Use preset. Your character wears only what you wear. The bar: High quality and your
///   look as code.
/// - Editing one (a click on it): the left dock steps aside and the right dock (<see cref="PicassoEffectsInspector"/>)
///   has Back, its name (type to rename), its wear switch and More (Versions, Duplicate, your look as code, Reference,
///   Remove), then the tabs Place, Look, Plays and Code. The joints show as rings in the middle: a click puts the
///   picked layer (or the whole effect) on one; the move gizmo moves it from there (<see cref="PicassoEffectsAnchors"/>).
///   The bar: Undo, Redo, the saved word, Preview and Publish.
/// - Preview (<see cref="PicassoEffectsPreviewBar"/>): the docks step aside, the camera goes behind you or into your
///   eyes, and buttons (or keys) fire each moment; a left click in the view shoots.
/// Every change goes to a draft that shows on you at once (the worn copy steps aside) and is one undo step; a draft
/// that plays saves itself a second later. Leaving with a mistake keeps it as a draft for next time
/// (<see cref="PicassoEffectHistory"/>, <c>picasso/effect-history.json</c>), with each saved version. Escape leaves
/// preview, then a move under way, then the reference, then a tried preset, then the effect, then the workspace.
/// </summary>
public sealed class PicassoEffectsPage : PicassoWorkspace
{
	const string StyleSheetPath = "/Code/Features/Effects/PicassoEffectsPage.scss";
	const string HistoryPath = "picasso/effect-history.json";
	// Seconds after the last change before the draft is compiled and shown on you; changes with one key this close
	// together are one undo step; undo steps kept; seconds after the last key before a typed name is used
	const float PreviewAfter = 0.15f;
	const float StepSeconds = 1f;
	const int MostUndo = 100;
	const float RenameAfter = 0.5f;
	// Seconds after the last change before a draft that plays is saved (a gizmo drag or a slider is saved once it rests)
	const float SaveAfter = 1f;
	// The toast a click on your character shows (one at a time: a move's replaces its ask)
	const string JointToast = "effects-joint";

	PicassoEffectsSystem _effects;
	PicassoServerRulesSystem _server;
	PicassoEffectPresets _presets = new PicassoEffectPresets();
	PicassoEffectHistory _history;
	PicassoEffectsShelf _shelf;
	PicassoEffectsInspector _inspector;
	PicassoEffectsAnchors _anchors;
	PicassoEffectsJointClick _jointClick = new PicassoEffectsJointClick();
	PicassoEffectsPreviewBar _previewBar;

	PicassoIconButton _undoButton;
	PicassoIconButton _redoButton;
	PicassoButton _previewButton;
	PicassoButton _publishButton;
	// The list's bar tools: richer shaders (this machine) and your look as code
	PicassoIconButton _qualityButton;
	PicassoIconButton _lookButton;
	PicassoPostFxSystem _postFx;
	// Saved, or why not (a mistake), before Preview; changes are saved by themselves
	Sandbox.UI.Label _savedWord;
	// The open effect's header: its name, wear switch and More
	Sandbox.UI.TextEntry _name;
	PicassoToggle _wear;
	PicassoIconButton _more;
	Sandbox.UI.Panel _presetPane;
	Sandbox.UI.Label _presetName;
	Sandbox.UI.Label _presetSummary;
	Sandbox.UI.Label _jointLabel;
	Sandbox.UI.Label _status;

	// The open effect: its id, the draft shown, the script and name as saved, the name as typed
	string _id = "";
	string _draft = "";
	string _saved = "";
	string _savedName = "";
	string _nameText = "";
	string _nameShown = "";
	float _namedAt = -1f;
	bool _oldDraft;
	PicassoEffectRecipe _recipe = PicassoEffectRecipe.Read( "" );
	List<string> _undo = new List<string>();
	List<string> _redo = new List<string>();
	string _stepKey = "";
	float _stepAt = -1f;
	bool _previewDue;
	// A change not saved yet (saved SaveAfter seconds after it, once it plays)
	bool _saveDue;
	float _changedAt;
	string _error = "";
	string _lastGood = "";
	int _draftVersion;
	int _anchorsVersion = -1;
	string _anchorsOwner = "";
	int _shownChanges = -1;
	int _shownHovered = -2;
	string _shownStatus = "";
	bool _previewing;
	string _pickedPreset = "";
	// The Versions popover while it is open
	PicassoPopover _versions;

	public PicassoEffectsPage( Scene scene )
	{
		Title = "Effects";
		_effects = scene.GetSystem<PicassoEffectsSystem>();
		_server = scene.GetSystem<PicassoServerRulesSystem>();
		StyleSheet.Load( StyleSheetPath );
		AddClass( "picasso-effects" );
		_history = LoadHistory();

		World = new PicassoWorldInput();
		System.Action<string> pressed = Pressed;
		World.Pressed = pressed;
		System.Action<string> released = Released;
		World.Released = released;
		System.Action<PicassoKey> key = KeyPressed;
		World.Key = key;
		System.Func<bool> busy = () => _anchors.Busy;
		World.Busy = busy;

		_postFx = scene.GetSystem<PicassoPostFxSystem>();
		BuildBar();

		_shelf = LeftDock.AddChild( new PicassoEffectsShelf( _effects, _server ) );
		System.Action<string> open = Open;
		_shelf.Opened = open;
		System.Action create = Create;
		_shelf.Created = create;
		System.Action<string> pickPreset = PickPreset;
		_shelf.PresetPicked = pickPreset;
		System.Action<string> usePreset = UsePreset;
		_shelf.PresetUsed = usePreset;
		System.Action<string> remove = DeleteEffect;
		_shelf.DeleteRequested = remove;
		System.Action<string> duplicate = Duplicate;
		_shelf.DuplicateRequested = duplicate;
		System.Action<string> wearOn = id => SetWorn( id, true );
		_shelf.WearOnRequested = wearOn;
		System.Action<string> takeOff = id => SetWorn( id, false );
		_shelf.TakeOffRequested = takeOff;

		_inspector = RightDock.AddChild( new PicassoEffectsInspector( _effects ) );
		System.Func<string> draft = () => _draft;
		_inspector.Draft = draft;
		System.Action<PicassoEffectsChange> change = c => SetDraft( c.Text, c.Key );
		_inspector.Changes = change;
		System.Action undo = Undo;
		_inspector.Undo = undo;
		System.Action save = Save;
		_inspector.Save = save;
		System.Action discard = Discard;
		_inspector.Discard = discard;
		System.Func<string> name = () => _nameText;
		_inspector.EffectName = name;
		System.Action<bool> tab = code => RightDock.SetClass( "wide", code );
		_inspector.TabChanged = tab;
		RightDock.SetClass( "wide", _inspector.CodeShown );
		BuildHeader();
		BuildPresetPane();

		_jointLabel = Stage.AddChild( new Sandbox.UI.Label( "" ) );
		_jointLabel.AddClass( "fx-joint-label" );
		_jointLabel.SetClass( "hidden", true );
		_status = Stage.AddChild( new Sandbox.UI.Label( "" ) );
		_status.AddClass( "fx-status" );
		// Hidden until a move says something (an empty one drew a black square under the stage)
		_status.SetClass( "hidden", true );

		_anchors = new PicassoEffectsAnchors( _effects, scene );
		System.Action<int> picked = JointPicked;
		_anchors.JointPicked = picked;
		System.Action<Vector3> moved = offset => _inspector.WriteOffsetFrom( _inspector.Selected, offset, "gizmo:" + _inspector.Selected );
		_anchors.Moved = moved;
		System.Action<bool> done = kept => _stepKey = "";
		_anchors.Done = done;
		System.Action<PicassoEffectsPlace> placed = PlaceAt;
		_anchors.PlacedAt = placed;

		// It opens on your effects with none open: what shows on you is only what you wear (an effect opened last time
		// came back on you after History's Clear everything, its code with it)
		ShowPanes();
	}

	/// <summary>Clicks and keys over your character: picking joints, the gizmo, the preview's moments.</summary>
	public PicassoWorldInput World { get; set; }

	/// <summary>Opens the Workshop's publish form on library effect index (set by the menu).</summary>
	public System.Action<int> Publish { get; set; }

	/// <summary>Leaves preview, then ends a move under way, then closes the reference, then lets a tried preset go, then goes back to your effects; false when none of these was open.</summary>
	public bool Back()
	{
		if ( _previewing )
		{
			LeavePreview();
			return true;
		}
		if ( _anchors.Busy )
		{
			_anchors.Cancel();
			return true;
		}
		if ( _inspector.CodeShown && _inspector.Editor.Reference.IsOpen )
		{
			_inspector.Editor.Reference.Hide();
			return true;
		}
		if ( _pickedPreset != "" )
		{
			PickPreset( "" );
			return true;
		}
		if ( _id != "" )
		{
			BackToList();
			return true;
		}
		return false;
	}

	/// <summary>Opens library effect <paramref name="index"/> (the Workshop's Fork, appearance code).</summary>
	public void EditEffect( int index )
	{
		if ( index < 0 || index >= _effects.Library.Effects.Count ) return;
		_shelf.ShowTab( false );
		PickPreset( "" );
		Open( _effects.Library.Effects[index].Id );
	}

	// Leaving the section (every way out comes here): the joint rings and the gizmo go first, then what isn't saved
	// stays as a draft and the preview stops. Nothing here touches the panels, which are being deleted with the page
	// (the docked code editor goes with them; closing it here wrote to its deleted entry and stopped this short,
	// leaving the rings and the gizmo in the scene)
	public override void OnDeleted()
	{
		base.OnDeleted();
		if ( _effects is null ) return;
		if ( _anchors is not null ) _anchors.Clear();
		KeepDraft();
		_previewing = false;
		_effects.StopPreview();
		_effects.Editing = null;
		_effects.PreviewPaused = false;
		_effects.PreviewFirstPerson = false;
	}

	// ---- Building

	void BuildBar()
	{
		System.Action quality = ToggleQuality;
		_qualityButton = BarTools.AddChild( new PicassoIconButton( "glow", "High quality: richer smoke, fire and ribbons on this machine", "", quality ) );
		_qualityButton.Active = _postFx is not null && _postFx.HighQualityEffects;
		if ( _postFx is null ) _qualityButton.AddClass( "hidden" );
		System.Action look = OpenAppearanceCode;
		_lookButton = BarTools.AddChild( new PicassoIconButton( "code", "Your look as code: everything you wear, effects included", "", look ) );

		System.Action undo = Undo;
		_undoButton = BarTools.AddChild( new PicassoIconButton( "undo", "Undo", "Ctrl+Z", undo ) );
		System.Action redo = Redo;
		_redoButton = BarTools.AddChild( new PicassoIconButton( "redo", "Redo", "Ctrl+Y", redo ) );
		_savedWord = BarTools.AddChild( new Sandbox.UI.Label( "" ) );
		_savedWord.AddClass( "fx-saved" );
		_savedWord.TooltipClass = "picasso-tooltip";
		System.Action preview = TogglePreview;
		_previewButton = BarTools.AddChild( new PicassoButton( "Preview", "secondary", preview ) );
		_previewButton.Tooltip = "Try it as you play: first or third person, firing each moment";
		_previewButton.TooltipClass = "picasso-tooltip";
		System.Action publish = PublishEffect;
		_publishButton = BarTools.AddChild( new PicassoButton( "Publish", "primary", publish ) );
	}

	// The open effect's header: back to your effects, its name (type to rename), whether you wear it, More
	void BuildHeader()
	{
		var head = _inspector.Header;
		System.Action back = BackToList;
		head.AddChild( new PicassoIconButton( "arrow-left", "Back to your effects", "Esc", back ) ).AddClass( "fx-back" );
		_name = head.AddChild( new Sandbox.UI.TextEntry() );
		_name.AddClass( "picasso-field" );
		_name.AddClass( "fx-name" );
		_name.Placeholder = "Effect name";
		_wear = head.AddChild( new PicassoToggle() );
		_wear.TooltipClass = "picasso-tooltip";
		_wear.Changed = on => SetWorn( _id, on );
		System.Action more = MoreMenu;
		_more = head.AddChild( new PicassoIconButton( "more", "More", "", more ) );
		_more.AddClass( "fx-head-more" );
	}

	void BuildPresetPane()
	{
		_presetPane = RightDock.AddChild<Sandbox.UI.Panel>( "fx-preset-pane" );
		var head = _presetPane.AddChild<Sandbox.UI.Panel>( "fx-preset-head" );
		_presetName = PicassoText.Clip( head.AddChild( new Sandbox.UI.Label( "" ) ) );
		_presetName.AddClass( "fx-preset-name" );
		System.Action back = () => PickPreset( "" );
		head.AddChild( new PicassoIconButton( "close", "Stop trying it on", "Esc", back ) ).AddClass( "fx-preset-close" );
		_presetSummary = _presetPane.AddChild( new Sandbox.UI.Label( "" ) );
		_presetSummary.AddClass( "fx-preset-summary" );
		var foot = _presetPane.AddChild<Sandbox.UI.Panel>( "fx-foot" );
		foot.AddChild<Sandbox.UI.Panel>( "fx-spacer" );
		System.Action use = () => UsePreset( _pickedPreset );
		foot.AddChild( new PicassoButton( "Use preset", "primary", use ) );
	}

	// More, in the open effect's header: what is used now and then
	void MoreMenu()
	{
		if ( _id == "" ) return;
		var menu = PicassoContextMenu.OpenAt( this, Mouse.Position );
		System.Action versions = OpenVersions;
		System.Action duplicate = () => Duplicate( _id );
		System.Action look = OpenAppearanceCode;
		System.Action reference = OpenReference;
		var id = _id;
		System.Action remove = () => DeleteEffect( id );
		menu.Add( "paint-history", "Versions", "", true, "", versions );
		menu.Add( "duplicate", "Duplicate", "", true, "", duplicate );
		menu.Add( "code", "Your look as code", "", true, "", look );
		menu.Add( "help", "Reference", "F1", true, "", reference );
		menu.AddSeparator();
		menu.Add( "delete", "Remove effect", "", true, "", remove );
	}

	void ToggleQuality()
	{
		if ( _postFx is null ) return;
		_postFx.HighQualityEffects = !_postFx.HighQualityEffects;
		_qualityButton.Active = _postFx.HighQualityEffects;
	}

	// ---- The draft

	bool Dirty => _id != "" && (_draft != _saved || PicassoEffectLibrary.CleanName( _nameText ) != _savedName);

	/// <summary>The open effect's id ("" for none), its draft as shown, and whether it changed since it was saved.</summary>
	public string OpenId => _id;
	public string DraftText => _draft;
	public bool HasChanges => Dirty;
	/// <summary>The mistake that stops the draft ("" for none); whether preview mode is on; the saved versions shown by Versions.</summary>
	public string DraftError => _error;
	public bool Previewing => _previewing;
	public int VersionCount => _id == "" ? 0 : _history.VersionsOf( _id ).Count;

	// A change from a control, the code or the gizmo: one undo step per key in a row (a slider drag is one)
	void SetDraft( string text, string key )
	{
		if ( _id == "" || text is null || text == _draft ) return;
		var now = RealTime.Now;
		if ( key == "" || key != _stepKey || now - _stepAt > StepSeconds )
		{
			_undo.Add( _draft );
			if ( _undo.Count > MostUndo ) _undo.RemoveAt( 0 );
		}
		_stepKey = key;
		_stepAt = now;
		_redo.Clear();
		Apply( text );
	}

	void Apply( string text )
	{
		_draft = text;
		_draftVersion++;
		_recipe = PicassoEffectRecipe.Read( text );
		_changedAt = RealTime.Now;
		_previewDue = true;
		_saveDue = true;
		// The name follows a plain Effect.Name line (undo, typing it in the code)
		var named = _recipe.Field( PicassoEffectRecipe.EffectOwner, "Name" );
		var words = named is null || !named.Plain ? null : PicassoEffectRecipe.TextOf( named.Code );
		if ( words is not null && !_name.HasFocus && PicassoEffectLibrary.CleanName( words ) != PicassoEffectLibrary.CleanName( _nameText ) )
		{
			_nameText = words;
			_name.Text = words;
			_nameShown = words;
		}
		_inspector.Use( _id, _recipe, _error, _oldDraft );
		ShowButtons();
	}

	void Undo()
	{
		if ( _undo.Count == 0 ) return;
		_redo.Add( _draft );
		var text = _undo[_undo.Count - 1];
		_undo.RemoveAt( _undo.Count - 1 );
		_stepKey = "";
		Apply( text );
	}

	void Redo()
	{
		if ( _redo.Count == 0 ) return;
		_undo.Add( _draft );
		var text = _redo[_redo.Count - 1];
		_redo.RemoveAt( _redo.Count - 1 );
		_stepKey = "";
		Apply( text );
	}

	// ---- Opening, saving, versions

	void Open( string id )
	{
		if ( id == _id && _pickedPreset == "" ) return;
		PickPreset( "" );
		if ( id == _id ) return;
		var index = _effects.Library.IndexOf( id );
		if ( index < 0 ) return;
		if ( _anchors is not null ) _anchors.Confirm();
		KeepDraft();
		CloseVersions();

		var source = _effects.EffectSource( index );
		var upgraded = _effects.Library.Upgrade( source );
		if ( upgraded != source )
		{
			_effects.SetSource( index, upgraded );
			source = upgraded;
		}
		_id = id;
		_saved = source;
		_savedName = _effects.EffectName( index );
		_nameText = _savedName;
		if ( _history.Keep( id, _savedName, source, Now() ) ) WriteHistory();

		var draft = _history.DraftOf( id );
		_oldDraft = draft != "" && draft != source;
		if ( _oldDraft && _history.DraftNameOf( id ) != "" ) _nameText = _history.DraftNameOf( id );
		_name.Text = _nameText;
		_nameShown = _nameText;
		_namedAt = -1f;
		_undo.Clear();
		_redo.Clear();
		_stepKey = "";
		_error = "";
		_lastGood = "";
		_effects.StopPreview();
		_effects.Editing = id;
		ShowWorn();
		Apply( _oldDraft ? draft : source );
		// Opening saves nothing: a draft kept from last time waits for a change (or Discard changes)
		_saveDue = false;
		ShowPanes();
	}

	// Back to your effects (the header's arrow, Escape): a change that plays is saved now, one with a mistake stays as
	// the effect's draft; nothing shows on you but what you wear
	void BackToList()
	{
		if ( _id == "" ) return;
		if ( _anchors is not null ) _anchors.Confirm();
		TickRename( true );
		if ( _previewDue ) ShowDraft();
		if ( Dirty && _error == "" && _lastGood == _draft ) SaveNow();
		KeepDraft();
		CloseEffect();
	}

	// Closes the open effect (back to the list, removed, or gone from the library)
	void CloseEffect()
	{
		if ( _id == "" ) return;
		if ( _previewing ) LeavePreview();
		CloseVersions();
		_inspector.CloseCode();
		_effects.StopPreview();
		_effects.Editing = null;
		_id = "";
		_draft = "";
		_saved = "";
		_error = "";
		_lastGood = "";
		_previewDue = false;
		_saveDue = false;
		_oldDraft = false;
		_undo.Clear();
		_redo.Clear();
		_name.Text = "";
		_recipe = PicassoEffectRecipe.Read( "" );
		_inspector.Use( "", _recipe, "", false );
		_shelf.Refresh();
		ShowPanes();
	}

	// Leaving the effect (another opens, or the workspace closes): what it ended as is kept as a version, and what
	// isn't saved (a draft with a mistake) stays as its draft for next time
	void KeepDraft()
	{
		if ( _id == "" ) return;
		if ( Dirty ) _history.SetDraft( _id, _nameText, _draft );
		else
		{
			_history.ClearDraft( _id );
			_history.Keep( _id, _savedName, _saved, Now() );
		}
		WriteHistory();
	}

	void Discard()
	{
		if ( _id == "" ) return;
		_history.ClearDraft( _id );
		WriteHistory();
		_oldDraft = false;
		_nameText = _savedName;
		_name.Text = _savedName;
		_nameShown = _savedName;
		SetDraft( _saved, "" );
		_inspector.Use( _id, _recipe, _error, false );
		ShowButtons();
	}

	/// <summary>Ctrl+S: saves now and keeps a version, with a word saying so (changes are saved by themselves too).</summary>
	public void Save()
	{
		if ( !SaveNow() ) return;
		_history.Keep( _id, _savedName, _draft, Now() );
		WriteHistory();
		PicassoMotion.Sweep( RightDock );
		PicassoUiSound.Confirm();
		var mistake = _error == "" ? "" : ". It has a mistake, so it doesn't play yet";
		PicassoToasts.Show( this, "Saved " + _savedName + mistake, _error == "" ? "ok" : "info", "", null );
	}

	// Keeps the draft in your library: what you wear and what others see change with it (as the Dresser and Paint
	// keep every change, so a placement made with the gizmo stays). False when no effect is open
	bool SaveNow()
	{
		var index = _effects.Library.IndexOf( _id );
		if ( index < 0 ) return false;
		TickRename( true );
		var name = PicassoEffectLibrary.CleanName( _nameText );
		_effects.SetSource( index, _draft );
		if ( name != "" && name != _effects.EffectName( index ) ) _effects.Rename( index, name );
		_saved = _draft;
		_savedName = _effects.EffectName( index );
		if ( _oldDraft || _history.DraftOf( _id ) != "" )
		{
			_history.ClearDraft( _id );
			WriteHistory();
		}
		_oldDraft = false;
		_inspector.Use( _id, _recipe, _error, false );
		if ( _inspector.Editor.IsOpen ) _inspector.Editor.MarkSaved();
		ShowButtons();
		return true;
	}

	/// <summary>Publish (the bar's button): saves, then opens the Workshop's publish form on it.</summary>
	public void PublishEffect()
	{
		var index = _effects.Library.IndexOf( _id );
		if ( index < 0 ) return;
		if ( _error != "" )
		{
			PicassoToasts.Show( this, "Fix the mistake first: " + _error, "error", "", null );
			return;
		}
		if ( Dirty ) Save();
		var publish = Publish;
		if ( publish is null )
		{
			PicassoToasts.Show( this, "Publishing isn't open here: use the Workshop", "info", "", null );
			return;
		}
		publish( _effects.Library.IndexOf( _id ) );
	}

	// The saved versions, newest first; a click brings one back into the draft (undo takes it back)
	/// <summary>Versions (the bar's button): the saved versions in a popover.</summary>
	public void OpenVersions()
	{
		if ( _id == "" ) return;
		CloseVersions();
		var popover = PicassoPopover.Below( _more );
		_versions = popover;
		popover.StyleSheet.Load( StyleSheetPath );
		popover.AddClass( "fx-versions" );
		popover.AddChild( new Sandbox.UI.Label( "Versions" ) ).AddClass( "fx-heading" );
		var list = popover.AddChild<Sandbox.UI.Panel>( "fx-versions-list picasso-scroll" );
		if ( Dirty )
		{
			var row = list.AddChild( new PicassoEffectsRow() );
			row.AddClass( "fx-version" );
			row.AddChild( new Sandbox.UI.Label( "Your changes" ) ).AddClass( "fx-version-when" );
			row.AddChild( new Sandbox.UI.Label( "Not saved" ) ).AddClass( "fx-card-sub" );
			row.AddClass( "picked" );
		}
		var versions = _history.VersionsOf( _id );
		for ( int i = versions.Count - 1; i >= 0; i-- )
		{
			var version = versions[i];
			var row = list.AddChild( new PicassoEffectsRow() );
			row.AddClass( "fx-version" );
			var current = !Dirty && version.Source == _saved;
			row.SetClass( "picked", current );
			row.AddChild( new Sandbox.UI.Label( version.When == "" ? "Earlier" : version.When ) ).AddClass( "fx-version-when" );
			var lines = version.Source.Split( '\n' ).Length;
			PicassoText.Clip( row.AddChild( new Sandbox.UI.Label( version.Name + ", " + lines + " lines" ) ) ).AddClass( "fx-card-sub" );
			row.Tooltip = current ? "This is what you have now" : "Bring this version back (Undo takes it back; Save effect keeps it)";
			row.TooltipClass = "picasso-tooltip";
			System.Action bring = () =>
			{
				popover.Close();
				if ( version.Source == _draft ) return;
				SetDraft( version.Source, "" );
				_nameText = version.Name;
				_name.Text = version.Name;
				_nameShown = version.Name;
				System.Action undo = Undo;
				PicassoToasts.Show( this, "Brought back the version from " + (version.When == "" ? "earlier" : version.When) + ". Save effect to keep it", "info", "Undo", undo );
			};
			row.Clicked = bring;
		}
		if ( versions.Count == 0 ) list.AddChild( new Sandbox.UI.Label( "No saved versions yet" ) ).AddClass( "empty-text" );
	}

	void CloseVersions()
	{
		if ( _versions is not null && _versions.IsOpen ) _versions.Close();
		_versions = null;
	}

	static string Now() => DateTime.Now.ToString( "d MMM HH:mm" );

	PicassoEffectHistory LoadHistory()
	{
		try
		{
			if ( FileSystem.Data.FileExists( HistoryPath ) )
			{
				var loaded = Json.Deserialize<PicassoEffectHistory>( FileSystem.Data.ReadAllText( HistoryPath ) );
				if ( loaded is not null )
				{
					var ids = new List<string>();
					foreach ( var effect in _effects.Library.Effects ) ids.Add( effect.Id );
					loaded.KeepOnly( ids );
					return loaded;
				}
			}
		}
		catch ( System.Exception e )
		{
			Log.Warning( "Picasso: couldn't read " + HistoryPath + ": " + e.Message );
		}
		return new PicassoEffectHistory();
	}

	void WriteHistory()
	{
		FileSystem.Data.CreateDirectory( "picasso" );
		FileSystem.Data.WriteAllText( HistoryPath, Json.Serialize( _history ) );
	}

	// ---- The library

	void Create()
	{
		var name = "New effect";
		for ( int n = 2; _effects.Library.Effects.Exists( x => x.Name == name ) && n < 200; n++ ) name = "New effect " + n;
		var index = _effects.Create( name, PicassoEffectControls.NewEffect( name ) );
		if ( index < 0 )
		{
			Say( "Your library is full", "error" );
			return;
		}
		_shelf.ShowTab( false );
		Open( _effects.Library.Effects[index].Id );
	}

	void Duplicate( string id )
	{
		var index = _effects.Library.IndexOf( id );
		if ( index < 0 ) return;
		var copy = _effects.Duplicate( index );
		if ( copy < 0 )
		{
			Say( "Your library is full", "error" );
			return;
		}
		Say( "Duplicated as " + _effects.EffectName( copy ), "ok" );
		// Editing: the copy opens; from your effects it shows in the list
		if ( _id != "" ) Open( _effects.Library.Effects[copy].Id );
		else _shelf.Refresh();
	}

	// Removing (from a row, its menu or the open effect's More) can be undone from the toast
	void DeleteEffect( string id )
	{
		var index = _effects.Library.IndexOf( id );
		if ( index < 0 ) return;
		var effect = _effects.Library.Effects[index];
		var worn = _effects.IsWorn( index );
		if ( id == _id )
		{
			_history.ClearDraft( id );
			CloseEffect();
		}
		_effects.Remove( index );
		_shelf.Refresh();
		System.Action undo = () =>
		{
			_effects.Restore( effect, index, worn );
			_shelf.Refresh();
		};
		PicassoToasts.Show( this, "Removed " + effect.Name, "info", "Undo", undo );
	}

	void SetWorn( string id, bool on )
	{
		var index = _effects.Library.IndexOf( id );
		if ( index < 0 ) return;
		if ( !on ) _effects.TakeOff( index );
		else
		{
			var refused = _shelf.Refusal( _effects.EffectSource( index ) );
			var why = refused != "" ? refused : _effects.Wear( index );
			if ( why is not null && why != "" ) Say( why, "error" );
		}
		_shelf.Refresh();
		ShowWorn();
	}

	// The open effect's wear switch shows whether you wear it (a refused Wear puts it back off)
	void ShowWorn()
	{
		var index = _id == "" ? -1 : _effects.Library.IndexOf( _id );
		var worn = index >= 0 && _effects.IsWorn( index );
		_wear.Set( worn, false );
		_wear.Tooltip = worn ? "Take off" : "Wear";
	}

	// ---- Presets

	void PickPreset( string name )
	{
		// A name that is no preset changes nothing
		if ( name == _pickedPreset || (name != "" && Preset( name ) is null) ) return;
		_pickedPreset = name;
		_shelf.PickedPreset = name;
		var preset = Preset( name );
		if ( preset is not null )
		{
			_anchors.Confirm();
			_presetName.Text = preset.Name;
			_presetSummary.Text = preset.Summary;
			_effects.ShowPreview( preset.Source );
		}
		else
		{
			_effects.StopPreview();
			_lastGood = "";
			_previewDue = _id != "";
		}
		ShowPanes();
	}

	void UsePreset( string name )
	{
		var preset = Preset( name );
		if ( preset is null ) return;
		var before = _effects.EffectCount;
		var index = _effects.Create( preset.Name, preset.Source );
		if ( index < 0 )
		{
			Say( "Your library is full", "error" );
			return;
		}
		var why = _effects.IsWorn( index ) ? null : _effects.Wear( index );
		var id = _effects.Library.Effects[index].Id;
		PickPreset( "" );
		_shelf.ShowTab( false );
		_shelf.Refresh();
		if ( why is not null && why != "" )
		{
			Say( why, "error" );
			return;
		}
		// Worn and in your list: Edit opens it
		System.Action edit = () => Open( id );
		PicassoToasts.Show( this, (_effects.EffectCount == before ? "Already yours: wearing " : "Wearing ") + _effects.EffectName( index ), "ok", "Edit", edit );
	}

	PicassoEffectPreset Preset( string name )
	{
		if ( string.IsNullOrEmpty( name ) ) return null;
		foreach ( var preset in _presets.All ) if ( preset.Name == name ) return preset;
		return null;
	}

	// ---- Preview

	/// <summary>Preview (the bar's button): into preview mode, or back to editing.</summary>
	public void TogglePreview()
	{
		if ( _previewing ) LeavePreview();
		else EnterPreview();
	}

	void EnterPreview()
	{
		if ( _previewing || (_id == "" && _pickedPreset == "") ) return;
		_anchors.Confirm();
		CloseVersions();
		_previewing = true;
		ShowPanes();
		System.Action back = LeavePreview;
		System.Action restart = Restart;
		_previewBar = BottomDock.AddChild( new PicassoEffectsPreviewBar( _effects, back, restart ) );
		_previewButton.Text = "Stop preview";
		_previewButton.AddClass( "active" );
		Restart();
	}

	void LeavePreview()
	{
		if ( !_previewing ) return;
		_previewing = false;
		_previewBar.LetGo();
		_previewBar.Delete( true );
		_previewBar = null;
		CameraView = 0;
		_effects.PreviewFirstPerson = false;
		_effects.PreviewPaused = false;
		ShowPanes();
		_previewButton.Text = "Preview";
		_previewButton.RemoveClass( "active" );
	}

	// The effect from its start: a tried preset, else the draft as it last compiled
	void Restart()
	{
		var preset = Preset( _pickedPreset );
		var source = preset is not null ? preset.Source : _lastGood;
		_effects.StopPreview();
		if ( source != "" ) _effects.ShowPreview( source );
	}

	// ---- The 3D view

	void Pressed( string button )
	{
		if ( _previewing )
		{
			if ( button == "left" && _previewBar is not null ) _previewBar.Fire( "shoot" );
			return;
		}
		_anchors.Pressed( button );
	}

	void Released( string button )
	{
		if ( !_previewing ) _anchors.Released( button );
	}

	void KeyPressed( PicassoKey key )
	{
		var name = key.Button;
		if ( key.Ctrl && !_previewing )
		{
			if ( name == "z" && !key.Shift ) Undo();
			else if ( name == "y" || (name == "z" && key.Shift) ) Redo();
			else if ( name == "s" ) Save();
			else if ( name == "e" && _id != "" ) _inspector.ShowCode( !_inspector.CodeShown );
			else if ( name == "n" ) Create();
			else return;
			key.Used = true;
			return;
		}
		if ( _previewing )
		{
			if ( _previewBar is not null && _previewBar.Key( key ) ) key.Used = true;
			return;
		}
		if ( name == "f1" && _id != "" )
		{
			OpenReference();
			key.Used = true;
			return;
		}
		if ( _anchors.Key( key ) ) key.Used = true;
	}

	// The reference beside the code (the Code tab), at the caret's word
	void OpenReference()
	{
		if ( _id == "" || _pickedPreset != "" ) return;
		if ( !_inspector.CodeShown ) _inspector.ShowCode( true );
		_inspector.Editor.ToggleReference();
	}

	void OpenAppearanceCode()
	{
		var code = Game.ActiveScene.GetSystem<PicassoAppearanceCodeSystem>();
		if ( code is not null ) code.Open( "effects" );
	}

	void JointPicked( int joint )
	{
		var names = PicassoEffectControls.Joints();
		if ( joint < 0 || joint >= names.Count ) return;
		if ( _inspector.PickedKind() == "Ghost" )
		{
			Say( "An afterimage copies your whole body: it has no joint", "info" );
			return;
		}
		if ( !_inspector.CanSet( "Joint" ) )
		{
			Say( "Its joint is set in the code: change it in Code", "info" );
			return;
		}
		var from = PickedPlace();
		if ( !ClickMoves( from, names[joint] ) ) return;
		var before = _draft;
		_stepKey = "";
		_inspector.WritePlace( _inspector.Selected, names[joint], Vector3.Zero );
		SayMoved( before, from, names[joint] );
	}

	// The joint the picked one sits on now (a layer without its own: the effect's)
	string PickedPlace()
	{
		var joint = _inspector.PickedJoint();
		return joint == "" ? _inspector.EffectJoint() : joint;
	}

	string PickedWords() => _inspector.Selected == PicassoEffectRecipe.EffectOwner ? "The effect" : PicassoEffectRecipe.Words( _inspector.Selected );

	// Whether a click putting the picked one on joint moves it: on its own body part at once; to another part (horns
	// from the head to a hand) only on a double-click, the first click saying so (a stray click once carried the
	// owner's devil horns off his head onto his right hand)
	bool ClickMoves( string from, string joint )
	{
		if ( _jointClick.Moves( _inspector.Selected, from, joint, RealTime.Now ) ) return true;
		PicassoToasts.ShowReplacing( this, JointToast, PickedWords() + " is on the " + _jointClick.PartOf( from ) + ": double-click to move it to the " + _jointClick.PartOf( joint ), "info", "", null );
		return false;
	}

	// After a click moved the picked one to another body part: says where, with Undo (while nothing changed since)
	void SayMoved( string before, string from, string joint )
	{
		var moved = _draft;
		if ( moved == before || _jointClick.SamePart( from, joint ) ) return;
		System.Action undo = () => { if ( _draft == moved ) Undo(); };
		PicassoToasts.ShowReplacing( this, JointToast, PickedWords() + " moved to the " + _jointClick.PartOf( joint ), "info", "Undo", undo );
	}

	// A click on your character away from the rings: the picked layer (or the whole effect) goes exactly there
	void PlaceAt( PicassoEffectsPlace place )
	{
		var names = PicassoEffectControls.Joints();
		if ( place.Joint < 0 || place.Joint >= names.Count ) return;
		if ( _inspector.PickedKind() == "Ghost" )
		{
			Say( "An afterimage copies your whole body: it has no place of its own", "info" );
			return;
		}
		if ( !_inspector.CanSet( "Joint" ) || !_inspector.CanSet( "Offset" ) )
		{
			Say( "Its place is set in the code: change it in Code", "info" );
			return;
		}
		var from = PickedPlace();
		if ( !ClickMoves( from, names[place.Joint] ) ) return;
		var before = _draft;
		_stepKey = "";
		_inspector.WritePlace( _inspector.Selected, names[place.Joint], place.Offset );
		SayMoved( before, from, names[place.Joint] );
	}

	// The picked layer's place for the rings and the gizmo, read again only when the draft or the pick changes
	void FeedAnchors()
	{
		var owner = _inspector.Selected;
		if ( _anchorsVersion == _draftVersion && _anchorsOwner == owner ) return;
		_anchorsVersion = _draftVersion;
		_anchorsOwner = owner;
		var effect = owner == PicassoEffectRecipe.EffectOwner;
		var own = effect ? "" : _inspector.PickedJoint();
		var names = PicassoEffectControls.Joints();
		var joint = names.IndexOf( own != "" ? own : _inspector.EffectJoint() );
		_anchors.Joint = joint < 0 ? PicassoFxJoints.Chest : joint;
		_anchors.BaseOffset = effect ? Vector3.Zero : Vector( _inspector.EffectOffset() );
		_anchors.Bolted = _inspector.PickedBolted();
		_anchors.Movable = _inspector.PickedKind() != "Ghost" && _inspector.CanSet( "Offset" );
		if ( !_anchors.Busy ) _anchors.Offset = Vector( _inspector.PickedOffset() );
	}

	static Vector3 Vector( List<float> v ) => v is null ? Vector3.Zero : new Vector3( v[0], v[1], v[2] );

	// ---- Every frame

	public override void Tick()
	{
		base.Tick();
		if ( _effects is null ) return;

		// The library changed under it (removed elsewhere, worn or taken off by an outfit): the open effect goes, or
		// its wear switch follows
		if ( _shownChanges != _effects.Changes )
		{
			_shownChanges = _effects.Changes;
			if ( _id != "" && _effects.Library.IndexOf( _id ) < 0 ) CloseEffect();
			else if ( _id != "" ) ShowWorn();
		}

		TickRename( false );
		if ( _previewDue && _pickedPreset == "" && RealTime.Now - _changedAt > PreviewAfter ) ShowDraft();
		// A draft that plays is saved once it rests (worn, it reaches other players then); one with a mistake waits
		if ( _saveDue && !_previewDue && _error == "" && _lastGood == _draft && !_anchors.Busy && RealTime.Now - _changedAt > SaveAfter )
		{
			_saveDue = false;
			if ( Dirty ) SaveNow();
		}

		if ( _previewing )
		{
			var first = _previewBar is not null && _previewBar.FirstPerson;
			var view = first ? 1 : 2;
			if ( CameraView != view ) CameraView = view;
			if ( _effects.PreviewFirstPerson != first ) _effects.PreviewFirstPerson = first;
		}

		var editing = !_previewing && _id != "" && _pickedPreset == "";
		_anchors.Shown = editing;
		if ( editing ) FeedAnchors();
		_anchors.Tick( MouseOwner is null );
		ShowHover();
	}

	// Compiles the draft: a good one shows on you at once; a mistake is said where it is, the last good one stays on
	void ShowDraft()
	{
		_previewDue = false;
		if ( _id == "" ) return;
		var program = _effects.Compile( _draft );
		var error = "";
		if ( program.IsGood )
		{
			_lastGood = _draft;
			_effects.ShowPreview( _draft );
		}
		else
		{
			var mistake = program.Errors[0];
			error = $"Line {mistake.Line}: {mistake.Message}";
		}
		if ( error == _error ) return;
		_error = error;
		ShowButtons();
		_inspector.Use( _id, _recipe, _error, _oldDraft );
	}

	// The hovered joint's name beside it, and what a move under way is doing
	void ShowHover()
	{
		var hovered = _anchors.HoveredJoint;
		if ( hovered != _shownHovered )
		{
			_shownHovered = hovered;
			var names = PicassoEffectControls.Joints();
			_jointLabel.Text = hovered >= 0 && hovered < names.Count ? PicassoEffectControls.JointWords( names[hovered] ) : "";
			_jointLabel.SetClass( "hidden", hovered < 0 );
		}
		if ( hovered >= 0 )
		{
			var scale = ScaleFromScreen;
			var origin = Stage.Box.Rect.Position;
			_jointLabel.Style.Left = Sandbox.UI.Length.Pixels( (_anchors.HoveredAt.x - origin.x) * scale + 12f );
			_jointLabel.Style.Top = Sandbox.UI.Length.Pixels( (_anchors.HoveredAt.y - origin.y) * scale - 8f );
		}
		var status = _anchors.Status;
		if ( status != _shownStatus )
		{
			_shownStatus = status;
			_status.Text = status;
			_status.SetClass( "hidden", status == "" );
		}
	}

	// A typed name is used half a second after the last key (or now): the script's Effect.Name follows it
	void TickRename( bool now )
	{
		if ( _id == "" ) return;
		var typed = _name.Text ?? "";
		if ( typed != _nameShown )
		{
			_nameShown = typed;
			_namedAt = RealTime.Now;
			if ( !now ) return;
		}
		if ( _namedAt < 0f || (!now && RealTime.Now - _namedAt < RenameAfter) ) return;
		_namedAt = -1f;
		var clean = PicassoEffectLibrary.CleanName( typed );
		if ( clean == "" || clean == PicassoEffectLibrary.CleanName( _nameText ) ) return;
		_nameText = clean;
		var named = _recipe.Field( PicassoEffectRecipe.EffectOwner, "Name" );
		if ( named is null || named.Plain ) SetDraft( PicassoEffectRecipe.Set( _draft, PicassoEffectRecipe.EffectOwner, "Name", PicassoEffectRecipe.Text( clean ) ), "name" );
		ShowButtons();
	}

	// One view at a time: your effects (left; a tried preset on the right) or the open effect (right); preview: neither
	void ShowPanes()
	{
		var editing = _id != "";
		var trying = _pickedPreset != "";
		LeftDock.SetClass( "hidden", _previewing || editing );
		RightDock.SetClass( "hidden", _previewing || (!editing && !trying) );
		_presetPane.SetClass( "hidden", !trying );
		_inspector.SetClass( "hidden", trying || !editing );
		ShowButtons();
	}

	void ShowButtons()
	{
		var open = _id != "" && _pickedPreset == "";
		var dirty = Dirty;
		_qualityButton.SetClass( "hidden", open || _postFx is null );
		_lookButton.SetClass( "hidden", open );
		_undoButton.SetClass( "hidden", !open );
		_redoButton.SetClass( "hidden", !open );
		_undoButton.SetEnabled( _undo.Count > 0, "Nothing to undo" );
		_redoButton.SetEnabled( _redo.Count > 0, "Nothing to redo" );
		_savedWord.SetClass( "hidden", !open );
		_savedWord.Text = !dirty ? "Saved" : _error != "" ? "Not saved" : "Saving";
		_savedWord.SetClass( "error", dirty && _error != "" );
		_savedWord.Tooltip = !dirty ? "Every change is saved by itself; Versions has the earlier ones" : _error != "" ? "It has a mistake: fix it and it saves" : "";
		_publishButton.SetClass( "hidden", !open );
		_previewButton.SetClass( "hidden", !_previewing && !open && _pickedPreset == "" );
	}

	void Say( string message, string kind ) => PicassoToasts.Show( this, message, kind, "", null );
}
