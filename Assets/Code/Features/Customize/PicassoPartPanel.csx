/// <summary>
/// What a callout opens beside its part (every part but the Face, which is shaped on the face itself), read from the
/// worn model so it fits any player model (see <see cref="PicassoPartOptions"/>): a column of glass cards, each its own
/// panel with stage between them:
/// - the head card: the part's name, an undo icon once anything changed (back to how the part was when it opened), the
///   close icon (Esc);
/// - "Proportions": the part's body dials as sliders in percent (see <see cref="PicassoBodyDialRows"/>); the same dials
///   have handles on the body to drag (see <see cref="PicassoBodyHandles"/>);
/// - "Style": each body group the part owns as picture tiles (rest on one to see it on your character, click to keep
///   it; see <see cref="PicassoChoiceTiles"/>, pictures from <see cref="PicassoChoiceStills"/>);
/// - the face shapes by region, for a model whose face can't be shaped on the face itself;
/// - "Paint": the part's finish and colour, and matching another part's (see <see cref="PicassoPartPaint"/>).
/// The Eyes part has two views: its presets (a gallery, see <see cref="PicassoEyeDesignGrid"/>, with "Customise eyes"
/// under it) and Customise eyes (<see cref="PicassoEyesRows"/>: colour, iris, white and glow, trace and draw, then
/// "Save as preset" and "Publish eyes"), back to the presets with the back arrow or Escape; and its side tool outside
/// the column (<see cref="SideTools"/>): Eyes only, how you see them while you work.
/// Each card's section folds, remembered by its title. Every change shows at once and is saved once it settles. The
/// skin tone is the Body's (see <see cref="PicassoBodyDock"/>).
/// </summary>
public sealed class PicassoPartPanel : Sandbox.UI.Panel
{
	const string StyleSheetPath = "/Code/Features/Customize/PicassoCustomize.scss";
	const string AvatarChoice = "Avatar";
	const string NoneChoice = "None";

	PicassoLookSystem _looks;
	PicassoBodyDialRows _rows;
	string _partName;
	// Your look as the panel opened, for its undo; the save count then, to know when something changed
	string _opened;
	int _changesAtOpen;
	Sandbox.UI.Label _title;
	PicassoIconButton _back;
	PicassoIconButton _revert;
	bool _revertShown;
	// The column of cards (it scrolls) and the bottom card with the panel's actions
	Sandbox.UI.Panel _cards;
	Sandbox.UI.Panel _footer;
	// The Eyes part: which view, its editor, and the view it keeps (Eyes only or Eyes and body) with its side tool
	bool _eyes;
	bool _eyeEditor;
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
		_partName = part.Name;
		_rows = new PicassoBodyDialRows( looks );
		_opened = Json.Serialize( looks.Look );
		_changesAtOpen = looks.Changes;
		StyleSheet.Load( StyleSheetPath );
		AddClass( "picasso-part-panel" );

		var head = AddChild<Sandbox.UI.Panel>( "customize-panel part-head" );
		var header = head.AddChild<Sandbox.UI.Panel>( "part-header" );
		System.Action back = ShowEyePresets;
		_back = header.AddChild( new PicassoIconButton( "arrow-left", "Back to the presets", "Esc", back ) );
		_back.AddClass( "part-back" );
		_title = header.AddChild( new Sandbox.UI.Label( part.Name ) );
		_title.AddClass( "part-title" );
		PicassoText.Clip( _title );
		System.Action revert = Revert;
		_revert = header.AddChild( new PicassoIconButton( "undo", "Undo changes to the " + part.Name.ToLowerInvariant(), "", revert ) );
		_revert.AddClass( "part-revert" );
		System.Action close = () => { if ( Closed is not null ) Closed(); };
		header.AddChild( new PicassoIconButton( "close", "Close", "Esc", close ) );

		_cards = AddChild<Sandbox.UI.Panel>( "part-rows picasso-scroll" );
		_footer = AddChild<Sandbox.UI.Panel>( "customize-panel part-footer" );

