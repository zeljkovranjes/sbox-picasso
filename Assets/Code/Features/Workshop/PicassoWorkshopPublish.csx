/// <summary>
/// Publishing, as a modal wizard (M) with a stepper:
/// 1. Details: what kind, which of your things, its name and description (with counters);
/// 2. Preview: try it on your character, see what's inside and its code;
/// 3. Publish: a last look, then Publish; the answer shows here in plain words: published (in review, usually within
///    an hour), already shared (with Open), "You can publish again in N min", "Publishing is paused until …".
/// Names, descriptions and the names and text inside what is published go through the courtesy word and link checks
/// (<see cref="PicassoTextCheck"/>, <see cref="PicassoLinks"/>); Next and Publish stay off while they flag them. While publishing is paused for your
/// account, the wizard says so from the start. Also the edit dialog for a share of yours (<see cref="Edit"/>). Lives in
/// the modal's body and ticks there.
/// </summary>
public sealed class PicassoWorkshopPublish : Sandbox.UI.Panel
{
	PicassoWorkshopPage _page;
	const string StyleSheetPath = "/Code/Features/Workshop/PicassoWorkshopPage.scss";
	PicassoWorkshopSystem _workshop;
	PicassoWorkshopApply _apply;
	PicassoOutfitSystem _outfits;
	PicassoEffectsSystem _effects;
	PicassoViewModelSystem _viewModels;
	PicassoShareRules _rules = new PicassoShareRules();
	PicassoWorkshopContents _contents = new PicassoWorkshopContents();
	PicassoWorkshopTryOn _tryOn;
	PicassoModal _modal;
	Sandbox.UI.Panel _steps;
	Sandbox.UI.Panel _content;
	Sandbox.UI.TextEntry _name;
	Sandbox.UI.TextEntry _description;
	PicassoButton _back;
	PicassoButton _next;
	int _step;
	int _answersSeen;
	bool _waiting;
	string _result = "";
	string _resultShare = "";
	bool _published;
	PicassoTextCheck _nameCheck;
	// While it sends: a thin bar and the workshop's words for where it got to
	Sandbox.UI.Panel _progress;
	Sandbox.UI.Panel _progressFill;
	Sandbox.UI.Label _progressText;
	int _sentShown = -1;
	string _statusShown = "";
	PicassoTextCheck _descriptionCheck;
	int _checksShown;
	// Why the names, text, code and paths inside the choice can't be published ("" when they can; read once per choice)
	string _itemRead = "";
	string _itemWhy = "";
	PicassoShareWritten _written = new PicassoShareWritten();

	/// <summary>Opens the wizard on <paramref name="kind"/> ("" for the first) and <paramref name="choice"/> ("" for the first of it).</summary>
	public static void Open( PicassoWorkshopPage page, string kind, string choice )
	{
		var modal = PicassoModal.Open( page, "m", "Publish", "For everyone who plays Picasso" );
		modal.Layer.ScrimCloses = false;
		var wizard = modal.Body.AddChild( new PicassoWorkshopPublish( page, modal ) );
		wizard.Start( kind, choice );
	}

	/// <summary>Opens the dialog to rename and redescribe your <paramref name="share"/>.</summary>
	public static void Edit( PicassoWorkshopPage page, PicassoShare share )
	{
		var workshop = page.Workshop;
		var modal = PicassoModal.Open( page, "m", "Edit", share.Name );
		modal.Layer.ScrimCloses = false;
		modal.StyleSheet.Load( StyleSheetPath );
		var form = modal.Body.AddChild<Sandbox.UI.Panel>( "ws-form" );
		var name = Field( form, "Name", share.Name, workshop.Rules.NameLength );
		var description = Field( form, "Description", share.Description, workshop.Rules.DescriptionLength );
		var counter = form.AddChild( new PicassoWorkshopCounter( name, description, workshop.Rules.NameLength, workshop.Rules.DescriptionLength ) );
		counter.AddClass( "ws-counter" );
		var nameCheck = form.AddChild( new PicassoTextCheck( name, page.Profanity ) );
		var descriptionCheck = form.AddChild( new PicassoTextCheck( description, page.Profanity ) );
		if ( share.Held && !share.ReportsCleared ) form.AddChild( new Sandbox.UI.Label( "Saving clears its reports once and lists it again." ) ).AddClass( "ws-message" );
		System.Action cancel = modal.Close;
		modal.AddAction( "Cancel", "secondary", cancel );
		System.Action save = () =>
		{
			// Read now, not after the pause: what is sent is what was checked
			if ( nameCheck.Read( name.Text ?? "" ) | descriptionCheck.Read( description.Text ?? "" ) ) return;
			if ( !workshop.Online )
			{
				workshop.Tell( workshop.OfflineReason + ": save once it's back." );
				return;
			}
			workshop.Edit( share.Id, name.Text ?? "", description.Text ?? "" );
			modal.Close();
		};
		var saveButton = modal.AddAction( "Save", "primary", save );
		System.Action<bool> flagged = f => saveButton.SetEnabled( !nameCheck.Flagged && !descriptionCheck.Flagged, nameCheck.Flagged ? nameCheck.Why : descriptionCheck.Why );
		if ( !workshop.Online ) saveButton.SetEnabled( false, workshop.OfflineReason );
		nameCheck.FlagChanged = flagged;
		descriptionCheck.FlagChanged = flagged;
		name.Focus();
	}

