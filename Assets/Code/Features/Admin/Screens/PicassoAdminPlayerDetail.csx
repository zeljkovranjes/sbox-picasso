/// <summary>
/// One player's page in Players, one level under the list (back arrow, Escape): their avatar and name, the model they
/// wear (its picture) or what you set on them, and the common actions (Set character, Give character back, Reset look,
/// Give everything back). Under them, sections like Rules':
/// - They can: the main switches, each off for them for as long as "How long" says, back on at any time.
/// - Advanced (folded): the other switches and hiding everything they publish.
/// - World editor: their own limits per kind (the server's unless set), Give unlimited, and their scenes (Open).
/// - What they wear (folded): block one thing for them, or for everyone.
/// - On my screen (folded): hide their effects or skins for you alone.
/// Everything here is an overlay kept by this server: their own saves never change.
/// </summary>
public sealed class PicassoAdminPlayerDetail : PicassoAdminScreen
{
	string _player;
	string _name;
	PicassoDropdown _duration;
	PicassoAdminListRow _head;
	Sandbox.UI.Panel _model;
	Sandbox.UI.Label _wears;
	PicassoButton _giveCharacter;
	PicassoButton _giveAll;
	string _thumbShown = "-";
	List<PicassoPropertySection> _sections = new List<PicassoPropertySection>();
	// Parallel lists: iterating a Dictionary whose values are script objects is unavailable to scripts
	List<string> _switchKeys = new List<string>();
	List<PicassoToggle> _switches = new List<PicassoToggle>();
	List<Sandbox.UI.Label> _states = new List<Sandbox.UI.Label>();
	PicassoToggle _author;
	Sandbox.UI.Panel _worn;
	PicassoToggle _hideEffects;
	PicassoToggle _hideSkins;
	List<string> _capKinds = new List<string>();
	List<PicassoDropdown> _caps = new List<PicassoDropdown>();
	PicassoButton _unlimited;
	PicassoButton _serverCaps;
	Sandbox.UI.Panel _scenes;
	string _scenesShown = "-";
	PicassoAdminWorn _wornReader = new PicassoAdminWorn();
	PicassoAdminRows Kit;

	PicassoAdminNavigator Owner => Kit.Owner;
	PicassoServerRulesSystem Server => Kit.Server;
	PicassoAdminWorkshop Workshop => Owner.GameScene.GetSystem<PicassoAdminWorkshop>();

