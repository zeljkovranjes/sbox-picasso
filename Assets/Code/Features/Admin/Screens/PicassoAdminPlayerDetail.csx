/// <summary>
/// One player's controls, beside the Players list (Escape picks nobody): their avatar and name, the model they wear
/// (its picture, as the Models cards show it) or what you set on them, and the common actions one click away (Set
/// character, Edit as code, Give character back, Reset look, Give everything back). Under them: what others see of
/// them and what they may do, each switched off for as long as "For" says and back on at any time; what they wear now,
/// to block one thing for them or for everyone; their work as an author; and hiding their effects or skins for you
/// alone. Everything here is an overlay kept by this server: their own saves never change.
/// </summary>
public sealed class PicassoAdminPlayerDetail : PicassoAdminScreen
{
	string _player;
	string _name;
	PicassoAdminSegments _duration;
	PicassoAdminListRow _head;
	Sandbox.UI.Panel _model;
	Sandbox.UI.Label _wears;
	PicassoButton _giveCharacter;
	PicassoButton _code;
	string _thumbShown = "-";
	List<PicassoPropertySection> _sections = new List<PicassoPropertySection>();
	// Parallel lists: iterating a Dictionary whose values are script objects is unavailable to scripts
	List<string> _switchKeys = new List<string>();
	List<PicassoAdminSwitch> _switches = new List<PicassoAdminSwitch>();
	Dictionary<string, Sandbox.UI.Label> _states = new Dictionary<string, Sandbox.UI.Label>();
	List<string> _kindKeys = new List<string>();
	List<PicassoAdminSwitch> _kinds = new List<PicassoAdminSwitch>();
	Sandbox.UI.Panel _worn;
	Sandbox.UI.Panel _author;
	PicassoAdminSwitch _hideEffects;
	PicassoAdminSwitch _hideSkins;
	PicassoAdminWorn _wornReader = new PicassoAdminWorn();
	PicassoAdminRows Kit;

	PicassoAdminNavigator Owner => Kit.Owner;
	PicassoServerRulesSystem Server => Kit.Server;
	PicassoAdminWorkshop Workshop => Owner.GameScene.GetSystem<PicassoAdminWorkshop>();

	public PicassoAdminPlayerDetail( PicassoAdminNavigator owner, string player, string name )
	{
		Kit = new PicassoAdminRows( owner );
		_player = player;
		_name = name;
		AddClass( "admin-detail" );

		_head = AddChild( new PicassoAdminListRow( player, "", name, "" ) );
		_head.AddClass( "detail-head" );

		// What they wear, with its picture
		var wearing = AddChild<Sandbox.UI.Panel>( "detail-model" );
		_model = wearing.AddChild<Sandbox.UI.Panel>( "detail-model-picture" );
		_wears = wearing.AddChild( new Sandbox.UI.Label( "" ) );
		_wears.AddClass( "detail-model-name" );
		PicassoText.Clip( _wears );

		// The common actions
		var actions = AddChild<Sandbox.UI.Panel>( "detail-actions" );
		System.Action set = () => PicassoAdminForceDialog.Open( this, Owner, _player, _name );
		actions.AddChild( new PicassoButton( "Set character", "secondary", set ) ).Tooltip = "Pick a model and what of their look to set, until they leave or you give it back";
		System.Action code = () => PicassoAdminForceDialog.Open( this, Owner, _player, _name ).EditAsCode();
		_code = actions.AddChild( new PicassoButton( "Edit as code", "ghost", code ) );
		System.Action giveCharacter = () => Server.Edits.Revert( _player, _name );
		_giveCharacter = actions.AddChild( new PicassoButton( "Give character back", "ghost", giveCharacter ) );
		System.Action reset = () => Server.Edits.ResetLook( _player, _name, _duration.Value );
		actions.AddChild( new PicassoButton( "Reset look", "ghost", reset ) ).Tooltip = "Others see their citizen look; they keep theirs and get it back when you give it back";
		System.Action giveBack = () => Server.Edits.LiftAll( _player, _name );
		actions.AddChild( new PicassoButton( "Give everything back", "ghost", giveBack ) ).Tooltip = "Everything you turned off for them comes back on";

		var forRow = AddChild<Sandbox.UI.Panel>( "admin-for" );
		forRow.AddChild( new Sandbox.UI.Label( "For" ) ).AddClass( "for-label" );
		_duration = forRow.AddChild( new PicassoAdminSegments() );
		foreach ( var choice in PicassoAdminDuration.Choices() ) _duration.Add( choice, PicassoAdminDuration.Title( choice ), "How long what you turn off lasts" );
		_duration.Set( PicassoAdminDuration.Forever );

		var shown = Section( "What others see of them", true );
		foreach ( var what in PicassoAdminCapability.Appearance() ) Capability( shown, what );
		var can = Section( "What they can do", false );
		Capability( can, PicassoAdminCapability.Publish );
		Capability( can, PicassoAdminCapability.Vote );
		Capability( can, PicassoAdminCapability.Report );
		Capability( can, PicassoAdminCapability.WorkshopItems );

		var wornSection = Section( "Worn now", false );
		var wornRow = wornSection.Add( new PicassoPropertyRow( "Block one thing", "worn" ) );
		wornRow.AddClass( "wide-row" );
		_worn = wornRow.AddChild<Sandbox.UI.Panel>( "admin-list" );

		var authorSection = Section( "Their work as an author", false );
		foreach ( var kind in PicassoAdminItemKind.Shares() )
		{
			System.Action<bool> changed = on => ApplyAuthor();
			_kindKeys.Add( kind );
			_kinds.Add( Kit.SwitchRow( authorSection, "Hide their " + PicassoAdminItemKind.Title( kind ).ToLowerInvariant() + "s", "Their shares of this kind leave the workshop, copies anyone wears hide, and they can't publish more.", false, changed ) );
		}
		var authorRow = authorSection.Add( new PicassoPropertyRow( "Hidden now", "author" ) );
		authorRow.AddClass( "wide-row" );
		_author = authorRow.AddChild<Sandbox.UI.Panel>( "admin-list" );

		var mine = Section( "For you alone", false );
		System.Action<bool> effects = hidden => Server.HideForMe( _player, _name, true, hidden );
		_hideEffects = Kit.SwitchRow( mine, "Hide their effects for me", "Their effects and weapon effects, on your screen only.", false, effects );
		System.Action<bool> skins = hidden => Server.HideForMe( _player, _name, false, hidden );
		_hideSkins = Kit.SwitchRow( mine, "Hide their skins for me", "Their weapon skins, finishes and cosmetic colours, on your screen only.", false, skins );
	}