	static Sandbox.UI.TextEntry Field( Sandbox.UI.Panel form, string label, string text, int most )
	{
		form.AddChild( new Sandbox.UI.Label( label ) ).AddClass( "ws-field-label" );
		var field = form.AddChild( new Sandbox.UI.TextEntry() );
		field.AddClass( "picasso-field" );
		field.Text = text;
		field.MaxLength = most;
		return field;
	}

	public PicassoWorkshopPublish( PicassoWorkshopPage page, PicassoModal modal )
	{
		_page = page;
		_modal = modal;
		_workshop = page.Workshop;
		_apply = _workshop.Apply;
		var scene = Game.ActiveScene;
		_outfits = scene.GetSystem<PicassoOutfitSystem>();
		_effects = scene.GetSystem<PicassoEffectsSystem>();
		_viewModels = scene.GetSystem<PicassoViewModelSystem>();
		_tryOn = new PicassoWorkshopTryOn( _effects, _apply );
		_answersSeen = _workshop.Answers;
		// The modal lives on the menu's root, outside the page: it takes the workshop's styles itself
		modal.StyleSheet.Load( StyleSheetPath );
		AddClass( "ws-form" );

		_steps = AddChild<Sandbox.UI.Panel>( "ws-steps" );
		_content = AddChild<Sandbox.UI.Panel>( "ws-form" );

		System.Action back = () => GoTo( _step - 1 );
		_back = modal.AddAction( "Back", "secondary", back );
		System.Action next = Next;
		_next = modal.AddAction( "Next", "primary", next );
		System.Action closed = () => _tryOn.End();
		modal.Layer.Closed = closed;
	}

	void Start( string kind, string choice )
	{
		_kindValue = kind == "" ? PicassoShareRules.OutfitKind : kind;
		FillChoices( choice );
		GoTo( 0 );
	}

	public override void OnDeleted()
	{
		base.OnDeleted();
		_tryOn.End();
	}

	// What is picked and typed, kept across steps (each step builds its own controls)
	string _kindValue = "";
	string _choiceValue = "";
	string _nameText = "";
	string _descriptionText = "";
	List<string> _choiceValues = new List<string>();
	List<string> _choiceLabels = new List<string>();

	// ---- What can be published: your things of the kind picked, as choices

