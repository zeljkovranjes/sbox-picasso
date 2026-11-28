/// <summary>
/// The reference entries (<see cref="PicassoFxDocs"/>) for beams, afterimages, rhythms and colour modes, When and its
/// moments, sprite alignment, held keys, the events' data (Hurt, Land, Step), the wearer's face and body overlay, each
/// with a whole example script (the docs tests compile and build every one); and the texts they complete inside quotes
/// (<see cref="PicassoFxValueSets"/>: face shapes, keys, overlays, surfaces).
/// </summary>
public sealed class PicassoFxParityDocs
{
	/// <summary>Adds every entry to <paramref name="d"/>.</summary>
	public static void Add( PicassoFxDocs d )
	{
		Guides( d );
		Layers( d );
		Looks( d );
		Moments( d );
		Events( d );
		Wearer( d );
		ValueSets( d );
	}

	// One entry; its name is the key's last part
	static void E( PicassoFxDocs d, int kind, string category, string key, string signature, string summary, string example )
	{
		var dot = key.LastIndexOf( '.' );
		var name = dot >= 0 && dot < key.Length - 1 ? key.Substring( dot + 1 ) : key;
		d.Add( kind, category, key, name, signature, summary, example );
	}

	static void Guides( PicassoFxDocs d )
	{
		var start = "Start here";
		E( d, PicassoFxDoc.KindGuide, start, "Animating without code", "layer.Rhythm = Rhythm.Pulse;",
			"Most looks need no OnUpdate. Rhythm animates a layer by itself (Pulse, Flicker, Rainbow, Spin, Jiggle) at RhythmSpeed beats a second; ColorMode runs its sprites through a Palette (Rain, Cycle, Scan, Mix); When shows it only while something holds (Moving, InAir) or for ShowFor seconds after a moment (When.OnJump), with a Burst of sprites at once; FadeWithSpeed shows it as fast as its joint moves. Brightness never swings faster than 3 times a second.",
			"var ring = Sprite();\nring.ComesFrom = ComesFrom.Ring;\nring.Keep = 16;\nring.Spread = 10;\nring.Rhythm = Rhythm.Rainbow;\nring.RhythmSpeed = 0.5;\n\nvar pop = Sprite();\npop.Amount = 0;\npop.Speed = 40;\npop.When = When.OnLand;\npop.Burst = 24;" );
		E( d, PicassoFxDoc.KindGuide, start, "Beams and afterimages", "var b = Beam();  var g = Ghost();",
			"Beam() draws a band of light from its joint to its ToJoint (another joint of the same body) or, with ComesFrom.Shot, along the last shot; Size and SizeEnd are its width at each end (8 at most), Keep its points (2 to 33), Color and ColorEnd its gradient. Ghost() (or Afterimage()) leaves still copies of the wearer behind every Every seconds, fading over Lifetime (2 at most), Copies at once (4 at most); WithWeapon copies the weapon too, Shader picks the glow (Default, Rim, Dissolve, Glitter, Fire).",
			"var beam = Beam();\nbeam.Joint = Joint.LeftHand;\nbeam.ToJoint = Joint.RightHand;\nbeam.Color = Color.Cyan;\nbeam.ColorEnd = Color.Magenta;\nbeam.Size = 1;\n\nvar ghost = Ghost();\nghost.Every = 0.08;\nghost.Lifetime = 0.4;\nghost.Color = Color.Cyan;" );
		E( d, PicassoFxDoc.KindGuide, start, "The wearer's body", "Face.Set( \"smile\", 1 );  Body.Overlay = \"hologram\";",
			"An effect can change its wearer's face and lay a glow over their body, never anyone else's. Face.Set( name, amount ) eases an expression (smile, frown, surprise, angry, sad, wince, pout, kiss, puff, open) or one of the body's own face shapes towards amount (0 to 1), 8 names at most; a pose's face wins while it holds. Body.Overlay draws the body (and its cosmetics, OverlayCosmetics) again a little outside the skin: rim, hologram, dissolve, glitter, frozen, fire; OverlayColor and OverlayAmount (0 to 1) set it. One face and one overlay a player: the first effect to ask has them.",
			"void OnHurt( Hurt h )\n{\n\tFace.Set( \"wince\", 1 );\n}\n\nvoid OnUpdate( float dt )\n{\n\tif ( Face.Get( \"wince\" ) > 0 && !moving ) Face.Reset();\n}" );
		E( d, PicassoFxDoc.KindGuide, start, "Held keys", "Key.Held( \"g\" )",
			"OnKeyDown( string key ) (and OnKey) runs when a letter or number key is pressed, OnKeyUp( string key ) when it is let go; Key.Held( key ) says whether it is down now and Key.HeldFor( key ) for how many seconds. Other players see the same: presses and letting go are sent to them. A key nobody hears about for 10 seconds counts as let go.",
			"var charge = Sprite();\ncharge.Keep = 12;\ncharge.ComesFrom = ComesFrom.Ring;\n\nvoid OnUpdate( float dt )\n{\n\tcharge.Off = !Key.Held( \"g\" );\n\tcharge.Spread = 2 + Key.HeldFor( \"g\" ) * 6;\n}\n\nvoid OnKeyUp( string key )\n{\n\tif ( key == \"g\" ) charge.Emit( 30 );\n}" );
	}

