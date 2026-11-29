/// <summary>
/// The shared preset library as a gallery of cards: its categories as segmented tabs (Finishes, Patterns, Motion,
/// Scripted; the one you left remembered), the page's search over names and descriptions in the open category, 12 cards
/// a page with a pager. Each card shows the preset's colours and its name (its description in the tooltip); a scripted
/// one carries the code mark. Clicking a card picks it and tries it on the item (nothing saved); double-clicking uses
/// it; right-click offers Try on, Use and Edit code. The page's footer uses or forks the picked one.
/// </summary>
public sealed class PicassoWeaponPresetGallery : Sandbox.UI.Panel
{
	const int PerPage = 12;
	/// <summary>Where the open category is remembered (named when the tabs were kinds).</summary>
	public const string CategoryMemory = "weapons/presets-kind";

	PicassoWeaponSystem _system;
	PicassoItemCode _code = new PicassoItemCode();
	string _key;
	string _category = "";
	string _query = "";
	int _page;
	Sandbox.UI.Panel _grid;
	PicassoPager _pager;
	Sandbox.UI.Label _empty;

	/// <summary>The picked preset's name, "" for none.</summary>
	public string Picked { get; private set; } = "";

	/// <summary>Called when the picked preset changes (the page's footer follows it).</summary>
	public System.Action PickChanged { get; set; }

	/// <summary>Called with the new skin's index when a skin preset is forked (the page opens it in the code window).</summary>
	public System.Action<int> SkinForked { get; set; }

	/// <summary>Called with the new finish's index when a finish preset is forked (the page opens the finish).</summary>
	public System.Action<int> FinishForked { get; set; }

	/// <summary>Called with the preset's name after it was put on the item.</summary>
	public System.Action<string> Used { get; set; }

	public PicassoWeaponPresetGallery( PicassoWeaponSystem system, string key )
	{
		_system = system;
		_key = key;
		AddClass( "picasso-weapon-presets" );

		var categories = AddChild( new PicassoSegmented() );
		categories.AddClass( "tabs" );
		foreach ( var category in _system.Presets.Categories ) categories.Add( category, PicassoItemPreset.CategoryTitle( category ), "", "" );
		// The category and page you left (the Looks tab's All presets opens on its category)
		_category = KeptCategory( _system.Presets );
		_page = PicassoUiMemory.GetNumber( "weapons/presets-page", 0 );
		categories.Set( _category, false );
		System.Action<string> categoryChanged = value =>
		{
			_category = value;
			_page = 0;
			PicassoUiMemory.Set( CategoryMemory, value );
			PicassoUiMemory.SetNumber( "weapons/presets-page", 0 );
			Refresh();
		};
		categories.Changed = categoryChanged;

		_grid = AddChild<Sandbox.UI.Panel>( "preset-grid" );
		_empty = AddChild( new Sandbox.UI.Label( "" ) );
		_empty.AddClass( "picasso-hint" );
		_pager = AddChild( new PicassoPager() );
		System.Action<int> turned = page =>
		{
			_page = page;
			PicassoUiMemory.SetNumber( "weapons/presets-page", page );
			Refresh();
		};
		_pager.Changed = turned;
		Refresh();
	}

	/// <summary>Shows only the presets whose name or description has <paramref name="query"/>.</summary>
	public void Search( string query )
	{
		if ( query == _query ) return;
		_query = query;
		_page = 0;
		Refresh();
	}

	/// <summary>← and → turn pages.</summary>
	public bool Key( string button ) => _pager.Key( button );

	/// <summary>The category the gallery opens on: the one remembered, else the scripted presets.</summary>
	public static string KeptCategory( PicassoItemPresets presets )
	{
		var kept = PicassoUiMemory.Get( CategoryMemory, PicassoItemPreset.ScriptCategory );
		return presets.Categories.Contains( kept ) ? kept : PicassoItemPreset.ScriptCategory;
	}

	// The open category's presets whose name or description has the search
	List<PicassoItemPreset> Shown()
	{
		var found = new List<PicassoItemPreset>();
		var words = _query.Trim();
		foreach ( var preset in _system.Presets.InCategory( _category ) )
		{
			if ( words != "" && preset.Name.IndexOf( words, System.StringComparison.OrdinalIgnoreCase ) < 0
				&& preset.About.IndexOf( words, System.StringComparison.OrdinalIgnoreCase ) < 0 ) continue;
			found.Add( preset );
		}
		return found;
	}

