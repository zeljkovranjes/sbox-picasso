/// <summary>
/// Rules, the host's first tab, laid out like the Player Model Selector's server page: one column of short sections,
/// each a few plain switches (their one line of help in the tooltip) and one quiet note saying what they share.
/// - Players can: the seven things most hosts turn off.
/// - Player models: where models may come from, animals, birds.
/// - Effects: how much of everyone's effects each player shows (Custom shows its three numbers).
/// - Advanced (folded): the switches that refine those, the longest script and the publishing rate.
/// - Advanced: workshop (folded): reports, held shares, the cloud workshop's address and the shares kept.
/// - On my screen (folded): your own effects quality.
/// A switch that needs another one on hides while that one is off. Every change applies at once to everyone here and is
/// kept on this machine; sections remember whether you left them open.
/// </summary>
public sealed class PicassoAdminRulesScreen : PicassoAdminScreen
{
	List<PicassoPropertySection> _sections = new List<PicassoPropertySection>();
	// Parallel lists: iterating a Dictionary whose values are script objects is unavailable to scripts
	List<string> _switchKeys = new List<string>();
	List<PicassoToggle> _switches = new List<PicassoToggle>();
	PicassoDropdown _models;
	PicassoToggle _animals;
	PicassoToggle _birds;
	PicassoSegmented _budget;
	PicassoDropdown _layers;
	PicassoDropdown _lights;
	PicassoDropdown _sprites;
	PicassoDropdown _scriptKb;
	PicassoDropdown _publishLimit;
	PicassoDropdown _publishMinutes;
	PicassoDropdown _reports;
	List<string> _capKinds = new List<string>();
	List<PicassoDropdown> _caps = new List<PicassoDropdown>();
	PicassoDropdown _heldHours;
	PicassoDropdown _workshopMost;
	Sandbox.UI.TextEntry _cloudUrl;
	Sandbox.UI.Label _cloudStatus;
	string _cloudShown = "-";
	PicassoAdminSeeing _seeing;
	Sandbox.UI.Label _empty;
	PicassoAdminRows Kit;

	PicassoServerRulesSystem Server => Kit.Server;

	public PicassoAdminRulesScreen( PicassoAdminNavigator owner )
	{
		Kit = new PicassoAdminRows( owner );
		AddClass( "admin-rules" );
		AddClass( "column" );
		AddClass( "picasso-scroll" );

		var players = Section( "Players can", true );
		foreach ( var what in PicassoAdminCapability.Main() ) Capability( players, what );
		Kit.SectionNote( players, "Off applies at once to everyone but you. Nothing is deleted: it all comes back when you turn it on." );

		BuildModels();
		BuildEffects();
		BuildScenes();
		BuildAdvanced();
		BuildWorkshop();

		var mine = Section( "On my screen", false );
		_seeing = new PicassoAdminSeeing( owner, mine, false );

		_empty = Kit.Note( this, "" );
		_empty.AddClass( "hidden" );
	}

	void BuildModels()
	{
		var section = Section( "Player models", true );
		System.Action<string> mode = value => Server.Edits.SetModelMode( value );
		var values = new List<string> { PicassoAdminModelRules.All, PicassoAdminModelRules.OnlyWorkshop, PicassoAdminModelRules.OnlyMounts, PicassoAdminModelRules.OnlyListed };
		var labels = new List<string> { "Any model", "sbox.game only", "Mounted games", "Allowed list" };
		_models = Kit.DropdownRow( section, "Models players can wear", "Where player models may come from. Allowed list: just what you add under Blocked, Allowed models.", values, labels, PicassoAdminModelRules.All, mode );
		System.Action<bool> animals = on => Server.Edits.SetCreatures( false, on );
		_animals = Kit.SwitchRow( section, "Animal models", "Off: four-legged and other creature models can't be worn.", true, animals );
		System.Action<bool> birds = on => Server.Edits.SetCreatures( true, on );
		_birds = Kit.SwitchRow( section, "Bird models", "Off: winged models can't be worn.", true, birds );
		Kit.SectionNote( section, "Players turned away wear their own default character. Block one model from its card in the Models window, or in Blocked." );
	}