	static void Layers( PicassoFxDocs d )
	{
		var layers = "Layers";
		E( d, PicassoFxDoc.KindFunction, layers, "Beam", "Beam()", "A band of light from the layer's joint to its ToJoint (or along the last shot with ComesFrom.Shot; straight out Spread inches either way without one). Size and SizeEnd are its width at each end (8 at most), Keep its points (16 unless set, 2 to 33), Color and ColorEnd its gradient. 4 beams an effect at most.",
			"var beam = Beam();\nbeam.Joint = Joint.LeftHand;\nbeam.ToJoint = Joint.RightHand;\nbeam.Color = Color.Cyan;\nbeam.ColorEnd = Color.White;\nbeam.Size = 1.5;\nbeam.SizeEnd = 0.5;" );
		E( d, PicassoFxDoc.KindFunction, layers, "Ghost", "Ghost()", "Afterimages: still copies of the wearer (posed as they were, with their cosmetics) left every Every seconds while moving (OnlyWhenMoving), each fading over Lifetime (2 at most), Copies out at once (4 at most). WithWeapon copies the weapon held; Shader picks the glow: Default, Rim, Dissolve, Glitter or Fire. One ghost layer an effect.",
			"var ghost = Ghost();\nghost.Every = 0.08;\nghost.Lifetime = 0.5;\nghost.Copies = 4;\nghost.Color = Color.Parse( \"#66ccff\" );" );
		E( d, PicassoFxDoc.KindFunction, layers, "Afterimage", "Afterimage()", "The same as Ghost(): copies of the wearer left behind as they move.",
			"var trail = Afterimage();\ntrail.Every = 0.1;\ntrail.Lifetime = 0.6;\ntrail.Shader = Shader.Rim;" );
		E( d, PicassoFxDoc.KindShape, layers, "Shapes.Slash", "Shapes.Slash( arc, width )", "A crescent arc degrees round (10 to 360), width of its radius thick at its middle (0.02 to 0.9), pointed at both ends: for sword swings and claw marks, drawn or as a sprite's Picture.",
			"var swing = Draw( Shapes.Slash( 160, 0.3 ) );\nswing.Scale = 14;\nswing.Color = Color.White;\nswing.When = When.OnShoot;\nswing.ShowFor = 0.25;" );

		var fields = "Layer fields";
		E( d, PicassoFxDoc.KindProperty, fields, ".ToJoint", "beam.ToJoint = Joint.RightHand;", "Where a beam (or a sprite layer with ComesFrom.Line) runs to: another joint of the same body. Unset: Spread inches straight out either way.",
			"var beam = Beam();\nbeam.Joint = Joint.Head;\nbeam.ToJoint = Joint.Chest;" );
		E( d, PicassoFxDoc.KindProperty, fields, ".Angle", "layer.Angle = 30;", "How wide ComesFrom.Cone opens, degrees from its middle (0 to 90).",
			"var spray = Sprite();\nspray.ComesFrom = ComesFrom.Cone;\nspray.Angle = 20;\nspray.Speed = 60;" );
		E( d, PicassoFxDoc.KindProperty, fields, ".Every", "ghost.Every = 0.1;", "Seconds between afterimages (0.1 to 2).", "var ghost = Ghost();\nghost.Every = 0.15;" );
		E( d, PicassoFxDoc.KindProperty, fields, ".OnlyWhenMoving", "ghost.OnlyWhenMoving = false;", "Whether afterimages are left only while the wearer moves (true unless set).", "var ghost = Ghost();\nghost.OnlyWhenMoving = false;\nghost.Every = 0.5;" );
		E( d, PicassoFxDoc.KindProperty, fields, ".Copies", "ghost.Copies = 3;", "How many afterimages are out at once (1 to 4); the oldest goes first.", "var ghost = Ghost();\nghost.Copies = 2;" );
		E( d, PicassoFxDoc.KindProperty, fields, ".WithWeapon", "ghost.WithWeapon = true;", "Afterimages copy the weapon held too.", "var ghost = Ghost();\nghost.WithWeapon = true;" );
		E( d, PicassoFxDoc.KindProperty, fields, ".SlashArc", "layer.SlashArc = 150;", "How far round a Picture.Slash sprite reaches, degrees (10 to 360).",
			"var cut = Sprite();\ncut.Picture = Picture.Slash;\ncut.SlashArc = 200;\ncut.Size = 12;" );
		E( d, PicassoFxDoc.KindProperty, fields, ".SlashWidth", "layer.SlashWidth = 0.25;", "How thick a Picture.Slash sprite is at its middle, a share of its size (0.02 to 0.9).",
			"var cut = Sprite();\ncut.Picture = Picture.Slash;\ncut.SlashWidth = 0.1;\ncut.Size = 12;" );
	}

