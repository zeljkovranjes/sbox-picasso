/// <summary>
/// The panel a callout opens beside its part: everything the player's current model lets you change on that part,
/// read from the model itself (see <see cref="PicassoPartOptions"/>), so it fits any player model. Laid out by
/// progressive disclosure:
/// - header: the type line ("PART"), the part's name in the display style, a reset icon once anything changed (puts
///   every control back to where it stood when the panel opened);
/// - "Basic", open: each body group the part owns (a segmented control for up to five looks, a searchable dropdown
///   for more) and the skin tone;
/// - the face shapes, one folding section per region, all closed but the first;
/// - a search field once there are more than three sections.
/// Every change shows at once and is written to your look; sliders drag live, go finer with Shift, reset with a
/// double-click. The close icon at the header's right end (or Escape) closes the part.
/// </summary>
public sealed class PicassoPartPanel : Sandbox.UI.Panel
{
	const string StyleSheetPath = "/Code/Features/Customize/PicassoPartPanel.scss";
	const string AvatarChoice = "From your avatar";
	const string FaceKind = "face";
	// Slider drags change the look every frame; it is written to disk once they settle
	const float SaveDelaySeconds = 0.5f;
	const int MostSegments = 5;

	PicassoLookSystem _looks;
	PicassoPartOptions _options;
	bool _unsaved;
	float _changedAt;

	// Where each control stood when the panel opened, for the reset
	PicassoIconButton _revert;
	bool _reverting;
	List<PicassoSlider> _sliders = new List<PicassoSlider>();
	List<float> _sliderStarts = new List<float>();
	List<PicassoDropdown> _dropdowns = new List<PicassoDropdown>();
	List<string> _dropdownStarts = new List<string>();
	List<PicassoSegmented> _segments = new List<PicassoSegmented>();
	List<string> _segmentStarts = new List<string>();
	List<PicassoPropertySection> _sections = new List<PicassoPropertySection>();
	Sandbox.UI.TextEntry _search;
	string _typed = "";

	public PicassoPartPanel( PicassoCalloutPart part, PicassoPartOptions options, PicassoLookSystem looks, SkinnedModelRenderer body )
	{
		_looks = looks;
		_options = options;
		StyleSheet.Load( StyleSheetPath );
		AddClass( "picasso-part-panel" );

		var header = AddChild<Sandbox.UI.Panel>( "part-header" );
		var titles = header.AddChild<Sandbox.UI.Panel>( "part-titles" );
		titles.AddChild( new Sandbox.UI.Label( "Part" ) ).AddClass( "part-type" );
		titles.AddChild( new Sandbox.UI.Label( part.Name ) ).AddClass( "part-title" );
		System.Action revert = Revert;
		_revert = header.AddChild( new PicassoIconButton( "reset", "Undo your changes to this part", "", revert ) );
		_revert.AddClass( "part-revert" );
		// Less used: the look as code, in the … menu
		PicassoIconButton more = null;
		System.Action openMore = () =>
		{
			var menu = PicassoContextMenu.OpenAt( more, Mouse.Position );
			System.Action code = () => Game.ActiveScene.GetSystem<PicassoAppearanceCodeSystem>().Open( "look" );
			menu.Add( "code", "Edit your look as code", "", true, "", code );
		};
		more = header.AddChild( new PicassoIconButton( "more", "More", "", openMore ) );
		System.Action close = () =>
		{
			if ( Parent is PicassoCallouts callouts ) callouts.ClosePart();
		};
		header.AddChild( new PicassoIconButton( "close", "Close", "Esc", close ) ).AddClass( "part-close" );

		var searchField = AddChild<Sandbox.UI.Panel>( "picasso-search-field part-search" );
		PicassoIcons.Add( searchField, "search" );
		_search = searchField.AddChild( new Sandbox.UI.TextEntry() );
		_search.AddClass( "picasso-search" );
		_search.Placeholder = "Search " + part.Name.ToLowerInvariant();

		var rows = AddChild<Sandbox.UI.Panel>( "part-rows picasso-scroll" );
		var model = body.Model;
		var basic = new PicassoPropertySection( "Basic", true );
		foreach ( var group in options.BodyGroups( part, model ) ) BodyGroup( basic, model, group, part.Name );
		if ( options.HasSkin( part, model ) ) Skin( basic, model );
		if ( basic.Rows.Count > 0 )
		{
			rows.AddChild( basic );
			_sections.Add( basic );
		}
		Face( rows, options.Face( part, body ) );

		// Search only where there is enough to search
		searchField.SetClass( "hidden", _sections.Count <= 3 );
		if ( _sections.Count == 0 )
		{
			var empty = rows.AddChild<Sandbox.UI.Panel>( "picasso-empty" );
			empty.AddChild( new Sandbox.UI.Label( "Nothing to change here yet" ) ).AddClass( "empty-title" );
			empty.AddChild( new Sandbox.UI.Label( "This model has no looks for this part. Paint it from the Paint section." ) ).AddClass( "empty-text" );
		}
		PicassoMotion.Stagger( rows );
	}

