/// <summary>
/// The Reports tab: the queue (reported shares, reported reviews and submissions the automated review held), most
/// urgent first, on the left; the picked entry on the right: what it is (preview, contents, code or the review), its
/// author with strikes and bans, the reasons and who reported it, the automated review's scores, a reason field and the
/// actions. Keys: J/K move, D dismiss, X delete. Deleting and holding can be undone from the toast; a dismiss is one
/// line in the audit log and needs no confirmation.
/// </summary>
public sealed class PicassoModerationReportsTab : Sandbox.UI.Panel
{
	PicassoModerationWindow _window;
	PicassoModerationQueue _queue = new PicassoModerationQueue();
	PicassoSegmented _filter;
	Sandbox.UI.Panel _list;
	// The picked one: a scrolling body over a footer that keeps the actions in sight
	Sandbox.UI.Panel _pane;
	Sandbox.UI.Panel _detail;
	PicassoModerationPager _pager;
	Sandbox.UI.Label _count;
	PicassoTextField _reason;
	List<Sandbox.UI.Panel> _rows = new List<Sandbox.UI.Panel>();
	// Which answer is current: an answer for an entry no longer shown is dropped
	int _asked;
	string _shownTarget = "";
	bool _busy;

	public PicassoModerationReportsTab( PicassoModerationWindow window )
	{
		_window = window;
		AddClass( "mod-tab" );
		AddClass( "mod-split" );

		var left = PicassoModerationUi.Box( this, "mod-side" );
		var head = PicassoModerationUi.Box( left, "mod-head" );
		_filter = head.AddChild( new PicassoSegmented() );
		_filter.AddClass( "mod-filter" );
		_filter.Add( "all", "All", "", "Everything in the queue" );
		_filter.Add( "share", "Shares", "", "Reported shares" );
		_filter.Add( "review", "Reviews", "", "Reported reviews" );
		_filter.Add( "auto", "Auto", "", "Held by the automated review" );
		_filter.Set( "all", false );
		System.Action<string> filtered = f => ShowList();
		_filter.Changed = filtered;
		var tools = PicassoModerationUi.Box( left, "mod-tools" );
		_count = PicassoModerationUi.Text( tools, "", "mod-count" );
		PicassoModerationUi.Box( tools, "mod-spacer" );
		System.Action denied = () => _window.ShowSharesWith( "autodenied" );
		tools.AddChild( new PicassoButton( "Auto-denied", "ghost", denied ) ).AddClass( "mod-small" );
		System.Action refresh = Refresh;
		tools.AddChild( new PicassoIconButton( "reset", "Refresh the queue", "", refresh ) );
		_list = PicassoModerationUi.Box( left, "mod-list picasso-scroll" );
		_pager = left.AddChild( new PicassoModerationPager() );
		System.Action turned = Load;
		_pager.Turned = turned;

		_pane = PicassoModerationUi.Box( this, "mod-pane" );
		_detail = PicassoModerationUi.Box( _pane, "mod-detail picasso-scroll" );
		Refresh();
	}

	/// <summary>Asks the first page of the queue again.</summary>
	public void Refresh()
	{
		_pager.Reset();
		Load();
	}

	void Load()
	{
		var asked = ++_asked;
		PicassoModerationUi.Clear( _list );
		_rows.Clear();
		PicassoModerationUi.State( _list, "loading", "Loading the queue…" );
		System.Action<PicassoModerationReply> heard = reply =>
		{
			if ( asked != _asked || !IsValid ) return;
			if ( !reply.Ok )
			{
				PicassoModerationUi.Clear( _list );
				PicassoModerationUi.State( _list, "error", reply.Error );
				return;
			}
			_pager.Answered( reply.Next, reply.Entries.Count );
			_queue.Fill( reply.Entries );
			ShowList();
		};
		_window.Client.Ask( "reports", _pager.Query, heard );
	}

