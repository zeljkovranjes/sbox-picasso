/// <summary>
/// The reference entries (<see cref="PicassoFxDocs"/>) for the effect-code additions: collision, curves and gradients,
/// forces, the <c>Player</c> input, mesh particles, decals and sub-emitters, each with a whole example script (the
/// docs tests compile and build every one). Completion and hover read them like the rest.
/// </summary>
public sealed class PicassoFxExtraDocs
{
	/// <summary>Adds every entry to <paramref name="d"/>.</summary>
	public static void Add( PicassoFxDocs d, PicassoFxLibrary library )
	{
		Guides( d );
		Collision( d );
		Curves( d, library );
		Forces( d );
		Wearer( d );
		Models( d );
		Decals( d, library );
		SubEmitters( d, library );
		PicassoFxMotionDocs.Add( d );
		PicassoFxShowDocs.Add( d );
		PicassoFxReactDocs.Add( d );
		PicassoFxGearDocs.Add( d );
		PicassoFxRigDocs.Add( d );
		PicassoFxPropDocs.Add( d );
		PicassoFxSoundDocs.Add( d );
		PicassoFxThingDocs.Add( d );
		PicassoFxCraftDocs.Add( d );
		ValueSets( d );
	}

	// What texts complete inside their quotes, and what "did you mean" checks against
	static void ValueSets( PicassoFxDocs d )
	{
		var v = d.Values;
		var models = PicassoFxModels.Names();
		var modelDocs = new List<string>();
		for ( int i = 0; i < models.Count; i++ ) modelDocs.Add( "A " + models[i] + " (" + PicassoFxModels.PathOf( i ) + ")" );
		v.Put( "models", models, modelDocs );
		v.ForMember( ".Model", "models" );

		var decals = new List<string> { "scorch", "footprint", "paint", "frost", "crack", "splat" };
		v.Put( "decals", decals, new List<string> { "A burn mark", "A footprint", "A paint splat", "Frost", "A crack", "A splat" } );
		v.ForCall( "Decal", 0, "decals" );
		v.ForMember( ".DecalOnHit", "decals" );

		var shaders = new List<string>();
		var shaderDocs = new List<string>();
		for ( int i = 0; i < PicassoFxShaders.Count; i++ )
		{
			shaders.Add( PicassoFxShaders.ShortName( i ) );
			shaderDocs.Add( PicassoFxShaders.Summary( i ) );
		}
		v.Put( "shaders", shaders, shaderDocs );
		v.ForMember( ".Shader", "shaders" );

		v.Put( "parts", new List<string> { "head", "face", "torso", "arms", "hands", "legs", "feet", "weapon" }, null );
		v.ForCall( "Joint.Of", 0, "parts" );
		v.ForMember( ".Part", "parts" );

		// The emote wheel's emotes (not its held poses), by id
		var emotes = new List<string>();
		var emoteDocs = new List<string>();
		foreach ( var emote in new PicassoEmoteCatalog().All )
		{
			if ( emote.IsPose || emote.Id.Length > PicassoFxCaps.EmoteMostLength ) continue;
			emotes.Add( emote.Id );
			emoteDocs.Add( emote.Name );
		}
		v.Put( "emotes", emotes, emoteDocs );
		v.ForMember( ".Emote", "emotes" );
	}

	static void Guides( PicassoFxDocs d )
	{
		var start = "Start here";
		d.Add( PicassoFxDoc.KindGuide, start, "Sprites that hit the world", "Sprites that hit the world", "sparks.Collide = true;",
			"Sprites with Collide bounce off the world (Bounce, Friction), stick (StickOnHit) or end (DieOnHit), and can leave a decal (DecalOnHit). Each layer checks a few sprites a frame, taking turns, so a big swarm costs the same as a small one; players are never hit. Forces push sprites (Swirl, AttractTo, RepelFrom, Turbulence, Wind, Drag), curves and gradients shape them over their life, and a layer's Model draws them as small props.",
			"var sparks = Sprite();\nsparks.Collide = true;\nsparks.Bounce = 0.5;\nsparks.Gravity = 300;\nsparks.Speed = 80;\nsparks.ColorOverLife = Gradient( Color.White, Color.Yellow, Color.Red );\nsparks.SizeOverLife = Curve( 1, 0.6, 0 );" );
		d.Add( PicassoFxDoc.KindGuide, start, "Sub-emitters", "Sub-emitters", "rocket.SubEmit( burst, On.Die, 30 );",
			"A sprite layer can make another layer's sprites where its own die, hit the world or are made. Declare it with parent.SubEmit( child, On.Die, count ), or write a function: parent.OnDie = p => child.EmitAt( p.Position, 20 );. The child takes InheritVelocity of its parent's velocity and, with InheritColor, its colour. Children of children go two generations deep at most, and an effect makes at most 64 children a frame; every layer still holds 64 sprites.",
			"var rocket = Sprite();\nrocket.Amount = 1;\nrocket.Speed = 120;\nrocket.Spread = 0;\nrocket.Lifetime = 1;\n\nvar burst = Sprite();\nburst.Amount = 0;\nburst.Speed = 60;\nburst.Lifetime = 0.8;\nburst.InheritVelocity = 0.3;\nburst.InheritColor = true;\nrocket.SubEmit( burst, On.Die, 30 );" );
	}

