/// <summary>
/// "Set a character": the host picks a player (suggested as they type, or on focus: every player here with their
/// avatar; or Everyone), a model for them (suggested as they type with the pictures the Models cards show: the
/// selector's recent, favourite and listed models; or browsed in the model selector; or a package ident / model path
/// typed), and parts of their appearance: look (theirs, original, or as set), cosmetics (theirs, none, as set), paint
/// (theirs or cleared), effects (theirs or off), with a reason they read. "Edit as code" opens their appearance in the
/// appearance-code IDE as them (nothing is tried on you); its Save sets the parts it wrote. It lasts until they leave
/// or it is given back. A large modal over the menu; Escape closes it, Set character is the primary action, bottom
/// right.
/// </summary>
public sealed class PicassoAdminForceDialog
{
	const string Theirs = "theirs";
	const string Original = "original";
	const string Cleared = "cleared";
	const string AsSet = "set";

	PicassoAdminNavigator _owner;
	PicassoModal _modal;
	string _player = "";
	string _connection = "";
	string _name = "";
	PicassoAdminModelPick _model;
	string[] _texts = new string[] { "", "", "", "" };
	List<PicassoSegmented> _parts = new List<PicassoSegmented>();
	PicassoSuggestField _picker;
	Sandbox.UI.Label _who;
	Sandbox.UI.Panel _modelPicture;
	Sandbox.UI.Label _modelName;
	PicassoSuggestField _modelField;
	PicassoTextField _reason;
	Sandbox.UI.Label _error;
	PicassoButton _set;
	PicassoButton _code;
	PicassoButton _giveBack;

	PicassoServerRulesSystem Server => _owner.Rules;
	Scene GameScene => _owner.GameScene;

	/// <summary>
	/// Opens the dialog over the menu <paramref name="anyPanel"/> is in, for <paramref name="player"/> (Steam id; ""
	/// for everyone, null to pick one) named <paramref name="name"/>.
	/// </summary>
	public static PicassoAdminForceDialog Open( Sandbox.UI.Panel anyPanel, PicassoAdminNavigator owner, string player, string name )
	{
		var dialog = new PicassoAdminForceDialog();
		dialog._owner = owner;
		dialog.Build( anyPanel, player, name );
		return dialog;
	}

