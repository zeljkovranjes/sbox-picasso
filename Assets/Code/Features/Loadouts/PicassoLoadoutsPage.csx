/// <summary>
/// The Loadouts page in the menu's page frame: your saved setups as cards (picture, number key, name, the sections it
/// holds as icons), 8 to a page. Click a card (or press its number, 1 to 9) to put it on; right-click or More for Put
/// on, Update from what you wear, Rename (double-click), Sections (what it holds), Duplicate, Move, Copy as code,
/// Delete (with Undo). Footer: Import code (secondary), Save what you wear (primary). Quick switch (folded): the key that
/// switches in play (tap: the next one; hold: the wheel).
/// </summary>
public sealed class PicassoLoadoutsPage : Sandbox.UI.Panel
{
	const string StyleSheetPath = "/Code/Features/Loadouts/PicassoLoadouts.scss";
	const string ControlsPath = "/Code/Core/Controls/PicassoControls.scss";
	const string PageMemory = "loadouts/page";
	const int PerPage = 8;

	Scene _scene;
	PicassoLoadoutSystem _system;
	PicassoPageFrame _frame;
	Sandbox.UI.Panel _body;
	PicassoPager _pager;
	string _query = "";
	string _renaming = "";
	int _versionShown = -1;
	string _applyingShown = "";
	int _page;

	public PicassoLoadoutsPage( Scene scene )
	{
		_scene = scene;
		_system = scene.GetSystem<PicassoLoadoutSystem>();
		StyleSheet.Load( ControlsPath );
		StyleSheet.Load( StyleSheetPath );
		AddClass( "picasso-loadouts" );

		_frame = AddChild( new PicassoPageFrame( "Loadouts", "Search loadouts" ) );
		_body = _frame.Body;
		System.Action fold = () => PicassoMenuSection.Fold( this );
		_frame.AddClose( fold );
		System.Action import = OpenImport;
		_frame.Tools.AddChild( new PicassoIconButton( "import", "Import from code", "", import ) );
		System.Action<string> searched = query =>
		{
			_query = (query ?? "").Trim().ToLowerInvariant();
			_page = 0;
			Rebuild();
		};
		_frame.SearchChanged = searched;

		World = new PicassoWorldInput();
		System.Action<PicassoKey> key = OnKey;
		World.Key = key;
		_page = PicassoUiMemory.GetNumber( PageMemory, 0 );

		// Loadouts saved on another PC may have arrived (Steam Cloud) since the folder was read
		if ( _system is not null && _system.FolderChanged() ) _system.Reload();
		Rebuild();
	}

	/// <summary>The page takes the mouse over all of it.</summary>
	public Sandbox.UI.Panel MouseOwner => this;

	/// <summary>Number keys put loadouts on while the page is open.</summary>
	public PicassoWorldInput World { get; private set; }

	/// <summary>Go back: a rename in progress first; false when there is nothing to go back from.</summary>
	public bool Back()
	{
		if ( _renaming == "" ) return false;
		_renaming = "";
		Rebuild();
		return true;
	}

	public override void Tick()
	{
		base.Tick();
		if ( _system is null ) return;
		if ( _renaming == "" && (_system.Version != _versionShown || _system.Applying != _applyingShown) ) Rebuild();
	}

	// 1 to 9: the loadout of that number; Page Up/Down and the pager's keys turn pages
	void OnKey( PicassoKey key )
	{
		var button = key.Button;
		if ( !key.Ctrl && !key.Alt && button.Length == 1 && button[0] >= '1' && button[0] <= '9' )
		{
			key.Used = true;
			Apply( _system.Loadouts.Count >= button[0] - '0' ? _system.Loadouts[button[0] - '1'].Id : "" );
			return;
		}
		if ( _pager is not null && _pager.Key( button ) ) key.Used = true;
	}

	// ------------------------------------------------------------------ building

