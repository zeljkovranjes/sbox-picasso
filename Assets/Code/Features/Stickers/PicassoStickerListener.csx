/// <summary>
/// Hears what a player's weapons do (the engine's weapon events, posted on every machine to the weapon and the objects
/// above it) for their stickers: on the player's object, local only (not networked, not saved, hidden), beside the
/// effects' own listener. Hands each event to the sticker system for <see cref="Owner"/> (their id, "" for you).
/// </summary>
public sealed class PicassoStickerListener : Component, BaseCombatWeapon.IEvents
{
	public string Owner { get; set; } = "";

	public void OnWeaponEvent( BaseCombatWeapon weapon, string name )
	{
		if ( weapon is null ) return;
		var system = Scene.GetSystem<PicassoStickerSystem>();
		if ( system is null ) return;
		system.WeaponEvent( Owner, weapon, name ?? "" );
	}
}