	void Refresh()
	{
		_grid.DeleteChildren( true );
		var shown = Shown();
		var pages = (shown.Count + PerPage - 1) / PerPage;
		_page = Math.Clamp( _page, 0, Math.Max( 0, pages - 1 ) );
		_pager.Set( _page, pages );
		_empty.Text = shown.Count == 0 ? (_query != "" ? "No presets match \u201c" + _query + "\u201d. Clear the search to see them all." : "No presets here yet.") : "";
		_empty.SetClass( "hidden", shown.Count > 0 );
		var end = Math.Min( shown.Count, (_page + 1) * PerPage );
		for ( int i = _page * PerPage; i < end; i++ ) Card( shown[i] );
	}

	void Card( PicassoItemPreset preset )
	{
		var name = preset.Name;
		var card = _grid.AddChild<Sandbox.UI.Panel>( "preset-card" );
		card.SetClass( "picked", name == Picked );
		var scripted = preset.Category == PicassoItemPreset.ScriptCategory;
		card.Tooltip = name + "\n" + preset.About + (scripted ? "\nScripted: its code runs while the item is held" : "");
		card.TooltipClass = "picasso-tooltip";

		var look = _system.LookFor( _system.PresetSkinSource( name ) );
		var swatch = card.AddChild<Sandbox.UI.Panel>( "preset-swatch" );
		var first = swatch.AddChild<Sandbox.UI.Panel>( "preset-swatch-half" );
		first.Style.BackgroundColor = ColourOf( MainColour( look ) );
		var second = look is null ? "" : look.Whole.PatternColour;
		if ( second != "" ) swatch.AddChild<Sandbox.UI.Panel>( "preset-swatch-half" ).Style.BackgroundColor = ColourOf( second );
		if ( preset.Animated ) swatch.AddClass( "moving" );

		if ( scripted ) PicassoIcons.Add( card, "code" ).AddClass( "script-mark" );
		card.AddChild( new Sandbox.UI.Label( name ) ).AddClass( "preset-name" );

		System.Action pick = () => Pick( name );
		card.AddEventListener( "onclick", pick );
		System.Action use = () => Use( name );
		card.AddEventListener( "ondoubleclick", use );
		System.Action menu = () => Menu( name );
		card.AddEventListener( "onrightclick", menu );
	}

	// A look's main colour as shown on a card: its own, else its finish's, else gold for a moving one
	string MainColour( PicassoItemLook look )
	{
		if ( look is null ) return "#888888";
		if ( look.Whole.Colour != "" ) return look.Whole.Colour;
		var finish = _system.FindFinish( look.Whole.Finish );
		if ( finish is not null ) return finish.Colour;
		return look.Whole.Motion != "" ? "#21918c" : "#888888";
	}

	Color ColourOf( string hex ) => new Color( _code.Channel( hex, 0 ), _code.Channel( hex, 1 ), _code.Channel( hex, 2 ) );

	/// <summary>Picks a preset and tries it on the item.</summary>
	public void Pick( string name )
	{
		Picked = name;
		_system.TryOn( _key, _system.PresetSkinSource( name ) );
		Refresh();
		var changed = PickChanged;
		if ( changed is not null ) changed.Invoke();
	}

	/// <summary>Puts preset <paramref name="name"/> on the item (the try-on ends).</summary>
	public void Use( string name )
	{
		if ( string.IsNullOrEmpty( name ) ) return;
		_system.StopTryOn();
		if ( _system.UsePreset( _key, name ) < 0 ) return;
		var used = Used;
		if ( used is not null ) used.Invoke( name );
	}

	/// <summary>Forks preset <paramref name="name"/> into your own skin or finish to edit its code.</summary>
	public void Fork( string name )
	{
		var preset = _system.Presets.Find( name );
		if ( preset is null ) return;
		_system.StopTryOn();
		var index = _system.ForkPreset( _key, name );
		if ( index < 0 ) return;
		var forked = preset.Kind == PicassoItemPreset.FinishKind ? FinishForked : SkinForked;
		if ( forked is not null ) forked.Invoke( index );
	}

	void Menu( string name )
	{
		var menu = PicassoContextMenu.OpenAt( this, Mouse.Position );
		System.Action tryOn = () => Pick( name );
		System.Action use = () => Use( name );
		System.Action fork = () => Fork( name );
		menu.Add( "preview", "Try on", "Click", true, "", tryOn );
		menu.Add( "check", "Use", "Double-click", true, "", use );
		menu.Add( "code", "Edit code", "", true, "", fork );
	}

	/// <summary>Stops any try-on (the page calls this when the gallery closes).</summary>
	public void Leave() => _system.StopTryOn();
}
