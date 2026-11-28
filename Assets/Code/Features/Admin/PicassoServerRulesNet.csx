/// <summary>
/// The server rules on the network: one object the host spawns and owns, holding the rules as JSON, and the
/// characters the host set on players (<see cref="PicassoAdminForces"/>, never saved). Players who join later get
/// both once with the object; a change resends that one string. Each player's
/// <see cref="PicassoServerRulesSystem"/> reads them when they change.
/// </summary>
public sealed class PicassoServerRulesNet : Component
{
	[Sync( SyncFlags.FromHost )] public string Rules { get; set; } = "";
	[Sync( SyncFlags.FromHost )] public string Forces { get; set; } = "";
}
