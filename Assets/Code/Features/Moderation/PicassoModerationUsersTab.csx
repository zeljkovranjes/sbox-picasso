/// <summary>
/// The Users tab: look a player up by Steam id (Enter) or by name (a list of matches to pick from). A player's page:
/// name, role, shares, strikes, reports received and filed, publishing pause, ban, devices and address hashes; then
/// the actions: ban (publishing only or full, a length, a reason) and unban, clear strikes (confirmed: it can't be
/// undone), lift the pause, mark their reports abusive, message them, see their shares, and for the admin grant or
/// revoke moderator. Undo in the toast where the server can put it back.
/// </summary>
public sealed class PicassoModerationUsersTab : Sandbox.UI.Panel
{
	PicassoModerationWindow _window;
	PicassoModerationUserField _lookup;
	Sandbox.UI.Panel _body;
	string _shown = "";
	int _asked;

	public PicassoModerationUsersTab( PicassoModerationWindow window )
	{
		_window = window;
		AddClass( "mod-tab" );
		AddClass( "mod-column" );
		var head = PicassoModerationUi.Box( this, "mod-head mod-filters" );
		// Autocomplete: names as you type, a pasted Steam id or profile link at once, Enter for a name search
		_lookup = head.AddChild( new PicassoModerationUserField( window.Client.Workshop, "Name, Steam id or profile link" ) );
		System.Action<PicassoUserSuggestion> picked = user => Look( user.SteamId );
		System.Action<string> resolved = id => Look( id );
		System.Action<string> entered = text => Find( text );
		_lookup.Picker.Picked = picked;
		_lookup.Picker.Resolved = resolved;
		_lookup.Picker.Entered = entered;
		_body = PicassoModerationUi.Box( this, "mod-detail wide picasso-scroll" );
		PicassoModerationUi.State( _body, "empty", "Type a name (suggestions after 2 letters), or paste a Steam id or profile link." );
	}

	/// <summary>Shows this player's page.</summary>
	public void Look( string steamId )
	{
		Find( steamId ?? "" );
	}

	/// <summary>Escape: nothing to close inside (the window closes).</summary>
	public bool Back() => false;

	void Find( string text )
	{
		if ( text == "" ) return;
		var asked = ++_asked;
		PicassoModerationUi.Clear( _body );
		PicassoModerationUi.State( _body, "loading", "Looking up…" );
		var byId = PicassoModerationWords.IsSteamId( text );
		System.Action<PicassoModerationReply> heard = reply =>
		{
			if ( asked != _asked || !IsValid ) return;
			PicassoModerationUi.Clear( _body );
			if ( !reply.Ok )
			{
				PicassoModerationUi.State( _body, "error", reply.Error );
				return;
			}
			if ( reply.User is not null && reply.User.SteamId != "" )
			{
				ShowUser( reply.User );
				return;
			}
			if ( reply.Users.Count == 0 )
			{
				PicassoModerationUi.State( _body, "empty", "Nobody by that name." );
				return;
			}
			PicassoModerationUi.Text( _body, reply.Users.Count + " players match", "section-title" );
			foreach ( var user in reply.Users ) AddHit( user );
		};
		_window.Client.Ask( "user", byId ? "bv=" + text : "q=" + _window.Client.Text( text ), heard );
	}

	void AddHit( PicassoModerationUser user )
	{
		var row = PicassoModerationUi.Box( _body, "mod-row" );
		PicassoModerationUi.Name( row, user.Name, user.Role, "row-name" );
		PicassoModerationUi.Text( row, user.SteamId, "row-meta" );
		var steamId = user.SteamId;
		System.Action open = () => Look( steamId );
		row.AddEventListener( "onclick", open );
	}

