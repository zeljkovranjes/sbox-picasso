/// <summary>
/// The reference entries (<see cref="PicassoFxDocs"/>) for batch 4 of the effect-code additions: signals between the
/// wearer's effects, wearer params, the outfit palette, fades by distance and behind walls, the light level, sprites
/// that inherit their anchor's speed, and the authoring overlay. Each has a whole example script (the docs tests
/// compile and build every one).
/// </summary>
public sealed class PicassoFxReactDocs
{
	/// <summary>Adds every entry to <paramref name="d"/>.</summary>
	public static void Add( PicassoFxDocs d )
	{
		Guides( d );
		Signals( d );
		Params( d );
		Surroundings( d );
		Fades( d );
	}

	static void E( PicassoFxDocs d, int kind, string category, string key, string signature, string summary, string example )
	{
		var dot = key.LastIndexOf( '.' );
		var name = dot >= 0 && dot < key.Length - 1 ? key.Substring( dot + 1 ) : key;
		d.Add( kind, category, key, name, signature, summary, example );
	}

	static void Guides( PicassoFxDocs d )
	{
		var start = "Start here";
		E( d, PicassoFxDoc.KindGuide, start, "Params, signals and the outfit", "Param( \"Size\", 2, 0.5, 4 )",
			"Param( name, default ) gives a knob the wearer can turn under the effect in the Effects page (a number with its range, a colour, true or false, or a choice of words); what they pick travels with the effect. Signal( \"name\" ) reaches OnSignal in every effect you wear, the next frame. Look.Palette( i ) is a colour of your outfit, World.Light how bright it is where you stand, layer.FadeNear and FadeFar fade sprites by their distance from the camera and layer.Occlude dims a layer behind walls.",
			"var size = Param( \"Size\", 2, 0.5, 4 );\nvar tint = Param( \"Colour\", Color.Cyan );\n\nvar glow = Sprite();\nglow.Size = size;\nglow.Color = tint;" );
	}

	static void Signals( PicassoFxDocs d )
	{
		var c = "Functions";
		E( d, PicassoFxDoc.KindFunction, c, "Signal", "Signal( \"name\" );",
			"Sends a signal to every effect you wear (this one too): each runs OnSignal( name ) the next frame. Signals stay on each player's own machine, made from the same events, so nothing more travels. 8 a frame at most for all your effects; a signal sent from inside OnSignal goes one step further, no more.",
			"void OnJump()\n{\n\tSignal( \"jumped\" );\n}" );
		E( d, PicassoFxDoc.KindEvent, c, "OnSignal", "void OnSignal( string name ) { }",
			"Runs when one of the effects you wear (this one too) sent Signal( name ) last frame.",
			"var flash = Sprite();\nflash.Amount = 0;\n\nvoid OnSignal( string name )\n{\n\tif ( name == \"shot\" ) flash.Emit( 20 );\n}" );
	}

	static void Params( PicassoFxDocs d )
	{
		var c = "Functions";
		E( d, PicassoFxDoc.KindFunction, c, "Param", "Param( \"Size\", 2, 0.5, 4 )",
			"A knob the wearer turns in the Effects page, under the worn effect: Param( name, number ) or Param( name, number, least, most ) for a slider, Param( name, colour ), Param( name, true ) for a toggle, or Param( name, \"word\", \"word\", \"word\" ) for a choice (the first word is the default, then the choices). Gives what the wearer picked, held to its range, else the default. Names are 1 to 16 letters, digits and spaces; 8 knobs an effect.",
			"var size = Param( \"Size\", 2, 0.5, 4 );\nvar glows = Param( \"Glow\", true );\nvar shape = Param( \"Shape\", \"Ring\", \"Ring\", \"Ball\" );\n\nvar halo = Sprite();\nhalo.Size = size;\nhalo.Off = !glows;\nif ( shape == \"Ball\" ) halo.ComesFrom = ComesFrom.Sphere;" );
	}

	static void Surroundings( PicassoFxDocs d )
	{
		var c = "Inputs";
		E( d, PicassoFxDoc.KindType, c, "Look", "Look.Palette( i )  Look.PaletteCount",
			"The colours of the wearer's outfit: their part colours, then their cosmetics' colours, each once (8 at most). Every player sees the same.",
			"var aura = Sprite();\naura.Color = Look.Palette( 0 );" );
		E( d, PicassoFxDoc.KindMethod, c, "Look.Palette", "Look.Palette( i )",
			"Colour i of the wearer's outfit (counting from 0, going round past the last); white when the outfit has no colours of its own.",
			"var aura = Sprite();\n\nvoid OnUpdate( float dt )\n{\n\taura.Color = Look.Palette( Math.Floor( t * 2 ) );\n}" );
		E( d, PicassoFxDoc.KindProperty, c, ".PaletteCount", "Look.PaletteCount",
			"How many colours the wearer's outfit has (0 to 8).",
			"var aura = Sprite();\naura.Off = Look.PaletteCount == 0;" );
		E( d, PicassoFxDoc.KindType, c, "World", "World.Light",
			"What the effect knows of where the wearer is.",
			"var eyes = Sprite();\n\nvoid OnUpdate( float dt )\n{\n\teyes.Off = World.Light > 0.3;\n}" );
		E( d, PicassoFxDoc.KindProperty, c, ".Light", "World.Light",
			"How bright it is where the wearer stands, 0 dark to 1 bright: the scene's lights by how near they are, the sun when nothing blocks it. Measured four times a second, only once a script reads it.",
			"var eyes = Sprite();\neyes.Joint = Joint.Eyes;\n\nvoid OnUpdate( float dt )\n{\n\teyes.Amount = (1 - World.Light) * 30;\n}" );
		E( d, PicassoFxDoc.KindType, c, "Debug", "Debug.Show = true;",
			"The authoring overlay, for you only and only while the code window is open: joints with their names, each layer's place and axes, emit shapes, paths and chains, where sprites hit, and a panel with what the effect uses (sprites, instructions, traces, lights, decals, milliseconds). The code window's overlay button turns it on for all your effects.",
			"Debug.Show = true;\nvar sparks = Sprite();" );
		E( d, PicassoFxDoc.KindProperty, c, "Debug.Show", "Debug.Show = true;",
			"Shows the authoring overlay for this effect while the code window is open (never to other players).",
			"Debug.Show = true;\nvar sparks = Sprite();\nsparks.Collide = true;" );
	}

	static void Fades( PicassoFxDocs d )
	{
		var c = "Layer fields";
		E( d, PicassoFxDoc.KindProperty, c, ".FadeNear", "layer.FadeNear = 40;",
			"Sprites closer to the camera than this (inches) fade out, smoothly, gone at half of it: no particles in your face. 0 (none) unless set.",
			"var dust = Sprite();\ndust.ComesFrom = ComesFrom.AroundBody;\ndust.FadeNear = 40;" );
		E( d, PicassoFxDoc.KindProperty, c, ".FadeFar", "layer.FadeFar = 600;",
			"Sprites farther from the camera than this (inches) fade out, gone a quarter farther. 0 (none) unless set.",
			"var beacon = Sprite();\nbeacon.FadeFar = 600;" );
		E( d, PicassoFxDoc.KindProperty, c, ".Occlude", "layer.Occlude = true;",
			"Dims the layer while a wall stands between the camera and its place (looked at ten times a second, eased, never popping).",
			"var halo = Draw( Shapes.Circle );\nhalo.Joint = Joint.Crown;\nhalo.Facing = Facing.Flat;\nhalo.Occlude = true;" );
	}
}
