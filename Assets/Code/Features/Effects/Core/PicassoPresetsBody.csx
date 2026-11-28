/// <summary>Preset effects held in the hands or worn on the head.</summary>
public static class PicassoPresetsBody
{
	public static void AddTo( List<PicassoEffectPreset> list )
	{
		list.Add( new PicassoEffectPreset
		{
			Name = "Lantern hand",
			Category = "Hands",
			Summary = "A lantern hanging from the hand, its drawn cage swinging as you walk round a warm flickering flame.",
			Source = """
			// Lantern hand: a lantern hanging from the hand, its drawn cage swinging as you walk round a warm flickering flame
			Effect.Name = "Lantern hand";
			Effect.Joint = Joint.LeftHand;
			Effect.Offset = new Vector3( 0, 0, -6 );

			// Change these
			var flameColor = Color.Parse( "#ffc060" );
			var cageColor = Color.Parse( "#3a2a1a" );
			var reach = 160; // inches the light reaches

			// The cage: a box with a cap and a handle on top. Points are x right, y up
			var cage = Shape();
			cage.Rect( 0.9, 1.3 );
			cage.Line( new Vector3( -0.45, 0, 0 ), new Vector3( 0.45, 0, 0 ) );
			cage.Line( new Vector3( 0, -0.65, 0 ), new Vector3( 0, 0.65, 0 ) );
			cage.Point( -0.55, 0.65 );
			cage.Point( 0, 0.95 );
			cage.Point( 0.55, 0.65 );
			cage.EndFill();
			cage.Point( -0.3, 0.9 );
			for ( var k = 0; k <= 8; k++ )
			{
				var a = k / 8 * Math.PI;
				cage.Point( Math.Cos( a ) * -0.3, 0.9 + Math.Sin( a ) * 0.35 );
			}

			cage.EndLine();

			var drawn = Draw( cage );
			drawn.Facing = Facing.Camera;
			drawn.Scale = 4;
			drawn.Width = 0.3;
			drawn.Color = cageColor;

			// The flame's glow, and its bright heart
			var glow = Sprite();
			glow.Color = flameColor;
			glow.ColorEnd = Color.Parse( "#ff7a20" );
			glow.Size = 5;
			glow.SizeEnd = 3;
			glow.Speed = 0;
			glow.Lifetime = 0.4;
			glow.Amount = 10;
			glow.Follow = true;

			var core = Sprite();
			core.Keep = 1;
			core.Color = Color.Parse( "#fff6e0" );
			core.Size = 1.6;
			core.Lifetime = 1;
			core.Follow = true;

			var light = Light();
			light.Color = flameColor;
			light.Size = reach;

			void OnUpdate( float dt )
			{
				// The flame flickers a little; the cage swings with your speed
				light.Amount = 1.4 + 0.15 * Math.Noise( t * 6 );
				var swing = 4 + Math.Min( speed / 15, 20 );
				drawn.Rotation = new Vector3( 0, 0, Math.Sin( t * 5 ) * swing );
			}
			"""
		} );

		list.Add( new PicassoEffectPreset
		{
			Name = "Yo-yo",
			Category = "Hands",
			Summary = "A spinning yo-yo on a string dropping from the hand and climbing back, faster while you walk.",
			Source = """
			// Yo-yo: a spinning yo-yo on a string dropping from the hand and climbing back, faster while you walk
			Effect.Name = "Yo-yo";
			Effect.Joint = Joint.RightHand;

			// Change these
			var yoyoColor = Color.Parse( "#e11103" );
			var stringColor = Color.Parse( "#f8ebd4" );
			var drop = 4.5; // how far it drops, in shape units (5 inches each)

			// The yo-yo, made once: a rim, a hub and three spokes, stamped in turned a little more each frame
			var yoyo = Shape();
			yoyo.Circle( 1, 24 );
			yoyo.Circle( 0.25, 12 );
			for ( var k = 0; k < 3; k++ )
			{
				var a = k / 3 * Math.PI * 2;
				yoyo.Line( new Vector3( Math.Cos( a ) * 0.25, Math.Sin( a ) * 0.25, 0 ), new Vector3( Math.Cos( a ) * 0.95, Math.Sin( a ) * 0.95, 0 ) );
			}

			var line = Shape();
			var body = Shape();
			var drawnLine = Draw( line );
			var drawnBody = Draw( body );
			foreach ( var drawn in new[] { drawnLine, drawnBody } )
			{
				drawn.Facing = Facing.Camera;
				drawn.Scale = 5;
			}

			drawnLine.Width = 0.08;
			drawnLine.Color = stringColor;
			drawnBody.Width = 0.3;
			drawnBody.Color = yoyoColor;

			var phase = 0;
			var turn = 0;

			void OnUpdate( float dt )
			{
				phase += dt * (moving ? 1.4 : 0.8);
				// Math.Abs of a sine bounces: down, back up to the hand, down again
				var down = drop * Math.Abs( Math.Sin( phase * Math.PI ) );
				turn += dt * 900;
				line.Clear();
				line.Line( Vector3.Zero, new Vector3( 0, -down, 0 ) );
				body.Clear();
				body.Add( yoyo, 0, -down - 0.35, 0.35, turn );
			}
			"""
		} );

		list.Add( new PicassoEffectPreset
		{
			Name = "Bubbles",
			Category = "Hands",
			Summary = "Soap bubbles blown up out of the hand, wobbling as they rise and popping at the top.",
			Source = """
			// Bubbles: soap bubbles blown up out of the hand, wobbling as they rise and popping at the top
			Effect.Name = "Bubbles";
			Effect.Joint = Joint.LeftHand;

			// Change these
			var bubbleColor = new Color( 0.7, 0.95, 1, 0.75 );
			var count = 6; // bubbles at once
			var rise = 0.3; // trips up a second

			// A bubble: a thin ring with a little shine in its top corner
			var bubble = Shape();
			bubble.Circle( 1, 16 );
			bubble.Arc( 0.65, 100, 160, 4 );

			var bubbles = Shape();
			var drawn = Draw( bubbles );
			drawn.Facing = Facing.Camera;
			drawn.Scale = 5;
			drawn.Width = 0.12;
			drawn.Color = bubbleColor;

			void OnUpdate( float dt )
			{
				bubbles.Clear();
				for ( var k = 0; k < count; k++ )
				{
					// Each bubble has its own size and drift, from Math.Random of its number
					var phase = Math.Frac( t * rise + k / count );
					var own = Math.Random( k );
					var x = (own - 0.5) * 1.5 + Math.Sin( phase * 7 + k ) * 0.2;
					// Grows as it rises, and pops (shrinks to nothing) in its last few moments
					var size = (0.12 + own * 0.2) * Math.Min( phase * 4, 1 ) * (phase > 0.95 ? 0 : 1);
					bubbles.Add( bubble, x, phase * 4, size, 0 );
				}
			}
			"""
		} );

		list.Add( new PicassoEffectPreset
		{
			Name = "Glowing eyes",
			Category = "Head",
			Summary = "A glow in front of each eye and a soft light on the face, pulsing together and blinking now and then.",
			Source = """
			// Glowing eyes: a glow in front of each eye and a soft light on the face, pulsing together and blinking now and then
			Effect.Name = "Glowing eyes";
			Effect.Joint = Joint.Eyes;
			// Locked to the head, so each glow stays in front of its eye as you look round
			Effect.Bolted = true;

			// Change these
			var eyeColor = Color.Parse( "#7af0ff" );
			var fadeColor = Color.Parse( "#2aa8ff" );
			var glowSize = 2.6;
			var pulseSpeed = 1.2; // pulses a second
			var apart = 1.3; // inches from the middle to each eye

			// A glow just in front of an eye (forward, left, up inches), moving with the head
			Layer Eye( float left )
			{
				var e = Sprite();
				e.Offset = new Vector3( 3, left, 0 );
				e.Color = eyeColor;
				e.ColorEnd = fadeColor;
				e.SizeEnd = 1.6;
				e.Speed = 0;
				e.Lifetime = 0.3;
				e.Amount = 16;
				e.Follow = true;
				return e;
			}

			var eyes = new[] { Eye( apart ), Eye( -apart ) };

			var light = Light();
			light.Offset = new Vector3( 5, 0, 0 );
			light.Color = eyeColor;
			light.Size = 28;

			void OnUpdate( float dt )
			{
				var pulse = 1 + 0.35 * Math.Sin( t * pulseSpeed * Math.PI * 2 );
				// A blink: each 4 seconds, a random moment of it has the eyes shut for an eighth of a second
				var second = t % 4;
				var blinkAt = Math.Random( Math.Floor( t / 4 ) ) * 3.5;
				var shut = second > blinkAt && second < blinkAt + 0.12;
				foreach ( var eye in eyes )
				{
					eye.Size = glowSize * pulse;
					eye.Off = shut;
				}

				light.Amount = shut ? 0 : 0.5 * pulse;
			}
			"""
		} );

		list.Add( new PicassoEffectPreset
		{
			Name = "Devil horns",
			Category = "Head",
			Summary = "Two curved horns built from solid tubes, tapering to points, with wisps of ember smoking off their tips.",
			Source = """
			// Devil horns: two curved horns built from solid tubes, tapering to points, embers smoking off their tips
			Effect.Name = "Devil horns";
			Effect.Joint = Joint.Crown;
			Effect.Offset = new Vector3( 1, 0, -2 );
			// Locked to the head: the horns and their tips turn and nod with it
			Effect.Bolted = true;

			// Change these
			var hornColor = Color.Parse( "#8a1010" );
			var emberColor = Color.Parse( "#ff6a20" );
			var segments = 6; // tubes a horn; more is smoother
			var size = 5; // inches a shape unit

			// A horn: tubes joined end to end along a curve that goes up, out and back, thinner each step.
			// The shape's x is right, y up, z forward
			var horns = Shape();
			for ( var side = -1; side <= 1; side += 2 )
			{
				var from = new Vector3( side * 0.45, 0, 0 );
				for ( var k = 1; k <= segments; k++ )
				{
					var u = k / segments;
					var to = new Vector3( side * (0.45 + u * 0.35 - u * u * 0.1), u * 1.1, -u * u * 0.5 );
					horns.Tube( from, to, 0.16 * (1 - u) + 0.03 );
					from = to;
				}
			}

			var drawn = Draw( horns );
			drawn.Scale = size;
			drawn.Color = hornColor;

			// Embers at each tip: a tip at shape (x, y, z) sits at forward z, left -x, up y (times size)
			Layer Smoulder( float side )
			{
				var e = Sprite();
				e.Offset = new Vector3( -0.4 * size, -side * 0.7 * size, 1.1 * size );
				e.Picture = Picture.Ember;
				e.Spread = 0.5;
				e.Color = emberColor;
				e.ColorEnd = Color.Parse( "#401010" );
				e.Size = 0.8;
				e.SizeEnd = 0.1;
				e.Speed = 1;
				e.Gravity = -25;
				e.Lifetime = 0.8;
				e.Amount = 6;
				return e;
			}

			Smoulder( 1 );
			Smoulder( -1 );
			"""
		} );

		list.Add( new PicassoEffectPreset
		{
			Name = "Music notes",
			Category = "Head",
			Summary = "Drawn musical notes floating up from your head as if you were humming, changing colour as they go.",
			Source = """
			// Music notes: drawn musical notes floating up from your head as if humming, changing colour as they go
			Effect.Name = "Music notes";
			Effect.Joint = Joint.Crown;
			Effect.Offset = new Vector3( 0, 0, 2 );

			// Change these
			var count = 4; // notes in the air at once
			var rise = 0.3; // trips up a second
			var hueSpeed = 40; // degrees of hue a second

			// A note head: a filled, tilted oval centred at x, y
			void Head( Shape s, float x, float y )
			{
				for ( var k = 0; k < 10; k++ )
				{
					var a = k / 10 * Math.PI * 2;
					var ox = Math.Cos( a ) * 0.28;
					var oy = Math.Sin( a ) * 0.18;
					s.Point( x + ox * 0.9 - oy * 0.4, y + oy * 0.9 + ox * 0.4 );
				}

				s.EndFill();
			}

			// A quaver: head, stem and flag
			var quaver = Shape();
			Head( quaver, 0, 0 );
			quaver.Line( new Vector3( 0.25, 0.08, 0 ), new Vector3( 0.25, 1.1, 0 ) );
			quaver.Point( 0.25, 1.1 );
			quaver.Point( 0.5, 0.85 );
			quaver.Point( 0.45, 0.55 );
			quaver.EndLine();

			// Two quavers joined by a beam
			var pair = Shape();
			Head( pair, -0.3, 0 );
			Head( pair, 0.4, 0.15 );
			pair.Line( new Vector3( -0.05, 0.08, 0 ), new Vector3( -0.05, 1.05, 0 ) );
			pair.Line( new Vector3( 0.65, 0.23, 0 ), new Vector3( 0.65, 1.2, 0 ) );
			pair.Line( new Vector3( -0.05, 1.05, 0 ), new Vector3( 0.65, 1.2, 0 ) );
			pair.Line( new Vector3( -0.05, 0.9, 0 ), new Vector3( 0.65, 1.05, 0 ) );

			var notes = Shape();
			var drawn = Draw( notes );
			drawn.Facing = Facing.Camera;
			drawn.Scale = 5;
			drawn.Width = 0.25;

			void OnUpdate( float dt )
			{
				notes.Clear();
				for ( var k = 0; k < count; k++ )
				{
					var phase = Math.Frac( t * rise + k / count );
					// Notes drift off to one side as they rise, rocking to the beat
					var x = 0.3 + phase * 1.5 + Math.Sin( phase * 5 + k ) * 0.3;
					var size = 0.5 * Math.Min( phase * 5, 1 ) * (1 - phase * 0.5);
					notes.Add( k % 2 == 0 ? quaver : pair, x, phase * 3, size, Math.Sin( t * 4 + k ) * 15 );
				}

				drawn.Color = Color.FromHsv( t * hueSpeed, 0.7, 1 );
			}
			"""
		} );
	}
}