	void FillChoices( string pick )
	{
		_choiceValues.Clear();
		_choiceLabels.Clear();
		var kind = _kindValue;
		if ( kind == PicassoShareRules.OutfitKind )
		{
			Choice( "now", "What you wear now" );
			for ( int i = 0; i < _outfits.Outfits.Count; i++ ) Choice( "kept:" + i, _outfits.Outfits[i].Name );
		}
		else if ( _rules.IsEffect( kind ) )
		{
			for ( int i = 0; i < _effects.EffectCount; i++ ) Choice( i.ToString(), _effects.EffectName( i ) );
		}
		else if ( kind == PicassoShareRules.ViewModelKind )
		{
			for ( int i = 0; _viewModels is not null && i < _viewModels.SkinCount(); i++ ) Choice( i.ToString(), _viewModels.SkinName( i ) );
		}
		else if ( kind == PicassoShareRules.ViewModelEffectKind )
		{
			// Effects for the hands (or arms): the ones that can run on first-person arms
			for ( int i = 0; i < _effects.EffectCount; i++ )
			{
				var part = _effects.EffectPart( i );
				if ( part == "hands" || part == "arms" ) Choice( i.ToString(), _effects.EffectName( i ) );
			}
		}
		else if ( kind == PicassoShareRules.PoseKind )
		{
			var poses = Game.ActiveScene.GetSystem<PicassoPoseSystem>();
			for ( int i = 0; i < poses.Count; i++ ) Choice( i.ToString(), poses.NameAt( i ) );
		}
		else if ( kind == PicassoShareRules.StickerKind )
		{
			// Stickers publish from the Stickers tool (PicassoWorkshopStickers.Publish): the design it offered
			if ( PicassoWorkshopStickers.OfferedCode() != "" ) Choice( PicassoWorkshopStickers.OfferedChoice, PicassoWorkshopStickers.OfferedName() );
		}
		else if ( kind == PicassoShareRules.AnimationKind )
		{
			var hooks = _workshop.AnimationHooks;
			var names = hooks.NameAt;
			for ( int i = 0; names is not null && i < hooks.Saved(); i++ ) Choice( i.ToString(), names.Invoke( i ) );
		}
		else if ( kind == PicassoShareRules.EyesKind )
		{
			// The eyes in your look now (Customize's Eyes panel opens this with "yours")
			var look = Game.ActiveScene.GetSystem<PicassoLookSystem>();
			if ( look is not null && look.ExportEyes() != "" ) Choice( "yours", "Your eyes now" );
		}
		else if ( _rules.IsSkin( kind ) )
		{
			var targets = kind == PicassoShareRules.SkinKind ? _apply.SkinnedWeapons() : _apply.SkinnedCosmetics();
			foreach ( var key in targets )
				for ( int i = 0; i < _apply.SkinCount( key ); i++ ) Choice( key + "|" + i, _apply.TargetName( key ) + ": " + _apply.SkinName( key, i ) );
		}
		else if ( _apply.HasWeapons )
		{
			for ( int i = 0; i < _apply.FinishCount(); i++ ) Choice( i.ToString(), _apply.FinishName( i ) );
		}
		_choiceValue = _choiceValues.Contains( pick ) ? pick : _choiceValues.Count > 0 ? _choiceValues[0] : "";
		_nameText = ChoiceName();
	}

	void Choice( string value, string label )
	{
		_choiceValues.Add( value );
		_choiceLabels.Add( label );
	}

	string ChoiceName()
	{
		var kind = _kindValue;
		var choice = _choiceValue;
		if ( choice == "" || choice == "now" ) return "";
		if ( kind == PicassoShareRules.OutfitKind )
		{
			var kept = Index( choice.Substring( 5 ) );
			return kept >= 0 && kept < _outfits.Outfits.Count ? _outfits.Outfits[kept].Name : "";
		}
		if ( _rules.IsEffect( kind ) || kind == PicassoShareRules.ViewModelEffectKind ) return _effects.EffectName( Index( choice ) );
		if ( kind == PicassoShareRules.ViewModelKind ) return _viewModels is null ? "" : _viewModels.SkinName( Index( choice ) );
		if ( kind == PicassoShareRules.PoseKind ) return Game.ActiveScene.GetSystem<PicassoPoseSystem>().NameAt( Index( choice ) );
		if ( kind == PicassoShareRules.StickerKind ) return PicassoWorkshopStickers.OfferedName();
		if ( kind == PicassoShareRules.EyesKind ) return "";
		if ( kind == PicassoShareRules.AnimationKind )
		{
			var names = _workshop.AnimationHooks.NameAt;
			return names is null ? "" : names.Invoke( Index( choice ) );
		}
		if ( _rules.IsSkin( kind ) )
		{
			var bar = choice.LastIndexOf( '|' );
			return _apply.SkinName( choice.Substring( 0, bar ), Index( choice.Substring( bar + 1 ) ) );
		}
		return _apply.FinishName( Index( choice ) );
	}

	static int Index( string text )
	{
		var number = 0;
		if ( text == "" ) return -1;
		for ( int i = 0; i < text.Length; i++ )
		{
			if ( text[i] < '0' || text[i] > '9' ) return -1;
			number = number * 10 + (text[i] - '0');
		}
		return number;
	}

