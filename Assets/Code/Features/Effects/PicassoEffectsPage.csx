/// <summary>
/// The Effects section: your effect library and the presets gallery in the page frame on the right
/// (<see cref="PicassoPageFrame"/>), and the code editor (<see cref="PicassoCodeEditor"/>), a floating window with its
/// reference as a pane inside, when you open one.
/// - "Presets" (first): the stock effects (<see cref="PicassoEffectPresets"/>), filtered by family (Body, Elements,
///   Shapes, Motion, World) and a category inside it, or searched by words across every family; picking one shows it
///   on your character at once (the live preview), "Use" copies it into your library and wears it (the copy already
///   there when it is), "Edit code" copies it and opens it in the editor.
/// - "Mine": every effect (shared by all your characters), searched by name and filtered by the body part it is on;
///   each row has a switch that wears it or takes it off; clicking a row opens its page (wear, rename, duplicate and
///   delete, while worn the "Settings" of the knobs its script declares (<see cref="PicassoEffectParams"/>), then one
///   folded "Advanced" with "When it plays" (<see cref="PicassoEffectsPlays"/>) and "Shaders"
///   (<see cref="PicassoEffectsShaders"/>)); right-clicking a row offers its menu. Deleting can be undone from the toast.
/// The first visit and an empty library open on Presets, else the tab you left. New effect, the script reference and
/// your look as code sit in the header's more menu. A help line under the title says what to do next. Long lists page
/// (15 rows a page). Back (or Escape) closes the reference, then the code editor, then an effect's page, then a
/// preset's preview.
/// </summary>
public sealed class PicassoEffectsPage : Sandbox.UI.Panel
{
	const string StyleSheetPath = "/Code/Features/Effects/PicassoEffectsPage.scss";
	// Rows a page of a list shows
	const int PageRows = 15;
	// Seconds after the last key before a new name is saved
	const float RenameAfter = 0.5f;

	const string Template = """
		// A new effect: a shape drawn on the body, with sprites coming from it
		Effect.Name = "New effect";
		Effect.Joint = Joint.Chest;

		var shape = Shape();
		shape.Star( 5, 1, 0.45 );

		var drawn = Draw( shape );
		drawn.Facing = Facing.Forward;
		drawn.Offset = new Vector3( 10, 0, 0 );
		drawn.Scale = 5;
		drawn.Color = Color.Parse( "#ffcc33" );

		var sparks = Sprite();
		sparks.Formation = shape;
		sparks.Spread = 5;
		sparks.Offset = new Vector3( 10, 0, 0 );
		sparks.Amount = 20;

		void OnUpdate( float dt )
		{
			drawn.Spin = 30;
		}
		""";

	PicassoEffectsSystem _effects;
	PicassoServerRulesSystem _server;
	PicassoFxJoints _joints = new PicassoFxJoints();
	PicassoEffectPresets _presets = new PicassoEffectPresets();
	PicassoCodeEditor _editor;

	PicassoPageFrame _frame;
	PicassoSegmented _tabs;
	PicassoSegmented _families;
	Sandbox.UI.Panel _filterLine;
	PicassoDropdown _filter;
	Sandbox.UI.Label _rules;
	Sandbox.UI.Label _found;
	Sandbox.UI.Panel _list;
	PicassoPager _pager;

	// An effect's page
	Sandbox.UI.Panel _detail;
	Sandbox.UI.TextEntry _name;
	Sandbox.UI.Label _part;
	Sandbox.UI.Label _fault;
	PicassoPropertyRow _wearRow;
	PicassoEffectParams _params;
	PicassoEffectsPlays _plays;
	PicassoEffectsShaders _shaders;
	PicassoPropertySection _advanced;

	// The footers' contents
	Sandbox.UI.Panel _mineFoot;
	Sandbox.UI.Label _count;
	PicassoButton _create;
	PicassoButton _browse;
	Sandbox.UI.Panel _presetFoot;
	PicassoButton _use;
	PicassoButton _editPreset;
	Sandbox.UI.Panel _detailFoot;

