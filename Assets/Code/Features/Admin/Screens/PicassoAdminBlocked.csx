/// <summary>
/// Blocked, the host's third tab: what is held back on this server and what happened, under a row of filter chips
/// (remembered in <c>server/blocked/view</c>):
/// - Blocked (<see cref="PicassoAdminBlockedList"/>): players with something off, models, things and authors, each with
///   its undo; "Block something" (bottom right) opens <see cref="PicassoAdminAdd"/> one level deeper.
/// - Allowed models: the allowed list, with "Allow a model".
/// - Reports (<see cref="PicassoAdminModeration"/>): shares players reported in the workshop this server keeps.
/// - Log (<see cref="PicassoAdminLogScreen"/>): what you changed, newest first.
/// </summary>
public sealed class PicassoAdminBlocked : PicassoAdminScreen
{
	public const string BlockedView = "blocked";
	public const string AllowedView = "allowed";
	public const string ReportsView = "reports";
	public const string LogView = "log";
	public const string MemoryKey = "server/blocked/view";

	PicassoAdminNavigator _owner;
	PicassoSegmented _which;
	Sandbox.UI.Panel _chips;
	Sandbox.UI.Panel _body;
	PicassoAdminScreen _child;
	PicassoAdminAdd _adding;
	string _query = "";

	public PicassoAdminBlocked( PicassoAdminNavigator owner )
	{
		_owner = owner;
		AddClass( "admin-blocked" );
		_chips = AddChild<Sandbox.UI.Panel>( "blocked-chips" );
		_which = _chips.AddChild( new PicassoSegmented() );
		_which.AddClass( "blocked-filters" );
		_which.Add( BlockedView, "Blocked", "", "Everything held back on this server, each with its undo" );
		_which.Add( AllowedView, "Allowed models", "", "The models players may wear while Rules says Allowed list" );
		_which.Add( ReportsView, "Reports", "", "Shares players reported in the workshop this server keeps" );
		_which.Add( LogView, "Log", "", "What you changed, newest first" );
		System.Action<string> which = value =>
		{
			PicassoUiMemory.Set( MemoryKey, value );
			ShowView( value );
		};
		_which.Changed = which;
		_body = AddChild<Sandbox.UI.Panel>( "blocked-body" );

		var kept = PicassoUiMemory.Get( MemoryKey, BlockedView );
		if ( kept != AllowedView && kept != ReportsView && kept != LogView ) kept = BlockedView;
		_which.Set( kept, false );
		ShowView( kept );
	}

	/// <summary>The filter shown.</summary>
	public string View => _which.Value;

	void ShowView( string view )
	{
		CloseAdd();
		if ( _child is not null && _child.IsValid() ) _child.Delete( true );
		PicassoAdminScreen screen = null;
		if ( view == ReportsView ) screen = new PicassoAdminModeration( _owner );
		else if ( view == LogView ) screen = new PicassoAdminLogScreen( _owner );
		else screen = new PicassoAdminBlockedList( _owner, view == AllowedView );
		_child = _body.AddChild( screen );
		_child.Refresh();
		_child.Search( _query );
		Foot();
	}

	// The window's footer: Block something / Allow a model on those lists, the add view's own action while it shows
	void Foot()
	{
		var foot = _owner.Footer;
		if ( foot is null ) return;
		foot.DeleteChildren( true );
		if ( _adding is not null )
		{
			var adding = _adding;
			System.Action commit = () => adding.Commit();
			foot.AddChild( new PicassoButton( adding.PrimaryLabel, "primary", commit ) );
			return;
		}
		var view = _which.Value;
		if ( view != BlockedView && view != AllowedView ) return;
		System.Action add = OpenAdd;
		foot.AddChild( new PicassoButton( view == AllowedView ? "Allow a model" : "Block something", "primary", add ) );
	}

	// "Block something" or "Allow a model": one level deeper, in place of the list
	void OpenAdd()
	{
		CloseAdd();
		System.Action done = CloseAdd;
		_adding = _body.AddChild( new PicassoAdminAdd( _owner, _which.Value == AllowedView, done ) );
		_chips.SetClass( "hidden", true );
		Foot();
		if ( _child is not null ) _child.SetClass( "hidden", true );
	}

	void CloseAdd()
	{
		if ( _adding is null ) return;
		if ( _adding.IsValid() ) _adding.Delete( true );
		_adding = null;
		_chips.SetClass( "hidden", false );
		Foot();
		if ( _child is not null )
		{
			_child.SetClass( "hidden", false );
			_child.Refresh();
		}
	}

	public override bool Polls => _adding is null && _child is not null && _child.Polls;

	public override bool Back()
	{
		if ( _adding is not null )
		{
			if ( _adding.Back() ) return true;
			CloseAdd();
			return true;
		}
		return _child is not null && _child.Back();
	}

	public override bool Turn( int pages ) => _adding is null && _child is not null && _child.Turn( pages );

	public override void Refresh()
	{
		if ( _adding is null && _child is not null ) _child.Refresh();
	}

	public override void Search( string query )
	{
		_query = query ?? "";
		if ( _child is not null ) _child.Search( _query );
	}
}