	// The share the choice would be (no item), and its item; null when there's nothing to publish
	PicassoShare Draft()
	{
		var kind = _kindValue;
		var choice = _choiceValue;
		if ( choice == "" ) return null;
		var share = new PicassoShare();
		share.Id = "publishing";
		share.Kind = kind;
		share.Name = _rules.Name( _nameText );
		share.Description = _rules.Description( _descriptionText );
		share.Author = _workshop.Me;
		if ( kind == PicassoShareRules.OutfitKind )
		{
			PicassoOutfit outfit;
			if ( choice == "now" ) outfit = _outfits.Capture( share.Name );
			else
			{
				var kept = Index( choice.Substring( 5 ) );
				if ( kept < 0 || kept >= _outfits.Outfits.Count ) return null;
				outfit = _outfits.Outfits[kept];
			}
			if ( outfit is null ) return null;
			share.Model = outfit.Model;
			share.Item = Json.Serialize( outfit );
		}
		else if ( _rules.IsEffect( kind ) )
		{
			var index = Index( choice );
			share.Part = _effects.EffectPart( index );
			share.Item = _effects.ExportEffect( index );
			if ( kind == PicassoShareRules.WeaponEffectKind ) share.Target = _apply.HasWeapons ? _apply.HeldWeapon() : "";
		}
		else if ( kind == PicassoShareRules.ViewModelKind )
		{
			if ( _viewModels is null ) return null;
			var index = Index( choice );
			share.Item = _viewModels.ExportSkin( index );
			share.Target = _viewModels.SkinArmsModel( index );
		}
		else if ( kind == PicassoShareRules.ViewModelEffectKind )
		{
			if ( _viewModels is null ) return null;
			share.Item = _viewModels.ExportEffect( Index( choice ) );
			share.Part = "hands";
		}
		else if ( kind == PicassoShareRules.PoseKind )
		{
			// The pose as kept, picture included; its model is the one it was made on (the server reads it from the item)
			var poses = Game.ActiveScene.GetSystem<PicassoPoseSystem>();
			share.Item = poses.Export( Index( choice ) );
			if ( share.Item == "" ) return null;
			var pose = PicassoWorkshopContents.ReadPose( share.Item );
			if ( pose is null ) return null;
			share.Model = pose.Model;
			share.Items = string.Join( "|", pose.Mounts );
		}
		else if ( kind == PicassoShareRules.StickerKind ) share.Item = PicassoWorkshopStickers.OfferedCode();
		else if ( kind == PicassoShareRules.EyesKind )
		{
			var look = Game.ActiveScene.GetSystem<PicassoLookSystem>();
			share.Item = look is null ? "" : look.ExportEyes();
			if ( share.Item == "" ) return null;
		}
		else if ( kind == PicassoShareRules.AnimationKind )
		{
			// Its code as kept, and the character it was made on ("" for any)
			var hooks = _workshop.AnimationHooks;
			var code = hooks.CodeAt;
			var model = hooks.ModelAt;
			if ( code is null ) return null;
			share.Item = code.Invoke( Index( choice ) ) ?? "";
			share.Model = model is null ? "" : model.Invoke( Index( choice ) ) ?? "";
			if ( share.Item == "" ) return null;
		}
		else if ( _rules.IsSkin( kind ) )
		{
			var bar = choice.LastIndexOf( '|' );
			share.Target = choice.Substring( 0, bar );
			share.Item = _apply.ExportSkin( share.Target, Index( choice.Substring( bar + 1 ) ) );
		}
		else share.Item = _apply.ExportFinish( Index( choice ) );
		return share;
	}

	// ---- Steps

	void GoTo( int step )
	{
		if ( step < 0 ) return;
		if ( step != 1 ) _tryOn.End();
		_step = step;
		_result = "";
		_published = false;
		ShowStep();
	}

	void Next()
	{
		if ( _published )
		{
			_modal.Close();
			return;
		}
		if ( _step < 2 )
		{
			GoTo( _step + 1 );
			return;
		}
		var draft = Draft();
		if ( draft is null ) return;
		_waiting = true;
		_answersSeen = _workshop.Answers;
		_workshop.Publish( draft.Kind, draft.Model, draft.Target, draft.Part, draft.Name, draft.Description, draft.Item );
	}

