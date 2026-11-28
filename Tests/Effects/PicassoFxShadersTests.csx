/// <summary>
/// Engine-free checks of layer shaders (<see cref="PicassoFxShaders"/>, <see cref="PicassoFxShaderPicks"/>): names
/// are found in any spelling, scripts set a shader by choice or by name (an unknown name draws with Default and says
/// so, never faulting), lights refuse one, scripts without one are Default, and the Effects page's picker reads and
/// writes the plain line under a layer's declaration and takes it out again. <see cref="Run"/> returns the failures.
/// </summary>
public static class PicassoFxShadersTests
{
	const string Script = "Effect.Name = \"Sparks\";\nvar sparks = Sprite();\nsparks.Amount = 20;\n\nvar trail = Trail();\nvar glow = Light();\n";

	public static List<string> Run()
	{
		var failures = new List<string>();
		Names( failures );
		Scripts( failures );
		Picks( failures );
		return failures;
	}

	static void Names( List<string> failures )
	{
		var seen = new List<string>();
		for ( int id = 0; id < PicassoFxShaders.Count; id++ )
		{
			var name = PicassoFxShaders.Name( id );
			if ( seen.Contains( name ) ) failures.Add( $"name {name} twice" );
			seen.Add( name );
			if ( PicassoFxShaders.Find( name ) != id ) failures.Add( $"Find( {name} ) isn't {id}" );
			if ( PicassoFxShaders.Find( PicassoFxShaders.ShortName( id ).ToUpperInvariant() ) != id ) failures.Add( $"Find( short name of {name} ) isn't {id}" );
			if ( (PicassoFxShaders.MaterialOf( id ) == "") != (id == PicassoFxShaders.Default) ) failures.Add( $"{name}: material path wrong" );
			if ( PicassoFxShaders.Summary( id ) == "" || PicassoFxShaders.AmountMeaning( id ) == "" ) failures.Add( $"{name}: no summary" );
		}

		if ( PicassoFxShaders.Find( "lit smoke" ) != PicassoFxShaders.LitSmoke ) failures.Add( "\"lit smoke\" isn't LitSmoke" );
		if ( PicassoFxShaders.Find( "Lit-Smoke" ) != PicassoFxShaders.LitSmoke ) failures.Add( "\"Lit-Smoke\" isn't LitSmoke" );
		if ( PicassoFxShaders.Find( "vat" ) != PicassoFxShaders.Flag ) failures.Add( "\"vat\" isn't Flag" );
		if ( PicassoFxShaders.Find( "heat distortion" ) != PicassoFxShaders.Heat ) failures.Add( "\"heat distortion\" isn't Heat" );
		if ( PicassoFxShaders.Find( "flipbook" ) != PicassoFxShaders.Fire ) failures.Add( "\"flipbook\" isn't Fire" );
		if ( PicassoFxShaders.Find( "default" ) != PicassoFxShaders.Default ) failures.Add( "\"default\" isn't Default" );
		if ( PicassoFxShaders.Find( "rainbow" ) != -1 || PicassoFxShaders.Find( "" ) != -1 || PicassoFxShaders.Find( null ) != -1 ) failures.Add( "an unknown name was found" );
		if ( PicassoFxShaders.DrawOf( PicassoFxShaders.Ribbon ) != PicassoFxShaders.DrawStrip || PicassoFxShaders.DrawOf( PicassoFxShaders.Flag ) != PicassoFxShaders.DrawMesh ) failures.Add( "draw kinds wrong" );
		if ( PicassoFxShaders.Adds( PicassoFxShaders.LitSmoke ) || !PicassoFxShaders.Adds( PicassoFxShaders.Sparks ) ) failures.Add( "additive defaults wrong" );
	}

	static void Scripts( List<string> failures )
	{
		var library = new PicassoFxLibrary();
		var compiler = new PicassoFxCompiler( library );

		var effect = Build( failures, compiler, library, Script + "sparks.Shader = Shader.Sparks;\nsparks.ShaderAmount = 0.8;\ntrail.Shader = Shader.Ribbon;\n", "choices" );
		if ( effect is not null )
		{
			if ( effect.Layers[0].ShaderId != PicassoFxShaders.Sparks ) failures.Add( "choices: sparks isn't Sparks" );
			if ( Math.Abs( effect.Layers[0].ShaderAmount - 0.8f ) > 0.001f ) failures.Add( "choices: ShaderAmount isn't 0.8" );
			if ( effect.Layers[1].ShaderId != PicassoFxShaders.Ribbon ) failures.Add( "choices: the trail isn't Ribbon" );
		}

		var old = Build( failures, compiler, library, Script, "old" );
		if ( old is not null )
		{
			foreach ( var layer in old.Layers ) if ( layer.ShaderId != PicassoFxShaders.Default ) failures.Add( "old: a script without a shader isn't Default" );
			if ( old.Layers[0].ShaderAmount != 0.5f ) failures.Add( "old: ShaderAmount isn't 0.5" );
		}

		// By name; an unknown name is Default, said in Print's place, and the effect builds on
		var machine = Machine( failures, compiler, library, Script + "sparks.Shader = \"lit smoke\";\ntrail.Shader = \"rainbow\";\nsparks.ShaderAmount = 7;\n", "names" );
		if ( machine is not null )
		{
			var layers = machine.Effect.Layers;
			if ( layers[0].ShaderId != PicassoFxShaders.LitSmoke ) failures.Add( "names: \"lit smoke\" isn't LitSmoke" );
			if ( layers[1].ShaderId != PicassoFxShaders.Default ) failures.Add( "names: an unknown name isn't Default" );
			if ( layers[0].ShaderAmount != 1f ) failures.Add( "names: ShaderAmount isn't held to 1" );
			var said = false;
			foreach ( var line in machine.Printed ) if ( line.Contains( "No shader called \"rainbow\"" ) ) said = true;
			if ( !said ) failures.Add( "names: the unknown name wasn't said" );
		}

		// A light takes no shader; a misspelt choice doesn't compile (with a did-you-mean)
		var program = compiler.Compile( Script + "glow.Shader = Shader.Soft;\n" );
		if ( program.IsGood )
		{
			var light = new PicassoFxMachine( library, program, new PicassoFxEffect() );
			if ( light.Build( 30000 ) ) failures.Add( "a light took a shader" );
		}
		else failures.Add( $"light: doesn't compile: {program.Errors[0]}" );
		if ( compiler.Compile( Script + "sparks.Shader = Shader.LitSmok;\n" ).IsGood ) failures.Add( "Shader.LitSmok compiled" );
		if ( !compiler.Compile( Script + "var s = sparks.Shader;\nPrint( s );\n" ).IsGood ) failures.Add( "reading Shader doesn't compile" );
	}

