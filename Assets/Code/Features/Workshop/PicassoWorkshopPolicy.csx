/// <summary>
/// The server's rules as the workshop host asks them: who may publish, vote, report or fetch items, which shares are
/// blocked, and the report thresholds. This base allows everything and keeps the workshop's own thresholds; the
/// server-rules feature overrides it and sets <see cref="PicassoWorkshopSystem.Policy"/>, so the workshop never names
/// that feature's types (a missing name would fail at run time).
/// </summary>
public class PicassoWorkshopPolicy
{
	/// <summary>Why <paramref name="caller"/> may not do <paramref name="what"/> ("publish", "vote", "report", "items"); "" when they may.</summary>
	public virtual string Refusal( string what, Connection caller ) => "";

	/// <summary>Why <paramref name="caller"/> may not publish now (asked once per publish, after <see cref="Refusal"/>); "" when they may.</summary>
	public virtual string PublishRefusal( Connection caller ) => "";

	/// <summary>Whether a share of <paramref name="kind"/> with <paramref name="fingerprint"/> by <paramref name="author"/> is blocked.</summary>
	public virtual bool ShareBlocked( string kind, string fingerprint, string author ) => false;

	/// <summary>How many players must report a share before it is held (and they must be 20% of its voters and reporters).</summary>
	public virtual int ReportsToHold() => 5;

	/// <summary>Hours of the host's running time a held share waits before it is deleted; 0 never deletes.</summary>
	public virtual double HeldHours() => 24.0;

	/// <summary>Goes up whenever the rules change, so the host checks its shares against them again.</summary>
	public virtual int Version() => 0;

	/// <summary>
	/// The cloud workshop this server uses (its base URL); "" for the host-kept one. The default is the Picasso
	/// workshop every server shares (PicassoWorkshopSystem.DefaultCloudUrl).
	/// </summary>
	public virtual string CloudUrl() => "https://api.chomnr.com/sbox/picasso";

	/// <summary>The most shares the host-kept workshop keeps; the oldest go first.</summary>
	public virtual int MostShares() => 2000;
}
