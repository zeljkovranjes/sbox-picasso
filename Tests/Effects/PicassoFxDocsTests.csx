/// <summary>
/// Engine-free checks of the effects reference (<see cref="PicassoFxDocs"/>): every library name, member, input, event
/// and namespace has an entry, and every entry's example compiles and builds. <see cref="Run"/> returns the failures.
/// </summary>
public static class PicassoFxDocsTests
{
	public static List<string> Run()
	{
		var failures = new List<string>();
		var library = new PicassoFxLibrary();
		var docs = new PicassoFxDocs( library );
		var compiler = new PicassoFxCompiler( library );

		var keys = new List<string>();
		keys.AddRange( library.Functions.Keys );
		keys.AddRange( library.Numbers.Keys );
		keys.AddRange( library.Colours.Keys );
		keys.AddRange( library.Vectors.Keys );
		keys.AddRange( library.ChoiceKinds.Keys );
		keys.AddRange( library.Inputs.Keys );
		keys.AddRange( library.Events.Keys );
		keys.AddRange( library.Namespaces );
		foreach ( var name in library.Properties.Keys ) keys.Add( "." + name );
		foreach ( var name in library.Methods.Keys ) keys.Add( "." + name );
		foreach ( var key in keys )
		{
			if ( docs.Find( key ) is null ) failures.Add( $"No reference entry for {key}" );
		}

		foreach ( var entry in docs.Entries )
		{
			if ( entry.Summary == "" || entry.Example == "" )
			{
				failures.Add( $"{entry.Key}: no description or example" );
				continue;
			}

			var program = compiler.Compile( entry.Example );
			if ( !program.IsGood )
			{
				failures.Add( $"{entry.Key}: its example doesn't compile: {program.Errors[0]}" );
				continue;
			}

			var machine = new PicassoFxMachine( library, program, new PicassoFxEffect() );
			if ( !machine.Build( 30000 ) ) failures.Add( $"{entry.Key}: its example faults at line {machine.FaultLine}: {machine.Fault}" );
		}

		return failures;
	}
}