	// Which tab shows; the part (or preset family and category) filtered by ("" for all); the open effect's id (its
	// page) or the picked preset's name; the search words; the page of the list
	bool _showPresets;
	string _partFilter = "";
	string _family = "body";
	string _category = "";
	string _open = "";
	string _pickedPreset = "";
	string _query = "";
	int _page;
	int _version;
	int _shownVersion = -1;
	int _shownChanges = -1;
	int _shownRules = -1;
	string _shownName = "";
	float _namedAt = -1f;

	public PicassoEffectsPage( Scene scene )
	{
		_effects = scene.GetSystem<PicassoEffectsSystem>();
		_server = scene.GetSystem<PicassoServerRulesSystem>();
		StyleSheet.Load( StyleSheetPath );
		AddClass( "picasso-effects" );

		// No clicks or keys over the world: the camera keeps them, and keys type into the code
		World = new PicassoWorldInput();

		_editor = AddChild( new PicassoCodeEditor( _effects ) );

		_frame = AddChild( new PicassoPageFrame( "Effects", "Search effects" ) );
		_frame.AddClass( "effects-frame" );
		System.Action fold = () => PicassoMenuSection.Fold( this );
		_frame.AddClose( fold );
		System.Action<string> searched = Searched;
		_frame.SearchChanged = searched;
		System.Action<PicassoContextMenu> more = FillMore;
		_frame.AddMore( more );

		var body = _frame.Body;
		_tabs = body.AddChild( new PicassoSegmented() );
		_tabs.AddClass( "tabs" );
		_tabs.Add( "presets", "Presets", "preview", "Ready-made effects: try one on, then use it or change its code" );
		_tabs.Add( "mine", "Mine", "effects", "Your effects: wear them, change them, write your own" );
		// The tab, filters and list page you left; the first visit and an empty library start on the presets
		var tab = PicassoUiMemory.Get( "effects/tab", "" );
		_showPresets = tab != "mine" || _effects.Library.Effects.Count == 0;
		_partFilter = PicassoUiMemory.Get( "effects/part", "" );
		_family = PicassoUiMemory.Get( "effects/family", "body" );
		if ( !_presets.Families().Contains( _family ) ) _family = "body";
		_category = PicassoUiMemory.Get( "effects/category", "" );
		_page = PicassoUiMemory.GetNumber( "effects/page", 0 );
		_tabs.Set( _showPresets ? "presets" : "mine", false );
		_tabs.Changed = value => ShowTab( value == "presets" );

		_families = body.AddChild( new PicassoSegmented() );
		_families.AddClass( "fx-families" );
		foreach ( var family in _presets.Families() )
		{
			var words = PicassoEffectPresets.FamilyWords( family );
			_families.Add( family, words, "", string.Join( ", ", _presets.CategoriesIn( family ) ) );
		}
		_families.Set( _family, false );
		_families.Changed = value => PickFamily( value );

		_filterLine = body.AddChild<Sandbox.UI.Panel>( "fx-filter-line" );
		_filter = _filterLine.AddChild( new PicassoDropdown() );
		_filter.AddClass( "fx-filter" );
		_filter.Changed = value => PickFilter( value );
		_found = _filterLine.AddChild( new Sandbox.UI.Label( "" ) );
		_found.AddClass( "fx-found" );

		_rules = body.AddChild( new Sandbox.UI.Label( "" ) );
		_rules.AddClass( "fx-rules" );

		_list = body.AddChild<Sandbox.UI.Panel>( "fx-list" );
		_pager = body.AddChild( new PicassoPager() );
		_pager.Changed = page =>
		{
			_page = page;
			Keep();
			_version++;
		};

		BuildDetail( body );
		BuildFooters();
		BuildFilter();
	}

	/// <summary>Clicks and keys over the world: none are used (all null).</summary>
	public PicassoWorldInput World { get; set; }

	/// <summary>The panel the mouse belongs to: the code editor's window (its reference pane included) under the mouse, else the page.</summary>
	public Sandbox.UI.Panel MouseOwner => _editor.Hovered ? _editor : _frame;

