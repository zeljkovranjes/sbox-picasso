/// <summary>
/// The inbox (every player's): system notices with a mark per type (bans, holds, deletes, strikes, pauses, upvotes
/// batched per share per day, reviews) and staff threads, newest first, a page at a time. A notice about a share opens
/// it in the Workshop; a staff message opens its thread, where the player can reply when staff opened it (never
/// elsewhere), with the caps shown ("500 characters", "You can send 3 more replies today"). The More menu mutes
/// upvote and review notices. A note at the bottom says messages are cleared at the start of each month.
/// </summary>
public sealed class PicassoInboxPanel : Sandbox.UI.Panel
{
	const string StyleSheetPath = "/Code/Features/Inbox/PicassoInbox.scss";

	PicassoInboxClient _client;
	System.Action<string> _openShare;
	Sandbox.UI.Panel _list;
	Sandbox.UI.Panel _threadView;
	Sandbox.UI.Panel _messages;
	Sandbox.UI.Panel _compose;
	Sandbox.UI.TextEntry _reply;
	Sandbox.UI.Label _caps;
	PicassoButton _send;
	PicassoTextCheck _check;
	int _checkChanges = -1;
	PicassoWorkshopSystem _workshop;
	PicassoProfanity _profanity;
	int _allowVersion;
	PicassoButton _readAll;
	Sandbox.UI.Label _title;
	PicassoModerationPager _pager;
	PicassoIconButton _more;
	List<PicassoInboxItem> _items = new List<PicassoInboxItem>();
	// Replies sent from this panel, oldest first: the player's own inbox never lists them (they go to the staff member,
	// held for the word check), so the thread shows them from here
	List<PicassoInboxItem> _sent = new List<PicassoInboxItem>();
	bool _muteUpvotes;
	bool _muteReviews;
	int _replyChars = 500;
	int _repliesLeft;
	string _thread = "";
	int _typed = -1;
	int _asked;
	bool _sending;

	public PicassoInboxPanel( PicassoInboxClient client, System.Action<string> openShare )
	{
		_client = client;
		_openShare = openShare;
		AddClass( "picasso-inbox" );
		StyleSheet.Load( "/Code/Features/Moderation/PicassoModeration.scss" );
		StyleSheet.Load( StyleSheetPath );

		var head = PicassoModerationUi.Box( this, "inbox-head" );
		_title = PicassoModerationUi.Text( head, "Inbox", "inbox-title" );
		PicassoModerationUi.Box( head, "mod-spacer" );
		System.Action readAll = ReadAll;
		_readAll = head.AddChild( new PicassoButton( "Mark all read", "ghost", readAll ) );
		_readAll.AddClass( "mod-small" );
		_readAll.AddClass( "hidden" );
		System.Action menu = OpenMenu;
		_more = head.AddChild( new PicassoIconButton( "settings", "Inbox settings", "", menu ) );
		System.Action close = CloseInbox;
		head.AddChild( new PicassoIconButton( "close", "Close", "Esc", close ) ).AddClass( "inbox-close" );

		_list = PicassoModerationUi.Box( this, "inbox-list picasso-scroll" );
		_pager = AddChild( new PicassoModerationPager() );
		System.Action turned = Load;
		_pager.Turned = turned;

		_threadView = PicassoModerationUi.Box( this, "inbox-thread hidden" );
		var back = PicassoModerationUi.Box( _threadView, "mod-tools" );
		System.Action goBack = CloseThread;
		back.AddChild( new PicassoIconButton( "arrow-left", "Back to the inbox", "Esc", goBack ) ).AddClass( "inbox-back" );
		_messages = PicassoModerationUi.Box( _threadView, "inbox-messages picasso-scroll" );
		_compose = PicassoModerationUi.Box( _threadView, "mod-compose" );
		_reply = _compose.AddChild( new Sandbox.UI.TextEntry() );
		_reply.AddClass( "mod-field" );
		_reply.AddClass( "mod-message-field" );
		_reply.Multiline = true;
		_reply.Placeholder = "Reply to staff";
		// The word check with the words staff allowed on this cloud workshop, kept up to date while the inbox is open
		_workshop = Game.ActiveScene is null ? null : Game.ActiveScene.GetSystem<PicassoWorkshopSystem>();
		_profanity = _workshop is not null ? _workshop.NewProfanity() : new PicassoProfanity( new PicassoProfanityWords() );
		_allowVersion = _workshop is not null ? _workshop.CloudAllowVersion : 0;
		_check = _compose.AddChild( new PicassoTextCheck( _reply, _profanity ) );
		var foot = PicassoModerationUi.Box( _compose, "mod-tools" );
		_caps = PicassoModerationUi.Text( foot, "", "row-meta inbox-caps" );
		PicassoModerationUi.Box( foot, "mod-spacer" );
		System.Action send = Send;
		_send = foot.AddChild( new PicassoButton( "Reply", "primary", send ) );

		PicassoModerationUi.Text( this, PicassoInboxWords.ClearedNote, "inbox-note" );
		Load();
		_client.RefreshCount();
	}

