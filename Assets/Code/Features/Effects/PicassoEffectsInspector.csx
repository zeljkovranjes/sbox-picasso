/// <summary>
/// The Effects workspace's right dock while an effect is open: its header (filled by the page: back, name, wear switch,
/// More), then one tab at a time, the controls and the code always the same script (<see cref="PicassoEffectRecipe"/>
/// reads and writes the plain lines; the code editor shows the whole of it). Over every tab but Code: the mistake that
/// stops it (if any), what only the code shows (if anything) and a draft kept from last time.
/// - Place: the layers (the whole effect first, then each with its visibility; Add layer offers ready-made ones;
///   right-click renames, duplicates or removes) and where the picked one sits: its joint (also a ring on your
///   character), then Advanced (folded, remembered): locked to the joint and its offset in numbers (the gizmo moves it).
/// - Look: the layers again (no whole effect: it has no look) and the picked one's look: a few plain controls, then
///   Advanced with the rest; the knobs its script declares (Settings) follow while you wear it.
/// - Plays: when it plays (always, on a moment, while moving or sprinting; how long; folded, a skin part's colour).
/// - Code: the shared code editor, docked (completion, reference, find …): typing changes the controls 0.4 s later, a
///   control changes the code at once (one undo step each in the code).
/// A setting the code decides shows dimmed with "Set in the code". The tab is remembered. Nothing here saves: every
/// change goes to the page's draft (<see cref="Change"/>), which previews it.
/// </summary>
public sealed class PicassoEffectsInspector : Sandbox.UI.Panel
{
	PicassoEffectsSystem _effects;
	PicassoSegmented _tabs;
	// The last tab with controls (Ctrl+E goes back to it from Code)
	string _lastEdit = Look;
	Sandbox.UI.Panel _edit;
	Sandbox.UI.Panel _code;
	Sandbox.UI.Panel _playsBox;
	Sandbox.UI.Panel _layersHead;
	Sandbox.UI.Label _fault;
	Sandbox.UI.Label _note;
	Sandbox.UI.Panel _draftBar;

	// Plays
	PicassoPropertySection _plays;
	Sandbox.UI.Label _playsNote;
	PicassoPropertyRow _whenRow;
	PicassoDropdown _when;
	PicassoPropertyRow _howRow;
	PicassoSegmented _how;
	PicassoPropertyRow _secondsRow;
	PicassoPropertyRow _partRow;
	PicassoPropertyRow _keyRow;
	PicassoPropertySection _skin;
	PicassoPropertyRow _skinPartRow;
	PicassoPropertyRow _skinColourRow;
	PicassoColourSwatch _skinSwatch;
	PicassoPropertyRow _skinGoodRow;
	string _skinColour = "#ff3030";

	// Layers and the picked one's controls
	Sandbox.UI.Panel _layers;
	PicassoIconButton _addLayer;
	Sandbox.UI.Panel _controls;
	List<PicassoEffectControl> _bound = new List<PicassoEffectControl>();
	List<PicassoPropertyRow> _boundRows = new List<PicassoPropertyRow>();
	List<PicassoColourSwatch> _boundSwatches = new List<PicassoColourSwatch>();
	List<PicassoSlider> _offset = new List<PicassoSlider>();
	PicassoEffectParams _params;

	PicassoEffectRecipe _recipe = PicassoEffectRecipe.Read( "" );
	string _id = "";
	string _shape = "";
	bool _refreshing;

	public PicassoEffectsInspector( PicassoEffectsSystem effects )
	{
		_effects = effects;
		AddClass( "fx-inspector" );

		Header = AddChild<Sandbox.UI.Panel>( "fx-inspector-head" );
		_tabs = AddChild( new PicassoSegmented() );
		_tabs.AddClass( "fx-inspector-tabs" );
		_tabs.Add( Place, "Place", "", "" );
		_tabs.Add( Look, "Look", "", "" );
		_tabs.Add( Plays, "Plays", "", "" );
		_tabs.Add( Code, "Code", "", "Ctrl+E" );
		var kept = PicassoUiMemory.Get( "effects/inspector", Look );
		if ( kept != Place && kept != Plays && kept != Code ) kept = Look;
		if ( kept != Code ) _lastEdit = kept;
		_tabs.Set( kept, false );
		_tabs.Changed = value => ShowTab( value );

		_edit = AddChild<Sandbox.UI.Panel>( "fx-edit picasso-scroll" );
		_code = AddChild<Sandbox.UI.Panel>( "fx-code" );
		Editor = _code.AddChild( new PicassoCodeEditor( effects ) );
		Editor.Dock();

		_fault = _edit.AddChild( new Sandbox.UI.Label( "" ) );
		_fault.AddClass( "fx-fault-line" );
		_note = _edit.AddChild( new Sandbox.UI.Label( "" ) );
		_note.AddClass( "fx-note" );
		_draftBar = _edit.AddChild<Sandbox.UI.Panel>( "fx-draft-bar" );
		_draftBar.AddChild( new Sandbox.UI.Label( "Unsaved changes from last time" ) ).AddClass( "fx-draft-words" );
		System.Action discard = () => { if ( Discard is not null ) Discard(); };
		_draftBar.AddChild( new PicassoButton( "Discard changes", "ghost", discard ) );

		_playsBox = _edit.AddChild<Sandbox.UI.Panel>( "fx-plays" );
		BuildPlays();

		_layersHead = _edit.AddChild<Sandbox.UI.Panel>( "fx-layers-head" );
		_layersHead.AddChild( new Sandbox.UI.Label( "Layers" ) ).AddClass( "fx-heading" );
		_layersHead.AddChild<Sandbox.UI.Panel>( "fx-spacer" );
		System.Action add = AddLayerMenu;
		_addLayer = _layersHead.AddChild( new PicassoIconButton( "add", "Add layer", "", add ) );
		_layers = _edit.AddChild<Sandbox.UI.Panel>( "fx-layers" );
		_controls = _edit.AddChild<Sandbox.UI.Panel>( "fx-controls" );
		_params = _edit.AddChild( new PicassoEffectParams( effects ) );
		_params.Use( "" );

		ApplyTab();
	}

