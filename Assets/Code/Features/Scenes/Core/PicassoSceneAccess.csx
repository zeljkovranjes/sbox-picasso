/// <summary>
/// Who may change an object now, engine-free (the host asks this before every edit; the editor asks it to grey out
/// what it can't): the scene must let them in, an owner's lock keeps everyone else out, and an edit lock (someone
/// changing it right now) keeps everyone but its holder out until it is let go or its lease runs out. The host may
/// always, except over another player's live edit lock (it can take the lock away instead).
/// </summary>
public static class PicassoSceneAccess
{
	/// <summary>Seconds an edit lock lasts without being renewed (the holder's editor renews it while it has the object picked).</summary>
	public const float LeaseSeconds = 6f;

	/// <summary>Why <paramref name="caller"/> may not change the object now, in words; "" when they may.</summary>
	public static string EditRefusal( string owner, bool pinned, string lockedBy, string lockedName, bool leaseOver, string caller, bool callerIsHost, bool sceneAllows )
	{
		if ( lockedBy != "" && lockedBy != caller && !leaseOver )
			return (lockedName == "" ? "Someone" : lockedName) + " is changing this right now.";
		if ( callerIsHost ) return "";
		if ( pinned && caller != owner ) return "Its owner locked it.";
		if ( !sceneAllows ) return "This scene's owner hasn't invited you to change it.";
		return "";
	}

	/// <summary>Whether <paramref name="caller"/> may lock or unlock it for good (its owner, or the host).</summary>
	public static bool MayPin( string owner, string caller, bool callerIsHost ) => callerIsHost || (caller != "" && caller == owner);
}