	static void Looks( PicassoFxDocs d )
	{
		var looks = "Built-in animation";
		E( d, PicassoFxDoc.KindChoice, looks, "Rhythm", "Rhythm.Pulse", "A layer's own animation: Steady, Pulse, Flicker, Rainbow, Spin, Jiggle.", "var glow = Sprite();\nglow.Rhythm = Rhythm.Pulse;" );
		E( d, PicassoFxDoc.KindChoice, looks, "Rhythm.Steady", "Rhythm.Steady", "No animation (the default).", "var glow = Sprite();\nglow.Rhythm = Rhythm.Steady;" );
		E( d, PicassoFxDoc.KindChoice, looks, "Rhythm.Pulse", "Rhythm.Pulse", "Brightness and size swell and ease, at most 3 times a second.", "var glow = Sprite();\nglow.Rhythm = Rhythm.Pulse;\nglow.RhythmSpeed = 1.5;" );
		E( d, PicassoFxDoc.KindChoice, looks, "Rhythm.Flicker", "Rhythm.Flicker", "Brightness wavers like a flame or a failing bulb, eased, never strobing.", "var flame = Light();\nflame.Color = Color.Orange;\nflame.Rhythm = Rhythm.Flicker;" );
		E( d, PicassoFxDoc.KindChoice, looks, "Rhythm.Rainbow", "Rhythm.Rainbow", "The colour runs round the colour wheel (RhythmAmount: how much of it); kept sprites spread round it.", "var ring = Sprite();\nring.ComesFrom = ComesFrom.Ring;\nring.Keep = 24;\nring.Rhythm = Rhythm.Rainbow;" );
		E( d, PicassoFxDoc.KindChoice, looks, "Rhythm.Spin", "Rhythm.Spin", "The layer turns round its joint, RhythmSpeed turns a second.", "var orbit = Sprite();\norbit.Offset = new Vector3( 8, 0, 0 );\norbit.Rhythm = Rhythm.Spin;\norbit.RhythmSpeed = 0.5;" );
		E( d, PicassoFxDoc.KindChoice, looks, "Rhythm.Jiggle", "Rhythm.Jiggle", "The layer wobbles round its place, up to 3 inches at RhythmAmount 1.", "var buzz = Sprite();\nbuzz.Rhythm = Rhythm.Jiggle;" );

		E( d, PicassoFxDoc.KindChoice, looks, "ColorMode", "ColorMode.Rain", "How a layer's sprites take their colours from its Palette (or the clan tags' colours): Fixed, Rain, Cycle, Scan, Mix.", "var dots = Sprite();\ndots.ColorMode = ColorMode.Cycle;" );
		E( d, PicassoFxDoc.KindChoice, looks, "ColorMode.Fixed", "ColorMode.Fixed", "Each sprite keeps its Color to ColorEnd (the default).", "var dots = Sprite();\ndots.ColorMode = ColorMode.Fixed;" );
		E( d, PicassoFxDoc.KindChoice, looks, "ColorMode.Rain", "ColorMode.Rain", "The palette flows across the sprites like a clan tag's rainbow.", "var dots = Sprite();\ndots.Keep = 20;\ndots.ComesFrom = ComesFrom.Ring;\ndots.ColorMode = ColorMode.Rain;" );
		E( d, PicassoFxDoc.KindChoice, looks, "ColorMode.Cycle", "ColorMode.Cycle", "Every sprite steps through the palette together.", "var dots = Sprite();\ndots.ColorMode = ColorMode.Cycle;\ndots.Palette = new[] { Color.Red, Color.Yellow, Color.Blue };" );
		E( d, PicassoFxDoc.KindChoice, looks, "ColorMode.Scan", "ColorMode.Scan", "A bright band sweeps across the sprites and back.", "var dots = Sprite();\ndots.Keep = 16;\ndots.ColorMode = ColorMode.Scan;" );
		E( d, PicassoFxDoc.KindChoice, looks, "ColorMode.Mix", "ColorMode.Mix", "Each sprite takes one palette colour of its own: confetti.", "var confetti = Sprite();\nconfetti.ColorMode = ColorMode.Mix;\nconfetti.Palette = new[] { Color.Red, Color.Yellow, Color.Cyan, Color.Magenta };" );

		E( d, PicassoFxDoc.KindChoice, looks, "Align", "Align.Ground", "Which way a layer's sprites face: Camera, Swing, Ground, Facing, Outward.", "var marks = Sprite();\nmarks.Align = Align.Ground;" );
		E( d, PicassoFxDoc.KindChoice, looks, "Align.Camera", "Align.Camera", "Sprites face the camera (the default).", "var glow = Sprite();\nglow.Align = Align.Camera;" );
		E( d, PicassoFxDoc.KindChoice, looks, "Align.Swing", "Align.Swing", "Sprites stand along the way the joint is moving: slashes follow the swing.", "Effect.Joint = Joint.RightHand;\nvar cut = Sprite();\ncut.Picture = Picture.Slash;\ncut.Align = Align.Swing;" );
		E( d, PicassoFxDoc.KindChoice, looks, "Align.Ground", "Align.Ground", "Sprites lie flat, facing up.", "Effect.Joint = Joint.Ground;\nvar ring = Sprite();\nring.Align = Align.Ground;\nring.Picture = Picture.Snowflake;" );
		E( d, PicassoFxDoc.KindChoice, looks, "Align.Facing", "Align.Facing", "Sprites face the way the layer faces (its Facing).", "var shield = Sprite();\nshield.Align = Align.Facing;\nshield.Picture = Picture.Heart;" );
		E( d, PicassoFxDoc.KindChoice, looks, "Align.Outward", "Align.Outward", "Sprites face out from the layer's place.", "var burst = Sprite();\nburst.Align = Align.Outward;\nburst.ComesFrom = ComesFrom.Sphere;" );

		var fields = "Layer fields";
		E( d, PicassoFxDoc.KindProperty, fields, ".Rhythm", "layer.Rhythm = Rhythm.Pulse;", "The layer's own animation (see Rhythm).", "var glow = Sprite();\nglow.Rhythm = Rhythm.Flicker;" );
		E( d, PicassoFxDoc.KindProperty, fields, ".RhythmSpeed", "layer.RhythmSpeed = 2;", "Beats a second (0.5 to 5: 30 to 300 a minute).", "var glow = Sprite();\nglow.Rhythm = Rhythm.Pulse;\nglow.RhythmSpeed = 2;" );
		E( d, PicassoFxDoc.KindProperty, fields, ".RhythmAmount", "layer.RhythmAmount = 0.5;", "How strong the rhythm is, 0 to 1.", "var glow = Sprite();\nglow.Rhythm = Rhythm.Pulse;\nglow.RhythmAmount = 0.4;" );
		E( d, PicassoFxDoc.KindProperty, fields, ".ColorMode", "layer.ColorMode = ColorMode.Rain;", "How the sprites take their colours (see ColorMode).", "var dots = Sprite();\ndots.ColorMode = ColorMode.Mix;" );
		E( d, PicassoFxDoc.KindProperty, fields, ".Palette", "layer.Palette = new[] { Color.Red, Color.Blue };", "The colours a ColorMode uses (32 at most); without one, the clan tags' colours.", "var dots = Sprite();\ndots.ColorMode = ColorMode.Cycle;\ndots.Palette = new[] { Color.Red, Color.White, Color.Blue };" );
		E( d, PicassoFxDoc.KindProperty, fields, ".Align", "layer.Align = Align.Ground;", "Which way the sprites face (see Align).", "var marks = Sprite();\nmarks.Align = Align.Ground;" );
		E( d, PicassoFxDoc.KindProperty, fields, ".FadeWithSpeed", "layer.FadeWithSpeed = true;", "The layer shows as much as its joint moves: nothing standing still, fully at a run or a swing.", "Effect.Joint = Joint.RightHand;\nvar swish = Sprite();\nswish.FadeWithSpeed = true;" );
		E( d, PicassoFxDoc.KindProperty, fields, ".Sweep", "layer.Sweep = 180;", "Each sprite turns this many degrees over its life (-720 to 720): a slash sweeping round.", "var cut = Sprite();\ncut.Picture = Picture.Slash;\ncut.Sweep = 120;" );
	}

