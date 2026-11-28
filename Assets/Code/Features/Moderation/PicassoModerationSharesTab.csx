/// <summary>
/// The Shares tab: every share the server keeps, searched by name words, author (Steam id), kind and status (live,
/// held, deleted, auto-denied, waiting for the automated review, all), a page at a time with the server's cursors.
/// Picking one shows its preview and the actions: Hold, Delete (Undo restores), Restore, and Allow for one the
/// automated review denied or that waits for it. The search runs 0.4 s after the last key, or on Enter.
/// </summary>
public sealed class PicassoModerationSharesTab : Sandbox.UI.Panel
{
	const float SearchDelay = 0.4f;

	PicassoModerationWindow _window;
	PicassoTextField _words;
	PicassoTextField _author;
	PicassoDropdown _kind;
	PicassoDropdown _status;
	Sandbox.UI.Panel _list;
	// The picked one: a scrolling body over a footer that keeps the actions in sight
	Sandbox.UI.Panel _pane;
	Sandbox.UI.Panel _detail;
	PicassoModerationPager _pager;
	List<PicassoModerationShare> _shares = new List<PicassoModerationShare>();
	List<Sandbox.UI.Panel> _rows = new List<Sandbox.UI.Panel>();
	string _typedWords = "";
	string _typedAuthor = "";
	float _typedAt = -1f;
	int _asked;
	int _picked = -1;

	public PicassoModerationSharesTab( PicassoModerationWindow window )
	{
		_window = window;
		AddClass( "mod-tab" );
		AddClass( "mod-split" );

		var left = PicassoModerationUi.Box( this, "mod-side" );
		var head = PicassoModerationUi.Box( left, "mod-head mod-filters" );
		_words = PicassoModerationUi.Field( head, "Name or words" );
		_author = PicassoModerationUi.Field( head, "Author Steam id" );
		System.Func<string, bool> enter = button =>
		{
			if ( button != "enter" ) return false;
			Search();
			return true;
		};
		_words.Keys = enter;
		_author.Keys = enter;
		var drops = PicassoModerationUi.Box( left, "mod-tools" );
		_kind = drops.AddChild( new PicassoDropdown() );
		_kind.Add( "", "Every kind" );
		for ( int i = 0; i < PicassoWorkshopPage.KindCount; i++ ) _kind.Add( PicassoWorkshopPage.KindAt( i ), PicassoModerationWords.KindLabel( PicassoWorkshopPage.KindAt( i ) ) );
		_kind.Set( "", false );
		_status = drops.AddChild( new PicassoDropdown() );
		_status.Add( "all", "Any status" );
		_status.Add( "live", "Live" );
		_status.Add( "held", "Held" );
		_status.Add( "deleted", "Deleted" );
		_status.Add( "autodenied", "Auto-denied" );
		_status.Add( "pending", "Waiting for auto-review" );
		_status.Add( "fallback", "Passed by word list only" );
		_status.Set( "all", false );
		System.Action<string> changed = v => Search();
		_kind.Changed = changed;
		_status.Changed = changed;
		_list = PicassoModerationUi.Box( left, "mod-list picasso-scroll" );
		_pager = left.AddChild( new PicassoModerationPager() );
		System.Action turned = Load;
		_pager.Turned = turned;
		_pane = PicassoModerationUi.Box( this, "mod-pane" );
		_detail = PicassoModerationUi.Box( _pane, "mod-detail picasso-scroll" );
		PicassoModerationUi.State( _detail, "empty", "Pick a share to see it." );
		Search();
	}

	/// <summary>Shares by this author (a Steam id), every status.</summary>
	public void ByAuthor( string author )
	{
		_author.Text = author ?? "";
		_words.Text = "";
		_status.Set( "all", false );
		Search();
	}

	/// <summary>Shares with this status ("autodenied", "held", …).</summary>
	public void WithStatus( string status )
	{
		_status.Set( status, false );
		Search();
	}

	public override void Tick()
	{
		base.Tick();
		// Debounced: the search runs once typing stops (strings compared, nothing made)
		var words = _words.Text ?? "";
		var author = _author.Text ?? "";
		if ( words != _typedWords || author != _typedAuthor )
		{
			_typedWords = words;
			_typedAuthor = author;
			_typedAt = RealTime.Now;
		}
		if ( _typedAt >= 0f && RealTime.Now - _typedAt >= SearchDelay )
		{
			_typedAt = -1f;
			Search();
		}
	}

	void Search()
	{
		_typedAt = -1f;
		_typedWords = _words.Text ?? "";
		_typedAuthor = _author.Text ?? "";
		_pager.Reset();
		Load();
	}