	static PicassoFxEffect Build( List<string> failures, PicassoFxCompiler compiler, PicassoFxLibrary library, string source, string what )
	{
		var machine = Machine( failures, compiler, library, source, what );
		return machine is null ? null : machine.Effect;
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

	static void Picks( List<string> failures )
	{
		var picks = PicassoFxShaderPicks.Read( Script );
		if ( picks.Count != 2 || picks[0].Layer != "sparks" || picks[0].Kind != "Sprite" || picks[1].Layer != "trail" || picks[1].Kind != "Trail" ) failures.Add( $"picks: read {picks.Count} layers" );
		foreach ( var pick in picks ) if ( pick.Shader != PicassoFxShaders.Default || pick.SetInCode ) failures.Add( $"picks: {pick.Layer} isn't a plain Default" );

		// Picked: the line goes under the declaration, reads back, rewrites in place, and Default takes it out
		var written = PicassoFxShaderPicks.Write( Script, "sparks", PicassoFxShaders.Glitter );
		if ( !written.Contains( "var sparks = Sprite();\nsparks.Shader = Shader.Glitter;\nsparks.Amount = 20;" ) ) failures.Add( $"picks: not written under the declaration:\n{written}" );
		if ( PicassoFxShaderPicks.Read( written )[0].Shader != PicassoFxShaders.Glitter ) failures.Add( "picks: Glitter didn't read back" );
		var again = PicassoFxShaderPicks.Write( written, "sparks", PicassoFxShaders.Fire );
		if ( !again.Contains( "sparks.Shader = Shader.Fire;" ) || again.Contains( "Glitter" ) ) failures.Add( $"picks: not rewritten in place:\n{again}" );
		if ( PicassoFxShaderPicks.Write( again, "sparks", PicassoFxShaders.Default ) != Script ) failures.Add( "picks: Default didn't put the script back as it was" );
		var trail = PicassoFxShaderPicks.Write( Script, "trail", PicassoFxShaders.Ribbon );
		if ( !trail.Contains( "var trail = Trail();\ntrail.Shader = Shader.Ribbon;\nvar glow" ) ) failures.Add( $"picks: the trail's line misplaced:\n{trail}" );

		var library = new PicassoFxLibrary();
		var compiler = new PicassoFxCompiler( library );
		if ( !compiler.Compile( again ).IsGood ) failures.Add( "picks: the written script doesn't compile" );

		// Indented declarations keep their indent; a name in quotes reads and is rewritten as a choice
		var indented = "\tvar puff = Sprite();\n\tpuff.Shader = \"soft\";\n";
		var read = PicassoFxShaderPicks.Read( indented );
		if ( read.Count != 1 || read[0].Shader != PicassoFxShaders.Soft || read[0].SetInCode ) failures.Add( "picks: a name in quotes didn't read" );
		if ( PicassoFxShaderPicks.Write( indented, "puff", PicassoFxShaders.Heat ) != "\tvar puff = Sprite();\n\tpuff.Shader = Shader.Heat;\n" ) failures.Add( "picks: the quoted line wasn't rewritten" );
		if ( PicassoFxShaderPicks.Write( "\tvar puff = Sprite();\n", "puff", PicassoFxShaders.Rim ) != "\tvar puff = Sprite();\n\tpuff.Shader = Shader.Rim;\n" ) failures.Add( "picks: the indent wasn't kept" );

		// Set in a function, or twice: the code decides and the picker leaves it
		var coded = Script + "\nvoid OnJump()\n{\n\tsparks.Shader = Shader.Sparks;\n}\n";
		var codedPicks = PicassoFxShaderPicks.Read( coded );
		if ( !codedPicks[0].SetInCode ) failures.Add( "picks: a shader set in a function wasn't the code's" );
		if ( PicassoFxShaderPicks.Write( coded, "sparks", PicassoFxShaders.Soft ) != coded ) failures.Add( "picks: wrote over a shader the code sets" );
		if ( PicassoFxShaderPicks.Write( Script, "nobody", PicassoFxShaders.Soft ) != Script ) failures.Add( "picks: wrote for a layer that isn't there" );
	}
}
