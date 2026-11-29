/// <summary>
/// Models: which player models players may wear here, like the Player Model Selector's server settings. On the left
/// the views; on the right the view picked:
/// - Allowed: where models may come from (all, only sbox.game, only mounted games, only those listed), animals, birds.
/// - Games: each mounted game with its logo and a switch (off turns every model of that game off).
/// - Turned off: what is turned off (games, models, sbox.game packages, organisations, tags), with their pictures,
///   searchable, 20 a page, each with "turn back on".
/// - Listed: what may be worn while only listed models are allowed.
/// - Add: turn off or list a game, a model, a package, an organisation or a tag: type a name and pick a suggestion
///   (with its picture), or browse in the model selector, with a reason players read.
/// The Models window's cards also carry a ban icon for the host. A change applies at once: players wearing what was
/// turned off go back to their own character.
/// </summary>
public sealed class PicassoAdminModelsScreen : PicassoAdminScreen
{
	const string AllowView = "allow";
	const string GamesView = "games";
	const string OffView = "off";
	const string ListedView = "listed";
	const string AddView = "add";

	PicassoAdminSegments _which;
	Sandbox.UI.Panel _allow;
	PicassoAdminSegments _mode;
	PicassoAdminSwitch _animals;
	PicassoAdminSwitch _birds;
	Sandbox.UI.Panel _add;
	PicassoAdminSegments _kind;
	PicassoSuggestField _find;
	Sandbox.UI.Panel _chosen;
	Sandbox.UI.Panel _chosenPicture;
	Sandbox.UI.Label _chosenName;
	string _key = "";
	PicassoTextField _title;
	PicassoTextField _reason;
	Sandbox.UI.Label _addError;
	Sandbox.UI.Panel _rows;
	PicassoAdminPager _pager;
	Sandbox.UI.Label _empty;
	int _page;
	string _query = "";
	PicassoAdminRows Kit;

	PicassoAdminNavigator Owner => Kit.Owner;
	PicassoServerRulesSystem Server => Kit.Server;
	PicassoAdminModelRules Models => Server.Rules.Models;

	public PicassoAdminModelsScreen( PicassoAdminNavigator owner )
	{
		Kit = new PicassoAdminRows( owner );
		AddClass( "admin-models" );
		AddClass( "split" );
		var side = AddChild<Sandbox.UI.Panel>( "server-side" );
		_which = side.AddChild( new PicassoAdminSegments() );
		_which.AddClass( "views" );
		_which.Add( AllowView, "Allowed", "Where models may come from, animals and birds" );
		_which.Add( GamesView, "Games", "Turn a mounted game's models off or on" );
		_which.Add( OffView, "Turned off", "What is turned off" );
		_which.Add( ListedView, "Listed", "What may be worn when only listed models are" );
		_which.Add( AddView, "Add", "Turn off or list a model, a game, a package, an organisation or a tag" );
		_which.Set( PicassoUiMemory.Get( "server/models/view", AllowView ) );
		System.Action<string> which = value =>
		{
			_page = 0;
			PicassoUiMemory.Set( "server/models/view", value );
			Refresh();
		};
		_which.Changed = which;
		PicassoAdminHelp.Add( side, "The default citizen is always allowed.", "The default citizen is always allowed: it is what a player turned away wears. You are never held to these rules. You can also ban a model from its card in the Models window." );

		var main = AddChild<Sandbox.UI.Panel>( "server-main picasso-scroll" );
		BuildAllow( main );
		BuildAdd( main );
		_rows = main.AddChild<Sandbox.UI.Panel>( "admin-list" );
		_empty = Kit.Note( main, "" );
		_pager = main.AddChild( new PicassoAdminPager() );
		System.Action<int> picked = page =>
		{
			_page = page;
			Refresh();
		};
		_pager.Picked = picked;
	}