	void Build( Sandbox.UI.Panel anyPanel, string player, string name )
	{
		_modal = PicassoModal.Open( anyPanel, "m", "Set a character", "Until they leave or you give it back. Nothing of theirs is changed." );
		_modal.AddClass( "admin-force" );
		_modal.Layer.ScrimCloses = false;
		var body = _modal.Body;

		// Who
		var whoRow = body.AddChild( new PicassoPropertyRow( "Player", "player" ) );
		whoRow.AddClass( "stacked" );
		_picker = new PicassoSuggestField( "A player here, by name" );
		_picker.KeepText = true;
		_picker.Empty = "Nobody here has that name";
		whoRow.AddControl( _picker );
		System.Action<string> asked = text => _picker.Show( text, _owner.SuggestPlayers( text ) );
		_picker.Asked = asked;
		System.Action<PicassoSuggestion> picked = user => Pick( user.Key, user.Name );
		_picker.Picked = picked;
		// A Steam id or profile link typed or pasted, then Enter
		System.Action<string> entered = text =>
		{
			var id = PicassoSteamIdText.Find( text );
			var connection = id == "" ? null : Server.Find( id );
			if ( connection is not null ) Pick( PicassoServerRulesSystem.SteamOf( connection ), connection.DisplayName ?? "" );
			else Say( id == "" ? "Pick a player from the list." : "Nobody with that Steam id is here." );
		};
		_picker.Entered = entered;
		System.Action pickEveryone = () => Pick( "", "Everyone" );
		var everyone = new PicassoButton( "Everyone", "ghost", pickEveryone );
		everyone.Tooltip = "Every player but you";
		whoRow.AddControl( everyone );
		_who = body.AddChild( new Sandbox.UI.Label( "" ) );
		_who.AddClass( "force-who" );

		// The model
		var modelRow = body.AddChild( new PicassoPropertyRow( "Model", "model" ) );
		modelRow.AddClass( "stacked" );
		var modelLine = modelRow.AddControl( new Sandbox.UI.Panel() );
		modelLine.AddClass( "force-model" );
		_modelPicture = modelLine.AddChild<Sandbox.UI.Panel>( "force-model-picture" );
		_modelName = modelLine.AddChild( new Sandbox.UI.Label( "" ) );
		_modelName.AddClass( "force-model-name" );
		PicassoText.Clip( _modelName );
		System.Action browseModels = Browse;
		var browse = modelLine.AddChild( new PicassoButton( "Browse", "secondary", browseModels ) );
		if ( Server.ModelPicker is null ) browse.SetEnabled( false, "The model selector isn't here: type a package ident or a model path" );
		System.Action theirOwn = () => SetModel( null );
		modelLine.AddChild( new PicassoButton( "Their own", "ghost", theirOwn ) );
		_modelField = new PicassoSuggestField( "Find a model by name, or type org.package or a model path" );
		_modelField.Limit( PicassoAdminModelRule.MostKey );
		_modelField.Empty = "No model you know matches: Browse finds more";
		modelRow.AddControl( _modelField );
		System.Action<string> modelAsked = text => _modelField.Show( text, _owner.SuggestModels( "any", text ) );
		_modelField.Asked = modelAsked;
		System.Action<PicassoSuggestion> modelPicked = item =>
		{
			var link = _owner.Models;
			var pick = item.Kind == "typed" || link is null ? null : link.PickByKey( item.Key );
			if ( pick is null ) UseTyped( item.Key );
			else SetModel( pick );
		};
		_modelField.Picked = modelPicked;
		System.Action<string> modelEntered = UseTyped;
		_modelField.Entered = modelEntered;

		// The parts of their appearance
		Part( body, "Look", "Their face, colours and finishes", new List<string> { Theirs, Original, AsSet }, new List<string> { "Theirs", "Original", "As set" } );
		Part( body, "Cosmetics", "What they wear", new List<string> { Theirs, Cleared, AsSet }, new List<string> { "Theirs", "None", "As set" } );
		Part( body, "Paint", "Body paint", new List<string> { Theirs, Cleared, AsSet }, new List<string> { "Theirs", "Cleared", "As set" } );
		Part( body, "Effects", "Worn effects", new List<string> { Theirs, Cleared, AsSet }, new List<string> { "Theirs", "Off", "As set" } );

		// Why
		var reasonRow = body.AddChild( new PicassoPropertyRow( "Reason", "reason" ) );
		reasonRow.AddClass( "stacked" );
		_reason = new PicassoTextField();
		_reason.AddClass( "picasso-field" );
		_reason.Placeholder = "Shown to them in their menu (optional)";
		_reason.MaxLength = PicassoAdminModelRule.MostReason;
		reasonRow.AddControl( _reason );

		_error = body.AddChild( new Sandbox.UI.Label( "" ) );
		_error.AddClass( "force-error" );
		_error.AddClass( "hidden" );

		System.Action giveBack = GiveBack;
		_giveBack = _modal.AddAction( "Give back", "destructive", giveBack );
		System.Action editAsCode = EditAsCode;
		_code = _modal.AddAction( "Edit as code", "secondary", editAsCode );
		System.Action apply = Apply;
		_set = _modal.AddAction( "Set character", "primary", apply );

		if ( player is null ) Pick( null, "" );
		else Pick( player, name );
	}

	void Part( Sandbox.UI.Panel body, string title, string hint, List<string> values, List<string> labels )
	{
		var row = body.AddChild( new PicassoPropertyRow( title, title.ToLowerInvariant() ) );
		row.SetHint( hint );
		var segments = new PicassoSegmented();
		for ( int i = 0; i < values.Count; i++ ) segments.Add( values[i], labels[i], "", "" );
		segments.Set( Theirs, false );
		row.AddControl( segments );
		_parts.Add( segments );
	}

	// Takes the player (null: none yet; "" everyone) and what is set on them now
	void Pick( string player, string name )
	{
		Say( "" );
		_player = player ?? "";
		_name = name ?? "";
		var chosen = player is not null;
		var connection = chosen && _player != "" ? Server.Find( _player ) : null;
		if ( chosen && _player != "" && connection is null )
		{
			Say( "They aren't here any more." );
			chosen = false;
		}
		_connection = connection is not null ? connection.Id.ToString() : "";
		_picker.Text = chosen ? _name : "";

		var force = chosen ? Server.Forces.Exactly( _player ) : null;
		var texts = chosen ? Server.ForcedTexts( _player ) : null;
		_model = null;
		if ( force is not null && force.HasModel )
		{
			_model = new PicassoAdminModelPick();
			_model.Source = force.ModelSource;
			_model.Ident = force.ModelIdent;
			_model.Model = force.ModelPath;
			_model.Kind = force.ModelKind;
			_model.Title = force.ModelTitle;
		}
		for ( int i = 0; i < 4; i++ )
		{
			_texts[i] = texts is not null && i < texts.Length ? texts[i] ?? "" : "";
			var set = force is not null && force.Sets( i );
			var value = !set ? Theirs : _texts[i] == "" ? (i == 0 ? Original : Cleared) : AsSet;
			_parts[i].Set( value, false );
		}
		_reason.Text = force is not null ? force.Reason ?? "" : "";

		if ( !chosen ) _who.Text = "Pick a player above, or Everyone.";
		else if ( _player == "" ) _who.Text = "Everyone but you, and everyone who joins. Their own choices come back when you give it back.";
		else
		{
			var wears = PicassoAdminPlayerLook.ModelOf( Server, GameScene, connection );
			_who.Text = _name + (wears is not null ? " wears " + wears.Name : "") + (force is not null ? ". Set now: " + force.Summary() : ".");
		}
		ShowModel();
		_set.SetEnabled( chosen, "Pick a player first" );
		_code.SetEnabled( chosen && _player != "", _player == "" && chosen ? "Edit as code is for one player at a time" : "Pick a player first" );
		_giveBack.SetEnabled( force is not null, "Nothing is set on them" );
	}

