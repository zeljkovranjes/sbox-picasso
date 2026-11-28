/// <summary>
/// The reference entries (<see cref="PicassoFxDocs"/>) for batch 2 of the effect-code additions: sprites from the
/// wearer's surfaces, trails, connecting lines, spring chains, paths, timers and sequences, synced random numbers,
/// counters kept between events, the ground's surface, nearby players and 3D text. Each has a whole example script
/// (the docs tests compile and build every one); completion and hover read them like the rest.
/// </summary>
public sealed class PicassoFxMotionDocs
{
	/// <summary>Adds every entry to <paramref name="d"/>.</summary>
	public static void Add( PicassoFxDocs d )
	{
		Guides( d );
		Motion( d );
		Chains( d );
		Timing( d );
		Senses( d );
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
		E( d, PicassoFxDoc.KindGuide, start, "Trails, lines, chains and paths", "sparks.Trail = 0.4;",
			"A sprite layer's Trail gives each of its sprites a fading tail (seconds long), Connect joins sprites closer than that many inches with lines, and Path sends them round a shape (Shapes.Heart) at PathSpeed laps a second. Chain( joint, segments, length ) hangs a springy line from a joint, a tail or a ribbon that swings as you move; its Tip is a joint other layers can sit on. ComesFrom.Body, Cosmetics and Weapon make sprites on your own skin, clothes or weapon.",
			"var comets = Sprite();\ncomets.Speed = 60;\ncomets.Trail = 0.4;\n\nvar stars = Sprite();\nstars.Keep = 12;\nstars.ComesFrom = ComesFrom.Sphere;\nstars.Spread = 20;\nstars.Connect = 14;\n\nvar tail = Chain( Joint.Hips, 8, 3 );\ntail.Direction = new Vector3( -1, 0, -0.5 );" );
		E( d, PicassoFxDoc.KindGuide, start, "Timers, counters and synced random", "After( 2, Calm );",
			"After( seconds, F ) runs F once later, Every( seconds, F ) again and again (0.05 s at the shortest); both give a timer you can Cancel(). Sequence() runs steps one after another (Then( seconds, F ), Start(), Loop). Names declared at the top of the script keep their values between events for as long as the effect is worn, so a var streak = 0; counts kills; taking the effect off and on starts them again. Random.Range and Random.Next give numbers that are the same on every player's screen for the same event: the third shot sprays the same way everywhere. A script has 16 timers waiting at most.",
			"var streak = 0;\nvar fire = Sprite();\nfire.Amount = 0;\n\nvoid OnKill()\n{\n\tstreak = streak + 1;\n\tfire.Amount = streak * 10;\n\tAfter( 5, Calm );\n}\n\nvoid Calm()\n{\n\tstreak = 0;\n\tfire.Amount = 0;\n}" );
		E( d, PicassoFxDoc.KindGuide, start, "Texts", "Text( \"x3\", place );",
			"Text( \"words\", place ) pops a short text in the world that rises and fades; a layer's Text shows one at its place, as long as it is set. Texts are 10 characters at most and each player shows 10 at once. Every machine checks a text against the same word and link rules before showing it, here and now (nothing is sent anywhere); a text that fails never shows. Numbers always show.",
			"var label = Sprite();\nlabel.Amount = 0;\nlabel.Joint = Joint.Crown;\nlabel.Text = \"x3\";\nlabel.Size = 6;\nlabel.Color = Color.Orange;" );
	}

