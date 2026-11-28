/// <summary>
/// The Audit tab: every moderation action, newest first, a page at a time (the server's cursors); filtered by actor
/// (a Steam id) and action. Moderators see only their own actions (the server's rule).
/// </summary>
public sealed class PicassoModerationAuditTab : Sandbox.UI.Panel
{
	PicassoModerationWindow _window;
	PicassoTextField _actor;
	PicassoDropdown _action;
	Sandbox.UI.Panel _list;
	PicassoModerationPager _pager;
	int _asked;

	public PicassoModerationAuditTab( PicassoModerationWindow window )
	{
		_window = window;
		AddClass( "mod-tab" );
		AddClass( "mod-column" );
		var head = PicassoModerationUi.Box( this, "mod-head mod-filters" );
		_actor = PicassoModerationUi.Field( head, "Actor Steam id, then Enter" );
		System.Func<string, bool> enter = button =>
		{
			if ( button != "enter" ) return false;
			Search();
			return true;
		};
		_actor.Keys = enter;
		_action = head.AddChild( new PicassoDropdown() );
		_action.Add( "", "Every action" );
		foreach ( var action in Actions() ) _action.Add( action, action.ToUpperInvariant() );
		_action.Set( "", false );
		System.Action<string> changed = v => Search();
		_action.Changed = changed;
		var columns = PicassoModerationUi.Box( this, "mod-row audit-columns" );
		PicassoModerationUi.Text( columns, "WHEN (UTC)", "audit-when" );
		PicassoModerationUi.Text( columns, "WHO", "audit-who" );
		PicassoModerationUi.Text( columns, "ACTION", "audit-action" );
		PicassoModerationUi.Text( columns, "TARGET", "audit-target" );
		PicassoModerationUi.Text( columns, "REASON", "audit-reason" );
		_list = PicassoModerationUi.Box( this, "mod-list picasso-scroll" );
		_pager = AddChild( new PicassoModerationPager() );
		System.Action turned = Load;
		_pager.Turned = turned;
		Search();
	}

	static string[] Actions() => new string[] { "dismiss", "hold", "remove", "restore", "allow", "recheck", "ban", "unban", "clearstrikes", "lift", "abusive", "grant", "revoke", "approve", "deny", "message" };

	void Search()
	{
		_pager.Reset();
		Load();
	}

	void Load()
	{
		var actor = (_actor.Text ?? "").Trim();
		if ( actor != "" && !PicassoModerationWords.IsSteamId( actor ) )
		{
			PicassoModerationUi.Clear( _list );
			PicassoModerationUi.State( _list, "error", "The actor is a Steam id: 17 digits starting 7656." );
			return;
		}
		var query = "";
		// The server's audit filters are "au" (actor Steam id) and "ac" (action)
		if ( actor != "" ) query = "au=" + actor;
		if ( _action.Value != "" ) query += (query == "" ? "" : "&") + "ac=" + _action.Value;
		if ( _pager.Query != "" ) query += (query == "" ? "" : "&") + _pager.Query;
		var asked = ++_asked;
		PicassoModerationUi.Clear( _list );
		PicassoModerationUi.State( _list, "loading", "Loading the log…" );
		System.Action<PicassoModerationReply> heard = reply =>
		{
			if ( asked != _asked || !IsValid ) return;
			PicassoModerationUi.Clear( _list );
			if ( !reply.Ok ) { PicassoModerationUi.State( _list, "error", reply.Error ); return; }
			_pager.Answered( reply.Next, reply.Audit.Count );
			if ( reply.Audit.Count == 0 ) PicassoModerationUi.State( _list, "empty", "Nothing logged for this filter." );
			foreach ( var line in reply.Audit ) AddLine( line );
		};
		_window.Client.Ask( "audit", query, heard );
	}

	void AddLine( PicassoModerationAudit line )
	{
		var row = PicassoModerationUi.Box( _list, "mod-row" );
		PicassoModerationUi.Text( row, PicassoModerationWords.TimeOf( line.At ), "audit-when" );
		PicassoModerationUi.Name( row, string.IsNullOrEmpty( line.ActorName ) ? line.Actor : line.ActorName, line.Role, "audit-who" );
		PicassoModerationUi.Text( row, (line.Action ?? "").ToUpperInvariant(), "audit-action" );
		PicassoModerationUi.Text( row, line.Target, "audit-target" );
		PicassoModerationUi.Text( row, line.Reason, "audit-reason" );
		row.Tooltip = "Address hash " + line.IpHash;
		row.TooltipClass = "picasso-tooltip";
	}
}