		// The Eyes part: its presets first; how you see them while you work, a side tool outside the column
		_eyes = part.EditsEyes && PicassoEyesView.Supports( body );
		if ( _eyes )
		{
			ViewSwitch();
			ShowEyePresets();
			return;
		}

		_back.AddClass( "hidden" );
		_footer.AddClass( "hidden" );
		var model = body.Model;
		var rig = looks.RigOf( model );
		if ( rig is not null )
			foreach ( var dial in looks.Dials.For( part.Name ) )
				if ( rig.TopOf( dial.Segments, 0 ) >= 0 ) Dials.Add( dial );
		if ( Dials.Count > 0 )
		{
			var shape = Card( _cards, "Proportions", true );
			foreach ( var dial in Dials ) _rows.Add( shape, dial ).SetTip( "Or drag its handle on the body" );
		}

		var groups = options.BodyGroups( part, model );
		if ( groups.Count > 0 )
		{
			var style = Card( _cards, "Style", true );
			foreach ( var group in groups ) Group( style.Content, options, body, group, part.Name, groups.Count > 1 );
		}

		Face( _cards, options.Face( part, body ) );

		if ( part.Paint != "" )
		{
			var paint = Card( _cards, "Paint", true );
			paint.Content.AddChild( new PicassoPartPaint( part, looks, parts ) );
		}

