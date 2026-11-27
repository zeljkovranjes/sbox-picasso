/// <summary>
/// Engine-free checks of the editor's Format (<see cref="PicassoFxFormatter"/>): a messy script comes out in the house
/// style exactly; every example and preset formats to the same tokens, still compiles, and formatting twice changes
/// nothing; broken brackets are refused. <see cref="Run"/> returns the failures.
/// </summary>
public static class PicassoFxFormatterTests
{
	public static List<string> Run()
	{
		var failures = new List<string>();
		var formatter = new PicassoFxFormatter();

		var messy = "var x=1+2*(3-4);\nif(x>2)\nx++;\nvoid OnUpdate(float dt){\nvar l=new[]{1,2};\nfloat y=-x;\n\n\n\nPrint(l[0]+\"a\");// note\n}\nlayer.Particle=(p)=>{p.Alpha=!true?1:0;};\n";
		var tidy = "var x = 1 + 2 * (3 - 4);\nif ( x > 2 )\n\tx++;\nvoid OnUpdate( float dt ) {\n\tvar l = new[] { 1, 2 };\n\tfloat y = -x;\n\n\tPrint( l[0] + \"a\" ); // note\n}\nlayer.Particle = ( p ) => { p.Alpha = !true ? 1 : 0; };\n";
		var got = formatter.Format( messy );
		if ( got != tidy ) failures.Add( "The messy script formatted as:\n" + got );

		var nested = "List.Create( 3,\n0 );\nvoid OnJump()\n{\n    for ( var i = 0; i < 3; i++ )\n    {\n  /* a\n  b */\n        Print( i );\n    }\n}";
		var nestedTidy = "List.Create( 3,\n\t0 );\nvoid OnJump()\n{\n\tfor ( var i = 0; i < 3; i++ )\n\t{\n\t\t/* a\n  b */\n\t\tPrint( i );\n\t}\n}";
		got = formatter.Format( nested );
		if ( got != nestedTidy ) failures.Add( "The nested script formatted as:\n" + got );

		if ( formatter.Format( "void A() { Print( 1 );" ) is not null ) failures.Add( "An unclosed block was formatted" );
		if ( formatter.Format( "var a = ( 1 ];" ) is not null ) failures.Add( "Mismatched brackets were formatted" );
		if ( formatter.Format( "var a = 'x';" ) is not null ) failures.Add( "A script that doesn't read was formatted" );

		var library = new PicassoFxLibrary();
		var compiler = new PicassoFxCompiler( library );
		var sources = new List<string>();
		var names = new List<string>();
		var examples = new PicassoEffectExamples();
		for ( int i = 0; i < examples.Sources.Count; i++ )
		{
			sources.Add( examples.Sources[i] );
			names.Add( "Example " + i );
		}

		foreach ( var preset in new PicassoEffectPresets().All )
		{
			sources.Add( preset.Source );
			names.Add( preset.Name );
		}

		var lexer = new PicassoFxLexer();
		for ( int i = 0; i < sources.Count; i++ )
		{
			var source = sources[i];
			var formatted = formatter.Format( source );
			if ( formatted is null )
			{
				failures.Add( names[i] + ": didn't format" );
				continue;
			}

			if ( formatter.Format( formatted ) != formatted ) failures.Add( names[i] + ": formatting twice changed it" );
			lexer.Read( source );
			var before = Tokens( lexer.Tokens );
			lexer.Read( formatted );
			if ( Tokens( lexer.Tokens ) != before ) failures.Add( names[i] + ": formatting changed its tokens" );
			var program = compiler.Compile( formatted );
			if ( !program.IsGood ) failures.Add( names[i] + ": formatted, it doesn't compile: " + program.Errors[0] );
		}

		return failures;
	}

	static string Tokens( List<PicassoFxToken> tokens )
	{
		var text = new System.Text.StringBuilder();
		foreach ( var token in tokens ) text.Append( token.Kind ).Append( ':' ).Append( token.Value ).Append( '|' );
		return text.ToString();
	}
}
