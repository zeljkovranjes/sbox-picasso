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
		AddClass( "split" );
		var side = AddChild<Sandbox.UI.Panel>( "server-side" );
		_which = side.AddChild( new PicassoAdminSegments() );
		_which.AddClass( "views" );
		_which.Add( Things, "Things", "Shares, cosmetics, categories and weapons blocked here" );
		_which.Add( AuthorsList, "Authors", "Authors whose work is hidden here" );
		_which.Add( PlayersList, "Players", "Players with something turned off" );
		_which.Add( AddList, "Add", "Block a cosmetic, a category, skins on a weapon, a prop or a game's props" );
		_which.Set( PicassoUiMemory.Get( "server/blocked/view", Things ) );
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