	PicassoPropertySection Section( string title, bool open )
	{
		var section = AddChild( new PicassoPropertySection( title, open ) );
		_sections.Add( section );
		return section;
	}

	// A switch that is on while the player may do or show it
	void Capability( PicassoPropertySection section, string what )
	{
		System.Action<bool> changed = on =>
		{
			if ( on ) Server.Edits.Lift( _player, _name, what );
			else Server.Edits.Restrict( _player, _name, what, _duration.Value );
		};
		var toggle = Kit.SwitchRow( section, PicassoAdminCapability.Title( what ), "", true, changed );
		var state = toggle.Parent.AddChild( new Sandbox.UI.Label( "" ) );
		state.AddClass( "row-hint" );
		_switchKeys.Add( what );
		_switches.Add( toggle );
		_states[what] = state;
	}

	public override void Refresh()
	{
		var rules = Server.Rules;
		var now = Server.Now;
		var connection = Server.Find( _player );
		var here = connection is not null;
		_head.DetailLabel.Text = here ? "Here now" : "Not here now: what you set stays for when they come back";
		_head.DetailLabel.SetClass( "hidden", false );
		ShowModel( connection );

		for ( int i = 0; i < _switches.Count; i++ )
		{
			var what = _switchKeys[i];
			var restriction = rules.RestrictionOf( _player, what, now );
			_switches[i].Set( restriction is null );
			var off = !rules.IsOn( what );
			_switches[i].Disable( off ? "Off for everyone in Rules." : "" );
			_states[what].Text = off ? "Off for everyone (Rules)"
				: restriction is not null ? "Off for them, " + PicassoAdminDuration.Left( restriction.Until, now )
				: PicassoAdminCapability.Hint( what );
		}

		ShowWorn();
		ShowAuthor( rules, now );
		var view = Server.MyView;
		_hideEffects.Set( view.Hides( _player, PicassoAdminCapability.Effects ) );
		_hideSkins.Set( view.Hides( _player, PicassoAdminCapability.WeaponSkins ) );
	}