	/// <summary>The tabs' values (<see cref="Tab"/>).</summary>
	public const string Place = "place";
	public const string Look = "look";
	public const string Plays = "plays";
	public const string Code = "code";

	/// <summary>The header row over the tabs: the page puts the way back, the name, the wear switch and More in it.</summary>
	public Sandbox.UI.Panel Header { get; private set; }

	/// <summary>The docked code editor (Code tab).</summary>
	public PicassoCodeEditor Editor { get; private set; }

	/// <summary>The layer picked (its name), or <see cref="PicassoEffectRecipe.EffectOwner"/> for the whole effect.</summary>
	public string Selected { get; private set; } = PicassoEffectRecipe.EffectOwner;

	/// <summary>The tab showing: <see cref="Place"/>, <see cref="Look"/>, <see cref="Plays"/> or <see cref="Code"/>.</summary>
	public string Tab => _tabs.Value;

	/// <summary>Whether the Code tab shows.</summary>
	public bool CodeShown => _tabs.Value == Code;

	/// <summary>The page's draft now.</summary>
	public System.Func<string> Draft { get; set; }
	/// <summary>The draft changed by a control: the new script and what changed (changes with the same key in a row are one undo step).</summary>
	public System.Action<PicassoEffectsChange> Changes { get; set; }

	void Change( string text, string key )
	{
		var changes = Changes;
		if ( changes is null ) return;
		var change = new PicassoEffectsChange();
		change.Text = text;
		change.Key = key;
		changes( change );
	}
	/// <summary>The page's undo (a toast's Undo).</summary>
	public System.Action Undo { get; set; }
	/// <summary>Save (Ctrl+S in the code).</summary>
	public System.Action Save { get; set; }
	/// <summary>Throw the unsaved draft away.</summary>
	public System.Action Discard { get; set; }
	/// <summary>The tab changed (true: Code).</summary>
	public System.Action<bool> TabChanged { get; set; }
	/// <summary>The effect's name for the code editor's title.</summary>
	public System.Func<string> EffectName { get; set; }

	string Text() => Draft is null ? "" : Draft();

	// ---- Showing

	/// <summary>
	/// Shows effect <paramref name="id"/> as <paramref name="recipe"/> reads it, with the mistake that stops it
	/// (<paramref name="error"/>, "" for none) and whether its draft is one kept from last time.
	/// </summary>
	public void Use( string id, PicassoEffectRecipe recipe, string error, bool oldDraft )
	{
		var other = id != _id;
		_id = id;
		_recipe = recipe;
		if ( other )
		{
			// Opened on its first layer (its look), else the whole effect
			Selected = recipe.Layers.Count > 0 ? recipe.Layers[0].Name : PicassoEffectRecipe.EffectOwner;
			_params.Use( id );
			if ( CodeShown ) OpenCode();
		}
		else if ( CodeShown && Editor.IsOpen ) Editor.SyncText( recipe.Source );

		if ( Selected != PicassoEffectRecipe.EffectOwner && recipe.Layer( Selected ) is null ) Selected = PicassoEffectRecipe.EffectOwner;
		FitSelected();
		_fault.Text = error;
		_fault.SetClass( "hidden", error == "" );
		var note = recipe.CodeNote();
		_note.Text = note;
		_note.SetClass( "hidden", note == "" );
		_draftBar.SetClass( "hidden", !oldDraft );

		var shape = Shape();
		if ( shape != _shape )
		{
			_shape = shape;
			BuildLayers();
			BuildControls();
		}
		Refresh();
	}

	/// <summary>Picks a layer (its name) or the whole effect.</summary>
	public void PickLayer( string owner )
	{
		if ( owner == Selected ) return;
		Selected = owner;
		_shape = Shape();
		BuildLayers();
		BuildControls();
		Refresh();
	}

	/// <summary>Shows the Code tab, or back to the last tab with controls.</summary>
	public void ShowCode( bool code ) => ShowTab( code ? Code : _lastEdit );

	/// <summary>Shows tab <paramref name="tab"/> (<see cref="Place"/>, <see cref="Look"/>, <see cref="Plays"/>, <see cref="Code"/>); remembered.</summary>
	public void ShowTab( string tab )
	{
		if ( tab != Place && tab != Look && tab != Plays && tab != Code ) return;
		if ( _tabs.Value != tab ) _tabs.Set( tab, false );
		if ( tab != Code ) _lastEdit = tab;
		PicassoUiMemory.Set( "effects/inspector", tab );
		ApplyTab();
		FitSelected();
		var shape = Shape();
		if ( shape != _shape )
		{
			_shape = shape;
			BuildLayers();
			BuildControls();
			Refresh();
		}
		if ( tab == Code ) OpenCode();
		if ( TabChanged is not null ) TabChanged( tab == Code );
	}