	// The rows the filter lets through; the pick moves to the first shown when the picked one is filtered out
	void ShowList()
	{
		PicassoModerationUi.Clear( _list );
		_rows.Clear();
		var shown = 0;
		for ( int i = 0; i < _queue.Entries.Count; i++ )
		{
			var entry = _queue.Entries[i];
			if ( !Passes( entry ) )
			{
				_rows.Add( null );
				continue;
			}
			_rows.Add( AddRow( i, entry ) );
			shown++;
		}
		_count.Text = shown == 1 ? "1 IN THE QUEUE" : shown + " IN THE QUEUE";
		if ( shown == 0 ) PicassoModerationUi.State( _list, "empty", _queue.Entries.Count == 0 ? "Nothing to review. The queue is clear." : "Nothing of this kind on this page." );
		if ( _queue.Current is null || !Passes( _queue.Current ) )
		{
			for ( int i = 0; i < _queue.Entries.Count; i++ )
			{
				if ( !Passes( _queue.Entries[i] ) ) continue;
				_queue.Pick( i );
				break;
			}
		}
		ShowPick();
	}

	bool Passes( PicassoModerationEntry entry )
	{
		var filter = _filter.Value;
		if ( filter == "all" ) return true;
		if ( filter == "auto" ) return entry.IsAuto;
		if ( filter == "review" ) return entry.Kind == PicassoModerationEntry.ReviewKind;
		return entry.Kind == PicassoModerationEntry.ShareKind;
	}

	Sandbox.UI.Panel AddRow( int index, PicassoModerationEntry entry )
	{
		var row = PicassoModerationUi.Box( _list, "mod-row tall" );
		var share = entry.Share;
		var kind = entry.IsReview ? "review" : share is null ? "" : share.Kind;
		PicassoModerationUi.Icon( row, PicassoModerationWords.KindIcon( kind ), "row-icon" );
		var words = PicassoModerationUi.Box( row, "row-words" );
		var top = PicassoModerationUi.Box( words, "row-line" );
		PicassoModerationUi.Text( top, Title( entry ), "row-name" );
		if ( entry.IsReview && entry.Review is not null ) PicassoModerationUi.Stars( top, entry.Review.Stars );
		if ( entry.IsAuto ) PicassoModerationUi.Chip( top, "AUTO", "" );
		if ( entry.Held ) PicassoModerationUi.Chip( top, "HELD", "" );
		if ( entry.Deleted ) PicassoModerationUi.Chip( top, "DELETED", "red" );
		var bottom = PicassoModerationUi.Box( words, "row-line" );
		PicassoModerationUi.Text( bottom, entry.IsReview ? "REVIEW" : PicassoModerationWords.KindLabel( kind ), "row-meta" );
		PicassoText.Separator( bottom );
		PicassoModerationUi.Text( bottom, string.IsNullOrEmpty( entry.OwnerName ) ? entry.Owner : entry.OwnerName, "row-meta" );
		var right = PicassoModerationUi.Box( row, "row-end" );
		if ( entry.IsAuto && entry.Jev is not null ) PicassoModerationUi.Text( right, "RISK " + entry.Jev.Risk, "row-number" );
		else PicassoModerationUi.Text( right, entry.Reporters == 1 ? "1 REPORT" : entry.Reporters + " REPORTS", "row-number" );
		PicassoModerationUi.Text( right, entry.Reasons ?? "", "row-meta" );
		System.Action pick = () =>
		{
			_queue.Pick( index );
			ShowPick();
		};
		row.AddEventListener( "onclick", pick );
		return row;
	}

	static string Title( PicassoModerationEntry entry )
	{
		if ( entry.IsReview && entry.Review is not null ) return "Review on " + entry.Review.ShareName;
		return entry.Share is null ? "(no share)" : entry.Share.Name;
	}

