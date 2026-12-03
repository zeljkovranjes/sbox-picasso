/// <summary>
/// Engine-free checks of things' own effects and rules: the design text round-trips its effect edits and rules (scripts
/// with semicolons and new lines too) and refuses bad text; every When with every Then makes a script that compiles
/// and builds; the rules do what they say on a thing (colour by speed, a sound once as a state starts, a pop above a
/// height, a moment that sticks, effects shown while active); and a script reads Thing and asks of it.
/// <see cref="Run"/> returns the failures.
/// </summary>
public static class PicassoFxThingTests
{
	public static List<string> Run()
	{
		var failures = new List<string>();
		Design( failures );
		Combinations( failures );
		Rules( failures );
		Script( failures );
		return failures;
	}

	static void Design( List<string> failures )
	{
		var edit = new PicassoFxEntityEdit();
		edit.Group = 1;
		edit.Colour = "#FF8800";
		edit.On = false;
		edit.Swap = "var a = Sprite();\na.Color = Color.Red; // a; b\\c";
		var rule = new PicassoFxThingRule();
		rule.When = PicassoFxThingRule.WhenSpeedAbove;
		rule.Value = 250.5f;
		rule.Then = PicassoFxThingRule.ThenPlayEffect;
		rule.Text = "var b = Light();\nb.Amount = 2;";
		var text = PicassoFxEntityDesign.Write( new List<PicassoFxEntityEdit> { edit }, new List<PicassoFxThingRule> { rule } );
		var edits = PicassoFxEntityDesign.Read( text );
		var rules = PicassoFxEntityDesign.ReadRules( text );
		if ( edits.Count != 1 || edits[0].Group != 1 || edits[0].Colour != "#ff8800" || edits[0].On || edits[0].Swap != edit.Swap ) failures.Add( "an effect edit should come back as written (colour in small letters): " + text );
		if ( rules.Count != 1 || rules[0].When != rule.When || rules[0].Value != 250.5f || rules[0].Then != rule.Then || rules[0].Text != rule.Text ) failures.Add( "a rule should come back as written: " + text );
		if ( PicassoFxEntityDesign.Safe( text ) != text ) failures.Add( "a written design should be safe as it is" );
		if ( PicassoFxEntityDesign.Write( new List<PicassoFxEntityEdit> { new PicassoFxEntityEdit() }, null ) != "" ) failures.Add( "an edit that changes nothing should write \"\"" );
		if ( PicassoFxEntityDesign.Safe( "fx1\n9;#ff0000;1;" ) != "" || PicassoFxEntityDesign.Safe( "fx1\n0;red;1;" ) != "" || PicassoFxEntityDesign.Safe( "nope" ) != "" ) failures.Add( "a group past 7, a colour that isn't #rrggbb or no header should be refused" );
		if ( PicassoFxEntityDesign.Safe( "fx1\n0;#00ff00;1;" + new string( 'x', PicassoFxEntityDesign.MostLength ) ) != "" ) failures.Add( "a design past the length cap should be refused" );
		var odd = PicassoFxEntityDesign.ReadRules( "fx1\nr;99;5;77;#zzzzzz;#000000;9;9;whatever" );
		if ( odd.Count != 1 || odd[0].When != PicassoFxThingRule.WhenAlways || odd[0].Then != PicassoFxThingRule.ThenColour || odd[0].Colour != "#ffffff" ) failures.Add( "unknown kinds and colours in a rule should be cleaned to Always, Colour and white" );
		var sounds = new PicassoFxThingRule();
		sounds.Then = PicassoFxThingRule.ThenPlaySound;
		sounds.Text = "sounds/../../secret.sound";
		var action = new PicassoFxThingRule();
		action.Then = PicassoFxThingRule.ThenAction;
		action.Text = "explode";
		if ( PicassoFxThingRules.Clean( sounds ).Text != "" || PicassoFxThingRules.Clean( action ).Text != "" ) failures.Add( "a sound or action that isn't one of ours should be cleaned to none" );
		if ( PicassoFxThingRules.Number( 1234.5f ) != "1234.5" || PicassoFxThingRules.Number( -0.25f ) != "-0.25" || PicassoFxThingRules.Number( 3f ) != "3" ) failures.Add( "numbers should be written with a point in any culture" );
	}