		if ( !_cards.HasChildren )
		{
			var card = _cards.AddChild<Sandbox.UI.Panel>( "customize-panel part-card" );
			var empty = card.AddChild<Sandbox.UI.Panel>( "picasso-empty" );
			empty.AddChild( new Sandbox.UI.Label( "Nothing to change here" ) ).AddClass( "empty-title" );
			empty.AddChild( new Sandbox.UI.Label( "This model has no looks or proportions for this part." ) ).AddClass( "empty-text" );
		}
		PicassoMotion.Stagger( _cards );
	}

	/// <summary>
	/// A card of its own (a glass panel) at the end of <paramref name="into"/>, holding one folding section titled
	/// <paramref name="title"/> (open the first time when <paramref name="open"/>; remembered after).
	/// </summary>
	public static PicassoPropertySection Card( Sandbox.UI.Panel into, string title, bool open )
	{
		var card = into.AddChild<Sandbox.UI.Panel>( "customize-panel part-card" );
		return card.AddChild( new PicassoPropertySection( title, open ) );
	}

	/// <summary>Whether this is the Eyes part's panel.</summary>
	public bool EditsEyes => _eyes;

	/// <summary>Whether the Eyes part shows Customise eyes now (else its presets).</summary>
	public bool EyeEditor => _eyeEditor;

	/// <summary>The Eyes part's presets: a gallery, "Customise eyes" under it.</summary>
	public void ShowEyePresets()
	{
		if ( !_eyes ) return;
		_eyeEditor = false;
		_eyesRows = null;
		_publish = null;
		_save = null;
		_cards.DeleteChildren( true );
		_footer.DeleteChildren( true );
		_title.Text = _partName;
		_back.SetClass( "hidden", true );

		var card = _cards.AddChild<Sandbox.UI.Panel>( "customize-panel part-card eye-presets" );
		card.AddChild( new PicassoEyeDesignGrid( _looks ) );

		System.Action edit = ShowEyeEditor;
		var customise = _footer.AddChild( new PicassoButton( "Customise eyes", "primary", edit ) );
		customise.Tooltip = "Colour, iris, white and glow; trace an eye from a picture or draw one; save it as a preset or publish it";
		PicassoMotion.Stagger( _cards );
	}

	/// <summary>Customise eyes: the editor's cards, "Save as preset" and "Publish eyes".</summary>
	public void ShowEyeEditor()
	{
		if ( !_eyes ) return;
		_eyeEditor = true;
		_cards.DeleteChildren( true );
		_footer.DeleteChildren( true );
		_title.Text = "Customise eyes";
		_back.SetClass( "hidden", false );
		_eyesRows = new PicassoEyesRows( _looks, _cards );

		System.Action publish = () =>
		{
			var menu = Game.ActiveScene.GetAllComponents<PicassoMenu>().FirstOrDefault();
			if ( menu is not null ) menu.OpenPublish( "eyes", "yours" );
		};
		System.Action save = () =>
		{
			if ( _eyesRows is not null ) _eyesRows.SaveMine();
		};
		_save = _footer.AddChild( new PicassoButton( "Save as preset", "secondary", save ) );
		_save.Tooltip = "Keep these eyes in your presets (Yours, in the Eyes gallery)";
		_publish = _footer.AddChild( new PicassoButton( "Publish eyes", "primary", publish ) );
		_publish.Tooltip = "Share these eyes in the Workshop";
		// The buttons start enabled: the next tick sets them for your eyes
		_publishable = true;
		PicassoMotion.Stagger( _cards );
	}

	/// <summary>Escape inside the panel: from Customise eyes back to the presets (true); false lets the part close.</summary>
	public bool Back()
	{
		if ( !_eyeEditor ) return false;
		ShowEyePresets();
		return true;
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

	// A body group's looks as picture tiles (titled with the group's name when the part has more than one; a group named
	// as the part itself, the citizen's Head, is its "Look")
	void Group( Sandbox.UI.Panel into, PicassoPartOptions options, SkinnedModelRenderer body, string group, string partName, bool titled )
	{
		var model = body.Model;
		var path = model.ResourcePath ?? "";
		var values = new List<string>();
		var labels = new List<string>();
		var icons = new List<string>();
		// Each choice's value by its index, so the tiles ask for the picked one without making a string a frame
		var byChoice = new List<string>();
		values.Add( "" );
		labels.Add( AvatarChoice );
		icons.Add( "person" );
		foreach ( var bodyPart in model.BodyParts )
		{
			if ( bodyPart.Name != group ) continue;
			var index = 0;
			var none = -1;
			foreach ( var choice in bodyPart.Choices )
			{
				var value = index.ToString();
				byChoice.Add( value );
				if ( options.Choices.Shows( choice.Name ) )
				{
					values.Add( value );
					labels.Add( PicassoLabel.WordsWithout( choice.Name, group ) );
					icons.Add( "" );
				}
				else if ( none < 0 ) none = index;
				index++;
			}
			// The group off the character, last
			if ( none >= 0 )
			{
				values.Add( byChoice[none] );
				labels.Add( NoneChoice );
				icons.Add( "ban" );
			}
		}

		System.Func<string> get = () =>
		{
			var picked = _looks.Look.BodyGroup( group );
			if ( picked < 0 ) return "";
			return picked < byChoice.Count ? byChoice[picked] : picked.ToString();
		};
		System.Action<string> set = value => _looks.Look.SetBodyGroup( group, value == "" ? -1 : int.Parse( value ) );
		// Each look alone, in the skin you wear now
		var stills = _looks.ChoiceStills;
		var skin = body.MaterialGroup ?? "";
		System.Func<string, Texture> still = value => value == "" ? null : stills.Still( path, group, int.Parse( value ), skin );
		System.Func<string, bool> failed = value => value != "" && stills.Failed( path, group, int.Parse( value ), skin );
		var tiles = new PicassoChoiceTiles( _looks, values, labels, icons, still, failed, get, set );
		if ( !titled )
		{
			into.AddChild( tiles );
			return;
		}
		var title = group.ToLowerInvariant() == partName.ToLowerInvariant() ? "Look" : PicassoLabel.Words( group );
		Titled( into, title, tiles );
	}

	// The face shapes (a model whose face can't be shaped on the face itself), a card per region, the first open;
	// sliders in percent
	void Face( Sandbox.UI.Panel cards, List<PicassoFaceSlider> sliders )
	{
		string region = null;
		PicassoPropertySection section = null;
		foreach ( var slider in sliders )
		{
			if ( slider.Region != region )
			{
				section = Card( cards, slider.Region, region is null );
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
		// Nothing to save or publish while the eyes are your avatar's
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
