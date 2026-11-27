/// <summary>
/// Engine-free checks of the preset library (<see cref="PicassoEffectPresets"/>): every preset compiles, builds and runs
/// its events and particle code over two seconds of play inside the budgets, has a unique name and script, a category,
/// at most 8 layers, a script in the current syntax that starts with its name line, and the search finds it.
/// <see cref="Run"/> returns the failures. In the editor, where one script entry gets 10M instructions, run
/// <see cref="RunShared"/> and then <see cref="RunRange"/> a preset or two at a time (<see cref="Count"/> of them).
/// </summary>
public static class PicassoEffectPresetsTests
{
	public static List<string> Run()
	{
		var failures = RunShared();
		failures.AddRange( RunRange( 0, Count() ) );
		return failures;
	}

	/// <summary>How many presets there are, for <see cref="RunRange"/>.</summary>
	public static int Count() => new PicassoEffectPresets().All.Count;

	/// <summary>The checks over the whole library: how many, unique names and scripts, categories, the empty search.</summary>
	public static List<string> RunShared()
	{
		var failures = new List<string>();
		var presets = new PicassoEffectPresets();
		var names = new List<string>();
		var prints = new List<string>();
		if ( presets.All.Count < 30 ) failures.Add( $"Only {presets.All.Count} presets" );

		foreach ( var preset in presets.All )
		{
			var name = preset.Name;
			if ( name == "" ) failures.Add( "A preset has no name" );
			if ( names.Contains( name ) ) failures.Add( $"{name}: the name is used twice" );
			names.Add( name );

			var print = PicassoFingerprint.Of( preset.Source );
			if ( prints.Contains( print ) ) failures.Add( $"{name}: the same script as another preset" );
			prints.Add( print );
		}

		if ( presets.Search( "", "" ).Count != presets.All.Count ) failures.Add( "An empty search doesn't find every preset" );
		if ( presets.Categories().Count < 10 ) failures.Add( $"Only {presets.Categories().Count} categories" );
		return failures;
	}

	/// <summary>The checks of presets <paramref name="from"/> to <paramref name="from"/> + <paramref name="count"/> - 1, each on its own.</summary>
	public static List<string> RunRange( int from, int count )
	{
		var failures = new List<string>();
		var library = new PicassoFxLibrary();
		var compiler = new PicassoFxCompiler( library );
		var presets = new PicassoEffectPresets();

		for ( int i = Math.Max( 0, from ); i < Math.Min( presets.All.Count, from + count ); i++ )
		{
			var preset = presets.All[i];
			var name = preset.Name;
			if ( preset.Category == "" ) failures.Add( $"{name}: no category" );
			if ( preset.Summary == "" ) failures.Add( $"{name}: no summary" );
			if ( !preset.Source.StartsWith( "// " + name + ": " ) ) failures.Add( $"{name}: the script doesn't start with its name line" );
			if ( !preset.Source.Contains( "Effect.Name = \"" + name + "\";" ) ) failures.Add( $"{name}: the script doesn't set Effect.Name to its name" );
			if ( PicassoFxMigration.IsOld( preset.Source ) ) failures.Add( $"{name}: the script reads as the old syntax" );
			if ( presets.Search( name, preset.Category ).Count == 0 ) failures.Add( $"{name}: the search doesn't find it" );

			var program = compiler.Compile( preset.Source );
			if ( !program.IsGood )
			{
				failures.Add( $"{name}: doesn't compile: {program.Errors[0]}" );
				continue;
			}

			var effect = new PicassoFxEffect();
			var machine = new PicassoFxMachine( library, program, effect );
			if ( !machine.Build( 30000 ) )
			{
				failures.Add( $"{name}: faults while building at line {machine.FaultLine}: {machine.Fault}" );
				continue;
			}

			if ( effect.Layers.Count > 8 ) failures.Add( $"{name}: {effect.Layers.Count} layers" );

			var most = MostPerFrame( machine, effect );
			if ( machine.Fault is not null ) failures.Add( $"{name}: faults at line {machine.FaultLine}: {machine.Fault}" );
			else if ( most > 2000 ) failures.Add( $"{name}: {most} instructions in a frame, over the budget of 2,000" );
		}

		return failures;
	}

	/// <summary>Each preset's cost: instructions to build, and the most its events take in a frame.</summary>
	public static List<string> Costs()
	{
		var lines = new List<string>();
		var library = new PicassoFxLibrary();
		var compiler = new PicassoFxCompiler( library );
		foreach ( var preset in new PicassoEffectPresets().All )
		{
			var program = compiler.Compile( preset.Source );
			if ( !program.IsGood ) continue;
			var effect = new PicassoFxEffect();
			var machine = new PicassoFxMachine( library, program, effect );
			machine.Build( 30000 );
			var built = machine.Used;
			lines.Add( $"{preset.Category} / {preset.Name}: build {built}, frame {MostPerFrame( machine, effect )}, layers {effect.Layers.Count}" );
		}

		return lines;
	}