	public PicassoAdminPlayerDetail( PicassoAdminNavigator owner, string player, string name, System.Action back )
	{
		Kit = new PicassoAdminRows( owner );
		_player = player;
		_name = name;
		AddClass( "admin-detail" );

		var top = AddChild<Sandbox.UI.Panel>( "detail-top" );
		top.AddChild( new PicassoIconButton( "arrow-left", "Back", "Esc", back ) ).AddClass( "detail-back" );
		_head = top.AddChild( new PicassoAdminListRow( player, "", name, "" ) );
		_head.AddClass( "detail-head" );

		// What they wear, with its picture, and the common actions
		var wearing = AddChild<Sandbox.UI.Panel>( "detail-model" );
		_model = wearing.AddChild<Sandbox.UI.Panel>( "detail-model-picture" );
		var side = wearing.AddChild<Sandbox.UI.Panel>( "detail-model-side" );
		_wears = side.AddChild( new Sandbox.UI.Label( "" ) );
		_wears.AddClass( "detail-model-name" );
		PicassoText.Clip( _wears );
		var actions = side.AddChild<Sandbox.UI.Panel>( "detail-actions" );
		System.Action set = () => PicassoAdminForceDialog.Open( this, Owner, _player, _name );
		actions.AddChild( new PicassoButton( "Set character", "secondary", set ) ).Tooltip = "Pick a model and what of their look to set, until they leave or you give it back";
		System.Action giveCharacter = () => Server.Edits.Revert( _player, _name );
		_giveCharacter = actions.AddChild( new PicassoButton( "Give character back", "ghost", giveCharacter ) );
		System.Action reset = () => Server.Edits.ResetLook( _player, _name, _duration.Value );
		actions.AddChild( new PicassoButton( "Reset look", "ghost", reset ) ).Tooltip = "Others see them as their character comes; they keep their look and get it back when you give everything back";
		System.Action giveBack = () => Server.Edits.LiftAll( _player, _name );
		_giveAll = actions.AddChild( new PicassoButton( "Give everything back", "ghost", giveBack ) );

		var can = Section( "They can", true );
		var durations = PicassoAdminDuration.Choices();
		var titles = new List<string>();
		foreach ( var choice in durations ) titles.Add( PicassoAdminDuration.Title( choice ) );
		System.Action<string> none = value => { };
		_duration = Kit.DropdownRow( can, "How long", "How long what you turn off for them lasts.", durations, titles, PicassoAdminDuration.Forever, none );
		_duration.Set( PicassoAdminDuration.Forever, false );
		foreach ( var what in PicassoAdminCapability.Main() ) Capability( can, what );
		Kit.SectionNote( can, "Off for them only. Their own saves never change: they get it all back when you turn it on." );

		var more = Section( "Advanced", false );
		foreach ( var what in PicassoAdminCapability.More() ) Capability( more, what );
		System.Action<bool> author = hide =>
		{
			if ( hide ) Workshop.HideAuthor( _player, _name, new List<string>(), _duration.Value );
			else Server.Edits.Unfilter( _player, _name );
		};
		_author = Kit.SwitchRow( more, "Hide everything they publish", "Their workshop shares leave the workshop here, copies anyone wears hide, and they can't publish more.", false, author );

		BuildScenes();

		var wornSection = Section( "What they wear", false );
		var wornRow = wornSection.Add( new PicassoPropertyRow( "Block one thing", "worn" ) );
		wornRow.AddClass( "wide-row" );
		_worn = wornRow.AddChild<Sandbox.UI.Panel>( "admin-list" );

		var mine = Section( "On my screen", false );
		System.Action<bool> effects = hidden => Server.HideForMe( _player, _name, true, hidden );
		_hideEffects = Kit.SwitchRow( mine, "Hide their effects", "Their effects and weapon effects, on your screen only.", false, effects );
		System.Action<bool> skins = hidden => Server.HideForMe( _player, _name, false, hidden );
		_hideSkins = Kit.SwitchRow( mine, "Hide their skins", "Their weapon skins, finishes and cosmetic colours, on your screen only.", false, skins );
	}

	PicassoPropertySection Section( string title, bool open )
	{
		var section = AddChild( new PicassoPropertySection( title, open ) );
		_sections.Add( section );
		return section;
	}

	// A switch that is on while the player may do or show it; one line under it only when something is unusual
	void Capability( PicassoPropertySection section, string what )
	{
		PicassoToggle toggle = null;
		System.Action<bool> changed = on =>
		{
			// Off for everyone: nothing to give one player back
			if ( !Server.Rules.IsOn( what ) )
			{
				toggle.Set( false, false );
				return;
			}
			if ( on ) Server.Edits.Lift( _player, _name, what );
			else Server.Edits.Restrict( _player, _name, what, _duration.Value );
		};
		toggle = Kit.SwitchRow( section, PicassoAdminCapability.Title( what ), PicassoAdminCapability.Hint( what ), true, changed );
		var state = toggle.Parent.AddChild( new Sandbox.UI.Label( "" ) );
		state.AddClass( "row-hint" );
		_switchKeys.Add( what );
		_switches.Add( toggle );
		_states.Add( state );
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
		_giveAll.SetEnabled( rules.RestrictionsOf( _player, now ).Count > 0, "Nothing is turned off for them" );

		for ( int i = 0; i < _switches.Count; i++ )
		{
			var what = _switchKeys[i];
			var restriction = rules.RestrictionOf( _player, what, now );
			var everyone = !rules.IsOn( what );
			_switches[i].Set( !everyone && restriction is null, false );
			var state = everyone ? "Off for everyone in Rules"
				: restriction is not null && restriction.Until != 0 ? "Off for them, " + PicassoAdminDuration.Left( restriction.Until, now )
				: "";
			_states[i].Text = state;
			_states[i].SetClass( "hidden", state == "" );
		}

		_author.Set( rules.AuthorOf( _player, now ) is not null, false );
		ShowCaps( rules );
		ShowWorn();
		var view = Server.MyView;
		_hideEffects.Set( view.Hides( _player, PicassoAdminCapability.Effects ), false );
		_hideSkins.Set( view.Hides( _player, PicassoAdminCapability.WeaponSkins ), false );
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
	}

