/// <summary>
/// Picasso's part of an object in the world (one it spawned, or a prop or NPC from Sandbox's spawn menu that a player
/// started editing): which scene it is in and whose caps it counts against, what it is (<see cref="Record"/>, a
/// <see cref="PicassoSceneText"/> item record without the heavy texts) and its heavy texts each in its own synced
/// string, so a change resends only that one. Only the host writes it (after its checks); every machine shows it
/// (<see cref="PicassoScenesView"/>), players who join later get it with the object. <see cref="Revision"/> goes up
/// with every change. While someone edits it (<see cref="LockedBy"/>) or its owner locked it (<see cref="Pinned"/>),
/// the physgun and toolgun of everyone else leave it alone.
/// </summary>
public sealed class PicassoSceneObject : Component, IPhysgunEvent, IToolgunEvent
{
	/// <summary>The scene's owner (Steam id): the caps it counts against.</summary>
	[Sync( SyncFlags.FromHost )] public string Owner { get; set; } = "";
	/// <summary>Who placed it or first edited it (Steam id) and their name.</summary>
	[Sync( SyncFlags.FromHost )] public string Maker { get; set; } = "";
	[Sync( SyncFlags.FromHost )] public string MakerName { get; set; } = "";
	[Sync( SyncFlags.FromHost )] public string SceneId { get; set; } = "";
	[Sync( SyncFlags.FromHost )] public string Record { get; set; } = "";
	[Sync( SyncFlags.FromHost )] public string Look { get; set; } = "";
	[Sync( SyncFlags.FromHost )] public string Animation { get; set; } = "";
	[Sync( SyncFlags.FromHost )] public string Dabs { get; set; } = "";
	[Sync( SyncFlags.FromHost )] public string Effects { get; set; } = "";
	[Sync( SyncFlags.FromHost )] public string Skin { get; set; } = "";
	[Sync( SyncFlags.FromHost )] public string Cosmetics { get; set; } = "";
	/// <summary>Paint strokes on the prop's own surface (Paint's object paint code).</summary>
	[Sync( SyncFlags.FromHost )] public string PaintCode { get; set; } = "";
	[Sync( SyncFlags.FromHost )] public bool Pinned { get; set; }
	/// <summary>Who is editing it now (Steam id, "" for nobody) and their name.</summary>
	[Sync( SyncFlags.FromHost )] public string LockedBy { get; set; } = "";
	[Sync( SyncFlags.FromHost )] public string LockedName { get; set; } = "";
	[Sync( SyncFlags.FromHost )] public int Revision { get; set; }
	/// <summary>When its animation started, in the host's clock (ms, <see cref="PicassoScenesSystem.HostMs"/>): characters started together share it and play in step.</summary>
	[Sync( SyncFlags.FromHost )] public long AnimStart { get; set; }
	/// <summary>
	/// The thing as it was before Picasso changed anything (a light record, captured by the host when it was adopted or
	/// spawned): "Back to original" goes back to it. Its own colour property (a balloon's <c>Prop.Tint</c>) as it was is
	/// <see cref="OriginalTint"/>.
	/// </summary>
	[Sync( SyncFlags.FromHost )] public string Original { get; set; } = "";
	[Sync( SyncFlags.FromHost )] public string OriginalTint { get; set; } = "";
	/// <summary>Who spawned the thing (their connection's id, "" when unknown): its rules and destructive actions are theirs.</summary>
	[Sync( SyncFlags.FromHost )] public string Spawner { get; set; } = "";

	/// <summary>The object's id as text (what requests name it by).</summary>
	public string Key => GameObject.Id.ToString();

	/// <summary>Its item: the record with the heavy texts put back.</summary>
	public PicassoSceneItem Item()
	{
		var item = PicassoSceneText.ReadItem( Record );
		item.Look = Look ?? "";
		item.Animation = Animation ?? "";
		item.Dabs = Dabs ?? "";
		item.Effects = Effects ?? "";
		item.Skin = Skin ?? "";
		item.Cosmetics = Cosmetics ?? "";
		item.PaintCode = PaintCode ?? "";
		item.Pinned = Pinned;
		return item;
	}

	/// <summary>Whether Steam id <paramref name="steam"/> is kept off it right now (someone else editing it, or its owner's lock).</summary>
	public bool KeepsOff( string steam, bool isHost )
	{
		if ( LockedBy != "" && LockedBy != steam ) return true;
		return Pinned && !isHost && steam != Maker && steam != Owner;
	}

	public void OnPhysgunGrab( IPhysgunEvent.GrabEvent e )
	{
		if ( e is null || e.Grabber is null ) return;
		if ( KeepsOff( e.Grabber.SteamId.ToString(), e.Grabber.IsHost ) ) e.Cancelled = true;
	}

	public void OnToolgunSelect( IToolgunEvent.SelectEvent e )
	{
		if ( e is null || e.User is null ) return;
		if ( KeepsOff( e.User.SteamId.ToString(), e.User.IsHost ) ) e.Cancelled = true;
	}
}