	/// <summary>Closes the reference, else the code editor, else an effect's page, else a preset's preview; false when none is open.</summary>
	public bool Back()
	{
		if ( _editor.Reference.IsOpen )
		{
			_editor.Reference.Hide();
			return true;
		}

		if ( _editor.IsOpen )
		{
			_editor.Close();
			_version++;
			return true;
		}

		if ( _open != "" )
		{
			CloseDetail();
			return true;
		}

		if ( _pickedPreset != "" )
		{
			PickPreset( "" );
			return true;
		}

		return false;
	}

	// Leaving the section: the editor saves and closes (the worn copy comes back), a preset's preview stops
	public override void OnDeleted()
	{
		base.OnDeleted();
		if ( _effects is null ) return;
		if ( _editor.IsOpen ) _editor.Close();
		else _effects.StopPreview();
	}

	// ---- Building

	void BuildDetail( Sandbox.UI.Panel body )
	{
		_detail = body.AddChild<Sandbox.UI.Panel>( "fx-detail" );
		System.Action back = CloseDetail;
		var top = _detail.AddChild<Sandbox.UI.Panel>( "detail-top" );
		top.AddChild( new PicassoIconButton( "arrow-left", "Back to effects", "Esc", back ) ).AddClass( "detail-back" );

		var field = top.AddChild<Sandbox.UI.Panel>( "picasso-search-field" );
		field.AddClass( "name-field" );
		PicassoIcons.Add( field, "edit" );
		_name = field.AddChild( new Sandbox.UI.TextEntry() );
		_name.AddClass( "picasso-field" );
		_name.Placeholder = "Name";
		_name.Tooltip = "Its name: type to rename it";
		_name.TooltipClass = "picasso-tooltip";

		_part = _detail.AddChild( new Sandbox.UI.Label( "" ) );
		_part.AddClass( "detail-part" );
		_fault = _detail.AddChild( new Sandbox.UI.Label( "" ) );
		_fault.AddClass( "detail-fault" );

		_wearRow = _detail.AddChild( new PicassoPropertyRow( "Wear", "toggle" ) );
		_wearRow.AddToggle().Changed = on => SetWorn( _open, on );
		_wearRow.SetHint( $"Up to {PicassoEffectLibrary.MaxWorn} at once, on every character" );

		// Edit code is the footer's primary action (and Enter); the row keeps the rest
		var actions = _detail.AddChild<Sandbox.UI.Panel>( "detail-actions" );
		System.Action duplicate = () => Duplicate( _open );
		actions.AddChild( new PicassoIconButton( "duplicate", "Duplicate", "", duplicate ) );
		System.Action remove = () => Delete( _open );
		actions.AddChild( new PicassoIconButton( "delete", "Delete (can be undone)", "Del", remove ) ).AddClass( "destructive" );

		_params = _detail.AddChild( new PicassoEffectParams( _effects ) );
		_params.Use( "" );
		// Rarely used: when it plays and the shaders, in one fold
		_advanced = _detail.AddChild( new PicassoPropertySection( "Advanced", false ) );
		_advanced.AddClass( "fx-advanced" );
		_plays = _advanced.Content.AddChild( new PicassoEffectsPlays( _effects, _editor, _advanced ) );
		_plays.Use( "" );
		_shaders = _advanced.Content.AddChild( new PicassoEffectsShaders( _effects, _editor, _advanced ) );
		_shaders.Use( "" );
		_detail.SetClass( "hidden", true );
	}

