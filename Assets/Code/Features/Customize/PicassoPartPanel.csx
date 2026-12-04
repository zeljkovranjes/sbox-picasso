/// <summary>
/// The small panel a callout opens beside its part (every part but the Face, which is shaped on the face itself), read
/// from the worn model so it fits any player model (see <see cref="PicassoPartOptions"/>):
/// - header: the part's name, an undo icon once anything changed (back to how the part was when the panel opened),
///   the close icon (Esc);
/// - "Proportions": the part's body dials as sliders in percent (see <see cref="PicassoBodyDialRows"/>); the same dials
///   have handles on the body to drag (see <see cref="PicassoBodyHandles"/>);
/// - "Style": each body group the part owns, and the skin tone on the Torso, as tiles (rest on one to see it on your
///   character, click to keep it; see <see cref="PicassoChoiceTiles"/>);
/// - the face shapes by region, for a model whose face can't be shaped on the face itself;
/// - "Paint": the part's finish and colour, and matching another part's (see <see cref="PicassoPartPaint"/>);
/// - the Eyes part's side tools (<see cref="SideTools"/>, outside the panel): Eyes only, how you see them while you work.
/// Each section folds, remembered by its title. Every change shows at once and is saved once it settles.
/// </summary>
public sealed class PicassoPartPanel : Sandbox.UI.Panel
{
	const string StyleSheetPath = "/Code/Features/Customize/PicassoCustomize.scss";
	const string AvatarChoice = "Avatar";
	const string NoneChoice = "None";

	PicassoLookSystem _looks;
	PicassoBodyDialRows _rows;
	// Your look as the panel opened, for its undo; the save count then, to know when something changed
	string _opened;
	int _changesAtOpen;
	PicassoIconButton _revert;
	bool _revertShown;
	// The Eyes part: its rows, and the view it keeps (Eyes only or Eyes and body) with its side tool
	PicassoEyesRows _eyesRows;
	PicassoEyesView _view;
	bool _eyesOnly;
	PicassoIconButton _eyesOnlyTool;
	const string ViewMemory = "eyes/view";
	PicassoButton _publish;
	PicassoButton _save;
	bool _publishable = true;

	/// <summary>The part's body dials this model has bones for (their handles go on the body).</summary>
	public List<PicassoBodyDial> Dials { get; private set; } = new List<PicassoBodyDial>();

	/// <summary>Called by the close icon.</summary>
	public System.Action Closed { get; set; }

	/// <summary>The panel's side tools (the Eyes part's view), or null; its callout says which side stands away from the body.</summary>
	public PicassoSideTools SideTools { get; private set; }