	// The picked row marked, its detail shown (again only when another entry is picked)
	void ShowPick()
	{
		for ( int i = 0; i < _rows.Count; i++ )
		{
			var row = _rows[i];
			if ( row is not null && row.IsValid() ) row.SetClass( "picked", i == _queue.Picked );
		}
		var entry = _queue.Current;
		var target = entry is null ? "" : entry.TargetId;
		if ( target == _shownTarget && target != "" ) return;
		_shownTarget = target;
		ShowDetail( entry );
	}

	void ShowDetail( PicassoModerationEntry entry )
	{
		PicassoModerationUi.Clear( _pane );
		_detail = PicassoModerationUi.Box( _pane, "mod-detail picasso-scroll" );
		_reason = null;
		if ( entry is null )
		{
			PicassoModerationUi.State( _detail, "empty", "Pick something in the queue." );
			return;
		}
		var asked = _asked;
		var share = entry.Share;

		// What it is
		var head = PicassoModerationUi.Box( _detail, "detail-head" );
		PicassoModerationUi.Icon( head, PicassoModerationWords.KindIcon( entry.IsReview ? "review" : share is null ? "" : share.Kind ), "detail-icon" );
		var titles = PicassoModerationUi.Box( head, "detail-titles" );
		PicassoModerationUi.Text( titles, Title( entry ), "detail-title" );
		var chips = PicassoModerationUi.Box( titles, "row-line" );
		PicassoModerationUi.Chip( chips, entry.IsReview ? "REVIEW" : PicassoModerationWords.KindLabel( share is null ? "" : share.Kind ), "dim" );
		if ( entry.IsAuto ) PicassoModerationUi.Chip( chips, "AUTO-REVIEW", "" );
		if ( entry.Held ) PicassoModerationUi.Chip( chips, "HELD", "" );
		if ( entry.Deleted ) PicassoModerationUi.Chip( chips, "DELETED, RESTORABLE 30 DAYS", "red" );

		// The author: strikes, pause and ban from the user lookup
		var owner = entry.Owner;
		var author = PicassoModerationUi.Box( _detail, "detail-section" );
		PicassoModerationUi.Text( author, "Author", "section-title" );
		var authorLine = PicassoModerationUi.Box( author, "row-line" );
		PicassoModerationUi.Text( authorLine, string.IsNullOrEmpty( entry.OwnerName ) ? owner : entry.OwnerName, "detail-name" );
		PicassoModerationUi.Text( authorLine, owner, "row-meta" );
		var standing = PicassoModerationUi.Text( author, "Looking up…", "detail-text dim" );
		var authorTools = PicassoModerationUi.Box( author, "mod-actions" );
		System.Action lookUp = () => _window.ShowUser( owner );
		authorTools.AddChild( new PicassoButton( "Open user", "secondary", lookUp ) );
		System.Action message = () => _window.MessageUser( owner, entry.OwnerName );
		authorTools.AddChild( new PicassoButton( "Message", "secondary", message ) );
		System.Action<PicassoModerationReply> heardUser = reply =>
		{
			if ( asked != _asked || !standing.IsValid() ) return;
			if ( !reply.Ok || reply.User is null )
			{
				standing.Text = reply.Error;
				return;
			}
			var user = reply.User;
			var words = user.Strikes == 1 ? "1 strike" : user.Strikes + " strikes";
			words += ", " + user.Shares + " shares, " + user.Received + " reports received";
			var ban = PicassoModerationWords.BanText( user.BanScope, user.BanUntil );
			if ( ban != "" ) words += ". " + ban;
			var pause = PicassoModerationWords.PauseText( user.PausedUntil, user.PauseReason );
			if ( pause != "" ) words += ". " + pause;
			standing.Text = words;
			standing.SetClass( "warn", user.Strikes > 0 || ban != "" );
		};
		if ( owner != "" ) _window.Client.Ask( "user", "bv=" + owner, heardUser );

		// The review itself, or the share's preview
		if ( entry.IsReview && entry.Review is not null ) ShowReview( entry.Review );
		else if ( share is not null ) ShowShare( share, asked );

		// The automated review's scores
		if ( entry.Jev is not null ) ShowJev( _detail, entry.Jev );

		// Why it is here
		if ( !entry.IsAuto || entry.Reporters > 0 ) ShowReporters( entry, asked );

		// The actions
		var act = PicassoModerationUi.Box( _pane, "detail-section detail-foot" );
		PicassoModerationUi.Text( act, "Action", "section-title" );
		_reason = PicassoModerationUi.Field( act, "Reason (kept in the audit log; optional)" );
		var buttons = PicassoModerationUi.Box( act, "mod-actions" );
		System.Action dismiss = () => Dismiss();
		System.Action delete = () => Delete( false );
		System.Action strike = () => Delete( true );
		System.Action hold = () => Hold();
		System.Action restore = () => Restore();
		System.Action allow = () => Allow();
		if ( entry.IsAuto ) buttons.AddChild( new PicassoButton( "Allow", "primary", allow ) );
		var recheckQuery = TargetQuery( entry );
		System.Action recheck = () => PicassoModerationActions.Send( _window, this, "recheck", recheckQuery, null );
		if ( entry.Jev is not null ) buttons.AddChild( new PicassoButton( "Re-check with Jev", "secondary", recheck ) );
		buttons.AddChild( new PicassoButton( entry.IsReview ? "Keep (D)" : "Dismiss (D)", "secondary", dismiss ) );
		if ( !entry.IsReview && !entry.Held && !entry.Deleted ) buttons.AddChild( new PicassoButton( "Hold", "secondary", hold ) );
		if ( !entry.IsReview && (entry.Held || entry.Deleted) ) buttons.AddChild( new PicassoButton( "Restore", "secondary", restore ) );
		if ( !entry.Deleted ) buttons.AddChild( new PicassoButton( "Delete (X)", "destructive", delete ) );
		if ( !entry.Deleted && !entry.IsReview ) buttons.AddChild( new PicassoButton( "Delete + strike", "destructive", strike ) );
		PicassoModerationUi.Text( act, entry.IsReview
			? "Deleting a review can't be undone. Keep clears its reports."
			: "Delete is restorable for 30 days (Undo in the toast). Delete + strike also gives the author a strike.", "detail-text dim" );
	}

