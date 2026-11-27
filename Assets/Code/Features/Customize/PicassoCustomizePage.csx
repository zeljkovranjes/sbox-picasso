/// <summary>
/// The Customize page: a dark, quiet panel of your character's properties.
/// - Body: a dropdown per body part that has real choices (the citizen's head); parts with one choice are
///   switched by your clothing and left alone.
/// - Skin: the model's skins.
/// - Face regions: sliders for the face shapes, folded until opened. Hovering a region's title briefly rings that
///   region on your character.
/// Every change shows at once. A double-click puts a slider back, Shift makes a drag finer, a right-click offers
/// Copy, Paste, Reset and (for left/right shapes) Mirror, and the search box filters the properties by name.
/// Every dropdown starts on "From your avatar", and Reset hands everything back to it.
/// </summary>
public sealed class PicassoCustomizePage : Sandbox.UI.Panel
{
	const string ControlsStyleSheet = "/Code/Core/Controls/PicassoControls.scss";
	const string PageStyleSheet = "/Code/Features/Customize/PicassoCustomizePage.scss";
	const string AvatarChoice = "From your avatar";
	const string FaceKind = "face";
	const string SkinKind = "skin";
	const string BodyKind = "body:";
	const string HeadRegion = "Head";
	const float MenuWidth = 160f;
	// Slider drags change the look every frame; it is written to disk once they settle
	const float SaveDelaySeconds = 0.5f;

	PicassoLookSystem _looks;
	PicassoFaceSliders _faces = new PicassoFaceSliders();
	PicassoFaceHighlight _highlight = new PicassoFaceHighlight();
	Sandbox.UI.TextEntry _search;
	Sandbox.UI.Panel _sectionHost;
	Sandbox.UI.Label _noMatch;
	List<PicassoPropertySection> _sections = new List<PicassoPropertySection>();
	PicassoContextMenu _menu;
	PicassoDropdown _openDropdown;
	string _query = "";
	string _copiedKind = "";
	string _copiedValue = "";
	bool _unsaved;
	float _changedAt;

	public PicassoCustomizePage( PicassoLookSystem looks )
	{
		_looks = looks;
		StyleSheet.Load( ControlsStyleSheet );
		StyleSheet.Load( PageStyleSheet );
		AddClass( "page" );
		AddClass( "customize" );

		var header = AddChild<Sandbox.UI.Panel>( "page-header" );
		header.AddChild<Sandbox.UI.Panel>( "page-icon" );
		header.AddChild( new Sandbox.UI.Label( "Customize" ) ).AddClass( "page-title" );
		var reset = header.AddChild<Sandbox.UI.Panel>( "page-reset" );
		reset.AddChild<Sandbox.UI.Panel>( "icon" );
		reset.AddChild( new Sandbox.UI.Label( "Reset" ) );
		reset.Tooltip = "Back to your avatar";
		reset.AddEventListener( "onclick", ResetLook );

		_search = AddChild( new Sandbox.UI.TextEntry() );
		_search.AddClass( "picasso-search" );
		_search.Placeholder = "Search properties";
		_search.AddChild<Sandbox.UI.Panel>( "picasso-clip thick" );
		// Escape in the box clears the search instead of folding the page
		System.Action<Sandbox.UI.PanelEvent> escape = e =>
		{
			ClearSearch();
			e.StopPropagation();
		};
		_search.AddEventListener( "onescape", escape );

		_sectionHost = AddChild<Sandbox.UI.Panel>( "sections" );
		Build();
	}

	void Build()
	{
		CloseMenu();
		_openDropdown = null;
		_sectionHost.DeleteChildren( true );
		_sections.Clear();

		var body = _looks.Body;
		if ( !body.IsValid() || body.Model is null )
		{
			_sectionHost.AddChild( new Sandbox.UI.Label( "Your character isn't here yet." ) ).AddClass( "page-note" );
			return;
		}

		BuildBody( body.Model );
		BuildSkin( body.Model );
		BuildFace( body );

		_noMatch = _sectionHost.AddChild( new Sandbox.UI.Label( "No property matches your search." ) );
		_noMatch.AddClass( "page-note" );
		Filter( _search.Text ?? "" );
	}

