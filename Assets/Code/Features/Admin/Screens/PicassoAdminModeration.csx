/// <summary>
/// Workshop moderation: on the left which list (Reported, Held back) and how long a block lasts; on the right the
/// shares players reported (most reported first) or held back by reports, 20 a page. Each can be restored (reports
/// cleared, listed again), deleted for good, blocked with every copy (by fingerprint), or its author blocked from
/// publishing; right-click adds hiding everything the author makes. Asked for again every few seconds while shown.
/// </summary>
public sealed class PicassoAdminModeration : PicassoAdminScreen
{
	const string ReportedList = "reported";
	const string HeldList = "held";

	PicassoAdminSegments _which;
	PicassoAdminSegments _duration;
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
		AddClass( "split" );
		var side = AddChild<Sandbox.UI.Panel>( "server-side" );
		_which = side.AddChild( new PicassoAdminSegments() );
		_which.AddClass( "views" );
		_which.Add( ReportedList, "Reported", "Shares players reported that still show" );
		_which.Add( HeldList, "Held back", "Shares hidden by reports, waiting for you" );
		_which.Set( PicassoUiMemory.Get( "server/workshop/view", ReportedList ) );
		System.Action<string> which = value =>
		{
			_page = 0;
			PicassoUiMemory.Set( "server/workshop/view", value );
			Refresh();
		};
		_which.Changed = which;

		side.AddChild( new Sandbox.UI.Label( "Blocks last" ) ).AddClass( "side-title" );
		_duration = side.AddChild( new PicassoAdminSegments() );
		foreach ( var choice in PicassoAdminDuration.Choices() ) _duration.Add( choice, PicassoAdminDuration.Title( choice ), "How long a block lasts" );
		_duration.Set( PicassoAdminDuration.Forever );
		Kit.Note( side, "Restore lists a share again and clears its reports. Block hides it and every copy here. Delete removes it from the workshop for good." );

		var main = AddChild<Sandbox.UI.Panel>( "server-main picasso-scroll" );
		_list = main.AddChild<Sandbox.UI.Panel>( "admin-list" );
		_empty = Kit.Note( main, "" );
		_pager = main.AddChild( new PicassoAdminPager() );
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
		var held = _which.Value == HeldList;
		var shown = new List<PicassoShare>();
		foreach ( var share in Workshop.Reported() )
		{
			if ( share is null || share.Held != held ) continue;
			if ( !held && share.Reported <= 0 ) continue;
			if ( _query != "" && !Has( share.Name, _query ) && !Has( share.AuthorName, _query ) ) continue;
			shown.Add( share );
		}

		_page = PicassoAdminPaging.Clamp( _page, shown.Count );
		var first = PicassoAdminPaging.First( _page );
		// Polled every few seconds: rebuilt only when what it shows changed, so hovering isn't lost
		var key = _page + "|" + Server.Version + "|" + _which.Value;
		for ( int i = first; i < shown.Count && i < first + PicassoAdminPaging.PerPage; i++ ) key += "|" + shown[i].Id + ":" + shown[i].Reported;
		if ( key != _shownKey )
		{
			_shownKey = key;
			_list.DeleteChildren( true );
			for ( int i = first; i < shown.Count && i < first + PicassoAdminPaging.PerPage; i++ ) Row( shown[i] );
		}
		_pager.Show( _page, PicassoAdminPaging.Pages( shown.Count ) );

		var text = shown.Count > 0 ? ""
			: _query != "" ? "No shares match \u201c" + _query + "\u201d."
			: held ? "Nothing is held back. A share reported by " + Server.Rules.ReportsToUnlist + " players waits here for you."
			: "No reports. Shares players report show here, most reported first.";
		_empty.Text = text;
		_empty.SetClass( "hidden", text == "" );
	}

	void Row( PicassoShare share )
	{
		var now = Server.Now;
		var detail = PicassoAdminItemKind.Title( share.Kind ) + " by " + share.AuthorName + ", " + share.Reported + (share.Reported == 1 ? " report, " : " reports, ") + PicassoAdminDuration.Ago( share.Created, now );
		var row = _list.AddChild( new PicassoAdminListRow( "", Glyph( share.Kind ), share.Name, detail ) );

		System.Action restore = () => Workshop.Restore( share );
		row.AddAction( "restore", "Restore: clear its reports and list it again", restore );
		System.Action block = () => Workshop.Block( share, _duration.Value );
		row.AddAction( "ban", "Block it and every copy on this server", block );
		var author = share.Author;
		var authorName = share.AuthorName;
		var barred = Server.IsMuted( author, PicassoAdminCapability.Publish );
		System.Action bar = () =>
		{
			if ( barred ) Server.Edits.Lift( author, authorName, PicassoAdminCapability.Publish );
			else Server.Edits.Restrict( author, authorName, PicassoAdminCapability.Publish, _duration.Value );
		};
		row.AddAction( "hold", "", bar ).SetActive( barred, barred ? "Let its author publish again" : "Block its author from publishing" );
		System.Action remove = () => Workshop.Remove( share );
		row.AddAction( "delete", "Delete it from the workshop for good", remove ).AddClass( "danger" );

		System.Action menu = () =>
		{
			var context = Owner.NewMenu();
			context.Add( "Restore", true, restore );
			context.Add( "Block it and every copy", true, block );
			context.Add( barred ? "Let the author publish" : "Block the author from publishing", true, bar );
			System.Action hideAll = () => Workshop.HideAuthor( author, authorName, new List<string>(), _duration.Value );
			context.Add( "Hide everything the author makes", Server.Rules.AuthorOf( author, now ) is null, hideAll );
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
