/// <summary>
/// Rules: what every player but the host may do and show, in two columns of sections that open on demand: What players
/// can do and Weapons and skins on the left, Effects (with the budget table) and Workshop on the right. Advanced
/// settings wait behind "More settings". Every change applies at once to everyone here and is kept on this machine.
/// </summary>
public sealed class PicassoAdminRulesScreen : PicassoAdminScreen
{
	List<PicassoPropertySection> _sections = new List<PicassoPropertySection>();
	// Parallel lists: iterating a Dictionary whose values are script objects is unavailable to scripts
	List<string> _switchKeys = new List<string>();
	List<PicassoAdminSwitch> _switches = new List<PicassoAdminSwitch>();
	PicassoAdminSegments _budget;
	Sandbox.UI.Panel _table;
	PicassoDropdown _layers;
	PicassoDropdown _lights;
	PicassoDropdown _sprites;
	PicassoDropdown _scriptKb;
	PicassoDropdown _publishLimit;
	PicassoDropdown _publishMinutes;
	PicassoDropdown _reports;
	PicassoDropdown _heldHours;
	PicassoDropdown _workshopMost;
	Sandbox.UI.TextEntry _cloudUrl;
	Sandbox.UI.Label _cloudStatus;
	string _cloudShown = "-";
	Sandbox.UI.Label _empty;
	Sandbox.UI.Panel _left;
	Sandbox.UI.Panel _right;
	PicassoAdminRows Kit;

	PicassoServerRulesSystem Server => Kit.Server;

	public PicassoAdminRulesScreen( PicassoAdminNavigator owner )
	{
		Kit = new PicassoAdminRows( owner );
		AddClass( "admin-rules" );
		AddClass( "columns" );
		AddClass( "picasso-scroll" );
		_left = AddChild<Sandbox.UI.Panel>( "server-column" );
		_right = AddChild<Sandbox.UI.Panel>( "server-column" );
		BuildPlayers();
		BuildWeapons();
		BuildEffects();
		BuildWorkshop();
		_empty = Kit.Note( _left, "" );
	}

	void BuildPlayers()
	{
		var section = Section( _left, "What players can do", true );
		Capability( section, PicassoAdminCapability.Look );
		Capability( section, PicassoAdminCapability.Cosmetics );
		Capability( section, PicassoAdminCapability.CosmeticSkins );
		Capability( section, PicassoAdminCapability.Paint );
		Capability( section, PicassoAdminCapability.Emotes );
		Capability( section, PicassoAdminCapability.PoseProps );
	}

	void BuildEffects()
	{
		var section = Section( _right, "Effects", true );
		Capability( section, PicassoAdminCapability.Effects );

		var budgetRow = section.Add( new PicassoPropertyRow( "Effects each player shows", "budget" ) );
		budgetRow.AddClass( "wide-row" );
		_budget = budgetRow.AddChild( new PicassoAdminSegments() );
		_budget.Add( PicassoAdminBudget.Low, "Low", "" );
		_budget.Add( PicassoAdminBudget.Normal, "Normal", "" );
		_budget.Add( PicassoAdminBudget.High, "High", "" );
		_budget.Add( PicassoAdminBudget.Custom, "Custom", "" );
		System.Action<string> level = value => Server.Edits.SetBudget( value );
		_budget.Changed = level;
		_table = budgetRow.AddChild<Sandbox.UI.Panel>( "budget-table" );
		PicassoAdminHelp.Add( budgetRow, "How much of everyone's effects each player shows.", "Effects: how much of everyone's effects players see. Past it, a player's last layers and lights wait and their sprites thin out. The level also scales every other effect limit (script time, sprites moved, traces, decals, models, lights): Low by half, High double, Custom by its sprites, never past double. Flashing and reach limits never change. Nothing is taken from their look; players can see less on their own screen, never more." );

		System.Action<string> custom = value => SetCustom();
		_layers = Kit.DropdownRow( section, "Custom layers", "Layers each player shows (up to 32).", Numbers( new List<int> { 0, 2, 4, 6, 8, 12, 16, 20, 24, 28, 32 } ), Words( new List<int> { 0, 2, 4, 6, 8, 12, 16, 20, 24, 28, 32 }, "" ), PicassoAdminBudget.NormalLayers.ToString(), custom );
		_lights = Kit.DropdownRow( section, "Custom lights", "Lights each player shows (up to 8).", Numbers( new List<int> { 0, 1, 2, 3, 4, 5, 6, 7, 8 } ), Words( new List<int> { 0, 1, 2, 3, 4, 5, 6, 7, 8 }, "" ), PicassoAdminBudget.NormalLights.ToString(), custom );
		_sprites = Kit.DropdownRow( section, "Custom sprites", "Sprites out at once per player (up to 2,000).", Numbers( new List<int> { 0, 50, 100, 150, 250, 400, 600, 800, 1000, 1500, 2000 } ), Words( new List<int> { 0, 50, 100, 150, 250, 400, 600, 800, 1000, 1500, 2000 }, "" ), PicassoAdminBudget.NormalSprites.ToString(), custom );

		Kit.MoreRow( section );
		Kit.Advanced( Capability( section, PicassoAdminCapability.Scripts ) );
		System.Action<string> script = value => Server.Edits.SetScriptKb( int.Parse( value ) );
		_scriptKb = Kit.DropdownRow( section, "Longest script that runs", "", Numbers( new List<int> { 2, 4, 8, 12, 16 } ), Words( new List<int> { 2, 4, 8, 12, 16 }, " KB" ), PicassoServerRules.MostScriptKb.ToString(), script );
		PicassoAdminHelp.Add( _scriptKb.Parent, "A longer script shows what it built without running.", "A longer one shows what it built when saved, with nothing of it running. Scripts never run on the host for others." );
		Kit.Advanced( _scriptKb );
		Kit.Advanced( Capability( section, PicassoAdminCapability.WorkshopEffects ) );
	}

