/// <summary>
/// One capability (see <see cref="PicassoAdminCapability"/>) the host took from one player on this server, until a
/// time or until lifted. Kept only in the host's server rules: the player's own saved data never changes, so on
/// another server everything of theirs is there as it was.
/// </summary>
public sealed class PicassoAdminRestriction
{
	/// <summary>The player's Steam id, as text.</summary>
	public string Player { get; set; } = "";

	/// <summary>Their name when it was set, to list them by after they left.</summary>
	public string PlayerName { get; set; } = "";

	/// <summary>The capability's key.</summary>
	public string What { get; set; } = "";

	/// <summary>When it ends, in UTC ticks; 0 lasts until the host lifts it.</summary>
	public long Until { get; set; }

	/// <summary>When it was set, in UTC ticks.</summary>
	public long Since { get; set; }

	/// <summary>Whether it applies at <paramref name="now"/> (UTC ticks).</summary>
	public bool IsActive( long now ) => Until == 0 || Until > now;
}
