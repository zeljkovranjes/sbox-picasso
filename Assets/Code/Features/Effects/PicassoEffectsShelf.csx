/// <summary>
/// The Effects workspace's left dock while no effect is open: your effects, or the presets gallery.
/// - Mine: a list, the ones you wear first ("Worn 3 of 8"), then the rest. Each row is the effect's picture (its body
///   part's icon in its colour, <see cref="PicassoEffectPicture"/>), its name, a switch that wears it or takes it off
///   (refused by the server: dashed, the reason as its tooltip) and More (Open, Wear or Take off, Duplicate, Remove;
///   right-click offers the same). A script that stopped shows a warning mark with its line. A click opens it to edit.
///   New effect (primary) at the foot. The search shows once the list is longer than a page.
/// - Presets: a gallery of pictures by family, searched by words; a click tries one on you (again: lets it go),
///   right-click offers Use preset too.
/// Long lists page. The tab, family and page are remembered.
/// </summary>
public sealed class PicassoEffectsShelf : Sandbox.UI.Panel
{
	const int PageRows = 12;
	const int PageTiles = 12;

	PicassoEffectsSystem _effects;
	PicassoServerRulesSystem _server;
	PicassoEffectPresets _presets = new PicassoEffectPresets();
	PicassoEffectPicture _picture = new PicassoEffectPicture();
	// Each preset's part, read once (its script doesn't change)
	Dictionary<string, string> _presetParts = new Dictionary<string, string>();
	PicassoSegmented _tabs;
	Sandbox.UI.Panel _searchField;
	Sandbox.UI.TextEntry _search;
	PicassoDropdown _family;
	Sandbox.UI.Label _rules;
	Sandbox.UI.Panel _list;
	PicassoPager _pager;
	Sandbox.UI.Panel _foot;
	bool _showPresets;
	string _familyValue = "";
	string _query = "";
	string _typed = "";
	int _page;
	int _version;
	int _shownVersion = -1;
	int _shownChanges = -1;
	int _shownRules = -1;
	string _shownPicked = "";
	int _shownFaults = -1;

	public PicassoEffectsShelf( PicassoEffectsSystem effects, PicassoServerRulesSystem server )
	{
		_effects = effects;
		_server = server;
		AddClass( "fx-shelf" );

		_tabs = AddChild( new PicassoSegmented() );
		_tabs.AddClass( "fx-shelf-tabs" );
		_tabs.Add( "mine", "Mine", "", "" );
		_tabs.Add( "presets", "Presets", "", "" );
		_showPresets = PicassoUiMemory.Get( "effects/tab", "mine" ) == "presets" || _effects.Library.Effects.Count == 0;
		_tabs.Set( _showPresets ? "presets" : "mine", false );
		_tabs.Changed = value => ShowTab( value == "presets" );

		_searchField = AddChild<Sandbox.UI.Panel>( "picasso-search-field" );
		_searchField.AddClass( "fx-search" );
		PicassoIcons.Add( _searchField, "search" );
		_search = _searchField.AddChild( new Sandbox.UI.TextEntry() );
		_search.AddClass( "picasso-field" );
		_search.Placeholder = "Search";

		_family = AddChild( new PicassoDropdown() );
		_family.AddClass( "fx-family" );
		_family.Add( "", "Every family" );
		foreach ( var family in _presets.Families() ) _family.Add( family, PicassoEffectPresets.FamilyWords( family ) );
		_familyValue = PicassoUiMemory.Get( "effects/family", "" );
		if ( _familyValue != "" && !_presets.Families().Contains( _familyValue ) ) _familyValue = "";
		_family.Set( _familyValue, false );
		_family.Changed = value =>
		{
			_familyValue = value;
			_page = 0;
			Keep();
			_version++;
		};

		_rules = AddChild( new Sandbox.UI.Label( "" ) );
		_rules.AddClass( "fx-rules" );
		_list = AddChild<Sandbox.UI.Panel>( "fx-cards picasso-scroll" );
		_pager = AddChild( new PicassoPager() );
		_pager.Changed = page =>
		{
			_page = page;
			Keep();
			_version++;
		};
		_page = PicassoUiMemory.GetNumber( "effects/page", 0 );

		_foot = AddChild<Sandbox.UI.Panel>( "fx-foot" );
		_foot.AddChild<Sandbox.UI.Panel>( "fx-spacer" );
		System.Action create = () => { if ( Created is not null ) Created(); };
		var button = _foot.AddChild( new PicassoButton( "New effect", "primary", create ) );
		button.Tooltip = "New effect (Ctrl+N)";
		button.TooltipClass = "picasso-tooltip";
	}

	/// <summary>An effect's row was clicked (its id).</summary>
	public System.Action<string> Opened { get; set; }
	/// <summary>New effect.</summary>
	public System.Action Created { get; set; }
	/// <summary>A preset was clicked (its name; "" lets it go).</summary>
	public System.Action<string> PresetPicked { get; set; }
	/// <summary>Use preset (its name).</summary>
	public System.Action<string> PresetUsed { get; set; }
	/// <summary>Remove or Duplicate from a row's menu (its id).</summary>
	public System.Action<string> DeleteRequested { get; set; }
	public System.Action<string> DuplicateRequested { get; set; }
	/// <summary>A wear switch: the effect's id; the page wears it (and says why not) or takes it off.</summary>
	public System.Action<string> WearOnRequested { get; set; }
	public System.Action<string> TakeOffRequested { get; set; }