	static void Moments( PicassoFxDocs d )
	{
		var when = "When";
		E( d, PicassoFxDoc.KindChoice, when, "When", "When.Moving", "When a layer shows: Always; while the wearer is Moving, Grounded, InAir, Crouching, Sprinting or HoldingWeapon; or for ShowFor seconds after a moment (When.OnJump ...), with its Burst at once.", "var dust = Sprite();\ndust.When = When.Moving;" );
		var states = new List<string> { "Always", "Moving", "Grounded", "InAir", "Crouching", "Sprinting", "HoldingWeapon" };
		var stateDocs = new List<string> { "Always shows (the default).", "Shows while the wearer moves.", "Shows while they stand on the ground.", "Shows while they are in the air.", "Shows while they crouch.", "Shows while they run.", "Shows while they hold a weapon." };
		for ( int i = 0; i < states.Count; i++ )
			E( d, PicassoFxDoc.KindChoice, when, "When." + states[i], "When." + states[i], stateDocs[i], "var glow = Sprite();\nglow.When = When." + states[i] + ";" );
		var names = PicassoFxWhen.Names();
		for ( int i = PicassoFxWhen.FirstMoment; i < names.Count; i++ )
		{
			var happens = names[i].Substring( 2 );
			E( d, PicassoFxDoc.KindChoice, when, "When." + names[i], "When." + names[i],
				"A moment: shows for ShowFor seconds (half a second when neither ShowFor nor Burst is set) each time the wearer's " + happens + " happens, its Burst of sprites at once." + (names[i] == "OnFootstep" ? " On a foot it is that foot's step." : ""),
				"var pop = Sprite();\npop.Amount = 0;\npop.Speed = 30;\npop.When = When." + names[i] + ";\npop.Burst = 12;\npop.ShowFor = 0.5;" );
		}

		var fields = "Layer fields";
		E( d, PicassoFxDoc.KindProperty, fields, ".When", "layer.When = When.OnJump;", "When the layer shows (see When).", "var pop = Sprite();\npop.When = When.OnLand;\npop.Burst = 20;" );
		E( d, PicassoFxDoc.KindProperty, fields, ".Burst", "layer.Burst = 20;", "Sprites made at once when its When moment comes (64 at most).", "var pop = Sprite();\npop.Amount = 0;\npop.When = When.OnJump;\npop.Burst = 30;" );
		E( d, PicassoFxDoc.KindProperty, fields, ".ShowFor", "layer.ShowFor = 1;", "Seconds the layer shows after its When moment (60 at most).", "var flash = Light();\nflash.When = When.OnShoot;\nflash.ShowFor = 0.15;" );
	}

