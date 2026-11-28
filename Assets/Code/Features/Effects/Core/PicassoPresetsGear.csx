/// <summary>Preset effects on the wearer's gear: smoke curling off the front of the weapon in your hands, and sparkles round the hat you wear.</summary>
public static class PicassoPresetsGear
{
	public static void AddTo( List<PicassoEffectPreset> list )
	{
		list.Add( new PicassoEffectPreset
		{
			Name = "Smoking barrel",
			Category = "Gear",
			Summary = "Grey smoke curls up off the front of the weapon in your hands, thicker for a moment after each shot.",
			Source = """
			// Smoking barrel: smoke off a part of the weapon you hold (the M4A1's gas block, the front of others)
			Effect.Name = "Smoking barrel";

			var front = Weapon.Part( "Front" );
			var gasblock = Weapon.Part( "Gasblock" );

			var smoke = Sprite();
			smoke.Joint = front;
			smoke.Color = Color.Parse( "#a0a0a0" );
			smoke.ColorEnd = Color.Parse( "#404040" );
			smoke.Blend = Blend.Alpha;
			smoke.Size = 0.8;
			smoke.SizeEnd = 3;
			smoke.Speed = 3;
			smoke.Gravity = -18;
			smoke.Lifetime = 1.6;
			smoke.Spread = 0.5;
			smoke.Turbulence = 30;
			smoke.Amount = 4;

			var heat = 0;

			void OnShoot( Shot shot )
			{
				heat = Math.Min( heat + 0.35, 1 );
			}

			void OnUpdate( float dt )
			{
				smoke.Off = Weapon.Name == "";
				smoke.Joint = Weapon.Is( "m4a1" ) ? gasblock : front;
				heat = Math.Max( heat - dt * 0.4, 0 );
				smoke.Amount = 4 + heat * 36;
			}
			"""
		} );

		list.Add( new PicassoEffectPreset
		{
			Name = "Hat sparkles",
			Category = "Gear",
			Summary = "Gold and pink glints twinkle round the hat you wear, wherever the Dresser put it. Wear a hat to see them.",
			Source = """
			// Hat sparkles: glints round the hat you wear, following it as you moved, turned and sized it
			Effect.Name = "Hat sparkles";

			var sparkles = Sprite();
			sparkles.Joint = Wear.Anchor( "hat" );
			sparkles.ComesFrom = ComesFrom.Sphere;
			sparkles.Spread = 6;
			sparkles.Size = 0.6;
			sparkles.SizeEnd = 0.1;
			sparkles.Speed = 1;
			sparkles.Gravity = 4;
			sparkles.Lifetime = 0.9;
			sparkles.Amount = 18;
			sparkles.ColorOverLife = Gradient( Color.White, Color.Parse( "#ffe27a" ), Color.Parse( "#ff9be0" ) );

			void OnUpdate( float dt )
			{
				sparkles.Off = Wear.Count() == 0;
			}
			"""
		} );
	}
}
