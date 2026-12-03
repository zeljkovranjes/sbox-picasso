/// <summary>
/// The inbox's words and small rules: each notice type's mark and label, the caps as the player reads them, the
/// badge text, threads grouped from the list, and when the unread count may be asked again. Engine-free.
/// </summary>
public static class PicassoInboxWords
{
	/// <summary>Least seconds between counts asked on opening the menu (the timer is the cloud client's, 2 min).</summary>
	public const double OpenRefreshSeconds = 30.0;

	/// <summary>The line icon (Assets/ui/actions) that marks an item's type.</summary>
	public static string Mark( PicassoInboxItem item )
	{
		if ( item is null ) return "inbox";
		if ( item.Kind == "message" || item.Kind == "reply" ) return "message";
		var type = item.Type ?? "";
		if ( type == "ban" || type == "denied" ) return "ban";
		if ( type == "unban" || type == "lift" ) return "unlock";
		if ( type == "held" ) return "hold";
		if ( type == "deleted" ) return "delete";
		if ( type == "restored" ) return "restore";
		if ( type == "dismissed" ) return "check";
		if ( type == "strike" ) return "strike";
		if ( type == "pause" ) return "pause";
		if ( type == "grant" || type == "revoke" ) return "moderation";
		if ( type == "upvotes" ) return "vote-up";
		if ( type == "review" ) return "star";
		if ( type == "message" ) return "message";
		return "inbox";
	}

	/// <summary>The mono label over an item ("NOTICE: STRIKE", "MODERATOR", "REVIEW").</summary>
	public static string Label( PicassoInboxItem item )
	{
		if ( item is null ) return "";
		if ( item.Kind == "message" || item.Kind == "reply" )
		{
			var role = PicassoModerationWords.RoleLabel( item.FromRole );
			if ( item.Kind == "reply" ) return "YOUR REPLY";
			return role == "" ? "MESSAGE" : role;
		}
		var type = item.Type ?? "";
		if ( type == "upvotes" ) return "UPVOTES";
		if ( type == "review" ) return "REVIEW";
		if ( type == "denied" ) return "NOT APPROVED";
		return type == "" ? "NOTICE" : "NOTICE: " + type.ToUpperInvariant();
	}

	/// <summary>The item's text as shown: upvotes and reviews put together from their fields when the server left Text empty.</summary>
	public static string Body( PicassoInboxItem item )
	{
		if ( item is null ) return "";
		var text = item.Text ?? "";
		if ( item.Type == "upvotes" && text == "" )
			return (item.ShareName ?? "Your share") + " got " + item.Stars + (item.Stars == 1 ? " upvote today" : " upvotes today");
		if ( item.Type == "review" )
			return (item.FromName ?? "Someone") + " gave " + PicassoModerationWords.Stars( item.Stars ) + (text == "" ? "" : ": " + text);
		return text;
	}

	/// <summary>Whether clicking the item opens a share in the Workshop.</summary>
	public static bool OpensShare( PicassoInboxItem item ) => item is not null && !string.IsNullOrEmpty( item.Share ) && item.Type != "deleted";

	/// <summary>The badge's text: "" for none, the count, "99+".</summary>
	public static string Badge( int unread )
	{
		if ( unread <= 0 ) return "";
		return unread > 99 ? "99+" : unread.ToString();
	}

	/// <summary>The caps under a reply box: "142 / 500 characters. You can send 3 more replies today".</summary>
	public static string Caps( int typed, int most, int left )
	{
		var chars = typed + " / " + most + " characters";
		if ( left <= 0 ) return chars + ". No replies left today";
		return chars + ". You can send " + left + (left == 1 ? " more reply today" : " more replies today");
	}

	public const string ClearedNote = "Messages are cleared at the start of each month.";

	/// <summary>Whether opening the menu may ask the count again (<paramref name="last"/> &lt; 0: never asked).</summary>
	public static bool OpenRefreshDue( double now, double last ) => last < 0 || now - last >= OpenRefreshSeconds;
}