	void BuildFooters()
	{
		var footer = _frame.Footer;
		_mineFoot = footer.AddChild<Sandbox.UI.Panel>( "fx-foot" );
		_count = _mineFoot.AddChild( new Sandbox.UI.Label( "" ) );
		_count.AddClass( "fx-count" );
		_mineFoot.AddChild<Sandbox.UI.Panel>( "fx-spacer" );
		System.Action create = Create;
		_create = _mineFoot.AddChild( new PicassoButton( "New effect", "secondary", create ) );
		System.Action browse = () => _tabs.Set( "presets", true );
		_browse = _mineFoot.AddChild( new PicassoButton( "Browse presets", "primary", browse ) );

		_presetFoot = footer.AddChild<Sandbox.UI.Panel>( "fx-foot" );
		_presetFoot.AddChild<Sandbox.UI.Panel>( "fx-spacer" );
		System.Action edit = EditPreset;
		_editPreset = _presetFoot.AddChild( new PicassoButton( "Edit code", "secondary", edit ) );
		System.Action use = UsePreset;
		_use = _presetFoot.AddChild( new PicassoButton( "Use", "primary", use ) );

		_detailFoot = footer.AddChild<Sandbox.UI.Panel>( "fx-foot" );
		_detailFoot.AddChild<Sandbox.UI.Panel>( "fx-spacer" );
		System.Action code = () => OpenCode( _open );
		_detailFoot.AddChild( new PicassoButton( "Edit code", "primary", code ) );
	}

	// The filter: body parts for your effects, the family's categories for the presets
	void BuildFilter()
	{
		_filter.ClearChoices();
		if ( _showPresets )
		{
			var categories = _presets.CategoriesIn( _family );
			if ( !categories.Contains( _category ) ) _category = "";
			_filter.Add( "", "Every category" );
			foreach ( var category in categories ) _filter.Add( category, category );
			_filter.Set( _category, false );
		}
		else
		{
			_filter.Add( "", "Every body part" );
			foreach ( var part in _joints.Parts ) _filter.Add( part.ToLowerInvariant(), part );
			_filter.Set( _partFilter, false );
		}
	}

	// ---- Showing

	public override void Tick()
	{
		base.Tick();
		var rules = _server is null ? 0 : _server.Version;
		if ( _shownVersion != _version || _shownChanges != _effects.Changes || _shownRules != rules ) Show();
		TickRename();
	}

	void Show()
	{
		_shownVersion = _version;
		_shownChanges = _effects.Changes;
		_shownRules = _server is null ? 0 : _server.Version;

		var detail = !_showPresets && _effects.Library.IndexOf( _open ) >= 0;
		if ( !detail ) _open = _showPresets ? _open : "";
		_detail.SetClass( "hidden", !detail );
		_tabs.SetClass( "hidden", detail );
		_families.SetClass( "hidden", detail || !_showPresets );
		_filterLine.SetClass( "hidden", detail );
		_list.SetClass( "hidden", detail );
		_mineFoot.SetClass( "hidden", _showPresets || detail );
		_presetFoot.SetClass( "hidden", !_showPresets );
		_detailFoot.SetClass( "hidden", !detail );
		ShowRules();
		ShowHelp( detail );

		if ( detail )
		{
			_pager.SetClass( "hidden", true );
			ShowDetail();
			return;
		}

		_list.DeleteChildren( true );
		if ( _showPresets ) ShowPresets();
		else ShowMine();
	}

	void ShowMine()
	{
		var library = _effects.Library;
		var matching = new List<int>();
		for ( int i = 0; i < library.Effects.Count; i++ )
		{
			var effect = library.Effects[i];
			if ( _partFilter != "" && effect.Part != _partFilter ) continue;
			if ( _query != "" && effect.Name.ToLowerInvariant().IndexOf( _query ) < 0 ) continue;
			matching.Add( i );
		}

		var first = Paged( matching.Count );
		for ( int k = first; k < Math.Min( matching.Count, first + PageRows ); k++ ) MineRow( library.Effects[matching[k]], library.IsWorn( matching[k] ) );

		_found.Text = matching.Count == library.Effects.Count ? $"{matching.Count} effects" : $"{matching.Count} of {library.Effects.Count} effects";
		System.Action clear = ClearFilters;
		var empty = library.Effects.Count == 0;
		if ( empty ) Empty( "No effects yet", "Try one of the presets, or write your own (More, then New effect).", "", null );
		else if ( matching.Count == 0 ) Empty( NoMatch(), "Try another word or body part.", "Clear search", clear );
		_count.Text = $"{library.Worn.Count} of {PicassoEffectLibrary.MaxWorn} worn";
		_count.SetClass( "hidden", empty );
		_create.SetClass( "hidden", empty );
		_browse.SetClass( "hidden", !empty );
	}