	void ShowReview( PicassoModerationReview review )
	{
		var section = PicassoModerationUi.Box( _detail, "detail-section" );
		PicassoModerationUi.Text( section, "Review", "section-title" );
		var line = PicassoModerationUi.Box( section, "row-line" );
		PicassoModerationUi.Stars( line, review.Stars );
		PicassoModerationUi.Text( line, "on " + review.ShareName, "row-meta" );
		PicassoModerationUi.Text( section, review.Text, "detail-quote" );
		PicassoModerationUi.Text( section, PicassoModerationWords.TimeOf( review.At ) + " UTC", "row-meta" );
		var share = review.Share;
		System.Action open = () => { var o = _window.OpenShare; if ( o is not null ) o.Invoke( share ); };
		if ( _window.OpenShare is not null ) PicassoModerationUi.Box( section, "mod-actions" ).AddChild( new PicassoButton( "Open the share", "ghost", open ) );
	}

	void ShowShare( PicassoModerationShare share, int asked )
	{
		var section = PicassoModerationUi.Box( _detail, "detail-section" );
		PicassoModerationUi.Text( section, "Preview", "section-title" );
		if ( !string.IsNullOrEmpty( share.Description ) ) PicassoModerationUi.Text( section, share.Description, "detail-quote" );
		var facts = "Published " + PicassoModerationWords.TimeOf( PicassoModerationWords.MsOfTicks( share.Created ) ) + " UTC, +" + share.Ups + " / -" + share.Downs;
		if ( share.HasCode ) facts += ", has code";
		PicassoModerationUi.Text( section, facts, "row-meta" );
		if ( !string.IsNullOrEmpty( share.Words ) ) PicassoModerationUi.Text( section, "Inside: " + share.Words, "detail-text" );
		if ( !string.IsNullOrEmpty( share.Effects ) ) PicassoModerationUi.Text( section, "Effects: " + share.Effects, "detail-text" );
		if ( !string.IsNullOrEmpty( share.Items ) ) PicassoModerationUi.Text( section, "Items: " + share.Items, "detail-text" );
		var item = PicassoModerationUi.Text( section, "Loading what it holds…", "detail-code" );
		System.Action<PicassoModerationReply> heard = reply =>
		{
			if ( asked != _asked || !item.IsValid() ) return;
			item.Text = reply.Ok ? PicassoModerationPreview.Readable( reply.Item ) : reply.Error;
		};
		_window.Client.Ask( "preview", "id=" + share.Id, heard );
	}