	// Every When with every Then compiles and builds
	static void Combinations( List<string> failures )
	{
		for ( int w = 0; w < PicassoFxThingRule.WhenKinds; w++ )
		{
			for ( int t = 0; t < PicassoFxThingRule.ThenKinds; t++ )
			{
				var rule = new PicassoFxThingRule();
				rule.When = w;
				rule.Value = 100f;
				rule.Then = t;
				rule.Text = t == PicassoFxThingRule.ThenPlaySound ? "zap" : t == PicassoFxThingRule.ThenAction ? "pop" : t == PicassoFxThingRule.ThenPlayEffect ? "var s = Sprite();" : t == PicassoFxThingRule.ThenColourShift ? "rainbow" : "";
				var script = PicassoFxThingRules.Script( new List<PicassoFxThingRule> { rule } );
				var machine = Built( null, script, new PicassoFxThing() );
				if ( machine is null )
				{
					failures.Add( "When " + PicassoFxThingRule.WhenNames()[w] + " then " + PicassoFxThingRule.ThenNames()[t] + " doesn't compile or build:\n" + script );
					return;
				}
				var update = machine.FunctionOf( "OnUpdate" );
				machine.ArgumentNumber( 0, 0.016 );
				if ( update < 0 || !machine.Call( update, 1, 100000 ) ) failures.Add( "When " + w + " then " + t + ": OnUpdate faulted: " + machine.Fault );
			}
		}
	}

	static void Rules( List<string> failures )
	{
		var bySpeed = new PicassoFxThingRule();
		bySpeed.Then = PicassoFxThingRule.ThenColourBySpeed;
		bySpeed.Colour = "#0000ff";
		bySpeed.Colour2 = "#ff0000";
		bySpeed.A = 0f;
		bySpeed.B = 400f;
		var active = new PicassoFxThingRule();
		active.When = PicassoFxThingRule.WhenActive;
		active.Then = PicassoFxThingRule.ThenPlaySound;
		active.Text = "zap";
		var high = new PicassoFxThingRule();
		high.When = PicassoFxThingRule.WhenHeightAbove;
		high.Value = 500f;
		high.Then = PicassoFxThingRule.ThenAction;
		high.Text = "pop";
		var shows = new PicassoFxThingRule();
		shows.When = PicassoFxThingRule.WhenActive;
		shows.Then = PicassoFxThingRule.ThenPlayEffect;
		shows.Text = "var s = Sprite();";
		var used = new PicassoFxThingRule();
		used.When = PicassoFxThingRule.WhenUsed;
		used.Then = PicassoFxThingRule.ThenEffectColour;
		used.Colour = "#00ff00";
		var rules = new List<PicassoFxThingRule> { bySpeed, active, high, shows, used };
		var thing = new PicassoFxThing();
		var prop = new PicassoFxProp();
		var machine = BuiltWith( failures, PicassoFxThingRules.Script( rules ), thing, prop );
		if ( machine is null ) return;
		var update = machine.FunctionOf( "OnUpdate" );

		thing.Speed = 400f;
		Step( machine, update );
		if ( prop.Colour.r < 0.99f || prop.Colour.b > 0.01f ) failures.Add( "colour by speed at full speed should be red: " + prop.Colour );
		thing.Speed = 0f;
		Step( machine, update );
		if ( prop.Colour.b < 0.99f || prop.Colour.r > 0.01f ) failures.Add( "colour by speed at rest should be blue: " + prop.Colour );

		var sounds = machine.Extras.Sounds;
		sounds.Clear();
		thing.Active = true;
		Step( machine, update );
		var startedSound = sounds.Pending;
		if ( !thing.Playing( 0 ) ) failures.Add( "while active, the rule's effect should show" );
		Step( machine, update );
		if ( startedSound != 1 || sounds.Pending != 1 ) failures.Add( "a sound should play once as Active starts, not every frame: " + startedSound + " then " + sounds.Pending );
		thing.Active = false;
		Step( machine, update );
		if ( thing.Playing( 0 ) ) failures.Add( "the rule's effect should hide when no longer active" );

		thing.Asked();
		thing.Ground = 600f;
		Step( machine, update );
		if ( !thing.Actions.Contains( "pop" ) ) failures.Add( "above 500 inches the balloon rule should ask for a pop" );
		thing.Asked();
		Step( machine, update );
		if ( thing.Actions.Count != 0 ) failures.Add( "the pop should be asked once, not every frame" );

		var use = machine.FunctionOf( "OnUse" );
		var version = thing.EffectVersion;
		machine.ArgumentText( 0, "ann" );
		if ( use < 0 || !machine.Call( use, 1, 10000 ) ) failures.Add( "the Used rule should make an OnUse" );
		Step( machine, update );
		if ( thing.EffectColour != "#00ff00" || thing.EffectVersion == version ) failures.Add( "after a use, its own effects should turn green and stay: " + thing.EffectColour );
		Step( machine, update );
		if ( thing.EffectColour != "#00ff00" ) failures.Add( "a moment's colour should stick" );
	}