	static void Events( PicassoFxDocs d )
	{
		var events = "Events";
		E( d, PicassoFxDoc.KindEvent, events, "OnKeyDown", "void OnKeyDown( string key ) { }", "Runs when a letter or number key is pressed (as OnKey does); other players see it too.", "var pop = Sprite();\npop.Amount = 0;\n\nvoid OnKeyDown( string key )\n{\n\tif ( key == \"f\" ) pop.Emit( 20 );\n}" );
		E( d, PicassoFxDoc.KindEvent, events, "OnKeyUp", "void OnKeyUp( string key ) { }", "Runs when a held letter or number key is let go (or after 10 seconds without news of it).", "var pop = Sprite();\npop.Amount = 0;\n\nvoid OnKeyUp( string key )\n{\n\tpop.Emit( 10 );\n}" );
		E( d, PicassoFxDoc.KindEvent, events, "OnFootstep", "void OnFootstep( Step step ) { }", "Runs at each step while walking or running on the ground (8 a second at most): step.Foot, step.Speed, step.Surface, step.Place, step.InWater. Also OnFootstep( float foot ).", "var dust = Sprite();\ndust.Amount = 0;\ndust.Joint = Joint.Ground;\n\nvoid OnFootstep( Step step )\n{\n\tif ( step.Surface != \"water\" ) dust.Emit( 4 );\n}" );
		E( d, PicassoFxDoc.KindEvent, events, "OnImpact", "void OnImpact( float speed ) { }", "Runs when the wearer loses 400 inches a second or more of speed at once (a hard landing, hitting a wall); speed is how much.", "var shock = Sprite();\nshock.Amount = 0;\n\nvoid OnImpact( float speed )\n{\n\tshock.Emit( speed / 40 );\n}" );
		E( d, PicassoFxDoc.KindEvent, events, "OnEquip", "void OnEquip( string weapon ) { }", "Runs when a weapon is taken out, with its name.", "var glint = Sprite();\nglint.Amount = 0;\nglint.Joint = Joint.Weapon;\n\nvoid OnEquip( string weapon )\n{\n\tglint.Emit( 8 );\n}" );
		E( d, PicassoFxDoc.KindEvent, events, "OnHolster", "void OnHolster() { }", "Runs when the weapon is put away (nothing held).", "var puff = Sprite();\npuff.Amount = 0;\n\nvoid OnHolster()\n{\n\tpuff.Emit( 6 );\n}" );
		E( d, PicassoFxDoc.KindEvent, events, "OnIdle", "void OnIdle( float seconds ) { }", "Runs once when the wearer has stood still without turning for 10 seconds.", "var zz = Sprite();\nzz.Off = true;\n\nvoid OnIdle( float seconds )\n{\n\tzz.Off = false;\n}\n\nvoid OnWake()\n{\n\tzz.Off = true;\n}" );
		E( d, PicassoFxDoc.KindEvent, events, "OnWake", "void OnWake() { }", "Runs when an idle wearer moves or turns again.", "var glow = Sprite();\n\nvoid OnWake()\n{\n\tglow.Emit( 10 );\n}" );

		var data = "Event data";
		E( d, PicassoFxDoc.KindType, data, "Hurt", "void OnHurt( Hurt h ) { }", "Being hurt: h.Amount (the damage), h.Direction (the way the hit came, 1 long; zero when not known), h.Part (the body part, \"\" when not known).", "var splash = Sprite();\nsplash.Amount = 0;\n\nvoid OnHurt( Hurt h )\n{\n\tsplash.Emit( h.Amount / 5 );\n}" );
		E( d, PicassoFxDoc.KindType, data, "Step", "void OnFootstep( Step s ) { }", "A footstep: s.Foot (Joint.LeftFoot or Joint.RightFoot), s.Speed, s.Surface, s.Place, s.InWater.", "var dust = Sprite();\ndust.Amount = 0;\n\nvoid OnFootstep( Step s )\n{\n\tdust.EmitAt( s.Place, 3 );\n}" );
		E( d, PicassoFxDoc.KindType, data, "Land", "void OnLand( Land l ) { }", "A landing: l.Force (the fall speed, inches a second), l.Surface, l.Place, l.InWater. OnLand( float fallSpeed ) still works.", "var ring = Sprite();\nring.Amount = 0;\nring.ComesFrom = ComesFrom.Ring;\n\nvoid OnLand( Land l )\n{\n\tif ( l.Force > 300 ) ring.Emit( 30 );\n}" );
		E( d, PicassoFxDoc.KindProperty, data, ".Foot", "s.Foot", "The foot that stepped: Joint.LeftFoot or Joint.RightFoot.", "var dust = Sprite();\n\nvoid OnFootstep( Step s )\n{\n\tdust.Size = s.Foot == Joint.LeftFoot ? 1 : 2;\n}" );
		E( d, PicassoFxDoc.KindProperty, data, ".Surface", "s.Surface", "What a step or landing was on: concrete, dirt, grass, gravel, metal, wood, water, glass, sand, snow, tile, plastic, rubber, flesh, carpet, mud, other; \"\" when not known.", "var dust = Sprite();\n\nvoid OnFootstep( Step s )\n{\n\tdust.Off = s.Surface == \"water\";\n}" );
		E( d, PicassoFxDoc.KindProperty, data, ".Place", "s.Place", "Where the step or landing was, in the world.", "var dust = Sprite();\ndust.Amount = 0;\n\nvoid OnLand( Land l )\n{\n\tdust.EmitAt( l.Place, 10 );\n}" );
		E( d, PicassoFxDoc.KindProperty, data, ".Force", "l.Force", "How hard a landing was: the fall speed, inches a second (5000 at most).", "var ring = Sprite();\nring.Amount = 0;\n\nvoid OnLand( Land l )\n{\n\tring.Emit( l.Force / 50 );\n}" );
		E( d, PicassoFxDoc.KindProperty, data, ".InWater", "s.InWater", "Whether the step or landing was in water.", "var splash = Sprite();\nsplash.Amount = 0;\n\nvoid OnFootstep( Step s )\n{\n\tif ( s.InWater ) splash.Emit( 6 );\n}" );
	}

