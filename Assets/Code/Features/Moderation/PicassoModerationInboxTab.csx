/// <summary>
/// The staff Inbox tab: the threads staff opened with players, newest first (unread replies counted), a page at a
/// time; a thread's messages and replies on the right with a box to write more. "Message" on a user or a report opens
/// a new thread here (<see cref="Write"/>). Messages are at most 500 characters.
/// </summary>
public sealed class PicassoModerationInboxTab : Sandbox.UI.Panel
{
	const int MostChars = 500;

	PicassoModerationWindow _window;
	Sandbox.UI.Panel _threads;
	Sandbox.UI.Panel _thread;
	Sandbox.UI.Panel _messages;
	PicassoModerationPager _pager;
	Sandbox.UI.Label _to;
	Sandbox.UI.Label _caps;
	Sandbox.UI.TextEntry _text;
	PicassoButton _send;
	string _with = "";
	string _withName = "";
	string _threadId = "";
	int _typed = -1;
	int _asked;
	int _askedThread;
	Sandbox.UI.Panel _more;
	bool _sending;

	public PicassoModerationInboxTab( PicassoModerationWindow window )
	{
		_window = window;
		AddClass( "mod-tab" );
		AddClass( "mod-split" );
		var left = PicassoModerationUi.Box( this, "mod-side" );
		var head = PicassoModerationUi.Box( left, "mod-head mod-filters" );
		var to = head.AddChild( new PicassoModerationUserField( window.Client.Workshop, "New message to…" ) );
		System.Action<PicassoUserSuggestion> picked = user => Write( user.SteamId, user.Name );
		System.Action<string> resolved = id => Write( id, id );
		to.Picker.Picked = picked;
		to.Picker.Resolved = resolved;
		var tools = PicassoModerationUi.Box( left, "mod-tools" );
		PicassoModerationUi.Text( tools, "THREADS", "mod-count" );
		PicassoModerationUi.Box( tools, "mod-spacer" );
		System.Action refresh = Refresh;
		tools.AddChild( new PicassoIconButton( "reset", "Refresh", "", refresh ) );
		_threads = PicassoModerationUi.Box( left, "mod-list picasso-scroll" );
		_pager = left.AddChild( new PicassoModerationPager() );
		System.Action turned = Load;
		_pager.Turned = turned;

		_thread = PicassoModerationUi.Box( this, "mod-detail mod-thread" );
		_to = PicassoModerationUi.Text( _thread, "", "detail-title" );
		_messages = PicassoModerationUi.Box( _thread, "mod-messages picasso-scroll" );
		var compose = PicassoModerationUi.Box( _thread, "mod-compose" );
		_text = compose.AddChild( new Sandbox.UI.TextEntry() );
		_text.AddClass( "mod-field" );
		_text.AddClass( "mod-message-field" );
		_text.Multiline = true;
		_text.Placeholder = "Write to the player";
		var foot = PicassoModerationUi.Box( compose, "mod-tools" );
		_caps = PicassoModerationUi.Text( foot, "", "row-meta" );
		PicassoModerationUi.Box( foot, "mod-spacer" );
		System.Action send = Send;
		_send = foot.AddChild( new PicassoButton( "Send", "primary", send ) );
		ShowNoThread();
		Refresh();
	}

	/// <summary>A new thread to this player, the box ready to write.</summary>
	public void Write( string steamId, string name )
	{
		_with = steamId ?? "";
		_withName = string.IsNullOrEmpty( name ) ? _with : name;
		_threadId = "";
		_to.Text = "New message to " + _withName;
		PicassoModerationUi.Clear( _messages );
		PicassoModerationUi.State( _messages, "empty", "They read it in their inbox and can answer in this thread." );
		_thread.SetClass( "hidden", false );
		_text.Text = "";
		_text.Focus();
	}

	/// <summary>Escape closes an open thread first.</summary>
	public bool Back()
	{
		if ( _with == "" ) return false;
		ShowNoThread();
		return true;
	}

	public void Refresh()
	{
		_pager.Reset();
		Load();
	}

	public override void Tick()
	{
		base.Tick();
		// The caps line follows typing (only when the length changed)
		var length = (_text.Text ?? "").Length;
		if ( length > MostChars )
		{
			PicassoModerationUi.Cap( _text, MostChars );
			length = MostChars;
		}
		if ( length == _typed ) return;
		_typed = length;
		_caps.Text = length + " / " + MostChars + " characters";
		_send.SetEnabled( length > 0 && _with != "", _with == "" ? "Pick a thread first" : "Write something first" );
	}

	void ShowNoThread()
	{
		_with = "";
		_threadId = "";
		_to.Text = "No thread open";
		PicassoModerationUi.Clear( _messages );
		PicassoModerationUi.State( _messages, "empty", "Pick a thread, or use Message on a user or a report." );
		_typed = -1;
	}

