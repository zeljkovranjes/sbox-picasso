/// <summary>Preset effects made from batch 7: pixel-art eyes that blink (a flipbook), a magic circle a light throws on the ground under you, and tracers in the colours of your weapon's skin.</summary>
public static class PicassoPresetsCrafted
{
	public static void AddTo( List<PicassoEffectPreset> list )
	{
		list.Add( new PicassoEffectPreset
		{
			Name = "Pixel blink eyes",
			Category = "Crafted",
			Summary = "Two pixel-art eyes in front of your face that blink every few seconds, the same moment on every screen.",
			Source = """
			// Pixel blink eyes: a flipbook of open, half shut and shut eyes, open most of the time
			Effect.Name = "Pixel blink eyes";
			Effect.Joint = Joint.Eyes;
			// Locked to the head, so each eye stays in front of its own as you look round
			Effect.Bolted = true;

			// Change these
			var apart = 1.3; // inches from the middle to each eye
			var pace = 3; // frames a second: eight frames, so a blink every few seconds

			var open = Pixels(
				".777.",
				"77c17",
				"7c117",
				"77117",
				".777." );
			var half = Pixels(
				".....",
				".....",
				"77777",
				"7c117",
				".777." );
			var shut = Pixels(
				".....",
				".....",
				".....",
				"77777",
				"....." );
			var blink = Pixels.Frames( open, open, open, open, open, open, half, shut );

			Layer Eye( float left )
			{
				var e = Sprite();
				e.Offset = new Vector3( 3, left, 0 );
				e.Keep = 1;
				e.Speed = 0;
				e.Follow = true;
				e.Size = 1.6;
				e.Picture = blink;
				e.Fps = pace;
				e.Blend = Blend.Opaque;
				return e;
			}

			var eyes = new[] { Eye( apart ), Eye( -apart ) };
			"""
		} );

		list.Add( new PicassoEffectPreset
		{
			Name = "Projected magic circle",
			Category = "Crafted",
			Summary = "A light over your head throws a slowly turning magic circle onto the ground under your feet, with motes rising through it.",
			Source = """
			// Projected magic circle: a drawn circle of rings and a star, thrown by a light onto whatever is under you
			Effect.Name = "Projected magic circle";
			Effect.Joint = Joint.Ground;

			// Change these
			var circleColor = Color.Parse( "#9a7bff" );
			var height = 50; // inches the light hangs over the ground
			var spin = 20; // degrees a second

			var rune = Shape();
			rune.Circle( 1, 64 );
			rune.Circle( 0.86, 64 );
			rune.Star( 6, 0.86, 0.5 );
			rune.Circle( 0.35, 40 );
			for ( var k = 0; k < 6; k++ )
			{
				var a = k / 6 * Math.PI * 2;
				rune.Add( Shapes.Diamond, Math.Cos( a ) * 0.93, Math.Sin( a ) * 0.93, 0.06 );
			}

			var lamp = Light();
			lamp.Offset = new Vector3( 0, 0, height );
			lamp.Color = circleColor;
			lamp.Size = height * 3;
			lamp.Amount = 2.5;
			lamp.Pattern = rune;
			lamp.PatternAngle = 42;
			lamp.PatternSpin = spin;

			var motes = Sprite();
			motes.ComesFrom = ComesFrom.Ring;
			motes.Facing = Facing.Flat;
			motes.Spread = 40;
			motes.Amount = 10;
			motes.Speed = 0;
			motes.Gravity = -30;
			motes.Lifetime = 1.5;
			motes.Size = 0.7;
			motes.Color = circleColor;
			motes.AlphaOverLife = Curve( 0, 1, 0 );
			"""
		} );

		list.Add( new PicassoEffectPreset
		{
			Name = "Skin-matched tracers",
			Category = "Crafted",
			Summary = "Each shot's tracer takes the next colour of your weapon's skin, and a hit throws sparks in that colour.",
			Source = """
			// Skin-matched tracers: the colours come from the skin on the weapon you hold (white with none)
			Effect.Name = "Skin-matched tracers";

			// Change these
			var thickness = 1.5;

			var sparks = Sprite();
			sparks.Amount = 0;
			sparks.ComesFrom = ComesFrom.Sphere;
			sparks.Spread = 1;
			sparks.Speed = 80;
			sparks.Gravity = 300;
			sparks.Lifetime = 0.35;
			sparks.Size = 0.6;
			sparks.SizeEnd = 0.1;

			var shots = 0;

			void OnShoot( Shot shot )
			{
				var colour = Weapon.SkinPalette( shots );
				shots++;
				Tracer( shot.From, shot.To, colour, thickness );
				if ( shot.Hit )
				{
					sparks.Color = colour;
					sparks.EmitAt( shot.To, 8 );
				}
			}
			"""
		} );
	}
}