	void BuildWeapons()
	{
		var section = Section( _left, "Weapons and skins", false );
		Capability( section, PicassoAdminCapability.WeaponSkins );
		Capability( section, PicassoAdminCapability.Finishes );
		Capability( section, PicassoAdminCapability.WeaponEffects );
	}

	void BuildWorkshop()
	{
		var section = Section( _right, "Workshop", false );
		Capability( section, PicassoAdminCapability.Publish );
		Capability( section, PicassoAdminCapability.Vote );
		Capability( section, PicassoAdminCapability.Report );
		Capability( section, PicassoAdminCapability.WorkshopItems );

		Kit.MoreRow( section );
		System.Action<string> rate = value => SetRate();
		_publishLimit = Kit.DropdownRow( section, "Publishes per player", "How many shares each player but you may publish in the time below.", Numbers( new List<int> { 1, 2, 3, 5, 10, 20, 50 } ), Words( new List<int> { 1, 2, 3, 5, 10, 20, 50 }, "" ), "3", rate );
		Kit.Advanced( _publishLimit );
		_publishMinutes = Kit.DropdownRow( section, "Counted over", "The minutes the publishes above are counted over.", Numbers( new List<int> { 1, 5, 10, 15, 30, 60 } ), Words( new List<int> { 1, 5, 10, 15, 30, 60 }, " min" ), "10", rate );
		Kit.Advanced( _publishMinutes );
		System.Action<string> reports = value => Server.Edits.SetReportsToUnlist( int.Parse( value ) );
		_reports = Kit.DropdownRow( section, "Reports to hold a share", "Players who must report a share before it leaves the workshop for you to look at.", Numbers( new List<int> { 1, 2, 3, 5, 10, 20, 50 } ), Words( new List<int> { 1, 2, 3, 5, 10, 20, 50 }, "" ), "5", reports );
		Kit.Advanced( _reports );
		System.Action<string> hours = value => Server.Edits.SetHeldHours( int.Parse( value ) );
		var held = new List<int> { 0, 1, 6, 12, 24, 48, 72, 168, 720 };
		var heldWords = Words( held, " h" );
		heldWords[0] = "Never";
		_heldHours = Kit.DropdownRow( section, "Delete held shares after", "A held share you don't restore is deleted after this long.", Numbers( held ), heldWords, "24", hours );
		Kit.Advanced( _heldHours );
		BuildCloud( section );
	}

	// The cloud workshop every server shares (the URL synced to everyone), or none: the workshop this host keeps
	void BuildCloud( PicassoPropertySection section )
	{
		var row = section.Add( new PicassoPropertyRow( "Cloud workshop", "cloud" ) );
		row.AddClass( "wide-row" );
		// Rarely changed: waits behind the section's "More settings" like the other workshop numbers
		row.AddClass( "advanced" );
		_cloudUrl = row.AddChild( new Sandbox.UI.TextEntry() );
		_cloudUrl.AddClass( "picasso-field" );
		_cloudUrl.MaxLength = PicassoServerRules.MostCloudUrl;
		_cloudUrl.Placeholder = "Empty: this server keeps its own workshop";
		var buttons = row.AddChild<Sandbox.UI.Panel>( "cloud-buttons" );
		System.Action test = () =>
		{
			var workshop = Kit.Owner.GameScene.GetSystem<PicassoWorkshopSystem>();
			if ( workshop is null ) return;
			_cloudStatus.Text = "Asking…";
			System.Action<string> heard = words => _cloudStatus.Text = words;
			workshop.TestCloud( _cloudUrl.Text ?? "", heard );
		};
		buttons.AddChild( new PicassoButton( "Test", "secondary", test ) );
		System.Action use = () => Server.Edits.SetCloudUrl( _cloudUrl.Text ?? "" );
		buttons.AddChild( new PicassoButton( "Use", "primary", use ) );
		System.Action reset = () =>
		{
			_cloudUrl.Text = PicassoWorkshopSystem.DefaultCloudUrl;
			Server.Edits.SetCloudUrl( PicassoWorkshopSystem.DefaultCloudUrl );
		};
		buttons.AddChild( new PicassoButton( "Picasso's workshop", "ghost", reset ) );
		_cloudStatus = row.AddChild( new Sandbox.UI.Label( "" ) );
		_cloudStatus.AddClass( "row-hint" );
		PicassoAdminHelp.Add( row, "Picasso's shared workshop works out of the box.", "Picasso's shared workshop works out of the box. Set another address to use your own workshop server, or clear it so this server keeps its workshop itself." );

		System.Action<string> most = value => Server.Edits.SetWorkshopMost( int.Parse( value ) );
		var kept = new List<int> { 500, 1000, 2000, 5000, 10000 };
		_workshopMost = Kit.DropdownRow( section, "Shares this server keeps", "When this server keeps its own workshop: past this many, the oldest shares go.", Numbers( kept ), Words( kept, "" ), "2000", most );
		Kit.Advanced( _workshopMost );
	}

