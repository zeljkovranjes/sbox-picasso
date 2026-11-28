/// <summary>
/// Engine-free checks of the effect-code additions: curves and gradients read right; the forces' maths (swirl keeps
/// its radius, attraction pulls, drag slows); every new name compiles, builds and reads back; older effects keep
/// every addition off (so they run the old way); the model list refuses unknown paths; decals keep their caps;
/// sub-emitters stop at their depth and the frame's budget; collision bounces off a plane and keeps its trace
/// budgets; texts complete inside their quotes; and the machine's text and list caps. <see cref="Run"/> returns the failures.
/// </summary>
public static class PicassoFxExtrasTests
{
	public static List<string> Run()
	{
		var failures = new List<string>();
		Curves( failures );
		Forces( failures );
		Names( failures );
		OldEffects( failures );
		Models( failures );
		Decals( failures );
		SubEmitters( failures );
		Collision( failures );
		Completion( failures );
		MachineCaps( failures );
		return failures;
	}

	static bool Near( float a, float b ) => MathF.Abs( a - b ) < 0.001f;

	static void Curves( List<string> failures )
	{
		var c = new PicassoFxCurve();
		c.Add( 0f, 0f );
		c.Add( 1f, 10f );
		c.Add( 0.5f, 2f );
		if ( !Near( c.At( 0.25f ), 1f ) || !Near( c.At( 0.75f ), 6f ) ) failures.Add( "curve: linear steps read wrong" );
		if ( !Near( c.At( -1f ), 0f ) || !Near( c.At( 2f ), 10f ) || !Near( c.At( float.NaN ), 0f ) ) failures.Add( "curve: outside 0..1 isn't held to the end keys" );
		c.Ease = PicassoFxEase.In;
		if ( !Near( c.At( 0.25f ), 0.5f ) ) failures.Add( "curve: Ease.In reads wrong" );
		c.Ease = PicassoFxEase.Step;
		if ( !Near( c.At( 0.9f ), 2f ) ) failures.Add( "curve: Ease.Step doesn't hold the key" );
		for ( int i = 0; i < 20; i++ ) c.Add( 0.5f, 1f );
		if ( c.Count != PicassoFxCurve.MostKeys ) failures.Add( "curve: more than its most keys" );

		var g = new PicassoFxGradient();
		g.Add( 0f, 1f, 0f, 0f, 1f );
		g.Add( 1f, 0f, 0f, 1f, 0f );
		g.At( 0.5f );
		if ( !Near( g.R, 0.5f ) || !Near( g.B, 0.5f ) || !Near( g.A, 0.5f ) ) failures.Add( "gradient: halfway reads wrong" );
		g.Add( 0.5f, 2f, 2f, 2f, 2f );
		g.At( 0.5f );
		if ( !Near( g.R, 1f ) || !Near( g.G, 1f ) ) failures.Add( "gradient: a stop's channels aren't held to 0..1" );

		var library = new PicassoFxLibrary();
		var m = Machine( failures, library, "var g = Gradient( Color.Red, Color.Blue );\nvar k = Curve.Keys( 0, 0, 1, 4 );\nvar c = g.At( 0.5 );\nif ( Math.Abs( c.R - 0.5 ) > 0.01 || Math.Abs( k.At( 0.25 ) - 1 ) > 0.01 ) Print( \"wrong\" );\nvar p = Gradient( 0, Color.White, 0.2, Color.Yellow, 1, Color.Red );\nif ( p.Count != 3 ) Print( \"count\" );\n", "curve script" );
		if ( m is not null && m.Printed.Count > 0 ) failures.Add( "curve script: " + m.Printed[0] );
		var odd = new PicassoFxCompiler( library ).Compile( "var g = Gradient( 0, Color.White, 1 );\n" );
		if ( odd.IsGood && new PicassoFxMachine( library, odd, new PicassoFxEffect() ).Build( 30000 ) ) failures.Add( "gradient: an odd place list built" );
	}