	static void Motion( PicassoFxDocs d )
	{
		var c = "Trails and paths";
		E( d, PicassoFxDoc.KindProperty, c, ".Trail", "layer.Trail = 0.5;", "Each sprite leaves a tail that fades over this many seconds (2 at most; 0 for none), as thick as half the sprite, in its colour. 16 sprites of a layer are trailed at most, 8 points each.",
			"var comets = Sprite();\ncomets.Speed = 80;\ncomets.Gravity = 100;\ncomets.Trail = 0.5;" );
		E( d, PicassoFxDoc.KindProperty, c, ".Connect", "layer.Connect = 16;", "Joins the layer's sprites closer than this many inches (96 at most; scaled with the body) with thin lines that fade as they part, Width thick. The first 32 sprites are looked at, 48 lines a layer.",
			"var stars = Sprite();\nstars.Keep = 10;\nstars.ComesFrom = ComesFrom.Sphere;\nstars.Spread = 18;\nstars.Connect = 16;\nstars.Width = 0.2;" );
		E( d, PicassoFxDoc.KindProperty, c, ".Path", "layer.Path = Shapes.Heart;", "Sends the layer's sprites round a path: a shape's outline (Spread inches across, as a formation) or a list of places in inches (x right, y up, z out from the joint), 64 points and 256 inches from the joint at most. Each sprite rides at PathSpeed; PathOffset spreads them along it.",
			"var orbit = Sprite();\norbit.Path = Shapes.Heart;\norbit.Spread = 12;\norbit.PathSpeed = 0.3;\norbit.Lifetime = 3;" );
		E( d, PicassoFxDoc.KindProperty, c, ".PathSpeed", "layer.PathSpeed = 0.5;", "How many times a second a sprite goes round its Path (negative: the other way; 4 at most). 0.25 unless set.",
			"var orbit = Sprite();\norbit.Path = Shapes.Circle;\norbit.PathSpeed = -0.5;" );
		E( d, PicassoFxDoc.KindProperty, c, ".PathOffset", "layer.PathOffset = 1;", "How spread out along the Path sprites start, 0 (all at its start) to 1 (anywhere on it).",
			"var orbit = Sprite();\norbit.Path = Shapes.Star5;\norbit.PathOffset = 1;\norbit.Keep = 20;" );
		PicassoFxDoc skin = d.Find( "ComesFrom.Body" );
		if ( skin is not null )
		{
			skin.Summary = "ComesFrom: on your own skin, out from it, as your body stands now (another player's appear a moment after their model is first seen).";
			skin.Example = "var flames = Sprite();\nflames.ComesFrom = ComesFrom.Body;\nflames.Gravity = -60;\nflames.Speed = 4;";
		}
		var worn = d.Find( "ComesFrom.Cosmetics" );
		if ( worn is not null )
		{
			worn.Summary = "ComesFrom: on the cosmetics you wear (bone-merged clothes and hats), out from them.";
			worn.Example = "var glitter = Sprite();\nglitter.ComesFrom = ComesFrom.Cosmetics;\nglitter.Size = 0.4;";
		}
		var held = d.Find( "ComesFrom.Weapon" );
		if ( held is not null )
		{
			held.Summary = "ComesFrom: on the weapon you hold, out from it (none while you hold nothing).";
			held.Example = "var frost = Sprite();\nfrost.ComesFrom = ComesFrom.Weapon;\nfrost.Color = Color.Cyan;";
		}
	}

	static void Chains( PicassoFxDocs d )
	{
		var c = "Chains";
		E( d, PicassoFxDoc.KindFunction, c, "Chain", "Chain( joint, segments, length )", "A springy line hanging from a joint of the body: segments pieces (16 at most) length inches each (24 at most). It swings as you move and settles the same at any frame rate. Set Color, ColorEnd, Width, WidthEnd, Stiffness, Damping, Gravity, Direction; its Tip is a joint for other layers. 4 chains an effect.",
			"var tail = Chain( Joint.Hips, 10, 2.5 );\ntail.Direction = new Vector3( -1, 0, -0.4 );\ntail.Color = Color.Orange;\ntail.ColorEnd = Color.White;\ntail.Width = 3;\ntail.WidthEnd = 1;" );
		E( d, PicassoFxDoc.KindProperty, c, ".Tip", "chain.Tip", "The chain's free end as a joint: layer.Joint = tail.Tip; puts a layer there (read only).",
			"var tail = Chain( Joint.Hips, 8, 3 );\nvar glow = Sprite();\nglow.Joint = tail.Tip;" );
		E( d, PicassoFxDoc.KindProperty, c, ".End", "chain.End", "Where the chain's free end is now, in the world (read only).",
			"var tail = Chain( Joint.Hips, 8, 3 );\nvar sparks = Sprite();\nsparks.Amount = 0;\n\nvoid OnJump()\n{\n\tsparks.EmitAt( tail.End, 6 );\n}" );
		E( d, PicassoFxDoc.KindProperty, c, ".Stiffness", "chain.Stiffness = 0.6;", "How strongly a chain springs back to its Direction, 0 (a loose rope) to 1 (nearly stiff). 0.3 unless set.",
			"var antenna = Chain( Joint.Head, 6, 1.5 );\nantenna.Direction = Vector3.Up;\nantenna.Stiffness = 0.8;" );
		E( d, PicassoFxDoc.KindProperty, c, ".Damping", "chain.Damping = 0.1;", "How fast a chain stops swinging, 0 (forever) to 1 (at once). 0.03 unless set.",
			"var ribbon = Chain( Joint.LeftHand, 12, 1.5 );\nribbon.Damping = 0.1;" );
		E( d, PicassoFxDoc.KindProperty, c, ".WidthEnd", "chain.WidthEnd = 0.5;", "How thick a chain is at its free end (it narrows from Width at its root).",
			"var tail = Chain( Joint.Hips, 8, 3 );\ntail.Width = 3;\ntail.WidthEnd = 0.5;" );
		E( d, PicassoFxDoc.KindProperty, c, ".Segments", "chain.Segments = 12;", "How many pieces a chain has (1 to 16).",
			"var tail = Chain( Joint.Hips, 4, 3 );\ntail.Segments = 12;" );
	}