	/// <summary>The automated review's block: risk, confidence, each noul, the model and its verdict.</summary>
	public static void ShowJev( Sandbox.UI.Panel parent, PicassoModerationJev jev )
	{
		var section = PicassoModerationUi.Box( parent, "detail-section" );
		PicassoModerationUi.Text( section, "Automated review", "section-title" );
		// Scores only when the model gave some (a staff or word-list decision has none)
		if ( !string.IsNullOrEmpty( jev.Model ) )
		{
			PicassoModerationUi.Meter( section, "RISK", jev.Risk );
			PicassoModerationUi.Meter( section, "CONFIDENCE", jev.Confidence );
		}
		foreach ( var noul in jev.Nouls ) PicassoModerationUi.Meter( section, (noul.Name ?? "").ToUpperInvariant(), noul.Percent );
		PicassoModerationUi.Text( section, PicassoModerationWords.JevLine( jev ), "row-meta" );
	}

	void ShowReporters( PicassoModerationEntry entry, int asked )
	{
		var section = PicassoModerationUi.Box( _detail, "detail-section" );
		PicassoModerationUi.Text( section, entry.Reporters == 1 ? "1 reporter" : entry.Reporters + " reporters", "section-title" );
		if ( !string.IsNullOrEmpty( entry.Reasons ) ) PicassoModerationUi.Text( section, entry.Reasons, "detail-text" );
		if ( entry.IsReview ) return;
		var list = PicassoModerationUi.Box( section, "mod-sublist" );
		PicassoModerationUi.State( list, "loading", "Loading who reported it…" );
		System.Action<PicassoModerationReply> heard = reply =>
		{
			if ( asked != _asked || !list.IsValid() ) return;
			PicassoModerationUi.Clear( list );
			if ( !reply.Ok )
			{
				PicassoModerationUi.State( list, "error", reply.Error );
				return;
			}
			if ( reply.Reporters.Count == 0 ) PicassoModerationUi.State( list, "empty", "No reporters on record." );
			foreach ( var reporter in reply.Reporters ) AddReporter( list, reporter );
		};
		_window.Client.Ask( "reporters", "id=" + entry.Share.Id, heard );
	}

	void AddReporter( Sandbox.UI.Panel list, PicassoModerationReporter reporter )
	{
		var row = PicassoModerationUi.Box( list, "mod-row" );
		PicassoModerationUi.Text( row, reporter.Name, "row-name" );
		PicassoModerationUi.Text( row, reporter.Reason, "row-meta" );
		PicassoModerationUi.Text( row, reporter.Filed + " filed", "row-meta" );
		if ( reporter.Abusive ) PicassoModerationUi.Chip( row, "ABUSIVE", "red" );
		PicassoModerationUi.Box( row, "mod-spacer" );
		var steamId = reporter.SteamId;
		var abusive = reporter.Abusive;
		System.Action mark = () => PicassoModerationActions.MarkAbusive( _window, this, steamId, !abusive, null );
		row.AddChild( new PicassoButton( abusive ? "Not abusive" : "Mark abusive", "ghost", mark ) ).AddClass( "mod-small" );
	}

	// ---- Actions (each a signed op; the server's answer decides)

