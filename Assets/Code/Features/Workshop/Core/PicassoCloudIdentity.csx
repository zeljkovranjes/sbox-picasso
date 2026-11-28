/// <summary>
/// Who you are to cloud workshops, kept in <c>picasso/identity.json</c> (the data folder follows your Steam account):
/// a master secret made once (64 hex characters, never sent; each workshop gets its own key derived from it, see
/// <see cref="PicassoCloudKeys"/>) and the workshops (canonical URLs) its key is registered with. Losing the file makes a new device, which waits for approval
/// from a device already linked (or, for the owner, a new enrolment by the admin CLI). Plain data.
/// </summary>
public sealed class PicassoCloudIdentity
{
	public string Key { get; set; } = "";
	public List<string> Registered { get; set; } = new List<string>();
}