	void BuildAllow( Sandbox.UI.Panel main )
	{
		_allow = main.AddChild<Sandbox.UI.Panel>( "admin-models-allow" );
		var section = _allow.AddChild( new PicassoPropertySection( "Models allowed", true ) );
		var modeRow = section.Add( new PicassoPropertyRow( "From", "from" ) );
		modeRow.AddClass( "stacked" );
		_mode = modeRow.AddChild( new PicassoAdminSegments() );
		_mode.Add( PicassoAdminModelRules.All, "All", "Any model: sbox.game, mounted games, the game's own" );
		_mode.Add( PicassoAdminModelRules.OnlyWorkshop, "sbox.game", "Only sbox.game packages" );
		_mode.Add( PicassoAdminModelRules.OnlyMounts, "Games", "Only models from mounted games" );
		_mode.Add( PicassoAdminModelRules.OnlyListed, "Listed", "Only what you list (see Listed)" );
		System.Action<string> mode = value => Server.Edits.SetModelMode( value );
		_mode.Changed = mode;
		modeRow.AddChild( new Sandbox.UI.Label( "Players turned away go back to their own character at once" ) ).AddClass( "row-hint" );

		System.Action<bool> animals = on => Server.Edits.SetCreatures( false, on );
		_animals = Kit.SwitchRow( section, "Animals", "Four-legged and other creature models", true, animals );
		System.Action<bool> birds = on => Server.Edits.SetCreatures( true, on );
		_birds = Kit.SwitchRow( section, "Birds", "Winged models", true, birds );
	}

	void BuildAdd( Sandbox.UI.Panel main )
	{
		_add = main.AddChild<Sandbox.UI.Panel>( "admin-models-add" );
		_add.AddChild( new Sandbox.UI.Label( "What" ) ).AddClass( "side-title" );
		_kind = _add.AddChild( new PicassoAdminSegments() );
		foreach ( var kind in PicassoAdminModelRule.Kinds() ) _kind.Add( kind, PicassoAdminModelRule.KindTitle( kind ), PicassoAdminModelRule.KeyHint( kind ) );
		_kind.Set( PicassoAdminModelRule.Model );
		System.Action<string> kindChanged = value =>
		{
			_find.Text = "";
			Choose( "", "" );
			_find.Close();
		};
		_kind.Changed = kindChanged;

		_find = _add.AddChild( new PicassoSuggestField( "Type a name, an ident or a path" ) );
		_find.KeepText = true;
		_find.Limit( PicassoAdminModelRule.MostKey );
		_find.Empty = "Nothing known matches: type its ident or path";
		System.Action<string> asked = text => _find.Show( text, Owner.SuggestModels( _kind.Value, text ) );
		_find.Asked = asked;
		System.Action<PicassoSuggestion> chosen = item => Choose( item.Key, item.Kind == "typed" ? "" : item.Name );
		_find.Picked = chosen;
		System.Action<string> entered = text => Choose( text, "" );
		_find.Entered = entered;

		_chosen = _add.AddChild<Sandbox.UI.Panel>( "admin-chosen" );
		_chosenPicture = _chosen.AddChild<Sandbox.UI.Panel>( "chosen-picture" );
		_chosenName = _chosen.AddChild( new Sandbox.UI.Label( "" ) );
		_chosenName.AddClass( "chosen-name" );
		PicassoText.Clip( _chosenName );

		_title = Field( _add, "Name to list it by (optional)", PicassoAdminModelRule.MostTitle );
		_reason = Field( _add, "Reason players read (optional)", PicassoAdminModelRule.MostReason );

		var buttons = _add.AddChild<Sandbox.UI.Panel>( "admin-add-buttons" );
		System.Action browse = Browse;
		var browseButton = buttons.AddChild( new PicassoButton( "Browse", "ghost", browse ) );
		if ( Server.ModelPicker is null ) browseButton.SetEnabled( false, "The model selector isn't here: type what to add" );
		System.Action list = () => Add( false );
		buttons.AddChild( new PicassoButton( "List", "secondary", list ) ).Tooltip = "May be worn while only listed models are allowed";
		System.Action off = () => Add( true );
		buttons.AddChild( new PicassoButton( "Turn off", "primary", off ) ).Tooltip = "Nobody but you may wear it here";
		_addError = _add.AddChild( new Sandbox.UI.Label( "" ) );
		_addError.AddClass( "admin-error" );
		_addError.AddClass( "hidden" );
		Choose( "", "" );
	}

	static PicassoTextField Field( Sandbox.UI.Panel parent, string placeholder, int most )
	{
		var field = parent.AddChild( new PicassoTextField() );
		field.AddClass( "picasso-field" );
		field.AddClass( "admin-field" );
		field.Placeholder = placeholder;
		field.MaxLength = most;
		return field;
	}

	// What Add will turn off or list: its key (as the rules keep it) and the name to list it by, with its picture
	void Choose( string key, string name )
	{
		_key = (key ?? "").Trim();
		if ( (name ?? "") != "" ) _title.Text = name;
		else if ( _key == "" ) _title.Text = "";
		_addError.SetClass( "hidden", true );
		var kind = _kind.Value;
		var normal = PicassoAdminModelRule.Normal( kind, _key );
		_chosen.SetClass( "hidden", normal == "" );
		if ( normal == "" ) return;
		var picture = Owner.RuleThumb( kind, normal );
		_chosenPicture.SetClass( "hidden", picture == "" );
		if ( picture != "" ) _chosenPicture.Style.SetBackgroundImage( picture );
		_chosenName.Text = PicassoAdminModelRule.KindTitle( kind ) + ": " + normal;
	}