	static void Collision( PicassoFxDocs d )
	{
		var c = "Collision";
		d.Member( PicassoFxDoc.KindProperty, c, "Collide", "layer.Collide = true;", "A sprite layer's sprites hit the world (not players): they bounce, stick or end. Each layer traces 4 sprites a frame at most, each along its path until its next turn; following sprites (Follow, Bolted, Keep) never collide.",
			"var drops = Sprite();\ndrops.Collide = true;\ndrops.Gravity = 386;\ndrops.Speed = 30;" );
		d.Member( PicassoFxDoc.KindProperty, c, "Bounce", "layer.Bounce = 0.5;", "How much of its speed into the surface a colliding sprite keeps, bouncing back: 0 to 1 (0.3 unless set).",
			"var balls = Sprite();\nballs.Collide = true;\nballs.Bounce = 0.8;\nballs.Gravity = 386;" );
		d.Member( PicassoFxDoc.KindProperty, c, "Friction", "layer.Friction = 0.5;", "How much a colliding sprite slows along the surface on each hit: 0 to 1 (0.2 unless set).",
			"var dust = Sprite();\ndust.Collide = true;\ndust.Friction = 0.6;\ndust.Gravity = 200;" );
		d.Member( PicassoFxDoc.KindProperty, c, "StickOnHit", "layer.StickOnHit = true;", "Colliding sprites stop where they hit and stay there for the rest of their life.",
			"var goo = Sprite();\ngoo.Collide = true;\ngoo.StickOnHit = true;\ngoo.Lifetime = 4;\ngoo.Gravity = 386;" );
		d.Member( PicassoFxDoc.KindProperty, c, "DieOnHit", "layer.DieOnHit = true;", "Colliding sprites end when they hit (their OnDie and On.Die sub-emits still run).",
			"var rain = Sprite();\nrain.Collide = true;\nrain.DieOnHit = true;\nrain.Gravity = 386;" );
		d.Member( PicassoFxDoc.KindProperty, c, "DecalOnHit", "layer.DecalOnHit = Decal.Scorch;", "A colliding sprite that hits leaves a decal of that kind (Decal.* or its name; \"\" for none), tinted with the layer's colour, DecalSize across, for DecalSeconds. Decals are held to the caps (see Decal).",
			"var embers = Sprite();\nembers.Collide = true;\nembers.DieOnHit = true;\nembers.DecalOnHit = Decal.Scorch;\nembers.Gravity = 386;" );
		d.Member( PicassoFxDoc.KindProperty, c, "DecalSize", "layer.DecalSize = 8;", "How wide the decals a layer's hits leave are, inches (6 unless set, 32 at most).",
			"var paint = Sprite();\npaint.Collide = true;\npaint.DecalOnHit = \"paint\";\npaint.DecalSize = 12;" );
		d.Member( PicassoFxDoc.KindProperty, c, "DecalSeconds", "layer.DecalSeconds = 8;", "How long the decals a layer's hits leave stay, seconds (5 unless set, 10 at most); they fade over their last second.",
			"var frost = Sprite();\nfrost.Collide = true;\nfrost.DecalOnHit = Decal.Frost;\nfrost.DecalSeconds = 10;" );
		d.Member( PicassoFxDoc.KindProperty, c, "Hits", "layer.Hits", "How many times the layer's sprites have hit the world since it was put on (read only).",
			"var balls = Sprite();\nballs.Collide = true;\n\nvoid OnUpdate( float dt )\n{\n\tballs.Size = 1 + balls.Hits % 4;\n}" );
	}