	void BuildBody( Model model )
	{
		PicassoPropertySection section = null;
		foreach ( var part in model.BodyParts )
		{
			// One real choice is a part your clothing shows and hides
			var named = 0;
			foreach ( var choice in part.Choices )
				if ( !string.IsNullOrEmpty( choice.Name ) ) named++;
			if ( named < 2 ) continue;

			if ( section is null ) section = Section( "Body", true, HeadRegion );
			string group = part.Name;
			var dropdown = Row( section, PicassoLabel.Words( group ), BodyKind + group ).AddDropdown();
			dropdown.Add( "", AvatarChoice );

			var index = 0;
			foreach ( var choice in part.Choices )
			{
				if ( !string.IsNullOrEmpty( choice.Name ) ) dropdown.Add( index.ToString(), PicassoLabel.Words( choice.Name ) );
				index++;
			}

			var picked = _looks.Look.BodyGroup( group );
			dropdown.Set( picked < 0 ? "" : picked.ToString(), false );
			System.Action<string> pick = value => PickBodyGroup( group, value == "" ? -1 : int.Parse( value ) );
			dropdown.Changed = pick;
			dropdown.Opened = Opened;
		}
	}

	void BuildSkin( Model model )
	{
		if ( model.MaterialGroupCount < 2 ) return;

		var dropdown = Row( Section( "Skin", true, "" ), "Skin", SkinKind ).AddDropdown();
		dropdown.Add( "", AvatarChoice );
		for ( int i = 0; i < model.MaterialGroupCount; i++ )
		{
			var name = model.GetMaterialGroupName( i );
			dropdown.Add( name, PicassoLabel.Words( name ) );
		}

		dropdown.Set( _looks.Look.Skin, false );
		System.Action<string> pick = PickSkin;
		dropdown.Changed = pick;
		dropdown.Opened = Opened;
	}

	void BuildFace( SkinnedModelRenderer body )
	{
		// The renderer lists its model's morphs; scripts can't reach the model's own list
		var names = body.Morphs.Names;
		if ( names is null ) return;

		var sliders = _faces.For( names );
		var rowOf = new Dictionary<string, PicassoPropertyRow>();
		string region = null;
		PicassoPropertySection section = null;
		foreach ( var slider in sliders )
		{
			if ( slider.Region != region )
			{
				region = slider.Region;
				section = Section( region, false, region );
			}

			var row = Row( section, slider.Label, FaceKind );
			var control = row.AddSlider();
			control.Set( _looks.Look.Morph( slider.Morphs[0] ), false );
			List<string> morphs = slider.Morphs;
			System.Action<float> set = weight => SetFace( morphs, weight );
			control.Changed = set;
			rowOf[slider.Shape] = row;
		}

		foreach ( var slider in sliders )
			if ( slider.Mirror != "" && rowOf.ContainsKey( slider.Mirror ) ) rowOf[slider.Shape].Mirror = rowOf[slider.Mirror];
	}

	// A section; hovering its title rings <paramref name="region"/> on the character ("" rings nothing)
	PicassoPropertySection Section( string title, bool open, string region )
	{
		var section = _sectionHost.AddChild( new PicassoPropertySection( title, open ) );
		var mark = _faces.Region( region );
		System.Action<PicassoPropertySection> hovered = s => _highlight.Pulse( mark );
		section.Hovered = hovered;
		_sections.Add( section );
		return section;
	}

	PicassoPropertyRow Row( PicassoPropertySection section, string title, string kind )
	{
		var row = section.Add( new PicassoPropertyRow( title, kind ) );
		System.Action<PicassoPropertyRow> menu = ShowMenu;
		row.MenuRequested = menu;
		return row;
	}