	static void Forces( List<string> failures )
	{
		var f = new PicassoFxForces();
		f.SwirlRate = MathF.PI / 2f;
		f.Begin( 1f );
		f.Step( 10f, 0f, 0f, 0f, 0f, 0f, 0f, 1f );
		if ( !Near( f.PX, 0f ) || !Near( f.PY, 10f ) || !Near( f.PZ, 0f ) ) failures.Add( $"forces: a quarter turn of swirl went to {f.PX}, {f.PY}, {f.PZ}" );

		f = new PicassoFxForces();
		f.Attracts = true;
		f.AttractX = 100f;
		f.AttractStrength = 50f;
		f.Begin( 0.1f );
		f.Step( 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0.1f );
		if ( !Near( f.VX, 5f ) || !Near( f.VY, 0f ) ) failures.Add( $"forces: attraction gave {f.VX}, {f.VY}" );
		f.AttractStrength = -50f;
		f.Step( 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0.1f );
		if ( !(f.VX < 0f) ) failures.Add( "forces: repelling didn't push away" );
		f.Step( 100f, 0f, 0f, 0f, 0f, 0f, 0f, 0.1f );
		if ( !float.IsFinite( f.VX ) ) failures.Add( "forces: attraction at the point isn't finite" );

		f = new PicassoFxForces();
		f.Drag = 2f;
		f.WindZ = 10f;
		f.Begin( 0.5f );
		f.Step( 0f, 0f, 0f, 100f, 0f, 0f, 0f, 0.5f );
		if ( !Near( f.VX, 100f * MathF.Exp( -1f ) ) || !(f.VZ > 0f) ) failures.Add( "forces: drag or wind wrong" );

		f = new PicassoFxForces();
		f.Turbulence = 100f;
		f.Begin( 0.1f );
		f.Step( 5f, 7f, 9f, 0f, 0f, 0f, 0.3f, 0.1f );
		var length = MathF.Sqrt( f.VX * f.VX + f.VY * f.VY + f.VZ * f.VZ );
		if ( !(length > 0f) || length > 100f * 0.1f * 2f * 1.75f ) failures.Add( "forces: turbulence out of its bounds" );
	}

	const string Everything = "var sparks = Sprite();\nsparks.Collide = true;\nsparks.Bounce = 0.5;\nsparks.Friction = 0.3;\nsparks.StickOnHit = false;\nsparks.DieOnHit = false;\nsparks.DecalOnHit = Decal.Scorch;\nsparks.DecalSize = 8;\nsparks.DecalSeconds = 4;\nsparks.ColorOverLife = Gradient( Color.White, Color.Red );\nsparks.SizeOverLife = Curve( 1, 0 );\nsparks.AlphaOverLife = Curve( 1, 0.5, 0 );\nsparks.SpeedOverLife = Curve( 1, 0.2 );\nsparks.Swirl = 90;\nsparks.SwirlAxis = Vector3.Forward;\nsparks.AttractTo( Joint.LeftHand, 100 );\nsparks.RepelFrom( new Vector3( 0, 0, 10 ), 50 );\nsparks.Turbulence = 40;\nsparks.TurbulenceScale = 30;\nsparks.Wind = new Vector3( 0, 10, 0 );\nsparks.Drag = 1;\nsparks.Model = \"coin\";\nsparks.Tumble = 200;\nvar burst = Sprite();\nburst.Amount = 0;\nburst.InheritVelocity = 0.5;\nburst.InheritColor = true;\nsparks.SubEmit( burst, On.Die, 10 );\nsparks.OnHit = p => burst.EmitAt( p.Position, 2 );\nsparks.OnSpawn = p => { var v = p.Velocity + p.Normal; var d = p.Depth; };\nsparks.OnDie = p => burst.EmitAt( p.Position, 3 );\nvar look = sparks.ColorOverLife.At( 0.5 );\nvar e = sparks.SizeOverLife;\ne.Ease = Ease.InOut;\nvar fast = Player.Speed + Player.Health + Player.MaxHealth + Player.Voice + Player.Velocity.Length + Player.LookDirection.Z;\nvar flags = Player.OnGround && !Player.Crouching || Player.Sprinting || Player.InWater || Player.IsLocal;\nvoid OnShoot( Shot shot )\n{\n\tDecal( Decal.Frost, shot.To, 8, Vector3.Up, Color.Cyan, 3 );\n\tDecal( \"paint\", shot.To, 4 );\n}\n";