	void ApplyTab()
	{
		var tab = _tabs.Value;
		var layered = tab == Place || tab == Look;
		_edit.SetClass( "hidden", tab == Code );
		_code.SetClass( "hidden", tab != Code );
		_playsBox.SetClass( "hidden", tab != Plays );
		_layersHead.SetClass( "hidden", !layered );
		_layers.SetClass( "hidden", !layered );
		_controls.SetClass( "hidden", !layered );
		_params.SetClass( "hidden", tab != Look );
	}

	// Look has no whole effect (it has no look of its own): the first layer instead, when there is one; Place starts an
	// afterimage (it has no place of its own) at the whole effect
	void FitSelected()
	{
		if ( _tabs.Value == Look && Selected == PicassoEffectRecipe.EffectOwner && _recipe.Layers.Count > 0 ) Selected = _recipe.Layers[0].Name;
		if ( _tabs.Value == Place && PickedKind() == "Ghost" ) Selected = PicassoEffectRecipe.EffectOwner;
	}

	/// <summary>Opens the draft in the docked code editor (again: another effect, or after Discard).</summary>
	public void OpenCode()
	{
		if ( _id == "" ) return;
		var document = new PicassoCodeDocument();
		document.Title = EffectName is null ? "Effect" : EffectName();
		document.Source = Text();
		System.Func<string, PicassoFxError> check = source =>
		{
			var program = _effects.Compile( source );
			return program.IsGood ? null : program.Errors[0];
		};
		document.Check = check;
		System.Action<string> changed = source => { if ( Changes is not null && source != Text() ) Change( source, "code" ); };
		document.Changed = changed;
		System.Action<string> save = source =>
		{
			if ( Changes is not null && source != Text() ) Change( source, "code" );
			if ( Save is not null ) Save();
			Editor.MarkSaved();
		};
		document.Save = save;
		System.Action<string> tryExample = source => _effects.ShowPreview( source );
		document.TryExample = tryExample;
		Editor.OpenDocument( document );
		Editor.Describe( "Effect code", "", "" );
	}

	/// <summary>Closes the code (the workspace leaves, or no effect is open).</summary>
	public void CloseCode()
	{
		if ( Editor.IsOpen ) Editor.Close();
	}

	// What decides which rows there are: the picked one, the layers, which settings the code decides
	string Shape()
	{
		var text = new System.Text.StringBuilder();
		text.Append( _tabs.Value ).Append( '|' ).Append( _id ).Append( '|' ).Append( Selected ).Append( '|' );
		foreach ( var layer in _recipe.Layers ) text.Append( layer.Name ).Append( ':' ).Append( layer.Kind ).Append( layer.UsedInCode ? "*" : "" ).Append( layer.ShapeCode ).Append( ',' );
		text.Append( '|' ).Append( _recipe.TriggerInCode ? "t" : "" );
		var fields = Selected == PicassoEffectRecipe.EffectOwner ? _recipe.EffectFields : (_recipe.Layer( Selected ) is null ? null : _recipe.Layer( Selected ).Fields);
		if ( fields is not null ) foreach ( var f in fields ) text.Append( f.Field ).Append( f.Plain ? "" : "!" ).Append( f.InCode ? "~" : "" ).Append( ';' );
		return text.ToString();
	}

	// ---- Plays

