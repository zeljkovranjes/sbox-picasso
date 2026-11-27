/// <summary>
/// Hears what a player's weapons do (the engine's weapon events: deploy, attack, reload, holster), which the engine
/// posts on every machine to the weapon and the objects above it: so it sits on the player's object, local only (not
/// networked, not saved, hidden), and hands each event to the player's <see cref="PicassoFxActor"/>.
/// </summary>
public sealed class PicassoFxWeaponListener : Component, BaseCombatWeapon.IEvents
{
	public PicassoFxActor Actor { get; set; }

	public void OnWeaponEvent( BaseCombatWeapon weapon, string name )
	{
		var actor = Actor;
		if ( actor is null || weapon is null ) return;
		actor.WeaponEvent( weapon, name ?? "" );
	}
}