	// Whether the workshop was online when the buttons were last set
	bool _onlineShown = true;

	public override void Tick()
	{
		base.Tick();
		_tryOn.Follow();
		ShowProgress();
		// Offline or back: Next and Publish follow
		if ( _workshop.Online != _onlineShown )
		{
			_onlineShown = _workshop.Online;
			ShowButtons( Why() );
		}
		// What's typed is kept for the other steps; the buttons follow the name
		if ( _name is not null && _name.IsValid() && (_name.Text ?? "") != _nameText )
		{
			_nameText = _name.Text ?? "";
			ShowButtons( Why() );
		}
		if ( _description is not null && _description.IsValid() ) _descriptionText = _description.Text ?? "";
		var checks = (_nameCheck is null ? 0 : _nameCheck.Changes) + (_descriptionCheck is null ? 0 : _descriptionCheck.Changes);
		if ( checks != _checksShown )
		{
			_checksShown = checks;
			ShowButtons( Why() );
		}

		if ( _workshop.Answers == _answersSeen ) return;
		_answersSeen = _workshop.Answers;
		if ( !_waiting || _workshop.Answer.EndsWith( "…" ) ) return;
		_waiting = false;
		_result = _workshop.Answer;
		_resultShare = _workshop.AnswerShare ?? "";
		_published = Succeeded( _result );
		ShowStep();
		// After the step is made again, so the light crosses what you see
		if ( !_published ) return;
		PicassoMotion.Sweep( _content );
		PicassoUiSound.Confirm();
	}

	void ShowProgress()
	{
		if ( _progress is null || !_progress.IsValid() ) return;
		var sent = _workshop.PublishSent;
		var status = _workshop.PublishStatus;
		if ( sent == _sentShown && status == _statusShown ) return;
		_sentShown = sent;
		_statusShown = status;
		var total = _workshop.PublishTotal;
		_progress.SetClass( "hidden", !_waiting || status == "" );
		_progressFill.Style.Width = Sandbox.UI.Length.Percent( total > 0 ? 100f * sent / total : 0f );
		_progressText.Text = status;
	}

	/// <summary>Whether the workshop's answer to a publish says it went in (published, or in review until it's checked).</summary>
	public static bool Succeeded( string answer ) => answer.StartsWith( "Published" ) || answer.IndexOf( "is in review" ) >= 0;

	void ShowStep()
	{
		_steps.DeleteChildren( true );
		var titles = new string[] { "Details", "Preview", "Publish" };
		for ( int i = 0; i < titles.Length; i++ )
		{
			var cell = _steps.AddChild<Sandbox.UI.Panel>( "ws-step" );
			cell.SetClass( "on", i == _step );
			cell.SetClass( "done", i < _step );
			cell.AddChild( new Sandbox.UI.Label( (i + 1).ToString() ) ).AddClass( "number" );
			cell.AddChild( new Sandbox.UI.Label( titles[i] ) );
		}

		_name = null;
		_description = null;
		_nameCheck = null;
		_descriptionCheck = null;
		_content.DeleteChildren( true );

		// The step's fields first, so the reason reads their checks
		if ( _step == 0 ) Details( "" );
		var why = Why();
		if ( _step == 0 && _choiceValues.Count == 0 ) _content.AddChild( new Sandbox.UI.Label( why ) ).AddClass( "ws-message" );
		if ( _workshop.PublishPaused && _step < 2 )
		{
			var paused = _content.AddChild( new Sandbox.UI.Label( Paused() ) );
			paused.AddClass( "ws-message" );
			paused.AddClass( "error" );
		}
		if ( _step == 1 ) Preview( Draft() );
		else if ( _step == 2 ) Review( Draft(), why );
		ShowButtons( why );
	}