	// A body group's looks; one named as the part itself (the citizen's Head) is simply its shape. Up to five looks
	// are a segmented control, more a searchable dropdown
	void BodyGroup( PicassoPropertySection section, Model model, string group, string partName )
	{
		var title = group.ToLowerInvariant() == partName.ToLowerInvariant() ? "Shape" : PicassoLabel.Words( group );
		var values = new List<string>();
		var labels = new List<string>();
		values.Add( "" );
		labels.Add( AvatarChoice );
		foreach ( var part in model.BodyParts )
		{
			if ( part.Name != group ) continue;

			var index = 0;
			foreach ( var choice in part.Choices )
			{
				if ( _options.Choices.Shows( choice.Name ) )
				{
					values.Add( index.ToString() );
					labels.Add( PicassoLabel.Words( choice.Name ) );
				}
				index++;
			}
		}

		var picked = _looks.Look.BodyGroup( group );
		var start = picked < 0 ? "" : picked.ToString();
		System.Action<string> pick = value =>
		{
			_looks.Look.SetBodyGroup( group, value == "" ? -1 : int.Parse( value ) );
			Changed();
		};

		var row = section.Add( new PicassoPropertyRow( title, "" ) );
		if ( values.Count <= MostSegments )
		{
			row.AddClass( "stacked" );
			var segments = new PicassoSegmented();
			row.AddControl( segments );
			for ( int i = 0; i < values.Count; i++ ) segments.Add( values[i], i == 0 ? "Avatar" : labels[i], "", labels[i] );
			segments.Set( start, false );
			segments.Changed = pick;
			_segments.Add( segments );
			_segmentStarts.Add( start );
			return;
		}

		var dropdown = row.AddDropdown();
		for ( int i = 0; i < values.Count; i++ ) dropdown.Add( values[i], labels[i] );
		dropdown.Default = "";
		dropdown.Set( start, false );
		dropdown.Changed = pick;
		_dropdowns.Add( dropdown );
		_dropdownStarts.Add( start );
	}

	void Skin( PicassoPropertySection section, Model model )
	{
		var row = section.Add( new PicassoPropertyRow( "Skin tone", "" ) );
		var dropdown = row.AddDropdown();
		dropdown.Add( "", AvatarChoice );
		for ( int i = 0; i < model.MaterialGroupCount; i++ )
		{
			var name = model.GetMaterialGroupName( i );
			dropdown.Add( name, PicassoLabel.Words( name ) );
		}

		dropdown.Default = "";
		dropdown.Set( _looks.Look.Skin, false );
		_dropdowns.Add( dropdown );
		_dropdownStarts.Add( dropdown.Value );
		System.Action<string> pick = value =>
		{
			_looks.Look.Skin = value;
			Changed();
		};
		dropdown.Changed = pick;
	}

	// The face shapes, one folding section per region; the first starts open
	void Face( Sandbox.UI.Panel rows, List<PicassoFaceSlider> sliders )
	{
		string region = null;
		PicassoPropertySection section = null;
		foreach ( var slider in sliders )
		{
			if ( slider.Region != region )
			{
				section = rows.AddChild( new PicassoPropertySection( slider.Region, region is null && _sections.Count == 0 ) );
				_sections.Add( section );
				region = slider.Region;
			}

			var control = section.Add( new PicassoPropertyRow( slider.Label, FaceKind ) ).AddSlider();
			control.DisplayScale = 100f;
			control.Decimals = 0;
			control.Unit = "%";
			control.Set( _looks.Look.Morph( slider.Morphs[0] ), false );
			_sliders.Add( control );
			_sliderStarts.Add( control.Value );
			List<string> morphs = slider.Morphs;
			System.Action<float> set = weight =>
			{
				for ( int i = 0; i < morphs.Count; i++ ) _looks.Look.SetMorph( morphs[i], weight );
				Changed();
			};
			control.Changed = set;
		}
	}

	// Every control back to where it stood when the panel opened, written to your look as if you had set it
	void Revert()
	{
		_reverting = true;
		for ( int i = 0; i < _sliders.Count; i++ ) _sliders[i].Set( _sliderStarts[i], true );
		for ( int i = 0; i < _dropdowns.Count; i++ ) _dropdowns[i].Set( _dropdownStarts[i], true );
		for ( int i = 0; i < _segments.Count; i++ ) _segments[i].Set( _segmentStarts[i], true );
		_reverting = false;
		_revert.RemoveClass( "shown" );
	}

	void Changed()
	{
		_unsaved = true;
		_changedAt = RealTime.Now;
		if ( !_reverting ) _revert.AddClass( "shown" );
	}

	public override void Tick()
	{
		base.Tick();
		if ( _unsaved && RealTime.Now - _changedAt > SaveDelaySeconds ) SaveNow();

		var typed = _search.Text ?? "";
		if ( typed == _typed ) return;
		_typed = typed;
		var query = typed.Trim().ToLowerInvariant();
		foreach ( var section in _sections ) section.Filter( query );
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
