/// <summary>
/// Everything a moderator sees about a player: shares, strikes, reports received and filed, the publishing pause
/// (<see cref="PausedUntil"/> 0 none, -1 until lifted, else ms), the ban (<see cref="BanScope"/> "", "publish" or
/// "full"; <see cref="BanUntil"/> 0 for good), whether their reports are marked abusive, their devices and address
/// hashes. Also a hit of a name search (only id, name, role filled). Plain data.
/// </summary>
public sealed class PicassoModerationUser
{
	public string SteamId { get; set; } = "";
	public string Name { get; set; } = "";
	public string Role { get; set; } = "";
	public int Shares { get; set; }
	public int Strikes { get; set; }
	public int Received { get; set; }
	public int Filed { get; set; }
	public long PausedUntil { get; set; }
	public string PauseReason { get; set; } = "";
	public string BanScope { get; set; } = "";
	public long BanUntil { get; set; }
	public string BanReason { get; set; } = "";
	public bool Abusive { get; set; }
	public List<PicassoModerationDevice> Devices { get; set; } = new List<PicassoModerationDevice>();
	public List<string> Ips { get; set; } = new List<string>();

	public bool Paused => PausedUntil != 0;
	public bool Banned => BanScope != "";
}