	// The help line: what to do next on the view that shows
	void ShowHelp( bool detail )
	{
		if ( detail ) _frame.SetHelp( "Wear it and change its settings. When it plays and its shaders are under Advanced." );
		else if ( _showPresets ) _frame.SetHelp( "Pick an effect to try it on. Use keeps it and wears it." );
		else if ( _effects.Library.Effects.Count == 0 ) _frame.SetHelp( "Your effects show here. Start from a preset." );
		else _frame.SetHelp( "Switch an effect on or off, or open it to change it." );
	}

	void ShowPresets()
	{
		// Words search every family; without words the family and its category filter
		var searching = _query != "";
		var family = searching ? "" : _family;
		var found = _presets.SearchIn( _query, family, searching ? "" : _category );
		var first = Paged( found.Count );
		for ( int k = first; k < Math.Min( found.Count, first + PageRows ); k++ ) PresetRow( found[k] );
		var total = searching ? _presets.All.Count : _presets.SearchIn( "", family, "" ).Count;
		var place = searching ? " in every family" : "";
		_found.Text = (found.Count == total ? $"{found.Count} presets" : $"{found.Count} of {total} presets") + place;
		_families.SetClass( "searching", searching );
		_filter.SetClass( "searching", searching );
		if ( found.Count == 0 ) Empty( NoMatch(), "Try another word or category.", "Clear search", ClearFilters );

		var picked = Preset( _pickedPreset );
		var why = picked is null ? "Pick a preset first" : "";
		_use.SetEnabled( picked is not null, why );
		_editPreset.SetEnabled( picked is not null, why );
	}

	string NoMatch() => _query != "" ? $"No matches for \"{_query}\"" : "Nothing here";

	// The pager for count rows; the first row of the page shown
	int Paged( int count )
	{
		var pages = Math.Max( 1, (count + PageRows - 1) / PageRows );
		_page = Math.Clamp( _page, 0, pages - 1 );
		_pager.Set( _page, pages );
		_pager.SetClass( "hidden", pages <= 1 );
		return _page * PageRows;
	}

	void Empty( string title, string text, string action, System.Action act )
	{
		var empty = _list.AddChild<Sandbox.UI.Panel>( "picasso-empty" );
		var badge = empty.AddChild<Sandbox.UI.Panel>( "empty-badge" );
		badge.Style.SetBackgroundImage( PicassoIcons.Badge( "effects" ) );
		empty.AddChild( new Sandbox.UI.Label( title ) ).AddClass( "empty-title" );
		empty.AddChild( new Sandbox.UI.Label( text ) ).AddClass( "empty-text" );
		if ( action != "" ) empty.AddChild( new PicassoButton( action, "secondary", act ) );
	}

	void ClearFilters()
	{
		_frame.ClearSearch();
		_query = "";
		_partFilter = "";
		_category = "";
		_filter.Set( "", false );
		_page = 0;
		Keep();
		_version++;
	}

	// Why this server holds your effects or their scripts back, if it does
	void ShowRules()
	{
		var why = "";
		if ( _server is not null && !_showPresets )
		{
			var effects = _server.WhyHidden( PicassoAdminCapability.Effects );
			var scripts = _server.WhyHidden( PicassoAdminCapability.Scripts );
			why = effects != "" ? effects : scripts;
		}

		_rules.Text = why;
		_rules.SetClass( "hidden", why == "" );
	}

	// Why this server won't let you wear a script ("" when it will)
	string Refusal( string source )
	{
		var me = Connection.Local;
		if ( _server is null || me is null ) return "";
		return _server.ItemRefusal( PicassoAdminItemKind.Effect, PicassoFingerprint.Of( source ), me ) ?? "";
	}