	void RequestWear( string id, bool on )
	{
		var request = on ? WearOnRequested : TakeOffRequested;
		if ( request is not null ) request( id );
	}

	/// <summary>The preset tried on (its tile is marked).</summary>
	public string PickedPreset { get; set; } = "";
	/// <summary>Whether the presets show.</summary>
	public bool ShowingPresets => _showPresets;

	/// <summary>Shows the tab with your effects (or the presets).</summary>
	public void ShowTab( bool presets )
	{
		if ( presets != (_tabs.Value == "presets") ) _tabs.Set( presets ? "presets" : "mine", false );
		if ( presets == _showPresets ) return;
		_showPresets = presets;
		_page = 0;
		Keep();
		_version++;
	}

	/// <summary>Shows the rows again (after a change the shelf can't see).</summary>
	public void Refresh() => _version++;

	void Keep()
	{
		PicassoUiMemory.Set( "effects/tab", _showPresets ? "presets" : "mine" );
		PicassoUiMemory.Set( "effects/family", _familyValue );
		PicassoUiMemory.SetNumber( "effects/page", _page );
	}

	public override void Tick()
	{
		base.Tick();
		var typed = _search.Text ?? "";
		if ( typed != _typed )
		{
			_typed = typed;
			_query = typed.Trim().ToLowerInvariant();
			_page = 0;
			_version++;
		}

		var rules = _server is null ? 0 : _server.Version;
		var faults = Faults();
		if ( _shownVersion == _version && _shownChanges == _effects.Changes && _shownRules == rules && _shownPicked == PickedPreset && _shownFaults == faults ) return;
		_shownVersion = _version;
		_shownChanges = _effects.Changes;
		_shownRules = rules;
		_shownPicked = PickedPreset;
		_shownFaults = faults;
		Show();
	}

	// Which of your effects stopped with a mistake, as a key (rows are made again when it changes); worn ones only
	int Faults()
	{
		if ( _showPresets ) return 0;
		var key = 0;
		var library = _effects.Library;
		for ( int i = 0; i < library.Effects.Count; i++ )
		{
			if ( !library.IsWorn( i ) ) continue;
			var run = _effects.RunOf( i );
			if ( run is not null && run.Error is not null ) key = key * 31 + i + 1;
		}
		return key;
	}

	void Show()
	{
		_list.DeleteChildren( true );
		_list.SetClass( "fx-tiles", _showPresets );
		_family.SetClass( "hidden", !_showPresets );
		_foot.SetClass( "hidden", _showPresets );
		// A short list needs no search (one typed in stays until it is cleared)
		_searchField.SetClass( "hidden", !_showPresets && _query == "" && _effects.Library.Effects.Count <= PageRows );
		ShowRules();
		if ( _showPresets ) ShowPresets();
		else ShowMine();
	}

	void ShowMine()
	{
		var library = _effects.Library;
		var worn = new List<int>();
		var rest = new List<int>();
		for ( int i = 0; i < library.Effects.Count; i++ )
		{
			if ( _query != "" && library.Effects[i].Name.ToLowerInvariant().IndexOf( _query ) < 0 ) continue;
			if ( library.IsWorn( i ) ) worn.Add( i );
			else rest.Add( i );
		}

		var all = new List<int>();
		all.AddRange( worn );
		all.AddRange( rest );
		var first = Paged( all.Count, PageRows );
		var last = Math.Min( all.Count, first + PageRows );
		for ( int k = first; k < last; k++ )
		{
			if ( k == first || k == worn.Count ) Heading( k < worn.Count ? $"Worn {library.Worn.Count} of {PicassoEffectLibrary.MaxWorn}" : "Saved" );
			MineRow( all[k], k < worn.Count );
		}

		if ( library.Effects.Count == 0 ) Empty( "No effects yet: try a preset, or make a new one" );
		else if ( all.Count == 0 ) Empty( "No matches" );
	}

	void ShowPresets()
	{
		var searching = _query != "";
		var found = _presets.SearchIn( _query, searching ? "" : _familyValue, "" );
		var first = Paged( found.Count, PageTiles );
		for ( int k = first; k < Math.Min( found.Count, first + PageTiles ); k++ ) PresetTile( found[k] );
		_family.SetClass( "searching", searching );
		if ( found.Count == 0 ) Empty( "No matches" );
	}

	int Paged( int count, int size )
	{
		var pages = Math.Max( 1, (count + size - 1) / size );
		_page = Math.Clamp( _page, 0, pages - 1 );
		_pager.Set( _page, pages );
		_pager.SetClass( "hidden", pages <= 1 );
		return _page * size;
	}

	void Heading( string words )
	{
		_list.AddChild( new Sandbox.UI.Label( words ) ).AddClass( "fx-heading" );
	}

