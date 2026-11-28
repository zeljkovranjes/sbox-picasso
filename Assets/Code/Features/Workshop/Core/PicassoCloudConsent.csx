/// <summary>
/// Which cloud workshops other than the official one you allowed or turned down (canonical URLs, see
/// <see cref="PicassoCloudKeys.Canonical"/>), kept in <c>picasso/cloud-consent.json</c>: a server host's workshop is
/// never contacted (your Steam id sent) before you allow it once. Plain data.
/// </summary>
public sealed class PicassoCloudConsent
{
	public List<string> Allowed { get; set; } = new List<string>();
	public List<string> Declined { get; set; } = new List<string>();
}
