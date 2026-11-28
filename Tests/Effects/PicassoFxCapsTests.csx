/// <summary>
/// Engine-free checks of the receiver caps (<see cref="PicassoFxCaps"/>, FxGuard): the instruction shares (a run, a
/// player, everyone), the simulation, sprite, layer, drawn-layer, light and heat totals, the body scale, reach
/// (tracers and bursts near the body only), non-finite values cleaned before they reach a renderer, and no more than
/// three shows or hides a second. <see cref="Run"/> returns the failures.
/// </summary>
public static class PicassoFxCapsTests
{
	public static List<string> Run()
	{
		var failures = new List<string>();
		Totals( failures );
		Values( failures );
		Reach( failures );
		Visibility( failures );
		Scaling( failures );
		return failures;
	}

	static void Totals( List<string> failures )
	{
		var caps = new PicassoFxCaps();
		// One player can't pass their share, everyone together stops at the total
		var player = PicassoFxCaps.PlayerFrame;
		var runs = 0;
		while ( caps.Give( player ) > 0 && runs < 100 )
		{
			var used = caps.Give( player );
			player -= used;
			caps.Used( used );
			runs++;
		}
		if ( PicassoFxCaps.PlayerFrame - player != PicassoFxCaps.PlayerFrame || runs != PicassoFxCaps.PlayerFrame / PicassoFxCaps.RunFrame ) failures.Add( $"one player used {PicassoFxCaps.PlayerFrame - player} in {runs} runs" );

		caps.Reset();
		var total = 0;
		for ( int p = 0; p < 32; p++ )
		{
			var left = PicassoFxCaps.PlayerFrame;
			for ( int r = 0; r < 8; r++ )
			{
				var given = caps.Give( left );
				left -= given;
				caps.Used( given );
				total += given;
			}
		}
		if ( total != PicassoFxCaps.RemoteFrame ) failures.Add( $"32 players used {total}, not {PicassoFxCaps.RemoteFrame}" );

		caps.Reset();
		var layers = 0;
		while ( caps.TakeSimulated( PicassoFxSwarm.Most ) ) layers++;
		if ( layers != PicassoFxCaps.RemoteSimulated / PicassoFxSwarm.Most ) failures.Add( $"simulated {layers} layers of 64" );
		if ( caps.TakeSprites( 100000 ) != PicassoFxCaps.RemoteSprites || caps.TakeSprites( 5 ) != 0 ) failures.Add( "sprites shown past the total" );

		var lights = 0;
		while ( caps.TakeLayer( PicassoFxLayer.KindLight ) ) lights++;
		if ( lights != PicassoFxCaps.RemoteLights ) failures.Add( $"{lights} lights, not {PicassoFxCaps.RemoteLights}" );
		var draws = 0;
		while ( caps.TakeLayer( PicassoFxLayer.KindDraw ) ) draws++;
		if ( draws != PicassoFxCaps.RemoteDrawLayers ) failures.Add( $"{draws} drawn layers, not {PicassoFxCaps.RemoteDrawLayers}" );
		var others = 0;
		while ( caps.TakeLayer( PicassoFxLayer.KindSprite ) ) others++;
		if ( lights + draws + others != PicassoFxCaps.RemoteLayers ) failures.Add( "layers past the total" );
		if ( !caps.TakeHeat() || !caps.TakeHeat() || caps.TakeHeat() ) failures.Add( "heat layers aren't 2" );

	}

	static void Values( List<string> failures )
	{
		if ( PicassoFxCaps.CleanScale( 100f ) != PicassoFxCaps.MostScale ) failures.Add( "scale 100 isn't held to 2.5" );
		if ( PicassoFxCaps.CleanScale( 0.01f ) != PicassoFxCaps.LeastScale ) failures.Add( "scale 0.01 isn't held to 0.25" );
		if ( PicassoFxCaps.CleanScale( float.NaN ) != 1f || PicassoFxCaps.CleanScale( float.PositiveInfinity ) != 1f ) failures.Add( "a scale that isn't a number isn't 1" );

		var layer = new PicassoFxLayer( PicassoFxLayer.KindDraw );
		layer.SetTurn( new Vector3( float.PositiveInfinity, float.NaN, 5f ) );
		if ( !PicassoFxCaps.Finite( layer.Turn ) ) failures.Add( "an infinite rotation reached the layer" );
		layer.SetOffset( new Vector3( float.NegativeInfinity, 0f, 0f ) );
		if ( !PicassoFxCaps.Finite( layer.Offset ) ) failures.Add( "an infinite offset reached the layer" );
		var c = PicassoFxLayer.CleanColour( new Color( float.PositiveInfinity, 0.5f, float.NaN, 1f ) );
		if ( !float.IsFinite( c.r ) || !float.IsFinite( c.b ) ) failures.Add( "an infinite colour reached the layer" );

		var sprites = new PicassoFxLayer( PicassoFxLayer.KindSprite );
		sprites.Amount = 0f;
		sprites.Swarm.EmitAt( new Vector3( float.PositiveInfinity, 0f, 0f ), 10 );
		sprites.Swarm.Step( sprites, 0.1f, Vector3.Zero, Rotation.Identity, 1f, null, true, false );
		if ( sprites.Swarm.Count != 0 ) failures.Add( "EmitAt at infinity made sprites" );
	}

