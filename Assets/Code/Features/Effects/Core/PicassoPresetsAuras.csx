/// <summary>Preset effects that wrap the whole body: glows, smoke and energy all round it.</summary>
public static class PicassoPresetsAuras
{
	public static void AddTo( List<PicassoEffectPreset> list )
	{
		list.Add( new PicassoEffectPreset
		{
			Name = "Holy aura",
			Category = "Auras",
			Summary = "A soft warm glow all round the body, sparkles drifting up through it and a light that breathes with it.",
			Source = """
			// Holy aura: a soft warm glow all round the body, sparkles drifting up through it, and a light that breathes with it
			Effect.Name = "Holy aura";
			Effect.Joint = Joint.Hips;

			// Change these
			var auraColor = Color.Parse( "#e8c878" );
			var lightColor = Color.Parse( "#ffe2a0" );
			var breathSpeed = 0.5; // breaths a second

			// Big soft glows inside a sphere round the body, swelling as they go and moving with it
			var glow = Sprite();
			glow.ComesFrom = ComesFrom.Sphere;
			glow.Offset = new Vector3( 0, 0, 12 );
			glow.Spread = 30;
			glow.Picture = Picture.Soft;
			glow.Color = auraColor;
			glow.ColorEnd = Color.Parse( "#7a5a24" );
			glow.Size = 9;
			glow.SizeEnd = 15;
			glow.Lifetime = 1.6;
			glow.Amount = 16;
			glow.Follow = true;

			// Little sparkles drifting up through it: negative gravity lifts them
			var sparkles = Sprite();
			sparkles.ComesFrom = ComesFrom.Sphere;
			sparkles.Offset = new Vector3( 0, 0, 12 );
			sparkles.Spread = 30;
			sparkles.Color = Color.Parse( "#fff6d0" );
			sparkles.ColorEnd = Color.Parse( "#ffd27a" );
			sparkles.Size = 1.6;
			sparkles.SizeEnd = 0.3;
			sparkles.Speed = 2;
			sparkles.Gravity = -20;
			sparkles.Lifetime = 1.5;
			sparkles.Amount = 10;
			sparkles.Follow = true;

			// A warm light at the chest
			var light = Light();
			light.Offset = new Vector3( 0, 0, 10 );
			light.Color = lightColor;
			light.Size = 90;

			void OnUpdate( float dt )
			{
				// One slow breath: the glow and the light swell together
				var breath = 1 + 0.3 * Math.Sin( t * breathSpeed * Math.PI * 2 );
				glow.Size = 9 * breath;
				light.Amount = 0.8 * breath;
			}
			"""
		} );

		list.Add( new PicassoEffectPreset
		{
			Name = "Dark aura",
			Category = "Auras",
			Summary = "Dark smoke rolling off the body with a purple glow smouldering inside it.",
			Source = """
			// Dark aura: dark smoke rolling off the body, with a purple glow smouldering inside it
			Effect.Name = "Dark aura";
			Effect.Joint = Joint.Hips;

			// Change these
			var smokeColor = Color.Parse( "#2a1238" );
			var glowColor = Color.Parse( "#6a2a9a" );

			// Solid smoke (Solid draws it opaque, so it reads in daylight), drifting up slowly
			var smoke = Sprite();
			smoke.Shader = Shader.LitSmoke;
			smoke.ComesFrom = ComesFrom.Sphere;
			smoke.Offset = new Vector3( 0, 0, 10 );
			smoke.Spread = 32;
			smoke.Picture = Picture.Soft;
			smoke.Solid = true;
			smoke.Color = smokeColor;
			smoke.ColorEnd = Color.Parse( "#08040c" );
			smoke.Size = 14;
			smoke.SizeEnd = 22;
			smoke.Speed = 3;
			smoke.Gravity = -5;
			smoke.Lifetime = 2.4;
			smoke.Amount = 18;
			smoke.Follow = true;

			// The purple glow inside it
			var glow = Sprite();
			glow.ComesFrom = ComesFrom.Sphere;
			glow.Offset = new Vector3( 0, 0, 10 );
			glow.Spread = 28;
			glow.Color = glowColor;
			glow.ColorEnd = Color.Parse( "#1a0628" );
			glow.Size = 8;
			glow.SizeEnd = 13;
			glow.Lifetime = 1.8;
			glow.Amount = 9;
			glow.Follow = true;

			// A dim light that smoulders unevenly: Math.Noise wanders smoothly between -1 and 1
			var light = Light();
			light.Offset = new Vector3( 0, 0, 10 );
			light.Color = glowColor;
			light.Size = 70;

			void OnUpdate( float dt )
			{
				light.Amount = 0.6 + 0.4 * Math.Noise( t * 1.5 );
			}
			"""
		} );

		list.Add( new PicassoEffectPreset
		{
			Name = "Rainbow",
			Category = "Auras",
			Summary = "Rainbow colours scrolling round a turning ring at the waist, with sparkles rising through it.",
			Source = """
			// Rainbow: rainbow colours scrolling round a turning ring at the waist, sparkles rising through it
			Effect.Name = "Rainbow";
			Effect.Joint = Joint.Hips;

			// Change these
			var spinSpeed = 60; // degrees a second
			var scrollSpeed = 120; // how fast the colours run round, degrees of hue a second

			// 24 glows kept evenly round a flat ring
			var ring = Sprite();
			ring.ComesFrom = ComesFrom.Ring;
			ring.Facing = Facing.Flat;
			ring.Offset = new Vector3( 0, 0, 4 );
			ring.Spread = 16;
			ring.Keep = 24;
			ring.Size = 3.5;
			ring.Lifetime = 2;
			ring.Spin = spinSpeed;
			// Locked to the hips, so the ring leans and sways with them
			ring.Bolted = true;

			// Each glow takes its hue from its place round the ring, and the hues run on with time
			ring.Particle = p =>
			{
				p.Color = Color.FromHsv( p.Index * 15 + t * scrollSpeed, 1, 1 );
			};

			// Sparkles rising all round the body, starting white and fading to violet
			var sparkles = Sprite();
			sparkles.ComesFrom = ComesFrom.Sphere;
			sparkles.Offset = new Vector3( 0, 0, 8 );
			sparkles.Spread = 28;
			sparkles.Color = Color.White;
			sparkles.ColorEnd = Color.Parse( "#a05cff" );
			sparkles.Size = 2;
			sparkles.SizeEnd = 0.3;
			sparkles.Speed = 2;
			sparkles.Gravity = -18;
			sparkles.Lifetime = 1.5;
			sparkles.Amount = 14;
			"""
		} );

		list.Add( new PicassoEffectPreset
		{
			Name = "Power up",
			Category = "Auras",
			Summary = "Anime-style energy surging up from a ring at the feet, roaring higher the faster you run and flaring when you jump.",
			Source = """
			// Power up: energy surging up from a ring at the feet, roaring higher the faster you run, flaring on a jump
			Effect.Name = "Power up";
			Effect.Joint = Joint.Ground;

			// Change these
			var energyColor = Color.Parse( "#ffe14a" );
			var tipColor = Color.Parse( "#ff7a00" );
			var calm = 20; // streaks a second standing still
			var flatOut = 80; // streaks a second at full speed
			var fullSpeed = 320; // inches a second that counts as full speed

			// Streaks rising fast from a flat ring round the feet: strong negative gravity shoots them up
			var surge = Sprite();
			surge.ComesFrom = ComesFrom.Ring;
			surge.Facing = Facing.Flat;
			surge.Spread = 16;
			surge.Picture = Picture.Ember;
			surge.Color = energyColor;
			surge.ColorEnd = tipColor;
			surge.Size = 4;
			surge.SizeEnd = 1;
			surge.Speed = 6;
			surge.Gravity = -220;
			surge.Lifetime = 0.5;
			surge.Follow = true;

			// A burst for jumps, made only by Emit
			var flare = Sprite();
			flare.ComesFrom = ComesFrom.Ring;
			flare.Facing = Facing.Flat;
			flare.Spread = 12;
			flare.Color = Color.White;
			flare.ColorEnd = energyColor;
			flare.Size = 3;
			flare.SizeEnd = 0.5;
			flare.Speed = 60;
			flare.Lifetime = 0.5;
			flare.Amount = 0;

			var light = Light();
			light.Offset = new Vector3( 0, 0, 20 );
			light.Color = energyColor;
			light.Size = 110;

			var power = 0;

			void OnUpdate( float dt )
			{
				// Power follows your speed, easing towards it so it swells and settles smoothly
				var target = Math.Clamp( speed / fullSpeed, 0, 1 );
				power += (target - power) * Math.Min( dt * 3, 1 );
				surge.Amount = Math.Lerp( calm, flatOut, power );
				surge.Gravity = -220 - power * 200;
				light.Amount = 0.6 + power * 1.6 + 0.2 * Math.Noise( t * 8 );
			}

			void OnJump()
			{
				flare.Emit( 20 + power * 30 );
			}
			"""
		} );

		list.Add( new PicassoEffectPreset
		{
			Name = "Banners",
			Category = "Orbits",
			Summary = "Small cloth banners circle you, each waving in a wind of its own.",
			Source = """
			// Banners: small cloth banners circle you, each waving in a wind of its own
			Effect.Name = "Banners";
			Effect.Joint = Joint.Chest;

			// Change these
			var colors = new[] { Color.Parse( "#d03030" ), Color.Parse( "#f0c040" ), Color.Parse( "#3070d0" ) };
			var wind = 0.6; // how fast they wave, 0 to 1

			var banners = Sprite();
			banners.Shader = Shader.Flag;
			banners.ShaderAmount = wind;
			banners.ComesFrom = ComesFrom.Ring;
			banners.Facing = Facing.Flat;
			banners.Spread = 22;
			banners.Keep = 6;
			banners.Size = 4;
			banners.Particle = p =>
			{
				p.Color = colors[p.Index % colors.Count];
				// Each bobs up and down on its own beat
				p.Offset = new Vector3( 0, 0, Math.Sin( t * 1.5 + p.Index ) * 2 );
			};

			void OnUpdate( float dt )
			{
				banners.Spin = 30;
			}
			"""
		} );

		list.Add( new PicassoEffectPreset
		{
			Name = "Spirit orbs",
			Category = "Orbits",
			Summary = "Glowing bubbles circle you slowly, bright at their rims and bobbing as they go.",
			Source = """
			// Spirit orbs: glowing bubbles circle you slowly, bright at their rims and bobbing as they go
			Effect.Name = "Spirit orbs";
			Effect.Joint = Joint.Chest;

			// Change these
			var orbColor = Color.Parse( "#80d8ff" );
			var count = 5;

			var orbs = Sprite();
			orbs.Shader = Shader.Rim;
			orbs.ShaderAmount = 0.6;
			orbs.Color = orbColor;
			orbs.ComesFrom = ComesFrom.Ring;
			orbs.Facing = Facing.Flat;
			orbs.Spread = 20;
			orbs.Keep = count;
			orbs.Size = 3;
			orbs.Particle = p =>
			{
				p.Offset = new Vector3( 0, 0, Math.Sin( t * 2 + p.Index * 1.3 ) * 4 );
				p.Size = 3 + Math.Sin( t * 3 + p.Index ) * 0.5;
			};

			void OnUpdate( float dt )
			{
				orbs.Spin = 25;
			}
			"""
		} );
	}
}
