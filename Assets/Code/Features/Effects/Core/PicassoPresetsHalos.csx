/// <summary>Preset effects over or round the head: rings, crowns and the painted nimbus.</summary>
public static class PicassoPresetsHalos
{
	public static void AddTo( List<PicassoEffectPreset> list )
	{
		list.Add( new PicassoEffectPreset
		{
			Name = "Sparkle halo",
			Category = "Halos",
			Summary = "A turning ring of twinkling sparkles over the head, on a faint ring of golden light.",
			Source = """
			// Sparkle halo: a turning ring of twinkling sparkles over the head, on a faint ring of golden light
			Effect.Name = "Sparkle halo";
			Effect.Joint = Joint.Crown;
			Effect.Offset = new Vector3( 0, 0, 4 );
			// Locked to the head: it tilts and turns with it, never a frame behind
			Effect.Bolted = true;

			// Change these
			var haloColor = Color.Parse( "#fff4b0" );
			var haloSize = 12; // how wide the ring is, inches
			var spinSpeed = 100; // degrees a second

			// Sparkles kept evenly round a flat ring, turning with it
			var stars = Sprite();
			stars.Shader = Shader.Glitter;
			stars.ComesFrom = ComesFrom.Ring;
			stars.Facing = Facing.Flat;
			stars.Spread = haloSize;
			stars.Keep = 14;
			stars.Size = 2.2;
			stars.Lifetime = 2;
			stars.Color = haloColor;
			stars.Spin = spinSpeed;

			// Each sparkle twinkles on its own beat
			stars.Particle = p =>
			{
				p.Alpha = 0.4 + 0.6 * Math.Abs( Math.Sin( t * 3 + p.Index * 1.7 ) );
			};

			// A soft golden glow flowing along the same ring
			var glow = Sprite();
			glow.ComesFrom = ComesFrom.Ring;
			glow.Facing = Facing.Flat;
			glow.Spread = haloSize;
			glow.Color = Color.Parse( "#ffe27a" );
			glow.ColorEnd = Color.Parse( "#b88a2a" );
			glow.Size = 2.4;
			glow.SizeEnd = 1.6;
			glow.Speed = 0;
			glow.Lifetime = 0.6;
			glow.Amount = 30;
			glow.Follow = true;
			"""
		} );

		list.Add( new PicassoEffectPreset
		{
			Name = "Thorn crown",
			Category = "Halos",
			Summary = "A crown of twisted thorns drawn in 3D round the head, with dark red drops falling from it now and then.",
			Source = """
			// Thorn crown: a crown of twisted thorns drawn in 3D round the head, dark drops falling from it now and then
			Effect.Name = "Thorn crown";
			Effect.Joint = Joint.Crown;
			Effect.Offset = new Vector3( 0, 0, -2 );

			// Change these
			var thornColor = Color.Parse( "#4a3020" );
			var thorns = 14; // how many thorns stick out
			var spike = 0.35; // how far a thorn sticks out, in crown widths

			// Two vines wound round each other: each point goes round the ring and up and down, the second half a turn on.
			// Points have a third number, z, so the shape is 3D: with Facing.Flat, z is up
			var crown = Shape();
			for ( var vine = 0; vine < 2; vine++ )
			{
				for ( var k = 0; k <= 48; k++ )
				{
					var a = k / 48 * Math.PI * 2;
					var wind = Math.Sin( a * 7 + vine * Math.PI ) * 0.12;
					crown.Point( Math.Cos( a ) * (1 + wind * 0.3), Math.Sin( a ) * (1 + wind * 0.3), wind );
				}

				crown.EndLine();
			}

			// The thorns: short lines from the vine outwards and a little up, each tilted its own way
			for ( var k = 0; k < thorns; k++ )
			{
				var a = (k + Math.Random( k ) * 0.5) / thorns * Math.PI * 2;
				var lift = (Math.Random( k + 50 ) - 0.3) * 0.4;
				crown.Line( new Vector3( Math.Cos( a ), Math.Sin( a ), 0 ), new Vector3( Math.Cos( a + 0.15 ) * (1 + spike), Math.Sin( a + 0.15 ) * (1 + spike), lift ) );
			}

			var drawn = Draw( crown );
			drawn.Facing = Facing.Flat;
			drawn.Scale = 5.5;
			drawn.Width = 0.35;
			drawn.Color = thornColor;
			// The crown is locked to the head; the drops fall away on their own
			drawn.Bolted = true;

			// Dark red drops, a few a second, falling from round the ring
			var drops = Sprite();
			drops.ComesFrom = ComesFrom.Ring;
			drops.Facing = Facing.Flat;
			drops.Spread = 11;
			drops.Solid = true;
			drops.Color = Color.Parse( "#8a0f14" );
			drops.Size = 0.6;
			drops.Speed = 0;
			drops.Gravity = 60;
			drops.Lifetime = 0.7;
			drops.Amount = 2;
			"""
		} );

		list.Add( new PicassoEffectPreset
		{
			Name = "Rune rings",
			Category = "Halos",
			Summary = "Two rings of glowing runes turning opposite ways over the head, tilting as you move.",
			Source = """
			// Rune rings: two rings of glowing runes turning opposite ways over the head, tilting as you move
			Effect.Name = "Rune rings";
			Effect.Joint = Joint.Crown;
			Effect.Offset = new Vector3( 0, 0, 5 );
			// Locked to the head, so the rings ride it (the lean below comes on top)
			Effect.Bolted = true;

			// Change these
			var runeColor = Color.Parse( "#7ad8ff" );
			var innerColor = Color.Parse( "#c08cff" );
			var runes = 12; // runes round the outer ring

			// A rune: three strokes picked by Math.Random from its number, so every rune differs but stays the same
			void Rune( Shape s, float n, float x, float y, float size )
			{
				for ( var k = 0; k < 3; k++ )
				{
					var a = Math.Random( n * 7 + k ) * 2 - 1;
					var b = Math.Random( n * 7 + k + 3 ) * 2 - 1;
					var c = Math.Random( n * 7 + k + 5 ) * 2 - 1;
					var d = Math.Random( n * 7 + k + 9 ) * 2 - 1;
					s.Line( new Vector3( x + a * size, y + b * size, 0 ), new Vector3( x + c * size, y + d * size, 0 ) );
				}
			}

			// The outer ring: two circles with the runes between them
			var outer = Shape();
			outer.Circle( 1, 48 );
			outer.Circle( 0.72, 48 );
			for ( var k = 0; k < runes; k++ )
			{
				var a = k / runes * Math.PI * 2;
				Rune( outer, k, Math.Cos( a ) * 0.86, Math.Sin( a ) * 0.86, 0.08 );
			}

			// The inner ring: a hexagram (two triangles) in a circle
			var inner = Shape();
			inner.Circle( 0.5, 32 );
			inner.Polygon( 3, 0.5 );
			inner.Add( Shapes.Triangle, 0, 0, 0.5, 180 );

			var outerDrawn = Draw( outer );
			outerDrawn.Facing = Facing.Flat;
			outerDrawn.Scale = 10;
			outerDrawn.Width = 0.25;
			outerDrawn.Color = runeColor;
			outerDrawn.Spin = 25;

			var innerDrawn = Draw( inner );
			innerDrawn.Facing = Facing.Flat;
			innerDrawn.Offset = new Vector3( 0, 0, 2 );
			innerDrawn.Scale = 10;
			innerDrawn.Width = 0.2;
			innerDrawn.Color = innerColor;
			innerDrawn.Spin = -40;

			var light = Light();
			light.Color = runeColor;
			light.Size = 50;
			light.Amount = 0.7;

			var tilt = 0;

			void OnUpdate( float dt )
			{
				// Lean back as you run, the way a hat would, and ease back upright
				var target = moving ? Math.Min( speed / 20, 15 ) : 0;
				tilt += (target - tilt) * Math.Min( dt * 4, 1 );
				outerDrawn.Rotation = new Vector3( tilt, 0, 0 );
				innerDrawn.Rotation = new Vector3( tilt, 0, 0 );
				light.Amount = 0.6 + 0.2 * Math.Sin( t * 2 );
			}
			"""
		} );

		list.Add( new PicassoEffectPreset
		{
			Name = "Nimbus",
			Category = "Halos",
			Summary = "A golden disc behind the head as in old icon paintings, its rays turning slowly.",
			Source = """
			// Nimbus: a golden disc behind the head as in old icon paintings, its rays turning slowly
			Effect.Name = "Nimbus";
			Effect.Joint = Joint.Head;
			Effect.Offset = new Vector3( -4, 0, 2 );
			// Locked to the head: the disc stays behind it as it turns and nods
			Effect.Bolted = true;

			// Change these
			var gold = Color.Parse( "#ffcf4a" );
			var rays = 24; // how many rays

			// The disc: a double rim with a ring of beads round it (one small circle of 8 sides, stamped 16 times)
			var disc = Shape();
			var bead = Shape();
			bead.Circle( 1, 8 );
			disc.Circle( 1, 48 );
			disc.Circle( 0.92, 48 );
			for ( var k = 0; k < 16; k++ )
			{
				var a = k / 16 * Math.PI * 2;
				disc.Add( bead, Math.Cos( a ) * 0.96, Math.Sin( a ) * 0.96, 0.03, 0 );
			}

			// The rays, long and short in turn, reaching out past the disc
			var beams = Shape();
			for ( var k = 0; k < rays; k++ )
			{
				var a = k / rays * Math.PI * 2;
				var reach = k % 2 == 0 ? 1.6 : 1.3;
				beams.Line( new Vector3( Math.Cos( a ) * 1.05, Math.Sin( a ) * 1.05, 0 ), new Vector3( Math.Cos( a ) * reach, Math.Sin( a ) * reach, 0 ) );
			}

			// Facing.Forward stands it upright, facing the way you look; the offset puts it behind the head
			var drawnDisc = Draw( disc );
			drawnDisc.Scale = 7;
			drawnDisc.Width = 0.3;
			drawnDisc.Color = gold;

			var drawnRays = Draw( beams );
			drawnRays.Scale = 7;
			drawnRays.Width = 0.2;
			drawnRays.Spin = 8;

			var light = Light();
			light.Color = gold;
			light.Size = 45;
			light.Amount = 0.8;

			void OnUpdate( float dt )
			{
				// The rays shimmer from gold to white
				drawnRays.Color = Color.Lerp( gold, Color.White, 0.5 + 0.5 * Math.Sin( t * 1.5 ) );
			}
			"""
		} );
	}
}