	static void Reach( List<string> failures )
	{
		var tracers = new PicassoFxTracers();
		tracers.Anchor = new Vector3( 1000f, 0f, 0f );
		tracers.Muzzle = new Vector3( 1000f, 0f, 60f );
		tracers.Add( new Vector3( 1000f, 0f, 60f ), new Vector3( 5000f, 0f, 60f ), Color.White, 1f );
		if ( tracers.Count != 1 ) failures.Add( "a shot from the muzzle wasn't drawn" );
		tracers.Add( new Vector3( 1000f, 0f, 60f ), new Vector3( float.PositiveInfinity, 0f, 0f ), Color.White, 1f );
		tracers.Add( new Vector3( -9000f, 0f, 0f ), new Vector3( 1000f, 0f, 0f ), Color.White, 1f );
		tracers.Add( new Vector3( 1000f, 0f, 60f ), new Vector3( 1000f + 20000f, 0f, 0f ), Color.White, 1f );
		if ( tracers.Count != 1 ) failures.Add( "a tracer at infinity, starting far from the body, or ending across the map was drawn" );

		var library = new PicassoFxLibrary();
		var compiler = new PicassoFxCompiler( library );
		var program = compiler.Compile( "var sparks = Sprite();\nsparks.Amount = 0;\nsparks.EmitAt( new Vector3( 30000, 0, 0 ), 10 );\nsparks.EmitAt( new Vector3( 100, 0, 0 ), 5 );\n" );
		if ( !program.IsGood ) failures.Add( "EmitAt script doesn't compile" );
		else
		{
			var machine = new PicassoFxMachine( library, program, new PicassoFxEffect() );
			if ( !machine.Build( 30000 ) ) failures.Add( "EmitAt script faults: " + machine.Fault );
			else
			{
				var layer = machine.Effect.Layers[0];
				layer.Swarm.Step( layer, 0.01f, Vector3.Zero, Rotation.Identity, 1f, null, true, false );
				if ( layer.Swarm.Count != 5 ) failures.Add( $"EmitAt across the map made sprites ({layer.Swarm.Count} out, 5 expected)" );
			}
		}
	}

	// The host's one effects level scales every count cap, never past twice it; flashing and reach don't move
	static void Scaling( List<string> failures )
	{
		var caps = new PicassoFxCaps();
		if ( PicassoAdminBudget.FactorOf( PicassoAdminBudget.Low, 0 ) != 0.5f || PicassoAdminBudget.FactorOf( PicassoAdminBudget.Normal, 0 ) != 1f || PicassoAdminBudget.FactorOf( PicassoAdminBudget.High, 0 ) != 2f ) failures.Add( "levels aren't 0.5, 1, 2" );
		if ( PicassoAdminBudget.FactorOf( PicassoAdminBudget.Custom, 600 ) != 1.5f ) failures.Add( "custom 600 sprites isn't 1.5" );
		if ( PicassoAdminBudget.FactorOf( PicassoAdminBudget.Custom, 100000 ) != PicassoFxCaps.MostFactor ) failures.Add( "a huge custom level passed the most" );

		caps.Use( PicassoAdminBudget.FactorOf( PicassoAdminBudget.Low, 0 ) );
		caps.Reset();
		if ( caps.Scaled( PicassoFxCaps.TracesPerFrame ) != PicassoFxCaps.TracesPerFrame / 2 || caps.Instructions != PicassoFxCaps.RemoteFrame / 2 || caps.PlayerShare != PicassoFxCaps.PlayerFrame / 2 ) failures.Add( "Low didn't halve the caps" );
		var lights = 0;
		while ( caps.TakeLayer( PicassoFxLayer.KindLight ) ) lights++;
		if ( lights != PicassoFxCaps.RemoteLights / 2 ) failures.Add( $"Low gave {lights} lights" );

		caps.Use( 1000f );
		caps.Reset();
		if ( caps.Factor != PicassoFxCaps.MostFactor || caps.Instructions != PicassoFxCaps.RemoteFrame * 2 || caps.Scaled( PicassoFxCaps.DecalsInWorld ) != PicassoFxCaps.DecalsInWorld * 2 ) failures.Add( "a factor of 1000 passed twice the caps" );
		if ( caps.Give( 1000000 ) != PicassoFxCaps.RunFrame * 2 ) failures.Add( "a run's share passed twice its cap" );
		caps.Use( float.NaN );
		if ( caps.Factor != 1f ) failures.Add( "a factor that isn't a number isn't 1" );
		caps.Use( 0f );
		if ( caps.Scaled( 1 ) < 1 ) failures.Add( "a scaled cap fell under 1" );
		if ( caps.Heat != PicassoFxCaps.HeatLayers ) failures.Add( "heat layers scaled" );
	}

	static void Visibility( List<string> failures )
	{
		var effect = new PicassoFxEffect();
		effect.T = 10f;
		var changes = 0;
		for ( int i = 0; i < 20; i++ )
		{
			var was = effect.Hidden;
			effect.Toggle();
			if ( effect.Hidden != was ) changes++;
		}
		if ( changes != PicassoFxCaps.VisibilityChangesPerSecond ) failures.Add( $"{changes} visibility changes at one moment, not 3" );
		effect.T = 11.01f;
		var was2 = effect.Hidden;
		effect.Toggle();
		if ( effect.Hidden == was2 ) failures.Add( "a toggle a second later was refused" );
	}
}