	// What they wear, or what you set on them, with its picture; the actions that need either
	void ShowModel( Connection connection )
	{
		var force = Server.Forces.Exactly( _player );
		PicassoAdminModelPick pick = null;
		var words = "";
		if ( force is not null )
		{
			words = "Set: " + force.Summary();
			if ( force.HasModel )
			{
				pick = new PicassoAdminModelPick();
				pick.Source = force.ModelSource;
				pick.Ident = force.ModelIdent;
				pick.Model = force.ModelPath;
				pick.Title = force.ModelTitle;
			}
		}
		else
		{
			pick = connection is null ? null : PicassoAdminPlayerLook.ModelOf( Server, Owner.GameScene, connection );
			words = connection is null ? "What they wear shows while they are here" : pick is null ? "Wears their own character" : "Wears " + pick.Name;
		}
		_wears.Text = words;
		var thumb = Owner.ThumbOf( pick );
		if ( thumb != _thumbShown )
		{
			_thumbShown = thumb;
			_model.SetClass( "hidden", thumb == "" );
			if ( thumb != "" ) _model.Style.SetBackgroundImage( thumb );
		}
		_giveCharacter.SetEnabled( force is not null, "Nothing is set on them" );
		_code.SetEnabled( connection is not null, "They aren't here" );
	}

	// A cosmetic's picture, from the Dresser's catalog ("" for none)
	string CosmeticIcon( string path )
	{
		var dresser = Owner.GameScene.GetSystem<PicassoDresserSystem>();
		if ( dresser is null || dresser.Catalog is null ) return "";
		foreach ( var item in dresser.Catalog.Items )
			if ( item is not null && item.Path == path ) return item.Icon ?? "";
		return "";
	}

	void ShowWorn()
	{
		_worn.DeleteChildren( true );
		var worn = _wornReader.Of( Owner.GameScene, Server.Find( _player ) );
		if ( worn.Count == 0 )
		{
			Kit.Note( _worn, "Nothing to list: no effects or cosmetics, or they aren't here." );
			return;
		}

		var now = Server.Now;
		foreach ( var item in worn )
		{
			var kind = item.Kind;
			var key = item.Key;
			var name = item.Name;
			var forThem = Server.Rules.BlocksItem( kind, key, _player, false, now );
			var row = _worn.AddChild( new PicassoAdminListRow( "", kind == PicassoAdminItemKind.Effect ? "effects" : "person", name, PicassoAdminItemKind.Title( kind ) + (forThem ? ", blocked" : "") ) );
			if ( kind == PicassoAdminItemKind.Cosmetic ) row.ShowPicture( CosmeticIcon( key ) );
			System.Action them = () =>
			{
				if ( forThem ) Server.Edits.UnblockItem( kind, key, _player, name );
				else Server.Edits.BlockItem( kind, key, name, "", _player, _name, _duration.Value );
			};
			row.AddAction( "preview-off", "", them ).SetActive( forThem, forThem ? "Unblock it for them" : "Block it for them" );
			System.Action everyone = () => Server.Edits.BlockItem( kind, key, name, "", "", "", _duration.Value );
			row.AddAction( "ban", "Block it for everyone (and every copy)", everyone );
		}
	}

	void ShowAuthor( PicassoServerRules rules, long now )
	{
		var filter = rules.AuthorOf( _player, now );
		for ( int i = 0; i < _kinds.Count; i++ ) _kinds[i].Set( filter is not null && (filter.Kinds.Count == 0 || filter.Kinds.Contains( _kindKeys[i] )) );

		_author.DeleteChildren( true );
		if ( filter is null )
		{
			Kit.Note( _author, "Nothing of theirs is hidden." );
			return;
		}
		var kinds = filter.Kinds.Count == 0 ? "Everything they make" : string.Join( ", ", filter.Kinds );
		var row = _author.AddChild( new PicassoAdminListRow( "", "preview-off", kinds, PicassoAdminDuration.Left( filter.Until, now ) ) );
		System.Action lift = () => Server.Edits.Unfilter( _player, _name );
		row.AddAction( "preview", "Show their work again", lift );
	}

	// The author switches as one filter: every kind on hides all their work
	void ApplyAuthor()
	{
		var kinds = new List<string>();
		for ( int i = 0; i < _kinds.Count; i++ )
			if ( _kinds[i].On ) kinds.Add( _kindKeys[i] );
		if ( kinds.Count == 0 )
		{
			Server.Edits.Unfilter( _player, _name );
			return;
		}
		if ( kinds.Count == _kinds.Count ) kinds.Clear();
		Workshop.HideAuthor( _player, _name, kinds, _duration.Value );
	}

	// Escape: an open dropdown, else nobody picked
	public override bool Back()
	{
		if ( Kit.CloseDropdowns() ) return true;
		Owner.Pick( "", "" );
		Owner.Open( "players" );
		return true;
	}

	public override void Search( string query )
	{
		foreach ( var section in _sections ) section.Filter( query );
	}
}