	// Why it can't go on now; "" when it can
	string Why()
	{
		if ( !_workshop.Online ) return _workshop.OfflineReason + ": publish once it's back.";
		if ( _workshop.PublishPaused ) return Paused();
		var draft = Draft();
		// A skin's export is empty only when it is too big with what it carries (its effects' scripts, its sticker designs)
		var why = draft is null ? "You have nothing of this kind to publish yet."
			: _rules.IsSkin( draft.Kind ) && draft.Item == "" ? "It's too big to publish: its code, effects and sticker designs come to more than " + _apply.MostSkin + " characters."
			: _rules.Refusal( draft );
		if ( draft is not null && why == "" && draft.Name == "" ) why = "Give it a name.";
		if ( why == "" && _nameCheck is not null && _nameCheck.Flagged ) why = _nameCheck.Why;
		if ( why == "" && _descriptionCheck is not null && _descriptionCheck.Flagged ) why = _descriptionCheck.Why;
		if ( why == "" && (_page.Profanity.Flags( draft.Name ) || _page.Profanity.Flags( draft.Description )) ) why = PicassoTextCheck.Message;
		if ( why == "" && (_page.Links.Flags( draft.Name ) || _page.Links.Flags( draft.Description )) ) why = PicassoLinks.Message;
		if ( why == "" ) why = ItemWhy( draft );
		return why;
	}

	// The account's pause, in the server's words when it said them
	string Paused()
	{
		var answer = _workshop.Answer ?? "";
		return answer.StartsWith( "Publishing is paused" ) ? answer : "Publishing is paused for your account for now.";
	}

	string ItemWhy( PicassoShare draft )
	{
		var key = _kindValue + "/" + _choiceValue;
		if ( key == _itemRead ) return _itemWhy;
		_itemRead = key;
		var item = draft.Item ?? "";
		// A pose's props name their game as "mount://hl2/models/…" (paths checked by the pose limits): not a link
		// and its picture's base64 is no text to read
		if ( _kindValue == PicassoShareRules.PoseKind ) item = PicassoWorkshopContents.LinkText( item );
		_itemWhy = Profane( item ) ? "Change this before publishing: a name or text inside it contains a word that isn't allowed."
			: _page.Links.FlagsItem( item ) ? PicassoLinks.Message
			: "";
		return _itemWhy;
	}

	// Only what a player wrote inside the item, as the server reads it: paint and pictures' base64 are no words
	bool Profane( string item )
	{
		foreach ( var text in _written.Read( item ) )
			if ( _page.Profanity.Flags( text ) ) return true;
		return false;
	}

	void ShowButtons( string why )
	{
		_back.SetEnabled( _step > 0 && !_published, "This is the first step" );
		_next.Text = _published ? "Done" : _step < 2 ? "Next" : "Publish";
		_next.SetEnabled( _published || why == "", why );
	}

	void Details( string why )
	{
		var kind = new PicassoDropdown();
		for ( int i = 0; i < PicassoWorkshopPage.KindCount; i++ )
		{
			var each = PicassoWorkshopPage.KindAt( i );
			var label = _rules.KindName( each, false );
			kind.Add( each, char.ToUpperInvariant( label[0] ) + label.Substring( 1 ) );
		}
		kind.Set( _kindValue, false );
		System.Action<string> kindPicked = k =>
		{
			_kindValue = k;
			FillChoices( "" );
			ShowStep();
		};
		kind.Changed = kindPicked;
		Labelled( "What", kind );

		var choice = new PicassoDropdown();
		for ( int i = 0; i < _choiceValues.Count; i++ ) choice.Add( _choiceValues[i], _choiceLabels[i] );
		choice.Set( _choiceValue, false );
		System.Action<string> choicePicked = c =>
		{
			_choiceValue = c;
			_nameText = ChoiceName();
			ShowStep();
		};
		choice.Changed = choicePicked;
		Labelled( "Which", choice );

		_name = new Sandbox.UI.TextEntry();
		_name.AddClass( "picasso-field" );
		_name.MaxLength = _rules.NameLength;
		_name.Placeholder = "What it's called";
		_name.Text = _nameText;
		Labelled( "Name", _name );
		_description = new Sandbox.UI.TextEntry();
		_description.AddClass( "picasso-field" );
		_description.MaxLength = _rules.DescriptionLength;
		_description.Placeholder = "One line on what it is (optional)";
		_description.Text = _descriptionText;
		Labelled( "Description", _description );
		_nameCheck = _content.AddChild( new PicassoTextCheck( _name, _page.Profanity ) );
		_descriptionCheck = _content.AddChild( new PicassoTextCheck( _description, _page.Profanity ) );
		var counter = _content.AddChild( new PicassoWorkshopCounter( _name, _description, _rules.NameLength, _rules.DescriptionLength ) );
		counter.AddClass( "ws-counter" );
		if ( _kindValue == PicassoShareRules.WeaponEffectKind ) _content.AddChild( new Sandbox.UI.Label( _apply.HasWeapons && _apply.HeldWeapon() != "" ? "It's listed for the " + _apply.TargetName( _apply.HeldWeapon() ) + " you hold." : "Hold a weapon to list it for that weapon." ) ).AddClass( "ws-message" );
	}

