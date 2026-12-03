/// <summary>
/// Shares as they are sent or saved, newest first. Plain data. Saved, it is the host's library: <see cref="Format"/>
/// (0 for a file from before votes, reports, fingerprints and skins, 2026-11-21, which had no field;
/// <see cref="PicassoShareRules.Format"/> now), the shares, and the host's vote, report and use tables (each row naming
/// its share), kept apart from the shares so no share's record grows with its popularity.
/// </summary>
public sealed class PicassoShareList
{
	public int Format { get; set; }
	public List<PicassoShare> Shares { get; set; } = new List<PicassoShare>();
	public List<PicassoShareVote> Votes { get; set; } = new List<PicassoShareVote>();
	public List<PicassoShareReport> Reports { get; set; } = new List<PicassoShareReport>();
	public List<PicassoShareUse> Uses { get; set; } = new List<PicassoShareUse>();
}
