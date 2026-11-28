/// <summary>Preset effects of smoke, fire and electricity.</summary>
public static class PicassoPresetsElements
{
	public static void AddTo( List<PicassoEffectPreset> list )
	{
		list.Add( new PicassoEffectPreset
		{
			Name = "Smoke bomb",
			Category = "Smoke",
			Summary = "Crouch to vanish in a thick burst of smoke with a flash; the cloud hangs and rolls away.",
			Source = """
			// Smoke bomb: crouch to vanish in a thick burst of smoke with a flash; the cloud hangs and rolls away
			Effect.Name = "Smoke bomb";
			Effect.Joint = Joint.Hips;

			// Change these
			var smokeColor = Color.Parse( "#8a8a90" );
			var puffs = 40; // how thick the cloud is

			// The cloud: big solid puffs thrown out fast, slowing as they grow (made only by Emit)
			var cloud = Sprite();
			cloud.Shader = Shader.LitSmoke;
			cloud.ComesFrom = ComesFrom.Sphere;
			cloud.Picture = Picture.Soft;
			cloud.Solid = true;
			cloud.Spread = 16;
			cloud.Color = smokeColor;
			cloud.ColorEnd = Color.Parse( "#d0d0d4" );
			cloud.Size = 10;
			cloud.SizeEnd = 22;
			cloud.Speed = 30;
			cloud.Gravity = -6;
			cloud.Lifetime = 2.5;
			cloud.Amount = 0;

			// The flash at its heart
			var flash = Sprite();
			flash.Color = Color.White;
			flash.ColorEnd = Color.Parse( "#ffd080" );
			flash.Size = 20;
			flash.SizeEnd = 2;
			flash.Speed = 0;
			flash.Lifetime = 0.25;
			flash.Amount = 0;

			var light = Light();
			light.Color = Color.Parse( "#fff0d0" );
			light.Size = 150;
			light.Amount = 0;

			void OnUpdate( float dt )
			{
				// The light dies away fast after the flash
				light.Amount = Math.Max( 0, light.Amount - dt * 8 );
			}

			void OnCrouch()
			{
				cloud.Emit( puffs );
				flash.Emit( 3 );
				light.Amount = 3;
			}
			"""
		} );

		list.Add( new PicassoEffectPreset
		{
			Name = "Smoke rings",
			Category = "Smoke",
			Summary = "Wobbly smoke rings blown from the mouth one after another, growing and fading as they rise.",
			Source = """
			// Smoke rings: wobbly rings blown from the mouth one after another, growing and fading as they rise
			Effect.Name = "Smoke rings";
			Effect.Joint = Joint.Head;

			// Change these
			var smokeColor = Color.Parse( "#d8d8dc" );
			var every = 3; // seconds a ring takes to rise and fade
			var rise = 20; // inches a ring rises

			// A ring with a little wobble in its edge, so it looks like smoke and not a hoop
			var ring = Shape();
			for ( var k = 0; k <= 40; k++ )
			{
				var a = k / 40 * Math.PI * 2;
				var r = 1 + 0.06 * Math.Sin( a * 5 );
				ring.Point( Math.Cos( a ) * r, Math.Sin( a ) * r );
			}

			ring.EndLine();

			// Two copies of the ring, half a cycle apart
			var rings = new[] { Draw( ring ), Draw( ring ) };
			foreach ( var drawn in rings ) drawn.Facing = Facing.Flat;

			// Wisps at the mouth
			var wisp = Sprite();
			wisp.Offset = new Vector3( 4, 0, -1 );
			wisp.Picture = Picture.Soft;
			wisp.Solid = true;
			wisp.Color = smokeColor;
			wisp.ColorEnd = new Color( smokeColor.R, smokeColor.G, smokeColor.B, 0 );
			wisp.Size = 1;
			wisp.SizeEnd = 3;
			wisp.Speed = 2;
			wisp.Gravity = -10;
			wisp.Lifetime = 1;
			wisp.Amount = 3;

			void OnUpdate( float dt )
			{
				for ( var k = 0; k < 2; k++ )
				{
					// How far through its rise this ring is, 0 to 1
					var phase = Math.Frac( t / every + k * 0.5 );
					var drawn = rings[k];
					drawn.Offset = new Vector3( 4 + phase * 6, 0, phase * rise );
					drawn.Scale = 1.5 + phase * 5;
					drawn.Width = 0.4 + phase * 0.8;
					drawn.Rotation = new Vector3( 10 * Math.Noise( t + k * 5 ), 0, phase * 40 );
					drawn.Color = new Color( smokeColor.R, smokeColor.G, smokeColor.B, 1 - phase );
				}
			}
			"""
		} );

		list.Add( new PicassoEffectPreset
		{
			Name = "Ground mist",
			Category = "Smoke",
			Summary = "A low swirling fog that pools round your feet, thick while you stand and thinning as you walk.",
			Source = """
			// Ground mist: a low swirling fog that pools round your feet, thick while you stand and thinning as you walk
			Effect.Name = "Ground mist";
			Effect.Joint = Joint.Ground;
			Effect.Offset = new Vector3( 0, 0, 3 );

			// Change these
			var mistColor = new Color( 0.75, 0.8, 0.88, 0.45 );
			var reach = 40; // how wide the fog spreads, inches

			// Fog drifting out from a ring round the feet, solid so it hides the floor
			var fog = Sprite();
			fog.Shader = Shader.Soft;
			fog.ComesFrom = ComesFrom.Ring;
			fog.Facing = Facing.Flat;
			fog.Picture = Picture.Soft;
			fog.Solid = true;
			fog.Spread = reach * 0.6;
			fog.Color = mistColor;
			fog.ColorEnd = new Color( mistColor.R, mistColor.G, mistColor.B, 0 );
			fog.Size = 14;
			fog.SizeEnd = 24;
			fog.Speed = 4;
			fog.Lifetime = 3;

			// A swirl kept close round the feet, turning slowly
			var swirl = Sprite();
			swirl.ComesFrom = ComesFrom.Ring;
			swirl.Facing = Facing.Flat;
			swirl.Picture = Picture.Soft;
			swirl.Solid = true;
			swirl.Spread = reach * 0.4;
			swirl.Keep = 10;
			swirl.Color = mistColor;
			swirl.Size = 12;
			swirl.Lifetime = 4;
			swirl.Spin = 20;
			swirl.Follow = true;

			void OnUpdate( float dt )
			{
				fog.Amount = moving ? 3 : 9;
				swirl.Off = moving && speed > 200;
			}
			"""
		} );

		list.Add( new PicassoEffectPreset
		{
			Name = "Fire hands",
			Category = "Fire",
			Summary = "Flames roaring up from both fists with dark smoke above them and a flickering light in each hand.",
			Source = """
			// Fire hands: flames roaring up from both fists, dark smoke above them and a flickering light in each hand
			Effect.Name = "Fire hands";

			// Change these
			var flameColor = Color.Parse( "#ffd25a" );
			var flameEnd = Color.Parse( "#ff3d00" );
			var flameRise = 110; // how hard the flames rise, so how tall they burn
			var smoke = true;

			var lights = new[] { Light(), Light() };

			// Fire for one hand: flames rising (negative gravity lifts them), smoke above, and the light given
			void Fire( var joint, Layer light )
			{
				var flames = Sprite();
				flames.Shader = Shader.Fire;
				flames.Joint = joint;
				flames.ComesFrom = ComesFrom.Sphere;
				flames.Picture = Picture.Ember;
				flames.Spread = 2;
				flames.Color = flameColor;
				flames.ColorEnd = flameEnd;
				flames.Size = 5.5;
				flames.SizeEnd = 1.2;
				flames.Speed = 4;
				flames.Gravity = -flameRise;
				flames.Lifetime = 0.5;
				flames.Amount = 40;

				var soot = Sprite();
				soot.Shader = Shader.LitSmoke;
				soot.Joint = joint;
				soot.Off = !smoke;
				soot.ComesFrom = ComesFrom.Sphere;
				soot.Offset = new Vector3( 0, 0, 5 );
				soot.Picture = Picture.Soft;
				soot.Solid = true;
				soot.Spread = 1.5;
				soot.Color = Color.Parse( "#2a2624" );
				soot.ColorEnd = new Color( 0.37, 0.35, 0.33, 0 );
				soot.Size = 3;
				soot.SizeEnd = 8;
				soot.Speed = 2;
				soot.Gravity = -40;
				soot.Lifetime = 1.1;
				soot.Amount = 6;

				light.Joint = joint;
				light.Color = flameColor;
				light.Size = 60;
			}

			Fire( Joint.LeftHand, lights[0] );
			Fire( Joint.RightHand, lights[1] );

			void OnUpdate( float dt )
			{
				// Fire flickers fast and unevenly: noise at a high rate, a different place for each hand
				lights[0].Amount = 1.2 + 0.4 * Math.Noise( t * 9 );
				lights[1].Amount = 1.2 + 0.4 * Math.Noise( t * 9 + 50 );
			}
			"""
		} );

		list.Add( new PicassoEffectPreset
		{
			Name = "Flame head",
			Category = "Fire",
			Summary = "The head ablaze: tall flames with a white-hot core, trailing behind as you run and lighting up round you.",
			Source = """
			// Flame head: the head ablaze, tall flames with a white-hot core, trailing behind as you run
			Effect.Name = "Flame head";
			Effect.Joint = Joint.Crown;

			// Change these
			var flameColor = Color.Parse( "#ffb020" );
			var tipColor = Color.Parse( "#d01800" );
			var flameSize = 7;

			// The flames: left where they were made (Follow off), so they stream behind you when you run
			var flames = Sprite();
			flames.Shader = Shader.Fire;
			flames.ComesFrom = ComesFrom.Sphere;
			flames.Offset = new Vector3( 0, 0, -2 );
			flames.Picture = Picture.Ember;
			flames.Spread = 5;
			flames.Color = flameColor;
			flames.ColorEnd = tipColor;
			flames.Size = flameSize;
			flames.SizeEnd = 1;
			flames.Speed = 5;
			flames.Gravity = -100;
			flames.Lifetime = 0.6;
			flames.Amount = 40;

			// The white-hot core, small and close to the head
			var core = Sprite();
			core.ComesFrom = ComesFrom.Sphere;
			core.Offset = new Vector3( 0, 0, -1 );
			core.Spread = 3;
			core.Color = Color.Parse( "#fff6e0" );
			core.ColorEnd = flameColor;
			core.Size = 3;
			core.SizeEnd = 1;
			core.Speed = 2;
			core.Gravity = -60;
			core.Lifetime = 0.25;
			core.Amount = 25;
			core.Follow = true;

			var light = Light();
			light.Offset = new Vector3( 0, 0, 2 );
			light.Color = flameColor;
			light.Size = 70;

			void OnUpdate( float dt )
			{
				light.Amount = 1.2 + 0.35 * Math.Noise( t * 8 );
				// Running fans the flames
				flames.Amount = moving ? 60 : 40;
			}
			"""
		} );

		list.Add( new PicassoEffectPreset
		{
			Name = "Dragon breath",
			Category = "Fire",
			Summary = "Every few seconds a cone of fire roars out of the mouth; between breaths smoke curls from the nose.",
			Source = """
			// Dragon breath: every few seconds a cone of fire roars out of the mouth; between breaths smoke curls from the nose
			Effect.Name = "Dragon breath";
			Effect.Joint = Joint.Head;
			Effect.Offset = new Vector3( 5, 0, -1 );

			// Change these
			var fireColor = Color.Parse( "#ffe070" );
			var endColor = Color.Parse( "#c82000" );
			var every = 4; // seconds from one breath to the next
			var breath = 1.2; // seconds each breath lasts
			var reach = 70; // inches a second the fire flies forward

			var fire = Sprite();
			fire.Shader = Shader.Fire;
			fire.Picture = Picture.Ember;
			fire.Spread = 1;
			fire.Color = fireColor;
			fire.ColorEnd = endColor;
			fire.Size = 2;
			fire.SizeEnd = 8;
			fire.Speed = 6;
			fire.Gravity = -20;
			fire.Lifetime = 0.5;
			fire.Amount = 0;

			// Each flame flies forward as it ages: a sprite's Offset is right, up and out (forward here)
			fire.Particle = p =>
			{
				p.Offset = new Vector3( 0, 0, p.Age * reach );
			};

			var smoke = Sprite();
			smoke.Shader = Shader.LitSmoke;
			smoke.Picture = Picture.Soft;
			smoke.Solid = true;
			smoke.Spread = 0.5;
			smoke.Color = Color.Parse( "#505050" );
			smoke.ColorEnd = new Color( 0.5, 0.5, 0.5, 0 );
			smoke.Size = 0.8;
			smoke.SizeEnd = 3;
			smoke.Speed = 1;
			smoke.Gravity = -12;
			smoke.Lifetime = 1.4;

			var light = Light();
			light.Offset = new Vector3( 10, 0, 0 );
			light.Color = fireColor;
			light.Size = 100;

			void OnUpdate( float dt )
			{
				var breathing = t % every < breath;
				fire.Amount = breathing ? 45 : 0;
				smoke.Amount = breathing ? 0 : 3;
				light.Amount = breathing ? 1.6 + 0.4 * Math.Noise( t * 10 ) : 0;
			}
			"""
		} );

		list.Add( new PicassoEffectPreset
		{
			Name = "Electric body",
			Category = "Electricity",
			Summary = "Sparks crackling all over the body, blue flashes between them and a light that stutters like a bad bulb.",
			Source = """
			// Electric body: sparks crackling all over the body, blue flashes between them and a light that stutters
			Effect.Name = "Electric body";
			Effect.Joint = Joint.Hips;
			Effect.Offset = new Vector3( 0, 0, 12 );

			// Change these
			var sparkColor = Color.Parse( "#bfe0ff" );
			var flashColor = Color.Parse( "#3a7aff" );
			var crackle = 14; // how often a second it changes

			// Bright sparks shooting out all over the body, gone almost at once
			var sparks = Sprite();
			sparks.Shader = Shader.Sparks;
			sparks.ComesFrom = ComesFrom.Sphere;
			sparks.Spread = 30;
			sparks.Color = Color.White;
			sparks.ColorEnd = sparkColor;
			sparks.Size = 1.5;
			sparks.SizeEnd = 0.2;
			sparks.Speed = 40;
			sparks.Lifetime = 0.15;

			// Big quick flashes between them
			var flashes = Sprite();
			flashes.ComesFrom = ComesFrom.Sphere;
			flashes.Spread = 28;
			flashes.Color = flashColor;
			flashes.Size = 12;
			flashes.SizeEnd = 4;
			flashes.Speed = 0;
			flashes.Lifetime = 0.08;
			flashes.Follow = true;

			var light = Light();
			light.Color = flashColor;
			light.Size = 70;

			void OnUpdate( float dt )
			{
				// Math.Random gives the same number for the same seed, so a new value comes each 1/crackle second
				var beat = Math.Floor( t * crackle );
				var jolt = Math.Random( beat );
				sparks.Amount = 30 + jolt * 60;
				flashes.Amount = jolt > 0.6 ? 40 : 0;
				light.Amount = jolt > 0.3 ? 0.4 + jolt * 1.2 : 0.1;
			}
			"""
		} );

		list.Add( new PicassoEffectPreset
		{
			Name = "Tesla hands",
			Category = "Electricity",
			Summary = "Jagged arcs of lightning crackling out of both hands, redrawn many times a second, with sparks and a blue glow.",
			Source = """
			// Tesla hands: jagged arcs of lightning crackling out of both hands, redrawn many times a second
			Effect.Name = "Tesla hands";

			// Change these
			var arcColor = Color.Parse( "#aee4ff" );
			var arcs = 2; // arcs from each hand
			var redraw = 0.07; // seconds between new arcs

			// An arc: a few steps out from the hand in a random 3D direction, each step knocked sideways
			void Bolt( Shape s, float seed )
			{
				var dx = Math.Random( seed ) * 2 - 1;
				var dy = Math.Random( seed + 1 ) * 2 - 1;
				var dz = Math.Random( seed + 2 ) * 2 - 1;
				var x = 0;
				var y = 0;
				var z = 0;
				for ( var k = 0; k < 5; k++ )
				{
					s.Point( x, y, z );
					var kick = Math.Random( seed + k + 3 ) - 0.5;
					x += dx * 0.5 + kick * 0.4;
					y += dy * 0.5 - kick * 0.3;
					z += dz * 0.5;
				}

				s.EndLine();
			}

			var shapes = new[] { Shape(), Shape() };
			var hands = new[] { Joint.LeftHand, Joint.RightHand };
			var lights = new[] { Light(), Light() };
			for ( var h = 0; h < 2; h++ )
			{
				var drawn = Draw( shapes[h] );
				drawn.Joint = hands[h];
				drawn.Scale = 4;
				drawn.Width = 0.15;
				drawn.Color = arcColor;

				lights[h].Joint = hands[h];
				lights[h].Color = arcColor;
				lights[h].Size = 40;

				var sparks = Sprite();
				sparks.Joint = hands[h];
				sparks.Color = Color.White;
				sparks.ColorEnd = arcColor;
				sparks.Size = 0.8;
				sparks.SizeEnd = 0.1;
				sparks.Speed = 25;
				sparks.Gravity = 80;
				sparks.Lifetime = 0.3;
				sparks.Amount = 15;
			}

			var wait = 0;

			void OnUpdate( float dt )
			{
				// Rebuilding a shape is the costly part, so it happens only every redraw seconds
				wait -= dt;
				if ( wait > 0 ) return;
				wait = redraw;
				var round = Math.Floor( t / redraw ) * 31;
				for ( var h = 0; h < 2; h++ )
				{
					shapes[h].Clear();
					for ( var a = 0; a < arcs; a++ ) Bolt( shapes[h], round + h * 100 + a * 17 );
					lights[h].Amount = 0.5 + Math.Random( round + h ) * 1.2;
				}
			}
			"""
		} );

		list.Add( new PicassoEffectPreset
		{
			Name = "Thunder landing",
			Category = "Electricity",
			Summary = "Land from a jump and a bolt of lightning strikes where you stand, scattering sparks and leaving a scorch mark.",
			Source = """
			// Thunder landing: land and a bolt of lightning strikes where you stand, scattering sparks and leaving a scorch
			Effect.Name = "Thunder landing";
			Effect.Joint = Joint.Ground;

			// Change these
			var boltColor = Color.Parse( "#e8f4ff" );
			var minFall = 200; // inches a second you must fall for a strike
			var height = 4; // shape units tall (times Scale, inches)

			// The bolt: one jagged line from high above down to the ground, with a short branch
			var shape = Shape();
			void Strike( float seed )
			{
				shape.Clear();
				var x = 0;
				var branchX = 0;
				var branchY = 0;
				for ( var k = 0; k <= 8; k++ )
				{
					var y = height * (1 - k / 8);
					shape.Point( x, y );
					if ( k == 3 )
					{
						branchX = x;
						branchY = y;
					}

					x += Math.Random( seed + k ) * 0.6 - 0.3;
				}

				shape.EndLine();
				shape.Point( branchX, branchY );
				shape.Point( branchX + 0.5, branchY - 0.6 );
				shape.Point( branchX + 0.4, branchY - 1.1 );
				shape.EndLine();
			}

			var bolt = Draw( shape );
			bolt.Facing = Facing.Camera;
			bolt.Scale = 20;
			bolt.Width = 0.6;
			bolt.Color = boltColor;
			bolt.Off = true;

			var sparks = Sprite();
			sparks.Shader = Shader.Sparks;
			sparks.ComesFrom = ComesFrom.Ring;
			sparks.Facing = Facing.Flat;
			sparks.Spread = 4;
			sparks.Color = Color.White;
			sparks.ColorEnd = Color.Parse( "#5a9aff" );
			sparks.Size = 1.2;
			sparks.SizeEnd = 0.2;
			sparks.Speed = 80;
			sparks.Gravity = 120;
			sparks.Lifetime = 0.6;
			sparks.Amount = 0;

			// The scorch: one dark solid sprite left on the ground
			var scorch = Sprite();
			scorch.Shader = Shader.Soft;
			scorch.Facing = Facing.Flat;
			scorch.Offset = new Vector3( 0, 0, 0.3 );
			scorch.Picture = Picture.Soft;
			scorch.Solid = true;
			scorch.Color = Color.Parse( "#1a1410" );
			scorch.ColorEnd = new Color( 0.1, 0.08, 0.06, 0 );
			scorch.Size = 14;
			scorch.Speed = 0;
			scorch.Lifetime = 3;
			scorch.Amount = 0;

			var light = Light();
			light.Offset = new Vector3( 0, 0, 30 );
			light.Color = boltColor;
			light.Size = 250;
			light.Amount = 0;

			// Seconds the strike still shows
			var showing = 0;

			void OnUpdate( float dt )
			{
				if ( showing <= 0 ) return;
				showing -= dt;
				// It flickers once halfway, as real lightning does
				if ( showing < 0.15 && showing + dt >= 0.15 ) Strike( t * 7 );
				bolt.Off = showing <= 0;
				light.Amount = Math.Max( 0, showing * 12 );
			}

			void OnLand( float fallSpeed )
			{
				if ( fallSpeed < minFall ) return;
				var strength = Math.Clamp( fallSpeed / 600, 0.3, 1 );
				Strike( t * 13 );
				showing = 0.3;
				bolt.Off = false;
				sparks.Emit( 40 * strength );
				scorch.Emit( 1 );
			}
			"""
		} );

		list.Add( new PicassoEffectPreset
		{
			Name = "Heat haze",
			Category = "Fire",
			Summary = "The air shimmers round you like over hot tarmac, with a few embers rising through it.",
			Source = """
			// Heat haze: the air shimmers round you like over hot tarmac, with a few embers rising through it
			Effect.Name = "Heat haze";
			Effect.Joint = Joint.Chest;

			// Change these
			var strength = 0.6; // how strongly the air bends, 0 to 1

			// The haze: puffs you can't see that bend what is behind them as they rise
			var haze = Sprite();
			haze.Shader = Shader.Heat;
			haze.ShaderAmount = strength;
			haze.ComesFrom = ComesFrom.Sphere;
			haze.Spread = 10;
			haze.Size = 12;
			haze.SizeEnd = 18;
			haze.Speed = 6;
			haze.Gravity = -20;
			haze.Lifetime = 1.6;
			haze.Amount = 12;

			// A few embers drifting up through it, streaking as they go
			var embers = Sprite();
			embers.Shader = Shader.Sparks;
			embers.Color = Color.Parse( "#ffb040" );
			embers.ComesFrom = ComesFrom.Sphere;
			embers.Spread = 8;
			embers.Size = 0.5;
			embers.Speed = 10;
			embers.Gravity = -40;
			embers.Lifetime = 1.2;
			embers.Amount = 6;
			"""
		} );

		list.Add( new PicassoEffectPreset
		{
			Name = "Burning ash",
			Category = "Fire",
			Summary = "Flakes of ash peel off you and burn away along glowing edges as they drift up.",
			Source = """
			// Burning ash: flakes of ash peel off you and burn away along glowing edges as they drift up
			Effect.Name = "Burning ash";
			Effect.Joint = Joint.Chest;

			// Change these
			var ashColor = Color.Parse( "#3a3430" );
			var edge = 0.7; // how wide the burning edge is, 0 to 1

			var ash = Sprite();
			ash.Shader = Shader.Dissolve;
			ash.ShaderAmount = edge;
			ash.Solid = true;
			ash.Color = ashColor;
			ash.ComesFrom = ComesFrom.Sphere;
			ash.Spread = 12;
			ash.Size = 2;
			ash.SizeEnd = 3;
			ash.Speed = 8;
			ash.Gravity = -18;
			ash.Lifetime = 2.5;
			ash.Amount = 14;
			ash.Particle = p =>
			{
				// Each flake tumbles slowly as it rises
				p.Rotation = p.Seed * 360 + p.Age * 40;
			};
			"""
		} );
	}
}
