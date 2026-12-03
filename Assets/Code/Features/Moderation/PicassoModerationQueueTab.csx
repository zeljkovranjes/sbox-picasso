/// <summary>
/// The Queue tab, the moderation window's first: everything that waits for a person, in one list
/// (<c>mod do=queue</c>): new publishes, reviews, display names and replies not checked yet or waiting for staff,
/// things the automated review held, and what players reported; "Denied" shows what was turned away lately (by the
/// word filter, Jev or staff), so a wrong call can be overturned. A kind filter narrows it. On the right the picked one:
/// what it is (the name, the text, or the share's preview with Try on), who made it, why it is here and when it would
/// be decided on its own, the automated review's scores and the reporters; under it a reason and the decision: Approve
/// (A) or Deny (D, optionally with a strike), and for a word the filter caught wrongly, "Allow this word". The cog opens
/// the automatic rules (<see cref="PicassoModerationAutoDialog"/>). Keys: J/K move.
/// </summary>
public sealed class PicassoModerationQueueTab : Sandbox.UI.Panel
{
	const string WaitingView = "waiting";
	const string DeniedView = "denied";

	PicassoModerationWindow _window;
	PicassoModerationQueue _queue = new PicassoModerationQueue();
	PicassoSegmented _view;
	PicassoDropdown _kind;
	Sandbox.UI.Label _count;
	Sandbox.UI.Panel _list;
	Sandbox.UI.Panel _pane;
	Sandbox.UI.Panel _detail;
	PicassoModerationPager _pager;
	PicassoTextField _reason;
	PicassoToggle _strike;
	List<Sandbox.UI.Panel> _rows = new List<Sandbox.UI.Panel>();
	PicassoWorkshopTryOn _tryOn;
	string _item = "";
	int _waiting = -1;
	int _denied = -1;
	// Which answer is current: an answer for an entry no longer shown is dropped
	int _asked;
	string _shownTarget = "";
	bool _busy;

	public PicassoModerationQueueTab( PicassoModerationWindow window )
	{
		_window = window;
		AddClass( "mod-tab" );
		AddClass( "mod-split" );

		var left = PicassoModerationUi.Box( this, "mod-side" );
		var head = PicassoModerationUi.Box( left, "mod-head" );
		_view = head.AddChild( new PicassoSegmented() );
		_view.AddClass( "mod-filter" );
		_view.Add( WaitingView, "Waiting", "", "Everything that waits for a person, the most urgent first" );
		_view.Add( DeniedView, "Denied", "", "What was turned away in the last 30 days: approve a wrong call" );
		_view.Set( PicassoUiMemory.Get( "moderation/queue/view", WaitingView ), false );
		if ( _view.Value != DeniedView ) _view.Set( WaitingView, false );
		System.Action<string> viewed = v =>
		{
			PicassoUiMemory.Set( "moderation/queue/view", v );
			Refresh();
		};
		_view.Changed = viewed;

		var tools = PicassoModerationUi.Box( left, "mod-tools" );
		_kind = tools.AddChild( new PicassoDropdown() );
		_kind.Add( "all", "Everything" );
		_kind.Add( PicassoModerationEntry.ShareKind, "Publishes" );
		_kind.Add( PicassoModerationEntry.ReviewKind, "Reviews" );
		_kind.Add( PicassoModerationEntry.NameKind, "Display names" );
		_kind.Add( PicassoModerationEntry.ReplyKind, "Replies" );
		_kind.Add( PicassoModerationEntry.PlayerKind, "Players" );
		_kind.Set( PicassoUiMemory.Get( "moderation/queue/kind", "all" ), false );
		if ( _kind.Value == "" ) _kind.Set( "all", false );
		System.Action<string> kinded = k =>
		{
			PicassoUiMemory.Set( "moderation/queue/kind", k );
			Refresh();
		};
		_kind.Changed = kinded;
		_count = PicassoModerationUi.Text( tools, "", "mod-count" );
		System.Action rules = () => PicassoModerationAutoDialog.Open( this, _window );
		tools.AddChild( new PicassoIconButton( "settings", "Automatic rules", "", rules ) );
		System.Action refresh = Refresh;
		tools.AddChild( new PicassoIconButton( "reset", "Ask the server again", "", refresh ) );
		_list = PicassoModerationUi.Box( left, "mod-list picasso-scroll" );
		_pager = left.AddChild( new PicassoModerationPager() );
		System.Action turned = Load;
		_pager.Turned = turned;

		_pane = PicassoModerationUi.Box( this, "mod-pane" );
		_detail = PicassoModerationUi.Box( _pane, "mod-detail picasso-scroll" );
		Refresh();
	}