	void Rebuild()
	{
		_body.DeleteChildren( true );
		_frame.Footer.DeleteChildren( true );
		_pager = null;
		if ( _system is null ) return;
		_versionShown = _system.Version;
		_applyingShown = _system.Applying;

		var loadouts = _system.Loadouts;
		Hint( _body, "Everything you wear, kept as one: click to put it on, or press its number." );

		var shown = new List<PicassoLoadout>();
		foreach ( var loadout in loadouts )
			if ( _query == "" || (loadout.Name ?? "").ToLowerInvariant().Contains( _query ) || Summary( loadout ).ToLowerInvariant().Contains( _query ) ) shown.Add( loadout );

		var pages = Math.Max( 1, (shown.Count + PerPage - 1) / PerPage );
		_page = Math.Clamp( _page, 0, pages - 1 );
		var list = _body.AddChild<Sandbox.UI.Panel>( "loadout-list" );
		for ( int i = _page * PerPage; i < Math.Min( shown.Count, (_page + 1) * PerPage ); i++ ) Card( list, shown[i], loadouts.IndexOf( shown[i] ) );

		if ( loadouts.Count == 0 ) Hint( list, "No loadouts yet. Dress your character, then Save what you wear." ).AddClass( "empty" );
		else if ( shown.Count == 0 ) Hint( list, "No loadout matches the search." ).AddClass( "empty" );

		if ( pages > 1 )
		{
			_pager = _body.AddChild( new PicassoPager() );
			_pager.Set( _page, pages );
			System.Action<int> turned = page =>
			{
				_page = page;
				PicassoUiMemory.SetNumber( PageMemory, page );
				Rebuild();
			};
			_pager.Changed = turned;
		}

		Hint( _body, $"{loadouts.Count} of {PicassoLoadoutBook.MostLoadouts}" ).AddClass( "loadout-count" );
		QuickSwitch();

		System.Action import = OpenImport;
		_frame.Footer.AddChild( new PicassoButton( "Import code", "secondary", import ) );
		System.Action save = SaveCurrent;
		var saveButton = _frame.Footer.AddChild( new PicassoButton( "Save what you wear", "primary", save ) );
		if ( loadouts.Count >= PicassoLoadoutBook.MostLoadouts ) saveButton.SetEnabled( false, $"You have {PicassoLoadoutBook.MostLoadouts}: delete one first" );
	}

	void Card( Sandbox.UI.Panel list, PicassoLoadout loadout, int index )
	{
		var id = loadout.Id;
		var card = list.AddChild<Sandbox.UI.Panel>( "loadout-card" );
		card.SetClass( "selected", _system.LastApplied == id );
		card.SetClass( "applying", _system.Applying == id );

		var picture = card.AddChild<Sandbox.UI.Panel>( "loadout-picture" );
		var texture = _system.Picture( id );
		if ( texture is not null ) picture.Style.SetBackgroundImage( texture );
		else PicassoIcons.Add( picture, "person" ).AddClass( "loadout-picture-none" );

		var text = card.AddChild<Sandbox.UI.Panel>( "loadout-text" );
		var head = text.AddChild<Sandbox.UI.Panel>( "loadout-head" );
		if ( index < 9 ) head.AddChild( new Sandbox.UI.Label( (index + 1).ToString() ) ).AddClass( "loadout-key" );
		if ( _renaming == id )
		{
			var entry = head.AddChild( new Sandbox.UI.TextEntry() );
			entry.AddClass( "picasso-field" );
			entry.Text = loadout.Name;
			entry.MaxLength = PicassoLoadoutBook.MostNameLength;
			System.Action<Sandbox.UI.PanelEvent> done = e =>
			{
				if ( _renaming != id ) return;
				_renaming = "";
				if ( _system.Rename( id, entry.Text ) == "" ) PicassoToasts.Show( this, _system.LastError, "error", "", null );
				Rebuild();
			};
			entry.AddEventListener( "onsubmit", done );
			entry.AddEventListener( "onblur", done );
			entry.Focus();
		}
		else
		{
			var name = head.AddChild( new Sandbox.UI.Label( loadout.Name ) );
			name.AddClass( "loadout-name" );
			PicassoText.Clip( name );
		}

		var icons = text.AddChild<Sandbox.UI.Panel>( "loadout-icons" );
		foreach ( var part in _system.Parts )
		{
			if ( !loadout.Has( part.Key() ) || part.Icon() == "" ) continue;
			var icon = icons.AddChild<Sandbox.UI.Panel>( "loadout-icon" );
			icon.Style.SetBackgroundImage( part.Icon() );
			icon.Tooltip = part.Title();
		}
		var summary = text.AddChild( new Sandbox.UI.Label( _system.Applying == id ? "Putting it on" : Summary( loadout ) ) );
		summary.AddClass( "loadout-summary" );
		PicassoText.Clip( summary );

		System.Action more = () => CardMenu( id );
		card.AddChild( new PicassoIconButton( "more", "More", "", more ) ).AddClass( "loadout-more" );
		System.Action apply = () => Apply( id );
		card.AddEventListener( "onclick", apply );
		System.Action rename = () =>
		{
			_renaming = id;
			Rebuild();
		};
		card.AddEventListener( "ondoubleclick", rename );
		System.Action<Sandbox.UI.PanelEvent> right = e => CardMenu( id );
		card.AddEventListener( "onrightclick", right );
	}

