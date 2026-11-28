/// <summary>
/// The download gates' limits (<see cref="PicassoDownloadsSystem"/>): what you ask for, the Models window's background
/// checks, and other players' models (downloaded for you automatically). Read live.
/// </summary>
public sealed class PicassoDownloadSettings
{
	/// <summary>Your downloads running at once.</summary>
	[Property, Range( 1f, 4f )] public int PlayerAtOnce { get; set; } = 1;
	/// <summary>Your downloads waiting behind them; more are refused.</summary>
	[Property, Range( 0f, 10f )] public int PlayerWaiting { get; set; } = 3;
	/// <summary>Your downloads let in per window.</summary>
	[Property, Range( 1f, 60f )] public int PlayerPerWindow { get; set; } = 8;
	/// <summary>The window, in seconds.</summary>
	[Property, Range( 10f, 3600f )] public float PlayerWindowSeconds { get; set; } = 300f;

	/// <summary>The Models window's lazy checks running at once.</summary>
	[Property, Range( 1f, 6f )] public int ChecksAtOnce { get; set; } = 3;
	/// <summary>Checks waiting; more are left to the cheap pre-check.</summary>
	[Property, Range( 0f, 30f )] public int ChecksWaiting { get; set; } = 9;
	/// <summary>Checks downloaded per window; past it only the pre-check runs.</summary>
	[Property, Range( 1f, 200f )] public int ChecksPerWindow { get; set; } = 30;
	/// <summary>The checks' window, in seconds.</summary>
	[Property, Range( 10f, 3600f )] public float ChecksWindowSeconds { get; set; } = 300f;

	/// <summary>Other players' models downloading at once.</summary>
	[Property, Range( 1f, 4f )] public int OthersAtOnce { get; set; } = 1;
	/// <summary>Other players' models waiting; more show their citizen until a slot frees.</summary>
	[Property, Range( 0f, 64f )] public int OthersWaiting { get; set; } = 8;
	/// <summary>Other players' models downloaded per window.</summary>
	[Property, Range( 1f, 200f )] public int OthersPerWindow { get; set; } = 20;
	/// <summary>Their window, in seconds.</summary>
	[Property, Range( 10f, 3600f )] public float OthersWindowSeconds { get; set; } = 600f;
	/// <summary>How often a player shown as their citizen for the limit is tried again, in seconds.</summary>
	[Property, Range( 1f, 120f )] public float OthersRetrySeconds { get; set; } = 10f;
}
