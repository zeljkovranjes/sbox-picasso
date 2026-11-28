/// <summary>Preset effects on the back: feathered, butterfly, bat and energy wings, each built from shapes in code.</summary>
public static class PicassoPresetsWings
{
	public static void AddTo( List<PicassoEffectPreset> list )
	{
		list.Add( new PicassoEffectPreset
		{
			Name = "Angel wings",
			Category = "Wings",
			Summary = "Two rows of white feathers on each side that beat slowly, faster as you run and wide in the air.",
			Source = """
			// Angel wings: two rows of white feathers on each side that beat slowly, faster as you run and wide in the air
			Effect.Name = "Angel wings";
			Effect.Joint = Joint.Chest;
			Effect.Offset = new Vector3( -8, 0, 0 );

			// Change these
			var featherColor = new Color( 1, 1, 1, 0.85 );
			var feathers = 9; // long feathers a wing
			var size = 15; // inches a shape unit

			// One feather: a thin diamond from its root along an angle, filled so it draws hatched
			void Feather( Shape s, float x, float y, float angle, float length, float side )
			{
				var dx = Math.Cos( angle );
				var dy = Math.Sin( angle );
				var w = length * 0.1;
				s.Point( x * side, y );
				s.Point( (x + dx * length * 0.5 - dy * w) * side, y + dy * length * 0.5 + dx * w );
				s.Point( (x + dx * length) * side, y + dy * length );
				s.Point( (x + dx * length * 0.5 + dy * w) * side, y + dy * length * 0.5 - dx * w );
				s.EndFill();
			}

			// A wing on one side (side is 1 or -1): the arm as a curved line, long feathers hanging from it and a row of
			// short ones over them. Each feather turns from pointing down near the body to pointing out at the tip
			Shape Wing( float side )
			{
				var s = Shape();
				for ( var k = 0; k <= feathers; k++ )
				{
					var u = k / feathers;
					s.Point( (0.1 + u) * side, 0.25 + Math.Sin( u * Math.PI ) * 0.45 + u * 0.2 );
				}

				s.EndLine();
				for ( var k = 0; k < feathers; k++ )
				{
					var u = k / feathers;
					var x = 0.1 + u;
					var y = 0.25 + Math.Sin( u * Math.PI ) * 0.45 + u * 0.2;
					var angle = (-100 + u * 85) / 180 * Math.PI;
					Feather( s, x, y, angle, 0.55 + u * 0.6, side );
					Feather( s, x + 0.05, y - 0.02, angle + 0.15, 0.3 + u * 0.25, side );
				}

				return s;
			}

			// Each side is its own layer so the two can beat as a mirror of each other
			var right = Draw( Wing( 1 ) );
			var left = Draw( Wing( -1 ) );
			foreach ( var wing in new[] { right, left } )
			{
				wing.Facing = Facing.Back;
				wing.Scale = size;
				wing.Width = 0.25;
				wing.Color = featherColor;
			}

			var phase = 0;

			void OnUpdate( float dt )
			{
				// Beats a second and how far they swing, degrees: wider in the air
				var beat = moving ? 1.6 : 0.6;
				var swing = grounded ? 14 : 30;
				phase += dt * beat * Math.PI * 2;
				var a = 10 + Math.Sin( phase ) * swing;

				// Yaw turns each wing round the spine; opposite signs make them beat together
				right.Rotation = new Vector3( 0, a, 0 );
				left.Rotation = new Vector3( 0, -a, 0 );
			}
			"""
		} );

		list.Add( new PicassoEffectPreset
		{
			Name = "Butterfly wings",
			Category = "Wings",
			Summary = "Two-lobed butterfly wings with eye spots that flutter fast, glide now and then, and shed a little dust.",
			Source = """
			// Butterfly wings: two-lobed wings with eye spots that flutter fast, glide now and then, and shed a little dust
			Effect.Name = "Butterfly wings";
			Effect.Joint = Joint.Chest;
			Effect.Offset = new Vector3( -8, 0, 0 );

			// Change these
			var wingColor = Color.Parse( "#ff8a1f" );
			var dustColor = Color.Parse( "#ffe0a0" );
			var flutter = 7; // beats a second

			// A lobe: a closed curve out from the body and back, wide in the middle (Math.Pow rounds its end)
			void Lobe( Shape s, float from, float to, float reach, float side )
			{
				for ( var k = 0; k <= 14; k++ )
				{
					var u = k / 14;
					var a = (from + (to - from) * u) / 180 * Math.PI;
					var r = reach * Math.Pow( Math.Sin( u * Math.PI ), 0.6 );
					s.Point( Math.Cos( a ) * r * side, Math.Sin( a ) * r );
				}

				s.EndFill();
			}

			var spot = Shapes.Circle;

			// A wing: a big upper lobe, a smaller lower one, and an eye spot (two rings) on the upper one
			Shape Wing( float side )
			{
				var s = Shape();
				Lobe( s, 10, 85, 1.2, side );
				Lobe( s, -10, -75, 0.8, side );
				s.Add( spot, 0.55 * side, 0.55, 0.16, 0 );
				s.Add( spot, 0.55 * side, 0.55, 0.07, 0 );
				return s;
			}

			var right = Draw( Wing( 1 ) );
			var left = Draw( Wing( -1 ) );
			foreach ( var wing in new[] { right, left } )
			{
				wing.Facing = Facing.Back;
				wing.Scale = 11;
				wing.Width = 0.2;
				wing.Color = wingColor;
			}

			// Dust shed from the wings, drifting down
			var dust = Sprite();
			dust.ComesFrom = ComesFrom.Sphere;
			dust.Spread = 14;
			dust.Color = dustColor;
			dust.Size = 0.8;
			dust.SizeEnd = 0.2;
			dust.Speed = 1;
			dust.Gravity = 8;
			dust.Lifetime = 1.2;
			dust.Amount = 8;

			var phase = 0;

			void OnUpdate( float dt )
			{
				// Math.Noise wanders slowly: below 0 the butterfly glides, above it flutters
				var busy = Math.Clamp( 0.3 + Math.Noise( t * 0.5 ), 0, 1 );
				phase += dt * flutter * busy * Math.PI * 2;
				var a = 20 + Math.Sin( phase ) * 35 * busy;
				right.Rotation = new Vector3( 0, a, 0 );
				left.Rotation = new Vector3( 0, -a, 0 );
			}
			"""
		} );

		list.Add( new PicassoEffectPreset
		{
			Name = "Bat wings",
			Category = "Wings",
			Summary = "Leathery bat wings on finger bones with scalloped edges, beating with a heavy downstroke and wrapping round you when you crouch.",
			Source = """
			// Bat wings: leathery wings on finger bones with scalloped edges, a heavy downstroke, wrapping round you when you crouch
			Effect.Name = "Bat wings";
			Effect.Joint = Joint.Chest;
			Effect.Offset = new Vector3( -8, 0, 1 );

			// Change these
			var skinColor = new Color( 0.16, 0.03, 0.07, 0.9 );
			var boneColor = Color.Parse( "#5a1a24" );
			var beatSpeed = 0.8; // beats a second

			// The bones, side 1 or -1: shoulder, elbow and four finger tips
			var xs = new[] { 0.05, 0.5, 1.25, 1.15, 0.85, 0.4 };
			var ys = new[] { 0.3, 0.75, 0.55, 0, -0.35, -0.45 };

			// The skin between them: round the outline, each edge between two tips sagging in towards the elbow
			Shape Membrane( float side )
			{
				var s = Shape();
				s.Point( xs[0] * side, ys[0] );
				s.Point( xs[1] * side, ys[1] );
				for ( var k = 2; k < 6; k++ )
				{
					s.Point( xs[k] * side, ys[k] );
					var nx = k < 5 ? xs[k + 1] : 0.08;
					var ny = k < 5 ? ys[k + 1] : -0.2;
					var mx = (xs[k] + nx) / 2;
					var my = (ys[k] + ny) / 2;
					s.Point( (mx + (xs[1] - mx) * 0.2) * side, my + (ys[1] - my) * 0.2 );
				}

				s.Point( 0.08 * side, -0.2 );
				s.EndFill();
				return s;
			}

			Shape Bones( float side )
			{
				var s = Shape();
				s.Line( new Vector3( xs[0] * side, ys[0], 0 ), new Vector3( xs[1] * side, ys[1], 0 ) );
				for ( var k = 2; k < 6; k++ ) s.Line( new Vector3( xs[1] * side, ys[1], 0 ), new Vector3( xs[k] * side, ys[k], 0 ) );
				// A little claw at the elbow
				s.Line( new Vector3( xs[1] * side, ys[1], 0 ), new Vector3( (xs[1] - 0.05) * side, ys[1] + 0.15, 0 ) );
				return s;
			}

			var wings = new[] { Draw( Membrane( 1 ) ), Draw( Membrane( -1 ) ), Draw( Bones( 1 ) ), Draw( Bones( -1 ) ) };
			foreach ( var wing in wings )
			{
				wing.Facing = Facing.Back;
				wing.Scale = 16;
				wing.Width = 0.15;
				wing.Color = skinColor;
			}

			wings[2].Width = 0.45;
			wings[3].Width = 0.45;
			wings[2].Color = boneColor;
			wings[3].Color = boneColor;

			var phase = 0;
			var wrap = 0;

			void OnUpdate( float dt )
			{
				phase += dt * beatSpeed;
				// A heavy beat: Math.Pow sharpens the wave so the downstroke snaps and the rise is slow
				var beat = Math.Pow( 0.5 + 0.5 * Math.Sin( phase * Math.PI * 2 ), 3 ) * 25;
				wrap += ((crouching ? 70 : 0) - wrap) * Math.Min( dt * 5, 1 );
				var a = 5 + beat + wrap;
				for ( var k = 0; k < 4; k++ )
				{
					var side = k % 2 == 0 ? 1 : -1;
					wings[k].Rotation = new Vector3( 0, a * side, 0 );
				}
			}
			"""
		} );

		list.Add( new PicassoEffectPreset
		{
			Name = "Energy wings",
			Category = "Wings",
			Summary = "Angular wings made of streaming light: sprites pour out of the wing shapes inside a flickering outline.",
			Source = """
			// Energy wings: angular wings of streaming light, sprites pouring out of the wing shapes inside a flickering outline
			Effect.Name = "Energy wings";
			Effect.Joint = Joint.Chest;
			Effect.Offset = new Vector3( -8, 0, 1 );

			// Change these
			var coreColor = Color.Parse( "#6af2ff" );
			var edgeColor = Color.Parse( "#ff4ae0" );
			var size = 14; // inches a shape unit

			// One blade-like wing as a filled outline, and Mirror adds the other side
			var wing = Shape();
			var xs = new[] { 0.1, 0.6, 1.5, 1.1, 1.6, 1.0, 1.2, 0.4 };
			var ys = new[] { 0.1, 0.9, 1.3, 0.6, 0.3, 0.1, -0.35, -0.2 };
			for ( var k = 0; k < xs.Count; k++ ) wing.Point( xs[k], ys[k] );
			wing.EndFill();
			wing.Mirror();

			// Sprites come from inside the filled wings (Formation with Fill) and rise as they fade
			var light = Sprite();
			light.Formation = wing;
			light.Fill = true;
			light.Facing = Facing.Back;
			light.Scale = size;
			light.Color = coreColor;
			light.ColorEnd = edgeColor;
			light.Size = 1.6;
			light.SizeEnd = 0.2;
			light.Speed = 1;
			light.Gravity = -10;
			light.Lifetime = 0.6;
			light.Amount = 60;
			light.Follow = true;

			var outline = Draw( wing );
			outline.Facing = Facing.Back;
			outline.Scale = size;
			outline.Width = 0.2;
			outline.Color = coreColor;

			var glow = Light();
			glow.Offset = new Vector3( -4, 0, 0 );
			glow.Color = coreColor;
			glow.Size = 70;

			void OnUpdate( float dt )
			{
				// The outline flickers in width and colour; the wings swell a little with each pulse
				var pulse = 0.5 + 0.5 * Math.Sin( t * 3 );
				outline.Width = 0.15 + 0.15 * Math.Abs( Math.Noise( t * 6 ) );
				outline.Color = Color.Lerp( coreColor, edgeColor, pulse );
				outline.Scale = size * (1 + pulse * 0.06);
				light.Scale = outline.Scale;
				glow.Amount = 0.5 + pulse * 0.6;
			}
			"""
		} );
	}
}