	public PicassoPartPanel( PicassoCalloutPart part, PicassoPartOptions options, PicassoLookSystem looks, SkinnedModelRenderer body, PicassoCalloutParts parts )
	{
		_looks = looks;
		_rows = new PicassoBodyDialRows( looks );
		_opened = Json.Serialize( looks.Look );
		_changesAtOpen = looks.Changes;
		StyleSheet.Load( StyleSheetPath );
		AddClass( "picasso-part-panel" );

		var header = AddChild<Sandbox.UI.Panel>( "part-header" );
		PicassoText.Clip( header.AddChild( new Sandbox.UI.Label( part.Name ) ) ).AddClass( "part-title" );
		System.Action revert = Revert;
		_revert = header.AddChild( new PicassoIconButton( "undo", "Undo changes to the " + part.Name.ToLowerInvariant(), "", revert ) );
		_revert.AddClass( "part-revert" );
		System.Action close = () => { if ( Closed is not null ) Closed(); };
		header.AddChild( new PicassoIconButton( "close", "Close", "Esc", close ) );

		// The Eyes part: how you see them while you work, a side tool outside the panel
		var eyes = part.EditsEyes && PicassoEyesView.Supports( body );
		if ( eyes ) ViewSwitch();

		var rows = AddChild<Sandbox.UI.Panel>( "part-rows picasso-scroll" );
		var model = body.Model;
		if ( eyes ) _eyesRows = new PicassoEyesRows( looks, rows );

		var rig = looks.RigOf( model );
		if ( rig is not null )
			foreach ( var dial in looks.Dials.For( part.Name ) )
				if ( rig.TopOf( dial.Segments, 0 ) >= 0 ) Dials.Add( dial );
		if ( Dials.Count > 0 )
		{
			var shape = rows.AddChild( new PicassoPropertySection( "Proportions", true ) );
			foreach ( var dial in Dials ) _rows.Add( shape, dial ).SetTip( "Or drag its handle on the body" );
		}

		var groups = options.BodyGroups( part, model );
		var skin = options.HasSkin( part, model );
		if ( groups.Count > 0 || skin )
		{
			var style = rows.AddChild( new PicassoPropertySection( "Style", true ) );
			foreach ( var group in groups ) Group( style.Content, options, model, group, part.Name );
			if ( skin ) Skins( style.Content, model );
		}

		Face( rows, options.Face( part, body ) );

		if ( part.Paint != "" )
		{
			var paint = rows.AddChild( new PicassoPropertySection( "Paint", true ) );
			paint.Content.AddChild( new PicassoPartPaint( part, looks, parts ) );
		}

		// The Eyes part's one action: your eyes as a Workshop preset
		if ( eyes )
		{
			var footer = AddChild<Sandbox.UI.Panel>( "part-footer" );
			System.Action publish = () =>
			{
				var menu = Game.ActiveScene.GetAllComponents<PicassoMenu>().FirstOrDefault();
				if ( menu is not null ) menu.OpenPublish( "eyes", "yours" );
			};
			System.Action save = () =>
			{
				if ( _eyesRows is not null ) _eyesRows.Designs.SaveMine();
			};
			_save = footer.AddChild( new PicassoButton( "Save as preset", "secondary", save ) );
			_publish = footer.AddChild( new PicassoButton( "Publish eyes", "primary", publish ) );
		}

		if ( !rows.HasChildren )
		{
			var empty = rows.AddChild<Sandbox.UI.Panel>( "picasso-empty" );
			empty.AddChild( new Sandbox.UI.Label( "Nothing to change here" ) ).AddClass( "empty-title" );
			empty.AddChild( new Sandbox.UI.Label( "This model has no looks or proportions for this part." ) ).AddClass( "empty-text" );
		}
		PicassoMotion.Stagger( rows );
	}

	// "Eyes only" as a side tool (on: only the eyes; off: your whole character), remembered
	void ViewSwitch()
	{
		_view = new PicassoEyesView();
		_eyesOnly = PicassoUiMemory.Get( ViewMemory, "body" ) == "eyes";
		SideTools = PicassoSideTools.On( this );
		System.Action flip = () =>
		{
			ShowEyesOnly( !_eyesOnly );
			PicassoUiMemory.Set( ViewMemory, _eyesOnly ? "eyes" : "body" );
		};
		_eyesOnlyTool = SideTools.Add( "preview", "Eyes only: hide your body and everything you wear and hold while you work on the eyes", "", flip );
		_eyesOnlyTool.Active = _eyesOnly;
	}

	/// <summary>Whether the Eyes part shows the eyes alone now.</summary>
	public bool EyesOnly => _view is not null && _view.EyesOnly;

	/// <summary>Shows the eyes alone (true) or with the body, as its side tool does.</summary>
	public void ShowEyesOnly( bool eyesOnly )
	{
		_eyesOnly = eyesOnly;
		if ( _eyesOnlyTool is not null ) _eyesOnlyTool.Active = eyesOnly;
	}

	// A body group's looks as tiles under its name (a group named as the part itself, the citizen's Head, is its "Look")
	void Group( Sandbox.UI.Panel into, PicassoPartOptions options, Model model, string group, string partName )
	{
		var title = group.ToLowerInvariant() == partName.ToLowerInvariant() ? "Look" : PicassoLabel.Words( group );
		var values = new List<string>();
		var labels = new List<string>();
		values.Add( "" );
		labels.Add( AvatarChoice );
		foreach ( var bodyPart in model.BodyParts )
		{
			if ( bodyPart.Name != group ) continue;
			var index = 0;
			var none = -1;
			foreach ( var choice in bodyPart.Choices )
			{
				if ( options.Choices.Shows( choice.Name ) )
				{
					values.Add( index.ToString() );
					labels.Add( PicassoLabel.WordsWithout( choice.Name, group ) );
				}
				else if ( none < 0 ) none = index;
				index++;
			}
			// The group off the character, last
			if ( none >= 0 )
			{
				values.Add( none.ToString() );
				labels.Add( NoneChoice );
			}
		}

		System.Func<string> get = () =>
		{
			var picked = _looks.Look.BodyGroup( group );
			return picked < 0 ? "" : picked.ToString();
		};
		System.Action<string> set = value => _looks.Look.SetBodyGroup( group, value == "" ? -1 : int.Parse( value ) );
		Titled( into, title, new PicassoChoiceTiles( _looks, values, labels, get, set ) );
	}