	// Runs OnUpdate over frames standing, running, crouching and in the air, and every other event, as the game would;
	// the most instructions one frame took, or stops at the first fault (left in machine.Fault)
	static int MostPerFrame( PicassoFxMachine machine, PicassoFxEffect effect )
	{
		var most = 0;
		var update = machine.FunctionOf( "OnUpdate" );
		for ( var frame = 0; frame < 120; frame++ )
		{
			effect.T = frame * 0.05f;
			effect.Dt = 0.016f;
			effect.Moving = frame >= 30;
			effect.Speed = frame >= 30 ? 320f : 0f;
			effect.Crouching = frame >= 60 && frame < 90;
			effect.Grounded = frame < 90 || frame >= 110;
			var used = 0;
			if ( frame == 30 ) used += Event( machine, "OnStartMoving", 0 );
			if ( frame == 60 ) used += Event( machine, "OnCrouch", 0 );
			if ( frame == 90 ) used += Event( machine, "OnUncrouch", 0 );
			if ( frame == 90 ) used += Event( machine, "OnJump", 0 );
			if ( frame == 110 ) used += Event( machine, "OnLand", 1 );
			if ( frame == 115 ) used += Event( machine, "OnStopMoving", 0 );
			if ( frame == 20 ) used += Shoot( machine );
			if ( frame == 21 ) used += Text( machine, "OnHit", "head", -1 );
			if ( frame == 22 ) used += Text( machine, "OnHurt", "torso", 20 );
			if ( frame == 23 ) used += Event( machine, "OnKill", 0 );
			if ( frame == 24 ) used += Event( machine, "OnReload", 0 );
			if ( frame == 25 ) used += Text( machine, "OnWeaponChange", "m4a1", -1 );
			if ( frame == 26 ) used += Text( machine, "OnKey", "g", -1 );
			if ( frame == 40 ) used += Event( machine, "OnSprint", 0 );
			if ( frame == 70 ) used += Event( machine, "OnStopSprint", 0 );
			if ( frame == 100 ) used += Event( machine, "OnDeath", 0 );
			if ( frame == 105 ) used += Event( machine, "OnRespawn", 0 );
			effect.Step();
			if ( machine.Fault is not null ) return most;
			if ( update >= 0 )
			{
				machine.ArgumentNumber( 0, 0.016 );
				if ( !machine.Call( update, 1, 2000 ) ) return most;
				used += machine.Used;
			}

			used += ParticleCost( machine, effect );
			if ( machine.Fault is not null ) return most;

			if ( used > most ) most = used;
		}

		return most;
	}

	// What the layers' particle code costs a frame: run for as many sprites as each layer has out at its fullest (its
	// Keep, else Amount a second for Lifetime seconds, or a burst of 40 for a layer that only Emits)
	static int ParticleCost( PicassoFxMachine machine, PicassoFxEffect effect )
	{
		var used = 0;
		var particle = new PicassoFxParticle();
		foreach ( var layer in effect.Layers )
		{
			if ( layer.ParticleFunction < 0 ) continue;
			var sprites = layer.Keep > 0 ? layer.Keep : layer.Amount > 0 ? (int)Math.Ceiling( layer.Amount * layer.Lifetime ) : 40;
			if ( sprites > PicassoFxSwarm.Most ) sprites = PicassoFxSwarm.Most;
			particle.Layer = layer;
			for ( var i = 0; i < sprites; i++ )
			{
				particle.Index = i;
				machine.ArgumentObject( 0, particle );
				if ( !machine.Call( layer.ParticleFunction, 1, 2000 ) ) return used;
				used += machine.Used;
			}
		}

		return used;
	}

	static int Event( PicassoFxMachine machine, string name, int count )
	{
		var function = machine.FunctionOf( name );
		if ( function < 0 ) return 0;
		machine.ArgumentNumber( 0, 450 );
		machine.Call( function, count, 2000 );
		return machine.Used;
	}

	// An event with a text (and a number when not negative) argument
	static int Text( PicassoFxMachine machine, string name, string text, float number )
	{
		var function = machine.FunctionOf( name );
		if ( function < 0 ) return 0;
		machine.ArgumentText( 0, text );
		if ( number >= 0 ) machine.ArgumentNumber( 1, number );
		machine.Call( function, number >= 0 ? 2 : 1, 2000 );
		return machine.Used;
	}

	// A shot from the chest forward that hits
	static int Shoot( PicassoFxMachine machine )
	{
		var function = machine.FunctionOf( "OnShoot" );
		if ( function < 0 ) return 0;
		var e = new PicassoFxEvent();
		e.Kind = PicassoFxEvent.Shoot;
		e.Text = "m4a1";
		e.From = new Vector3( 10, 0, 50 );
		e.To = new Vector3( 500, 0, 50 );
		e.Struck = true;
		var shot = new PicassoFxShot();
		shot.Take( e );
		machine.ArgumentObject( 0, shot );
		machine.Call( function, 1, 2000 );
		return machine.Used;
	}
}
