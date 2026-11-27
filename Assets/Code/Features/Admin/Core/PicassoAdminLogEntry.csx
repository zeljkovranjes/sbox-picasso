/// <summary>One thing an admin did on this server, for the log: when, what, to whom or what, and how long.</summary>
public sealed class PicassoAdminLogEntry
{
	/// <summary>When, in UTC ticks.</summary>
	public long Ticks { get; set; }

	/// <summary>What was done, in words ("Turned off paint", "Blocked share").</summary>
	public string Action { get; set; } = "";

	/// <summary>Who or what it was done to ("everyone", a player's or a share's name).</summary>
	public string Target { get; set; } = "";

	/// <summary>More: how long, which kinds … ("" for nothing).</summary>
	public string Detail { get; set; } = "";
}