	void Browse()
	{
		System.Action<PicassoAdminModelPick> picked = pick =>
		{
			var workshop = pick.Source == PicassoAdminModelRules.SourceWorkshop;
			_kind.Set( workshop ? PicassoAdminModelRule.Workshop : PicassoAdminModelRule.Model );
			_find.Text = pick.Name;
			Choose( workshop ? pick.Ident : pick.Model, pick.Name );
		};
		Server.PickModel( "A model to turn off or list", picked );
	}

	void Add( bool ban )
	{
		var kind = _kind.Value;
		var key = _key != "" ? _key : _find.Text;
		var why = ban ? Server.Edits.BanModel( kind, key, _title.Text, _reason.Text ) : Server.Edits.ListModel( kind, key, _title.Text );
		_addError.Text = why;
		_addError.SetClass( "hidden", why == "" );
		if ( why != "" ) return;
		var name = (_title.Text ?? "") != "" ? _title.Text : key.Trim().ToLowerInvariant();
		System.Action undo = () =>
		{
			if ( ban ) Server.Edits.UnbanModel( kind, key, name );
			else Server.Edits.UnlistModel( kind, key, name );
		};
		PicassoToasts.Show( this, (ban ? "Turned off " : "Listed ") + name, "ok", "Undo", undo );
		_find.Text = "";
		_reason.Text = "";
		Choose( "", "" );
	}

	public override bool Turn( int pages ) => _pager.Turn( pages );

	public override bool Back() => Kit.CloseDropdowns();

	public override void Search( string query )
	{
		if ( query == _query ) return;
		_query = query;
		_page = 0;
		Refresh();
	}

	public override void Refresh()
	{
		var view = _which.Value;
		_allow.SetClass( "hidden", view != AllowView );
		_add.SetClass( "hidden", view != AddView );
		_mode.Set( Models.Mode );
		_animals.Set( Models.Animals );
		_birds.Set( Models.Birds );

		_rows.DeleteChildren( true );
		var count = 0;
		var note = "";
		if ( view == GamesView )
		{
			count = Games();
			note = count > 0 ? "" : _query != "" ? "No games match \u201c" + _query + "\u201d." : "No mounted games found. Games named by what you turn off show here too.";
		}
		else if ( view == OffView )
		{
			count = Rules( Models.Bans, true );
			note = count > 0 ? "" : _query != "" ? "Nothing turned off matches \u201c" + _query + "\u201d." : "Nothing is turned off. Use Games or Add, or the ban icon on a card in the Models window.";
		}
		else if ( view == ListedView )
		{
			count = Rules( Models.Allowed, false );
			var mode = Models.Mode == PicassoAdminModelRules.OnlyListed ? "" : " The list counts only while Allowed is set to Listed.";
			note = count > 0 ? (mode == "" ? "" : mode.Trim()) : (_query != "" ? "Nothing listed matches \u201c" + _query + "\u201d." : "Nothing is listed. Use Add.") + mode;
		}
		_empty.Text = note;
		_empty.SetClass( "hidden", note == "" );
		var paged = view == OffView || view == ListedView || view == GamesView;
		_pager.SetClass( "hidden", !paged );
		if ( !paged ) _pager.Show( 0, 1 );
	}

	// Every game known (the selector's list and games named by bans), with its logo and a switch
	int Games()
	{
		var games = new List<PicassoAdminGame>();
		foreach ( var game in Server.Games )
			if ( game is not null && PicassoAdminModelRule.IsWord( game.Ident ) ) games.Add( game );
		foreach ( var rule in Models.Bans )
		{
			if ( rule.Kind != PicassoAdminModelRule.Game ) continue;
			var known = false;
			foreach ( var game in games )
				if ( game.Ident == rule.Key ) known = true;
			if ( known ) continue;
			var named = new PicassoAdminGame();
			named.Ident = rule.Key;
			named.Title = rule.Name;
			games.Add( named );
		}

		var shown = new List<PicassoAdminGame>();
		foreach ( var game in games )
			if ( _query == "" || (game.Title + " " + game.Ident).ToLowerInvariant().IndexOf( _query ) >= 0 ) shown.Add( game );
		_page = PicassoAdminPaging.Clamp( _page, shown.Count );
		var first = PicassoAdminPaging.First( _page );
		for ( int i = first; i < shown.Count && i < first + PicassoAdminPaging.PerPage; i++ ) GameRow( shown[i] );
		_pager.Show( _page, PicassoAdminPaging.Pages( shown.Count ) );
		return shown.Count;
	}