	void BuildPlays()
	{
		_plays = _playsBox.AddChild( new PicassoPropertySection( "When it plays", true ) );
		_playsNote = _plays.Content.AddChild( new Sandbox.UI.Label( "When it plays is set in the code: change it in Code." ) );
		_playsNote.AddClass( "fx-note" );

		_whenRow = _plays.Add( new PicassoPropertyRow( "When", "fx-when" ) );
		_whenRow.SetTip( "Always, or when something happens to you" );
		_when = _whenRow.AddDropdown();
		var trigger = new PicassoFxTrigger();
		foreach ( var happens in new string[] { "always", "shoot", "jump", "land", "kill", "reload", "hit", "moving", "sprinting", "hurt", "death", "respawn", "crouch", "sprint", "weapon", "key" } )
			_when.Add( happens, trigger.Words[trigger.Events.IndexOf( happens )] );
		_when.Default = PicassoFxTrigger.Always;
		_when.Changed = value => WritePlays();

		_howRow = _plays.Add( new PicassoPropertyRow( "How long", "fx-how" ) );
		_howRow.SetTip( "Once each time, for some seconds, or until the next time" );
		_how = new PicassoSegmented();
		_howRow.AddControl( _how );
		_how.Add( PicassoFxTrigger.Once, "Once", "", "Plays once each time" );
		_how.Add( PicassoFxTrigger.For, "Seconds", "", "Shows for the seconds below each time" );
		_how.Add( PicassoFxTrigger.Toggle, "Till next", "", "Shows until the next time, then hides" );
		_how.Changed = value => WritePlays();

		_secondsRow = _plays.Add( new PicassoPropertyRow( "Seconds", "fx-seconds" ) );
		var seconds = _secondsRow.AddSlider();
		seconds.Min = 0.1f;
		seconds.Max = 10f;
		seconds.Default = 2f;
		seconds.Step = 0.1f;
		seconds.Decimals = 1;
		seconds.Unit = "s";
		seconds.Changed = value => WritePlays();

		_partRow = _plays.Add( new PicassoPropertyRow( "Part hit", "fx-part" ) );
		var part = _partRow.AddDropdown();
		part.Add( "", "Any part" );
		foreach ( var p in trigger.Parts ) part.Add( p, PicassoEffectRecipe.Words( p ) );
		part.Changed = value => WritePlays();

		_keyRow = _plays.Add( new PicassoPropertyRow( "Key", "fx-key" ) );
		var key = _keyRow.AddDropdown();
		foreach ( var c in "abcdefghijklmnopqrstuvwxyz0123456789" ) key.Add( c.ToString(), c.ToString().ToUpperInvariant() );
		key.Changed = value => WritePlays();

		// Rare: a skin part's colour when it plays
		_skin = _plays.Content.AddChild( new PicassoPropertySection( "Skin colour", false ) );
		_skinPartRow = _skin.Add( new PicassoPropertyRow( "Part", "fx-skin-part" ) );
		_skinPartRow.SetTip( "A part of your skin it colours each time it plays" );
		var skinPart = _skinPartRow.AddDropdown();
		skinPart.Add( "", "None" );
		foreach ( var p in trigger.Parts ) skinPart.Add( p, PicassoEffectRecipe.Words( p ) );
		skinPart.Changed = value => WritePlays();
		_skinColourRow = _skin.Add( new PicassoPropertyRow( "Colour", "fx-skin-colour" ) );
		_skinSwatch = new PicassoColourSwatch();
		_skinColourRow.AddControl( _skinSwatch );
		System.Action pickSkin = () =>
		{
			System.Action<string> picked = hex =>
			{
				_skinColour = hex;
				_skinSwatch.Show( hex );
				WritePlays();
			};
			PicassoColourPanel.OpenBelow( _skinSwatch, _skinColour, picked, picked );
		};
		_skinSwatch.Clicked = pickSkin;
		_skinGoodRow = _skin.Add( new PicassoPropertyRow( "Keep it", "fx-skin-good" ) );
		_skinGoodRow.SetTip( "The colour stays instead of going back after a moment" );
		_skinGoodRow.AddToggle().Changed = on => WritePlays();
	}

	void ShowPlays()
	{
		var t = _recipe.Trigger;
		var inCode = _recipe.TriggerInCode;
		_playsNote.SetClass( "hidden", !inCode );
		_whenRow.SetClass( "code-only", inCode );
		_when.Set( inCode ? PicassoFxTrigger.Always : t.Event, false );
		var always = inCode || t.Event == PicassoFxTrigger.Always;
		var lasting = !always && t.IsWhile( t.Event );
		_howRow.SetClass( "hidden", always || lasting );
		_how.Set( t.Mode, false );
		_secondsRow.SetClass( "hidden", always || lasting || t.Mode != PicassoFxTrigger.For );
		_secondsRow.Slider.Set( t.Seconds, false );
		_partRow.SetClass( "hidden", always || t.Event != "hurt" );
		_partRow.Dropdown.Set( t.HurtPart, false );
		_keyRow.SetClass( "hidden", always || t.Event != "key" );
		_keyRow.Dropdown.Set( t.Key, false );
		_skin.SetClass( "hidden", always || lasting );
		_skinPartRow.Dropdown.Set( t.SkinPart, false );
		if ( t.SkinPart != "" ) _skinColour = t.SkinColour;
		_skinSwatch.Show( _skinColour );
		_skinColourRow.SetClass( "hidden", t.SkinPart == "" );
		_skinGoodRow.SetClass( "hidden", t.SkinPart == "" );
		_skinGoodRow.Toggle.Set( t.SkinForGood, false );
	}

	void WritePlays()
	{
		if ( _refreshing || _recipe.TriggerInCode || Changes is null ) return;
		var t = new PicassoFxTrigger();
		t.Event = _when.Value == "" ? PicassoFxTrigger.Always : _when.Value;
		t.Mode = _how.Value == "" ? PicassoFxTrigger.Once : _how.Value;
		t.Seconds = _secondsRow.Slider.Value;
		t.HurtPart = _partRow.Dropdown.Value;
		t.Key = _keyRow.Dropdown.Value == "" ? "g" : _keyRow.Dropdown.Value;
		t.SkinPart = _skinPartRow.Dropdown.Value;
		t.SkinColour = _skinColour;
		t.SkinForGood = _skinGoodRow.Toggle.Value;
		var source = Text();
		if ( t.AnsweredInCode( source, t.Event ) )
		{
			PicassoToasts.Show( this, "Its code already does something then: change it in Code", "error", "", null );
			Refresh();
			return;
		}
		var written = t.Write( source );
		if ( written != source ) Change( written, "plays" );
	}

	// ---- Layers

	void BuildLayers()
	{
		_layers.DeleteChildren( true );
		if ( _tabs.Value != Look ) LayerRow( PicassoEffectRecipe.EffectOwner, "Whole effect", "effects", null );
		foreach ( var layer in _recipe.Layers ) LayerRow( layer.Name, PicassoEffectRecipe.Words( layer.Name ), PicassoEffectControls.KindIcon( layer.Kind ), layer );
		var full = _recipe.Layers.Count >= PicassoEffectRecipe.MostLayers;
		_addLayer.SetEnabled( !full, $"An effect has {PicassoEffectRecipe.MostLayers} layers at most" );
	}