	void MineRow( PicassoEffect effect, bool worn )
	{
		var id = effect.Id;
		var row = _list.AddChild( new PicassoEffectsRow() );
		row.Clicked = () => OpenDetail( id );
		row.MenuRequested = () => MineMenu( id );
		row.Tooltip = "Open: wear it, set when it plays, change its code\nRight-click for more";
		row.TooltipClass = "picasso-tooltip";

		var toggle = row.AddChild( new PicassoToggle() );
		toggle.Set( worn, false );
		var refused = worn ? "" : Refusal( effect.Source );
		toggle.SetClass( "refused", refused != "" );
		toggle.Tooltip = worn ? "Take off" : refused != "" ? refused : "Wear";
		toggle.TooltipClass = "picasso-tooltip";
		toggle.Changed = on => SetWorn( id, on );

		var name = row.AddChild( new Sandbox.UI.Label( effect.Name ) );
		name.AddClass( "fx-name" );
		var part = row.AddChild( new Sandbox.UI.Label( PartWords( effect.Part ) ) );
		part.AddClass( "fx-part" );

		var run = _effects.RunOf( _effects.Library.IndexOf( id ) );
		if ( run is not null && run.Error is not null )
		{
			row.AddClass( "faulty" );
			var mark = row.AddChild<Sandbox.UI.Panel>( "fx-fault" );
			PicassoIcons.Add( mark, "warning" );
			row.Tooltip = $"Line {run.ErrorLine}: {run.Error}";
		}
	}

	void PresetRow( PicassoEffectPreset preset )
	{
		string name = preset.Name;
		var row = _list.AddChild( new PicassoEffectsRow() );
		row.AddClass( "preset" );
		row.SetClass( "picked", name == _pickedPreset );
		row.Clicked = () => PickPreset( _pickedPreset == name ? "" : name );
		row.MenuRequested = () => PresetMenu( name );
		var line = row.AddChild<Sandbox.UI.Panel>( "fx-line" );
		line.AddChild( new Sandbox.UI.Label( preset.Name ) ).AddClass( "fx-name" );
		line.AddChild( new Sandbox.UI.Label( preset.Category ) ).AddClass( "fx-part" );
		if ( name == _pickedPreset ) row.AddChild( new Sandbox.UI.Label( preset.Summary ) ).AddClass( "fx-summary" );
		else
		{
			row.Tooltip = preset.Summary;
			row.TooltipClass = "picasso-tooltip";
		}
	}

	static string PartWords( string part ) => part == "" ? "several parts" : part;

	void ShowDetail()
	{
		var index = _effects.Library.IndexOf( _open );
		var effect = _effects.Library.Effects[index];
		_frame.Title = effect.Name;
		if ( !_name.HasFocus && _name.Text != effect.Name )
		{
			_name.Text = effect.Name;
			_shownName = effect.Name;
		}

		_part.Text = "On the " + (effect.Part == "" ? "body: several parts" : effect.Part);
		var worn = _effects.IsWorn( index );
		_wearRow.Toggle.Set( worn, false );
		var refused = worn ? "" : Refusal( effect.Source );
		_wearRow.SetClass( "refused", refused != "" );
		_wearRow.Tooltip = refused;

		var run = _effects.RunOf( index );
		var fault = run is not null && run.Error is not null ? $"Line {run.ErrorLine}: {run.Error}. Open its code to fix it." : "";
		_fault.Text = fault;
		_fault.SetClass( "hidden", fault == "" );
		_params.Use( _open );
		_plays.Use( _open );
		_shaders.Use( _open );
	}

	// A new name is saved half a second after the last key
	void TickRename()
	{
		if ( _open == "" ) return;
		var typed = _name.Text ?? "";
		if ( typed != _shownName )
		{
			_shownName = typed;
			_namedAt = RealTime.Now;
			return;
		}

		if ( _namedAt < 0f || RealTime.Now - _namedAt < RenameAfter ) return;
		_namedAt = -1f;
		var index = _effects.Library.IndexOf( _open );
		if ( index < 0 || typed.Trim() == "" || PicassoEffectLibrary.CleanName( typed ) == _effects.EffectName( index ) ) return;
		_effects.Rename( index, typed );
	}