	void BuildEffects()
	{
		var section = Section( "Effects", true );
		var row = section.Add( new PicassoPropertyRow( "Effects each player shows", "budget" ) );
		row.AddClass( "wide-row" );
		row.SetTip( "Past it, a player's last layers and lights wait and their sprites thin out. It also scales every other effect limit." );
		_budget = row.AddChild( new PicassoSegmented() );
		Level( PicassoAdminBudget.Low, "Low" );
		Level( PicassoAdminBudget.Normal, "Normal" );
		Level( PicassoAdminBudget.High, "High" );
		_budget.Add( PicassoAdminBudget.Custom, "Custom", "", "Set the layers, lights and sprites yourself" );
		System.Action<string> level = value => Server.Edits.SetBudget( value );
		_budget.Changed = level;

		System.Action<string> custom = value => SetCustom();
		var layers = new List<int> { 0, 2, 4, 6, 8, 12, 16, 20, 24, 28, 32 };
		_layers = Kit.DropdownRow( section, "Layers", "Effect layers each player shows at once.", Numbers( layers ), Words( layers, "" ), PicassoAdminBudget.NormalLayers.ToString(), custom );
		var lights = new List<int> { 0, 1, 2, 3, 4, 5, 6, 7, 8 };
		_lights = Kit.DropdownRow( section, "Lights", "Lights each player's effects may cast.", Numbers( lights ), Words( lights, "" ), PicassoAdminBudget.NormalLights.ToString(), custom );
		var sprites = new List<int> { 0, 50, 100, 150, 250, 400, 600, 800, 1000, 1500, 2000 };
		_sprites = Kit.DropdownRow( section, "Sprites", "Sprites each player's effects show at once.", Numbers( sprites ), Words( sprites, "" ), PicassoAdminBudget.NormalSprites.ToString(), custom );
		Kit.SectionNote( section, "Your own effects always show in full. Players can see less on their own screen, never more." );
	}

	// The world editor's limits per player in one scene; one player's own on their page
	void BuildScenes()
	{
		var section = Section( "World editor", true );
		var values = new List<string>();
		var labels = new List<string>();
		foreach ( var value in PicassoAdminSceneCaps.Choices() )
		{
			values.Add( value.ToString() );
			labels.Add( PicassoAdminSceneCaps.Words( value ) );
		}
		var defaults = new PicassoAdminSceneCaps();
		foreach ( var kind in PicassoAdminSceneCaps.Kinds() )
		{
			System.Action<string> changed = value => Server.Edits.SetSceneCap( kind, int.Parse( value ) );
			var dropdown = Kit.DropdownRow( section, PicassoAdminSceneCaps.Title( kind ), "The most " + PicassoAdminSceneCaps.Title( kind ).ToLowerInvariant() + " one player may have in a scene.", values, labels, defaults.Get( kind ).ToString(), changed );
			_capKinds.Add( kind );
			_caps.Add( dropdown );
		}
		Kit.SectionNote( section, "Limits per player in one scene. You have none. Give one player more from their page, or look at them in the world and use the Picasso prompt." );
	}

	void Level( string level, string title )
	{
		_budget.Add( level, title, "", PicassoAdminBudget.Of( level, 0, 0, 0 ).Words() );
	}

	void BuildAdvanced()
	{
		var section = Section( "Advanced", false );
		foreach ( var what in PicassoAdminCapability.More() ) Capability( section, what );
		System.Action<string> script = value => Server.Edits.SetScriptKb( int.Parse( value ) );
		var kb = new List<int> { 2, 4, 8, 12, 16 };
		_scriptKb = Kit.DropdownRow( section, "Longest effect script", "A longer script shows what it built when saved, with nothing of it running.", Numbers( kb ), Words( kb, " KB" ), PicassoServerRules.MostScriptKb.ToString(), script );
		System.Action<string> rate = value => SetRate();
		var limits = new List<int> { 1, 2, 3, 5, 10, 20, 50 };
		_publishLimit = Kit.DropdownRow( section, "Publishes per player", "How many shares each player but you may publish in the time below.", Numbers( limits ), Words( limits, "" ), "3", rate );
		var minutes = new List<int> { 1, 5, 10, 15, 30, 60 };
		_publishMinutes = Kit.DropdownRow( section, "Counted over", "The minutes those publishes are counted over.", Numbers( minutes ), Words( minutes, " min" ), "10", rate );
		Kit.SectionNote( section, "Each switch here refines one above and hides while that one is off." );
	}