	// What it holds in words: "3 cosmetics, Paint, 2 weapon skins"
	string Summary( PicassoLoadout loadout )
	{
		var words = new List<string>();
		foreach ( var part in _system.Parts )
		{
			if ( !loadout.Has( part.Key() ) ) continue;
			var said = "";
			try
			{
				said = part.Describe( loadout.Section( part.Key() ) ) ?? "";
			}
			catch ( Exception )
			{
				said = "";
			}
			words.Add( said == "" ? part.Title() : said );
		}
		var unknown = 0;
		foreach ( var key in loadout.SectionKeys() )
			if ( _system.PartOf( key ) is null ) unknown++;
		if ( unknown > 0 ) words.Add( unknown == 1 ? "1 section from a newer version" : $"{unknown} sections from a newer version" );
		return string.Join( ", ", words );
	}

	void CardMenu( string id )
	{
		var loadout = _system.Find( id );
		if ( loadout is null ) return;
		var menu = PicassoContextMenu.OpenAt( this, Mouse.Position );
		System.Action apply = () => Apply( id );
		menu.Add( "loadout-apply", "Put on", "Click", _system.Applying == "", "Still putting one on", apply );
		System.Action update = () =>
		{
			if ( _system.UpdateFromCurrent( id ) ) PicassoToasts.Show( this, "Updated " + loadout.Name + " from what you wear", "ok", "", null );
			else PicassoToasts.Show( this, _system.LastError, "error", "", null );
		};
		menu.Add( "save", "Update from what you wear", "", true, "", update );
		System.Action rename = () =>
		{
			_renaming = id;
			Rebuild();
		};
		menu.Add( "edit", "Rename", "Double-click", true, "", rename );
		System.Action<PicassoContextMenu> sections = sub => FillSections( sub, id );
		menu.AddSubmenu( "filter", "Sections", sections );
		System.Action duplicate = () =>
		{
			if ( _system.Duplicate( id ) == "" ) PicassoToasts.Show( this, _system.LastError, "error", "", null );
		};
		menu.Add( "duplicate", "Duplicate", "", _system.Loadouts.Count < PicassoLoadoutBook.MostLoadouts, $"You have {PicassoLoadoutBook.MostLoadouts}", duplicate );
		var index = _system.Loadouts.IndexOf( loadout );
		System.Action up = () => _system.Move( id, index - 1 );
		menu.Add( "chevron-up", "Move up", "", index > 0, "It is first", up );
		System.Action down = () => _system.Move( id, index + 1 );
		menu.Add( "chevron-down", "Move down", "", index < _system.Loadouts.Count - 1, "It is last", down );
		System.Action code = () => ShowCode( id );
		menu.Add( "code", "Copy as code", "", true, "", code );
		menu.AddSeparator();
		System.Action remove = () => Delete( id );
		menu.Add( "delete", "Delete", "", true, "", remove );
	}

	// Each section known here, ticked when the loadout holds it; ticking takes it from what you wear now
	void FillSections( PicassoContextMenu sub, string id )
	{
		var loadout = _system.Find( id );
		if ( loadout is null ) return;
		sub.AddHeading( "What it puts on" );
		foreach ( var part in _system.Parts )
		{
			var key = part.Key();
			var has = loadout.Has( key );
			System.Action flip = () =>
			{
				if ( !_system.SetIncluded( id, key, !has ) ) PicassoToasts.Show( this, _system.LastError, "error", "", null );
				else if ( !has ) PicassoToasts.Show( this, part.Title() + " taken from what you wear now", "ok", "", null );
			};
			sub.Add( has ? "check" : "", part.Title(), "", true, "", flip );
		}
	}

	// ------------------------------------------------------------------ actions

	void Apply( string id )
	{
		if ( id == "" || _system.Applying != "" ) return;
		if ( !_system.Apply( id ) ) PicassoToasts.Show( this, _system.LastError, "error", "", null );
		else PicassoUiSound.Confirm();
		Rebuild();
	}

