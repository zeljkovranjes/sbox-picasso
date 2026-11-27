/// <summary>
/// Publishing, as a modal wizard (M) with a stepper:
/// 1. Details: what kind, which of your things, its name and description (with counters);
/// 2. Preview: try it on your character, see what's inside and its code;
/// 3. Publish: a last look, then Publish; the host's answer shows here (published, or why not, with a way back).
/// Also the edit dialog for a share of yours (<see cref="Edit"/>). Lives in the modal's body and ticks there.
/// </summary>
public sealed class PicassoWorkshopPublish : Sandbox.UI.Panel
{
	PicassoWorkshopPage _page;
	const string StyleSheetPath = "/Code/Features/Workshop/PicassoWorkshopPage.scss";
	PicassoWorkshopSystem _workshop;
	PicassoWorkshopApply _apply;
	PicassoOutfitSystem _outfits;
	PicassoEffectsSystem _effects;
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
	bool _published;

	/// <summary>Opens the wizard on <paramref name="kind"/> ("" for the first) and <paramref name="choice"/> ("" for the first of it).</summary>
	public static void Open( PicassoWorkshopPage page, string kind, string choice )
	{
		var modal = PicassoModal.Open( page, "m", "Publish", "To everyone on this server" );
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
		if ( share.Held && !share.ReportsCleared ) form.AddChild( new Sandbox.UI.Label( "Saving clears its reports once and lists it again." ) ).AddClass( "ws-message" );
		System.Action cancel = modal.Close;
		modal.AddAction( "Cancel", "secondary", cancel );
		System.Action save = () =>
		{
			workshop.Edit( share.Id, name.Text ?? "", description.Text ?? "" );
			modal.Close();
		};
		modal.AddAction( "Save", "primary", save );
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
		else if ( _rules.IsSkin( kind ) )
		{
			var targets = kind == PicassoShareRules.SkinKind ? _apply.SkinnedWeapons() : _apply.SkinnedCosmetics();
			foreach ( var key in targets )
				for ( int i = 0; i < _apply.SkinCount( key ); i++ ) Choice( key + "|" + i, _apply.TargetName( key ) + " · " + _apply.SkinName( key, i ) );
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
		if ( _rules.IsEffect( kind ) ) return _effects.EffectName( Index( choice ) );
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

	public override void Tick()
	{
		base.Tick();
		// What's typed is kept for the other steps; the buttons follow the name
		if ( _name is not null && _name.IsValid() && (_name.Text ?? "") != _nameText )
		{
			_nameText = _name.Text ?? "";
			ShowButtons( Why() );
		}
		if ( _description is not null && _description.IsValid() ) _descriptionText = _description.Text ?? "";

		if ( _workshop.Answers == _answersSeen ) return;
		_answersSeen = _workshop.Answers;
		if ( !_waiting || _workshop.Answer.EndsWith( "…" ) ) return;
		_waiting = false;
		_result = _workshop.Answer;
		_published = _result.StartsWith( "Published" );
		ShowStep();
	}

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
		_content.DeleteChildren( true );

		var why = Why();
		if ( _step == 0 ) Details( why );
		else if ( _step == 1 ) Preview( Draft() );
		else Review( Draft(), why );
		ShowButtons( why );
	}

	// Why it can't go on now; "" when it can
	string Why()
	{
		var draft = Draft();
		var why = draft is null ? "You have nothing of this kind to publish yet." : _rules.Refusal( draft );
		if ( draft is not null && why == "" && draft.Name == "" ) why = "Give it a name.";
		return why;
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
		foreach ( var each in PicassoWorkshopPage.Kinds )
		{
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
		var counter = _content.AddChild( new PicassoWorkshopCounter( _name, _description, _rules.NameLength, _rules.DescriptionLength ) );
		counter.AddClass( "ws-counter" );
		if ( _choiceValues.Count == 0 ) _content.AddChild( new Sandbox.UI.Label( why ) ).AddClass( "ws-message" );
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
		if ( draft.Target != "" ) what += " · " + _apply.TargetName( draft.Target );
		if ( draft.Model != "" ) what += " · " + _rules.NameOfPath( draft.Model );
		_content.AddChild( new Sandbox.UI.Label( what ) ).AddClass( "side-kind" );
		if ( draft.Description != "" ) _content.AddChild( new Sandbox.UI.Label( draft.Description ) ).AddClass( "ws-message" );
		_content.AddChild( new Sandbox.UI.Label( (draft.Item.Length + 1023) / 1024 + " KB of " + _rules.MostBytes( draft.Kind ) / 1024 + " KB" ) ).AddClass( "ws-counter" );
		var message = _result != "" ? _result : why != "" ? why : _waiting ? "Publishing…" : "Everyone on this server will see it, try it on and take a copy. You can unpublish or delete it later; copies players took stay theirs.";
		var label = _content.AddChild( new Sandbox.UI.Label( message ) );
		label.AddClass( "ws-message" );
		label.SetClass( "ok", _published );
		label.SetClass( "error", _result != "" && !_published );
	}
}
