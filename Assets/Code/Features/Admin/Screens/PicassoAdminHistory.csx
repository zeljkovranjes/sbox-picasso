/// <summary>
/// History: what is held back on this server and what happened, under one tab. A row of filters on top picks the
/// list under it, remembered in <c>server/history/view</c>:
/// - Held back now (<see cref="PicassoAdminBlocked"/>, the first): blocked things, hidden authors, players with
///   something turned off, and Add.
/// - Reports (<see cref="PicassoAdminModeration"/>): shares players reported, and shares held back by reports.
/// - Log (<see cref="PicassoAdminLogScreen"/>): what you changed, newest first.
/// The window opens a filter straight away by putting it in that memory before it shows the tab ("blocked",
/// "reports", "log").
/// </summary>
public sealed class PicassoAdminHistory : PicassoAdminScreen
{
	public const string HeldView = "held";
	public const string ReportsView = "reports";
	public const string LogView = "log";
	public const string MemoryKey = "server/history/view";

	PicassoAdminNavigator _owner;
	PicassoAdminSegments _which;
	Sandbox.UI.Panel _body;
	PicassoAdminScreen _child;
	string _query = "";

	public PicassoAdminHistory( PicassoAdminNavigator owner )
	{
		_owner = owner;
		AddClass( "admin-history" );
		_which = AddChild( new PicassoAdminSegments() );
		_which.AddClass( "history-filters" );
		_which.Add( HeldView, "Held back now", "Everything blocked or turned off on this server, each with its undo" );
		_which.Add( ReportsView, "Reports", "Shares players reported, and shares held back by reports" );
		_which.Add( LogView, "Log", "What you changed, newest first" );
		System.Action<string> which = value =>
		{
			PicassoUiMemory.Set( MemoryKey, value );
			ShowView( value );
		};
		_which.Changed = which;
		_body = AddChild<Sandbox.UI.Panel>( "history-body" );

		var kept = PicassoUiMemory.Get( MemoryKey, HeldView );
		if ( kept != ReportsView && kept != LogView ) kept = HeldView;
		_which.Set( kept );
		ShowView( kept );
	}

	/// <summary>The filter shown (<see cref="HeldView"/>, <see cref="ReportsView"/> or <see cref="LogView"/>).</summary>
	public string View => _which.Value;

	void ShowView( string view )
	{
		if ( _child is not null && _child.IsValid() ) _child.Delete( true );
		PicassoAdminScreen screen = null;
		if ( view == ReportsView ) screen = new PicassoAdminModeration( _owner );
		else if ( view == LogView ) screen = new PicassoAdminLogScreen( _owner );
		else screen = new PicassoAdminBlocked( _owner );
		_child = _body.AddChild( screen );
		_child.Refresh();
		_child.Search( _query );
	}

	public override bool Polls => _child is not null && _child.Polls;

	public override bool Back() => _child is not null && _child.Back();

	public override bool Turn( int pages ) => _child is not null && _child.Turn( pages );

	public override void Refresh()
	{
		if ( _child is not null ) _child.Refresh();
	}

	public override void Search( string query )
	{
		_query = query ?? "";
		if ( _child is not null ) _child.Search( _query );
	}
}
