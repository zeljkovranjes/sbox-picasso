/// <summary>Preset effects on the weapon you hold: tracers, muzzle flashes and a blade's trail (OnShoot, Joint.Muzzle, Joint.Weapon).</summary>
public static class PicassoPresetsWeapons
{
	public static void AddTo( List<PicassoEffectPreset> list )
	{
		list.Add( new PicassoEffectPreset
		{
			Name = "Bullet tracer",
			Category = "Weapons",
			Summary = "A streak of light flies from the muzzle to where each shot lands, with a spark of light where it hits.",
			Source = """
			// Bullet tracer: a streak of light flies from the muzzle to where each shot lands, with a spark where it hits
			Effect.Name = "Bullet tracer";
			Effect.Joint = Joint.Muzzle;

			// Change these
			var streak = Color.Parse( "#fff2b0" );
			var thickness = 1.4;

			// A short glow where the shot lands, made only by EmitAt
			var spark = Sprite();
			spark.Shader = Shader.Sparks;
			spark.Color = Color.Parse( "#fff6d8" );
			spark.ColorEnd = Color.Parse( "#ff9a3a" );
			spark.Size = 4;
			spark.SizeEnd = 0.5;
			spark.Speed = 0;
			spark.Lifetime = 0.15;
			spark.Amount = 0;

			void OnShoot( Shot shot )
			{
				Tracer( shot.From, shot.To, streak, thickness );
				if ( shot.Hit ) spark.EmitAt( shot.To, 2 );
			}
			"""
		} );

		list.Add( new PicassoEffectPreset
		{
			Name = "Muzzle flash",
			Category = "Weapons",
			Summary = "A burst of flame at the muzzle with each shot, lighting up around it for a moment.",
			Source = """
			// Muzzle flash: a burst of flame at the muzzle with each shot, lighting up around it for a moment
			Effect.Name = "Muzzle flash";
			Effect.Joint = Joint.Muzzle;

			// Change these
			var flame = Color.Parse( "#fff0a0" );
			var glowFor = 0.06; // seconds the light stays

			// Flames thrown out of the muzzle, moving with the weapon
			var flames = Sprite();
			flames.Shader = Shader.Fire;
			flames.ComesFrom = ComesFrom.Sphere;
			flames.Spread = 1;
			flames.Picture = Picture.Ember;
			flames.Color = flame;
			flames.ColorEnd = Color.Parse( "#ff6a1a" );
			flames.Size = 4;
			flames.SizeEnd = 1;
			flames.Speed = 30;
			flames.Lifetime = 0.1;
			flames.Amount = 0;
			flames.Follow = true;

			// A soft glow behind them
			var glow = Sprite();
			glow.Color = Color.Parse( "#ffe08a" );
			glow.ColorEnd = Color.Parse( "#ff8a2a" );
			glow.Size = 7;
			glow.SizeEnd = 2;
			glow.Speed = 0;
			glow.Lifetime = 0.08;
			glow.Amount = 0;
			glow.Follow = true;

			// A bright light for a moment after each shot
			var light = Light();
			light.Color = Color.Parse( "#ffb25a" );
			light.Size = 140;
			light.Amount = 0;

			var dark = 0.0;

			void OnShoot( Shot shot )
			{
				flames.Emit( 6 );
				glow.Emit( 2 );
				light.Amount = 2.5;
				dark = t + glowFor;
			}

			void OnUpdate( float dt )
			{
				if ( t > dark ) light.Amount = 0;
			}
			"""
		} );

		list.Add( new PicassoEffectPreset
		{
			Name = "Blade trail",
			Category = "Weapons",
			Summary = "A blue trail behind the weapon as it swings, and sparks where a swing strikes.",
			Source = """
			// Blade trail: a blue trail behind the weapon as it swings, and sparks where a swing strikes
			Effect.Name = "Blade trail";
			Effect.Joint = Joint.Weapon;

			// A trail behind the weapon, short so it shows the swing
			var trail = Trail();
			trail.Shader = Shader.Ribbon;
			trail.Color = Color.Parse( "#d8ecff" );
			trail.ColorEnd = Color.Parse( "#5a9aff" );
			trail.Size = 3;
			trail.Lifetime = 0.25;

			// Sparks where a swing (or a shot) strikes, falling away
			var sparks = Sprite();
			sparks.Shader = Shader.Sparks;
			sparks.ComesFrom = ComesFrom.Sphere;
			sparks.Spread = 1;
			sparks.Picture = Picture.Ember;
			sparks.Color = Color.Parse( "#fff4c8" );
			sparks.ColorEnd = Color.Parse( "#ff9a3a" );
			sparks.Size = 1.6;
			sparks.SizeEnd = 0.3;
			sparks.Speed = 90;
			sparks.Gravity = 220;
			sparks.Lifetime = 0.45;
			sparks.Amount = 0;

			void OnShoot( Shot shot )
			{
				if ( shot.Hit ) sparks.EmitAt( shot.To, 16 );
			}

			void OnUpdate( float dt )
			{
				// Only while a weapon is in hand
				trail.Off = Weapon.Name == "";
			}
			"""
		} );
	}
}
