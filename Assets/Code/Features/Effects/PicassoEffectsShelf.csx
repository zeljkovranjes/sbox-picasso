/// <summary>
/// The Effects workspace's left dock: your effects and the stock presets as compact cards.
/// - Mine: the ones you wear first ("Worn 3 of 8"), then the rest you saved; each card has a switch that wears it or
///   takes it off (refused by the server: dashed, the reason as its tooltip); a script that stopped shows a warning
///   mark with its line. A click opens it in the editor; right-click: Wear or Take off, Duplicate, Delete.
/// - Presets: every stock effect, by family, searched by words; a click tries it on you (shown on your character),
///   right-click or the editor's button uses it.
/// The search field filters either list; long lists page. The tab, family and page are remembered.
/// </summary>
public sealed class PicassoEffectsShelf : Sandbox.UI.Panel
{
	const int PageCards = 12;

	PicassoEffectsSystem _effects;
	PicassoServerRulesSystem _server;
	PicassoEffectPresets _presets = new PicassoEffectPresets();
	PicassoSegmented _tabs;
	Sandbox.UI.TextEntry _search;
	PicassoDropdown _family;
	Sandbox.UI.Label _rules;
	Sandbox.UI.Panel _list;
	PicassoPager _pager;
	bool _showPresets;
	string _familyValue = "";
	string _query = "";
	string _typed = "";
	int _page;
	int _version;
	int _shownVersion = -1;
	int _shownChanges = -1;
	int _shownRules = -1;
	string _shownOpen = "";
	string _shownPicked = "";
	int _shownFaults = -1;

	public PicassoEffectsShelf( PicassoEffectsSystem effects, PicassoServerRulesSystem server )
	{
		_effects = effects;
		_server = server;
		AddClass( "fx-shelf" );

		var top = AddChild<Sandbox.UI.Panel>( "fx-shelf-top" );
		_tabs = top.AddChild( new PicassoSegmented() );
		_tabs.AddClass( "fx-shelf-tabs" );
		_tabs.Add( "mine", "Mine", "", "Your effects: wear them, open one to change it" );
		_tabs.Add( "presets", "Presets", "", "Ready-made effects: try one on, then use it" );
		_showPresets = PicassoUiMemory.Get( "effects/tab", "mine" ) == "presets" || _effects.Library.Effects.Count == 0;
		_tabs.Set( _showPresets ? "presets" : "mine", false );
		_tabs.Changed = value => ShowTab( value == "presets" );
		System.Action create = () => { if ( Created is not null ) Created(); };
		top.AddChild( new PicassoIconButton( "add", "New effect", "Ctrl+N", create ) ).AddClass( "fx-new" );

		var field = AddChild<Sandbox.UI.Panel>( "picasso-search-field" );
		field.AddClass( "fx-search" );
		PicassoIcons.Add( field, "search" );
		_search = field.AddChild( new Sandbox.UI.TextEntry() );
		_search.AddClass( "picasso-field" );
		_search.Placeholder = "Search effects";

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
	}

	/// <summary>The switch for richer shaders on smoke, fire and ribbons (this machine only), at the shelf's foot.</summary>
	public void AddQuality( PicassoPostFxSystem fx )
	{
		if ( fx is null ) return;
		var row = AddChild( new PicassoPropertyRow( "High quality", "effects-quality" ) );
		row.AddClass( "fx-quality" );
		row.SetTip( "Draws smoke, fire and ribbons with richer shaders; costs more on slow machines" );
		var toggle = row.AddToggle();
		toggle.Default = false;
		toggle.Set( fx.HighQualityEffects, false );
		toggle.Changed = on => fx.HighQualityEffects = on;
	}

	/// <summary>An effect's card was clicked (its id).</summary>
	public System.Action<string> Opened { get; set; }
	/// <summary>New effect.</summary>
	public System.Action Created { get; set; }
	/// <summary>A preset was clicked (its name; "" lets it go).</summary>
	public System.Action<string> PresetPicked { get; set; }
	/// <summary>Use preset (its name).</summary>
	public System.Action<string> PresetUsed { get; set; }
	/// <summary>Delete or Duplicate from a card's menu (its id).</summary>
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

	/// <summary>The effect open in the editor (its card is marked).</summary>
	public string OpenId { get; set; } = "";
	/// <summary>The preset tried on (its card is marked).</summary>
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