	PicassoPropertySection Section( Sandbox.UI.Panel parent, string title, bool open )
	{
		var section = parent.AddChild( new PicassoPropertySection( title, open ) );
		_sections.Add( section );
		return section;
	}

	PicassoAdminSwitch Capability( PicassoPropertySection section, string what )
	{
		System.Action<bool> changed = on => Server.Edits.SetOn( what, on );
		var toggle = Kit.SwitchRow( section, PicassoAdminCapability.Title( what ), PicassoAdminCapability.Hint( what ), true, changed );
		_switchKeys.Add( what );
		_switches.Add( toggle );
		return toggle;
	}

	public override bool Back() => Kit.CloseDropdowns();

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
			_switches[i].Set( !rules.Off.Contains( what ) );
			var needs = PicassoAdminCapability.Needs( what );
			var also = PicassoAdminCapability.AlsoNeeds( what );
			var blocker = needs != "" && !rules.IsOn( needs ) ? needs : also != "" && !rules.IsOn( also ) ? also : "";
			_switches[i].Disable( blocker == "" ? "" : "Turn on " + PicassoAdminCapability.Noun( blocker ) + " first." );
		}

		_budget.Set( rules.Budget );
		var custom = rules.Budget == PicassoAdminBudget.Custom;
		_layers.Parent.SetClass( "off", !custom );
		_lights.Parent.SetClass( "off", !custom );
		_sprites.Parent.SetClass( "off", !custom );
		_layers.Set( rules.Layers.ToString(), false );
		_lights.Set( rules.Lights.ToString(), false );
		_sprites.Set( rules.Sprites.ToString(), false );
		ShowTable( rules );

		_scriptKb.Set( rules.ScriptKb.ToString(), false );
		_publishLimit.Set( rules.PublishLimit.ToString(), false );
		_publishMinutes.Set( rules.PublishMinutes.ToString(), false );
		_reports.Set( rules.ReportsToUnlist.ToString(), false );
		_heldHours.Set( rules.HeldHours.ToString(), false );
		_workshopMost.Set( rules.WorkshopMost.ToString(), false );
		// The address field follows the rules only when they change, so typing isn't overwritten
		if ( rules.CloudUrl != _cloudShown )
		{
			_cloudShown = rules.CloudUrl;
			_cloudUrl.Text = rules.CloudUrl;
			_cloudStatus.Text = rules.CloudUrl == "" ? "This server keeps its own workshop." : "In use.";
		}
	}

	// Low / Normal / High / Custom with their layers, lights and sprites; the level in use is marked
	void ShowTable( PicassoServerRules rules )
	{
		_table.DeleteChildren( true );
		TableLine( "", "Layers", "Lights", "Sprites", false ).AddClass( "head" );
		TableLevel( rules, PicassoAdminBudget.Low, "Low" );
		TableLevel( rules, PicassoAdminBudget.Normal, "Normal" );
		TableLevel( rules, PicassoAdminBudget.High, "High" );
		TableLevel( rules, PicassoAdminBudget.Custom, "Custom" );
	}

	void TableLevel( PicassoServerRules rules, string level, string title )
	{
		var budget = PicassoAdminBudget.Of( level, rules.Layers, rules.Lights, rules.Sprites );
		TableLine( title, budget.Layers.ToString(), budget.Lights.ToString(), budget.Sprites.ToString(), rules.Budget == level );
	}

	Sandbox.UI.Panel TableLine( string a, string b, string c, string d, bool picked )
	{
		var line = _table.AddChild<Sandbox.UI.Panel>( "table-line" );
		line.SetClass( "picked", picked );
		line.AddChild( new Sandbox.UI.Label( a ) ).AddClass( "cell-name" );
		line.AddChild( new Sandbox.UI.Label( b ) ).AddClass( "cell" );
		line.AddChild( new Sandbox.UI.Label( c ) ).AddClass( "cell" );
		line.AddChild( new Sandbox.UI.Label( d ) ).AddClass( "cell" );
		return line;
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