	static void Curves( PicassoFxDocs d, PicassoFxLibrary library )
	{
		var c = "Curves and gradients";
		d.Add( PicassoFxDoc.KindFunction, c, "Gradient", "Gradient", "Gradient( c1, c2, ... )  Gradient( place, c1, place, c2, ... )",
			"Colours from 0 to 1: given alone they are spread evenly; with places (numbers 0 to 1) before each, they sit there. Up to 8 colours. Read one with gradient.At( x ), or give it to a layer's ColorOverLife.",
			"var fire = Gradient( 0, Color.White, 0.2, Color.Yellow, 0.6, Color.Orange, 1, Color.Red );\nvar flame = Sprite();\nflame.ColorOverLife = fire;" );
		d.Add( PicassoFxDoc.KindFunction, c, "Curve", "Curve", "Curve( a, b, ... )",
			"Numbers from 0 to 1, spread evenly (up to 16). Read one with curve.At( x ), or give it to a layer's SizeOverLife, AlphaOverLife or SpeedOverLife.",
			"var grow = Curve( 0.2, 1, 0 );\nvar puff = Sprite();\npuff.SizeOverLife = grow;" );
		d.Add( PicassoFxDoc.KindType, c, "Curve.Keys", "Keys", "Curve.Keys( place, value, place, value, ... )",
			"A curve with its numbers at places you choose (0 to 1), in pairs.",
			"var pop = Curve.Keys( 0, 0, 0.1, 1.5, 1, 0 );\nvar puff = Sprite();\npuff.SizeOverLife = pop;" );
		d.Add( PicassoFxDoc.KindType, c, "Curve.", "Curve", "Curve.Keys( ... )", "Curves with keys at places.", "var c = Curve.Keys( 0, 1, 1, 0 );\nvar glow = Sprite();\nglow.AlphaOverLife = c;" );
		d.Member( PicassoFxDoc.KindMethod, c, "At", "curve.At( x )  gradient.At( x )", "The curve's number or the gradient's colour at x (0 to 1), anywhere: particle functions, OnUpdate.",
			"var hues = Gradient( Color.Cyan, Color.Magenta );\nvar dots = Sprite();\ndots.Particle = p => p.Color = hues.At( p.Life );" );
		d.Member( PicassoFxDoc.KindProperty, c, "Ease", "curve.Ease = Ease.InOut;", "How each step between a curve's or gradient's keys goes: Ease.Linear unless set.",
			"var c = Curve( 0, 1 );\nc.Ease = Ease.InOut;\nvar glow = Sprite();\nglow.SizeOverLife = c;" );
		d.Member( PicassoFxDoc.KindProperty, c, "ColorOverLife", "layer.ColorOverLife = Gradient( ... );", "Each sprite's colour over its life from the gradient (in place of Color and ColorEnd); the gradient's alpha multiplies the sprite's.",
			"var trail = Sprite();\ntrail.ColorOverLife = Gradient( Color.White, Color.Yellow, Color.Orange, Color.Red );" );
		d.Member( PicassoFxDoc.KindProperty, c, "SizeOverLife", "layer.SizeOverLife = Curve( ... );", "Each sprite's size over its life: Size times the curve (in place of SizeEnd).",
			"var puff = Sprite();\npuff.Size = 4;\npuff.SizeOverLife = Curve( 0.2, 1, 1.5 );" );
		d.Member( PicassoFxDoc.KindProperty, c, "AlphaOverLife", "layer.AlphaOverLife = Curve( ... );", "Each sprite's alpha over its life from the curve (in place of the fade in and out).",
			"var blink = Sprite();\nblink.AlphaOverLife = Curve( 0, 1, 0, 1, 0 );" );
		d.Member( PicassoFxDoc.KindProperty, c, "SpeedOverLife", "layer.SpeedOverLife = Curve( ... );", "How fast each sprite moves over its life, times its velocity: sprites that burst out and slow down.",
			"var burst = Sprite();\nburst.Speed = 120;\nburst.SpeedOverLife = Curve( 1, 0.2, 0 );" );

		var names = library.ChoiceNames[PicassoFxExtraNames.ChoiceEase];
		var meanings = new List<string> { "evenly", "slow, then fast", "fast, then slow", "slow at both ends", "smoothly (smoothstep)", "in steps: each key held until the next" };
		d.Add( PicassoFxDoc.KindType, c, "Ease", "Ease", "Ease.Linear", "How each step of a curve or gradient goes (curve.Ease).", "var c = Curve( 0, 1 );\nc.Ease = Ease.Out;\nvar glow = Sprite();\nglow.SizeOverLife = c;" );
		for ( int i = 0; i < names.Count; i++ )
			d.Add( PicassoFxDoc.KindChoice, c, "Ease." + names[i], names[i], "Ease." + names[i], $"Ease: {meanings[i]}.", $"var c = Curve( 0, 1, 0 );\nc.Ease = Ease.{names[i]};\nvar glow = Sprite();\nglow.SizeOverLife = c;" );
	}