	static void Names( List<string> failures )
	{
		var library = new PicassoFxLibrary();
		var m = Machine( failures, library, Everything, "every name" );
		if ( m is null ) return;
		var layer = m.Effect.Layers[0];
		var x = layer.Extras;
		if ( !x.Collide || !Near( x.Bounce, 0.5f ) || x.DecalOnHit != PicassoFxDecalKinds.Scorch || x.ColorOverLife is null || x.SpeedOverLife is null ) failures.Add( "every name: collision or curves not set" );
		if ( x.ModelId != 0 || x.SubCount != 1 || x.OnDie < 0 || x.OnHit < 0 || x.OnSpawn < 0 ) failures.Add( "every name: model or sub-emitters not set" );
		if ( x.AttractKind != PicassoFxLayerExtras.AttractPoint || !(x.AttractStrength < 0f) ) failures.Add( "every name: RepelFrom after AttractTo didn't take over" );
		if ( !m.Effect.Layers[1].Extras.InheritColor || !Near( m.Effect.Layers[1].Extras.InheritVelocity, 0.5f ) ) failures.Add( "every name: inherit not set" );
		if ( x.SizeOverLife.Ease != PicassoFxEase.InOut ) failures.Add( "every name: Ease not set" );

		// Held to ranges, and the wrong kinds fault
		var held = Machine( failures, library, "var s = Sprite();\ns.Bounce = 9;\ns.Drag = -3;\ns.Swirl = 1e9;\n", "ranges" );
		if ( held is not null && (!Near( held.Effect.Layers[0].Extras.Bounce, 1f ) || held.Effect.Layers[0].Extras.Drag != 0f || held.Effect.Layers[0].Extras.Swirl != PicassoFxLayerExtras.MaxSwirl) ) failures.Add( "ranges: fields not held" );
		Faults( failures, library, "var l = Light();\nl.Collide = true;\n", "a light colliding" );
		Faults( failures, library, "var s = Sprite();\ns.ColorOverLife = Curve( 1, 0 );\n", "a curve as a gradient" );
		Faults( failures, library, "var s = Sprite();\ns.SubEmit( s, On.Die, 3 );\n", "sub-emitting itself" );
		Faults( failures, library, "var s = Sprite();\nvar t = Sprite();\ns.SubEmit( t, Ease.In, 3 );\n", "a wrong moment" );
	}

	// Every preset and starting example keeps every addition off, so it runs exactly the old way
	static void OldEffects( List<string> failures )
	{
		var library = new PicassoFxLibrary();
		var compiler = new PicassoFxCompiler( library );
		var sources = new List<string>();
		foreach ( var preset in new PicassoEffectPresets().All ) sources.Add( preset.Source );
		foreach ( var example in new PicassoEffectExamples().Sources ) sources.Add( example );
		var checkedCount = 0;
		foreach ( var source in sources )
		{
			if ( source.Contains( "Collide" ) || source.Contains( "OverLife" ) || source.Contains( "Swirl" ) || source.Contains( ".Model" ) || source.Contains( "SubEmit" )
				|| source.Contains( "AttractTo" ) || source.Contains( "RepelFrom" ) || source.Contains( "Turbulence" ) || source.Contains( ".Wind" ) || source.Contains( ".Drag" )
				|| source.Contains( "OnDie" ) || source.Contains( "OnSpawn" ) || source.Contains( ".OnHit" ) || source.Contains( "Inherit" ) ) continue;
			var program = compiler.Compile( source );
			if ( !program.IsGood ) continue;
			var m = new PicassoFxMachine( library, program, new PicassoFxEffect() );
			if ( !m.Build( 30000 ) ) continue;
			checkedCount++;
			foreach ( var layer in m.Effect.Layers )
			{
				var x = layer.Extras;
				if ( x.Moves || x.ModelId >= 0 || x.SubCount > 0 || x.OnDie >= 0 || x.OnHit >= 0 || x.OnSpawn >= 0 || x.ColorOverLife is not null || x.SizeOverLife is not null || x.AlphaOverLife is not null || x.DecalOnHit >= 0 )
					failures.Add( "old effect: an addition is on in " + source.Substring( 0, Math.Min( 40, source.Length ) ) );
			}
		}
		if ( checkedCount < 10 ) failures.Add( $"old effects: only {checkedCount} checked" );

		// A plain swarm's look is the old look: nothing tints or bends it
		var plain = new PicassoFxLayer( PicassoFxLayer.KindSprite );
		plain.Colour = new Color( 0.2f, 0.4f, 0.6f, 1f );
		plain.Amount = 60f;
		for ( int i = 0; i < 10; i++ ) plain.Swarm.Step( plain, 0.05f, Vector3.Zero, Rotation.Identity, 1f, null, true, false );
		var s = plain.Swarm;
		for ( int i = 0; i < s.Count; i++ )
		{
			if ( !Near( s.OutR[i], 0.2f ) || !Near( s.OutB[i], 0.6f ) ) failures.Add( "old swarm: colour changed" );
			if ( s.Extras.Depth[i] != 0 || s.Extras.Tinted[i] ) failures.Add( "old swarm: a sprite has a generation or tint" );
		}
		if ( s.Count == 0 ) failures.Add( "old swarm: made nothing" );
	}