	// One dropdown open at a time. Scripts can't compare panels (==, ReferenceEquals), so "the other one" is the
	// one the mouse isn't over: the dropdown opening was just clicked.
	void Opened( PicassoDropdown dropdown )
	{
		if ( _openDropdown is not null && _openDropdown.IsValid() && !_openDropdown.HasHovered ) _openDropdown.Close();
		_openDropdown = dropdown;
	}

	void ShowMenu( PicassoPropertyRow row )
	{
		CloseMenu();
		_menu = AddChild( new PicassoContextMenu() );

		System.Action copy = () =>
		{
			_copiedKind = row.Kind;
			_copiedValue = row.Value;
		};
		System.Action paste = () => row.Paste( _copiedValue );
		System.Action reset = row.Reset;
		_menu.Add( "Copy", true, copy );
		_menu.Add( "Paste", _copiedKind == row.Kind, paste );
		_menu.Add( "Reset", true, reset );

		if ( row.Mirror is not null )
		{
			// A shape moved to one side becomes the same move to the other: the two sides swap
			var other = row.Mirror;
			System.Action mirror = () =>
			{
				var value = row.Value;
				row.Paste( other.Value );
				other.Paste( value );
			};
			_menu.Add( "Mirror", true, mirror );
		}

		// At the mouse, in the page's own units, kept inside the page
		var at = MousePosition * ScaleFromScreen;
		var width = Box.Rect.Width * ScaleFromScreen;
		_menu.Style.Left = Sandbox.UI.Length.Pixels( MathF.Max( 0f, MathF.Min( at.x, width - MenuWidth - 8f ) ) );
		_menu.Style.Top = Sandbox.UI.Length.Pixels( at.y );
	}

	void CloseMenu()
	{
		if ( _menu is not null && _menu.IsValid() ) _menu.Delete( true );
		_menu = null;
	}

	// A press anywhere else in the page closes the open menu and dropdown: whichever the mouse isn't over
	protected override void OnMouseDown( Sandbox.UI.MousePanelEvent e )
	{
		base.OnMouseDown( e );

		if ( _menu is not null && !_menu.HasHovered ) CloseMenu();
		if ( _openDropdown is not null && _openDropdown.IsValid() && !_openDropdown.HasHovered )
		{
			_openDropdown.Close();
			_openDropdown = null;
		}
	}

	void Filter( string query )
	{
		_query = query;
		var needle = query.Trim().ToLowerInvariant();
		var shown = 0;
		foreach ( var section in _sections ) shown += section.Filter( needle );
		if ( _noMatch is not null ) _noMatch.SetClass( "hidden", shown > 0 );
	}

	void ClearSearch()
	{
		_search.Text = "";
		_search.Blur();

		// Hand the keyboard back to the menu, which keeps your character still
		for ( var p = Parent; p is not null; p = p.Parent )
		{
			if ( !p.AcceptsFocus ) continue;
			p.Focus();
			break;
		}
	}

	void PickBodyGroup( string group, int choice )
	{
		_looks.Look.SetBodyGroup( group, choice );
		Changed();
	}

	void PickSkin( string skin )
	{
		_looks.Look.Skin = skin;
		Changed();
	}

	void SetFace( List<string> morphs, float weight )
	{
		for ( int i = 0; i < morphs.Count; i++ ) _looks.Look.SetMorph( morphs[i], weight );
		Changed();
	}

	void ResetLook()
	{
		_looks.Reset();
		_unsaved = false;
		Build();
	}

	void Changed()
	{
		_unsaved = true;
		_changedAt = RealTime.Now;
	}

	public override void Tick()
	{
		base.Tick();

		var query = _search.Text ?? "";
		if ( query != _query ) Filter( query );

		// The menu is for the property under the mouse; leaving the page drops it
		if ( _menu is not null && !HasHovered ) CloseMenu();

		_highlight.Draw( _looks.Body );

		if ( _unsaved && RealTime.Now - _changedAt > SaveDelaySeconds ) SaveNow();
	}

	public override void OnDeleted()
	{
		base.OnDeleted();
		if ( _unsaved ) SaveNow();
	}

	void SaveNow()
	{
		_unsaved = false;
		_looks.Save();
	}
}