	// The model's skins as tiles
	void Skins( Sandbox.UI.Panel into, Model model )
	{
		var values = new List<string>();
		var labels = new List<string>();
		values.Add( "" );
		labels.Add( AvatarChoice );
		for ( int i = 0; i < model.MaterialGroupCount; i++ )
		{
			var name = model.GetMaterialGroupName( i );
			values.Add( name );
			labels.Add( PicassoLabel.WordsWithout( name, "skin" ) );
		}

		System.Func<string> get = () => _looks.Look.Skin;
		System.Action<string> set = value => _looks.Look.Skin = value;
		Titled( into, "Skin tone", new PicassoChoiceTiles( _looks, values, labels, get, set ) );
	}

	// The face shapes (a model whose face can't be shaped on the face itself), one folding section per region, the
	// first open; sliders in percent
	void Face( Sandbox.UI.Panel rows, List<PicassoFaceSlider> sliders )
	{
		string region = null;
		PicassoPropertySection section = null;
		foreach ( var slider in sliders )
		{
			if ( slider.Region != region )
			{
				section = rows.AddChild( new PicassoPropertySection( slider.Region, region is null ) );
				region = slider.Region;
			}

			var control = section.Add( new PicassoPropertyRow( slider.Label, "face" ) ).AddSlider();
			control.DisplayScale = 100f;
			control.Decimals = 0;
			control.Unit = "%";
			control.Set( _looks.Look.Morph( slider.Morphs[0] ), false );
			List<string> morphs = slider.Morphs;
			System.Action<float> set = weight =>
			{
				for ( int i = 0; i < morphs.Count; i++ ) _looks.Look.SetMorph( morphs[i], weight );
				_looks.SaveSoon();
			};
			control.Changed = set;
		}
	}

	static void Titled( Sandbox.UI.Panel into, string title, Sandbox.UI.Panel tiles )
	{
		var block = into.AddChild<Sandbox.UI.Panel>( "style-block" );
		PicassoText.Clip( block.AddChild( new Sandbox.UI.Label( title ) ) ).AddClass( "style-title" );
		block.AddChild( tiles );
	}

	/// <summary>Your look back to how it was when the panel opened (the undo icon).</summary>
	public void Revert()
	{
		_looks.Wear( Json.Deserialize<PicassoLook>( _opened ) );
		_changesAtOpen = _looks.Changes;
	}

	public override void Tick()
	{
		base.Tick();
		_rows.Sync();
		if ( _eyesRows is not null ) _eyesRows.Sync();
		if ( _view is not null ) _view.Show( Game.ActiveScene.GetSystem<PicassoCharacterWatch>().Body, _eyesOnly );
		// Nothing to publish while the eyes are your avatar's
		if ( _publish is not null )
		{
			var eyesSet = _looks.Look.Eyes is not null && _looks.Look.Eyes.IsSet();
			if ( eyesSet != _publishable )
			{
				_publishable = eyesSet;
				_publish.SetEnabled( eyesSet, "Change your eyes first: they are your avatar's" );
				_save.SetEnabled( eyesSet, "Change your eyes first: they are your avatar's" );
			}
		}
		var changed = _looks.Changes != _changesAtOpen;
		if ( changed == _revertShown ) return;
		_revertShown = changed;
		_revert.SetClass( "shown", changed );
	}

	public override void OnDeleted()
	{
		base.OnDeleted();
		// Everything drawn again when the Eyes part closes, the page goes or the menu closes
		if ( _view is not null ) _view.Restore();
	}
}