	static void Script( List<string> failures )
	{
		var thing = new PicassoFxThing();
		thing.Kind = "thruster";
		var machine = Built( failures, "var kind = Thing.Kind;\nThing.EffectColor( Color.Red );\nThing.EffectOn( false );\nThing.Do( \"toggle\" );\nThing.Do( \"explode\" );\nEffects.Play( \"Confetti burst\", 50 );\nPrint( kind );", thing );
		if ( machine is null ) return;
		if ( thing.EffectColour != "#ff0000" || thing.EffectOn ) failures.Add( "EffectColor( Color.Red ) and EffectOn( false ) should land: " + thing.EffectColour + " " + thing.EffectOn );
		if ( thing.Actions.Count != 1 || thing.Actions[0] != "toggle" ) failures.Add( "only known actions should be asked: " + string.Join( ",", thing.Actions ) );
		if ( thing.Plays.Count != 1 || thing.PlaySeconds[0] != PicassoFxThing.MostPlaySeconds ) failures.Add( "Effects.Play should ask for the preset, held to " + PicassoFxThing.MostPlaySeconds + " s" );
		if ( machine.Printed.Count == 0 || machine.Printed[0] != "thruster" ) failures.Add( "Thing.Kind should read the kind" );
		var bad = Compiled( "Thing.Speed = 5;" );
		if ( bad is not null && bad.Build( 30000 ) ) failures.Add( "setting Thing.Speed should fault" );
	}

	static void Step( PicassoFxMachine machine, int update )
	{
		machine.ArgumentNumber( 0, 0.016 );
		machine.Call( update, 1, 100000 );
	}

	static PicassoFxMachine Compiled( string source )
	{
		var library = new PicassoFxLibrary();
		var program = new PicassoFxCompiler( library ).Compile( source );
		return program.IsGood ? new PicassoFxMachine( library, program, new PicassoFxEffect() ) : null;
	}

	static PicassoFxMachine Built( List<string> failures, string source, PicassoFxThing thing ) => BuiltWith( failures, source, thing, null );

	static PicassoFxMachine BuiltWith( List<string> failures, string source, PicassoFxThing thing, PicassoFxProp prop )
	{
		var library = new PicassoFxLibrary();
		var program = new PicassoFxCompiler( library ).Compile( source );
		if ( !program.IsGood )
		{
			if ( failures is not null ) failures.Add( "doesn't compile: " + program.Errors[0].Message + " (" + source + ")" );
			return null;
		}
		var machine = new PicassoFxMachine( library, program, new PicassoFxEffect() );
		machine.Extras.Things.Thing = thing;
		if ( prop is not null ) machine.Extras.Props.Prop = prop;
		if ( !machine.Build( 30000 ) )
		{
			if ( failures is not null ) failures.Add( "faults while building: " + machine.Fault );
			return null;
		}
		return machine;
	}
}