	void LayerRow( string owner, string words, string icon, PicassoEffectRecipeLayer layer )
	{
		var row = _layers.AddChild( new PicassoEffectsRow() );
		row.AddClass( "fx-layer" );
		row.SetClass( "picked", owner == Selected );
		PicassoIcons.Add( row, icon ).AddClass( "fx-layer-icon" );
		PicassoText.Clip( row.AddChild( new Sandbox.UI.Label( words ) ) ).AddClass( "fx-layer-name" );
		if ( layer is not null )
		{
			var kind = PicassoEffectControls.KindWords( layer.Kind );
			// Named after its kind ("Sparks"): no second word saying so
			if ( kind != words ) row.AddChild( new Sandbox.UI.Label( kind ) ).AddClass( "fx-layer-kind" );
			var off = layer.Field( "Off" );
			var hidden = off is not null && off.Start >= 0 && PicassoEffectRecipe.BoolOf( off.Code ) == 1;
			var plain = off is null || off.Plain;
			System.Action flip = () => Write( owner, "Off", hidden ? null : "true", "off:" + owner );
			var eye = row.AddChild( new PicassoIconButton( hidden ? "preview-off" : "preview", hidden ? "Show layer" : "Hide layer", "", flip ) );
			eye.AddClass( "fx-layer-eye" );
			if ( !plain ) eye.SetEnabled( false, "Set in the code" );
			row.SetClass( "off", hidden );
			// The picked layer's actions, shown (right-click offers them too)
			if ( owner == Selected )
			{
				System.Action rename = () => RenameLayer( row, owner );
				row.AddChild( new PicassoIconButton( "edit", "Rename layer", "", rename ) ).AddClass( "fx-layer-eye" );
				System.Action copy = () => DuplicateLayer( owner );
				row.AddChild( new PicassoIconButton( "duplicate", "Duplicate layer", "", copy ) ).AddClass( "fx-layer-eye" );
				System.Action remove = () => RemoveLayer( owner );
				var why = _recipe.WhyNotRemovable( owner );
				var removeButton = row.AddChild( new PicassoIconButton( "delete", "Remove layer", "", remove ) );
				removeButton.AddClass( "fx-layer-eye" );
				if ( why != "" ) removeButton.SetEnabled( false, why );
			}
		}
		System.Action pick = () => PickLayer( owner );
		row.Clicked = pick;
		if ( layer is null ) return;
		System.Action menu = () => LayerMenu( row, owner );
		row.MenuRequested = menu;
	}

	void LayerMenu( Sandbox.UI.Panel row, string owner )
	{
		var menu = PicassoContextMenu.OpenAt( this, Mouse.Position );
		menu.AddHeading( PicassoEffectRecipe.Words( owner ) );
		System.Action rename = () => RenameLayer( row, owner );
		System.Action duplicate = () => DuplicateLayer( owner );
		System.Action remove = () => RemoveLayer( owner );
		var full = _recipe.Layers.Count >= PicassoEffectRecipe.MostLayers;
		var why = _recipe.WhyNotRemovable( owner );
		menu.Add( "edit", "Rename", "", true, "", rename );
		menu.Add( "duplicate", "Duplicate", "", !full, $"An effect has {PicassoEffectRecipe.MostLayers} layers at most", duplicate );
		menu.AddSeparator();
		menu.Add( "delete", "Remove layer", "", why == "", why, remove );
	}

	void AddLayerMenu()
	{
		var menu = PicassoContextMenu.OpenAt( this, Mouse.Position );
		menu.AddHeading( "Add layer" );
		foreach ( var preset in PicassoEffectControls.LayerPresets() )
		{
			string name = preset;
			System.Action add = () => AddLayer( name );
			menu.Add( PicassoEffectControls.KindIcon( PicassoEffectControls.PresetKind( name ) ), name, "", true, "", add );
		}
	}

	void AddLayer( string preset )
	{
		if ( Changes is null || _recipe.Layers.Count >= PicassoEffectRecipe.MostLayers ) return;
		var source = Text();
		var name = PicassoEffectRecipe.FreeName( source, PicassoEffectRecipe.Clean( preset ) );
		Change( PicassoEffectRecipe.AddLayer( source, PicassoEffectControls.PresetBlock( preset, name ) ), "add" );
		PickLayer( name );
	}

	void DuplicateLayer( string owner )
	{
		if ( Changes is null || _recipe.Layers.Count >= PicassoEffectRecipe.MostLayers ) return;
		var source = Text();
		var written = PicassoEffectRecipe.DuplicateLayer( source, owner );
		if ( written == source ) return;
		var copy = "";
		var before = new HashSet<string>();
		foreach ( var layer in _recipe.Layers ) before.Add( layer.Name );
		Change( written, "duplicate" );
		foreach ( var layer in PicassoEffectRecipe.Read( written ).Layers ) if ( !before.Contains( layer.Name ) ) copy = layer.Name;
		if ( copy != "" ) PickLayer( copy );
	}

	void RemoveLayer( string owner )
	{
		if ( Changes is null ) return;
		var source = Text();
		var written = PicassoEffectRecipe.RemoveLayer( source, owner );
		if ( written == source )
		{
			PicassoToasts.Show( this, _recipe.WhyNotRemovable( owner ), "error", "", null );
			return;
		}
		Change( written, "remove" );
		PickLayer( PicassoEffectRecipe.EffectOwner );
		System.Action undo = () => { if ( Undo is not null ) Undo(); };
		PicassoToasts.Show( this, "Removed " + PicassoEffectRecipe.Words( owner ), "info", "Undo", undo );
	}