	void ShowModel()
	{
		_modelName.Text = _model is null ? "Their own" : _model.Name + (_model.Source == PicassoAdminModelRules.SourceMount ? " (" + PicassoAdminModelRule.GameOf( _model.Model.ToLowerInvariant() ) + ")" : _model.Source == PicassoAdminModelRules.SourceWorkshop ? " (sbox.game)" : "");
		var picture = _owner.ThumbOf( _model );
		_modelPicture.SetClass( "hidden", picture == "" );
		if ( picture != "" ) _modelPicture.Style.SetBackgroundImage( picture );
	}

	void SetModel( PicassoAdminModelPick pick )
	{
		_model = pick;
		ShowModel();
		Say( "" );
	}

	void Browse()
	{
		System.Action<PicassoAdminModelPick> chosen = pick => SetModel( pick );
		Server.PickModel( _player == "" ? "A model for everyone" : "A model for " + _name, chosen );
	}

	void UseTyped( string text )
	{
		if ( (text ?? "").Trim() == "" ) return;
		var pick = PicassoAdminModelPick.Typed( text );
		if ( pick is null )
		{
			Say( "That isn't a model you know, a package ident (org.name) or a model path (mount://game/models/name.vmdl). Links aren't taken." );
			return;
		}
		SetModel( pick );
	}

	// The parts chosen and their texts ("" clears; as set keeps the text the code gave)
	bool[] Parts()
	{
		var parts = new bool[4];
		for ( int i = 0; i < 4; i++ ) parts[i] = _parts[i].Value != Theirs;
		return parts;
	}

	string[] Texts()
	{
		var texts = new string[4];
		for ( int i = 0; i < 4; i++ ) texts[i] = _parts[i].Value == AsSet ? _texts[i] : "";
		return texts;
	}

	void Apply()
	{
		var why = Server.Edits.Force( _player, _connection, _name, _reason.Text, _model, Parts(), Texts() );
		if ( why != "" )
		{
			Say( why );
			return;
		}
		PicassoToasts.Show( _modal, (_player == "" ? "Everyone's" : _name + "'s") + " character is set", "ok", "", null );
		_modal.Close();
	}

	void GiveBack()
	{
		Server.Edits.Revert( _player, _name );
		PicassoToasts.Show( _modal, (_player == "" ? "Everyone has" : _name + " has") + " their own character back", "info", "", null );
		_modal.Close();
	}

	// Their appearance as code, as everyone sees it now; Save sets the four parts it wrote (and the model and reason chosen here)
	public void EditAsCode()
	{
		if ( _player == "" || _connection == "" ) return;
		var net = PicassoAdminPlayerLook.NetOf( GameScene, _connection );
		var body = PicassoAdminPlayerLook.BodyOf( GameScene, _connection );
		var target = new PicassoAppearanceCodeTarget();
		target.Name = _name;
		target.Body = body;
		target.Model = body is not null && body.Model is not null ? body.Model.ResourcePath ?? "" : "";
		if ( net is not null )
		{
			target.Look = net.Look ?? "";
			target.Cosmetics = net.Cosmetics ?? "";
			target.Paint = net.Paint ?? "";
			target.Effects = net.Effects ?? "";
		}
		var player = _player;
		var connection = _connection;
		var name = _name;
		var reason = _reason.Text;
		var model = _model;
		var server = Server;
		System.Action<PicassoAppearanceCodeTarget> saved = done =>
		{
			var parts = new bool[] { true, true, true, true };
			var texts = new string[] { done.Look, done.Cosmetics, done.Paint, done.Effects };
			server.Edits.Force( player, connection, name, reason, model, parts, texts );
		};
		target.Saved = saved;
		_modal.Close();
		var code = GameScene.GetSystem<PicassoAppearanceCodeSystem>();
		if ( code is not null ) code.OpenFor( target );
	}

	void Say( string text )
	{
		if ( _error is null ) return;
		_error.Text = text ?? "";
		_error.SetClass( "hidden", (text ?? "") == "" );
	}
}
