/// <summary>
/// Moderation actions more than one tab sends: one signed op with a toast for its answer (the server's words, or its
/// refusal), then what the tab does next. The server decides; nothing here checks a role.
/// </summary>
public static class PicassoModerationActions
{
	/// <summary>Sends <c>mod do=<paramref name="action"/></c>; toasts the answer (Undo with <paramref name="undo"/> when given); <paramref name="after"/> runs on success.</summary>
	public static void SendWithUndo( PicassoModerationWindow window, Sandbox.UI.Panel from, string action, string query, System.Action after, System.Action undo )
	{
		System.Action<PicassoModerationReply> heard = reply =>
		{
			if ( !from.IsValid() ) return;
			if ( !reply.Ok )
			{
				PicassoModerationUi.Toast( from, reply.Error, "error", null );
				return;
			}
			PicassoModerationUi.Toast( from, string.IsNullOrEmpty( reply.Answer ) ? "Done." : reply.Answer, "ok", undo );
			PicassoMotion.Sweep( from );
			if ( after is not null ) after.Invoke();
		};
		window.Client.Ask( action, query, heard );
	}

	/// <summary>As <see cref="SendWithUndo"/> with no Undo.</summary>
	public static void Send( PicassoModerationWindow window, Sandbox.UI.Panel from, string action, string query, System.Action after )
	{
		SendWithUndo( window, from, action, query, after, null );
	}

	/// <summary>Marks a reporter abusive (their reports stop counting) or clears it; Undo flips it back.</summary>
	public static void MarkAbusive( PicassoModerationWindow window, Sandbox.UI.Panel from, string steamId, bool abusive, System.Action after )
	{
		System.Action undo = () => Send( window, from, "abusive", "bv=" + steamId + "&v=" + (abusive ? "0" : "1"), after );
		SendWithUndo( window, from, "abusive", "bv=" + steamId + "&v=" + (abusive ? "1" : "0"), after, undo );
	}
}
