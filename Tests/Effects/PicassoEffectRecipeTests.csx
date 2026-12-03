/// <summary>
/// Engine-free checks of the Effects workspace's no-code model (<see cref="PicassoEffectRecipe"/>,
/// <see cref="PicassoEffectControls"/>) and its history (<see cref="PicassoEffectHistory"/>): every control of every
/// layer kind writes code that compiles, builds and reads back the same value; taking a value out gives the script back
/// character for character; code the controls can't show is counted, kept and never rewritten; layers are added,
/// copied, renamed and removed with only their own lines; every stock preset reads and rewrites itself unchanged.
/// <see cref="Run"/> returns the failures.
/// </summary>
public static class PicassoEffectRecipeTests
{
	public static List<string> Run()
	{
		var failures = new List<string>();
		var library = new PicassoFxLibrary();
		var compiler = new PicassoFxCompiler( library );

		// A new effect is all plain lines
		var start = PicassoEffectControls.NewEffect( "Test" );
		var recipe = PicassoEffectRecipe.Read( start );
		if ( recipe.Layers.Count != 2 || recipe.Layers[0].Kind != "Sprite" || recipe.Layers[1].Kind != "Light" ) failures.Add( "New effect: layers read as " + recipe.Layers.Count );
		if ( !recipe.AllShown ) failures.Add( "New effect: not all shown: " + recipe.CodeNote() );
		if ( PicassoEffectRecipe.ChoiceOf( recipe.Field( PicassoEffectRecipe.EffectOwner, "Joint" ).Code, "Joint" ) != "Chest" ) failures.Add( "New effect: the effect's joint didn't read" );
		Builds( failures, library, compiler, "New effect", start );

		// Every layer preset, then every control of its kind: written, compiled, built, read back, taken out again
		foreach ( var preset in PicassoEffectControls.LayerPresets() )
		{
			var name = PicassoEffectRecipe.FreeName( start, preset.ToLowerInvariant() );
			var added = PicassoEffectRecipe.AddLayer( start, PicassoEffectControls.PresetBlock( preset, name ) );
			var read = PicassoEffectRecipe.Read( added );
			var layer = read.Layer( name );
			if ( layer is null || layer.Kind != PicassoEffectControls.PresetKind( preset ) )
			{
				failures.Add( $"{preset}: the added layer didn't read back\n{added}" );
				continue;
			}
			if ( !read.AllShown ) failures.Add( $"{preset}: adding it made code only lines: {read.CodeNote()}" );
			if ( !Builds( failures, library, compiler, preset, added ) ) continue;
			if ( PicassoEffectRecipe.RemoveLayer( added, name ) != start ) failures.Add( $"{preset}: removing it didn't give the script back\n{PicassoEffectRecipe.RemoveLayer( added, name )}" );

			foreach ( var control in PicassoEffectControls.For( layer.Kind ) )
			{
				var code = SampleCode( control );
				var where = $"{preset}.{control.Field}";
				string written;
				if ( control.Kind == PicassoEffectControl.Shape ) written = PicassoEffectRecipe.SetShape( added, name, code );
				else written = PicassoEffectRecipe.Set( added, name, control.Field, code );
				if ( written == added && layer.Field( control.Field ) is null && control.Kind != PicassoEffectControl.Shape )
				{
					failures.Add( where + ": nothing written" );
					continue;
				}
				if ( !Builds( failures, library, compiler, where, written ) ) continue;
				var back = PicassoEffectRecipe.Read( written );
				var got = control.Kind == PicassoEffectControl.Shape ? back.Layer( name ).ShapeCode : Code( back.Field( name, control.Field ) );
				if ( got != code ) failures.Add( $"{where}: read back as \"{got}\", wrote \"{code}\"" );
				if ( !back.AllShown ) failures.Add( where + ": writing it made code only lines: " + back.CodeNote() );
				if ( control.Kind == PicassoEffectControl.Shape ) continue;
				// Taken out: the script as it was without the line
				var cleared = PicassoEffectRecipe.Set( written, name, control.Field, null );
				var expected = layer.Field( control.Field ) is null ? added : PicassoEffectRecipe.Set( added, name, control.Field, null );
				if ( cleared != expected ) failures.Add( $"{where}: taking it out left\n{cleared}" );
			}
		}

		// The effect's own controls
		foreach ( var control in PicassoEffectControls.ForEffect() )
		{
			var code = SampleCode( control );
			var written = PicassoEffectRecipe.Set( start, PicassoEffectRecipe.EffectOwner, control.Field, code );
			if ( !Builds( failures, library, compiler, "Effect." + control.Field, written ) ) continue;
			if ( Code( PicassoEffectRecipe.Read( written ).Field( PicassoEffectRecipe.EffectOwner, control.Field ) ) != code ) failures.Add( "Effect." + control.Field + ": didn't read back" );
		}

		// Every sound: written on a layer, compiles, builds, reads back; None takes the line out again
		foreach ( var sound in PicassoFxSounds.Names() )
		{
			var code = PicassoEffectRecipe.Text( sound );
			var written = PicassoEffectRecipe.Set( start, "glow", "Sound", code );
			if ( !Builds( failures, library, compiler, "Sound " + sound, written ) ) continue;
			var back = PicassoEffectRecipe.TextOf( Code( PicassoEffectRecipe.Read( written ).Field( "glow", "Sound" ) ) );
			if ( back != sound || PicassoFxSounds.Find( back ) < 0 ) failures.Add( "Sound " + sound + ": read back as " + back );
			if ( PicassoEffectRecipe.Set( written, "glow", "Sound", null ) != start ) failures.Add( "Sound " + sound + ": None didn't give the script back" );
		}

		// Code the controls can't show: counted, its fields marked, never rewritten
		var coded = start + "\nvoid OnUpdate( float dt )\n{\n\tsparks.Size = 1 + Math.Sin( t );\n}\nsparks.Speed = glow.Size / 2;\n";
		var mixed = PicassoEffectRecipe.Read( coded );
		if ( mixed.AllShown || mixed.CodeFunctions.Count != 1 || mixed.CodeStatements != 1 ) failures.Add( $"Code: counted {mixed.CodeFunctions.Count} functions and {mixed.CodeStatements} lines" );
		if ( mixed.CodeNote() == "" ) failures.Add( "Code: no note" );
		var size = mixed.Field( "sparks", "Size" );
		if ( size is null || !size.InCode || !size.Plain ) failures.Add( "Code: a field changed in OnUpdate isn't marked" );
		var speed = mixed.Field( "sparks", "Speed" );
		if ( speed is null || speed.Plain ) failures.Add( "Code: a field set twice (the second from a sum) still reads as plain" );
		if ( PicassoEffectRecipe.Set( coded, "sparks", "Speed", "3" ) != coded ) failures.Add( "Code: a field the code decides was rewritten" );
		var resized = PicassoEffectRecipe.Set( coded, "sparks", "Size", "4" );
		if ( !resized.Contains( "sparks.Size = 1 + Math.Sin( t );" ) || PicassoEffectRecipe.Read( resized ).Field( "sparks", "Size" ).Code != "4" ) failures.Add( "Code: setting a start value touched the function" );
		if ( mixed.WhyNotRemovable( "glow" ) == "" ) failures.Add( "Code: a layer the code reads can be removed" );
		if ( PicassoEffectRecipe.RemoveLayer( coded, "glow" ) != coded ) failures.Add( "Code: a layer the code reads was removed" );

		// Copy and rename
		var copied = PicassoEffectRecipe.DuplicateLayer( start, "sparks" );
		var copies = PicassoEffectRecipe.Read( copied );
		if ( copies.Layers.Count != 3 || copies.Layer( "sparks2" ) is null ) failures.Add( "Duplicate: no sparks2\n" + copied );
		else if ( Code( copies.Field( "sparks2", "Amount" ) ) != Code( copies.Field( "sparks", "Amount" ) ) ) failures.Add( "Duplicate: settings not copied" );
		Builds( failures, library, compiler, "Duplicate", copied );
		var renamed = PicassoEffectRecipe.RenameLayer( coded, "sparks", "embers" );
		if ( renamed.Contains( "sparks" ) || !renamed.Contains( "embers.Size = 1 + Math.Sin( t );" ) ) failures.Add( "Rename: not renamed everywhere\n" + renamed );
		Builds( failures, library, compiler, "Rename", renamed );
		if ( PicassoEffectRecipe.RenameLayer( start, "sparks", "glow" ) != start ) failures.Add( "Rename: took a name in use" );
		if ( PicassoEffectRecipe.RenameLayer( start, "sparks", "Sprite" ) != start ) failures.Add( "Rename: took a library name" );

		// When it plays: the Plays block is the trigger's, not code
		var trigger = new PicassoFxTrigger();
		trigger.Event = "moving";
		var playing = trigger.Write( start );
		var plays = PicassoEffectRecipe.Read( playing );
		if ( plays.Trigger.Event != "moving" || !plays.AllShown ) failures.Add( "Plays: while moving read as " + plays.Trigger.Event + " " + plays.CodeNote() );
		Builds( failures, library, compiler, "While moving", playing );
		var addedAfter = PicassoEffectRecipe.AddLayer( playing, PicassoEffectControls.PresetBlock( "Ring", "ring" ) );
		if ( addedAfter.IndexOf( "var ring" ) > addedAfter.IndexOf( PicassoFxTrigger.Start ) ) failures.Add( "Plays: a layer was added after the Plays block" );

		// Every stock preset reads, and writing each plain value again changes nothing
		foreach ( var preset in new PicassoEffectPresets().All )
		{
			var read = PicassoEffectRecipe.Read( preset.Source );
			foreach ( var layer in read.Layers )
			{
				foreach ( var field in layer.Fields )
				{
					if ( field.Start < 0 || !field.Plain ) continue;
					if ( PicassoEffectRecipe.Set( preset.Source, layer.Name, field.Field, field.Code ) != preset.Source ) failures.Add( $"Preset {preset.Name}: rewriting {layer.Name}.{field.Field} changed it" );
				}
			}
		}

		// Values
		if ( PicassoEffectRecipe.Number( 2f ) != "2" || PicassoEffectRecipe.Number( 0.5f ) != "0.5" || PicassoEffectRecipe.Number( -12.25f ) != "-12.25" || PicassoEffectRecipe.Number( 0.0004f ) != "0" ) failures.Add( "Number: wrong text" );
		if ( PicassoEffectRecipe.NumberOf( "-3.5" ) != -3.5f || !float.IsNaN( PicassoEffectRecipe.NumberOf( "a + 1" ) ) ) failures.Add( "NumberOf: wrong" );
		if ( PicassoEffectRecipe.HexOf( "Color.Parse( \"#FC3\" )" ) != "#ffcc33" || PicassoEffectRecipe.HexOf( "Color.Orange" ) != "#ff8000" || PicassoEffectRecipe.HexOf( "new Color( 1, 0, 0, 0.5 )" ) != "#ff000080" ) failures.Add( "HexOf: wrong" );
		var v = PicassoEffectRecipe.VectorOf( PicassoEffectRecipe.Vector( 1f, -2.5f, 3f ) );
		if ( v is null || v[0] != 1f || v[1] != -2.5f || v[2] != 3f ) failures.Add( "VectorOf: wrong" );
		if ( PicassoEffectRecipe.Words( "haloRing2" ) != "Halo ring 2" ) failures.Add( "Words: " + PicassoEffectRecipe.Words( "haloRing2" ) );
		if ( PicassoEffectRecipe.Clean( "Halo ring" ) != "haloRing" ) failures.Add( "Clean: " + PicassoEffectRecipe.Clean( "Halo ring" ) );

		// History: same save kept once, capped, drafts kept apart
		var history = new PicassoEffectHistory();
		if ( !history.Keep( "a", "A", "x", "now" ) || history.Keep( "a", "A", "x", "later" ) ) failures.Add( "History: a same save was kept twice" );
		for ( int i = 0; i < PicassoEffectHistory.MostVersions + 5; i++ ) history.Keep( "a", "A", "x" + i, "" );
		if ( history.VersionsOf( "a" ).Count != PicassoEffectHistory.MostVersions ) failures.Add( "History: not capped" );
		history.SetDraft( "a", "A", "draft" );
		if ( history.DraftOf( "a" ) != "draft" ) failures.Add( "History: draft lost" );
		history.ClearDraft( "a" );
		if ( history.DraftOf( "a" ) != "" || history.VersionsOf( "a" ).Count == 0 ) failures.Add( "History: clearing the draft lost the versions" );
		var big = "x";
		while ( big.Length < 300000 ) big += big;
		history.Keep( "b", "B", big + "1", "" );
		history.Keep( "b", "B", big + "2", "" );
		history.Keep( "b", "B", big + "3", "" );
		history.Keep( "b", "B", big + "4", "" );
		if ( history.Characters() > PicassoEffectHistory.MostCharacters || history.VersionsOf( "b" ).Count == 0 ) failures.Add( "History: not held under its size" );

		return failures;
	}