	static void Forces( PicassoFxDocs d )
	{
		var c = "Forces";
		d.Member( PicassoFxDoc.KindProperty, c, "Swirl", "layer.Swirl = 180;", "Turns a sprite layer's sprites round its place, degrees a second (negative the other way), round SwirlAxis. Adds to Speed and Gravity.",
			"Effect.Joint = Joint.RightHand;\nvar orbit = Sprite();\norbit.Swirl = 270;\norbit.ComesFrom = ComesFrom.Ring;\norbit.Spread = 6;\norbit.Speed = 2;" );
		d.Member( PicassoFxDoc.KindProperty, c, "SwirlAxis", "layer.SwirlAxis = Vector3.Up;", "The axis Swirl turns round (in the world; up unless set).",
			"var spin = Sprite();\nspin.Swirl = 180;\nspin.SwirlAxis = Vector3.Forward;" );
		d.Member( PicassoFxDoc.KindMethod, c, "AttractTo", "layer.AttractTo( Joint.LeftHand, 400 );  layer.AttractTo( point, 400 );", "Pulls a sprite layer's sprites towards a joint of the body or a world place, inches a second squared (4,000 at most).",
			"Effect.Joint = Joint.RightHand;\nvar flow = Sprite();\nflow.AttractTo( Joint.LeftHand, 600 );\nflow.Lifetime = 2;" );
		d.Member( PicassoFxDoc.KindMethod, c, "RepelFrom", "layer.RepelFrom( Joint.Chest, 300 );", "Pushes a sprite layer's sprites away from a joint or a world place (AttractTo the other way).",
			"var shield = Sprite();\nshield.RepelFrom( Joint.Chest, 500 );" );
		d.Member( PicassoFxDoc.KindProperty, c, "Turbulence", "layer.Turbulence = 200;", "Shakes the sprites along a smooth swirling field that drifts over time, inches a second squared.",
			"var smoke = Sprite();\nsmoke.Turbulence = 150;\nsmoke.Gravity = -30;" );
		d.Member( PicassoFxDoc.KindProperty, c, "TurbulenceScale", "layer.TurbulenceScale = 24;", "How big Turbulence's swirls are, inches (24 unless set).",
			"var smoke = Sprite();\nsmoke.Turbulence = 150;\nsmoke.TurbulenceScale = 60;" );
		d.Member( PicassoFxDoc.KindProperty, c, "Wind", "layer.Wind = new Vector3( 0, 50, 0 );", "A steady push in the world, inches a second squared.",
			"var leaves = Sprite();\nleaves.Wind = new Vector3( 0, -80, 0 );\nleaves.Drag = 1;" );
		d.Member( PicassoFxDoc.KindProperty, c, "Drag", "layer.Drag = 2;", "How fast the sprites slow down by themselves, a share a second (0 to 20).",
			"var puff = Sprite();\npuff.Speed = 150;\npuff.Drag = 3;" );
	}

