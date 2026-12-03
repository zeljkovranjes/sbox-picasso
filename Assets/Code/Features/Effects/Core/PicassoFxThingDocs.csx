/// <summary>
/// The reference entries (<see cref="PicassoFxDocs"/>) for scripts on things (a thruster, a balloon, any prop): the
/// input <c>Thing</c> and its members, <c>Effects.Play</c>, and a guide. Each has a whole example script (the docs
/// tests compile and build every one).
/// </summary>
public sealed class PicassoFxThingDocs
{
	public static void Add( PicassoFxDocs d )
	{
		var c = "Things";
		E( d, PicassoFxDoc.KindGuide, c, "Things that react", "Prop.Color = Color.Lerp( Color.Blue, Color.Red, Thing.Speed / 600 );",
			"A script on a thing (a thruster, a wheel, a balloon, any prop in a scene) reads it through Thing: how fast it goes, whether it is on, how high it is, how long it has been around. It changes how the thing looks with Prop, its own flame or glow with Thing.EffectColor and Thing.EffectOn, and what it does with Thing.Do (a balloon pops, a thruster or hoverball turns on or off, a lamp toggles, a wheel brakes: only on your own things). The rules in the thing's editor (When ... then ...) are made into a script like this.",
			"void OnUpdate( float dt )\n{\n\tProp.Color = Color.Lerp( Color.Blue, Color.Red, Math.Clamp( Thing.Speed / 600, 0, 1 ) );\n\tif ( Thing.Ground > 2000 ) Thing.Do( \"pop\" );\n}" );
		E( d, PicassoFxDoc.KindInput, c, "Thing", "Thing.Speed  Thing.Active  Thing.Kind  Thing.Height  Thing.Ground  Thing.Alive",
			"The thing this script runs on: Speed (inches a second), Active (a thruster firing, a wheel turning, a hoverball or lamp on, a button held), Kind (\"thruster\", \"balloon\", \"wheel\", \"hoverball\", \"lamp\", \"button\", \"emitter\", \"prop\" or \"\"), Height (its height in the world), Ground (how high over what is under it) and Alive (seconds since it appeared). Anywhere else it is still, off and of no kind.",
			"void OnUpdate( float dt )\n{\n\tProp.Glow = Thing.Active ? 1 : 0;\n}" );
		E( d, PicassoFxDoc.KindProperty, c, ".Active", "Thing.Active",
			"Whether the thing is on in the game's own way: a thruster firing, a wheel turning, a hoverball or a lamp on, a button held, an emitter emitting. False for anything else.",
			"void OnUpdate( float dt )\n{\n\tProp.Color = Thing.Active ? Color.Orange : Color.White;\n}" );
		E( d, PicassoFxDoc.KindProperty, c, ".Height", "Thing.Height",
			"The thing's height in the world (inches, its position's up).",
			"void OnUpdate( float dt )\n{\n\tProp.Glow = Math.Clamp( Thing.Height / 1000, 0, 1 );\n}" );
		E( d, PicassoFxDoc.KindProperty, c, ".Ground", "Thing.Ground",
			"How high the thing is over what is under it (inches), looked at four times a second.",
			"void OnUpdate( float dt )\n{\n\tif ( Thing.Ground > 1500 ) Thing.Do( \"pop\" );\n}" );
		E( d, PicassoFxDoc.KindProperty, c, ".Alive", "Thing.Alive",
			"Seconds since the thing appeared here.",
			"void OnUpdate( float dt )\n{\n\tProp.Visible = Thing.Alive < 60;\n}" );
		E( d, PicassoFxDoc.KindMethod, c, ".EffectColor", "Thing.EffectColor( Color.Cyan );",
			"Colours the thing's own effects (a thruster's flame and light, a hoverball's glow) in one colour; \"\" gives them their own colours back. Ten changes a second at most.",
			"void OnUpdate( float dt )\n{\n\tThing.EffectColor( Color.FromHsv( t * 60, 1, 1 ) );\n}" );
		E( d, PicassoFxDoc.KindMethod, c, ".EffectColour", "Thing.EffectColour( Color.Cyan );",
			"The same as Thing.EffectColor.",
			"Thing.EffectColour( Color.Green );" );
		E( d, PicassoFxDoc.KindMethod, c, ".EffectOn", "Thing.EffectOn( false );",
			"Shows (true) or hides (false) the thing's own effects.",
			"void OnUpdate( float dt )\n{\n\tThing.EffectOn( Thing.Speed > 50 );\n}" );
		E( d, PicassoFxDoc.KindMethod, c, ".Do", "Thing.Do( \"pop\" );",
			"Makes the thing do one of its own actions, when it has it: \"pop\" (a balloon, the game's way), \"on\", \"off\" and \"toggle\" (a thruster's thrust, a hoverball, a lamp), \"brake\" (a wheel). Only things you spawned; pops and thrust happen once, for everyone.",
			"void OnUse( string who )\n{\n\tThing.Do( \"toggle\" );\n}" );
		E( d, PicassoFxDoc.KindMethod, c, ".Play", "Thing.Play( index, on );",
			"Shows or hides one of the effects the thing's rules play (their order in the rules, from 0). The rules use it; a script of your own rarely needs it.",
			"Thing.Play( 0, true );" );
		E( d, PicassoFxDoc.KindType, c, "Effects", "Effects.Play( \"Sparks\", 2 );",
			"Effects played on a thing for a while.",
			"void OnUse( string who )\n{\n\tEffects.Play( \"Confetti burst\", 2 );\n}" );
		E( d, PicassoFxDoc.KindFunction, c, "Effects.Play", "Effects.Play( preset[, seconds] )",
			"Plays a preset effect by its name on the thing for a while (2 seconds, at most 10). Two at once at most.",
			"void OnShot( string who )\n{\n\tEffects.Play( \"Confetti burst\", 1.5 );\n}" );
	}

	static void E( PicassoFxDocs d, int kind, string category, string key, string signature, string summary, string example )
	{
		var dot = key.LastIndexOf( '.' );
		var name = dot >= 0 && dot < key.Length - 1 ? key.Substring( dot + 1 ) : key;
		d.Add( kind, category, key, name, signature, summary, example );
	}
}
