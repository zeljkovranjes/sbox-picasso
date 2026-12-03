/// <summary>
/// Engine-free checks of scripts on scene props: <see cref="PicassoFxProp"/> holds every value to its range and moves its
/// version only on a real change; a script sets and reads <c>Prop.Color</c> (and <c>Tint</c>), <c>Glow</c>,
/// <c>Visible</c>, <c>Offset</c>, <c>Turn</c> and <c>Size</c> on the prop it is given; a wrong kind of value faults with
/// its line; and <c>OnUse</c>, <c>OnTouch</c> and <c>OnShot</c> are events with who did it. <see cref="Run"/> returns the
/// failures.
/// </summary>
public static class PicassoFxPropTests
{
	public static List<string> Run()
	{
		var failures = new List<string>();
		Values( failures );
		Script( failures );
		Events( failures );
		return failures;
	}

	static void Values( List<string> failures )
	{
		var p = new PicassoFxProp();
		if ( p.Moved || !p.Visible || p.Size != 1f || p.Version != 0 ) failures.Add( "a new prop should be as made" );
		p.SetColour( new Color( 1f, 0.5f, 0f, 1f ) );
		p.SetColour( new Color( 1f, 0.5f, 0f, 1f ) );
		if ( p.Version != 1 ) failures.Add( "the same colour twice should move the version once, moved " + p.Version );
		p.SetOffset( new Vector3( 300f, -300f, float.NaN ) );
		if ( p.Offset.x != PicassoFxProp.MostOffset || p.Offset.y != -PicassoFxProp.MostOffset || p.Offset.z != 0f ) failures.Add( "an offset should be held to 256 each way, NaN to 0: " + p.Offset );
		p.SetSize( 1000f );
		if ( p.Size != PicassoFxProp.MostSize ) failures.Add( "a size should be held to " + PicassoFxProp.MostSize );
		p.SetSize( float.PositiveInfinity );
		if ( p.Size != 1f ) failures.Add( "an endless size should be 1" );
		p.SetGlow( 5f );
		if ( p.Glow != 1f ) failures.Add( "a glow should be held to 1" );
		p.SetTurn( new Vector3( 0f, 450f, 0f ) );
		if ( p.Turn.y != 90f ) failures.Add( "a turn should be kept within one turn: " + p.Turn );
		if ( !p.Moved ) failures.Add( "an offset should count as moved" );
		var before = p.Version;
		p.Reset();
		if ( p.Moved || p.HasColour || p.Glow != 0f || p.Version == before ) failures.Add( "Reset should put everything back and move the version" );
	}

	static void Script( List<string> failures )
	{
		var source = "Prop.Color = Color.Red;\nProp.Glow = 0.5;\nProp.Visible = false;\nProp.Offset = new Vector3( 0, 0, 500 );\nProp.Turn = new Vector3( 0, 90, 0 );\nProp.Size = 2;\n"
			+ "var used = 0;\nvoid OnUse( string who )\n{\n\tused = used + 1;\n\tProp.Visible = who == \"ann\";\n\tProp.Tint = Color.Blue;\n\tProp.Size = Prop.Size + 1;\n}";
		var prop = new PicassoFxProp();
		var machine = Built( failures, source, prop );
		if ( machine is null ) return;
		if ( prop.Colour.r != 1f || prop.Colour.g != 0f || prop.Glow != 0.5f || prop.Visible || prop.Offset.z != PicassoFxProp.MostOffset || prop.Turn.y != 90f || prop.Size != 2f )
			failures.Add( "the script's Prop values didn't land: colour " + prop.Colour + ", glow " + prop.Glow + ", offset " + prop.Offset + ", size " + prop.Size );
		var use = machine.FunctionOf( "OnUse" );
		if ( use < 0 )
		{
			failures.Add( "OnUse isn't a function of the script" );
			return;
		}
		machine.ArgumentText( 0, "ann" );
		if ( !machine.Call( use, 1, 2000 ) ) failures.Add( "OnUse faulted: " + machine.Fault );
		if ( !prop.Visible || prop.Colour.b != 1f || prop.Size != 3f ) failures.Add( "OnUse( \"ann\" ) should show the prop, tint it blue and grow it to 3" );

		var wrong = Built( null, "Prop.Visible = 3;", new PicassoFxProp() );
		if ( wrong is not null ) failures.Add( "Prop.Visible = 3 should fault" );

		// Run anywhere else, a script still gets a prop (nothing draws it)
		if ( Built( failures, "Prop.Glow = 1;", null ) is null ) failures.Add( "a script on no prop should still run" );
	}

	// The script compiled and built on prop (null: the machine's own), or null when it didn't (said in failures when given)
	static PicassoFxMachine Built( List<string> failures, string source, PicassoFxProp prop )
	{
		var library = new PicassoFxLibrary();
		var program = new PicassoFxCompiler( library ).Compile( source );
		if ( !program.IsGood )
		{
			if ( failures is not null ) failures.Add( "doesn't compile: " + program.Errors[0].Message + " (" + source + ")" );
			return null;
		}
		var machine = new PicassoFxMachine( library, program, new PicassoFxEffect() );
		if ( prop is not null ) machine.Extras.Props.Prop = prop;
		if ( !machine.Build( 30000 ) )
		{
			if ( failures is not null ) failures.Add( "faults while building: " + machine.Fault );
			return null;
		}
		return machine;
	}

	static void Events( List<string> failures )
	{
		var library = new PicassoFxLibrary();
		foreach ( var name in new List<string> { "OnUse", "OnTouch", "OnShot" } )
		{
			if ( !library.Events.ContainsKey( name ) || library.Events[name] != 1 ) failures.Add( name + " should be an event taking who" );
		}
		if ( PicassoFxEvent.FunctionOf( PicassoFxEvent.Use ) != "OnUse" || PicassoFxEvent.FunctionOf( PicassoFxEvent.Touch ) != "OnTouch" || PicassoFxEvent.FunctionOf( PicassoFxEvent.Shot ) != "OnShot" )
			failures.Add( "the prop events' functions are misnamed" );
		if ( PicassoEffectsNetLimits.Relayed( PicassoFxEvent.Use ) || PicassoEffectsNetLimits.Relayed( PicassoFxEvent.Shot ) )
			failures.Add( "prop events must not travel in a player's effect events" );
	}
}
