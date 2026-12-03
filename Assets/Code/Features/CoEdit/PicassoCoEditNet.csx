/// <summary>
/// Co-editing on the network: one object the host spawns and owns. It holds every session (<see cref="Sessions"/>,
/// <see cref="PicassoCoEditSessions"/>' text) and carries the messages: requests (invite, accept, decline, remove,
/// leave, end, lock, unlock) and guests' edits go reliably to the host, which checks them (<see cref="PicassoCoEditHost"/>)
/// and hands an edit to the owner's machine only (<see cref="Deliver"/>); an invite goes to the invited player only
/// (<see cref="Invited"/>); cursors go unreliably and are relayed to the session's members only.
/// </summary>
public sealed class PicassoCoEditNet : Component
{
	[Sync( SyncFlags.FromHost )] public string Sessions { get; set; } = "";

	/// <summary>The host's clock in whole seconds (what invite and lock ends count in), written every second.</summary>
	[Sync( SyncFlags.FromHost )] public long Clock { get; set; }

	[Rpc.Host]
	public void Request( string text ) => Scene.GetSystem<PicassoCoEditSystem>().Host.Receive( Rpc.Caller, text );

	[Rpc.Host]
	public void Edit( string owner, string kind, string part, string payload ) => Scene.GetSystem<PicassoCoEditSystem>().Host.Edit( Rpc.Caller, owner, kind, part, payload );

	[Rpc.Broadcast( NetFlags.HostOnly )]
	public void Deliver( string from, string fromName, string feature, string kind, string part, string payload ) => Scene.GetSystem<PicassoCoEditSystem>().Delivered( Rpc.Caller, from, fromName, feature, kind, part, payload );

	[Rpc.Broadcast( NetFlags.HostOnly )]
	public void Invited( string owner, string ownerName, string feature ) => Scene.GetSystem<PicassoCoEditSystem>().InviteHeard( Rpc.Caller, owner, ownerName, feature );

	[Rpc.Broadcast( NetFlags.HostOnly )]
	public void Answer( int serial, string text ) => Scene.GetSystem<PicassoCoEditSystem>().Answered( Rpc.Caller, serial, text );

	[Rpc.Host( NetFlags.Unreliable )]
	public void Cursor( Vector3 at, string part ) => Scene.GetSystem<PicassoCoEditSystem>().Host.Cursor( this, Rpc.Caller, at, part );

	[Rpc.Broadcast( NetFlags.Unreliable | NetFlags.HostOnly )]
	public void CursorRelay( string who, string name, Vector3 at, string part ) => Scene.GetSystem<PicassoCoEditSystem>().CursorHeard( Rpc.Caller, who, name, at, part );
}
