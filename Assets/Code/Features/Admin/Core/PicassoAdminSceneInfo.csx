/// <summary>
/// One of a player's scenes as the Server window lists it (filled by the Scenes feature through
/// <c>PicassoServerRulesSystem.ScenesOf</c>, so the admin never names its types): its id, name, how many objects it
/// holds and whether others may change it. Plain data.
/// </summary>
public sealed class PicassoAdminSceneInfo
{
	public string Id { get; set; } = "";
	public string Name { get; set; } = "";
	public int Objects { get; set; }
	public bool Open { get; set; }
}
