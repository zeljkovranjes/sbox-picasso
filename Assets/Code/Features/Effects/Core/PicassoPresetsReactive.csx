/// <summary>Preset effects that react to their wearer: a sprint trail that streams behind you, a halo a shot flashes, an aura in your outfit's colours with knobs, eyes that glow in the dark and a halo walls hide.</summary>
public static class PicassoPresetsReactive
{
	public static void AddTo( List<PicassoEffectPreset> list )
	{
		list.Add( new PicassoEffectPreset
		{
			Name = "Sprint trail",
			Category = "Reactive",
			Summary = "While you sprint, blue streaks pour off your hips and stream out behind you at your own speed.",
			Source = """
			// Sprint trail: streaks that take most of your speed, so they stream behind you as you run
			Effect.Name = "Sprint trail";
			Effect.Joint = Joint.Hips;

			var streaks = Sprite();
			streaks.ComesFrom = ComesFrom.Sphere;
			streaks.Spread = 8;
			streaks.Speed = 4;
			streaks.InheritVelocity = 0.6;
			streaks.Lifetime = 0.5;
			streaks.Size = 1.4;
			streaks.SizeEnd = 0.2;
			streaks.Trail = 0.3;
			streaks.ColorOverLife = Gradient( Color.White, Color.Parse( "#5ac8ff" ), Color.Parse( "#2040ff" ) );

			void OnUpdate( float dt )
			{
				streaks.Amount = Player.Sprinting ? 60 : 0;
			}
			"""
		} );

		list.Add( new PicassoEffectPreset
		{
			Name = "Hit-flash halo",
			Category = "Reactive",
			Summary = "A quiet ring over your head that flashes white and throws sparks each time you fire.",
			Source = """
			// Hit-flash halo: every shot sends a signal; the halo flashes when it hears it
			Effect.Name = "Hit-flash halo";
			Effect.Joint = Joint.Crown;
			Effect.Offset = new Vector3( 0, 0, 4 );

			var ring = Sprite();
			ring.ComesFrom = ComesFrom.Ring;
			ring.Facing = Facing.Flat;
			ring.Spread = 8;
			ring.Keep = 18;
			ring.Size = 1.2;
			ring.Color = Color.Parse( "#ffcf6b" );

			var sparks = Sprite();
			sparks.Amount = 0;
			sparks.ComesFrom = ComesFrom.Ring;
			sparks.Facing = Facing.Flat;
			sparks.Spread = 8;
			sparks.Speed = 40;
			sparks.Lifetime = 0.4;
			sparks.Size = 0.8;
			sparks.Color = Color.White;

			var flash = 0.0;

			void OnShoot( Shot shot )
			{
				Signal( "shot" );
			}

			void OnSignal( string name )
			{
				if ( name != "shot" ) return;
				flash = 1;
				sparks.Emit( 16 );
			}

			void OnUpdate( float dt )
			{
				flash = Math.Max( 0, flash - dt * 4 );
				ring.Size = 1.2 + flash * 1.2;
				ring.Color = Color.Lerp( Color.Parse( "#ffcf6b" ), Color.White, flash );
			}
			"""
		} );

		list.Add( new PicassoEffectPreset
		{
			Name = "Outfit aura",
			Category = "Reactive",
			Summary = "Soft motes in your outfit's own colours rise round you; its size and strength are yours to turn.",
			Source = """
			// Outfit aura: motes in the colours of what you wear, with two knobs in the Effects page
			Effect.Name = "Outfit aura";
			Effect.Joint = Joint.Chest;

			var size = Param( "Size", 2.5, 0.5, 4 );
			var intensity = Param( "Intensity", 1, 0.2, 2 );

			var motes = Sprite();
			motes.ComesFrom = ComesFrom.Sphere;
			motes.Spread = 18;
			motes.Speed = 3;
			motes.Gravity = -12;
			motes.Lifetime = 1.6;
			motes.Size = size;
			motes.SizeOverLife = Curve( 0, 1, 0 );
			motes.Amount = 40 * intensity;

			void OnUpdate( float dt )
			{
				var count = Math.Max( Look.PaletteCount, 1 );
				motes.Color = Look.Palette( Math.Floor( t * 3 ) % count );
			}
			"""
		} );

		list.Add( new PicassoEffectPreset
		{
			Name = "Night glow eyes",
			Category = "Reactive",
			Summary = "Your eyes glow green in the dark and fade out as the light comes up.",
			Source = """
			// Night glow eyes: the darker it is where you stand, the brighter your eyes glow
			Effect.Name = "Night glow eyes";

			// Locked to the head and 3 inches out in front of the eyes, so the two glows sit over them (and over glasses)
			// as you look round
			var glow = Sprite();
			glow.Joint = Joint.Eyes;
			glow.Bolted = true;
			glow.Offset = new Vector3( 3, 0, 0 );
			glow.Keep = 2;
			glow.ComesFrom = ComesFrom.Ring;
			glow.Spread = 1.4;
			glow.Size = 1.2;
			glow.Color = Color.Parse( "#7dff8a" );

			void OnUpdate( float dt )
			{
				var dark = 1 - World.Light;
				glow.Off = dark < 0.25;
				glow.Color = Color( 0.49, 1, 0.54, dark );
			}
			"""
		} );

		list.Add( new PicassoEffectPreset
		{
			Name = "Occluding halo",
			Category = "Reactive",
			Summary = "A drawn golden ring over your head that fades away behind walls instead of showing through them.",
			Source = """
			// Occluding halo: hides softly when a wall stands between the camera and your head
			Effect.Name = "Occluding halo";

			var halo = Draw( Shapes.Circle );
			halo.Joint = Joint.Crown;
			halo.Offset = new Vector3( 0, 0, 4 );
			halo.Facing = Facing.Flat;
			halo.Scale = 7;
			halo.Width = 0.25;
			halo.Color = Color.Parse( "#ffd36b" );
			halo.Occlude = true;
			"""
		} );
	}
}