	/// <summary>Escape: a thread goes back to the list first; true when it did.</summary>
	public bool Back()
	{
		if ( _thread == "" ) return false;
		CloseThread();
		return true;
	}

	public override void Tick()
	{
		base.Tick();
		if ( _workshop is not null && _workshop.CloudAllowVersion != _allowVersion )
		{
			_allowVersion = _workshop.CloudAllowVersion;
			_profanity.Allow( _workshop.CloudAllow );
		}
		if ( _thread == "" ) return;
		var length = (_reply.Text ?? "").Length;
		if ( length > _replyChars )
		{
			PicassoModerationUi.Cap( _reply, _replyChars );
			length = _replyChars;
		}
		if ( length == _typed && _check.Changes == _checkChanges ) return;
		_typed = length;
		_checkChanges = _check.Changes;
		_caps.Text = PicassoInboxWords.Caps( length, _replyChars, _repliesLeft );
		var reason = _repliesLeft <= 0 ? "No replies left today" : _check.Flagged ? _check.Why : "Write something first";
		_send.SetEnabled( length > 0 && _repliesLeft > 0 && !_check.Flagged, reason );
	}

	void Load()
	{
		var asked = ++_asked;
		PicassoModerationUi.Clear( _list );
		PicassoModerationUi.State( _list, "loading", "Loading your inbox…" );
		System.Action<PicassoInboxReply> heard = reply =>
		{
			if ( asked != _asked || !IsValid ) return;
			PicassoModerationUi.Clear( _list );
			if ( !reply.Ok ) { PicassoModerationUi.State( _list, "error", reply.Error ); return; }
			_pager.Answered( reply.Next, reply.Items.Count );
			_items = reply.Items;
			_muteUpvotes = reply.MuteUpvotes;
			_muteReviews = reply.MuteReviews;
			if ( reply.ReplyChars > 0 ) _replyChars = reply.ReplyChars;
			_repliesLeft = reply.RepliesLeft;
			var unread = 0;
			foreach ( var item in _items ) if ( !item.Read ) unread++;
			_title.Text = unread > 0 ? "Inbox (" + unread + " new)" : "Inbox";
			// Mark all read only while something is unread
			_readAll.SetClass( "hidden", unread == 0 );
			if ( _items.Count == 0 ) PicassoModerationUi.State( _list, "empty", "Nothing here. Notices about your shares and messages from staff arrive here." );
			for ( int i = 0; i < _items.Count; i++ ) AddRow( _items[i] );
			if ( _thread != "" ) ShowThread( _thread );
		};
		_client.Ask( "list", _pager.Query, heard );
	}

	void AddRow( PicassoInboxItem item )
	{
		var row = PicassoModerationUi.Box( _list, item.Read ? "inbox-row" : "inbox-row unread" );
		PicassoModerationUi.Icon( row, PicassoInboxWords.Mark( item ), "row-icon" );
		var words = PicassoModerationUi.Box( row, "row-words" );
		var top = PicassoModerationUi.Box( words, "row-line" );
		var label = PicassoModerationUi.Text( top, PicassoInboxWords.Label( item ), "row-meta" );
		if ( item.FromRole == PicassoModerationWords.Moderator ) label.AddClass( "mod" );
		if ( item.FromRole == PicassoModerationWords.Admin ) label.AddClass( "admin" );
		PicassoModerationUi.Box( top, "mod-spacer" );
		PicassoModerationUi.Text( top, PicassoModerationWords.Ago( item.At, NowMs() ), "row-meta" );
		PicassoModerationUi.Text( words, PicassoInboxWords.Body( item ), "inbox-text" );
		var id = item.Id;
		var thread = item.Thread;
		var share = item.Share;
		var opens = PicassoInboxWords.OpensShare( item );
		var isThread = (item.Kind == "message" || item.Kind == "reply") && !string.IsNullOrEmpty( thread );
		var unread = !item.Read;
		System.Action click = () =>
		{
			if ( unread ) MarkRead( id );
			if ( isThread ) ShowThread( thread );
			else if ( opens && _openShare is not null ) _openShare.Invoke( share );
		};
		row.AddEventListener( "onclick", click );
		if ( opens ) row.AddClass( "opens" );
	}