	static void Wearer( PicassoFxDocs d )
	{
		var c = "Inputs";
		d.Add( PicassoFxDoc.KindInput, c, "Player", "Player",
			"Player.Speed  .Velocity  .OnGround  .Crouching  .Sprinting  .InWater  .WaterDepth  .IdleTime  .Surface  .LookDirection  .Health  .MaxHealth  .IsLocal  .Voice",
			"The wearer, read only: how fast they move (inches a second) and which way, whether they stand on the ground, crouch, run or are in water, the way they look, their health, whether it is you, and how loud their voice is now (0 to 1). Other players read the same from what your game already shows of them.",
			"var aura = Sprite();\n\nvoid OnUpdate( float dt )\n{\n\taura.Size = 1 + Player.Speed / 100;\n\taura.Off = !Player.OnGround;\n}" );
		Read( d, "OnGround", "Player.OnGround", "Whether the wearer stands on the ground.", "glow.Off = !Player.OnGround;" );
		Read( d, "Crouching", "Player.Crouching", "Whether the wearer crouches.", "glow.Size = Player.Crouching ? 1 : 2;" );
		Read( d, "Sprinting", "Player.Sprinting", "Whether the wearer runs.", "glow.Amount = Player.Sprinting ? 60 : 10;" );
		Read( d, "InWater", "Player.InWater", "Whether the wearer is in water.", "glow.Off = Player.InWater;" );
		Read( d, "LookDirection", "Player.LookDirection", "The way the wearer looks, a vector of length 1.", "glow.Offset = Player.LookDirection * 4;" );
		Read( d, "Health", "Player.Health", "The wearer's health.", "glow.Size = 1 + Player.Health / 50;" );
		Read( d, "MaxHealth", "Player.MaxHealth", "The wearer's most health.", "glow.Size = 2 * Player.Health / Math.Max( 1, Player.MaxHealth );" );
		Read( d, "IsLocal", "Player.IsLocal", "Whether the wearer is you (false on other players' copies of your effect).", "glow.Size = Player.IsLocal ? 1 : 2;" );
		Read( d, "Voice", "Player.Voice", "How loud the wearer's voice is now, 0 (silent) to 1.", "glow.Size = 1 + Player.Voice * 4;" );
		Read( d, "Velocity", "Player.Velocity  p.Velocity", "How the wearer moves (inches a second); a sprite's velocity in a particle or moment function.", "glow.Offset = Player.Velocity * -0.02;" );
	}

	static void Read( PicassoFxDocs d, string name, string signature, string summary, string use ) =>
		d.Member( PicassoFxDoc.KindProperty, "Inputs", name, signature, summary, "var glow = Sprite();\n\nvoid OnUpdate( float dt )\n{\n\t" + use + "\n}" );

	static void Models( PicassoFxDocs d )
	{
		var c = "Mesh particles";
		var names = PicassoFxModels.Names();
		var list = "";
		for ( int i = 0; i < names.Count; i++ ) list += (i == 0 ? "" : ", ") + names[i];
		d.Member( PicassoFxDoc.KindProperty, c, "Model", "layer.Model = \"coin\";", $"Draws a sprite layer's sprites as small models, turned and tumbling, Size inches across, tinted with their colour; every other field still works. Only these: {list} (or their paths). Any other name keeps sprites and says so. 32 a layer and 32 a player at most, fewer far away or when the game runs slow.",
			"var coins = Sprite();\ncoins.Model = \"coin\";\ncoins.Size = 2;\ncoins.Collide = true;\ncoins.Bounce = 0.4;\ncoins.Gravity = 386;" );
		d.Member( PicassoFxDoc.KindProperty, c, "Tumble", "layer.Tumble = 180;", "How fast a model sprite turns over, degrees a second (90 unless set).",
			"var cans = Sprite();\ncans.Model = \"soda can\";\ncans.Tumble = 360;" );
	}

	static void Decals( PicassoFxDocs d, PicassoFxLibrary library )
	{
		var c = "Decals";
		d.Add( PicassoFxDoc.KindFunction, c, "Decal", "Decal", "Decal( kind, place, size[, normal[, color[, seconds]]] )",
			"Leaves a mark on the world at place (within 1,024 inches of you), size inches across (32 at most), facing out along normal (up unless given), tinted, for seconds (5 unless given, 10 at most; it fades over its last second). Only the built-in kinds. Each player has 12 at once and 4 a second (8 in a burst); the world 64; the oldest go first.",
			"void OnShoot( Shot shot )\n{\n\tif ( shot.Hit ) Decal( Decal.Scorch, shot.To, 6 );\n}" );
		var names = library.ChoiceNames[PicassoFxExtraNames.ChoiceDecal];
		var meanings = new List<string> { "a burn mark", "a footprint", "a paint splat", "frost", "a crack", "a splat" };
		for ( int i = 0; i < names.Count; i++ )
			d.Add( PicassoFxDoc.KindChoice, c, "Decal." + names[i], names[i], "Decal." + names[i], $"Decal: {meanings[i]}.",
				$"void OnLand( float fallSpeed )\n{{\n\tDecal( Decal.{names[i]}, velocity, 8 );\n}}" );
	}