	// Their world editor limits (the server's unless set here), and their scenes
	void BuildScenes()
	{
		var section = Section( "World editor", true );
		var kinds = PicassoAdminSceneCaps.Kinds();
		foreach ( var kind in kinds )
		{
			var values = new List<string> { PicassoAdminSceneCaps.Unset.ToString() };
			var labels = new List<string> { "Server's" };
			foreach ( var value in PicassoAdminSceneCaps.Choices() )
			{
				values.Add( value.ToString() );
				labels.Add( PicassoAdminSceneCaps.Words( value ) );
			}
			System.Action<string> changed = value => Server.Edits.SetSceneCapFor( _player, _name, kind, int.Parse( value ) );
			var dropdown = Kit.DropdownRow( section, PicassoAdminSceneCaps.Title( kind ), "The most " + PicassoAdminSceneCaps.Title( kind ).ToLowerInvariant() + " they may have in a scene. Server's: what Rules says for everyone.", values, labels, PicassoAdminSceneCaps.Unset.ToString(), changed );
			_capKinds.Add( kind );
			_caps.Add( dropdown );
		}
		var buttons = section.Content.AddChild<Sandbox.UI.Panel>( "detail-actions" );
		System.Action unlimited = () => Server.Edits.SetSceneUnlimitedFor( _player, _name, true );
		_unlimited = buttons.AddChild( new PicassoButton( "Give unlimited", "secondary", unlimited ) );
		_unlimited.Tooltip = "No limits for them in the world editor";
		System.Action server = () => Server.Edits.SetSceneUnlimitedFor( _player, _name, false );
		_serverCaps = buttons.AddChild( new PicassoButton( "Use the server's limits", "ghost", server ) );
		_scenes = section.Content.AddChild<Sandbox.UI.Panel>( "admin-list" );
	}

	void ShowCaps( PicassoServerRules rules )
	{
		var own = rules.SceneOverrideOf( _player );
		var allUnlimited = own is not null;
		for ( int i = 0; i < _caps.Count; i++ )
		{
			var value = own is null ? PicassoAdminSceneCaps.Unset : own.Caps.Get( _capKinds[i] );
			if ( value != PicassoAdminSceneCaps.Unlimited ) allUnlimited = false;
			_caps[i].Set( value.ToString(), false );
		}
		_unlimited.SetEnabled( !allUnlimited, "They have no limits already" );
		_serverCaps.SetEnabled( own is not null, "They have the server's limits" );
		ShowScenes();
	}

	// Their scenes, from the Scenes feature when it is here: each opens in the world editor
	void ShowScenes()
	{
		var of = Server.ScenesOf;
		var scenes = of is null ? null : of( _player );
		var key = "";
		if ( scenes is not null )
			foreach ( var scene in scenes ) key += scene.Id + ":" + scene.Name + ":" + scene.Objects + ":" + scene.Open + "|";
		if ( key == _scenesShown ) return;
		_scenesShown = key;
		_scenes.DeleteChildren( true );
		if ( scenes is null ) return;
		if ( scenes.Count == 0 )
		{
			Kit.Note( _scenes, "They have no scenes here." );
			return;
		}
		foreach ( var scene in scenes )
		{
			var id = scene.Id;
			var detail = (scene.Objects == 1 ? "1 object" : scene.Objects + " objects") + (scene.Open ? ", others can change it" : ", only they can change it");
			var row = _scenes.AddChild( new PicassoAdminListRow( "", "prop", scene.Name, detail ) );
			var opener = Server.SceneOpener;
			if ( opener is null ) continue;
			System.Action open = () => opener( id );
			row.Opened = open;
			row.AddAction( "edit", "Open it in the world editor", open );
		}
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
			var row = _worn.AddChild( new PicassoAdminListRow( "", kind == PicassoAdminItemKind.Effect ? "effects" : "person", name, PicassoAdminItemKind.Title( kind ) + (forThem ? ", blocked for them" : "") ) );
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

	// Escape: an open dropdown first
	public override bool Back() => Kit.CloseDropdowns();

	public override void Search( string query )
	{
		foreach ( var section in _sections ) section.Filter( query );
	}
}