	void BuildWorkshop()
	{
		var section = Section( "Advanced: workshop", false );
		System.Action<string> reports = value => Server.Edits.SetReportsToUnlist( int.Parse( value ) );
		var counts = new List<int> { 1, 2, 3, 5, 10, 20, 50 };
		_reports = Kit.DropdownRow( section, "Reports that hide a share", "Players who must report a share before it leaves this server's workshop, for you to look at in Blocked, Reports.", Numbers( counts ), Words( counts, "" ), "5", reports );
		System.Action<string> hours = value => Server.Edits.SetHeldHours( int.Parse( value ) );
		var held = new List<int> { 0, 1, 6, 12, 24, 48, 72, 168, 720 };
		var heldWords = Words( held, " h" );
		heldWords[0] = "Never";
		_heldHours = Kit.DropdownRow( section, "Delete hidden shares after", "A share hidden by reports that you don't restore is deleted after this long.", Numbers( held ), heldWords, "24", hours );
		BuildCloud( section );
		Kit.SectionNote( section, "Picasso's shared workshop works out of the box; its own staff look after it." );
	}

	// The cloud workshop every server shares (the URL synced to everyone), or none: the workshop this host keeps
	void BuildCloud( PicassoPropertySection section )
	{
		var row = section.Add( new PicassoPropertyRow( "Workshop server address", "cloud" ) );
		row.AddClass( "wide-row" );
		row.SetTip( "Empty: this server keeps its own workshop. Another address: your own workshop server." );
		_cloudUrl = row.AddChild( new Sandbox.UI.TextEntry() );
		_cloudUrl.AddClass( "picasso-field" );
		_cloudUrl.MaxLength = PicassoServerRules.MostCloudUrl;
		_cloudUrl.Placeholder = "Empty: this server keeps its own workshop";
		var buttons = row.AddChild<Sandbox.UI.Panel>( "cloud-buttons" );
		System.Action reset = () =>
		{
			_cloudUrl.Text = PicassoWorkshopSystem.DefaultCloudUrl;
			Server.Edits.SetCloudUrl( PicassoWorkshopSystem.DefaultCloudUrl );
		};
		buttons.AddChild( new PicassoButton( "Use Picasso's workshop", "ghost", reset ) );
		System.Action test = () =>
		{
			var workshop = Kit.Owner.GameScene.GetSystem<PicassoWorkshopSystem>();
			if ( workshop is null ) return;
			_cloudStatus.Text = "Asking the server";
			System.Action<string> heard = words => _cloudStatus.Text = words;
			workshop.TestCloud( _cloudUrl.Text ?? "", heard );
		};
		buttons.AddChild( new PicassoButton( "Test address", "secondary", test ) );
		System.Action use = () => Server.Edits.SetCloudUrl( _cloudUrl.Text ?? "" );
		buttons.AddChild( new PicassoButton( "Use address", "primary", use ) );
		_cloudStatus = row.AddChild( new Sandbox.UI.Label( "" ) );
		_cloudStatus.AddClass( "row-hint" );

		System.Action<string> most = value => Server.Edits.SetWorkshopMost( int.Parse( value ) );
		var kept = new List<int> { 500, 1000, 2000, 5000, 10000 };
		_workshopMost = Kit.DropdownRow( section, "Shares this server keeps", "Only while this server keeps its own workshop: past this many, the oldest shares go.", Numbers( kept ), Words( kept, "" ), "2000", most );
	}

	PicassoPropertySection Section( string title, bool open )
	{
		var section = AddChild( new PicassoPropertySection( title, open ) );
		_sections.Add( section );
		return section;
	}

	void Capability( PicassoPropertySection section, string what )
	{
		System.Action<bool> changed = on => Server.Edits.SetOn( what, on );
		var toggle = Kit.SwitchRow( section, PicassoAdminCapability.Title( what ), PicassoAdminCapability.Hint( what ), true, changed );
		_switchKeys.Add( what );
		_switches.Add( toggle );
	}