	static void Wearer( PicassoFxDocs d )
	{
		var body = "The wearer";
		E( d, PicassoFxDoc.KindConstant, body, "Key", "Key.Held( key )  Key.HeldFor( key )", "The keys the wearer holds: a letter a to z or a number 0 to 9.", "var glow = Sprite();\n\nvoid OnUpdate( float dt )\n{\n\tglow.Off = !Key.Held( \"g\" );\n}" );
		E( d, PicassoFxDoc.KindFunction, body, "Key.Held", "Key.Held( key )", "Whether the key is held down now (yours, or another player's as they send it).", "var glow = Sprite();\n\nvoid OnUpdate( float dt )\n{\n\tglow.Off = !Key.Held( \"g\" );\n}" );
		E( d, PicassoFxDoc.KindFunction, body, "Key.HeldFor", "Key.HeldFor( key )", "How long the key has been held, seconds; 0 when it is up.", "var glow = Sprite();\n\nvoid OnUpdate( float dt )\n{\n\tglow.Size = 1 + Key.HeldFor( \"g\" );\n}" );
		E( d, PicassoFxDoc.KindConstant, body, "Face", "Face.Set( name, amount )", "The wearer's face: Set, Get, Reset.", "Face.Set( \"smile\", 0.6 );\nvar glow = Sprite();" );
		E( d, PicassoFxDoc.KindFunction, body, "Face.Set", "Face.Set( name, amount );", "Eases a face shape towards amount (0 to 1): an expression (smile, frown, surprise, angry, sad, wince, pout, kiss, puff, open) or one of the body's own shapes. 8 names an effect at most.", "Face.Set( \"smile\", 1 );\nvar glow = Sprite();" );
		E( d, PicassoFxDoc.KindFunction, body, "Face.Get", "Face.Get( name )", "The amount set for a face shape, 0 when not set.", "var glow = Sprite();\n\nvoid OnUpdate( float dt )\n{\n\tglow.Size = 1 + Face.Get( \"smile\" );\n}" );
		E( d, PicassoFxDoc.KindFunction, body, "Face.Reset", "Face.Reset();", "Every face shape eases back to the wearer's own.", "void OnLand( float speed )\n{\n\tFace.Reset();\n}\n\nvar glow = Sprite();" );
		E( d, PicassoFxDoc.KindInput, body, "Body", "Body.Overlay = \"hologram\";", "The wearer's body: Overlay, OverlayColor, OverlayAmount, OverlayCosmetics.", "Body.Overlay = \"rim\";\nvar glow = Sprite();" );
		E( d, PicassoFxDoc.KindProperty, body, ".Overlay", "Body.Overlay = \"frozen\";", "A glow drawn over the wearer's body: rim, hologram, dissolve, glitter, frozen, fire, or \"\" for none (also Shader.Rim and the like). One a player.", "Body.Overlay = \"hologram\";\nBody.OverlayColor = Color.Cyan;" );
		E( d, PicassoFxDoc.KindProperty, body, ".OverlayColor", "Body.OverlayColor = Color.Cyan;", "The overlay's colour.", "Body.Overlay = \"rim\";\nBody.OverlayColor = Color.Parse( \"#ffaa00\" );" );
		E( d, PicassoFxDoc.KindProperty, body, ".OverlayAmount", "Body.OverlayAmount = 0.5;", "How strongly the overlay shows, 0 to 1, eased.", "Body.Overlay = \"fire\";\n\nvoid OnUpdate( float dt )\n{\n\tBody.OverlayAmount = moving ? 1 : 0.3;\n}" );
		E( d, PicassoFxDoc.KindProperty, body, ".OverlayCosmetics", "Body.OverlayCosmetics = false;", "Whether the overlay covers the wearer's cosmetics too (true unless set).", "Body.Overlay = \"glitter\";\nBody.OverlayCosmetics = false;" );
	}