	void Load()
	{
		var asked = ++_asked;
		var query = "st=" + _status.Value;
		var words = (_words.Text ?? "").Trim();
		var author = (_author.Text ?? "").Trim();
		if ( words != "" ) query += "&q=" + _window.Client.Text( words );
		if ( author != "" )
		{
			if ( !PicassoModerationWords.IsSteamId( author ) )
			{
				PicassoModerationUi.Clear( _list );
				PicassoModerationUi.State( _list, "error", "The author is a Steam id: 17 digits starting 7656." );
				return;
			}
			query += "&au=" + author;
		}
		if ( _kind.Value != "" ) query += "&k=" + _kind.Value;
		if ( _pager.Query != "" ) query += "&" + _pager.Query;
		PicassoModerationUi.Clear( _list );
		_rows.Clear();
		PicassoModerationUi.State( _list, "loading", "Searching…" );
		System.Action<PicassoModerationReply> heard = reply =>
		{
			if ( asked != _asked || !IsValid ) return;
			PicassoModerationUi.Clear( _list );
			if ( !reply.Ok )
			{
				PicassoModerationUi.State( _list, "error", reply.Error );
				return;
			}
			_pager.Answered( reply.Next, reply.Shares.Count );
			_shares = reply.Shares;
			_picked = -1;
			if ( _shares.Count == 0 ) PicassoModerationUi.State( _list, "empty", "No shares match." );
			for ( int i = 0; i < _shares.Count; i++ ) _rows.Add( AddRow( i, _shares[i] ) );
		};
		_window.Client.Ask( "shares", query, heard );
	}

	Sandbox.UI.Panel AddRow( int index, PicassoModerationShare share )
	{
		var row = PicassoModerationUi.Box( _list, "mod-row tall" );
		PicassoModerationUi.Icon( row, PicassoModerationWords.KindIcon( share.Kind ), "row-icon" );
		var words = PicassoModerationUi.Box( row, "row-words" );
		var top = PicassoModerationUi.Box( words, "row-line" );
		PicassoModerationUi.Text( top, share.Name, "row-name" );
		StatusChips( top, share );
		var bottom = PicassoModerationUi.Box( words, "row-line" );
		PicassoModerationUi.Text( bottom, PicassoModerationWords.KindLabel( share.Kind ), "row-meta" );
		PicassoModerationUi.Name( bottom, share.AuthorName, share.AuthorRole, "row-meta" );
		var right = PicassoModerationUi.Box( row, "row-end" );
		PicassoModerationUi.Text( right, "+" + share.Ups + " / -" + share.Downs, "row-number" );
		if ( share.Reported > 0 ) PicassoModerationUi.Text( right, share.Reported + " reports", "row-meta" );
		System.Action pick = () => Pick( index );
		row.AddEventListener( "onclick", pick );
		return row;
	}

	static void StatusChips( Sandbox.UI.Panel parent, PicassoModerationShare share )
	{
		if ( share.Deleted ) PicassoModerationUi.Chip( parent, "DELETED", "red" );
		if ( share.Held ) PicassoModerationUi.Chip( parent, "HELD", "" );
		if ( share.Hidden ) PicassoModerationUi.Chip( parent, "UNLISTED", "dim" );
		if ( share.Jev is not null && share.Jev.State == "denied" ) PicassoModerationUi.Chip( parent, "AUTO-DENIED", "red" );
		if ( share.Jev is not null && share.Jev.State == "pending" ) PicassoModerationUi.Chip( parent, "AUTO-REVIEW WAITING", "dim" );
		if ( share.Jev is not null && share.Jev.ReviewedBy == "regex-fallback" ) PicassoModerationUi.Chip( parent, "WORD LIST ONLY", "dim" );
	}

	void Pick( int index )
	{
		if ( index < 0 || index >= _shares.Count ) return;
		_picked = index;
		for ( int i = 0; i < _rows.Count; i++ ) _rows[i].SetClass( "picked", i == index );
		ShowDetail( _shares[index] );
	}

