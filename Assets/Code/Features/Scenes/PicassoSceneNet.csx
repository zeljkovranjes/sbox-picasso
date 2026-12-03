/// <summary>
/// The scenes on the network: one object the host spawns and owns. It holds the scenes in the world (<see cref="Shares"/>,
/// <see cref="PicassoSceneShares"/>' text) and carries every request: edits go reliably to the host
/// (<see cref="Request"/>), each answered to its sender only (<see cref="Answer"/>); a gizmo drag and the collaborators'
/// cursors go unreliably and metered (<see cref="Drag"/>, <see cref="Cursor"/>), the host relaying cursors to everyone
/// (<see cref="CursorRelay"/>). The host checks everything (see <see cref="PicassoScenesHost"/>).
/// </summary>
public sealed class PicassoSceneNet : Component
{
	[Sync( SyncFlags.FromHost )] public string Shares { get; set; } = "";

	[Rpc.Host]
	public void Request( string text ) => Scene.GetSystem<PicassoScenesSystem>().Host.Receive( this, Rpc.Caller, text );

	[Rpc.Host( NetFlags.Unreliable )]
	public void Drag( string id, Vector3 position, Rotation rotation, float scale ) => Scene.GetSystem<PicassoScenesSystem>().Host.Drag( Rpc.Caller, id, position, rotation, scale );

	[Rpc.Host( NetFlags.Unreliable )]
	public void Cursor( Vector3 at, bool hit, string picked ) => Scene.GetSystem<PicassoScenesSystem>().Host.Cursor( this, Rpc.Caller, at, hit, picked );

	[Rpc.Broadcast( NetFlags.Unreliable | NetFlags.HostOnly )]
	public void CursorRelay( string who, string name, Vector3 at, bool hit, string picked ) => Scene.GetSystem<PicassoScenesSystem>().Presence.Heard( Rpc.Caller, who, name, at, hit, picked );

	[Rpc.Broadcast( NetFlags.HostOnly )]
	public void Answer( int serial, string text ) => Scene.GetSystem<PicassoScenesSystem>().Answered( Rpc.Caller, serial, text );
}