	public override bool Back() => Kit.CloseDropdowns();

	public override bool Turn( int pages ) => false;

	void SetCustom()
	{
		Server.Edits.SetCustomBudget( int.Parse( _layers.Value ), int.Parse( _lights.Value ), int.Parse( _sprites.Value ) );
	}

	void SetRate()
	{
		Server.Edits.SetPublishRate( int.Parse( _publishLimit.Value ), int.Parse( _publishMinutes.Value ) );
	}

	public override void Refresh()
	{
		var rules = Server.Rules;
		for ( int i = 0; i < _switches.Count; i++ )
		{
			var what = _switchKeys[i];
			_switches[i].Set( !rules.Off.Contains( what ), false );
			// A switch whose own needs are off hides: it would change nothing
			var needs = PicassoAdminCapability.Needs( what );
			var also = PicassoAdminCapability.AlsoNeeds( what );
			var waits = (needs != "" && !rules.IsOn( needs )) || (also != "" && !rules.IsOn( also ));
			_switches[i].Parent.SetClass( "off", waits );
		}

		var models = rules.Models;
		_models.Set( models.Mode, false );
		_animals.Set( models.Animals, false );
		_birds.Set( models.Birds, false );

		_budget.Set( rules.Budget, false );
		var custom = rules.Budget == PicassoAdminBudget.Custom;
		_layers.Parent.SetClass( "off", !custom );
		_lights.Parent.SetClass( "off", !custom );
		_sprites.Parent.SetClass( "off", !custom );
		_layers.Set( rules.Layers.ToString(), false );
		_lights.Set( rules.Lights.ToString(), false );
		_sprites.Set( rules.Sprites.ToString(), false );

		_scriptKb.Set( rules.ScriptKb.ToString(), false );
		_scriptKb.Parent.SetClass( "off", !rules.IsOn( PicassoAdminCapability.Scripts ) || !rules.IsOn( PicassoAdminCapability.Effects ) );
		_publishLimit.Set( rules.PublishLimit.ToString(), false );
		_publishMinutes.Set( rules.PublishMinutes.ToString(), false );
		_reports.Set( rules.ReportsToUnlist.ToString(), false );
		_heldHours.Set( rules.HeldHours.ToString(), false );
		_workshopMost.Set( rules.WorkshopMost.ToString(), false );
		_workshopMost.Parent.SetClass( "off", rules.CloudUrl != "" );
		// The address field follows the rules only when they change, so typing isn't overwritten
		if ( rules.CloudUrl != _cloudShown )
		{
			_cloudShown = rules.CloudUrl;
			_cloudUrl.Text = rules.CloudUrl;
			_cloudStatus.Text = rules.CloudUrl == "" ? "This server keeps its own workshop." : rules.CloudUrl == PicassoWorkshopSystem.DefaultCloudUrl ? "Picasso's shared workshop, in use." : "In use.";
		}
		var sceneCaps = rules.SceneCaps;
		var scenesOn = rules.IsOn( PicassoAdminCapability.Scenes );
		for ( int i = 0; i < _caps.Count; i++ )
		{
			_caps[i].Set( sceneCaps.Get( _capKinds[i] ).ToString(), false );
			_caps[i].Parent.SetClass( "off", !scenesOn );
		}
		_seeing.Refresh();
	}

	public override void Search( string query )
	{
		var shown = 0;
		foreach ( var section in _sections ) shown += section.Filter( query );
		_empty.Text = shown == 0 ? "No settings match \u201c" + query + "\u201d. Clear the search to see them all." : "";
		_empty.SetClass( "hidden", shown > 0 );
	}

	static List<string> Numbers( List<int> values )
	{
		var texts = new List<string>();
		foreach ( var value in values ) texts.Add( value.ToString() );
		return texts;
	}

	static List<string> Words( List<int> values, string unit )
	{
		var texts = new List<string>();
		foreach ( var value in values ) texts.Add( value.ToString() + unit );
		return texts;
	}
}