	void SaveCurrent()
	{
		var id = _system.SaveCurrent( "" );
		if ( id == "" )
		{
			PicassoToasts.Show( this, _system.LastError, "error", "", null );
			return;
		}
		PicassoUiSound.Confirm();
		// The new one is last: show its page and name it
		var count = _system.Loadouts.Count;
		_query = "";
		_frame.ClearSearch();
		_page = (count - 1) / PerPage;
		_renaming = id;
		Rebuild();
	}

	void Delete( string id )
	{
		var gone = _system.Delete( id );
		if ( gone is null ) return;
		System.Action undo = () =>
		{
			if ( !_system.Restore( gone ) ) PicassoToasts.Show( this, _system.LastError, "error", "", null );
		};
		PicassoToasts.Show( this, "Deleted " + gone.Loadout.Name, "ok", "Undo", undo );
	}

	// Scripts can't reach the clipboard: the code shows selected in a field, for Ctrl+C
	void ShowCode( string id )
	{
		var loadout = _system.Find( id );
		if ( loadout is null ) return;
		var code = _system.ExportCode( id );
		var modal = PicassoModal.Open( this, "m", "Copy as code", loadout.Name );
		modal.AddClass( "loadout-code" );
		Hint( modal.Body, $"The whole loadout as text ({Math.Max( 1, code.Length / 1024 )} KB). Anyone can add it with Import code." );
		var field = modal.Body.AddChild( new Sandbox.UI.TextEntry() );
		field.AddClass( "picasso-field" );
		field.AddClass( "loadout-code-text" );
		field.Multiline = true;
		field.Text = code;
		Hint( modal.Body, "Press Ctrl+C to copy" );
		System.Action close = modal.Close;
		modal.AddAction( "Done", "primary", close );
		field.Focus();
		var label = field.Children.OfType<Sandbox.UI.Label>().FirstOrDefault();
		if ( label is not null ) label.SetSelection( 0, code.Length );
	}

	void OpenImport()
	{
		var modal = PicassoModal.Open( this, "m", "Import code", "" );
		modal.AddClass( "loadout-code" );
		Hint( modal.Body, "Paste a loadout's code (Ctrl+V). It is added to your loadouts; put it on from its card." );
		var field = modal.Body.AddChild( new Sandbox.UI.TextEntry() );
		field.AddClass( "picasso-field" );
		field.AddClass( "loadout-code-text" );
		field.Multiline = true;
		field.Placeholder = "Loadout code";
		var answer = Hint( modal.Body, "" );
		answer.AddClass( "warning" );
		answer.SetClass( "hidden", true );
		System.Action cancel = modal.Close;
		modal.AddAction( "Cancel", "secondary", cancel );
		System.Action take = () =>
		{
			var id = _system.ImportCode( field.Text ?? "" );
			if ( id == "" )
			{
				answer.Text = _system.LastError;
				answer.SetClass( "hidden", false );
				return;
			}
			modal.Close();
			var added = _system.Find( id );
			PicassoToasts.Show( this, "Added " + (added is null ? "it" : added.Name), "ok", "", null );
			_page = (_system.Loadouts.Count - 1) / PerPage;
			Rebuild();
		};
		modal.AddAction( "Import", "primary", take );
		field.Focus();
	}

	// ------------------------------------------------------------------ quick switch in play

	void QuickSwitch()
	{
		var section = _body.AddChild( new PicassoPropertySection( "Quick switch", false ) );
		var row = section.Add( new PicassoPropertyRow( "Key in play", "loadouts" ) );
		var field = new PicassoLoadoutKeyField();
		row.AddControl( field );
		var answer = Hint( section.Content, "" );
		answer.AddClass( "warning" );
		answer.SetClass( "hidden", true );
		System.Action<string> refused = why =>
		{
			answer.Text = why;
			answer.SetClass( "hidden", why == "" );
		};
		field.Refused = refused;
		row.SetHint( "Tap: the next loadout. Hold: the wheel of your first 8; aim with the mouse, let go to put it on." );
	}

	Sandbox.UI.Label Hint( Sandbox.UI.Panel into, string text )
	{
		var label = into.AddChild( new Sandbox.UI.Label( text ) );
		label.AddClass( "picasso-hint" );
		return label;
	}
}
