/// <summary>
/// Hears the Sandbox game's player events, which it sends to every machine (damage and deaths are broadcast by the
/// host), and hands hurts and kills to <see cref="PicassoEffectsSystem"/> for whoever's effects run here. Kept apart from
/// the effects system so the game's types are named only here.
/// </summary>
public sealed class PicassoFxPlayerEvents : GameObjectSystem, Global.IPlayerEvents
{
	public PicassoFxPlayerEvents( Scene scene ) : base( scene )
	{
	}

	public void OnPlayerDamage( Player player, PlayerDamageParams args )
	{
		if ( player is null || !player.IsValid() || !PicassoGameScene.Is( Scene ) ) return;
		var effects = Scene.GetSystem<PicassoEffectsSystem>();
		if ( effects is null ) return;
		var head = args.Tags is not null && args.Tags.Has( "head" );
		// Where the damage came from (the attacker's shot or blast), when the game knows it
		var from = args.Origin;
		effects.Damaged( player.GameObject, args.Position, PicassoFxCaps.Finite( from ) ? from : Vector3.Zero, args.DamageTaken, head );
	}

	public void OnPlayerDied( Player player, PlayerDiedParams args )
	{
		if ( player is null || !player.IsValid() || !PicassoGameScene.Is( Scene ) ) return;
		var effects = Scene.GetSystem<PicassoEffectsSystem>();
		if ( effects is null ) return;
		effects.Died( player.GameObject, args.Instigator );
	}
}