	void Empty( string text )
	{
		var empty = _list.AddChild<Sandbox.UI.Panel>( "picasso-empty" );
		empty.AddChild( new Sandbox.UI.Label( text ) ).AddClass( "empty-text" );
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

	/// <summary>Why this server won't let you wear <paramref name="source"/> ("" when it will).</summary>
	public string Refusal( string source )
	{
		var me = Connection.Local;
		if ( _server is null || me is null ) return "";
		return _server.ItemRefusal( PicassoAdminItemKind.Effect, PicassoFingerprint.Of( source ), me ) ?? "";
	}

	// The picture: the part's line art in the effect's own colour (secondary text when it has none to see)
	void Picture( Sandbox.UI.Panel into, string part, string source )
	{
		var frame = into.AddChild<Sandbox.UI.Panel>( "fx-pic" );
		var icon = frame.AddChild<Sandbox.UI.Panel>( "fx-pic-icon" );
		icon.Style.SetBackgroundImage( PicassoEffectPicture.Icon( part ) );
		var colour = PicassoEffectPicture.Colour( source );
		if ( colour != "" ) icon.Style.Set( "background-tint", colour );
	}

	void MineRow( int index, bool worn )
	{
		var effect = _effects.Library.Effects[index];
		var id = effect.Id;
		var row = _list.AddChild( new PicassoEffectsRow() );
		row.AddClass( "fx-card" );
		Picture( row, effect.Part, effect.Source );
		PicassoText.Clip( row.AddChild( new Sandbox.UI.Label( effect.Name ) ) ).AddClass( "fx-card-name" );

		var run = _effects.RunOf( index );
		if ( run is not null && run.Error is not null )
		{
			row.AddClass( "faulty" );
			var mark = row.AddChild<Sandbox.UI.Panel>( "fx-fault" );
			PicassoIcons.Add( mark, "warning" );
			mark.Tooltip = $"Stopped at line {run.ErrorLine}: {run.Error}";
			mark.TooltipClass = "picasso-tooltip";
		}

		System.Action menu = () => MineMenu( id, worn );
		row.AddChild( new PicassoIconButton( "more", "More", "", menu ) ).AddClass( "fx-more" );
		var toggle = row.AddChild( new PicassoToggle() );
		toggle.Set( worn, false );
		var refused = worn ? "" : Refusal( effect.Source );
		toggle.SetClass( "refused", refused != "" );
		toggle.Tooltip = worn ? "Take off" : refused != "" ? refused : "Wear";
		toggle.TooltipClass = "picasso-tooltip";
		toggle.Changed = on => RequestWear( id, on );

		System.Action open = () => { if ( Opened is not null ) Opened( id ); };
		row.Clicked = open;
		row.MenuRequested = menu;
	}

	void MineMenu( string id, bool worn )
	{
		var index = _effects.Library.IndexOf( id );
		if ( index < 0 ) return;
		var menu = PicassoContextMenu.OpenAt( this, Mouse.Position );
		menu.AddHeading( _effects.EffectName( index ) );
		System.Action open = () => { if ( Opened is not null ) Opened( id ); };
		System.Action wear = () => RequestWear( id, !worn );
		System.Action duplicate = () => { if ( DuplicateRequested is not null ) DuplicateRequested( id ); };
		System.Action remove = () => { if ( DeleteRequested is not null ) DeleteRequested( id ); };
		menu.Add( "edit", "Edit", "", true, "", open );
		menu.Add( worn ? "take-off" : "check", worn ? "Take off" : "Wear", "", true, "", wear );
		menu.Add( "duplicate", "Duplicate", "", true, "", duplicate );
		menu.AddSeparator();
		menu.Add( "delete", "Remove", "", true, "", remove );
	}

	void PresetTile( PicassoEffectPreset preset )
	{
		string name = preset.Name;
		var tile = _list.AddChild( new PicassoEffectsRow() );
		tile.AddClass( "fx-tile" );
		tile.SetClass( "picked", name == PickedPreset );
		if ( !_presetParts.ContainsKey( name ) ) _presetParts[name] = _picture.PartOf( preset.Source );
		var part = _presetParts[name];
		Picture( tile, part, preset.Source );
		PicassoText.Clip( tile.AddChild( new Sandbox.UI.Label( preset.Name ) ) ).AddClass( "fx-card-name" );
		tile.Tooltip = preset.Summary;
		tile.TooltipClass = "picasso-tooltip";
		System.Action pick = () => { if ( PresetPicked is not null ) PresetPicked( PickedPreset == name ? "" : name ); };
		tile.Clicked = pick;
		System.Action menu = () =>
		{
			var m = PicassoContextMenu.OpenAt( this, Mouse.Position );
			m.AddHeading( name );
			System.Action tryOn = () => { if ( PresetPicked is not null ) PresetPicked( name ); };
			System.Action use = () => { if ( PresetUsed is not null ) PresetUsed( name ); };
			m.Add( "preview", "Try on", "", true, "", tryOn );
			m.Add( "check", "Use preset", "", true, "", use );
		};
		tile.MenuRequested = menu;
	}
}