	static void Models( List<string> failures )
	{
		if ( PicassoFxModels.Find( "models/evil/thing.vmdl" ) != -1 || PicassoFxModels.Find( "https://x.y/z.vmdl" ) != -1 || PicassoFxModels.Find( "" ) != -1 || PicassoFxModels.Find( null ) != -1 )
			failures.Add( "models: an unknown path was found" );
		if ( PicassoFxModels.Find( "Coin" ) != 0 || PicassoFxModels.Find( "models/citizen_props/coin01.vmdl" ) != 0 || PicassoFxModels.Find( "soda can" ) < 0 )
			failures.Add( "models: a listed model wasn't found" );
		if ( PicassoFxModels.Names().Count != PicassoFxModels.Paths().Count ) failures.Add( "models: names and paths differ in count" );

		var library = new PicassoFxLibrary();
		var m = Machine( failures, library, "var s = Sprite();\ns.Model = \"models/workshop/evil.vmdl\";\nvar u = Sprite();\nu.Model = \"coyn\";\n", "unknown model" );
		if ( m is null ) return;
		if ( m.Effect.Layers[0].Extras.ModelId != -1 ) failures.Add( "models: an unknown path was taken" );
		if ( m.Printed.Count < 2 || !m.Printed[0].Contains( "drawn as sprites" ) ) failures.Add( "models: no message for an unknown model" );
		else if ( !m.Printed[1].Contains( "Did you mean" ) ) failures.Add( "models: no did-you-mean: " + m.Printed[1] );
	}

	static void Decals( List<string> failures )
	{
		var book = new PicassoFxDecalBook();
		var now = 0f;
		var made = 0;
		for ( int i = 0; i < 40; i++ )
		{
			if ( book.Admit( "a", 9f, now ) ) made++;
			now += 0.001f;
		}
		if ( made != (int)PicassoFxCaps.DecalBurst ) failures.Add( $"decals: a burst made {made}, not {PicassoFxCaps.DecalBurst}" );
		for ( int i = 0; i < 200; i++ )
		{
			now += 0.3f;
			book.Admit( "a", 9f, now );
			book.Step( now );
			if ( book.CountOf( "a" ) > PicassoFxCaps.DecalsPerPlayer ) failures.Add( "decals: a player went over their cap" );
		}
		for ( int p = 0; p < 12; p++ )
		{
			for ( int i = 0; i < 6; i++ ) book.Admit( "p" + p, 9f, now );
			now += 0.01f;
		}
		if ( book.AliveCount > PicassoFxCaps.DecalsInWorld ) failures.Add( "decals: the world went over its cap" );
		book.Step( now + PicassoFxCaps.DecalMostSeconds + 1f );
		if ( book.AliveCount != 0 ) failures.Add( "decals: some lived past the most seconds" );
		if ( PicassoFxDecalKinds.Find( "textures/evil.png" ) != -1 || PicassoFxDecalKinds.Find( "Paint splat" ) != PicassoFxDecalKinds.Paint ) failures.Add( "decals: kinds aren't allow-listed" );

		// Through a script: the world sees only built-in kinds, finite places within reach, sizes held
		var library = new PicassoFxLibrary();
		var program = new PicassoFxCompiler( library ).Compile( "void OnUpdate( float dt )\n{\n\tDecal( Decal.Crack, new Vector3( 10, 0, 0 ), 500 );\n\tDecal( \"materials/evil.vmat\", Vector3.Zero, 4 );\n\tDecal( Decal.Scorch, new Vector3( 5000, 0, 0 ), 4 );\n}\n" );
		var m = new PicassoFxMachine( library, program, new PicassoFxEffect() );
		var world = new PicassoFxTestWorld();
		m.Extras.World = world;
		if ( !m.Build( 30000 ) ) failures.Add( "decals script: " + m.Fault );
		m.ArgumentNumber( 0, 0.016 );
		if ( !m.Call( m.FunctionOf( "OnUpdate" ), 1, 2000 ) ) failures.Add( "decals script faulted: " + m.Fault );
		if ( world.Decals != 1 || world.LastSize > PicassoFxCaps.DecalMostSize ) failures.Add( $"decals script: {world.Decals} made, size {world.LastSize}" );
	}

