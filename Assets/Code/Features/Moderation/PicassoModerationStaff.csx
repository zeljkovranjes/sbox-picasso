/// <summary>
/// Granting and revoking moderators (the admin's; the server refuses anyone else). Granting is confirmed with the
/// device keys the role will bind, since it hands out power over everyone's shares; revoking offers Undo (grant again).
/// </summary>
public static class PicassoModerationStaff
{
	public static void Grant( PicassoModerationWindow window, Sandbox.UI.Panel from, string steamId, string name, List<PicassoModerationDevice> devices, System.Action after )
	{
		var keys = "";
		foreach ( var device in devices )
		{
			if ( device.Status != "active" ) continue;
			keys += (keys == "" ? "" : ", ") + device.Key;
		}
		var text = "Make " + (string.IsNullOrEmpty( name ) ? steamId : name) + " (" + steamId + ") a moderator. They can hold, delete and restore shares, ban players and read the audit log of their own actions."
			+ "\n\nBound devices: " + (keys == "" ? "none yet (their next device asks you for a link)" : keys) + ".";
		System.Action confirmed = () => GrantNow( window, from, steamId, after );
		PicassoModal.Confirm( from, "Grant moderator?", text, "Grant moderator", confirmed );
	}

	static void GrantNow( PicassoModerationWindow window, Sandbox.UI.Panel from, string steamId, System.Action after )
	{
		System.Action<PicassoModerationReply> heard = reply =>
		{
			if ( !from.IsValid() ) return;
			if ( !reply.Ok )
			{
				PicassoModerationUi.Toast( from, reply.Error, "error", null );
				return;
			}
			var bound = reply.Devices.Count == 1 ? "1 device bound" : reply.Devices.Count + " devices bound";
			PicassoModerationUi.Toast( from, (string.IsNullOrEmpty( reply.Answer ) ? "Moderator granted" : reply.Answer) + ", " + bound, "ok", null );
			PicassoMotion.Sweep( from );
			if ( after is not null ) after.Invoke();
		};
		window.Client.Ask( "grant", "bv=" + steamId, heard );
	}

	public static void Revoke( PicassoModerationWindow window, Sandbox.UI.Panel from, string steamId, string name, System.Action after )
	{
		System.Action undo = () => GrantNow( window, from, steamId, after );
		PicassoModerationActions.SendWithUndo( window, from, "revoke", "bv=" + steamId, after, undo );
	}
}
