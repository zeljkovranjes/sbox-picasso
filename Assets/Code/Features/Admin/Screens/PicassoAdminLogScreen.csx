/// <summary>Log: what you did as an admin on this machine, newest first, 20 a page, searchable.</summary>
public sealed class PicassoAdminLogScreen : PicassoAdminScreen
{
	Sandbox.UI.Panel _list;
	PicassoAdminPager _pager;
	Sandbox.UI.Label _empty;
	int _page;
	string _query = "";
	PicassoAdminRows Kit;

	PicassoServerRulesSystem Server => Kit.Server;

	public PicassoAdminLogScreen( PicassoAdminNavigator owner )
	{
		Kit = new PicassoAdminRows( owner );
		AddClass( "admin-log" );
		AddClass( "column" );
		AddClass( "picasso-scroll" );
		_list = AddChild<Sandbox.UI.Panel>( "admin-list" );
		_empty = Kit.Note( this, "" );
		_pager = AddChild( new PicassoAdminPager() );
		System.Action<int> picked = page =>
		{
			_page = page;
			PicassoUiMemory.SetNumber( "server/page/log", page );
			Refresh();
		};
		_pager.Picked = picked;
		_page = PicassoUiMemory.GetNumber( "server/page/log", 0 );
	}

	public override bool Turn( int pages ) => _pager.Turn( pages );

	public override void Search( string query )
	{
		if ( query == _query ) return;
		_query = query;
		_page = 0;
		Refresh();
	}

	public override void Refresh()
	{
		var entries = Server.AdminLog.Matching( _query );
		_page = PicassoAdminPaging.Clamp( _page, entries.Count );
		_list.DeleteChildren( true );
		var now = Server.Now;
		var first = PicassoAdminPaging.First( _page );
		for ( int i = first; i < entries.Count && i < first + PicassoAdminPaging.PerPage; i++ )
		{
			var entry = entries[i];
			var detail = PicassoAdminDuration.Ago( entry.Ticks, now ) + (entry.Detail == "" ? "" : ", " + entry.Detail);
			_list.AddChild( new PicassoAdminListRow( "", "undo", entry.Action + ": " + entry.Target, detail ) );
		}
		_pager.Show( _page, PicassoAdminPaging.Pages( entries.Count ) );

		var text = entries.Count > 0 ? "" : _query != "" ? "Nothing in the log matches \u201c" + _query + "\u201d." : "Nothing yet. What you change here is written down, newest first.";
		_empty.Text = text;
		_empty.SetClass( "hidden", text == "" );
	}
}