	static void SubEmitters( List<string> failures )
	{
		var library = new PicassoFxLibrary();
		// A chain: a, its children b, their children c, their children d (one too deep), plus a function child
		var m = Machine( failures, library, "var a = Sprite();\na.Amount = 0;\na.Lifetime = 0.1;\na.Speed = 0;\nvar b = Sprite();\nb.Amount = 0;\nb.Lifetime = 0.1;\nvar c = Sprite();\nc.Amount = 0;\nc.Lifetime = 0.1;\nvar d = Sprite();\nd.Amount = 0;\na.SubEmit( b, On.Die, 60 );\nb.SubEmit( c, On.Die, 60 );\nc.SubEmit( d, On.Die, 60 );\n", "chain" );
		if ( m is null ) return;
		var layers = m.Effect.Layers;
		var budget = new PicassoFxSpawnBudget();
		foreach ( var layer in layers ) layer.Swarm.Extras.Budget = budget;
		layers[0].Swarm.Emit( 64 );
		var most = 0;
		for ( int frame = 0; frame < 30; frame++ )
		{
			budget.Refill();
			var before = budget.Left;
			foreach ( var layer in layers ) layer.Swarm.Step( layer, 0.05f, Vector3.Zero, Rotation.Identity, 1f, null, true, false );
			most = Math.Max( most, before - budget.Left );
			foreach ( var layer in layers ) if ( layer.Swarm.Count > PicassoFxSwarm.Most ) failures.Add( "chain: a layer went over its 64" );
		}
		if ( most > PicassoFxCaps.ChildrenPerFrame ) failures.Add( $"chain: {most} children in a frame" );
		if ( layers[2].Swarm.Extras.ChildrenRefused == 0 && layers[1].Swarm.Extras.ChildrenRefused == 0 && layers[3].Swarm.Extras.ChildrenRefused == 0 ) failures.Add( "chain: the budget never refused anything" );
		for ( int frame = 0; frame < 10; frame++ ) foreach ( var layer in layers ) layer.Swarm.Step( layer, 0.05f, Vector3.Zero, Rotation.Identity, 1f, null, true, false );
		if ( layers[3].Swarm.Count != 0 ) failures.Add( "chain: a third generation was made" );
		if ( layers[3].Swarm.Extras.ChildrenRefused == 0 ) failures.Add( "chain: the third generation wasn't counted as refused" );

		// EmitAt inside a moment's function is held to the depth too
		var e = new PicassoFxSwarmExtras();
		e.CallDepth = PicassoFxCaps.SubEmitDepth + 1;
		if ( e.Allow( 10 ) != 0 ) failures.Add( "sub-emit: a function past the depth made sprites" );
		e.CallDepth = 1;
		e.Budget = new PicassoFxSpawnBudget();
		e.Budget.Left = 5;
		if ( e.Allow( 10 ) != 5 ) failures.Add( "sub-emit: a function went past the budget" );
		e.CallDepth = 0;
		if ( e.Allow( 10 ) != 10 ) failures.Add( "sub-emit: a plain Emit was held back" );
	}

