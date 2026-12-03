/// <summary>
/// One player's appearance on the network: a small object the host spawns and owns for each connection
/// (<see cref="Owner"/>). The player sends a changed section to the host (<see cref="Send"/>); the host checks it
/// (a token bucket per connection first, then cap, structure, rules, at most two updates a second per player, the last one winning) and writes it. Each section is its own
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

	/// <summary>
	/// Models: <see cref="PicassoModelsBodySection"/> (the model the body shows, and the citizen's look and cosmetics for
	/// players who can't show it), "" before a body.
	/// </summary>
	[Sync] public string Body { get; set; } = "";

	[Sync] public int Revision { get; set; }

	/// <summary>
	/// Emotes and poses: the owner's <see cref="PicassoPoseState"/> as JSON ("" for none), written by the host after its
	/// checks (see <see cref="PicassoPoseSystem.HostReceive"/>). Its own synced string, outside <see cref="Revision"/>:
	/// an emote starts at once, without waiting for the appearance's pace.
	/// </summary>
	[Sync] public string Emote { get; set; } = "";

	/// <summary>The owner sends their emote state; the host meters the caller first, then checks and writes it.</summary>
	[Rpc.Host]
	public void SendEmote( string text ) => Scene.GetSystem<PicassoPoseSystem>().HostReceive( this, Rpc.Caller, text );

	/// <summary>
	/// Animations: the owner's custom animation playing (<see cref="PicassoAnimationState"/> as JSON: the animation's
	/// code, speed, loop, a serial), "" for none, written by the host after its checks (see
	/// <see cref="PicassoAnimationSystem.HostReceive"/>). Its own synced string: sent only when a different animation
	/// starts or stops.
	/// </summary>
	[Sync] public string Animation { get; set; } = "";

	/// <summary>The owner sends their animation state; the host meters the caller, then checks and writes it.</summary>
	[Rpc.Host]
	public void SendAnimation( string text ) => Scene.GetSystem<PicassoAnimationSystem>().HostReceive( this, Rpc.Caller, text );

	/// <summary>
	/// The owner sends one changed section; the host meters the caller first (a token bucket per connection, before
	/// anything else), then takes it if it may (see <see cref="PicassoAppearanceSystem.HostReceive"/>).
	/// </summary>
	[Rpc.Host]
	public void Send( int section, string text ) => Scene.GetSystem<PicassoAppearanceSystem>().HostReceive( this, Rpc.Caller, section, text );

	/// <summary>
	/// An event other players' copies of the owner's effects need that the engine doesn't relay itself (a key, the shot
	/// of a physgun or toolgun click): the owner sends it to the host, unreliable, at most a few times a second. The host
	/// meters the caller, checks owner, kind, points and text and the rules (see
	/// <see cref="PicassoAppearanceSystem.HostFx"/>), then relays it to everyone with <see cref="FxRelay"/>.
	/// </summary>
	[Rpc.Host( NetFlags.Unreliable )]
	public void FxEvent( int kind, Vector3 from, Vector3 to, bool hit, string text ) => Scene.GetSystem<PicassoAppearanceSystem>().HostFx( this, Rpc.Caller, kind, from, to, hit, text );

	/// <summary>
	/// The host's relay of an owner's effect event to every machine (only the host may call it); each takes it only from
	/// the host and keeps its own limits (see <see cref="PicassoEffectsSystem.Heard"/>).
	/// </summary>
	[Rpc.Broadcast( NetFlags.Unreliable | NetFlags.HostOnly )]
	public void FxRelay( int kind, Vector3 from, Vector3 to, bool hit, string text ) => Scene.GetSystem<PicassoEffectsSystem>().Heard( Owner, Rpc.Caller, kind, from, to, hit, text );
}