	// ---- Acting

	void Searched( string query )
	{
		_query = query ?? "";
		_page = 0;
		Keep();
		_version++;
	}

	void ShowTab( bool presets )
	{
		if ( presets == _showPresets ) return;
		_showPresets = presets;
		if ( !presets ) PickPreset( "" );
		_open = "";
		_page = 0;
		Keep();
		_frame.Title = "Effects";
		BuildFilter();
		_version++;
	}

	void PickFilter( string value )
	{
		if ( _showPresets ) _category = value;
		else _partFilter = value;
		_page = 0;
		Keep();
		_version++;
	}

	void PickFamily( string family )
	{
		if ( family == _family ) return;
		_family = family;
		_category = "";
		_page = 0;
		Keep();
		BuildFilter();
		_version++;
	}

	// What the page remembers for next time: the tab, the filters, the list page
	void Keep()
	{
		PicassoUiMemory.Set( "effects/tab", _showPresets ? "presets" : "mine" );
		PicassoUiMemory.Set( "effects/part", _partFilter );
		PicassoUiMemory.Set( "effects/family", _family );
		PicassoUiMemory.Set( "effects/category", _category );
		PicassoUiMemory.SetNumber( "effects/page", _page );
	}

	// The header's more menu: what is used less than the list
	void FillMore( PicassoContextMenu menu )
	{
		System.Action create = Create;
		System.Action reference = OpenReference;
		System.Action code = OpenAppearanceCode;
		menu.Add( "add", "New effect", "", true, "", create );
		menu.Add( "help", "Script reference", "F1", true, "", reference );
		menu.Add( "code", "Your look as code", "", true, "", code );
	}

	void OpenDetail( string id )
	{
		_open = id;
		_shownName = "";
		_namedAt = -1f;
		_version++;
	}

	void CloseDetail()
	{
		_open = "";
		_params.Use( "" );
		_plays.Use( "" );
		_shaders.Use( "" );
		_frame.Title = "Effects";
		_version++;
	}

	void SetWorn( string id, bool on )
	{
		var index = _effects.Library.IndexOf( id );
		if ( index < 0 ) return;
		if ( !on )
		{
			_effects.TakeOff( index );
		}
		else
		{
			var refused = Refusal( _effects.EffectSource( index ) );
			var why = refused != "" ? refused : _effects.Wear( index );
			if ( why is not null && why != "" ) Say( why, "error" );
		}

		_version++;
	}

	void MineMenu( string id )
	{
		var index = _effects.Library.IndexOf( id );
		if ( index < 0 ) return;
		var worn = _effects.IsWorn( index );
		var menu = PicassoContextMenu.OpenAt( this, Mouse.Position );
		menu.AddHeading( _effects.EffectName( index ) );
		System.Action wear = () => SetWorn( id, !worn );
		System.Action open = () => OpenDetail( id );
		System.Action code = () => OpenCode( id );
		System.Action duplicate = () => Duplicate( id );
		System.Action remove = () => Delete( id );
		menu.Add( worn ? "take-off" : "check", worn ? "Take off" : "Wear", "", true, "", wear );
		menu.Add( "edit", "Open", "", true, "", open );
		menu.Add( "code", "Edit code", "", true, "", code );
		menu.Add( "duplicate", "Duplicate", "", true, "", duplicate );
		menu.AddSeparator();
		menu.Add( "delete", "Delete", "", true, "", remove );
	}