	void Labelled( string label, Sandbox.UI.Panel control )
	{
		var row = _content.AddChild( new PicassoPropertyRow( label, "publish" ) );
		row.AddControl( control );
	}

	void Preview( PicassoShare draft )
	{
		if ( draft is null || draft.Item == "" ) return;
		var buttons = _content.AddChild<Sandbox.UI.Panel>( "ws-review" );
		var trying = _tryOn.Showing != "";
		System.Action toggle = () =>
		{
			if ( _tryOn.Showing != "" ) _tryOn.End();
			else _workshop.Tell( _tryOn.Start( draft, draft.Item ) );
			ShowStep();
		};
		buttons.AddChild( new PicassoButton( trying ? "Stop trying on" : "Try it on", "secondary", toggle ) );
		var inside = _content.AddChild( new PicassoPropertySection( "What's inside", true ) );
		foreach ( var line in _contents.Details( draft, draft.Item, _apply ) ) inside.Content.AddChild( new Sandbox.UI.Label( line ) ).AddClass( "detail" );
		var code = _contents.Code( draft, draft.Item );
		var section = _content.AddChild( new PicassoPropertySection( "Code", false ) );
		var box = section.Content.AddChild<Sandbox.UI.Panel>( "side-code" );
		box.AddChild( new Sandbox.UI.Label( code == "" ? "No code in it." : code ) ).AddClass( "code-text" );
	}

	void Review( PicassoShare draft, string why )
	{
		if ( draft is null ) return;
		_content.AddChild( new Sandbox.UI.Label( draft.Name ) ).AddClass( "side-name" );
		var what = _rules.KindName( draft.Kind, false );
		if ( draft.Target != "" ) what += ", " + _apply.TargetName( draft.Target );
		if ( draft.Model != "" ) what += ", " + _rules.NameOfPath( draft.Model );
		_content.AddChild( new Sandbox.UI.Label( what ) ).AddClass( "side-kind" );
		if ( draft.Description != "" ) _content.AddChild( new Sandbox.UI.Label( draft.Description ) ).AddClass( "ws-message" );
		_content.AddChild( new Sandbox.UI.Label( (draft.Item.Length + 1023) / 1024 + " KB of " + _rules.MostBytes( draft.Kind ) / 1024 + " KB" ) ).AddClass( "ws-counter" );
		var message = _result != "" ? _result : why != "" ? why : _waiting ? "Publishing…" : "Everyone will see it once it's checked (usually within an hour), try it on and take a copy. You can unpublish or delete it later; copies players took stay theirs.";
		var label = _content.AddChild( new Sandbox.UI.Label( message ) );
		label.AddClass( "ws-message" );
		label.SetClass( "ok", _published );
		label.SetClass( "error", _result != "" && !_published );
		_progress = _content.AddChild<Sandbox.UI.Panel>( "ws-progress" );
		var track = _progress.AddChild<Sandbox.UI.Panel>( "bar-track" );
		_progressFill = track.AddChild<Sandbox.UI.Panel>( "bar-fill" );
		_progressText = _progress.AddChild( new Sandbox.UI.Label( "" ) );
		_progressText.AddClass( "ws-counter" );
		System.Action cancel = () =>
		{
			_workshop.CancelPublish();
			_waiting = false;
			ShowStep();
		};
		_progress.AddChild( new PicassoButton( "Stop sending", "ghost", cancel ) );
		_sentShown = -1;
		_statusShown = "";
		_progress.SetClass( "hidden", true );
		if ( _published ) _content.AddChild( new Sandbox.UI.Label( "It shows as “In review” in Your shares until it's checked, usually within an hour." ) ).AddClass( "ws-counter" );
		if ( _resultShare != "" && !_published )
		{
			var id = _resultShare;
			System.Action open = () =>
			{
				_modal.Close();
				_page.OpenShare( id );
			};
			_content.AddChild( new PicassoButton( "Open it", "secondary", open ) ).AddClass( "ws-open-existing" );
		}
	}
}
