/// <summary>Preset effects of drawn symbols and lights that move round you: hearts, stars, orbits and sparkles.</summary>
public static class PicassoPresetsSymbols
{
	public static void AddTo( List<PicassoEffectPreset> list )
	{
		list.Add( new PicassoEffectPreset
		{
			Name = "Hearts",
			Category = "Hearts",
			Summary = "Drawn hearts floating up from the chest, swaying and tilting, growing and shrinking away as they rise.",
			Source = """
			// Hearts: drawn hearts floating up from the chest, swaying and tilting, growing and shrinking away as they rise
			Effect.Name = "Hearts";
			Effect.Joint = Joint.Chest;
			Effect.Offset = new Vector3( 6, 0, 2 );

			// Change these
			var heartColor = Color.Parse( "#ff3d7f" );
			var count = 5; // hearts in the air at once
			var riseSpeed = 0.35; // trips up a second

			// One stock heart, kept, and stamped into a shape that is redrawn every frame
			var heart = Shapes.Heart;
			var hearts = Shape();
			var drawn = Draw( hearts );
			drawn.Facing = Facing.Camera;
			drawn.Scale = 6;
			drawn.Width = 0.3;
			drawn.Color = heartColor;

			var glow = Sprite();
			glow.Spread = 3;
			glow.Color = Color.Parse( "#ff9ab8" );
			glow.Size = 1;
			glow.SizeEnd = 0.2;
			glow.Speed = 2;
			glow.Gravity = -15;
			glow.Lifetime = 1.5;
			glow.Amount = 4;

			void OnUpdate( float dt )
			{
				hearts.Clear();
				for ( var k = 0; k < count; k++ )
				{
					// Each heart is somewhere on its trip up (0 to 1), spaced out evenly
					var phase = Math.Frac( t * riseSpeed + k / count );
					var x = Math.Sin( phase * 6 + k * 2 ) * 0.6;
					var size = 0.05 + 0.3 * Math.Sin( phase * Math.PI );
					hearts.Add( heart, x, phase * 4, size, Math.Sin( t * 2 + k ) * 15 );
				}
			}
			"""
		} );

		list.Add( new PicassoEffectPreset
		{
			Name = "Heartbeat",
			Category = "Hearts",
			Summary = "A big heart on the chest thumping lub-dub with an echo ring at each beat; your heart races when you run.",
			Source = """
			// Heartbeat: a big heart on the chest thumping lub-dub with an echo at each beat, racing when you run
			Effect.Name = "Heartbeat";
			Effect.Joint = Joint.Chest;
			Effect.Offset = new Vector3( 7, 0, 2 );

			// Change these
			var heartColor = Color.Parse( "#e8102a" );
			var resting = 1.1; // beats a second standing
			var racing = 2.4; // beats a second running
			var size = 4; // inches a shape unit

			var heart = Draw( Shapes.Heart );
			heart.Scale = size;
			heart.Width = 0.4;
			heart.Color = heartColor;

			// The echo: the same heart's outline, growing and fading after each beat
			var echo = Draw( Shapes.Heart );
			echo.Width = 0.2;

			var light = Light();
			light.Color = heartColor;
			light.Size = 50;

			// A quick bump: 1 at x = 0, falling to nothing either side (a bell curve)
			float Bump( float x )
			{
				return Math.Exp( -x * x * 150 );
			}

			var phase = 0;
			var rate = resting;

			void OnUpdate( float dt )
			{
				rate += ((moving ? racing : resting) - rate) * Math.Min( dt, 1 );
				phase = Math.Frac( phase + dt * rate );
				// Lub, then a softer dub a quarter beat later
				var beat = Bump( phase ) + 0.6 * Bump( phase - 0.22 );
				heart.Scale = size * (1 + beat * 0.3);
				light.Amount = 0.3 + beat * 1.2;
				echo.Scale = size * (1 + phase * 1.5);
				echo.Color = new Color( heartColor.R, heartColor.G, heartColor.B, Math.Max( 0, 1 - phase * 2 ) );
			}
			"""
		} );

		list.Add( new PicassoEffectPreset
		{
			Name = "Dizzy stars",
			Category = "Stars",
			Summary = "Cartoon stars circling the head; land hard and they whirl round fast and wide for a few seconds.",
			Source = """
			// Dizzy stars: cartoon stars circling the head; land hard and they whirl round fast and wide for a few seconds
			Effect.Name = "Dizzy stars";
			Effect.Joint = Joint.Crown;
			Effect.Offset = new Vector3( 0, 0, 2 );

			// Change these
			var starColor = Color.Parse( "#ffe03a" );
			var count = 5;
			var hardLanding = 400; // inches a second of fall that makes you dizzy
			var dizzyFor = 3; // seconds

			// The ring is drawn facing the camera, squashed into an ellipse so it looks seen from the side;
			// stars in front (sin above 0) are drawn bigger than the ones behind
			var star = Shapes.Star5;
			var stars = Shape();
			var drawn = Draw( stars );
			drawn.Facing = Facing.Camera;
			drawn.Scale = 7;
			drawn.Width = 0.3;
			drawn.Color = starColor;

			var dizzy = 0;
			var turn = 0;

			void OnUpdate( float dt )
			{
				dizzy = Math.Max( 0, dizzy - dt );
				var wild = Math.Min( dizzy, 1 );
				turn += dt * (1.5 + wild * 6);
				var wide = 1 + wild * 0.4;
				stars.Clear();
				for ( var k = 0; k < count; k++ )
				{
					var a = turn + k / count * Math.PI * 2;
					var size = 0.17 + 0.06 * Math.Sin( a );
					stars.Add( star, Math.Cos( a ) * wide, Math.Sin( a ) * 0.3 * wide, size, t * 180 );
				}
			}

			void OnLand( float fallSpeed )
			{
				if ( fallSpeed > hardLanding ) dizzy = dizzyFor;
			}
			"""
		} );

		list.Add( new PicassoEffectPreset
		{
			Name = "Constellation",
			Category = "Stars",
			Summary = "The Big Dipper on your back: seven twinkling stars joined by faint lines, drifting gently.",
			Source = """
			// Constellation: the Big Dipper on your back, seven twinkling stars joined by faint lines, drifting gently
			Effect.Name = "Constellation";
			Effect.Joint = Joint.Chest;
			Effect.Offset = new Vector3( -8, 0, 4 );

			// Change these
			var starColor = Color.Parse( "#f0f4ff" );
			var lineColor = new Color( 0.5, 0.65, 1, 0.45 );
			var size = 8; // inches a shape unit

			// Where the stars are, in shape units: the handle, then the bowl
			var xs = new[] { -1.5, -0.9, -0.4, 0.1, 0.2, 1.0, 1.1 };
			var ys = new[] { 0.6, 0.55, 0.35, 0.15, -0.4, -0.45, 0.1 };

			// The lines join them in order, and the bowl closes back to the fourth star
			var lines = Shape();
			for ( var k = 0; k < xs.Count; k++ ) lines.Point( xs[k], ys[k] );
			lines.Point( xs[3], ys[3] );
			lines.EndLine();

			var drawn = Draw( lines );
			drawn.Facing = Facing.Back;
			drawn.Scale = size;
			drawn.Width = 0.12;
			drawn.Color = lineColor;

			// One kept sprite a star, all made at the middle and moved to their places with Offset (inches: units * size)
			var stars = Sprite();
			stars.Facing = Facing.Back;
			stars.Keep = 7;
			stars.Size = 1.8;
			stars.Lifetime = 5;
			stars.Color = starColor;
			stars.Particle = p =>
			{
				p.Offset = new Vector3( xs[p.Index] * size, ys[p.Index] * size, 0 );
				p.Alpha = 0.6 + 0.4 * Math.Sin( t * 3 + p.Index * 2 );
			};

			void OnUpdate( float dt )
			{
				// Both layers drift together, so the lines stay on the stars
				var drift = new Vector3( 0, Math.Sin( t * 0.4 ) * 1.5, Math.Sin( t * 0.7 ) * 1 );
				drawn.Offset = drift;
				stars.Offset = drift;
			}
			"""
		} );

		list.Add( new PicassoEffectPreset
		{
			Name = "Magic orbs",
			Category = "Orbits",
			Summary = "Two glowing orbs circling the waist, each leaving a streak, and a third bobbing beside the head.",
			Source = """
			// Magic orbs: two glowing orbs circling the waist, each leaving a streak, and a third bobbing beside the head
			Effect.Name = "Magic orbs";
			Effect.Joint = Joint.Hips;

			// Change these
			var orbit = 16; // inches from the body
			var orbitSpeed = 1.6; // radians a second

			// An orb: a stream of glows made where the orb is now and left behind (Follow off), so it draws a streak
			Layer Orb( var color )
			{
				var o = Sprite();
				o.Color = color;
				o.ColorEnd = Color.Parse( "#20104a" );
				o.Size = 3.4;
				o.SizeEnd = 0.5;
				o.Speed = 0;
				o.Lifetime = 0.35;
				o.Amount = 45;
				return o;
			}

			var purple = Orb( Color.Parse( "#c060ff" ) );
			var blue = Orb( Color.Parse( "#4aa0ff" ) );
			var pink = Orb( Color.Parse( "#ff7ad0" ) );
			pink.Joint = Joint.Head;
			pink.Size = 2.6;

			var light = Light();
			light.Offset = new Vector3( 0, 0, 4 );
			light.Color = Color.Parse( "#a070ff" );
			light.Size = 60;

			void OnUpdate( float dt )
			{
				// Moving the layer's Offset round a circle (forward, left, up) carries the orb round the body
				var a = t * orbitSpeed;
				purple.Offset = new Vector3( Math.Cos( a ) * orbit, Math.Sin( a ) * orbit, 6 );
				blue.Offset = new Vector3( Math.Cos( a + Math.PI ) * orbit, Math.Sin( a + Math.PI ) * orbit, -2 );
				// The pink one wanders beside the head
				pink.Offset = new Vector3( 2 + Math.Noise( t ) * 3, 11 + Math.Noise( t + 20 ) * 3, 4 + Math.Noise( t + 40 ) * 3 );
				light.Amount = 0.8 + 0.25 * Math.Sin( t * 3.8 );
			}
			"""
		} );

		list.Add( new PicassoEffectPreset
		{
			Name = "Atom",
			Category = "Orbits",
			Summary = "Three tilted orbits drawn round the body like an atom, each with an electron racing along it.",
			Source = """
			// Atom: three tilted orbits drawn round the body like an atom, each with an electron racing along it
			Effect.Name = "Atom";
			Effect.Joint = Joint.Chest;

			// Change these
			var orbitColor = new Color( 0.45, 0.85, 1, 0.6 );
			var electronColor = Color.Parse( "#e8fbff" );
			var radius = 16; // inches
			var tilt = 35; // degrees each orbit leans
			var electronSpeed = 3; // radians a second

			// Each orbit is a circle in its own plane: points are cos(a) * U + sin(a) * V, U and V square to each other.
			// With Facing.Flat a shape's x is right, y forward and z up
			var ux = new[] { 0, 0, 0 };
			var uy = new[] { 0, 0, 0 };
			var vx = new[] { 0, 0, 0 };
			var vy = new[] { 0, 0, 0 };
			var vz = new[] { 0, 0, 0 };
			var orbits = Shape();
			var lean = tilt / 180 * Math.PI;
			for ( var k = 0; k < 3; k++ )
			{
				var turn = k / 3 * Math.PI * 2;
				ux[k] = Math.Cos( turn );
				uy[k] = Math.Sin( turn );
				vx[k] = -Math.Sin( turn ) * Math.Cos( lean );
				vy[k] = Math.Cos( turn ) * Math.Cos( lean );
				vz[k] = Math.Sin( lean ) * (k % 2 == 0 ? 1 : -1);
				for ( var j = 0; j <= 32; j++ )
				{
					var a = j / 32 * Math.PI * 2;
					var c = Math.Cos( a );
					var s = Math.Sin( a );
					orbits.Point( c * ux[k] + s * vx[k], c * uy[k] + s * vy[k], s * vz[k] );
				}

				orbits.EndLine();
			}

			var drawn = Draw( orbits );
			drawn.Facing = Facing.Flat;
			drawn.Scale = radius;
			drawn.Width = 0.15;
			drawn.Color = orbitColor;

			// The electrons: three kept sprites in the same frame, each placed on its orbit by Offset
			var electrons = Sprite();
			electrons.Facing = Facing.Flat;
			electrons.Keep = 3;
			electrons.Size = 2.4;
			electrons.Lifetime = 5;
			electrons.Color = electronColor;
			electrons.Particle = p =>
			{
				var k = p.Index;
				var a = t * electronSpeed + k * 2;
				var c = Math.Cos( a ) * radius;
				var s = Math.Sin( a ) * radius;
				p.Offset = new Vector3( c * ux[k] + s * vx[k], c * uy[k] + s * vy[k], s * vz[k] );
			};

			var light = Light();
			light.Color = orbitColor;
			light.Size = 60;
			light.Amount = 0.6;
			"""
		} );

		list.Add( new PicassoEffectPreset
		{
			Name = "Fairy dust",
			Category = "Sparkles",
			Summary = "Glittering dust shed from between the shoulders, blinking on and off as it drifts down behind you.",
			Source = """
			// Fairy dust: glittering dust shed from between the shoulders, blinking as it drifts down behind you
			Effect.Name = "Fairy dust";
			Effect.Joint = Joint.Chest;
			Effect.Offset = new Vector3( -5, 0, 6 );

			// Change these
			var dustColor = Color.Parse( "#e0c8ff" );
			var fadeColor = Color.Parse( "#ff8ad8" );
			var amount = 14; // grains a second

			// Left where it was made, so walking draws a trail of it
			var dust = Sprite();
			dust.ComesFrom = ComesFrom.Sphere;
			dust.Spread = 8;
			dust.Color = dustColor;
			dust.ColorEnd = fadeColor;
			dust.Size = 1;
			dust.SizeEnd = 0.4;
			dust.Speed = 3;
			dust.Gravity = 12;
			dust.Lifetime = 1.5;
			dust.Amount = amount;

			// Glitter blinks: each grain is bright half the time and dim the rest, on its own beat (its Seed)
			dust.Particle = p =>
			{
				p.Alpha = Math.Frac( t * 4 + p.Seed ) < 0.5 ? 1 : 0.25;
			};

			// A few bigger glints that live a moment longer
			var glints = Sprite();
			glints.ComesFrom = ComesFrom.Sphere;
			glints.Spread = 10;
			glints.Color = Color.White;
			glints.ColorEnd = dustColor;
			glints.Size = 2.2;
			glints.SizeEnd = 0;
			glints.Speed = 1;
			glints.Gravity = 6;
			glints.Lifetime = 0.8;
			glints.Amount = 3;
			"""
		} );

		list.Add( new PicassoEffectPreset
		{
			Name = "Fireflies",
			Category = "Sparkles",
			Summary = "A handful of fireflies wandering lazily round you, each blinking its own slow light.",
			Source = """
			// Fireflies: a handful of fireflies wandering lazily round you, each blinking its own slow light
			Effect.Name = "Fireflies";
			Effect.Joint = Joint.Hips;
			Effect.Offset = new Vector3( 0, 0, 10 );

			// Change these
			var flyColor = Color.Parse( "#d4ff5a" );
			var flies = 10;
			var roam = 26; // inches they wander from you
			var lazy = 0.35; // how fast they wander

			// Kept sprites, all at the middle, each moved by its own smooth noise: the second number given to
			// Math.Noise picks a different path for each fly
			var swarm = Sprite();
			swarm.Keep = flies;
			swarm.Size = 1.2;
			swarm.Lifetime = 5;
			swarm.Color = flyColor;
			swarm.Particle = p =>
			{
				var i = p.Index * 7;
				p.Offset = new Vector3( Math.Noise( t * lazy, i ) * roam, Math.Noise( t * lazy, i + 3 ) * roam * 0.7, Math.Noise( t * lazy, i + 5 ) * roam );
				p.Alpha = Math.Max( 0, Math.Sin( t * 1.5 + i ) );
			};
			"""
		} );
	}
}