	void RenameLayer( Sandbox.UI.Panel row, string owner )
	{
		var popover = PicassoPopover.Below( row );
		popover.StyleSheet.Load( "/Code/Features/Effects/PicassoEffectsPage.scss" );
		popover.AddClass( "fx-rename" );
		var entry = popover.AddChild( new Sandbox.UI.TextEntry() );
		entry.AddClass( "picasso-field" );
		entry.Text = PicassoEffectRecipe.Words( owner );
		System.Action done = () =>
		{
			var source = Text();
			var name = PicassoEffectRecipe.Clean( entry.Text ?? "" );
			var written = PicassoEffectRecipe.RenameLayer( source, owner, name );
			popover.Close();
			if ( written == source || !_effects.Compile( written ).IsGood )
			{
				if ( name != owner ) PicassoToasts.Show( this, "That name is taken: try another", "error", "", null );
				return;
			}
			if ( Selected == owner ) Selected = name;
			Change( written, "rename" );
		};
		popover.AddChild( new PicassoButton( "Rename layer", "primary", done ) );
		entry.Focus();
	}

	// ---- The picked one's controls

	void BuildControls()
	{
		_controls.DeleteChildren( true );
		_bound.Clear();
		_boundRows.Clear();
		_boundSwatches.Clear();
		_offset.Clear();

		var effect = Selected == PicassoEffectRecipe.EffectOwner;
		var layer = effect ? null : _recipe.Layer( Selected );
		if ( !effect && layer is null ) return;
		var place = _tabs.Value == Place;
		var controls = effect ? PicassoEffectControls.ForEffect() : PicassoEffectControls.For( layer.Kind );
		var title = effect ? "Whole effect" : PicassoEffectRecipe.Words( layer.Name );
		var basic = _controls.AddChild( new PicassoPropertySection( title, true ) );
		basic.AddClass( "fx-basic" );
		var advanced = _controls.AddChild( new PicassoPropertySection( "Advanced", false ) );
		foreach ( var control in controls )
		{
			// Place has where it sits; Look the rest
			if ( IsPlace( control.Field ) != place ) continue;
			var section = control.Advanced ? advanced : basic;
			if ( control.Kind == PicassoEffectControl.Offset ) OffsetRows( section, control );
			else Bind( section, control );
		}
		if ( advanced.Rows.Count == 0 ) advanced.Delete( true );
		if ( basic.Rows.Count > 0 ) return;
		basic.Delete( true );
		var why = effect ? "No layers yet: add one" : "An afterimage copies your whole body: it has no place of its own";
		_controls.AddChild( new Sandbox.UI.Label( why ) ).AddClass( "fx-note" );
	}

	// The fields the Place tab shows: where it sits
	static bool IsPlace( string field ) => field == "Joint" || field == "ToJoint" || field == "Offset" || field == "Bolted";

	void Bind( PicassoPropertySection section, PicassoEffectControl control )
	{
		var owner = Selected;
		var field = control.Field;
		var key = "field:" + owner + "." + field;
		var row = section.Add( new PicassoPropertyRow( control.Label, "fx-" + control.Kind ) );
		row.SetTip( control.Tip );
		PicassoColourSwatch swatch = null;

		if ( control.Kind == PicassoEffectControl.Number )
		{
			var slider = row.AddSlider();
			slider.Min = control.Min;
			slider.Max = control.Max;
			slider.Default = control.Default;
			slider.Step = control.Step;
			slider.Decimals = control.Decimals;
			slider.Unit = control.Unit;
			slider.Changed = value => Write( owner, field, MathF.Abs( value - slider.Default ) < 0.0005f ? null : PicassoEffectRecipe.Number( value ), key );
		}
		else if ( control.Kind == PicassoEffectControl.Colour )
		{
			swatch = new PicassoColourSwatch();
			row.AddControl( swatch );
			var picker = swatch;
			System.Action open = () =>
			{
				System.Action<string> picked = hex => Write( owner, field, PicassoEffectRecipe.Colour( hex ), key );
				PicassoColourPanel.OpenBelow( picker, HexOf( control ), picked, picked );
			};
			swatch.Clicked = open;
			System.Func<bool> changed = () => IsSet( owner, field );
			row.ChangedWhen = changed;
			System.Action reset = () => Write( owner, field, null, key );
			row.ResetWith = reset;
		}
		else if ( control.Kind == PicassoEffectControl.Toggle )
		{
			var toggle = row.AddToggle();
			toggle.Default = control.DefaultText == "true";
			toggle.Changed = on => Write( owner, field, on == toggle.Default ? null : PicassoEffectRecipe.Bool( on ), key );
		}
		else if ( control.Kind == PicassoEffectControl.Choice )
		{
			var dropdown = row.AddDropdown();
			for ( int i = 0; i < control.Choices.Count; i++ ) dropdown.Add( control.Choices[i], control.ChoiceWords[i] );
			dropdown.Default = control.DefaultText;
			dropdown.Changed = value => Write( owner, field, value == dropdown.Default || value == "" ? null : PicassoEffectRecipe.Choice( control.Space, value ), key );
		}
		else if ( control.Kind == PicassoEffectControl.Joint )
		{
			var dropdown = row.AddDropdown();
			var effect = owner == PicassoEffectRecipe.EffectOwner;
			if ( !effect ) dropdown.Add( "", field == "ToJoint" ? "None" : "Default" );
			for ( int i = 0; i < control.Choices.Count; i++ ) dropdown.Add( control.Choices[i], control.ChoiceWords[i] );
			dropdown.Default = effect ? "Chest" : "";
			dropdown.Changed = value => Write( owner, field, value == "" || (effect && value == "Chest" && !IsSet( owner, field )) ? null : PicassoEffectRecipe.Choice( "Joint", value ), key );
			if ( field == "Joint" ) row.SetTip( control.Tip );
		}
		else if ( control.Kind == PicassoEffectControl.Sound )
		{
			var dropdown = row.AddDropdown();
			for ( int i = 0; i < control.Choices.Count; i++ ) dropdown.Add( control.Choices[i], control.ChoiceWords[i] );
			dropdown.Default = "";
			dropdown.Changed = value => Write( owner, field, value == "" ? null : PicassoEffectRecipe.Text( value ), key );
		}
		else if ( control.Kind == PicassoEffectControl.Shape )
		{
			var dropdown = row.AddDropdown();
			for ( int i = 0; i < control.Choices.Count; i++ ) dropdown.Add( control.Choices[i], control.ChoiceWords[i] );
			dropdown.Changed = value =>
			{
				if ( _refreshing || Changes is null || value == "" ) return;
				var source = Text();
				var written = PicassoEffectRecipe.SetShape( source, owner, "Shapes." + value );
				if ( written != source ) Change( written, key );
			};
		}

		_bound.Add( control );
		_boundRows.Add( row );
		_boundSwatches.Add( swatch );
	}

