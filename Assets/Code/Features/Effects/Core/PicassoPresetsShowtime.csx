/// <summary>Preset effects for the beat, pixel pictures, mirrored and radial sprites, sprite lights, aim, morphing shapes, emotes and the body's dissolve.</summary>
public static class PicassoPresetsShowtime
{
	public static void AddTo( List<PicassoEffectPreset> list )
	{
		list.Add( new PicassoEffectPreset
		{
			Name = "Beat ring",
			Category = "Showtime",
			Summary = "A ring of light round your waist that pulses on a beat every player shares, with a burst on each bar.",
			Source = """
			// Beat ring: pulses on the shared beat, bursts every fourth beat
			Effect.Name = "Beat ring";
			Beat.Tempo( 120 );

			var ring = Sprite();
			ring.Joint = Joint.Hips;
			ring.Facing = Facing.Up;
			ring.Keep = 24;
			ring.ComesFrom = ComesFrom.Ring;
			ring.Spread = 20;
			ring.Color = Color.Cyan;
			ring.Size = 1.2;

			var burst = Sprite();
			burst.Joint = Joint.Hips;
			burst.Amount = 0;
			burst.Speed = 90;
			burst.Lifetime = 0.5;
			burst.Size = 0.8;
			burst.Color = Color.White;
			burst.Trail = 0.2;

			void OnUpdate( float dt )
			{
				var p = 1 - Beat.Phase();
				ring.Size = 0.8 + p * p * 1.6;
				ring.Color = Color( 0, 1, 1, 0.4 + p * 0.6 );
			}

			void OnBeat( float beat )
			{
				if ( beat % 4 == 0 ) burst.Emit( 24 );
			}
			"""
		} );

		list.Add( new PicassoEffectPreset
		{
			Name = "Pixel hearts",
			Category = "Showtime",
			Summary = "Little pixel-art hearts float up off you, crisp as a sprite sheet.",
			Source = """
			// Pixel hearts: a 7 by 6 pixel heart, drawn pixel for pixel
			Effect.Name = "Pixel hearts";

			var hearts = Sprite();
			hearts.Joint = Joint.Chest;
			hearts.Picture = Pixels(
				".88.88.",
				"8e88888",
				"8888888",
				".88888.",
				"..888..",
				"...8..." );
			hearts.Amount = 4;
			hearts.Spread = 10;
			hearts.Speed = 6;
			hearts.Gravity = -25;
			hearts.Lifetime = 2;
			hearts.Size = 2.5;
			hearts.Blend = Blend.Opaque;
			hearts.AlphaOverLife = Curve( 1, 1, 0 );
			"""
		} );

		list.Add( new PicassoEffectPreset
		{
			Name = "Kaleido halo",
			Category = "Showtime",
			Summary = "A slowly turning halo of mirrored sparks over your head, eight-fold like a kaleidoscope.",
			Source = """
			// Kaleido halo: sparks round a ring over your head, each drawn eight times like a kaleidoscope
			Effect.Name = "Kaleido halo";

			var petals = Sprite();
			petals.Joint = Joint.Crown;
			petals.Facing = Facing.Up;
			petals.Offset = new Vector3( 0, 0, 3 );
			petals.ComesFrom = ComesFrom.Ring;
			petals.Spread = 9;
			petals.Amount = 14;
			petals.Speed = 2;
			petals.Lifetime = 1.4;
			petals.Size = 1.3;
			petals.Mirror = true;
			petals.Radial = 4;
			petals.Swirl = 40;
			petals.SizeOverLife = Curve( 0.3, 1, 0 );
			petals.ColorOverLife = Gradient( Color.White, Color.Parse( "#ffd36b" ), Color.Parse( "#ff5fa2" ) );

			var ring = Sprite();
			ring.Joint = Joint.Crown;
			ring.Facing = Facing.Up;
			ring.Offset = new Vector3( 0, 0, 3 );
			ring.ComesFrom = ComesFrom.Ring;
			ring.Spread = 9;
			ring.Keep = 16;
			ring.Size = 0.5;
			ring.Swirl = 20;
			ring.Color = Color.Parse( "#ffd36b" );
			"""
		} );

		list.Add( new PicassoEffectPreset
		{
			Name = "Firefly lights",
			Category = "Showtime",
			Summary = "Warm fireflies drift round you and really light up what is near: walls, the floor and you.",
			Source = """
			// Firefly lights: a few glowing motes carrying real lights
			Effect.Name = "Firefly lights";

			var flies = Sprite();
			flies.Joint = Joint.Chest;
			flies.Keep = 8;
			flies.ComesFrom = ComesFrom.Sphere;
			flies.Spread = 30;
			flies.Size = 0.6;
			flies.Color = Color.Parse( "#ffc45a" );
			flies.Turbulence = 30;
			flies.TurbulenceScale = 20;
			flies.Lights = 3;
			flies.Amount = 2;
			flies.Rhythm = Rhythm.Flicker;
			"""
		} );

		list.Add( new PicassoEffectPreset
		{
			Name = "Aim spark",
			Category = "Showtime",
			Summary = "A small spark sits wherever you aim, on walls and floors, with a soft glow round it.",
			Source = """
			// Aim spark: where your aim meets the world
			Effect.Name = "Aim spark";

			var dot = Sprite();
			dot.Amount = 0;
			dot.Lifetime = 0.15;
			dot.Size = 2.5;
			dot.Speed = 0;
			dot.Color = Color.Parse( "#ff3b5c" );

			var glow = Sprite();
			glow.Amount = 0;
			glow.Lifetime = 0.3;
			glow.Size = 14;
			glow.Speed = 0;
			glow.Picture = Picture.Soft;
			glow.Color = Color( 1, 0.23, 0.36, 0.5 );

			void OnUpdate( float dt )
			{
				dot.EmitAt( Player.AimPoint, 1 );
				glow.EmitAt( Player.AimPoint, 1 );
			}
			"""
		} );

		list.Add( new PicassoEffectPreset
		{
			Name = "Morphing sigil",
			Category = "Showtime",
			Summary = "A glowing sign in front of you that melts from a circle into a star and back.",
			Source = """
			// Morphing sigil: one shape blended between two
			Effect.Name = "Morphing sigil";

			var circle = Shapes.Circle;
			var star = Shapes.Star5;
			var sigil = Shape();
			sigil.Morph( circle, star, 0 );

			var line = Draw( sigil );
			line.Joint = Joint.Chest;
			line.Offset = new Vector3( 14, 0, 0 );
			line.Scale = 10;
			line.Width = 0.9;
			line.Color = Color.Parse( "#8fd9ff" );

			void OnUpdate( float dt )
			{
				sigil.Morph( circle, star, 0.5 + 0.5 * Math.Sin( t * 1.5 ) );
			}
			"""
		} );

		list.Add( new PicassoEffectPreset
		{
			Name = "Phase out",
			Category = "Showtime",
			Summary = "Crouch and you dissolve into a glowing silhouette that burns away; stand and you come back.",
			Source = """
			// Phase out: crouch to dissolve, stand to materialise
			Effect.Name = "Phase out";
			Body.OverlayColor = Color.Parse( "#59e1ff" );

			void OnCrouch()
			{
				Body.Dissolve( 1.2 );
			}

			void OnUncrouch()
			{
				Body.Materialise( 0.8 );
			}
			"""
		} );

		list.Add( new PicassoEffectPreset
		{
			Name = "Emote sparkles",
			Category = "Showtime",
			Summary = "Every emote from the wheel starts with a burst of sparkles, and they keep twinkling round you while it plays.",
			Source = """
			// Emote sparkles: a burst when an emote starts, twinkles while it plays
			Effect.Name = "Emote sparkles";

			var burst = Sprite();
			burst.Joint = Joint.Chest;
			burst.Amount = 0;
			burst.Speed = 50;
			burst.Lifetime = 0.8;
			burst.Size = 2;
			burst.ColorOverLife = Gradient( Color.White, Color.Parse( "#ffe27a" ), Color.Parse( "#ff7ad9" ) );

			var twinkles = Sprite();
			twinkles.ComesFrom = ComesFrom.AroundBody;
			twinkles.Amount = 0;
			twinkles.Size = 3;
			twinkles.Lifetime = 0.8;
			twinkles.Picture = Picture.Snowflake;
			twinkles.Color = Color.Parse( "#ffe27a" );

			void OnEmote( string name )
			{
				if ( name != "" ) burst.Emit( 80 );
			}

			void OnUpdate( float dt )
			{
				twinkles.Amount = Player.Emote == "" ? 0 : 40;
			}
			"""
		} );
	}
}
