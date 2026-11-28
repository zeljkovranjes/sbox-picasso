/// <summary>
/// The download gates every feature shares (<see cref="PicassoDownloadGate"/>, limits in <see cref="Settings"/>):
/// <see cref="Player"/> for what you ask for (Models Use / Try on / preview, Workshop Try on / Use / Keep a copy),
/// <see cref="Checks"/> for the Models window's background checks, <see cref="Others"/> for other players' models.
/// Times are RealTime.Now. Callers skip the gate for cached or already-downloaded items.
/// </summary>
public sealed class PicassoDownloadsSystem : GameObjectSystem
{
	public PicassoDownloadsSystem( Scene scene ) : base( scene )
	{
		Settings = new PicassoDownloadSettings();
		Player = new PicassoDownloadGate( 1, 3, 8, 300.0 );
		Checks = new PicassoDownloadGate( 3, 9, 30, 300.0 );
		Others = new PicassoDownloadGate( 1, 8, 20, 600.0 );
		Apply();
	}

	/// <summary>The limits (read again by <see cref="Apply"/>).</summary>
	public PicassoDownloadSettings Settings { get; set; }

	public PicassoDownloadGate Player { get; private set; }
	public PicassoDownloadGate Checks { get; private set; }
	public PicassoDownloadGate Others { get; private set; }

	/// <summary>The clock the gates run on.</summary>
	public static double Now() => RealTime.Now;

	/// <summary>Puts <see cref="Settings"/> on the gates.</summary>
	public void Apply()
	{
		var s = Settings;
		Player.Set( s.PlayerAtOnce, s.PlayerWaiting, s.PlayerPerWindow, s.PlayerWindowSeconds );
		Checks.Set( s.ChecksAtOnce, s.ChecksWaiting, s.ChecksPerWindow, s.ChecksWindowSeconds );
		Others.Set( s.OthersAtOnce, s.OthersWaiting, s.OthersPerWindow, s.OthersWindowSeconds );
	}

	/// <summary>Why you can't download now ("" when you can): for a disabled Use / Try on with its countdown.</summary>
	public string PlayerRefusal() => Player.Refusal( Now );
}