	// The offset in numbers: forward, left, up (the gizmo on your character moves it too)
	void OffsetRows( PicassoPropertySection section, PicassoEffectControl control )
	{
		var owner = Selected;
		var key = "field:" + owner + ".Offset";
		var words = new string[] { "Forward", "Left", "Up" };
		for ( int axis = 0; axis < 3; axis++ )
		{
			var row = section.Add( new PicassoPropertyRow( words[axis], "fx-offset" ) );
			row.SetTip( control.Tip );
			var slider = row.AddSlider();
			slider.Min = control.Min;
			slider.Max = control.Max;
			slider.Default = 0f;
			slider.Decimals = 1;
			slider.Unit = "in";
			slider.Changed = value => WriteOffset( owner, key );
			_offset.Add( slider );
		}
	}

	void WriteOffset( string owner, string key )
	{
		if ( _offset.Count < 3 ) return;
		var x = _offset[0].Value;
		var y = _offset[1].Value;
		var z = _offset[2].Value;
		var zero = MathF.Abs( x ) < 0.05f && MathF.Abs( y ) < 0.05f && MathF.Abs( z ) < 0.05f;
		Write( owner, "Offset", zero ? null : PicassoEffectRecipe.Vector( x, y, z ), key );
	}

	/// <summary>Writes <paramref name="owner"/>'s offset (the gizmo's move), <paramref name="key"/> the undo step's.</summary>
	public void WriteOffsetFrom( string owner, Vector3 offset, string key )
	{
		var zero = MathF.Abs( offset.x ) < 0.05f && MathF.Abs( offset.y ) < 0.05f && MathF.Abs( offset.z ) < 0.05f;
		Write( owner, "Offset", zero ? null : PicassoEffectRecipe.Vector( offset.x, offset.y, offset.z ), key );
	}

	/// <summary>
	/// Puts <paramref name="owner"/> on <paramref name="joint"/> with <paramref name="offset"/> (a click on your character:
	/// zero on a joint's ring), one undo step; moving the whole effect keeps layers on their own joints where they were
	/// (<see cref="PicassoEffectPlacing"/>).
	/// </summary>
	public void WritePlace( string owner, string joint, Vector3 offset )
	{
		if ( _refreshing || Changes is null ) return;
		var source = Text();
		var written = PicassoEffectPlacing.At( source, owner, joint, offset.x, offset.y, offset.z );
		if ( written != source ) Change( written, "place:" + owner + ":" + RealTime.Now );
	}

	void Write( string owner, string field, string code, string key )
	{
		if ( _refreshing || Changes is null ) return;
		var source = Text();
		var current = _recipe.Field( owner, field );
		if ( current is not null && !current.Plain )
		{
			PicassoToasts.Show( this, "Set in the code: change it in Code", "info", "", null );
			Refresh();
			return;
		}
		var written = PicassoEffectRecipe.Set( source, owner, field, code );
		if ( written != source ) Change( written, key );
	}

	bool IsSet( string owner, string field )
	{
		var f = _recipe.Field( owner, field );
		return f is not null && f.Start >= 0;
	}

	string CodeOf( string owner, string field )
	{
		var f = _recipe.Field( owner, field );
		return f is null || f.Start < 0 ? "" : f.Code;
	}

	string HexOf( PicassoEffectControl control )
	{
		var hex = PicassoEffectRecipe.HexOf( CodeOf( Selected, control.Field ) );
		if ( hex == "" && control.DefaultFrom != "" ) hex = PicassoEffectRecipe.HexOf( CodeOf( Selected, control.DefaultFrom ) );
		return hex == "" ? control.DefaultText : hex;
	}

