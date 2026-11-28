/// <summary>
/// Overview, the Server window's landing, in two columns.
/// - The host: on the left players here and reports waiting (each opens its tab), quick switches for the main rules
///   and the effects budget; on the right what you see.
/// - Everyone else: on the left what the host holds back from you here, and why (so you know why others don't see
///   something of yours); on the right what you see.
/// </summary>
public sealed class PicassoAdminHome : PicassoAdminScreen
{
	bool _host;
	Sandbox.UI.Label _players;
	Sandbox.UI.Label _reports;
	List<PicassoPropertySection> _sections = new List<PicassoPropertySection>();
	Sandbox.UI.Panel _side;
	Sandbox.UI.Panel _main;
	// Parallel lists: iterating a Dictionary whose values are script objects is unavailable to scripts
	List<string> _switchKeys = new List<string>();
	List<PicassoAdminSwitch> _switches = new List<PicassoAdminSwitch>();
	PicassoAdminSegments _budget;
	Sandbox.UI.Panel _heldBack;
	PicassoAdminSeeing _seeing;
	float _countedAt = -100f;
	PicassoAdminRows Kit;

	PicassoAdminNavigator Owner => Kit.Owner;
	PicassoServerRulesSystem Server => Kit.Server;
	PicassoAdminWorkshop Workshop => Owner.GameScene.GetSystem<PicassoAdminWorkshop>();

	public PicassoAdminHome( PicassoAdminNavigator owner )
	{
		Kit = new PicassoAdminRows( owner );
		AddClass( "admin-home" );
		AddClass( "split" );
		_side = AddChild<Sandbox.UI.Panel>( "server-side picasso-scroll" );
		_main = AddChild<Sandbox.UI.Panel>( "server-main picasso-scroll" );
		_host = Server.IsHost;
		if ( _host ) BuildHost();
		else BuildPlayer();

		var seeing = Section( _main, "What you see", true );
		_seeing = new PicassoAdminSeeing( Owner, seeing );
		Kit.Note( _main, "Only on your screen, on every server." );
	}

	void BuildHost()
	{
		var stats = _side.AddChild<Sandbox.UI.Panel>( "admin-stats" );
		_players = Stat( stats, "Players here", "players" );
		_reports = Stat( stats, "Reports waiting", "workshop" );

		var quick = Section( _side, "Quick switches", true );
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
		Kit.Note( _side, "Everything else is in Rules, one player's controls in Players. Your own look always shows, and nothing here changes a player's own saves." );
	}

	void BuildPlayer()
	{
		var held = Section( _side, "Held back from you here", true );
		var row = held.Add( new PicassoPropertyRow( "By the host", "held" ) );
		row.AddClass( "wide-row" );
		_heldBack = row.AddChild<Sandbox.UI.Panel>( "admin-list" );
	}

	Sandbox.UI.Label Stat( Sandbox.UI.Panel stats, string title, string tab )
	{
		var tile = stats.AddChild<Sandbox.UI.Panel>( "admin-stat" );
		var number = tile.AddChild( new Sandbox.UI.Label( "0" ) );
		number.AddClass( "stat-number" );
		tile.AddChild( new Sandbox.UI.Label( title ) ).AddClass( "stat-title" );
		tile.Tooltip = "Open " + title.ToLowerInvariant();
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

	void Quick( PicassoPropertySection section, string what )
	{
		System.Action<bool> changed = on => Server.Edits.SetOn( what, on );
		_switchKeys.Add( what );
		_switches.Add( Kit.SwitchRow( section, PicassoAdminCapability.Title( what ), PicassoAdminCapability.Hint( what ), true, changed ) );
	}

	// Reports are counted from the workshop now and then
	public override bool Polls => _host;

	public override bool Turn( int pages ) => _seeing.Turn( pages );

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
		_seeing.Refresh();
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