	static string Code( PicassoEffectRecipeField field ) => field is null ? "" : field.Code;

	// A value off the control's default, as code
	static string SampleCode( PicassoEffectControl control )
	{
		if ( control.Kind == PicassoEffectControl.Colour ) return PicassoEffectRecipe.Colour( "#12ab34" );
		if ( control.Kind == PicassoEffectControl.Toggle ) return PicassoEffectRecipe.Bool( control.DefaultText != "true" );
		if ( control.Kind == PicassoEffectControl.Joint ) return PicassoEffectRecipe.Choice( "Joint", "Head" );
		if ( control.Kind == PicassoEffectControl.Offset ) return PicassoEffectRecipe.Vector( 2f, -1.5f, 4f );
		if ( control.Kind == PicassoEffectControl.Shape ) return "Shapes.Heart";
		if ( control.Kind == PicassoEffectControl.Sound ) return PicassoEffectRecipe.Text( control.Choices[control.Choices.Count - 1] );
		if ( control.Kind == PicassoEffectControl.Choice ) return PicassoEffectRecipe.Choice( control.Space, control.Choices[control.Choices.Count - 1] );
		var value = control.Min + (control.Max - control.Min) * 0.25f;
		if ( control.Step > 0f ) value = (float)Math.Round( value / control.Step ) * control.Step;
		return PicassoEffectRecipe.Number( value );
	}

	static bool Builds( List<string> failures, PicassoFxLibrary library, PicassoFxCompiler compiler, string where, string source )
	{
		var program = compiler.Compile( source );
		if ( !program.IsGood )
		{
			var mistake = program.Errors[0];
			failures.Add( where + ": doesn't compile: line " + mistake.Line + ": " + mistake.Message + "\n" + source );
			return false;
		}
		var machine = new PicassoFxMachine( library, program, new PicassoFxEffect() );
		if ( !machine.Build( 30000 ) )
		{
			failures.Add( $"{where}: faults while building: {machine.Fault}" );
			return false;
		}
		return true;
	}
}
