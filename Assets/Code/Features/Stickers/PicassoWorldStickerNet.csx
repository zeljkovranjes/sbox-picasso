/// <summary>
/// The world's stickers on the network: one object the host spawns and owns (<see cref="PicassoWorldStickerSystem"/>).
/// It holds the list as JSON (<see cref="Stickers"/>, written by the host only) and carries the requests: place one,
/// take one of yours off, clear yours, and (the host or an admin) clear everyone's. The host checks each one.
/// </summary>
public sealed class PicassoWorldStickerNet : Component
{
	[Sync( SyncFlags.FromHost )] public string Stickers { get; set; } = "";

	[Rpc.Host]
	public void Place( string placement ) => Scene.GetSystem<PicassoWorldStickerSystem>().HostPlace( Rpc.Caller, placement );

	[Rpc.Host]
	public void Remove( int id ) => Scene.GetSystem<PicassoWorldStickerSystem>().HostRemove( Rpc.Caller, id );

	[Rpc.Host]
	public void ClearMine() => Scene.GetSystem<PicassoWorldStickerSystem>().HostClearMine( Rpc.Caller );

	[Rpc.Host]
	public void ClearAll() => Scene.GetSystem<PicassoWorldStickerSystem>().HostClearAll( Rpc.Caller );
}