	static void Timing( PicassoFxDocs d )
	{
		var c = "Timers";
		E( d, PicassoFxDoc.KindFunction, c, "After", "After( seconds, F )", "Runs function F (one with no arguments) once after that many seconds (3,600 at most). Gives a timer: timer.Cancel() stops it, timer.Running says whether it waits still. 16 timers wait at most; past that a new one doesn't run.",
			"var flash = Sprite();\nflash.Amount = 0;\n\nvoid Boom()\n{\n\tflash.Emit( 30 );\n}\n\nvoid OnJump()\n{\n\tAfter( 0.5, Boom );\n}" );
		E( d, PicassoFxDoc.KindFunction, c, "Every", "Every( seconds, F )", "Runs function F again and again, every that many seconds (0.05 at the shortest). At most once a frame: a slow frame never runs it twice to catch up. Gives a timer to Cancel().",
			"var pulse = Sprite();\npulse.Amount = 0;\n\nvoid Pump()\n{\n\tpulse.Emit( 8 );\n}\n\nvar pumping = Every( 0.5, Pump );" );
		E( d, PicassoFxDoc.KindFunction, c, "Sequence", "Sequence()", "Steps run one after another: s.Then( seconds, F ) adds a step (F runs that many seconds after the step before), s.Start() starts it (again from the first step), s.Loop = true repeats it, s.Cancel() stops it. 16 steps at most.",
			"var glow = Sprite();\nglow.Amount = 0;\n\nvoid Small()\n{\n\tglow.Size = 1;\n}\n\nvoid Big()\n{\n\tglow.Size = 4;\n}\n\nvar s = Sequence();\ns.Then( 0.2, Big );\ns.Then( 0.4, Small );\ns.Loop = true;\ns.Start();" );
		E( d, PicassoFxDoc.KindMethod, c, ".Cancel", "timer.Cancel();", "Stops a timer or a sequence (nothing when it already ended).",
			"void Fade()\n{\n}\n\nvar fading = After( 3, Fade );\n\nvoid OnJump()\n{\n\tfading.Cancel();\n}" );
		E( d, PicassoFxDoc.KindMethod, c, ".Then", "sequence.Then( seconds, F );", "Adds a step to a sequence: wait that many seconds after the step before, then run F.",
			"void Ping()\n{\n}\n\nvar s = Sequence();\ns.Then( 0.5, Ping );\ns.Start();" );
		E( d, PicassoFxDoc.KindMethod, c, ".Start", "sequence.Start();", "Starts a sequence from its first step (again, if it ran).",
			"void Ping()\n{\n}\n\nvar s = Sequence();\ns.Then( 1, Ping );\n\nvoid OnJump()\n{\n\ts.Start();\n}" );
		E( d, PicassoFxDoc.KindProperty, c, ".Loop", "sequence.Loop = true;", "Whether a sequence starts again after its last step.",
			"void Ping()\n{\n}\n\nvar s = Sequence();\ns.Then( 1, Ping );\ns.Loop = true;\ns.Start();" );
		E( d, PicassoFxDoc.KindProperty, c, ".Running", "timer.Running", "Whether a timer or a sequence is still waiting to run (read only).",
			"void Ping()\n{\n}\n\nvar waiting = After( 2, Ping );\nvar glow = Sprite();\n\nvoid OnUpdate( float dt )\n{\n\tglow.Off = !waiting.Running;\n}" );

		var r = "Random";
		E( d, PicassoFxDoc.KindType, r, "Random", "Random.Range( a, b )", "Random numbers that every player's screen draws alike: each event starts them from the wearer, the effect and how many times that event happened, so a spray looks the same for everyone. Math.Random stays different on each screen.",
			"var sparks = Sprite();\nsparks.Amount = 0;\n\nvoid OnShoot( Shot shot )\n{\n\tsparks.Size = Random.Range( 0.5, 2 );\n\tsparks.EmitAt( shot.To, 8 );\n}" );
		E( d, PicassoFxDoc.KindFunction, r, "Random.Range", "Random.Range( from, to )", "A synced random number from from up to to.",
			"var glow = Sprite();\n\nvoid OnJump()\n{\n\tglow.Size = Random.Range( 1, 3 );\n}" );
		E( d, PicassoFxDoc.KindFunction, r, "Random.Next", "Random.Next()", "A synced random number from 0 up to 1.",
			"var glow = Sprite();\n\nvoid OnLand( float fallSpeed )\n{\n\tglow.Color = Color.FromHsv( Random.Next() * 360, 1, 1 );\n}" );
		E( d, PicassoFxDoc.KindFunction, r, "Random.Seed", "Random.Seed( n )", "Starts the synced random numbers from n (still the wearer's and the effect's own): the same n gives the same numbers.",
			"Random.Seed( 7 );\nvar glow = Sprite();\nglow.Size = Random.Range( 1, 4 );" );
	}