	static void SubEmitters( PicassoFxDocs d, PicassoFxLibrary library )
	{
		var c = "Sub-emitters";
		d.Member( PicassoFxDoc.KindMethod, c, "SubEmit", "parent.SubEmit( child, On.Die, 20 );", "Makes count sprites of another sprite layer where the parent's sprites die, hit the world (with Collide) or are made. 4 a layer; two generations deep; 64 children a frame an effect.",
			"var rocket = Sprite();\nrocket.Amount = 2;\nrocket.Speed = 100;\nvar sparks = Sprite();\nsparks.Amount = 0;\nrocket.SubEmit( sparks, On.Die, 12 );" );
		d.Member( PicassoFxDoc.KindProperty, c, "OnDie", "layer.OnDie = p => { ... };", "A function run for each of the layer's sprites as it dies, given the sprite (p.Position, p.Velocity, p.Color, p.Seed, p.Depth). EmitAt inside it makes children (two generations deep).",
			"var rocket = Sprite();\nrocket.Speed = 100;\nvar burst = Sprite();\nburst.Amount = 0;\nrocket.OnDie = p => burst.EmitAt( p.Position, 20 );" );
		d.Member( PicassoFxDoc.KindProperty, c, "OnHit", "layer.OnHit = p => { ... };", "A function run for each of a colliding layer's sprites that hits the world, given the sprite (p.Normal is the surface's way out).",
			"var drops = Sprite();\ndrops.Collide = true;\ndrops.Gravity = 386;\nvar splash = Sprite();\nsplash.Amount = 0;\ndrops.OnHit = p => splash.EmitAt( p.Position, 4 );" );
		d.Member( PicassoFxDoc.KindProperty, c, "OnSpawn", "layer.OnSpawn = p => { ... };", "A function run for each of the layer's sprites as it is made, given the sprite.",
			"var stars = Sprite();\nvar glints = Sprite();\nglints.Amount = 0;\nstars.OnSpawn = p => glints.EmitAt( p.Position, 1 );" );
		d.Member( PicassoFxDoc.KindProperty, c, "InheritVelocity", "layer.InheritVelocity = 0.5;", "The share (0 to 1) of a velocity a new sprite starts with: a sub-emitted sprite its parent's, any other sprite its layer's anchor's (the joint's speed, so a sprint trail streams behind you).",
			"var rocket = Sprite();\nrocket.Speed = 150;\nvar trail = Sprite();\ntrail.Amount = 0;\ntrail.InheritVelocity = 0.5;\nrocket.SubEmit( trail, On.Spawn, 1 );" );
		d.Member( PicassoFxDoc.KindProperty, c, "InheritColor", "layer.InheritColor = true;", "Sub-emitted sprites take their parent's colour (times their own).",
			"var shells = Sprite();\nshells.ColorOverLife = Gradient( Color.Red, Color.Blue );\nvar sparks = Sprite();\nsparks.Amount = 0;\nsparks.InheritColor = true;\nshells.SubEmit( sparks, On.Die, 10 );" );
		d.Member( PicassoFxDoc.KindProperty, c, "Depth", "p.Depth", "A sprite's generation: 0 for a layer's own, 1 for a child, 2 for a child's child (read only).",
			"var rocket = Sprite();\nvar burst = Sprite();\nburst.Amount = 0;\nrocket.OnDie = p =>\n{\n\tif ( p.Depth == 0 ) burst.EmitAt( p.Position, 10 );\n};" );
		var names = library.ChoiceNames[PicassoFxExtraNames.ChoiceOn];
		var meanings = new List<string> { "when a sprite dies", "when a colliding sprite hits the world", "when a sprite is made" };
		d.Add( PicassoFxDoc.KindType, c, "On", "On", "On.Die", "When a sub-emit makes its children (layer.SubEmit).", "var a = Sprite();\nvar b = Sprite();\nb.Amount = 0;\na.SubEmit( b, On.Die, 5 );" );
		for ( int i = 0; i < names.Count; i++ )
			d.Add( PicassoFxDoc.KindChoice, c, "On." + names[i], names[i], "On." + names[i], $"Sub-emit {meanings[i]}.", $"var a = Sprite();\na.Collide = true;\nvar b = Sprite();\nb.Amount = 0;\na.SubEmit( b, On.{names[i]}, 5 );" );
	}
}
