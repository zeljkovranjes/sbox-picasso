/// <summary>
/// Engine-free checks of the effects language's upgrade from the old Lua-like syntax, its dedupe and fingerprint:
/// each of the five examples the library used to start with (kept here as they were written) is recognised as old,
/// upgrades line for line to a script that is no longer old, compiles and builds. <see cref="Run"/> returns the
/// failures (none when all pass).
/// </summary>
public static class PicassoFxMigrationTests
{
	public static List<string> Run()
	{
		var failures = new List<string>();
		var library = new PicassoFxLibrary();
		var compiler = new PicassoFxCompiler( library );
		var migration = new PicassoFxMigration();
		var sources = OldExamples();
		for ( int i = 0; i < sources.Count; i++ )
		{
			var old = sources[i];
			if ( !PicassoFxMigration.IsOld( old ) ) failures.Add( $"Example {i}: not seen as old" );
			var upgraded = migration.Upgrade( old );
			if ( upgraded is null )
			{
				failures.Add( $"Example {i}: didn't upgrade: {migration.Error}" );
				continue;
			}

			if ( upgraded.Split( '\n' ).Length != old.Split( '\n' ).Length ) failures.Add( $"Example {i}: lines moved" );
			if ( PicassoFxMigration.IsOld( upgraded ) ) failures.Add( $"Example {i}: still seen as old after upgrading" );

			var program = compiler.Compile( upgraded );
			if ( !program.IsGood )
			{
				failures.Add( $"Example {i}: {program.Errors[0]}" );
				continue;
			}

			var machine = new PicassoFxMachine( library, program, new PicassoFxEffect() );
			if ( !machine.Build( 30000 ) ) failures.Add( $"Example {i}: build fault at line {machine.FaultLine}: {machine.Fault}" );
		}

		var examples = new PicassoEffectExamples();
		for ( int i = 0; i < examples.Sources.Count; i++ )
		{
			var program = compiler.Compile( examples.Sources[i] );
			if ( !program.IsGood ) failures.Add( $"New example {i}: {program.Errors[0]}" );
			if ( PicassoFxMigration.IsOld( examples.Sources[i] ) ) failures.Add( $"New example {i}: seen as old" );
		}

		if ( PicassoFingerprint.Of( "abc" ) != "e71fa2190541574b" ) failures.Add( "Fingerprint of abc isn't FNV-1a 64's" );
		if ( PicassoFingerprint.Of( "  a\n\tb  c " ) != PicassoFingerprint.Of( "a b c" ) ) failures.Add( "Fingerprint isn't blind to spacing" );

		var effects = new PicassoEffectLibrary();
		var first = effects.Add( "One", examples.Sources[0], "a" );
		var again = effects.Add( "Other name", examples.Sources[0].Replace( "\t", "    " ), "b" );
		var fromOld = effects.IndexOfSame( "Halo", sources[0] );
		if ( first != again || effects.Effects.Count != 1 ) failures.Add( "The library added a duplicate" );
		if ( effects.Add( "Old", sources[1], "c" ) != 1 || PicassoFxMigration.IsOld( effects.Effects[1].Source ) ) failures.Add( "The library didn't upgrade an old script" );
		if ( fromOld < 0 && PicassoFingerprint.Normalise( migration.Upgrade( sources[0] ) ) == PicassoFingerprint.Normalise( examples.Sources[0] ) ) failures.Add( "An old copy wasn't found" );

		return failures;
	}

