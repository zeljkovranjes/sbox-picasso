/// <summary>
/// The reference entries (<see cref="PicassoFxDocs"/>) for batch 3 of the effect-code additions: the shared beat,
/// pixel pictures, mirror and radial copies, blending, sprite lights, emotes, aim, morphing shapes and the body's
/// dissolve. Each has a whole example script (the docs tests compile and build every one).
/// </summary>
public sealed class PicassoFxShowDocs
{
	/// <summary>Adds every entry to <paramref name="d"/>.</summary>
	public static void Add( PicassoFxDocs d )
	{
		Guides( d );
		Beats( d );
		Pictures( d );
		Wearer( d );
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
		E( d, PicassoFxDoc.KindGuide, start, "Beat, copies and pictures", "Beat.Phase()",
			"Beat.Phase() goes from 0 to 1 over each beat and OnBeat runs on each new one, on a clock every player shares, so a pulse lands at the same moment on every screen (Beat.Tempo( 128 ) sets the beats a minute). A sprite layer's Mirror and Radial draw each sprite again mirrored or turned round its middle (8 copies together at most); Blend picks how it adds to the world; Lights hangs up to 4 lights on its sprites. Pixels( \"..8..\", \".888.\" ) is a pixel picture for Picture.",
			"Beat.Tempo( 120 );\nvar ring = Sprite();\nring.Keep = 6;\nring.ComesFrom = ComesFrom.Ring;\nring.Spread = 14;\nring.Radial = 4;\n\nvoid OnUpdate( float dt )\n{\n\tring.Size = 1 + (1 - Beat.Phase()) * 2;\n}" );
	}

	static void Beats( PicassoFxDocs d )
	{
		var c = "Beat";
		E( d, PicassoFxDoc.KindType, c, "Beat", "Beat.Phase()  Beat.Count()  Beat.Tempo( bpm )",
			"A beat on the clock every player in the game shares: Phase() is how far through the beat it is (0 to 1), Count() how many whole beats the clock has had, Tempo( bpm ) sets the beats a minute (30 to 300; 120 unless set). OnBeat runs on each new beat.",
			"var glow = Sprite();\n\nvoid OnUpdate( float dt )\n{\n\tglow.Size = 1 + Beat.Phase();\n}" );
		E( d, PicassoFxDoc.KindFunction, c, "Beat.Tempo", "Beat.Tempo( bpm )", "Sets the effect's beats a minute, 30 to 300 (120 unless set).",
			"Beat.Tempo( 90 );\nvar glow = Sprite();" );
		E( d, PicassoFxDoc.KindFunction, c, "Beat.Phase", "Beat.Phase()", "How far through the current beat the shared clock is, from 0 at the beat to almost 1 just before the next.",
			"var glow = Sprite();\n\nvoid OnUpdate( float dt )\n{\n\tglow.Alpha = 1 - Beat.Phase();\n}" );
		E( d, PicassoFxDoc.KindFunction, c, "Beat.Count", "Beat.Count()", "How many whole beats the shared clock has had: the same number on every screen at the same moment.",
			"var glow = Sprite();\n\nvoid OnUpdate( float dt )\n{\n\tglow.Color = Beat.Count() % 2 == 0 ? Color.Cyan : Color.Magenta;\n}" );
		E( d, PicassoFxDoc.KindEvent, c, "OnBeat", "void OnBeat( float beat ) { }", "Runs on each new beat of the effect's tempo (once a frame at most, never catching up), with the beat's count.",
			"Beat.Tempo( 128 );\nvar pop = Sprite();\npop.Amount = 0;\n\nvoid OnBeat( float beat )\n{\n\tpop.Emit( beat % 4 == 0 ? 20 : 6 );\n}" );
	}