	void ShowThread( string thread )
	{
		_thread = thread;
		_typed = -1;
		_list.SetClass( "hidden", true );
		_pager.SetClass( "hidden", true );
		_threadView.SetClass( "hidden", false );
		SetClass( "in-thread", true );
		PicassoModerationUi.Clear( _messages );
		var canReply = false;
		// Oldest first (the list is newest first), with the replies sent from here merged in by time
		var sent = 0;
		for ( int i = _items.Count - 1; i >= 0; i-- )
		{
			var item = _items[i];
			if ( item.Thread != thread ) continue;
			if ( item.CanReply ) canReply = true;
			for ( ; sent < _sent.Count && _sent[sent].At <= item.At; sent++ )
				if ( _sent[sent].Thread == thread ) AddBubble( _sent[sent] );
			AddBubble( item );
		}
		for ( ; sent < _sent.Count; sent++ )
			if ( _sent[sent].Thread == thread ) AddBubble( _sent[sent] );
		_compose.SetClass( "hidden", !canReply );
		if ( !canReply ) PicassoModerationUi.Text( _messages, "Replies are closed in this thread.", "inbox-note" );
	}

	void AddBubble( PicassoInboxItem item )
	{
		var mine = item.Kind == "reply";
		var bubble = PicassoModerationUi.Box( _messages, mine ? "mod-message player" : "mod-message staff" );
		var line = PicassoModerationUi.Box( bubble, "row-line" );
		PicassoModerationUi.Name( line, mine ? "You" : item.FromName, mine ? "" : item.FromRole, "row-name" );
		PicassoModerationUi.Text( line, PicassoModerationWords.Ago( item.At, NowMs() ), "row-meta" );
		PicassoModerationUi.Text( bubble, item.Text, "inbox-text" );
	}

	void CloseThread()
	{
		_thread = "";
		_list.SetClass( "hidden", false );
		_pager.SetClass( "hidden", false );
		_threadView.SetClass( "hidden", true );
		SetClass( "in-thread", false );
	}

	// The close icon: the popover's layer goes, as a press outside or Escape does
	void CloseInbox()
	{
		var panel = Parent;
		while ( panel is not null )
		{
			if ( panel is PicassoLayer layer )
			{
				layer.Close();
				return;
			}
			panel = panel.Parent;
		}
	}

	void MarkRead( string id )
	{
		System.Action<PicassoInboxReply> heard = reply =>
		{
			if ( reply.Ok ) _client.RefreshCount();
		};
		_client.Ask( "read", "id=" + id, heard );
	}

	void ReadAll()
	{
		System.Action<PicassoInboxReply> heard = reply =>
		{
			if ( !IsValid ) return;
			if ( !reply.Ok ) { PicassoModerationUi.Toast( this, reply.Error, "error", null ); return; }
			_client.RefreshCount();
			Load();
		};
		_client.Ask( "read", "all=1", heard );
	}

	void Send()
	{
		var text = (_reply.Text ?? "").Trim();
		if ( text == "" || _thread == "" || _sending || _check.Read( text ) ) return;
		_sending = true;
		var thread = _thread;
		System.Action<PicassoInboxReply> heard = reply =>
		{
			_sending = false;
			if ( !IsValid ) return;
			if ( !reply.Ok ) { PicassoModerationUi.Toast( this, reply.Error, "error", null ); return; }
			var mine = new PicassoInboxItem();
			mine.Kind = "reply";
			mine.Thread = thread;
			mine.Text = text;
			mine.At = NowMs();
			_sent.Add( mine );
			_reply.Text = "";
			PicassoModerationUi.Toast( this, string.IsNullOrEmpty( reply.Answer ) ? "Reply sent." : reply.Answer, "ok", null );
			PicassoMotion.Sweep( _compose );
			Load();
		};
		_client.Ask( "reply", "th=" + thread + "&tx=" + _client.Text( text ), heard );
	}

	// The More menu: mute upvote and review notices (a tick marks the muted ones)
	void OpenMenu()
	{
		var menu = PicassoContextMenu.OpenAt( this, new Vector2( _more.Box.Rect.Left, _more.Box.Rect.Bottom ) );
		var upvotes = _muteUpvotes;
		var reviews = _muteReviews;
		System.Action muteUp = () => Mute( "upvotes", !upvotes );
		System.Action muteRev = () => Mute( "reviews", !reviews );
		menu.Add( upvotes ? "check" : "vote-up", upvotes ? "Upvote notices muted" : "Mute upvote notices", "", true, "", muteUp );
		menu.Add( reviews ? "check" : "star", reviews ? "Review notices muted" : "Mute review notices", "", true, "", muteRev );
	}

	void Mute( string kind, bool on )
	{
		System.Action<PicassoInboxReply> heard = reply =>
		{
			if ( !IsValid ) return;
			if ( !reply.Ok ) { PicassoModerationUi.Toast( this, reply.Error, "error", null ); return; }
			if ( kind == "upvotes" ) _muteUpvotes = on;
			else _muteReviews = on;
			var what = kind == "upvotes" ? "Upvote notices" : "Review notices";
			PicassoModerationUi.Toast( this, what + (on ? " muted." : " on again."), "ok", null );
		};
		_client.Ask( "mute", "k=" + kind + "&v=" + (on ? "1" : "0"), heard );
	}

	static long NowMs() => (System.DateTime.UtcNow.Ticks - 621355968000000000L) / 10000L;
}