	float NumberOf( PicassoEffectControl control )
	{
		var n = PicassoEffectRecipe.NumberOf( CodeOf( Selected, control.Field ) );
		if ( !float.IsNaN( n ) ) return n;
		if ( control.DefaultFrom != "" )
		{
			var from = PicassoEffectRecipe.NumberOf( CodeOf( Selected, control.DefaultFrom ) );
			if ( !float.IsNaN( from ) ) return from;
		}
		return control.Default;
	}

	/// <summary>Every control shows the draft's value again (after undo, typing in Code, a gizmo move).</summary>
	public void Refresh()
	{
		_refreshing = true;
		ShowPlays();
		for ( int i = 0; i < _bound.Count; i++ )
		{
			var control = _bound[i];
			var row = _boundRows[i];
			var field = _recipe.Field( Selected, control.Field );
			var plain = field is null || field.Plain;
			row.SetClass( "code-only", !plain );
			row.SetClass( "in-code", field is not null && field.InCode );
			var code = CodeOf( Selected, control.Field );
			if ( control.Kind == PicassoEffectControl.Number )
			{
				if ( control.DefaultFrom != "" ) row.Slider.Default = NumberDefault( control );
				row.Slider.Set( NumberOf( control ), false );
			}
			else if ( control.Kind == PicassoEffectControl.Colour ) _boundSwatches[i].Show( HexOf( control ) );
			else if ( control.Kind == PicassoEffectControl.Toggle )
			{
				var flag = PicassoEffectRecipe.BoolOf( code );
				row.Toggle.Set( flag < 0 ? control.DefaultText == "true" : flag == 1, false );
			}
			else if ( control.Kind == PicassoEffectControl.Choice || control.Kind == PicassoEffectControl.Joint )
			{
				var choice = PicassoEffectRecipe.ChoiceOf( code, control.Space );
				if ( code == "" ) choice = control.Kind == PicassoEffectControl.Joint && Selected == PicassoEffectRecipe.EffectOwner ? "Chest" : control.Kind == PicassoEffectControl.Joint ? "" : control.DefaultText;
				row.Dropdown.Set( choice, false );
			}
			else if ( control.Kind == PicassoEffectControl.Sound )
			{
				// A name it doesn't know reads as None (it plays nothing either)
				var name = PicassoEffectRecipe.TextOf( code );
				var id = name is null ? -1 : PicassoFxSounds.Find( name );
				row.Dropdown.Set( id < 0 ? "" : PicassoFxSounds.NameOf( id ), false );
			}
			else if ( control.Kind == PicassoEffectControl.Shape )
			{
				var layer = _recipe.Layer( Selected );
				var shape = layer is null ? "" : PicassoEffectRecipe.ChoiceOf( layer.ShapeCode, "Shapes" );
				row.SetClass( "code-only", shape == "" );
				row.Dropdown.Set( shape, false );
			}
		}

		if ( _offset.Count == 3 )
		{
			var v = PicassoEffectRecipe.VectorOf( CodeOf( Selected, "Offset" ) );
			var field = _recipe.Field( Selected, "Offset" );
			for ( int axis = 0; axis < 3; axis++ )
			{
				_offset[axis].Set( v is null ? 0f : v[axis], false );
				_offset[axis].Parent.SetClass( "code-only", field is not null && !field.Plain );
			}
		}
		_refreshing = false;
	}

	float NumberDefault( PicassoEffectControl control )
	{
		var from = PicassoEffectRecipe.NumberOf( CodeOf( Selected, control.DefaultFrom ) );
		return float.IsNaN( from ) ? control.Default : from;
	}

	/// <summary>The picked one's offset and joint as the 3D view needs them: the joint's script name ("" for the effect's own).</summary>
	public string PickedJoint()
	{
		return PicassoEffectRecipe.ChoiceOf( CodeOf( Selected, "Joint" ), "Joint" );
	}

	/// <summary>The picked one's offset (forward, left, up), none when unset or not plain.</summary>
	public List<float> PickedOffset() => PicassoEffectRecipe.VectorOf( CodeOf( Selected, "Offset" ) );

	/// <summary>Whether the picked one's field can be changed by the controls (not decided by the code).</summary>
	public bool CanSet( string field )
	{
		var f = _recipe.Field( Selected, field );
		return f is null || f.Plain;
	}

	/// <summary>The picked layer's kind ("" for the whole effect).</summary>
	public string PickedKind()
	{
		var layer = Selected == PicassoEffectRecipe.EffectOwner ? null : _recipe.Layer( Selected );
		return layer is null ? "" : layer.Kind;
	}

	/// <summary>Whether the picked layer is locked to its joint (or every layer is).</summary>
	public bool PickedBolted()
	{
		if ( PicassoEffectRecipe.BoolOf( CodeOf( PicassoEffectRecipe.EffectOwner, "Bolted" ) ) == 1 ) return true;
		return Selected != PicassoEffectRecipe.EffectOwner && PicassoEffectRecipe.BoolOf( CodeOf( Selected, "Bolted" ) ) == 1;
	}

	/// <summary>The effect's own joint ("Chest" unless set) and offset.</summary>
	public string EffectJoint()
	{
		var joint = PicassoEffectRecipe.ChoiceOf( CodeOf( PicassoEffectRecipe.EffectOwner, "Joint" ), "Joint" );
		return joint == "" ? "Chest" : joint;
	}

	public List<float> EffectOffset() => PicassoEffectRecipe.VectorOf( CodeOf( PicassoEffectRecipe.EffectOwner, "Offset" ) );
}