	void GameRow( PicassoAdminGame game )
	{
		var ban = Models.BanOf( PicassoAdminModelRule.Game, game.Ident );
		var title = (game.Title ?? "") != "" ? game.Title : game.Ident;
		var row = _rows.AddChild<Sandbox.UI.Panel>( "admin-row" );
		row.AddClass( "game-row" );
		var logo = row.AddChild<Sandbox.UI.Panel>( "game-logo" );
		if ( (game.Logo ?? "") != "" ) logo.Style.SetBackgroundImage( game.Logo );
		else logo.AddChild( new Sandbox.UI.Label( Initials( title ) ) ).AddClass( "game-initials" );
		var text = row.AddChild<Sandbox.UI.Panel>( "row-text" );
		text.AddChild( new Sandbox.UI.Label( title ) ).AddClass( "row-title" );
		text.AddChild( new Sandbox.UI.Label( ban is null ? game.Ident + ": allowed" : game.Ident + ": off" + (ban.Reason != "" ? ", " + ban.Reason : "") ) ).AddClass( "row-detail" );
		row.SetClass( "off", ban is not null );
		var toggle = row.AddChild( new PicassoAdminSwitch() );
		toggle.Set( ban is null );
		toggle.Tooltip = ban is null ? "Turn off every " + title + " model" : "Allow " + title + " models again";
		var ident = game.Ident;
		System.Action<bool> changed = on =>
		{
			if ( on ) Server.Edits.UnbanModel( PicassoAdminModelRule.Game, ident, title );
			else Server.Edits.BanModel( PicassoAdminModelRule.Game, ident, title, "" );
		};
		toggle.Changed = changed;
	}

	static string Initials( string title )
	{
		var words = (title ?? "").Split( ' ' );
		var initials = "";
		foreach ( var word in words )
			if ( word.Length > 0 && initials.Length < 2 ) initials += char.ToUpperInvariant( word[0] );
		return initials;
	}

	// A list of rules (bans or listed), searchable and paged, each with its picture and its undo
	int Rules( List<PicassoAdminModelRule> rules, bool bans )
	{
		var shown = new List<PicassoAdminModelRule>();
		foreach ( var rule in rules )
			if ( _query == "" || (rule.Name + " " + rule.Key + " " + rule.Reason).ToLowerInvariant().IndexOf( _query ) >= 0 ) shown.Add( rule );
		_page = PicassoAdminPaging.Clamp( _page, shown.Count );
		var first = PicassoAdminPaging.First( _page );
		for ( int i = first; i < shown.Count && i < first + PicassoAdminPaging.PerPage; i++ ) RuleRow( shown[i], bans );
		_pager.Show( _page, PicassoAdminPaging.Pages( shown.Count ) );
		return shown.Count;
	}

	void RuleRow( PicassoAdminModelRule rule, bool bans )
	{
		var detail = PicassoAdminModelRule.KindTitle( rule.Kind ) + ": " + rule.Key;
		if ( rule.Reason != "" ) detail += ", " + rule.Reason;
		detail += ", " + PicassoAdminDuration.Ago( rule.Since, Server.Now );
		var row = _rows.AddChild( new PicassoAdminListRow( "", Glyph( rule.Kind ), rule.Name, detail ) );
		row.ShowPicture( Owner.RuleThumb( rule.Kind, rule.Key ) );
		var kind = rule.Kind;
		var key = rule.Key;
		var name = rule.Name;
		System.Action undo = () =>
		{
			if ( bans ) Server.Edits.UnbanModel( kind, key, name );
			else Server.Edits.UnlistModel( kind, key, name );
		};
		row.AddAction( bans ? "restore" : "remove", bans ? "Turn it back on" : "Take it off the list", undo );
		System.Action menu = () =>
		{
			var context = Owner.NewMenu();
			context.Add( bans ? "Turn back on" : "Take off the list", true, undo );
		};
		row.MenuRequested = menu;
	}

	static string Glyph( string kind )
	{
		switch ( kind )
		{
			case "game": return "mounts";
			case "model": return "model-human";
			case "workshop": return "model-workshop";
			case "org": return "filter";
			case "tag": return "marker";
		}
		return "model-human";
	}
}