	static List<string> OldExamples() => new List<string>
	{
		"""
		-- A gold ring floating over the head, with sparkles kept round it
		Effect.Name = "Halo"
		Effect.Joint = Joint.Crown

		local ring = Shape()
		ring.Circle( 1, 40 )

		local halo = Draw( ring )
		halo.Facing = Facing.Flat
		halo.Scale = 5
		halo.Width = 0.6
		halo.Color = Color.Parse( "#ffd84a" )

		local sparkles = Sprite()
		sparkles.Formation = ring
		sparkles.Spread = 5
		sparkles.Facing = Facing.Flat
		sparkles.Keep = 12
		sparkles.Size = 1.2
		sparkles.Color = Color.Parse( "#fff2b0" )

		function sparkles.Particle( p )
			p.Alpha = 0.5 + 0.5 * Math.Sin( t * 4 + p.Index )
		end

		function OnUpdate( dt )
			halo.Spin = 20
			sparkles.Spin = 40
		end
		""",
		"""
		-- Embers rising from both hands, and a warm light in each
		Effect.Name = "Ember hands"

		local function embers( joint )
			local e = Sprite()
			e.Joint = joint
			e.ComesFrom = ComesFrom.Sphere
			e.Picture = Picture.Ember
			e.Spread = 1.5
			e.Speed = 4
			e.Gravity = -30
			e.Amount = 25
			e.Size = 1.4
			e.SizeEnd = 0.3
			e.Color = Color.Parse( "#ffb04a" )
			e.ColorEnd = Color.Parse( "#ff3d00" )

			local glow = Light()
			glow.Joint = joint
			glow.Color = Color.Parse( "#ff7a1f" )
			glow.Size = 50
		end

		embers( Joint.LeftHand )
		embers( Joint.RightHand )
		""",
		"""
		-- Wings on the back: one side drawn and filled, mirrored for the other
		Effect.Name = "Wings"
		Effect.Joint = Joint.Chest
		Effect.Offset = Vector3( -6, 0, 2 )

		local wing = Shape()
		local feathers = 6
		wing.Point( 0.1, 0.2 )
		for k = 0, feathers do
			local a = k / feathers * Math.PI * 0.75
			local r = 1 - 0.08 * (k % 2)
			wing.Point( 0.1 + Math.Cos( a - 0.3 ) * r, 0.2 + Math.Sin( a - 0.3 ) * r * 0.8 )
		end
		wing.EndFill()
		wing.Mirror()

		local wings = Draw( wing )
		wings.Facing = Facing.Back
		wings.Scale = 16
		wings.Width = 0.3
		wings.Color = Color( 1, 1, 1, 0.8 )

		function OnUpdate( dt )
			-- A slow beat, faster when moving
			local beat = if moving then 6 else 2
			wings.Rotation = Vector3( 0, 0, Math.Sin( t * beat ) * 6 )
		end
		""",
		"""
		-- A magic circle under the feet: a ring, a seven-pointed star and runes kept round it
		Effect.Name = "Magic circle"
		Effect.Joint = Joint.Ground
		Effect.Offset = Vector3( 0, 0, 0.5 )

		local circle = Shape()
		circle.Circle( 1, 64 )
		circle.Circle( 0.86, 64 )
		circle.Add( Shapes.Star( 7, 0.45 ), 0, 0, 0.84, 0 )

		local lines = Draw( circle )
		lines.Facing = Facing.Flat
		lines.Scale = 26
		lines.Width = 0.35
		lines.Color = Color.Parse( "#7ad8ff" )

		local runes = Sprite()
		runes.Formation = Shapes.Circle
		runes.Facing = Facing.Flat
		runes.Spread = 24
		runes.Keep = 16
		runes.Size = 2
		runes.Color = Color.Parse( "#7ad8ff" )

		local glow = Light()
		glow.Offset = Vector3( 0, 0, 4 )
		glow.Color = Color.Parse( "#7ad8ff" )
		glow.Size = 80
		glow.Amount = 0.6

		function OnUpdate( dt )
			lines.Spin = 15
			runes.Spin = -25
			lines.Off = not grounded
		end
		""",
		"""
		-- Hearts circling the waist, stamped round a ring with Add; a burst of sprites when you land
		Effect.Name = "Heart orbit"
		Effect.Joint = Joint.Hips

		local ring = Shape()
		local count = 6
		for k = 0, count - 1 do
			local a = k / count * Math.PI * 2
			ring.Add( Shapes.Heart, Math.Cos( a ), Math.Sin( a ), 0.22, 0 )
		end

		local hearts = Draw( ring )
		hearts.Facing = Facing.Flat
		hearts.Scale = 16
		hearts.Width = 0.3
		hearts.Color = Color.Parse( "#ff5c8a" )

		local pop = Sprite()
		pop.ComesFrom = ComesFrom.Ring
		pop.Facing = Facing.Flat
		pop.Spread = 14
		pop.Speed = 30
		pop.Amount = 0
		pop.Color = Color.Parse( "#ff9ab8" )

		function OnUpdate( dt )
			hearts.Spin = 45
		end

		function OnLand( fallSpeed )
			pop.Emit( Math.Min( fallSpeed / 10, 40 ) )
		end
		""",
	};
}