	static void Pictures( PicassoFxDocs d )
	{
		var c = "Copies and pictures";
		E( d, PicassoFxDoc.KindFunction, c, "Pixels", "Pixels( row, row, ... )",
			"A pixel picture for a sprite layer's Picture: each text is a row from the top, each character a pixel: 0 to 9 and a to f are 16 colours (0 black, 1 navy, 2 plum, 3 green, 4 brown, 5 slate, 6 silver, 7 white, 8 red, 9 orange, a yellow, b lime, c sky, d lavender, e pink, f peach), anything else clear. 32 by 32 at most; an effect makes 4 different ones at most. The sprite's Color tints it (white keeps its colours).",
			"var hearts = Sprite();\nhearts.Picture = Pixels(\n\t\".88.88.\",\n\t\"8888888\",\n\t\"8888888\",\n\t\".88888.\",\n\t\"..888..\",\n\t\"...8...\" );\nhearts.Size = 3;\nhearts.Gravity = -20;" );
		PicassoFxDoc mirror = d.Find( ".Mirror" );
		if ( mirror is not null )
		{
			mirror.Signature = "layer.Mirror = true;  shape.Mirror();";
			mirror.Summary = "On a sprite layer: each sprite is drawn again mirrored left to right across the layer's middle (with Radial, 8 copies together at most; each copy counts as a sprite). On a shape: Mirror() adds its strokes again mirrored left to right.";
			mirror.Example = "var wings = Sprite();\nwings.ComesFrom = ComesFrom.Sphere;\nwings.Spread = 6;\nwings.Offset = new Vector3( 10, 0, 0 );\nwings.Mirror = true;\n\nvar s = Shape();\ns.Line( new Vector3( 0, 0, 0 ), new Vector3( 4, 4, 0 ) );\ns.Mirror();";
		}
		E( d, PicassoFxDoc.KindProperty, c, ".Radial", "layer.Radial = 6;", "Draws each sprite this many times turned evenly round the way the layer faces (Facing.Up circles the body). 8 at most, 4 with Mirror; each copy counts as a sprite.",
			"var petals = Sprite();\npetals.Facing = Facing.Up;\npetals.Offset = new Vector3( 0, 0, 12 );\npetals.Radial = 6;\npetals.Speed = 10;" );
		E( d, PicassoFxDoc.KindProperty, c, ".Blend", "layer.Blend = Blend.Additive;", "How a sprite or trail layer adds to what is behind it: Blend.Additive glows (light on light), Blend.Alpha covers like paint, Blend.Opaque draws solid sprites. Unless set: additive, or Alpha when the layer is Solid.",
			"var smoke = Sprite();\nsmoke.Color = Color.Gray;\nsmoke.Blend = Blend.Alpha;" );
		E( d, PicassoFxDoc.KindType, c, "Blend", "Blend.Additive  Blend.Alpha  Blend.Opaque", "The ways a layer's sprites add to what is behind them (layer.Blend).",
			"var glow = Sprite();\nglow.Blend = Blend.Additive;" );
		E( d, PicassoFxDoc.KindChoice, c, "Blend.Additive", "Blend.Additive", "Blend: adds its light to what is behind (glows; black shows nothing).",
			"var glow = Sprite();\nglow.Blend = Blend.Additive;" );
		E( d, PicassoFxDoc.KindChoice, c, "Blend.Alpha", "Blend.Alpha", "Blend: covers what is behind by its alpha, as paint does (dark colours show).",
			"var soot = Sprite();\nsoot.Color = Color.Black;\nsoot.Blend = Blend.Alpha;" );
		E( d, PicassoFxDoc.KindChoice, c, "Blend.Opaque", "Blend.Opaque", "Blend: solid sprites, no see-through (sprite layers drawn with the Default shader; others draw as Alpha).",
			"var confetti = Sprite();\nconfetti.Blend = Blend.Opaque;\nconfetti.Picture = Picture.Snowflake;" );
		E( d, PicassoFxDoc.KindProperty, c, ".Lights", "layer.Lights = 2;", "Hangs up to 4 small lights on a sprite layer's sprites (spread over them), in their colours, brighter the more opaque they are, and as wide as 8 sprite sizes (200 inches at most). Each takes one of the player's lights.",
			"var embers = Sprite();\nembers.Color = Color.Orange;\nembers.Lights = 2;" );
		E( d, PicassoFxDoc.KindMethod, c, ".Morph", "shape.Morph( from, to, amount );",
			"Makes the shape a blend of two others: 0 is all from, 1 all to. Both are walked along their outlines, so any two shapes blend. Rebuilt at most once a frame.",
			"var sigil = Shape();\nvar circle = Shapes.Circle;\nvar star = Shapes.Star5;\nsigil.Morph( circle, star, 0.5 );\nvar line = Draw( sigil );\n\nvoid OnUpdate( float dt )\n{\n\tsigil.Morph( circle, star, 0.5 + 0.5 * Math.Sin( t * 2 ) );\n}" );
	}