	void ShowDetail( PicassoModerationShare share )
	{
		PicassoModerationUi.Clear( _pane );
		_detail = PicassoModerationUi.Box( _pane, "mod-detail picasso-scroll" );
		var asked = _asked;
		var head = PicassoModerationUi.Box( _detail, "detail-head" );
		PicassoModerationUi.Icon( head, PicassoModerationWords.KindIcon( share.Kind ), "detail-icon" );
		var titles = PicassoModerationUi.Box( head, "detail-titles" );
		PicassoModerationUi.Text( titles, share.Name, "detail-title" );
		var chips = PicassoModerationUi.Box( titles, "row-line" );
		PicassoModerationUi.Chip( chips, PicassoModerationWords.KindLabel( share.Kind ), "dim" );
		StatusChips( chips, share );

		var author = PicassoModerationUi.Box( _detail, "detail-section" );
		PicassoModerationUi.Text( author, "Author", "section-title" );
		var line = PicassoModerationUi.Box( author, "row-line" );
		PicassoModerationUi.Name( line, share.AuthorName, share.AuthorRole, "detail-name" );
		PicassoModerationUi.Text( line, share.Author, "row-meta" );
		var tools = PicassoModerationUi.Box( author, "mod-actions" );
		var steamId = share.Author;
		var name = share.AuthorName;
		System.Action user = () => _window.ShowUser( steamId );
		System.Action message = () => _window.MessageUser( steamId, name );
		tools.AddChild( new PicassoButton( "Open user", "secondary", user ) );
		tools.AddChild( new PicassoButton( "Message", "secondary", message ) );

		var preview = PicassoModerationUi.Box( _detail, "detail-section" );
		PicassoModerationUi.Text( preview, "Preview", "section-title" );
		if ( !string.IsNullOrEmpty( share.Description ) ) PicassoModerationUi.Text( preview, share.Description, "detail-quote" );
		PicassoModerationUi.Text( preview, "Published " + PicassoModerationWords.TimeOf( PicassoModerationWords.MsOfTicks( share.Created ) ) + " UTC" + (share.HasCode ? ", has code" : ""), "row-meta" );
		if ( !string.IsNullOrEmpty( share.Words ) ) PicassoModerationUi.Text( preview, "Inside: " + share.Words, "detail-text" );
		var item = PicassoModerationUi.Text( preview, "Loading what it holds…", "detail-code" );
		System.Action<PicassoModerationReply> heard = reply =>
		{
			if ( asked != _asked || !item.IsValid() ) return;
			item.Text = reply.Ok ? PicassoModerationPreview.Readable( reply.Item ) : reply.Error;
		};
		_window.Client.Ask( "preview", "id=" + share.Id, heard );

		if ( share.Jev is not null ) PicassoModerationReportsTab.ShowJev( _detail, share.Jev );

		var act = PicassoModerationUi.Box( _pane, "detail-section detail-foot" );
		PicassoModerationUi.Text( act, "Action", "section-title" );
		var reason = PicassoModerationUi.Field( act, "Reason (kept in the audit log; optional)" );
		var buttons = PicassoModerationUi.Box( act, "mod-actions" );
		var id = share.Id;
		System.Action reload = Load;
		System.Func<string> reasonQuery = () =>
		{
			var r = (reason.Text ?? "").Trim();
			return r == "" ? "" : "&r=" + _window.Client.Text( r );
		};
		System.Action restore = () => PicassoModerationActions.Send( _window, this, "restore", "id=" + id, reload );
		var denied = share.Jev is not null && (share.Jev.State == "denied" || share.Jev.State == "pending");
		if ( denied )
		{
			System.Action allow = () => PicassoModerationActions.Send( _window, this, "allow", "id=" + id + reasonQuery.Invoke(), reload );
			buttons.AddChild( new PicassoButton( "Allow (overturn)", "primary", allow ) );
		}
		if ( !share.Held && !share.Deleted )
		{
			System.Action hold = () => PicassoModerationActions.SendWithUndo( _window, this, "hold", "id=" + id + reasonQuery.Invoke(), reload, restore );
			buttons.AddChild( new PicassoButton( "Hold", "secondary", hold ) );
		}
		if ( share.Held || share.Deleted )
		{
			System.Action restoreNow = () => PicassoModerationActions.Send( _window, this, "restore", "id=" + id + reasonQuery.Invoke(), reload );
			buttons.AddChild( new PicassoButton( "Restore", "secondary", restoreNow ) );
		}
		if ( !share.Deleted )
		{
			System.Action delete = () => PicassoModerationActions.SendWithUndo( _window, this, "remove", "id=" + id + "&ns=1" + reasonQuery.Invoke(), reload, restore );
			System.Action strike = () => PicassoModerationActions.SendWithUndo( _window, this, "remove", "id=" + id + reasonQuery.Invoke(), reload, restore );
			buttons.AddChild( new PicassoButton( "Delete", "destructive", delete ) );
			buttons.AddChild( new PicassoButton( "Delete + strike", "destructive", strike ) );
		}
		if ( share.Jev is not null )
		{
			System.Action recheck = () => PicassoModerationActions.Send( _window, this, "recheck", "id=" + id, reload );
			buttons.AddChild( new PicassoButton( "Re-check with Jev", "secondary", recheck ) );
		}
		if ( denied ) PicassoModerationUi.Text( act, "Allowing publishes it; the author is never told about the denial.", "detail-text dim" );
	}
}