	// What texts complete inside their quotes, and what "did you mean" checks against
	static void ValueSets( PicassoFxDocs d )
	{
		var v = d.Values;
		var expressions = PicassoFxFace.Expressions();
		var faceDocs = new List<string>();
		for ( int i = 0; i < expressions.Count; i++ ) faceDocs.Add( "An expression: " + PicassoFxFace.ExpressionOf( expressions[i] ) );
		var morphs = PicassoFxFace.MorphNames();
		for ( int i = expressions.Count; i < morphs.Count; i++ ) faceDocs.Add( "One of the citizen's face shapes" );
		v.Put( "faces", morphs, faceDocs );
		v.ForCall( "Face.Set", 0, "faces" );
		v.ForCall( "Face.Get", 0, "faces" );

		v.Put( "keys", PicassoFxKeys.Names(), null );
		v.ForCall( "Key.Held", 0, "keys" );
		v.ForCall( "Key.HeldFor", 0, "keys" );

		v.Put( "overlays", PicassoFxOverlay.Names(), new List<string> { "A glow round the edges", "Scan lines over a rim", "Burning away in noise", "Sparkles", "Ice and frost", "Flames licking up" } );
		v.ForMember( ".Overlay", "overlays" );

		v.Put( "surfaces", PicassoFxStep.Surfaces(), null );
		v.ForMember( ".Surface", "surfaces" );
	}
}