	void Load()
	{
		var asked = ++_asked;
		PicassoModerationUi.Clear( _threads );
		PicassoModerationUi.State( _threads, "loading", "Loading threads…" );
		System.Action<PicassoModerationReply> heard = reply =>
		{
			if ( asked != _asked || !IsValid ) return;
			PicassoModerationUi.Clear( _threads );
			if ( !reply.Ok ) { PicassoModerationUi.State( _threads, "error", reply.Error ); return; }
			_pager.Answered( reply.Next, reply.Threads.Count );
			if ( reply.Threads.Count == 0 ) PicassoModerationUi.State( _threads, "empty", "No threads yet." );
			foreach ( var thread in reply.Threads ) AddThread( thread );
		};
		_window.Client.Ask( "threads", _pager.Query, heard );
	}

	void AddThread( PicassoModerationThread thread )
	{
		var row = PicassoModerationUi.Box( _threads, "mod-row tall" );
		var words = PicassoModerationUi.Box( row, "row-words" );
		var top = PicassoModerationUi.Box( words, "row-line" );
		PicassoModerationUi.Text( top, string.IsNullOrEmpty( thread.WithName ) ? thread.With : thread.WithName, "row-name" );
		if ( thread.Unread > 0 ) PicassoModerationUi.Chip( top, thread.Unread + " NEW", "" );
		PicassoModerationUi.Text( words, thread.Last, "row-meta" );
		PicassoModerationUi.Text( row, PicassoModerationWords.Ago( thread.At, NowMs() ), "row-meta row-when" );
		var id = thread.Thread;
		var with = thread.With;
		var name = thread.WithName;
		System.Action open = () => Open( id, with, name );
		row.AddEventListener( "onclick", open );
	}

	void Open( string thread, string with, string name )
	{
		_threadId = thread;
		_with = with;
		_withName = string.IsNullOrEmpty( name ) ? with : name;
		_to.Text = "Thread with " + _withName;
		_typed = -1;
		LoadThread( thread, "" );
	}

	// A thread's messages, 30 a page by keyset cursor: the first page replaces the view, "Load more" adds the next
	void LoadThread( string thread, string cursor )
	{
		var asked = ++_askedThread;
		if ( cursor == "" )
		{
			PicassoModerationUi.Clear( _messages );
			PicassoModerationUi.State( _messages, "loading", "Loading the thread…" );
		}
		System.Action<PicassoModerationReply> heard = reply =>
		{
			if ( asked != _askedThread || !IsValid ) return;
			if ( cursor == "" ) PicassoModerationUi.Clear( _messages );
			if ( _more is not null && _more.IsValid() ) _more.Delete( true );
			if ( !reply.Ok ) { PicassoModerationUi.State( _messages, "error", reply.Error ); return; }
			if ( cursor == "" && reply.Items.Count == 0 ) PicassoModerationUi.State( _messages, "empty", "Nothing in this thread." );
			foreach ( var item in reply.Items ) AddMessage( item );
			var next = reply.Next ?? "";
			if ( next != "" )
			{
				System.Action more = () => LoadThread( thread, next );
				_more = PicassoModerationUi.Box( _messages, "mod-actions" );
				_more.AddChild( new PicassoButton( "Load more", "ghost", more ) ).AddClass( "mod-small" );
			}
			if ( cursor == "" ) _messages.TryScrollToBottom();
		};
		_window.Client.Ask( "thread", "th=" + thread + (cursor == "" ? "" : "&cur=" + cursor), heard );
	}

	void AddMessage( PicassoInboxItem item )
	{
		var mine = item.From != _with;
		var bubble = PicassoModerationUi.Box( _messages, mine ? "mod-message staff" : "mod-message player" );
		var line = PicassoModerationUi.Box( bubble, "row-line" );
		PicassoModerationUi.Name( line, string.IsNullOrEmpty( item.FromName ) ? item.From : item.FromName, item.FromRole, "row-name" );
		PicassoModerationUi.Text( line, PicassoModerationWords.TimeOf( item.At ) + " UTC", "row-meta" );
		PicassoModerationUi.Text( bubble, item.Text, "detail-text" );
	}

	void Send()
	{
		var text = (_text.Text ?? "").Trim();
		if ( text == "" || _with == "" || _sending ) return;
		_sending = true;
		var query = "bv=" + _with + "&tx=" + _window.Client.Text( text ) + (_threadId == "" ? "" : "&th=" + _threadId);
		System.Action<PicassoModerationReply> heard = reply =>
		{
			_sending = false;
			if ( !IsValid ) return;
			if ( !reply.Ok )
			{
				PicassoModerationUi.Toast( this, reply.Error, "error", null );
				return;
			}
			_text.Text = "";
			var thread = string.IsNullOrEmpty( reply.Thread ) ? _threadId : reply.Thread;
			PicassoModerationUi.Toast( this, "Sent to " + _withName + ".", "ok", null );
			Open( thread, _with, _withName );
			Load();
		};
		_window.Client.Ask( "message", query, heard );
	}

	static long NowMs() => (System.DateTime.UtcNow.Ticks - 621355968000000000L) / 10000L;
}
