/// <summary>
/// Engine-free checks of the Plays picker (<see cref="PicassoFxTrigger"/>): every event and mode writes a block that
/// compiles and builds on a script, reads back the same, a block edited by hand reads as the code's own, always takes
/// the block out, and a script answering the event itself is told. <see cref="Run"/> returns the failures.
/// </summary>
public static class PicassoFxTriggerTests
{
	const string Script = "Effect.Name = \"Glow\";\nvar glow = Sprite();\nglow.Amount = 20;\n";

	public static List<string> Run()
	{
		var failures = new List<string>();
		var library = new PicassoFxLibrary();
		var compiler = new PicassoFxCompiler( library );
		var modes = new List<string> { PicassoFxTrigger.Once, PicassoFxTrigger.For, PicassoFxTrigger.Toggle };

		var trigger = new PicassoFxTrigger();
		foreach ( var happens in trigger.Events )
		{
			foreach ( var mode in modes )
			{
				// "While" events have no mode, seconds or skin change
				var lasting = trigger.IsWhile( happens );
				var t = new PicassoFxTrigger();
				t.Event = happens;
				t.Mode = mode;
				t.Seconds = 1.5f;
				t.HurtPart = happens == "hurt" ? "head" : "";
				t.Key = "h";
				t.SkinPart = mode == PicassoFxTrigger.For && !lasting ? "torso" : "";
				t.SkinForGood = false;
				var source = t.Write( Script );

				var program = compiler.Compile( source );
				if ( !program.IsGood )
				{
					failures.Add( $"{happens}/{mode}: doesn't compile: {program.Errors[0]}\n{source}" );
					continue;
				}
				var machine = new PicassoFxMachine( library, program, new PicassoFxEffect() );
				if ( !machine.Build( 30000 ) ) failures.Add( $"{happens}/{mode}: faults while building: {machine.Fault}" );

				var back = new PicassoFxTrigger();
				if ( !back.Read( source ) ) failures.Add( $"{happens}/{mode}: doesn't read back as the picker's" );
				else if ( back.Event != happens || (happens != PicassoFxTrigger.Always && !lasting && back.Mode != mode) ) failures.Add( $"{happens}/{mode}: read back as {back.Event}/{back.Mode}" );
				else if ( happens == "hurt" && back.HurtPart != "head" ) failures.Add( "hurt: the part didn't read back" );
				else if ( happens == "key" && back.Key != "h" ) failures.Add( "key: the key didn't read back" );
				else if ( mode == PicassoFxTrigger.For && happens != PicassoFxTrigger.Always && !lasting && (back.SkinPart != "torso" || back.Seconds != 1.5f || back.SkinForGood) ) failures.Add( $"{happens}: the skin change or seconds didn't read back" );

				// Writing it again changes nothing; always takes the block out
				if ( back.Write( source ) != source ) failures.Add( $"{happens}/{mode}: writing it again changed the script" );
				var always = new PicassoFxTrigger();
				if ( always.Write( source ) != Script ) failures.Add( $"{happens}/{mode}: Always didn't give the script back" );
			}
		}

		// A block changed by hand is the code's
		var jump = new PicassoFxTrigger();
		jump.Event = "jump";
		var written = jump.Write( Script );
		var edited = written.Replace( "Effect.PlayOnce();", "Effect.PlayOnce();\n\tglow.Emit( 5 );" );
		if ( new PicassoFxTrigger().Read( edited ) ) failures.Add( "A block edited by hand still reads as the picker's" );

		// A script answering the event itself
		var own = Script + "\nvoid OnJump()\n{\n\tglow.Emit( 10 );\n}\n";
		if ( !jump.AnsweredInCode( own, "jump" ) ) failures.Add( "A script's own OnJump isn't noticed" );
		if ( jump.AnsweredInCode( written, "jump" ) ) failures.Add( "The picker's own OnJump counts as the script's" );

		return failures;
	}
}