	string ReasonQuery()
	{
		var reason = _reason is not null && _reason.IsValid() ? (_reason.Text ?? "").Trim() : "";
		return reason == "" ? "" : "&r=" + _window.Client.Text( reason );
	}

	string TargetQuery( PicassoModerationEntry entry ) => (entry.IsReview ? "rv=" : "id=") + entry.TargetId;

	void Dismiss()
	{
		var entry = _queue.Current;
		if ( entry is null || _busy ) return;
		Act( "dismiss", TargetQuery( entry ) + ReasonQuery(), entry, true, false );
	}

	void Delete( bool strike )
	{
		var entry = _queue.Current;
		if ( entry is null || _busy || entry.Deleted ) return;
		var query = TargetQuery( entry ) + (strike ? "" : "&ns=1") + ReasonQuery();
		if ( entry.IsReview )
		{
			System.Action confirmed = () => Act( "remove", query, entry, true, false );
			PicassoModal.Confirm( this, "Delete this review?", "The review is deleted for good; this can't be undone.", "Delete review", confirmed );
			return;
		}
		Act( "remove", query, entry, true, true );
	}

	void Hold()
	{
		var entry = _queue.Current;
		if ( entry is null || _busy || entry.IsReview ) return;
		Act( "hold", TargetQuery( entry ) + ReasonQuery(), entry, false, true );
	}

	void Restore()
	{
		var entry = _queue.Current;
		if ( entry is null || _busy || entry.IsReview ) return;
		Act( "restore", TargetQuery( entry ) + ReasonQuery(), entry, true, false );
	}

	void Allow()
	{
		var entry = _queue.Current;
		if ( entry is null || _busy ) return;
		Act( "allow", TargetQuery( entry ) + ReasonQuery(), entry, true, false );
	}

	// Sends one action on the picked entry; on success the entry leaves the queue (or shows its new state), the toast
	// says what happened and offers Undo (restore) for holds and deletes
	void Act( string action, string query, PicassoModerationEntry entry, bool leaves, bool undoable )
	{
		_busy = true;
		var target = entry.TargetId;
		System.Action<PicassoModerationReply> heard = reply =>
		{
			_busy = false;
			if ( !IsValid ) return;
			if ( !reply.Ok )
			{
				PicassoModerationUi.Toast( this, reply.Error, "error", null );
				return;
			}
			System.Action undo = null;
			System.Action refreshed = Refresh;
			if ( undoable ) undo = () => PicassoModerationActions.Send( _window, this, "restore", "id=" + target, refreshed );
			PicassoModerationUi.Toast( this, string.IsNullOrEmpty( reply.Answer ) ? Done( action ) : reply.Answer, "ok", undo );
			PicassoMotion.Sweep( this );
			if ( leaves ) _queue.Remove( target );
			else if ( action == "hold" ) entry.Held = true;
			_shownTarget = "";
			ShowList();
		};
		_window.Client.Ask( action, query, heard );
	}

	static string Done( string action )
	{
		if ( action == "dismiss" ) return "Dismissed.";
		if ( action == "remove" ) return "Deleted.";
		if ( action == "hold" ) return "Held back from listings.";
		if ( action == "restore" ) return "Restored.";
		if ( action == "allow" ) return "Allowed and published.";
		return "Done.";
	}

	/// <summary>J/K move, D dismiss, X delete; true when used.</summary>
	public bool Key( string button )
	{
		if ( button == "j" ) { MoveShown( 1 ); return true; }
		if ( button == "k" ) { MoveShown( -1 ); return true; }
		if ( button == "d" ) { Dismiss(); return true; }
		if ( button == "x" ) { Delete( false ); return true; }
		return false;
	}

	// Moves to the next entry the filter shows
	void MoveShown( int step )
	{
		var at = _queue.Picked;
		for ( int i = at + step; i >= 0 && i < _queue.Entries.Count; i += step )
		{
			if ( !Passes( _queue.Entries[i] ) ) continue;
			_queue.Pick( i );
			ShowPick();
			return;
		}
	}
}