	static void Collision( List<string> failures )
	{
		var world = new PicassoFxTestWorld();
		world.NewFrame( PicassoFxCaps.TracesPerFrame, PicassoFxCaps.TracesPerPlayer );
		var layer = new PicassoFxLayer( PicassoFxLayer.KindSprite );
		layer.Extras.Collide = true;
		layer.Extras.SetBounce( 0.5f );
		layer.Extras.SetFriction( 0f );
		layer.Gravity = 386f;
		layer.Speed = 0f;
		layer.Spread = 0f;
		layer.Lifetime = 5f;
		layer.Amount = 0f;
		layer.Swarm.Extras.World = world;
		layer.Swarm.EmitAt( new Vector3( 0f, 0f, 40f ), 64 );
		var lowest = 100f;
		for ( int frame = 0; frame < 240; frame++ )
		{
			world.NewFrame( PicassoFxCaps.TracesPerFrame, PicassoFxCaps.TracesPerPlayer );
			world.ForOwner( "" );
			var before = world.TracesMade;
			layer.Swarm.Step( layer, 1f / 60f, Vector3.Zero, Rotation.Identity, 1f, null, true, false );
			if ( world.TracesMade - before > PicassoFxCaps.TracesPerLayer ) failures.Add( "collision: a layer traced more than its 4 a frame" );
			for ( int i = 0; i < layer.Swarm.Count; i++ ) lowest = MathF.Min( lowest, layer.Swarm.Pz[i] );
		}
		if ( lowest < -2f ) failures.Add( $"collision: sprites fell through the floor to {lowest}" );
		if ( layer.Swarm.Extras.Hits == 0 ) failures.Add( "collision: nothing hit the floor" );

		// One player's traces are held to their share, everyone's to the frame's
		world.NewFrame( PicassoFxCaps.TracesPerFrame, PicassoFxCaps.TracesPerPlayer );
		world.ForOwner( "x" );
		var made = 0;
		for ( int i = 0; i < 100; i++ ) if ( world.OwnerTracesLeft > 0 && world.Trace( 0, 0, 10, 0, 0, -10 ) ) made++;
		if ( made != PicassoFxCaps.TracesPerPlayer ) failures.Add( $"collision: one player made {made} traces a frame" );
		for ( int p = 0; p < 10; p++ )
		{
			world.ForOwner( "p" + p );
			for ( int i = 0; i < 100; i++ ) world.Trace( 0, 0, 10, 0, 0, -10 );
		}
		if ( world.TracesLeft < 0 ) failures.Add( "collision: the frame's traces went below 0" );
	}

	static void Completion( List<string> failures )
	{
		var library = new PicassoFxLibrary();
		var docs = new PicassoFxDocs( library );
		var completer = new PicassoFxCompleter( library, docs );
		var outline = new PicassoFxOutline();
		var text = "var s = Sprite();\ns.Model = \"co";
		var found = completer.At( text, text.Length, outline, false );
		if ( !Has( found, "coin" ) ) failures.Add( "completion: no coin inside layer.Model's quotes" );
		var coin = new PicassoFxCompletion();
		foreach ( var item in found ) if ( item.Label == "coin" ) coin = item;
		var edit = completer.Accept( text + "\";", text.Length, coin, "\t" );
		var after = (text + "\";").Substring( 0, edit.Start ) + edit.Text + (text + "\";").Substring( edit.End );
		if ( !after.EndsWith( "s.Model = \"coin\";" ) ) failures.Add( "completion: accepting a model gave " + after );

		text = "void OnShoot( Shot shot )\n{\n\tDecal( \"s";
		found = completer.At( text, text.Length, outline, false );
		if ( !Has( found, "scorch" ) || !Has( found, "splat" ) ) failures.Add( "completion: no decal kinds in Decal's first argument" );
		text = "var s = Sprite();\ns.DecalOnHit = \"";
		if ( !Has( completer.At( text, text.Length, outline, true ), "frost" ) ) failures.Add( "completion: no decal kinds for DecalOnHit" );
		text = "var s = Sprite();\ns.Shader = \"f";
		if ( !Has( completer.At( text, text.Length, outline, false ), "Fire" ) ) failures.Add( "completion: no shaders" );
		text = "Print( \"co";
		if ( completer.At( text, text.Length, outline, false ).Count != 0 ) failures.Add( "completion: a free text offered values" );
		if ( docs.Values.Nearest( "models", "coyn" ) != "coin" ) failures.Add( "completion: no did-you-mean for coyn" );
		if ( docs.Values.Nearest( "models", "zzzzzzzz" ) is not null ) failures.Add( "completion: a did-you-mean for nonsense" );
	}

