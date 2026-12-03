/// <summary>
/// Blocked, Reports: the shares players reported in the workshop this server keeps, most reported first, 20 a page
/// (shares hidden by reports first: they wait for you). Each can be restored (reports cleared, listed again), blocked
/// with every copy (by fingerprint), its author stopped from publishing, or deleted for good; right-click adds hiding
/// everything the author publishes. Asked for again every few seconds while shown. A server on Picasso's shared
/// workshop has none here: its staff look after reports.
/// </summary>
public sealed class PicassoAdminModeration : PicassoAdminScreen
{
	Sandbox.UI.Panel _list;
	PicassoAdminPager _pager;
	Sandbox.UI.Label _empty;
	int _page;
	string _shownKey = "";
	string _query = "";
	PicassoAdminRows Kit;

	PicassoAdminNavigator Owner => Kit.Owner;
	PicassoServerRulesSystem Server => Kit.Server;
	PicassoAdminWorkshop Workshop => Owner.GameScene.GetSystem<PicassoAdminWorkshop>();

	public PicassoAdminModeration( PicassoAdminNavigator owner )
	{
		Kit = new PicassoAdminRows( owner );
		AddClass( "admin-moderation" );
		AddClass( "column" );
		AddClass( "picasso-scroll" );
		_list = AddChild<Sandbox.UI.Panel>( "admin-list" );
		_empty = Kit.Note( this, "" );
		_pager = AddChild( new PicassoAdminPager() );
		System.Action<int> picked = page =>
		{
			_page = page;
			PicassoUiMemory.SetNumber( "server/page/workshop", page );
			Refresh();
		};
		_pager.Picked = picked;
		_page = PicassoUiMemory.GetNumber( "server/page/workshop", 0 );
	}

	public override bool Polls => true;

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
		// Hidden by reports first (they wait for you), then reported, as the workshop orders them
		var shown = new List<PicassoShare>();
		var workshop = Workshop;
		var reported = workshop is null ? new List<PicassoShare>() : workshop.Reported();
		foreach ( var share in reported )
			if ( share is not null && share.Held && Passes( share ) ) shown.Add( share );
		foreach ( var share in reported )
			if ( share is not null && !share.Held && share.Reported > 0 && Passes( share ) ) shown.Add( share );

		_page = PicassoAdminPaging.Clamp( _page, shown.Count );
		var first = PicassoAdminPaging.First( _page );
		// Polled every few seconds: rebuilt only when what it shows changed, so hovering isn't lost
		var key = _page + "|" + Server.Version;
		for ( int i = first; i < shown.Count && i < first + PicassoAdminPaging.PerPage; i++ ) key += "|" + shown[i].Id + ":" + shown[i].Reported + ":" + shown[i].Held;
		if ( key != _shownKey )
		{
			_shownKey = key;
			_list.DeleteChildren( true );
			for ( int i = first; i < shown.Count && i < first + PicassoAdminPaging.PerPage; i++ ) Row( shown[i] );
		}
		_pager.Show( _page, PicassoAdminPaging.Pages( shown.Count ) );

		var text = shown.Count > 0 ? ""
			: _query != "" ? "No shares match \u201c" + _query + "\u201d."
			: Server.Rules.CloudUrl != "" ? "This server uses a shared workshop: its staff look after reports there."
			: "No reports. A share reported by " + Server.Rules.ReportsToUnlist + " players leaves the workshop and waits here for you.";
		_empty.Text = text;
		_empty.SetClass( "hidden", text == "" );
	}

	bool Passes( PicassoShare share ) => _query == "" || Has( share.Name, _query ) || Has( share.AuthorName, _query );

	void Row( PicassoShare share )
	{
		var now = Server.Now;
		var state = share.Held ? "hidden by reports" : share.Reported == 1 ? "1 report" : share.Reported + " reports";
		var detail = PicassoAdminItemKind.Title( share.Kind ) + " by " + share.AuthorName + ", " + state + ", " + PicassoAdminDuration.Ago( share.Created, now );
		var row = _list.AddChild( new PicassoAdminListRow( "", Glyph( share.Kind ), share.Name, detail ) );

		System.Action restore = () => Workshop.Restore( share );
		row.AddAction( "restore", "Restore: clear its reports and list it again", restore );
		System.Action block = () => Workshop.Block( share, PicassoAdminDuration.Forever );
		row.AddAction( "ban", "Block it and every copy on this server", block );
		var author = share.Author;
		var authorName = share.AuthorName;
		var barred = Server.IsMuted( author, PicassoAdminCapability.Publish );
		System.Action bar = () =>
		{
			if ( barred ) Server.Edits.Lift( author, authorName, PicassoAdminCapability.Publish );
			else Server.Edits.Restrict( author, authorName, PicassoAdminCapability.Publish, PicassoAdminDuration.Forever );
		};
		row.AddAction( "hold", "", bar ).SetActive( barred, barred ? "Let its author publish again" : "Stop its author publishing" );
		System.Action remove = () => Workshop.Remove( share );
		row.AddAction( "delete", "Delete it from the workshop for good", remove ).AddClass( "danger" );

		System.Action menu = () =>
		{
			var context = Owner.NewMenu();
			context.Add( "Restore", true, restore );
			context.Add( "Block it and every copy", true, block );
			context.Add( barred ? "Let the author publish" : "Stop the author publishing", true, bar );
			System.Action hideAll = () => Workshop.HideAuthor( author, authorName, new List<string>(), PicassoAdminDuration.Forever );
			context.Add( "Hide everything the author publishes", Server.Rules.AuthorOf( author, now ) is null, hideAll );
			context.Add( "Delete for good", true, remove );
		};
		row.MenuRequested = menu;
	}

	public static string Glyph( string kind )
	{
		switch ( kind )
		{
			case "outfit": return "person";
			case "effect": return "effects";
			case "weapon-effect": return "effects";
			case "viewmodel-effect": return "effects";
			case "finish": return "finish";
			case "cosmetic": return "cosmetic";
			case "cosmeticcategory": return "cosmetic";
			case "cosmetic-skin": return "cosmetic";
			case "weapon": return "weapon";
		}
		return "skins";
	}

	static bool Has( string text, string query ) => (text ?? "").ToLowerInvariant().IndexOf( query ) >= 0;
}
