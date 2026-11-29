/// <summary>
/// Overview, the host's landing in the Server window, one column:
/// - The host: players here and reports waiting (each opens its tab), then "Quick switches (all in Rules)": the main
///   rules and the effects budget, each switch's words in its tooltip.
/// - Everyone else: what the host holds back from you here, and why (so you know why others don't see something of
///   yours). What you see on your own screen is its own tab (<see cref="PicassoAdminMine"/>).
/// </summary>
public sealed class PicassoAdminHome : PicassoAdminScreen
{
	bool _host;
	Sandbox.UI.Label _players;
	Sandbox.UI.Label _reports;
	List<PicassoPropertySection> _sections = new List<PicassoPropertySection>();
	// Parallel lists: iterating a Dictionary whose values are script objects is unavailable to scripts
	List<string> _switchKeys = new List<string>();
	List<PicassoAdminSwitch> _switches = new List<PicassoAdminSwitch>();
	PicassoAdminSegments _budget;
	Sandbox.UI.Panel _heldBack;
	float _countedAt = -100f;
	PicassoAdminRows Kit;

	PicassoAdminNavigator Owner => Kit.Owner;
	PicassoServerRulesSystem Server => Kit.Server;
	PicassoAdminWorkshop Workshop => Owner.GameScene.GetSystem<PicassoAdminWorkshop>();

	public PicassoAdminHome( PicassoAdminNavigator owner )
	{
		Kit = new PicassoAdminRows( owner );
		AddClass( "admin-home" );
		AddClass( "column" );
		AddClass( "picasso-scroll" );
		_host = Server.IsHost;
		if ( _host ) BuildHost();
		else BuildPlayer();
	}

	void BuildHost()
	{
		var stats = AddChild<Sandbox.UI.Panel>( "admin-stats" );
		_players = Stat( stats, "Players here", "players", "Open Players" );
		_reports = Stat( stats, "Reports waiting", "reports", "Open Reports in History" );

		var quick = Section( this, "Quick switches (all in Rules)", true );
		Quick( quick, PicassoAdminCapability.Look );
		Quick( quick, PicassoAdminCapability.Cosmetics );
		Quick( quick, PicassoAdminCapability.Paint );
		Quick( quick, PicassoAdminCapability.Effects );
		Quick( quick, PicassoAdminCapability.WeaponSkins );
		Quick( quick, PicassoAdminCapability.Publish );

		var budgetRow = quick.Add( new PicassoPropertyRow( "Effects budget", "budget" ) );
		budgetRow.AddClass( "wide-row" );
		_budget = budgetRow.AddChild( new PicassoAdminSegments() );
		_budget.Add( PicassoAdminBudget.Low, "Low", PicassoAdminBudget.Of( PicassoAdminBudget.Low, 0, 0, 0 ).Words() );
		_budget.Add( PicassoAdminBudget.Normal, "Normal", PicassoAdminBudget.Of( PicassoAdminBudget.Normal, 0, 0, 0 ).Words() );
		_budget.Add( PicassoAdminBudget.High, "High", PicassoAdminBudget.Of( PicassoAdminBudget.High, 0, 0, 0 ).Words() );
		_budget.Add( PicassoAdminBudget.Custom, "Custom", "Set the numbers in Rules" );
		System.Action<string> level = value => Server.Edits.SetBudget( value );
		_budget.Changed = level;
		PicassoAdminHelp.Add( this, "Your own look always shows.", "Everything else is in Rules, one player's controls in Players. Your own look always shows, and nothing here changes a player's own saves." );
	}

	void BuildPlayer()
	{
		var held = Section( this, "Held back from you here", true );
		var row = held.Add( new PicassoPropertyRow( "By the host", "held" ) );
		row.AddClass( "wide-row" );
		_heldBack = row.AddChild<Sandbox.UI.Panel>( "admin-list" );
	}

	Sandbox.UI.Label Stat( Sandbox.UI.Panel stats, string title, string tab, string tip )
	{
		var tile = stats.AddChild<Sandbox.UI.Panel>( "admin-stat" );
		var number = tile.AddChild( new Sandbox.UI.Label( "0" ) );
		number.AddClass( "stat-number" );
		tile.AddChild( new Sandbox.UI.Label( title ) ).AddClass( "stat-title" );
		tile.Tooltip = tip;
		System.Action open = () => Owner.Open( tab );
		tile.AddEventListener( "onclick", open );
		return number;
	}

	PicassoPropertySection Section( Sandbox.UI.Panel parent, string title, bool open )
	{
		var section = parent.AddChild( new PicassoPropertySection( title, open ) );
		_sections.Add( section );
		return section;
	}

	// A switch with its words in the tooltip only, so the list stays short
	void Quick( PicassoPropertySection section, string what )
	{
		System.Action<bool> changed = on => Server.Edits.SetOn( what, on );
		_switchKeys.Add( what );
		var toggle = Kit.SwitchRow( section, PicassoAdminCapability.Title( what ), "", true, changed );
		if ( toggle.Parent is not null ) toggle.Parent.Tooltip = PicassoAdminCapability.Hint( what );
		_switches.Add( toggle );
	}

	// Reports are counted from the workshop now and then
	public override bool Polls => _host;

	public override void Refresh()
	{
		if ( _host )
		{
			var rules = Server.Rules;
			_players.Text = Math.Max( 0, Connection.All.Count - 1 ).ToString();
			if ( RealTime.Now - _countedAt >= 2f )
			{
				_countedAt = RealTime.Now;
				var waiting = 0;
				foreach ( var share in Workshop.Reported() )
					if ( share is not null && (share.Held || share.Reported > 0) ) waiting++;
				_reports.Text = waiting.ToString();
			}
			for ( int i = 0; i < _switches.Count; i++ ) _switches[i].Set( !rules.Off.Contains( _switchKeys[i] ) );
			_budget.Set( rules.Budget );
		}
		else ShowHeldBack();
	}

	// Each capability the host holds back from you, with the reason
	void ShowHeldBack()
	{
		_heldBack.DeleteChildren( true );
		var any = false;
		foreach ( var what in PicassoAdminCapability.All() )
		{
			var why = Server.WhyHidden( what );
			if ( why == "" ) continue;
			any = true;
			_heldBack.AddChild( new PicassoAdminListRow( "", "preview-off", PicassoAdminCapability.Title( what ), why ) );
		}
		if ( !any ) Kit.Note( _heldBack, "Nothing. Everything you make shows to the others here." );
	}

	public override void Search( string query )
	{
		foreach ( var section in _sections ) section.Filter( query );
	}
}