	static void Wearer( PicassoFxDocs d )
	{
		var c = "Inputs";
		E( d, PicassoFxDoc.KindProperty, c, ".Emote", "Player.Emote", "The emote the wearer plays from the emote wheel now (its name, like \"wave\"), \"\" when none. Every player sees the same.",
			"var hearts = Sprite();\n\nvoid OnUpdate( float dt )\n{\n\thearts.Off = Player.Emote == \"\";\n}" );
		E( d, PicassoFxDoc.KindEvent, c, "OnEmote", "void OnEmote( string name ) { }", "Runs when the wearer starts an emote (with its name) and when it ends (with \"\").",
			"var pop = Sprite();\npop.Amount = 0;\n\nvoid OnEmote( string name )\n{\n\tif ( name != \"\" ) pop.Emit( 30 );\n}" );
		E( d, PicassoFxDoc.KindProperty, c, ".AimDirection", "Player.AimDirection", "Which way the wearer aims (length 1): where their eyes and weapon point.",
			"var pointer = Sprite();\npointer.Joint = Joint.Head;\n\nvoid OnUpdate( float dt )\n{\n\tpointer.Offset = Player.AimDirection * 20;\n}" );
		E( d, PicassoFxDoc.KindProperty, c, ".AimPoint", "Player.AimPoint", "Where the wearer aims: the first wall or floor along their aim (8,192 inches at most; that far when nothing is there). Looked at once a frame for you, ten times a second for others.",
			"var dot = Sprite();\ndot.Amount = 0;\ndot.Keep = 1;\n\nvoid OnUpdate( float dt )\n{\n\tdot.EmitAt( Player.AimPoint, 1 );\n}" );
	}

	static void Fades( PicassoFxDocs d )
	{
		var c = "Body";
		E( d, PicassoFxDoc.KindMethod, c, ".Dissolve", "Body.Dissolve( seconds );",
			"Dissolves the wearer's body: a glowing silhouette in the body overlay's colour covers it, the body goes, and the silhouette burns away (1 second unless given; 0.1 to 3). The body stays gone until Body.Materialise() or the effect is taken off.",
			"void OnCrouch()\n{\n\tBody.Dissolve( 1.5 );\n}\n\nvoid OnUncrouch()\n{\n\tBody.Materialise( 1 );\n}" );
		E( d, PicassoFxDoc.KindMethod, c, ".Materialise", "Body.Materialise( seconds );",
			"Brings a dissolved body back: the glowing silhouette builds up, the body comes, the glow fades off it (1 second unless given; 0.1 to 3).",
			"void OnRespawn()\n{\n\tBody.Dissolve( 0.1 );\n\tAfter( 0.2, Back );\n}\n\nvoid Back()\n{\n\tBody.Materialise( 2 );\n}" );
		E( d, PicassoFxDoc.KindMethod, c, ".Materialize", "Body.Materialize( seconds );", "The same as Body.Materialise.",
			"void OnJump()\n{\n\tBody.Materialize( 0.5 );\n}" );
	}
}
