/// <summary>Preset effects that answer moves: jumps, landings, running and crouching (the On... events).</summary>
public static class PicassoPresetsMoves
{
	public static void AddTo( List<PicassoEffectPreset> list )
	{
		list.Add( new PicassoEffectPreset
		{
			Name = "Confetti burst",
			Category = "Moves",
			Summary = "Confetti in four colours thrown up when you jump and scattered again when you land.",
			Source = """
			// Confetti burst: confetti in four colours thrown up when you jump and scattered again when you land
			Effect.Name = "Confetti burst";
			Effect.Joint = Joint.Chest;

			// Change these
			var colors = new[] { Color.Parse( "#ff4a6a" ), Color.Parse( "#ffd23a" ), Color.Parse( "#3ad0ff" ), Color.Parse( "#7aff6a" ) };
			var pieces = 10; // pieces of each colour a jump

			// One layer a colour, made only by Emit: solid bits thrown out fast and pulled down hard
			var layers = new[] { Sprite(), Sprite(), Sprite(), Sprite() };
			for ( var k = 0; k < layers.Count; k++ )
			{
				var bits = layers[k];
				bits.ComesFrom = ComesFrom.Sphere;
				bits.Spread = 4;
				bits.Solid = true;
				bits.Color = colors[k];
				bits.Size = 1.2;
				bits.SizeEnd = 0.8;
				bits.Speed = 140;
				bits.Gravity = 220;
				bits.Lifetime = 1.4;
				bits.Amount = 0;
			}

			void OnJump()
			{
				foreach ( var bits in layers ) bits.Emit( pieces );
			}

			void OnLand( float fallSpeed )
			{
				// A smaller scatter, bigger the harder you land
				var n = Math.Min( fallSpeed / 80, pieces );
				foreach ( var bits in layers ) bits.Emit( n );
			}
			"""
		} );

		list.Add( new PicassoEffectPreset
		{
			Name = "Shockwave",
			Category = "Moves",
			Summary = "Land hard and two rings of light blast out across the ground with a flash, leaving cracks under you.",
			Source = """
			// Shockwave: land hard and two rings of light blast out across the ground with a flash, leaving cracks
			Effect.Name = "Shockwave";
			Effect.Joint = Joint.Ground;
			Effect.Offset = new Vector3( 0, 0, 0.5 );

			// Change these
			var waveColor = Color.Parse( "#fff2d0" );
			var reach = 30; // shape scale the wave grows to on the hardest landing
			var minFall = 250; // inches a second of fall for a wave

			var circle = Shape();
			circle.Circle( 1, 40 );
			var waves = new[] { Draw( circle ), Draw( circle ) };
			foreach ( var wave in waves )
			{
				wave.Facing = Facing.Flat;
				wave.Off = true;
			}

			// Cracks: jagged lines out from the middle, drawn new for each landing
			var cracks = Shape();
			var crackDrawn = Draw( cracks );
			crackDrawn.Facing = Facing.Flat;
			crackDrawn.Scale = 14;
			crackDrawn.Width = 0.3;

			// A flash of light as it hits
			var flash = Light();
			flash.Offset = new Vector3( 0, 0, 12 );
			flash.Color = waveColor;
			flash.Size = 160;
			flash.Amount = 0;

			// Seconds since the landing, and how hard it was (0 to 1)
			var age = 9;
			var strength = 0;

			void OnUpdate( float dt )
			{
				if ( age > 2 ) return;
				age += dt;
				for ( var k = 0; k < 2; k++ )
				{
					// The second ring starts a tenth of a second later; each takes half a second
					var life = Math.Clamp( (age - k * 0.1) / 0.5, 0, 1 );
					waves[k].Off = life <= 0 || life >= 1;
					waves[k].Scale = 2 + life * reach * strength;
					waves[k].Width = 1.5 * (1 - life) + 0.1;
					waves[k].Color = new Color( waveColor.R, waveColor.G, waveColor.B, 1 - life );
				}

				crackDrawn.Color = new Color( 0.1, 0.08, 0.06, Math.Clamp( 2 - age, 0, 1 ) );
				flash.Amount = 3 * strength * Math.Clamp( 1 - age / 0.3, 0, 1 );
			}

			void OnLand( float fallSpeed )
			{
				if ( fallSpeed < minFall ) return;
				strength = Math.Clamp( fallSpeed / 800, 0.3, 1 );
				age = 0;
				cracks.Clear();
				for ( var c = 0; c < 6; c++ )
				{
					var a = (c + Math.Random( t + c ) * 0.6) / 6 * Math.PI * 2;
					var x = 0;
					var y = 0;
					for ( var k = 0; k < 4; k++ )
					{
						cracks.Point( x, y );
						var bend = a + (Math.Random( t * 3 + c * 5 + k ) - 0.5) * 0.9;
						x += Math.Cos( bend ) * 0.25 * strength;
						y += Math.Sin( bend ) * 0.25 * strength;
					}

					cracks.EndLine();
				}
			}
			"""
		} );

		list.Add( new PicassoEffectPreset
		{
			Name = "Rocket jump",
			Category = "Moves",
			Summary = "Jump and rockets fire from both feet for a moment, each trailing smoke, with a glow lighting you from below.",
			Source = """
			// Rocket jump: jump and rockets fire from both feet for a moment, each trailing smoke, with a glow from below
			Effect.Name = "Rocket jump";

			// Change these
			var flameColor = Color.Parse( "#fff0a0" );
			var burnColor = Color.Parse( "#ff4a10" );
			var burn = 0.6; // seconds the rockets fire

			// A jet from a foot: embers shot downwards (positive gravity pulls them down fast)
			Layer Jet( var joint )
			{
				var j = Sprite();
				j.Joint = joint;
				j.Picture = Picture.Ember;
				j.Spread = 1;
				j.Color = flameColor;
				j.ColorEnd = burnColor;
				j.Size = 3;
				j.SizeEnd = 0.5;
				j.Speed = 15;
				j.Gravity = 400;
				j.Lifetime = 0.25;
				j.Amount = 0;
				return j;
			}

			var jets = new[] { Jet( Joint.LeftFoot ), Jet( Joint.RightFoot ) };

			// Smoke left behind each rocket: solid puffs that hang where they were let go and spread
			Layer Smoke( var joint )
			{
				var s = Sprite();
				s.Joint = joint;
				s.Picture = Picture.Soft;
				s.Solid = true;
				s.Spread = 1;
				s.Color = Color.Parse( "#9a9a9a" );
				s.ColorEnd = new Color( 0.75, 0.75, 0.75, 0 );
				s.Size = 2;
				s.SizeEnd = 7;
				s.Speed = 4;
				s.Gravity = -6;
				s.Lifetime = 1.1;
				s.Amount = 0;
				return s;
			}

			var smokes = new[] { Smoke( Joint.LeftFoot ), Smoke( Joint.RightFoot ) };

			var light = Light();
			light.Joint = Joint.Hips;
			light.Offset = new Vector3( 0, 0, -20 );
			light.Color = burnColor;
			light.Size = 120;
			light.Amount = 0;

			// Seconds of burn left
			var firing = 0;

			void OnUpdate( float dt )
			{
				firing = Math.Max( 0, firing - dt );
				var power = firing / burn;
				foreach ( var jet in jets ) jet.Amount = power > 0 ? 70 : 0;
				foreach ( var smoke in smokes ) smoke.Amount = power > 0 ? 30 : 0;
				light.Amount = power * 2 + (power > 0 ? 0.3 * Math.Noise( t * 20 ) : 0);
			}

			void OnJump()
			{
				firing = burn;
			}

			void OnLand( float fallSpeed )
			{
				firing = 0;
			}
			"""
		} );

		list.Add( new PicassoEffectPreset
		{
			Name = "Speed lines",
			Category = "Moves",
			Summary = "Comic-book speed lines streaming behind you when you sprint, redrawn constantly so they flicker.",
			Source = """
			// Speed lines: comic-book speed lines streaming behind you when you sprint, redrawn constantly so they flicker
			Effect.Name = "Speed lines";
			Effect.Joint = Joint.Chest;

			// Change these
			var lineColor = Color.Parse( "#ffffff" );
			var count = 12;
			var sprint = 250; // inches a second before they show
			var redraw = 0.05; // seconds between new lines

			// The lines lie along z, which is out of the shape's plane: forward with Facing.Forward, so negative z is
			// behind you
			var lines = Shape();
			var drawn = Draw( lines );
			drawn.Scale = 14;
			drawn.Width = 0.12;
			drawn.Off = true;

			var wait = 0;

			void OnUpdate( float dt )
			{
				var fast = Math.Clamp( (speed - sprint) / sprint, 0, 1 );
				drawn.Off = fast <= 0;
				if ( fast <= 0 ) return;
				drawn.Color = new Color( lineColor.R, lineColor.G, lineColor.B, 0.3 + fast * 0.6 );
				wait -= dt;
				if ( wait > 0 ) return;
				wait = redraw;
				lines.Clear();
				var round = Math.Floor( t / redraw ) * 37;
				for ( var k = 0; k < count; k++ )
				{
					var x = Math.Random( round + k ) * 2.4 - 1.2;
					var y = Math.Random( round + k + 50 ) * 2.6 - 1.6;
					var start = -0.5 - Math.Random( round + k + 99 ) * 0.5;
					lines.Line( new Vector3( x, y, start ), new Vector3( x, y, start - 0.6 - fast ) );
				}
			}
			"""
		} );

		list.Add( new PicassoEffectPreset
		{
			Name = "Charge up",
			Category = "Moves",
			Summary = "Crouch to gather energy spiralling into a growing ball in front of you; stand up to release it in a blast.",
			Source = """
			// Charge up: crouch to gather energy spiralling into a growing ball in front of you; stand to release it
			Effect.Name = "Charge up";
			Effect.Joint = Joint.Chest;
			Effect.Offset = new Vector3( 10, 0, -4 );

			// Change these
			var energyColor = Color.Parse( "#7ae0ff" );
			var hotColor = Color.Parse( "#ffffff" );
			var fullAfter = 1.5; // seconds of crouching to charge fully
			var pull = 20; // inches the energy comes in from

			// Energy spiralling in: kept sprites that each start out wide and end in the middle over their life
			var gather = Sprite();
			gather.Keep = 16;
			gather.Size = 1.2;
			gather.Lifetime = 0.6;
			gather.Color = energyColor;
			gather.Off = true;
			gather.Particle = p =>
			{
				var a = p.Seed * 6.28 + p.Life * 3;
				var r = (1 - p.Life) * pull;
				p.Offset = new Vector3( Math.Cos( a ) * r, Math.Sin( a ) * r, 0 );
			};

			// The ball: one kept sprite, growing with the charge
			var ball = Sprite();
			ball.Keep = 1;
			ball.Lifetime = 1;
			ball.Color = hotColor;
			ball.Off = true;

			var blast = Sprite();
			blast.ComesFrom = ComesFrom.Sphere;
			blast.Spread = 2;
			blast.Color = hotColor;
			blast.ColorEnd = energyColor;
			blast.Size = 3;
			blast.SizeEnd = 0.3;
			blast.Speed = 120;
			blast.Lifetime = 0.5;
			blast.Amount = 0;

			var light = Light();
			light.Color = energyColor;
			light.Size = 80;
			light.Amount = 0;

			var charge = 0;

			void OnUpdate( float dt )
			{
				if ( crouching ) charge = Math.Min( 1, charge + dt / fullAfter );
				gather.Off = !crouching;
				ball.Off = !crouching;
				ball.Size = 1 + charge * 6 + Math.Sin( t * 30 ) * charge * 0.5;
				if ( crouching ) light.Amount = charge * 1.5;
				else light.Amount = Math.Max( 0, light.Amount - dt * 6 );
			}

			void OnUncrouch()
			{
				blast.Emit( 10 + charge * 40 );
				light.Amount = 1 + charge * 3;
				charge = 0;
			}
			"""
		} );

		list.Add( new PicassoEffectPreset
		{
			Name = "Jump burst",
			Category = "Moves",
			Summary = "A flat ring of light snaps open under your feet as you jump, with a spray of light thrown down from it.",
			Source = """
			// Jump burst: a flat ring of light snaps open under your feet as you jump, with a spray of light thrown down
			Effect.Name = "Jump burst";
			Effect.Joint = Joint.Ground;
			Effect.Offset = new Vector3( 0, 0, 1 );

			// Change these
			var light = Color.Parse( "#8ae8ff" );
			var seconds = 0.35; // how long the ring takes to open

			// The ring, lying flat, hidden until a jump
			var ring = Draw( Shapes.Circle );
			ring.Facing = Facing.Flat;
			ring.Width = 0.6;
			ring.Color = light;
			ring.Off = true;

			// Light thrown out and down round the ring's edge
			var spray = Sprite();
			spray.ComesFrom = ComesFrom.Ring;
			spray.Facing = Facing.Flat;
			spray.Spread = 8;
			spray.Color = light;
			spray.ColorEnd = Color.Parse( "#2a6aff" );
			spray.Size = 1.5;
			spray.SizeEnd = 0.3;
			spray.Speed = 90;
			spray.Gravity = 120;
			spray.Lifetime = 0.5;
			spray.Amount = 0;

			var jumpedAt = -10.0;

			void OnJump()
			{
				jumpedAt = t;
				spray.Emit( 30 );
			}

			void OnUpdate( float dt )
			{
				var k = (t - jumpedAt) / seconds;
				ring.Off = k > 1;
				ring.Scale = 4 + 26 * Math.Min( k, 1 );
				ring.Color = new Color( light.R, light.G, light.B, Math.Clamp( 1 - k, 0, 1 ) );
			}
			"""
		} );

		list.Add( new PicassoEffectPreset
		{
			Name = "Landing dust",
			Category = "Moves",
			Summary = "A hard landing throws a low ring of dust rolling out along the ground, more the harder you land.",
			Source = """
			// Landing dust: a hard landing throws a low ring of dust rolling out along the ground, more the harder you land
			Effect.Name = "Landing dust";
			Effect.Joint = Joint.Ground;

			// Change these
			var dustColor = Color.Parse( "#b09878" );
			var hard = 250; // inches a second of falling before any dust

			// Solid puffs from a ring round the feet, rolling outwards low and slowing as they grow
			var dust = Sprite();
			dust.ComesFrom = ComesFrom.Ring;
			dust.Facing = Facing.Flat;
			dust.Spread = 6;
			dust.Picture = Picture.Soft;
			dust.Solid = true;
			dust.Color = dustColor;
			dust.ColorEnd = new Color( dustColor.R, dustColor.G, dustColor.B, 0 );
			dust.Size = 3;
			dust.SizeEnd = 10;
			dust.Speed = 70;
			dust.Gravity = -6;
			dust.Lifetime = 1.1;
			dust.Amount = 0;

			void OnLand( float fallSpeed )
			{
				if ( fallSpeed < hard ) return;
				dust.Emit( Math.Clamp( (fallSpeed - hard) / 15, 8, 48 ) );
			}
			"""
		} );

		list.Add( new PicassoEffectPreset
		{
			Name = "Death poof",
			Category = "Moves",
			Summary = "You go out in a cartoon puff of white smoke with little stars, right where you fall.",
			Source = """
			// Death poof: you go out in a cartoon puff of white smoke with little stars, right where you fall
			Effect.Name = "Death poof";
			Effect.Joint = Joint.Hips;

			// Big soft solid puffs, swelling as they fade
			var puff = Sprite();
			puff.ComesFrom = ComesFrom.Sphere;
			puff.Spread = 14;
			puff.Picture = Picture.Soft;
			puff.Solid = true;
			puff.Color = Color.Parse( "#f4f4f4" );
			puff.ColorEnd = Color.Parse( "#c8c8d0" );
			puff.Size = 10;
			puff.SizeEnd = 22;
			puff.Speed = 30;
			puff.Gravity = -15;
			puff.Lifetime = 1.4;
			puff.Amount = 0;

			// Stars bursting out of it, twinkling
			var stars = Sprite();
			stars.ComesFrom = ComesFrom.Sphere;
			stars.Spread = 6;
			stars.Color = Color.Parse( "#fff27a" );
			stars.Size = 1.5;
			stars.Speed = 80;
			stars.Gravity = 60;
			stars.Lifetime = 1;
			stars.Amount = 0;
			stars.Particle = p =>
			{
				p.Alpha = 0.5 + 0.5 * Math.Sin( p.Age * 30 + p.Seed * 6 );
			};

			void OnDeath()
			{
				puff.Emit( 24 );
				stars.Emit( 16 );
			}
			"""
		} );

		list.Add( new PicassoEffectPreset
		{
			Name = "Respawn shimmer",
			Category = "Moves",
			Summary = "When you come back, a spiral of sparkles climbs round you and a soft light fades out over two seconds.",
			Source = """
			// Respawn shimmer: when you come back, a spiral of sparkles climbs round you and a soft light fades out
			Effect.Name = "Respawn shimmer";
			Effect.Joint = Joint.Ground;
			Effect.Hidden = true;

			// Change these
			var shimmer = Color.Parse( "#bfe8ff" );
			var seconds = 2.5;

			// Sparkles kept round a ring at the feet, each climbing the body as it lives
			var sparkles = Sprite();
			sparkles.ComesFrom = ComesFrom.Ring;
			sparkles.Facing = Facing.Flat;
			sparkles.Spread = 14;
			sparkles.Keep = 24;
			sparkles.Lifetime = 1.2;
			sparkles.Color = shimmer;
			sparkles.Size = 1.2;
			sparkles.Spin = 180;
			sparkles.Particle = p =>
			{
				var k = Math.Frac( p.Age / 1.2 + p.Index / p.Count );
				p.Offset = new Vector3( 0, 0, -k * 72 );
				p.Alpha = Math.Sin( k * Math.PI );
			};

			var glow = Light();
			glow.Color = shimmer;
			glow.Size = 90;
			glow.Offset = new Vector3( 0, 0, 20 );

			var shownAt = 0.0;

			void OnRespawn()
			{
				shownAt = t;
				Effect.Show( seconds );
			}

			void OnUpdate( float dt )
			{
				glow.Amount = 2 * Math.Clamp( 1 - (t - shownAt) / seconds, 0, 1 );
			}
			"""
		} );

		list.Add( new PicassoEffectPreset
		{
			Name = "Footstep sparks",
			Category = "Moves",
			Summary = "Sparks skitter off your heels while you run flat out, and a shower of them when you stop running.",
			Source = """
			// Footstep sparks: sparks skitter off your heels while you run flat out, and a shower when you stop running
			Effect.Name = "Footstep sparks";

			// Change these
			var hot = Color.Parse( "#ffd27a" );
			var perSecond = 30;

			// Sparks from a heel, thrown back and up, bouncing down fast
			Layer Heel( var joint )
			{
				var s = Sprite();
				s.Joint = joint;
				s.Offset = new Vector3( -3, 0, 0 );
				s.ComesFrom = ComesFrom.Point;
				s.Picture = Picture.Ember;
				s.Color = hot;
				s.ColorEnd = Color.Parse( "#ff5a1a" );
				s.Size = 0.9;
				s.SizeEnd = 0.2;
				s.Speed = 60;
				s.Gravity = 300;
				s.Lifetime = 0.4;
				s.Amount = 0;
				return s;
			}

			var left = Heel( Joint.LeftFoot );
			var right = Heel( Joint.RightFoot );

			void OnSprint()
			{
				left.Amount = perSecond;
				right.Amount = perSecond;
			}

			void OnStopSprint()
			{
				left.Amount = 0;
				right.Amount = 0;
				left.Emit( 12 );
				right.Emit( 12 );
			}
			"""
		} );
	}
}