	/// <summary>How many things wait for staff, from the last answer (-1 before one came).</summary>
	public int Waiting => _waiting;

	/// <summary>Asks the first page again.</summary>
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
		PicassoModerationUi.State( _list, "loading", "Loading the queue" );
		var query = "st=" + _view.Value + "&k=" + _kind.Value;
		if ( _pager.Query != "" ) query += "&" + _pager.Query;
		System.Action<PicassoModerationQueueReply> heard = reply =>
		{
			if ( asked != _asked || !IsValid ) return;
			if ( !reply.Ok )
			{
				var why = PicassoModerationWords.QueueRefusal( reply.Error );
				PicassoModerationUi.Clear( _list );
				PicassoModerationUi.State( _list, "error", why );
				_count.Text = "";
				_queue.Fill( null, false );
				_shownTarget = "";
				PicassoModerationUi.Clear( _pane );
				_detail = PicassoModerationUi.Box( _pane, "mod-detail picasso-scroll" );
				PicassoModerationUi.State( _detail, "empty", "Nothing to show until the queue loads. Ask again with the refresh icon." );
				return;
			}
			_waiting = reply.Waiting;
			_denied = reply.Denied;
			_pager.Answered( reply.Next, reply.Items.Count );
			_queue.Fill( reply.Items, _view.Value == WaitingView );
			ShowList();
		};
		_window.Client.AskQueue( query, heard );
	}

	void ShowList()
	{
		PicassoModerationUi.Clear( _list );
		_rows.Clear();
		for ( int i = 0; i < _queue.Entries.Count; i++ ) _rows.Add( AddRow( i, _queue.Entries[i] ) );
		var denied = _view.Value == DeniedView;
		var total = denied ? _denied : _waiting;
		_count.Text = total < 0 ? "" : total + (denied ? " DENIED" : " WAITING");
		if ( _queue.Entries.Count == 0 ) PicassoModerationUi.State( _list, "empty", denied
			? "Nothing was denied in the last 30 days."
			: "Nothing waits for you. New publishes, names and reports show here as they come." );
		ShowPick();
	}

	Sandbox.UI.Panel AddRow( int index, PicassoModerationEntry entry )
	{
		var row = PicassoModerationUi.Box( _list, "mod-row tall" );
		PicassoModerationUi.Icon( row, PicassoModerationWords.KindIcon( IconKind( entry ) ), "row-icon" );
		var words = PicassoModerationUi.Box( row, "row-words" );
		var top = PicassoModerationUi.Box( words, "row-line" );
		PicassoModerationUi.Text( top, Title( entry ), "row-name" );
		if ( entry.IsReview && entry.Review is not null ) PicassoModerationUi.Stars( top, entry.Review.Stars );
		PicassoModerationUi.Chip( top, PicassoModerationWords.StateLabel( entry ), entry.Denied ? "red" : entry.State == PicassoModerationEntry.PendingState ? "dim" : "" );
		var bottom = PicassoModerationUi.Box( words, "row-line" );
		PicassoModerationUi.Text( bottom, PicassoModerationWords.KindLabel( entry.IsShare && entry.Share is not null ? entry.Share.Kind : entry.Kind ), "row-meta" );
		PicassoText.Separator( bottom );
		PicassoModerationUi.Text( bottom, string.IsNullOrEmpty( entry.OwnerName ) ? entry.Owner : entry.OwnerName, "row-meta" );
		var right = PicassoModerationUi.Box( row, "row-end" );
		if ( entry.Reporters > 0 ) PicassoModerationUi.Text( right, entry.Reporters == 1 ? "1 REPORT" : entry.Reporters + " REPORTS", "row-number" );
		else if ( entry.IsAuto ) PicassoModerationUi.Text( right, "RISK " + entry.Jev.Risk, "row-number" );
		PicassoModerationUi.Text( right, PicassoModerationWords.Ago( entry.At, NowMs() ), "row-meta row-when" );
		System.Action pick = () =>
		{
			_queue.Pick( index );
			ShowPick();
		};
		row.AddEventListener( "onclick", pick );
		return row;
	}

	static string IconKind( PicassoModerationEntry entry ) => entry.IsShare && entry.Share is not null ? entry.Share.Kind : entry.Kind;

	static string Title( PicassoModerationEntry entry )
	{
		if ( entry.IsReview && entry.Review is not null ) return "Review on " + entry.Review.ShareName;
		if ( entry.IsShare && entry.Share is not null && !string.IsNullOrEmpty( entry.Share.Name ) ) return entry.Share.Name;
		if ( entry.IsPlayer ) return string.IsNullOrEmpty( entry.OwnerName ) ? entry.Owner : entry.OwnerName;
		return string.IsNullOrEmpty( entry.Text ) ? "(empty)" : entry.Text;
	}

	static long NowMs() => PicassoModerationWords.MsOfTicks( System.DateTime.UtcNow.Ticks );

	// The picked row marked, its detail shown (again only when another entry is picked)
	void ShowPick()
	{
		for ( int i = 0; i < _rows.Count; i++ )
		{
			var row = _rows[i];
			if ( row is not null && row.IsValid() ) row.SetClass( "picked", i == _queue.Picked );
		}
		var entry = _queue.Current;
		var target = entry is null ? "" : entry.Kind + ":" + entry.TargetId;
		if ( target == _shownTarget && target != "" ) return;
		_shownTarget = target;
		EndTryOn();
		ShowDetail( entry );
	}

	void ShowDetail( PicassoModerationEntry entry )
	{
		PicassoModerationUi.Clear( _pane );
		_detail = PicassoModerationUi.Box( _pane, "mod-detail picasso-scroll" );
		_reason = null;
		_strike = null;
		_item = "";
		if ( entry is null )
		{
			PicassoModerationUi.State( _detail, "empty", _queue.Entries.Count == 0 ? "The queue is clear." : "Pick something in the queue." );
			return;
		}
		var asked = _asked;

		// What it is, and why it is here
		var head = PicassoModerationUi.Box( _detail, "detail-head" );
		PicassoModerationUi.Icon( head, PicassoModerationWords.KindIcon( IconKind( entry ) ), "detail-icon" );
		var titles = PicassoModerationUi.Box( head, "detail-titles" );
		PicassoModerationUi.Text( titles, Title( entry ), "detail-title" );
		var chips = PicassoModerationUi.Box( titles, "row-line" );
		PicassoModerationUi.Chip( chips, PicassoModerationWords.KindLabel( IconKind( entry ) ), "dim" );
		PicassoModerationUi.Chip( chips, PicassoModerationWords.StateLabel( entry ), entry.Denied ? "red" : "" );
		if ( entry.Deleted ) PicassoModerationUi.Chip( chips, "DELETED, RESTORABLE 30 DAYS", "red" );
		PicassoModerationUi.Text( _detail, Why( entry ), "detail-text" );

		if ( entry.Kind == PicassoModerationEntry.NameKind || entry.Kind == PicassoModerationEntry.ReplyKind )
		{
			var section = PicassoModerationUi.Box( _detail, "detail-section" );
			PicassoModerationUi.Text( section, entry.Kind == PicassoModerationEntry.NameKind ? "The name they asked for" : "Their reply", "section-title" );
			PicassoModerationUi.Text( section, entry.Text, "detail-quote" );
		}
		else if ( entry.IsReview && entry.Review is not null ) ShowReview( entry.Review );
		else if ( entry.Share is not null ) ShowShare( entry.Share, asked );

		ShowOwner( entry, asked );
		if ( entry.Jev is not null ) PicassoModerationUi.Jev( _detail, entry.Jev );
		if ( entry.Reporters > 0 ) ShowReporters( entry, asked );
		ShowDecision( entry );
	}

	// Why it is in the queue and what happens if nobody decides
	string Why( PicassoModerationEntry entry )
	{
		if ( entry.Denied )
		{
			var by = PicassoModerationWords.DecidedBy( entry.ReviewedBy );
			var words = "Denied" + (by == "" ? "." : " by " + by + ".");
			if ( !string.IsNullOrEmpty( entry.Word ) ) words += " The filter matched \u201c" + entry.Word + "\u201d.";
			return words + " Approve to let it through.";
		}
		var reasons = PicassoModerationWords.ReasonsText( entry.Reasons );
		if ( entry.IsPlayer ) return "Players reported this player" + (reasons == "" ? "" : ": " + reasons) + ". Dismiss if nothing is wrong; Warn tells them, with your reason.";
		if ( entry.State == PicassoModerationEntry.ReportedState ) return "Players reported it" + (reasons == "" ? "" : ": " + reasons) + ". It still shows until you deny it.";
		if ( entry.Held && entry.Reporters > 0 ) return "Hidden by " + entry.Reporters + " players' reports: nobody else sees or wears it until you decide. Approve shows it again.";
		if ( entry.Held ) return entry.IsAuto ? "The automated review held it back: nobody else sees it until you decide." : "Held back: nobody else sees it until you decide.";
		return "Nobody else sees it yet. " + PicassoModerationWords.DueText( entry.Due, NowMs() );
	}

	void ShowOwner( PicassoModerationEntry entry, int asked )
	{
		var owner = entry.Owner;
		var section = PicassoModerationUi.Box( _detail, "detail-section" );
		PicassoModerationUi.Text( section, entry.Kind == PicassoModerationEntry.NameKind || entry.IsPlayer ? "Player" : "Author", "section-title" );
		var line = PicassoModerationUi.Box( section, "row-line" );
		PicassoModerationUi.Text( line, string.IsNullOrEmpty( entry.OwnerName ) ? owner : entry.OwnerName, "detail-name" );
		// The Steam id beside the name; alone when there is no name yet (a display name waiting to be checked)
		if ( !string.IsNullOrEmpty( entry.OwnerName ) && entry.OwnerName != owner ) PicassoModerationUi.Text( line, owner, "row-meta" );
		var standing = PicassoModerationUi.Text( section, "Looking up", "detail-text dim" );
		var tools = PicassoModerationUi.Box( section, "mod-actions" );
		System.Action lookUp = () => _window.ShowUser( owner );
		tools.AddChild( new PicassoButton( "Open user", "ghost", lookUp ) );
		System.Action message = () => _window.MessageUser( owner, entry.OwnerName );
		tools.AddChild( new PicassoButton( "Message", "ghost", message ) );
		System.Action<PicassoModerationReply> heard = reply =>
		{
			if ( asked != _asked || !standing.IsValid() ) return;
			if ( !reply.Ok || reply.User is null )
			{
				standing.Text = reply.Error;
				return;
			}
			var user = reply.User;
			var words = (user.Strikes == 1 ? "1 strike" : user.Strikes + " strikes") + ", " + user.Shares + " shares, " + user.Received + " reports received";
			var ban = PicassoModerationWords.BanText( user.BanScope, user.BanUntil );
			if ( ban != "" ) words += ". " + ban;
			var pause = PicassoModerationWords.PauseText( user.PausedUntil, user.PauseReason );
			if ( pause != "" ) words += ". " + pause;
			standing.Text = words;
			standing.SetClass( "warn", user.Strikes > 0 || ban != "" );
		};
		if ( PicassoModerationWords.IsSteamId( owner ) ) _window.Client.Ask( "user", "bv=" + owner, heard );
		else standing.Text = "";
	}

	void ShowReview( PicassoModerationReview review )
	{
		var section = PicassoModerationUi.Box( _detail, "detail-section" );
		PicassoModerationUi.Text( section, "Review", "section-title" );
		var line = PicassoModerationUi.Box( section, "row-line" );
		PicassoModerationUi.Stars( line, review.Stars );
		PicassoModerationUi.Text( line, "on " + review.ShareName, "row-meta" );
		PicassoModerationUi.Text( section, review.Text, "detail-quote" );
		var share = review.Share;
		System.Action open = () => { var o = _window.OpenShare; if ( o is not null ) o.Invoke( share ); };
		if ( _window.OpenShare is not null ) PicassoModerationUi.Box( section, "mod-actions" ).AddChild( new PicassoButton( "Open the share", "ghost", open ) );
	}

	// The share: its words, contents and code, and Try on (on your character, nothing kept)
	void ShowShare( PicassoModerationShare share, int asked )
	{
		var section = PicassoModerationUi.Box( _detail, "detail-section" );
		var titleLine = PicassoModerationUi.Box( section, "row-line" );
		PicassoModerationUi.Text( titleLine, "Preview", "section-title" );
		PicassoModerationUi.Box( titleLine, "mod-spacer" );
		PicassoButton tryOn = null;
		System.Action toggle = () => ToggleTryOn( share, tryOn );
		tryOn = titleLine.AddChild( new PicassoButton( "Try on", "secondary", toggle ) );
		tryOn.SetEnabled( false, "Loading what it holds" );
		if ( !string.IsNullOrEmpty( share.Description ) ) PicassoModerationUi.Text( section, share.Description, "detail-quote" );
		var facts = "Published " + PicassoModerationWords.TimeOf( PicassoModerationWords.MsOfTicks( share.Created ) ) + " UTC, +" + share.Ups + " / -" + share.Downs;
		if ( share.HasCode ) facts += ", has code";
		PicassoModerationUi.Text( section, facts, "row-meta" );
		if ( !string.IsNullOrEmpty( share.Words ) ) PicassoModerationUi.Text( section, "Inside: " + share.Words, "detail-text" );
		if ( !string.IsNullOrEmpty( share.Effects ) ) PicassoModerationUi.Text( section, "Effects: " + share.Effects, "detail-text" );
		if ( !string.IsNullOrEmpty( share.Items ) ) PicassoModerationUi.Text( section, "Items: " + share.Items, "detail-text" );
		var item = PicassoModerationUi.Text( section, "Loading what it holds", "detail-code" );
		System.Action<PicassoModerationReply> heard = reply =>
		{
			if ( asked != _asked || !item.IsValid() ) return;
			item.Text = reply.Ok ? PicassoModerationPreview.Readable( reply.Item ) : reply.Error;
			_item = reply.Ok ? reply.Item ?? "" : "";
			if ( tryOn.IsValid() ) tryOn.SetEnabled( _item != "", reply.Ok ? "It holds nothing to show" : reply.Error );
		};
		_window.Client.Ask( "preview", "id=" + share.Id, heard );
	}

	void ToggleTryOn( PicassoModerationShare share, PicassoButton button )
	{
		if ( _tryOn is not null && _tryOn.Showing != "" )
		{
			EndTryOn();
			if ( button.IsValid() ) button.Text = "Try on";
			return;
		}
		var scene = Game.ActiveScene;
		var workshop = _window.Client.Workshop;
		var effects = scene is null ? null : scene.GetSystem<PicassoEffectsSystem>();
		if ( workshop is null || effects is null || _item == "" ) return;
		if ( _tryOn is null ) _tryOn = new PicassoWorkshopTryOn( effects, workshop.Apply );
		var shown = new PicassoShare();
		shown.Id = share.Id;
		shown.Kind = share.Kind;
		shown.Model = share.Model ?? "";
		shown.Target = share.Target ?? "";
		shown.Part = share.Part ?? "";
		shown.Name = share.Name;
		shown.Description = share.Description;
		shown.Author = share.Author;
		shown.AuthorName = share.AuthorName;
		var words = _tryOn.Start( shown, _item );
		PicassoModerationUi.Toast( this, words, _tryOn.Showing != "" ? "ok" : "info", null );
		if ( _tryOn.Showing != "" && button.IsValid() ) button.Text = "Take off";
	}

	/// <summary>Takes off whatever was tried on (another entry picked, the window closing).</summary>
	public void EndTryOn()
	{
		if ( _tryOn is not null && _tryOn.Showing != "" ) _tryOn.End();
	}

	void ShowReporters( PicassoModerationEntry entry, int asked )
	{
		var section = PicassoModerationUi.Box( _detail, "detail-section" );
		PicassoModerationUi.Text( section, entry.Reporters == 1 ? "1 reporter" : entry.Reporters + " reporters", "section-title" );
		if ( !string.IsNullOrEmpty( entry.Reasons ) ) PicassoModerationUi.Text( section, PicassoModerationWords.ReasonsText( entry.Reasons ), "detail-text" );
		// The reporters' own words, newest first
		if ( entry.Notes is not null )
			foreach ( var note in entry.Notes )
				if ( !string.IsNullOrEmpty( note ) ) PicassoText.Clamp( PicassoModerationUi.Text( section, note, "detail-quote" ), 3, 20 );
		if ( !entry.IsShare ) return;
		var list = PicassoModerationUi.Box( section, "mod-sublist" );
		PicassoModerationUi.State( list, "loading", "Loading who reported it" );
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
		_window.Client.Ask( "reporters", "id=" + entry.TargetId, heard );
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

	// The decision, kept in sight under the detail: a reason, then Deny and Approve (the primary, bottom right)
	void ShowDecision( PicassoModerationEntry entry )
	{
		var foot = PicassoModerationUi.Box( _pane, "detail-section detail-foot" );
		_reason = PicassoModerationUi.Field( foot, entry.Denied ? "Reason (kept in the audit log; optional)" : entry.IsPlayer ? "Reason the player reads if you warn them (optional)" : "Reason the player reads if you deny it (optional)" );
		var buttons = PicassoModerationUi.Box( foot, "mod-actions" );
		System.Action more = () => Menu( entry );
		buttons.AddChild( new PicassoIconButton( "more", "More: re-check, delete, their shares", "", more ) );
		if ( !string.IsNullOrEmpty( entry.Word ) )
		{
			var word = entry.Word;
			System.Action allowWord = () => PicassoModerationAutoDialog.AllowWord( this, _window, word );
			buttons.AddChild( new PicassoButton( "Allow the word \u201c" + word + "\u201d", "ghost", allowWord ) ).Tooltip = "The word filter stops catching it, everywhere (admin)";
		}
		PicassoModerationUi.Box( buttons, "mod-spacer" );
		if ( !entry.Denied )
		{
			var strikeRow = PicassoModerationUi.Box( buttons, "mod-strike" );
			PicassoModerationUi.Text( strikeRow, "Strike", "mod-count" );
			_strike = strikeRow.AddChild( new PicassoToggle() );
			strikeRow.Tooltip = "Deny gives them a strike too (strikes pause publishing)";
			System.Action deny = () => Decide( false );
			buttons.AddChild( new PicassoButton( entry.IsPlayer ? "Warn (D)" : "Deny (D)", "destructive", deny ) );
		}
		System.Action approve = () => Decide( true );
		buttons.AddChild( new PicassoButton( entry.IsPlayer ? "Dismiss (A)" : "Approve (A)", "primary", approve ) );
	}

	void Menu( PicassoModerationEntry entry )
	{
		var menu = PicassoContextMenu.OpenAt( this, Mouse.Position );
		var target = entry.TargetId;
		var review = entry.IsReview;
		System.Action refreshed = Refresh;
		System.Action recheck = () => PicassoModerationActions.Send( _window, this, "recheck", (review ? "rv=" : "id=") + target, refreshed );
		menu.Add( "Re-check with Jev", entry.IsShare || review, recheck );
		System.Action remove = () => Delete( entry );
		menu.Add( review ? "Delete the review for good" : "Delete (restorable 30 days)", (entry.IsShare && !entry.Deleted) || review, remove );
		var owner = entry.Owner;
		System.Action shares = () => _window.ShowSharesBy( owner );
		menu.Add( "Their shares", PicassoModerationWords.IsSteamId( owner ), shares );
	}

	void Delete( PicassoModerationEntry entry )
	{
		var query = (entry.IsReview ? "rv=" : "id=") + entry.TargetId + "&ns=1" + ReasonQuery();
		var target = entry.TargetId;
		System.Action refreshed = Refresh;
		if ( entry.IsReview )
		{
			System.Action confirmed = () => PicassoModerationActions.Send( _window, this, "remove", query, refreshed );
			PicassoModal.Confirm( this, "Delete this review?", "The review is deleted for good; this can't be undone.", "Delete review", confirmed );
			return;
		}
		System.Action undo = () => PicassoModerationActions.Send( _window, this, "restore", "id=" + target, refreshed );
		PicassoModerationActions.SendWithUndo( _window, this, "remove", query, refreshed, undo );
	}

	string ReasonQuery()
	{
		var reason = _reason is not null && _reason.IsValid() ? (_reason.Text ?? "").Trim() : "";
		return reason == "" ? "" : "&r=" + _window.Client.Text( reason );
	}

	// Approve or deny the picked entry: it leaves the list, the toast says what happened and offers the other way back
	void Decide( bool approve )
	{
		var entry = _queue.Current;
		if ( entry is null || _busy ) return;
		if ( !approve && entry.Denied ) return;
		_busy = true;
		var kind = entry.Kind;
		var target = entry.TargetId;
		var strike = !approve && _strike is not null && _strike.Value;
		var query = "k=" + kind + "&ref=" + target + "&v=" + (approve ? "approve" : "deny") + (strike ? "" : "&ns=1") + ReasonQuery();
		System.Action<PicassoModerationReply> heard = reply =>
		{
			_busy = false;
			if ( !IsValid ) return;
			if ( !reply.Ok )
			{
				PicassoModerationUi.Toast( this, PicassoModerationWords.QueueRefusal( reply.Error ), "error", null );
				return;
			}
			var back = "k=" + kind + "&ref=" + target + "&v=" + (approve ? "deny&ns=1" : "approve");
			System.Action refreshed = Refresh;
			// A player's reports are gone once decided: nothing to undo
			System.Action undo = () => PicassoModerationActions.Send( _window, this, "decide", back, refreshed );
			if ( kind == PicassoModerationEntry.PlayerKind ) undo = null;
			PicassoModerationUi.Toast( this, string.IsNullOrEmpty( reply.Answer ) ? (approve ? "Approved." : "Denied.") : reply.Answer, "ok", undo );
			PicassoMotion.Sweep( this );
			_queue.Remove( target );
			if ( _view.Value == WaitingView && _waiting > 0 ) _waiting--;
			if ( _view.Value == DeniedView && _denied > 0 ) _denied--;
			_shownTarget = "";
			ShowList();
		};
		_window.Client.Ask( "decide", query, heard );
	}

	/// <summary>J/K move, A approve, D deny; true when used.</summary>
	public bool Key( string button )
	{
		if ( _reason is not null && _reason.HasFocus ) return false;
		if ( button == "j" ) { if ( _queue.Move( 1 ) ) ShowPick(); return true; }
		if ( button == "k" ) { if ( _queue.Move( -1 ) ) ShowPick(); return true; }
		if ( button == "a" ) { Decide( true ); return true; }
		if ( button == "d" ) { Decide( false ); return true; }
		return false;
	}

	public override void OnDeleted()
	{
		EndTryOn();
		base.OnDeleted();
	}
}