	void ShowUser( PicassoModerationUser user )
	{
		_shown = user.SteamId;
		var steamId = user.SteamId;
		var name = user.Name;
		System.Action reload = () => Find( steamId );

		var head = PicassoModerationUi.Box( _body, "detail-head" );
		PicassoModerationUi.Icon( head, "person", "detail-icon" );
		var titles = PicassoModerationUi.Box( head, "detail-titles" );
		PicassoModerationUi.Name( titles, user.Name, user.Role, "detail-title" );
		var chips = PicassoModerationUi.Box( titles, "row-line" );
		PicassoModerationUi.Text( chips, user.SteamId, "row-meta" );
		var roleLabel = PicassoModerationWords.RoleLabel( user.Role );
		if ( roleLabel != "" ) PicassoModerationUi.Chip( chips, roleLabel, user.Role == PicassoModerationWords.Admin ? "role-admin" : "role-mod" );
		if ( user.Banned ) PicassoModerationUi.Chip( chips, user.BanScope == "publish" ? "PUBLISH BAN" : "BANNED", "red" );
		if ( user.Paused ) PicassoModerationUi.Chip( chips, "PAUSED", "" );
		if ( user.Abusive ) PicassoModerationUi.Chip( chips, "ABUSIVE REPORTER", "red" );

		// The numbers
		var numbers = PicassoModerationUi.Box( _body, "mod-tiles" );
		Tile( numbers, "SHARES", user.Shares.ToString() );
		Tile( numbers, "STRIKES", user.Strikes.ToString() );
		Tile( numbers, "REPORTS RECEIVED", user.Received.ToString() );
		Tile( numbers, "REPORTS FILED", user.Filed.ToString() );

		var standing = PicassoModerationUi.Box( _body, "detail-section" );
		PicassoModerationUi.Text( standing, "Standing", "section-title" );
		var ban = PicassoModerationWords.BanText( user.BanScope, user.BanUntil );
		PicassoModerationUi.Text( standing, ban == "" ? "Not banned." : ban + (string.IsNullOrEmpty( user.BanReason ) ? "" : ": " + user.BanReason), "detail-text" );
		var pause = PicassoModerationWords.PauseText( user.PausedUntil, user.PauseReason );
		PicassoModerationUi.Text( standing, pause == "" ? "Publishing open." : pause, "detail-text" );
		var tools = PicassoModerationUi.Box( standing, "mod-actions" );
		System.Action shares = () => _window.ShowSharesBy( steamId );
		System.Action message = () => _window.MessageUser( steamId, name );
		tools.AddChild( new PicassoButton( "Their shares", "secondary", shares ) );
		tools.AddChild( new PicassoButton( "Message", "secondary", message ) );
		if ( user.Banned )
		{
			// Undo bans again as it was (scope and remaining days)
			var scope = user.BanScope;
			var days = user.BanUntil == 0 ? 0 : Math.Max( 1, (int)((user.BanUntil - NowMs()) / 86400000L) + 1 );
			var reasonText = user.BanReason ?? "";
			System.Action rebanned = () => PicassoModerationActions.Send( _window, this, "ban", "bv=" + steamId + "&sc=" + scope + "&days=" + days + (reasonText == "" ? "" : "&r=" + _window.Client.Text( reasonText )), reload );
			System.Action unban = () => PicassoModerationActions.SendWithUndo( _window, this, "unban", "bv=" + steamId, reload, rebanned );
			tools.AddChild( new PicassoButton( "Unban", "secondary", unban ) );
		}
		if ( user.Paused )
		{
			System.Action lift = () => PicassoModerationActions.Send( _window, this, "lift", "bv=" + steamId, reload );
			tools.AddChild( new PicassoButton( "Lift pause", "secondary", lift ) );
		}
		if ( user.Strikes > 0 )
		{
			System.Action cleared = () => PicassoModerationActions.Send( _window, this, "clearstrikes", "bv=" + steamId, reload );
			System.Action clear = () => PicassoModal.Confirm( this, "Clear " + user.Strikes + " strikes?", "Every strike of " + name + " is removed. This can't be undone.", "Clear strikes", cleared );
			tools.AddChild( new PicassoButton( "Clear strikes", "destructive", clear ) );
		}
		var abusive = user.Abusive;
		System.Action mark = () => PicassoModerationActions.MarkAbusive( _window, this, steamId, !abusive, reload );
		tools.AddChild( new PicassoButton( abusive ? "Reports count again" : "Mark reporter abusive", "ghost", mark ) );

		// Ban
		var banSection = PicassoModerationUi.Box( _body, "detail-section" );
		PicassoModerationUi.Text( banSection, "Ban", "section-title" );
		var banRow = PicassoModerationUi.Box( banSection, "mod-tools" );
		var scopeControl = banRow.AddChild( new PicassoSegmented() );
		scopeControl.AddClass( "mod-filter" );
		scopeControl.Add( "publish", "Publishing only", "", "They can browse, vote and report, but not publish" );
		scopeControl.Add( "full", "Full", "", "Nothing signed works for them" );
		scopeControl.Set( "publish", false );
		var length = banRow.AddChild( new PicassoDropdown() );
		foreach ( var d in PicassoModerationWords.Durations() ) length.Add( d.ToString(), PicassoModerationWords.DurationLabel( d ) );
		length.Set( "7", false );
		var banReason = PicassoModerationUi.Field( banSection, "Reason (the player sees it in their inbox)" );
		System.Action unbanned = () => PicassoModerationActions.Send( _window, this, "unban", "bv=" + steamId, reload );
		System.Action doBan = () =>
		{
			var r = (banReason.Text ?? "").Trim();
			var query = "bv=" + steamId + "&sc=" + scopeControl.Value + "&days=" + length.Value + (r == "" ? "" : "&r=" + _window.Client.Text( r ));
			PicassoModerationActions.SendWithUndo( _window, this, "ban", query, reload, unbanned );
		};
		PicassoModerationUi.Box( banSection, "mod-actions" ).AddChild( new PicassoButton( "Ban", "destructive", doBan ) );

		// Devices and addresses
		var devices = PicassoModerationUi.Box( _body, "detail-section" );
		PicassoModerationUi.Text( devices, "Devices", "section-title" );
		if ( user.Devices.Count == 0 ) PicassoModerationUi.Text( devices, "No device keys.", "detail-text dim" );
		PicassoModerationDevice newest = null;
		foreach ( var device in user.Devices )
		{
			var row = PicassoModerationUi.Box( devices, "mod-row" );
			PicassoModerationUi.Text( row, device.Key, "row-name mono" );
			PicassoModerationUi.Chip( row, device.Status.ToUpperInvariant(), device.Status == "active" ? "" : "dim" );
			if ( device.Auto ) PicassoModerationUi.Chip( row, "NO CODE", "dim" );
			PicassoModerationUi.Text( row, PicassoModerationWords.DateOf( device.At ), "row-meta" );
			if ( device.Status == "active" && (newest is null || device.At > newest.At) ) newest = device;
		}
		if ( user.Ips.Count > 0 ) PicassoModerationUi.Text( devices, "Address hashes: " + string.Join( ", ", user.Ips ), "row-meta" );
		// A lost key: the player's newest device was let in without a code, so it can't change what they made before it.
		// Staff (never for themselves or other staff; the server refuses) move that say to it, once sure it's them
		if ( newest is not null && newest.Auto && string.IsNullOrEmpty( user.Role ) && steamId != _window.Client.Me )
		{
			var key = newest.Key;
			var seen = PicassoModerationWords.TimeOf( newest.At ) + " UTC";
			PicassoModerationUi.Text( devices, "Their newest device, " + key + ", was first seen " + seen + ". It can't change or delete shares and reviews made before it.", "detail-text dim" );
			System.Action trusted = () => PicassoModerationActions.Send( _window, this, "trust", "bv=" + steamId, reload );
			System.Action trust = () => PicassoModal.Confirm( this, "Trust this device for their older shares?",
				"Device " + key + ", first seen " + seen + ", can then change and delete everything " + name + " made. Do this only when you're sure they lost their old device. This can't be undone.",
				"Trust device", trusted );
			PicassoModerationUi.Box( devices, "mod-actions" ).AddChild( new PicassoButton( "Trust this player's current device for their older shares", "secondary", trust ) );
		}

		// The admin's: moderator or not
		if ( _window.Client.IsAdmin && user.Role != PicassoModerationWords.Admin )
		{
			var staff = PicassoModerationUi.Box( _body, "detail-section" );
			PicassoModerationUi.Text( staff, "Moderator", "section-title" );
			var buttons = PicassoModerationUi.Box( staff, "mod-actions" );
			if ( user.Role == PicassoModerationWords.Moderator )
			{
				System.Action revoke = () => PicassoModerationStaff.Revoke( _window, this, steamId, name, reload );
				buttons.AddChild( new PicassoButton( "Revoke moderator", "destructive", revoke ) );
			}
			else
			{
				var keys = user.Devices;
				System.Action grant = () => PicassoModerationStaff.Grant( _window, this, steamId, name, keys, reload );
				buttons.AddChild( new PicassoButton( "Grant moderator", "secondary", grant ) );
			}
		}
	}

	static void Tile( Sandbox.UI.Panel parent, string title, string value )
	{
		var tile = PicassoModerationUi.Box( parent, "mod-tile" );
		PicassoModerationUi.Text( tile, value, "tile-value" );
		PicassoModerationUi.Text( tile, title, "tile-title" );
	}

	static long NowMs() => (System.DateTime.UtcNow.Ticks - 621355968000000000L) / 10000L;
}