	static void Senses( PicassoFxDocs d )
	{
		var c = "Inputs";
		E( d, PicassoFxDoc.KindInput, c, "Players", "Players.Near( radius )  Players.Nearest  Players.NearestDirection",
			"The other players near the wearer, never who they are: how many stand within radius inches (1,024 at most), how far the nearest is (-1 when none within 1,024) and which way. Read about ten times a second.",
			"var glow = Sprite();\n\nvoid OnUpdate( float dt )\n{\n\tglow.Amount = Players.Near( 300 ) * 10;\n}" );
		E( d, PicassoFxDoc.KindMethod, c, ".Near", "Players.Near( radius )", "How many other players stand within radius inches of the wearer (1,024 at most).",
			"var glow = Sprite();\n\nvoid OnUpdate( float dt )\n{\n\tglow.Off = Players.Near( 400 ) == 0;\n}" );
		E( d, PicassoFxDoc.KindProperty, c, ".Nearest", "Players.Nearest", "How far the nearest other player is, inches; -1 when nobody is within 1,024.",
			"var glow = Sprite();\n\nvoid OnUpdate( float dt )\n{\n\tglow.Size = Players.Nearest < 0 ? 1 : 1 + 200 / Math.Max( 50, Players.Nearest );\n}" );
		E( d, PicassoFxDoc.KindProperty, c, ".NearestDirection", "Players.NearestDirection", "Which way the nearest other player is (length 1; zero when nobody is near).",
			"var pointer = Sprite();\npointer.Joint = Joint.Chest;\n\nvoid OnUpdate( float dt )\n{\n\tpointer.Offset = Players.NearestDirection * 10;\n}" );
		E( d, PicassoFxDoc.KindProperty, c, ".IdleTime", "Player.IdleTime", "Seconds the wearer has stood still without input.",
			"var zz = Sprite();\n\nvoid OnUpdate( float dt )\n{\n\tzz.Off = Player.IdleTime < 5;\n}" );
		E( d, PicassoFxDoc.KindProperty, c, ".WaterDepth", "Player.WaterDepth", "How deep in water the wearer stands, inches (0 when dry).",
			"var bubbles = Sprite();\n\nvoid OnUpdate( float dt )\n{\n\tbubbles.Amount = Player.WaterDepth;\n}" );
		E( d, PicassoFxDoc.KindProperty, c, ".InWater", "Player.InWater  step.InWater", "Whether the wearer (or a step or landing) is in water.",
			"var glow = Sprite();\n\nvoid OnUpdate( float dt )\n{\n\tglow.Off = Player.InWater;\n}" );
		E( d, PicassoFxDoc.KindProperty, c, ".Surface", "Player.Surface  shot.Surface  step.Surface",
			"What the wearer stands on now (\"\" in the air), what a shot hit, or what a step or landing was on: concrete, dirt, grass, gravel, metal, wood, water, glass, sand, snow, tile, plastic, rubber, flesh, carpet, mud, other; \"\" when not known. The ground is looked at 4 times a second, a shot once.",
			"var dust = Sprite();\ndust.Joint = Joint.Ground;\n\nvoid OnUpdate( float dt )\n{\n\tdust.Color = Player.Surface == \"grass\" ? Color.Green : Color.Gray;\n}" );

		var t = "Text";
		E( d, PicassoFxDoc.KindFunction, t, "Text", "Text( text, place[, size[, color[, seconds]]] )", "Pops a short text (10 characters at most; a number is written out) at a world place: it rises a little and fades over its last third. Size in inches (4 unless given, 24 at most), white unless coloured, 1.5 seconds unless given (5 at most). 10 at once a player; checked against the word and link rules on every screen before it shows.",
			"void OnShoot( Shot shot )\n{\n\tif ( shot.Hit ) Text( \"hit\", shot.To, 3, Color.Yellow );\n}" );
		E( d, PicassoFxDoc.KindProperty, t, ".Text", "layer.Text = \"x3\";", "Shows a short text (10 characters at most; a number is written out) at the layer's place in its Color, Size inches tall, while it is set (\"\" for none). Checked against the word and link rules on every screen before it shows.",
			"var label = Sprite();\nlabel.Amount = 0;\nlabel.Joint = Joint.Crown;\nlabel.Size = 5;\n\nvar kills = 0;\n\nvoid OnKill()\n{\n\tkills = kills + 1;\n\tlabel.Text = \"x\" + kills;\n}" );
	}
}