	void PresetMenu( string name )
	{
		var menu = PicassoContextMenu.OpenAt( this, Mouse.Position );
		menu.AddHeading( name );
		var trying = name == _pickedPreset;
		System.Action tryOn = () => PickPreset( trying ? "" : name );
		System.Action use = () =>
		{
			PickPreset( name );
			UsePreset();
		};
		System.Action edit = () =>
		{
			PickPreset( name );
			EditPreset();
		};
		menu.Add( "preview", trying ? "Stop trying on" : "Try on", "", true, "", tryOn );
		menu.Add( "check", "Use", "", true, "", use );
		menu.Add( "code", "Edit code", "", true, "", edit );
	}

	// A preset picked shows on your character (unless the code editor's preview is up)
	void PickPreset( string name )
	{
		_pickedPreset = name;
		var preset = Preset( name );
		if ( !_editor.IsOpen )
		{
			if ( preset is null ) _effects.StopPreview();
			else _effects.ShowPreview( preset.Source );
		}

		_version++;
	}

	PicassoEffectPreset Preset( string name )
	{
		if ( name == "" ) return null;
		foreach ( var preset in _presets.All ) if ( preset.Name == name ) return preset;
		return null;
	}

	void OpenCode( string id )
	{
		var index = _effects.Library.IndexOf( id );
		if ( index < 0 ) return;
		_editor.Open( index );
		_version++;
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
		OpenDetail( _effects.Library.Effects[copy].Id );
	}

	// Deleting can be undone from the toast
	void Delete( string id )
	{
		var index = _effects.Library.IndexOf( id );
		if ( index < 0 ) return;
		var effect = _effects.Library.Effects[index];
		var worn = _effects.IsWorn( index );
		if ( _editor.IsOpen && _effects.Editing == id ) _editor.Close();
		_effects.Remove( index );
		if ( _open == id ) CloseDetail();
		_version++;
		System.Action undo = () =>
		{
			_effects.Restore( effect, index, worn );
			_version++;
		};
		PicassoToasts.Show( this, "Deleted " + effect.Name, "info", "Undo", undo );
	}

	void Create()
	{
		var index = _effects.Create( "New effect", Template );
		if ( index < 0 )
		{
			Say( "Your library is full", "error" );
			return;
		}

		if ( _showPresets ) _tabs.Set( "mine", true );
		_partFilter = "";
		BuildFilter();
		OpenDetail( _effects.Library.Effects[index].Id );
		_editor.Open( index );
	}

	/// <summary>Opens library effect <paramref name="index"/> in the code editor (the workshop's Fork).</summary>
	public void EditEffect( int index )
	{
		if ( index < 0 || index >= _effects.Library.Effects.Count ) return;
		_tabs.Set( "mine", true );
		_partFilter = "";
		BuildFilter();
		OpenDetail( _effects.Library.Effects[index].Id );
		_editor.Open( index );
	}

	// The picked preset into your library: its index (the existing one when it is there already), -1 when full
	int AddPreset()
	{
		var preset = Preset( _pickedPreset );
		if ( preset is null ) return -1;
		var before = _effects.EffectCount;
		var index = _effects.Create( preset.Name, preset.Source );
		if ( index < 0 ) Say( "Your library is full", "error" );
		else if ( _effects.EffectCount == before ) Say( "Already in your library", "info" );
		return index;
	}

	void UsePreset()
	{
		var index = AddPreset();
		if ( index < 0 ) return;
		var why = _effects.IsWorn( index ) ? null : _effects.Wear( index );
		if ( why is not null ) Say( why, "error" );
		else Say( "Wearing " + _effects.EffectName( index ), "ok" );
		_version++;
	}

	void EditPreset()
	{
		var index = AddPreset();
		if ( index < 0 ) return;
		var id = _effects.Library.Effects[index].Id;
		_tabs.Set( "mine", true );
		OpenDetail( id );
		_editor.Open( index );
	}

	// The reference in the code window (alone when no code is open)
	void OpenReference() => _editor.ToggleReference();

	void OpenAppearanceCode()
	{
		var code = Game.ActiveScene.GetSystem<PicassoAppearanceCodeSystem>();
		if ( code is not null ) code.Open( "effects" );
	}

	void Say( string message, string kind ) => PicassoToasts.Show( this, message, kind, "", null );
}
