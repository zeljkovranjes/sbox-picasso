/// <summary>
/// One player's appearance on the network: a small object the host spawns and owns for each connection
/// (<see cref="Owner"/>). The player sends a changed section to the host (<see cref="Send"/>); the host checks it
/// (cap, rules, at most two updates a second per player, the last one winning) and writes it. Each section is its own
/// synced string (JSON), so a change resends only that section, and players who join later get every section once
/// with the object. <see cref="Revision"/> goes up with every update, so other clients notice one by a single number
/// (see <see cref="PicassoAppearanceSystem"/>).
/// </summary>
public sealed class PicassoAppearanceNet : Component
{
	/// <summary>The connection id of the player whose appearance this is.</summary>
	[Sync] public string Owner { get; set; } = "";

	/// <summary>Customize: <see cref="PicassoAppearanceLook"/> (the character and its look).</summary>
	[Sync] public string Look { get; set; } = "";

	/// <summary>Dresser: <see cref="PicassoAppearanceCosmetics"/> (the character and what it wears).</summary>
	[Sync] public string Cosmetics { get; set; } = "";

	/// <summary>Paint: <see cref="PicassoPaintSave"/> (the character and its layers as PNGs), "" for none.</summary>
	[Sync] public string Paint { get; set; } = "";

	/// <summary>Effects: the worn effects' names and scripts (an effects outfit), "" for none.</summary>
	[Sync] public string Effects { get; set; } = "";

	/// <summary>Weapon skins (and their effects), as the weapons feature exports them, "" for none.</summary>
	[Sync] public string Weapons { get; set; } = "";

	[Sync] public int Revision { get; set; }

	/// <summary>The owner sends one changed section; the host takes it if it may (see <see cref="PicassoAppearanceSystem.HostReceive"/>).</summary>
	[Rpc.Host]
	public void Send( int section, string text ) => Scene.GetSystem<PicassoAppearanceSystem>().HostReceive( this, Rpc.Caller, section, text );

	/// <summary>
	/// An event other players' copies of the owner's effects need that the engine doesn't relay itself (a key, the shot
	/// of a physgun or toolgun click): to everyone, unreliable, sent by the owner at most a few times a second; each
	/// machine takes it only from the owner (see <see cref="PicassoEffectsSystem.Heard"/>).
	/// </summary>
	[Rpc.Broadcast( NetFlags.Unreliable )]
	public void FxEvent( int kind, Vector3 from, Vector3 to, bool hit, string text ) => Scene.GetSystem<PicassoEffectsSystem>().Heard( Owner, Rpc.Caller, kind, from, to, hit, text );
}
