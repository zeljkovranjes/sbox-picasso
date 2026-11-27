/// <summary>
/// The server rules on the network: one object the host spawns and owns, holding the rules as JSON. Players who join
/// later get it once with the object; a change resends the one string. Each player's
/// <see cref="PicassoServerRulesSystem"/> reads it when it changes.
/// </summary>
public sealed class PicassoServerRulesNet : Component
{
	[Sync( SyncFlags.FromHost )] public string Rules { get; set; } = "";
}