	/// <summary>Shows the cards again (after a change the shelf can't see).</summary>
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
		if ( _shownVersion == _version && _shownChanges == _effects.Changes && _shownRules == rules && _shownOpen == OpenId && _shownPicked == PickedPreset && _shownFaults == faults ) return;
		_shownVersion = _version;
		_shownChanges = _effects.Changes;
		_shownRules = rules;
		_shownOpen = OpenId;
		_shownPicked = PickedPreset;
		_shownFaults = faults;
		Show();
	}

	// Which of your effects stopped with a mistake, as a key (cards are made again when it changes); worn ones only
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
		_family.SetClass( "hidden", !_showPresets );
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
		var first = Paged( all.Count );
		var last = Math.Min( all.Count, first + PageCards );
		for ( int k = first; k < last; k++ )
		{
			if ( k == first || k == worn.Count ) Heading( k < worn.Count ? $"Worn {library.Worn.Count} of {PicassoEffectLibrary.MaxWorn}" : "Saved" );
			MineCard( all[k], k < worn.Count );
		}

		if ( library.Effects.Count == 0 ) Empty( "No effects yet", "Start from a preset, or make a new one.", "New effect", Created );
		else if ( all.Count == 0 ) Empty( "No matches", "Try another word.", "", null );
	}

	void ShowPresets()
	{
		var searching = _query != "";
		var found = _presets.SearchIn( _query, searching ? "" : _familyValue, "" );
		var first = Paged( found.Count );
		for ( int k = first; k < Math.Min( found.Count, first + PageCards ); k++ ) PresetCard( found[k] );
		_family.SetClass( "searching", searching );
		if ( found.Count == 0 ) Empty( "No matches", "Try another word or family.", "", null );
	}

	int Paged( int count )
	{
		var pages = Math.Max( 1, (count + PageCards - 1) / PageCards );
		_page = Math.Clamp( _page, 0, pages - 1 );
		_pager.Set( _page, pages );
		_pager.SetClass( "hidden", pages <= 1 );
		return _page * PageCards;
	}

	void Heading( string words )
	{
		_list.AddChild( new Sandbox.UI.Label( words ) ).AddClass( "fx-heading" );
	}

	void Empty( string title, string text, string action, System.Action act )
	{
		var empty = _list.AddChild<Sandbox.UI.Panel>( "picasso-empty" );
		empty.AddChild( new Sandbox.UI.Label( title ) ).AddClass( "empty-title" );
		empty.AddChild( new Sandbox.UI.Label( text ) ).AddClass( "empty-text" );
		if ( action != "" && act is not null ) empty.AddChild( new PicassoButton( action, "secondary", act ) );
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

	void MineCard( int index, bool worn )
	{
		var effect = _effects.Library.Effects[index];
		var id = effect.Id;
		var card = _list.AddChild( new PicassoEffectsRow() );
		card.AddClass( "fx-card" );
		card.SetClass( "picked", id == OpenId );
		var text = card.AddChild<Sandbox.UI.Panel>( "fx-card-text" );
		PicassoText.Clip( text.AddChild( new Sandbox.UI.Label( effect.Name ) ) ).AddClass( "fx-card-name" );
		text.AddChild( new Sandbox.UI.Label( effect.Part == "" ? "Several parts" : PicassoEffectRecipe.Words( effect.Part ) ) ).AddClass( "fx-card-sub" );

		var run = _effects.RunOf( index );
		if ( run is not null && run.Error is not null )
		{
			card.AddClass( "faulty" );
			var mark = card.AddChild<Sandbox.UI.Panel>( "fx-fault" );
			PicassoIcons.Add( mark, "warning" );
			mark.Tooltip = $"Stopped at line {run.ErrorLine}: {run.Error}";
			mark.TooltipClass = "picasso-tooltip";
		}

		var toggle = card.AddChild( new PicassoToggle() );
		toggle.Set( worn, false );
		var refused = worn ? "" : Refusal( effect.Source );
		toggle.SetClass( "refused", refused != "" );
		toggle.Tooltip = worn ? "Take off" : refused != "" ? refused : "Wear";
		toggle.TooltipClass = "picasso-tooltip";
		toggle.Changed = on => RequestWear( id, on );

		card.Tooltip = "Open it in the editor\nRight-click for more";
		card.TooltipClass = "picasso-tooltip";
		System.Action open = () => { if ( Opened is not null ) Opened( id ); };
		card.Clicked = open;
		System.Action menu = () => MineMenu( id, worn );
		card.MenuRequested = menu;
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
		menu.Add( "edit", "Open", "", true, "", open );
		menu.Add( worn ? "take-off" : "check", worn ? "Take off" : "Wear", "", true, "", wear );
		menu.Add( "duplicate", "Duplicate", "", true, "", duplicate );
		menu.AddSeparator();
		menu.Add( "delete", "Delete", "", true, "", remove );
	}

	void PresetCard( PicassoEffectPreset preset )
	{
		string name = preset.Name;
		var card = _list.AddChild( new PicassoEffectsRow() );
		card.AddClass( "fx-card" );
		card.AddClass( "preset" );
		card.SetClass( "picked", name == PickedPreset );
		var text = card.AddChild<Sandbox.UI.Panel>( "fx-card-text" );
		PicassoText.Clip( text.AddChild( new Sandbox.UI.Label( preset.Name ) ) ).AddClass( "fx-card-name" );
		text.AddChild( new Sandbox.UI.Label( preset.Category ) ).AddClass( "fx-card-sub" );
		card.Tooltip = preset.Summary;
		card.TooltipClass = "picasso-tooltip";
		System.Action pick = () => { if ( PresetPicked is not null ) PresetPicked( PickedPreset == name ? "" : name ); };
		card.Clicked = pick;
		System.Action menu = () =>
		{
			var m = PicassoContextMenu.OpenAt( this, Mouse.Position );
			m.AddHeading( name );
			System.Action tryOn = () => { if ( PresetPicked is not null ) PresetPicked( name ); };
			System.Action use = () => { if ( PresetUsed is not null ) PresetUsed( name ); };
			m.Add( "preview", "Try on", "", true, "", tryOn );
			m.Add( "check", "Use preset", "", true, "", use );
		};
		card.MenuRequested = menu;
	}
}
