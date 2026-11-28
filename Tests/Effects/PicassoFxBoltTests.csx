/// <summary>
/// Engine-free checks of bolting (<c>Effect.Bolted</c>, <c>layer.Bolted</c>): both compile, build, read back and
/// change at run time; a layer is bolted by its own flag or the effect's (<see cref="PicassoFxEffect.BoltedOf"/>);
/// a wrong kind faults with the member's name; a bolted layer's flowing sprites live in the joint's frame as Follow's
/// do (and leave it when unbolted); the reference documents it. <see cref="Run"/> returns the failures.
/// </summary>
public static class PicassoFxBoltTests
{
	const string Script = "Effect.Joint = Joint.Crown;\nvar halo = Draw( Shapes.Circle );\nvar dust = Sprite();\ndust.Amount = 60;\n";

	public static List<string> Run()
	{
		var failures = new List<string>();
		Scripts( failures );
		Sprites( failures );
		Docs( failures );
		return failures;
	}

	static void Scripts( List<string> failures )
	{
		var library = new PicassoFxLibrary();
		var compiler = new PicassoFxCompiler( library );

		var plain = Machine( failures, compiler, library, Script, "plain" );
		if ( plain is not null )
		{
			var e = plain.Effect;
			if ( e.Bolted || e.Layers[0].Bolted || e.BoltedOf( e.Layers[0] ) ) failures.Add( "plain: bolted without asking" );
		}

		var whole = Machine( failures, compiler, library, Script + "Effect.Bolted = true;\n", "effect" );
		if ( whole is not null )
		{
			var e = whole.Effect;
			if ( !e.Bolted ) failures.Add( "effect: Effect.Bolted not set" );
			if ( !e.BoltedOf( e.Layers[0] ) || !e.BoltedOf( e.Layers[1] ) ) failures.Add( "effect: a layer of a bolted effect isn't bolted" );
			if ( e.Layers[0].Bolted ) failures.Add( "effect: Effect.Bolted wrote the layer's own flag" );
		}

		var one = Machine( failures, compiler, library, Script + "halo.Bolted = true;\nif ( !halo.Bolted || Effect.Bolted ) Print( \"read wrong\" );\n", "layer" );
		if ( one is not null )
		{
			var e = one.Effect;
			if ( !e.BoltedOf( e.Layers[0] ) || e.BoltedOf( e.Layers[1] ) ) failures.Add( "layer: halo.Bolted didn't bolt only the halo" );
			if ( one.Printed.Count > 0 ) failures.Add( "layer: reading Bolted back gave the wrong value" );
		}

		// Changed while it runs, as OnUpdate does
		var live = Machine( failures, compiler, library, Script + "void OnUpdate( float dt )\n{\n\tdust.Bolted = !moving;\n\tEffect.Bolted = moving;\n}\n", "live" );
		if ( live is not null )
		{
			var update = live.FunctionOf( "OnUpdate" );
			live.ArgumentNumber( 0, 0.016 );
			if ( update < 0 || !live.Call( update, 1, 2000 ) ) failures.Add( "live: OnUpdate faulted: " + live.Fault );
			else if ( !live.Effect.Layers[1].Bolted || live.Effect.Bolted ) failures.Add( "live: OnUpdate didn't set Bolted" );
		}

		// A wrong kind faults and names what it was given to
		var program = compiler.Compile( Script + "var on = 1;\nEffect.Bolted = on;\n" );
		if ( program.IsGood )
		{
			var wrong = new PicassoFxMachine( library, program, new PicassoFxEffect() );
			if ( wrong.Build( 30000 ) ) failures.Add( "a number set Effect.Bolted" );
			else if ( !wrong.Fault.Contains( "Effect.Bolted" ) ) failures.Add( "the wrong kind's fault doesn't say Effect.Bolted: " + wrong.Fault );
		}
		if ( compiler.Compile( Script + "halo.Bolt = true;\n" ).IsGood ) failures.Add( "halo.Bolt compiled" );
	}

	// Flowing sprites: world places without Follow or a bolt; the joint's frame with either, and back to the world after
	static void Sprites( List<string> failures )
	{
		var layer = new PicassoFxLayer( PicassoFxLayer.KindSprite );
		layer.Amount = 60;
		var swarm = layer.Swarm;
		var place = new Vector3( 100, 0, 64 );
		swarm.Step( layer, 0.1f, place, Rotation.Identity, 1f, null, true, false );
		if ( swarm.Local || swarm.Count == 0 ) failures.Add( "sprites: unbolted flowing sprites aren't in the world" );

		swarm.Step( layer, 0.1f, place, Rotation.Identity, 1f, null, true, true );
		if ( !swarm.Local ) failures.Add( "sprites: bolted flowing sprites aren't in the joint's frame" );
		for ( int i = 0; i < swarm.Count; i++ )
		{
			var from = new Vector3( swarm.Px[i], swarm.Py[i], swarm.Pz[i] );
			if ( from.Length > layer.Spread + layer.Speed * 0.2f + 0.01f ) failures.Add( $"sprites: bolted sprite {i} isn't near its joint ({from})" );
		}

		swarm.Step( layer, 0.1f, place, Rotation.Identity, 1f, null, true, false );
		if ( swarm.Local ) failures.Add( "sprites: unbolting didn't put sprites back in the world" );

		layer.Follow = true;
		swarm.Step( layer, 0.1f, place, Rotation.Identity, 1f, null, true, false );
		if ( !swarm.Local ) failures.Add( "sprites: Follow alone isn't in the joint's frame" );
	}

	static void Docs( List<string> failures )
	{
		var library = new PicassoFxLibrary();
		var docs = new PicassoFxDocs( library );
		var member = docs.Find( ".Bolted" );
		if ( member is null ) failures.Add( "docs: no entry for Bolted" );
		else if ( !member.Example.Contains( "Bolted = true" ) ) failures.Add( "docs: Bolted's example doesn't bolt" );
		var guide = docs.Find( "Bolted effects" );
		if ( guide is null ) failures.Add( "docs: no Bolted effects guide" );

		// The code window offers it after a dot, on a layer and on Effect, with its doc
		var completer = new PicassoFxCompleter( library, docs );
		foreach ( var typed in new[] { "var halo = Sprite();\nhalo.Bol", "Effect.Bol" } )
		{
			var lexer = new PicassoFxLexer();
			lexer.Tolerant = true;
			lexer.Read( typed );
			var outline = new PicassoFxOutline();
			outline.Read( typed, lexer.Tokens );
			var found = false;
			foreach ( var o in completer.At( typed, typed.Length, outline, false ) ) found |= o.Label == "Bolted";
			if ( !found ) failures.Add( $"completion: Bolted not offered after \"{typed.Replace( "\n", " " )}\"" );
		}
	}

	static PicassoFxMachine Machine( List<string> failures, PicassoFxCompiler compiler, PicassoFxLibrary library, string source, string what )
	{
		var program = compiler.Compile( source );
		if ( !program.IsGood )
		{
			failures.Add( $"{what}: doesn't compile: {program.Errors[0]}" );
			return null;
		}

		var machine = new PicassoFxMachine( library, program, new PicassoFxEffect() );
		if ( !machine.Build( 30000 ) )
		{
			failures.Add( $"{what}: faults while building: {machine.Fault}" );
			return null;
		}
		return machine;
	}
}
