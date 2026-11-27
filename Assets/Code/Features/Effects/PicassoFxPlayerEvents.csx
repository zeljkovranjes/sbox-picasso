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
		if ( player is null || !player.IsValid() || Scene != Game.ActiveScene ) return;
		var effects = Scene.GetSystem<PicassoEffectsSystem>();
		if ( effects is null ) return;
		var head = args.Tags is not null && args.Tags.Has( "head" );
		effects.Damaged( player.GameObject, args.Position, args.DamageTaken, head );
	}

	public void OnPlayerDied( Player player, PlayerDiedParams args )
	{
		if ( player is null || !player.IsValid() || Scene != Game.ActiveScene ) return;
		var effects = Scene.GetSystem<PicassoEffectsSystem>();
		if ( effects is null ) return;
		effects.Died( player.GameObject, args.Instigator );
	}
}
