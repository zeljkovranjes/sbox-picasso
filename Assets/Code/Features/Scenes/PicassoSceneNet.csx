/// <summary>
/// The scenes on the network: one object the host spawns and owns. It holds the scenes in the world (<see cref="Shares"/>,
/// <see cref="PicassoSceneShares"/>' text) and carries every request: edits go reliably to the host
/// (<see cref="Request"/>), each answered to its sender only (<see cref="Answer"/>); a gizmo drag and the collaborators'
/// cursors go unreliably and metered (<see cref="Drag"/>, <see cref="Cursor"/>), the host relaying cursors to everyone
/// (<see cref="CursorRelay"/>). The host checks everything (see <see cref="PicassoScenesHost"/>). On the host it also hears
/// Sandbox's toolgun: what the Remover takes of Picasso's goes into the history as a delete.
/// </summary>
public sealed class PicassoSceneNet : Component, IToolActionEvents
{
	[Sync( SyncFlags.FromHost )] public string Shares { get; set; } = "";

	/// <summary>The host's clock (UTC ms), written every second: what animation starts count in on every machine.</summary>
	[Sync( SyncFlags.FromHost )] public long HostMs { get; set; }

	/// <summary>The World's changes to the map's own objects (<see cref="PicassoSceneMapEdits"/>' text).</summary>
	[Sync( SyncFlags.FromHost )] public string World { get; set; } = "";

	/// <summary>The map the World was made on (its edits apply only there).</summary>
	[Sync( SyncFlags.FromHost )] public string WorldMap { get; set; } = "";

	[Rpc.Host]
	public void Request( string text ) => Scene.GetSystem<PicassoScenesSystem>().Host.Receive( this, Rpc.Caller, text );

	[Rpc.Host( NetFlags.Unreliable )]
	public void Drag( string id, Vector3 position, Rotation rotation, float scale ) => Scene.GetSystem<PicassoScenesSystem>().Host.Drag( Rpc.Caller, id, position, rotation, scale );

	[Rpc.Host( NetFlags.Unreliable )]
	public void Cursor( Vector3 at, bool hit, string picked ) => Scene.GetSystem<PicassoScenesSystem>().Host.Cursor( this, Rpc.Caller, at, hit, picked );

	[Rpc.Broadcast( NetFlags.Unreliable | NetFlags.HostOnly )]
	public void CursorRelay( string who, string name, Vector3 at, bool hit, string picked ) => Scene.GetSystem<PicassoScenesSystem>().Presence.Heard( Rpc.Caller, who, name, at, hit, picked );

	/// <summary>A player pressed Use on a Picasso object, or shot it ("use", "shot"): its script's OnUse or OnShot; the host checks and relays it.</summary>
	[Rpc.Host( NetFlags.Unreliable )]
	public void Act( string key, string kind ) => Scene.GetSystem<PicassoScenesSystem>().Host.Act( this, Rpc.Caller, key, kind );

	/// <summary>An object's event (use, touch) for its script on every machine, from the host only.</summary>
	[Rpc.Broadcast( NetFlags.Unreliable | NetFlags.HostOnly )]
	public void EventRelay( string key, string kind, string who ) => Scene.GetSystem<PicassoScenesSystem>().View.Heard( Rpc.Caller, key, kind, who );

	[Rpc.Broadcast( NetFlags.HostOnly )]
	public void Answer( int serial, string text ) => Scene.GetSystem<PicassoScenesSystem>().Answered( Rpc.Caller, serial, text );

	public void OnToolAction( IToolActionEvents.ActionData e )
	{
		if ( e is not null && e.Tool is RemoverTool ) Scene.GetSystem<PicassoScenesSystem>().Host.RemoverStarts();
	}

	public void OnPostToolAction( IToolActionEvents.PostActionData e )
	{
		if ( e is not null && e.Tool is RemoverTool ) Scene.GetSystem<PicassoScenesSystem>().Host.RemoverDone( e.Player );
	}
}