	static void MachineCaps( List<string> failures )
	{
		var library = new PicassoFxLibrary();
		var compiler = new PicassoFxCompiler( library );
		var doubling = new PicassoFxMachine( library, compiler.Compile( "var s = \"x\";\nfor ( var i = 0; i < 40; i++ ) s = s + s;\n" ), new PicassoFxEffect() );
		if ( doubling.Build( 30000 ) || doubling.Fault is null || !doubling.Fault.Contains( "at most 256" ) ) failures.Add( "machine: text doubling didn't stop at 256: " + doubling.Fault );

		var big = Machine( failures, library, "var n = 1e308 * 10;\nvar v = new Vector3( 1e30, 0, 0 ) * 1e30 * 1e300;\nif ( n != 0 || v.X != 0 ) Print( \"infinite\" );\n", "infinite" );
		if ( big is not null && big.Printed.Count > 0 ) failures.Add( "machine: infinity got through" );

		var lists = new PicassoFxMachine( library, compiler.Compile( "for ( var i = 0; i < 6; i++ ) { var l = List.Create( 1000, 0 ); }\n" ), new PicassoFxEffect() );
		if ( lists.Build( 30000 ) || lists.Fault is null || !lists.Fault.Contains( "4096" ) ) failures.Add( "machine: lists went past 4,096: " + lists.Fault );
	}

	static bool Has( List<PicassoFxCompletion> found, string label )
	{
		foreach ( var item in found ) if ( item.Label == label ) return true;
		return false;
	}

	static void Faults( List<string> failures, PicassoFxLibrary library, string source, string what )
	{
		var program = new PicassoFxCompiler( library ).Compile( source );
		if ( !program.IsGood ) return;
		var m = new PicassoFxMachine( library, program, new PicassoFxEffect() );
		if ( m.Build( 30000 ) ) failures.Add( what + ": built without a fault" );
	}

	static PicassoFxMachine Machine( List<string> failures, PicassoFxLibrary library, string source, string what )
	{
		var program = new PicassoFxCompiler( library ).Compile( source );
		if ( !program.IsGood )
		{
			failures.Add( $"{what}: doesn't compile: {program.Errors[0]}" );
			return null;
		}
		var m = new PicassoFxMachine( library, program, new PicassoFxEffect() );
		if ( m.Build( 30000 ) ) return m;
		failures.Add( $"{what}: faults at line {m.FaultLine}: {m.Fault}" );
		return null;
	}
}

/// <summary>A world for the tests: a floor at z = 0 everywhere, and decals counted.</summary>
public sealed class PicassoFxTestWorld : PicassoFxWorld
{
	public int Decals { get; set; }
	public float LastSize { get; set; }

	public override bool Cast( float fromX, float fromY, float fromZ, float toX, float toY, float toZ )
	{
		if ( fromZ < 0f || toZ > 0f ) return false;
		var t = fromZ / (fromZ - toZ);
		HitX = fromX + (toX - fromX) * t;
		HitY = fromY + (toY - fromY) * t;
		HitZ = 0f;
		NormalX = 0f;
		NormalY = 0f;
		NormalZ = 1f;
		return true;
	}

	public override bool Decal( string owner, int kind, Vector3 at, Vector3 normal, float size, Color tint, float seconds )
	{
		Decals++;
		LastSize = size;
		return true;
	}
}
