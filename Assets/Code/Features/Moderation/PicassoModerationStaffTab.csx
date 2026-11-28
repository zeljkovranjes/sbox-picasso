/// <summary>
/// The Moderators tab (shown to the admin; the server refuses anyone else): the moderators with who granted them and
/// when, Revoke (Undo grants again); Grant by Steam id, confirmed with the devices it binds; and devices waiting to be
/// linked to a staff account, each with the code it shows, to approve or deny (only while the server links devices).
/// </summary>
public sealed class PicassoModerationStaffTab : Sandbox.UI.Panel
{
	PicassoModerationWindow _window;
	Sandbox.UI.Panel _mods;
	Sandbox.UI.Panel _linksSection;
	Sandbox.UI.Panel _links;
	PicassoModerationUserField _grant;
	int _asked;

	public PicassoModerationStaffTab( PicassoModerationWindow window )
	{
		_window = window;
		AddClass( "mod-tab" );
		AddClass( "mod-split" );
		var left = PicassoModerationUi.Box( this, "mod-side" );
		var head = PicassoModerationUi.Box( left, "mod-head mod-filters" );
		_grant = head.AddChild( new PicassoModerationUserField( window.Client.Workshop, "Player to make a moderator" ) );
		System.Action<PicassoUserSuggestion> picked = user => Grant( user.SteamId );
		System.Action<string> resolved = id => Grant( id );
		_grant.Picker.Picked = picked;
		_grant.Picker.Resolved = resolved;
		var tools = PicassoModerationUi.Box( left, "mod-tools" );
		PicassoModerationUi.Text( tools, "MODERATORS", "mod-count" );
		PicassoModerationUi.Box( tools, "mod-spacer" );
		System.Action refresh = Refresh;
		tools.AddChild( new PicassoIconButton( "reset", "Refresh", "", refresh ) );
		_mods = PicassoModerationUi.Box( left, "mod-list picasso-scroll" );
		// Device links exist only while the server links devices with a code (DEVICE_LINKING on)
		_linksSection = PicassoModerationUi.Box( this, "mod-detail picasso-scroll" );
		PicassoModerationUi.Text( _linksSection, "Device links waiting", "section-title" );
		PicassoModerationUi.Text( _linksSection, "A staff member signing in on a new device shows a code there. Approve only when they read you the same code.", "detail-text dim" );
		_links = PicassoModerationUi.Box( _linksSection, "mod-sublist" );
		Refresh();
	}

	public void Refresh()
	{
		var asked = ++_asked;
		PicassoModerationUi.Clear( _mods );
		PicassoModerationUi.State( _mods, "loading", "Loading moderators…" );
		var linking = _window.Client.Linking;
		_linksSection.SetClass( "hidden", !linking );
		PicassoModerationUi.Clear( _links );
		if ( linking ) PicassoModerationUi.State( _links, "loading", "Loading device links…" );
		System.Action<PicassoModerationReply> heardMods = reply =>
		{
			if ( asked != _asked || !IsValid ) return;
			PicassoModerationUi.Clear( _mods );
			if ( !reply.Ok ) { PicassoModerationUi.State( _mods, "error", reply.Error ); return; }
			if ( reply.Moderators.Count == 0 ) PicassoModerationUi.State( _mods, "empty", "No moderators yet." );
			foreach ( var mod in reply.Moderators ) AddModerator( mod );
		};
		System.Action<PicassoModerationReply> heardLinks = reply =>
		{
			if ( asked != _asked || !IsValid ) return;
			PicassoModerationUi.Clear( _links );
			if ( !reply.Ok ) { PicassoModerationUi.State( _links, "error", reply.Error ); return; }
			if ( reply.Links.Count == 0 ) PicassoModerationUi.State( _links, "empty", "No devices waiting." );
			foreach ( var link in reply.Links ) AddLink( link );
		};
		_window.Client.Ask( "mods", "", heardMods );
		if ( linking ) _window.Client.Ask( "links", "", heardLinks );
	}

	void AddModerator( PicassoModerationModerator mod )
	{
		var row = PicassoModerationUi.Box( _mods, "mod-row tall" );
		var words = PicassoModerationUi.Box( row, "row-words" );
		PicassoModerationUi.Name( words, mod.Name, PicassoModerationWords.Moderator, "row-name" );
		PicassoModerationUi.Text( words, mod.SteamId, "row-meta" );
		PicassoModerationUi.Text( words, "since " + PicassoModerationWords.DateOf( mod.At ) + (string.IsNullOrEmpty( mod.By ) ? "" : ", by " + mod.By), "row-meta" );
		PicassoModerationUi.Box( row, "mod-spacer" );
		var steamId = mod.SteamId;
		var name = mod.Name;
		System.Action open = () => _window.ShowUser( steamId );
		System.Action refresh = Refresh;
		System.Action revoke = () => PicassoModerationStaff.Revoke( _window, this, steamId, name, refresh );
		row.AddChild( new PicassoButton( "User", "ghost", open ) ).AddClass( "mod-small" );
		row.AddChild( new PicassoButton( "Revoke", "destructive", revoke ) ).AddClass( "mod-small" );
	}

	void AddLink( PicassoModerationLink link )
	{
		var row = PicassoModerationUi.Box( _links, "mod-row tall" );
		var words = PicassoModerationUi.Box( row, "row-words" );
		PicassoModerationUi.Text( words, link.Name + " (" + link.SteamId + ")", "row-name" );
		PicassoModerationUi.Text( words, "Device " + link.Key + ", " + PicassoModerationWords.TimeOf( link.At ) + " UTC", "row-meta" );
		PicassoModerationUi.Text( row, link.Code, "link-code" );
		var query = "bv=" + link.SteamId + "&key=" + link.Key + "&pin=" + link.Code;
		System.Action refresh = Refresh;
		System.Action approve = () => PicassoModerationActions.Send( _window, this, "approve", query, refresh );
		System.Action deny = () => PicassoModerationActions.Send( _window, this, "deny", query, refresh );
		row.AddChild( new PicassoButton( "Approve", "primary", approve ) ).AddClass( "mod-small" );
		row.AddChild( new PicassoButton( "Deny", "destructive", deny ) ).AddClass( "mod-small" );
	}

	void Grant( string steamId )
	{
		if ( !PicassoModerationWords.IsSteamId( steamId ) )
		{
			PicassoModerationUi.Toast( this, "A Steam id is 17 digits starting 7656.", "error", null );
			return;
		}
		// The confirmation names the devices the role will bind: look them up first
		System.Action refresh = Refresh;
		System.Action<PicassoModerationReply> heard = reply =>
		{
			if ( !IsValid ) return;
			if ( !reply.Ok || reply.User is null )
			{
				PicassoModerationUi.Toast( this, reply.Ok ? "No such player." : reply.Error, "error", null );
				return;
			}
			PicassoModerationStaff.Grant( _window, this, steamId, reply.User.Name, reply.User.Devices, refresh );
		};
		_window.Client.Ask( "user", "bv=" + steamId, heard );
	}
}
