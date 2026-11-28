/// <summary>Preset effects that meet the world: sprites that collide and bounce, forces, curves and gradients, mesh particles, decals and sub-emitters.</summary>
public static class PicassoPresetsWorld
{
	public static void AddTo( List<PicassoEffectPreset> list )
	{
		list.Add( new PicassoEffectPreset
		{
			Name = "Bouncing sparks",
			Category = "World",
			Summary = "Each shot throws hot sparks from where it hits; they bounce off the floor and walls, cooling from white to red.",
			Source = """
			// Bouncing sparks: each shot throws hot sparks that bounce off the world, cooling as they go
			Effect.Name = "Bouncing sparks";

			// Streaks (the Sparks shader) long enough to read in daylight
			var sparks = Sprite();
			sparks.Amount = 0;
			sparks.Speed = 160;
			sparks.Gravity = 386;
			sparks.Lifetime = 1.6;
			sparks.Size = 1.4;
			sparks.Shader = Shader.Sparks;
			sparks.ShaderAmount = 0.6;
			sparks.Collide = true;
			sparks.Bounce = 0.55;
			sparks.Friction = 0.25;
			sparks.ColorOverLife = Gradient( 0, Color.White, 0.15, Color.Yellow, 0.5, Color.Orange, 1, Color.Red );
			sparks.SizeOverLife = Curve( 1, 0.8, 0 );

			void OnShoot( Shot shot )
			{
				if ( shot.Hit ) sparks.EmitAt( shot.To - shot.Direction * 2, 24 );
			}
			"""
		} );

		list.Add( new PicassoEffectPreset
		{
			Name = "Hand orbit",
			Category = "World",
			Summary = "Motes swirl round your right hand and stream across to the left, glowing violet to blue.",
			Source = """
			// Hand orbit: motes swirl round one hand and are drawn to the other
			Effect.Name = "Hand orbit";
			Effect.Joint = Joint.RightHand;

			var motes = Sprite();
			motes.ComesFrom = ComesFrom.Ring;
			motes.Spread = 5;
			motes.Speed = 4;
			motes.Amount = 60;
			motes.Lifetime = 1.8;
			motes.Size = 1.6;
			motes.Swirl = 300;
			motes.AttractTo( Joint.LeftHand, 220 );
			motes.Drag = 0.8;
			motes.ColorOverLife = Gradient( Color.Parse( "#c77dff" ), Color.Parse( "#7b2cbf" ), Color.Parse( "#4cc9f0" ) );
			motes.AlphaOverLife = Curve( 0, 1, 1, 0 );

			var glow = Light();
			glow.Color = Color.Parse( "#9d4edd" );
			glow.Size = 50;
			glow.Amount = 1;
			"""
		} );

		list.Add( new PicassoEffectPreset
		{
			Name = "Speed aura",
			Category = "World",
			Summary = "An aura round you that grows, brightens and streams backwards the faster you move.",
			Source = """
			// Speed aura: grows and streams back with your speed
			Effect.Name = "Speed aura";
			Effect.Joint = Joint.Chest;

			// Change these
			var fullSpeed = 400; // inches a second for the strongest aura

			var aura = Sprite();
			aura.ComesFrom = ComesFrom.Sphere;
			aura.Spread = 14;
			aura.Speed = 2;
			aura.Lifetime = 0.7;
			aura.Picture = Picture.Soft;
			aura.SizeOverLife = Curve( 0.4, 1, 0.2 );
			var heat = Gradient( Color.Parse( "#4cc9f0" ), Color.Parse( "#f72585" ) );

			void OnUpdate( float dt )
			{
				var share = Math.Clamp( Player.Speed / fullSpeed, 0, 1 );
				aura.Amount = 5 + 60 * share;
				aura.Size = 2 + 5 * share;
				aura.Color = heat.At( share );
				aura.Wind = Player.Velocity * -1.5;
			}
			"""
		} );

		list.Add( new PicassoEffectPreset
		{
			Name = "Coin shower",
			Category = "World",
			Summary = "Gold coins pour from above your head, tumble and bounce on the ground.",
			Source = """
			// Coin shower: real coins that tumble and bounce
			Effect.Name = "Coin shower";
			Effect.Joint = Joint.Crown;
			Effect.Offset = new Vector3( 0, 0, 12 );

			var coins = Sprite();
			coins.Model = "coin";
			coins.Size = 2.5;
			coins.Amount = 10;
			coins.Speed = 40;
			coins.Spread = 4;
			coins.Gravity = 386;
			coins.Lifetime = 3;
			coins.Tumble = 360;
			coins.Collide = true;
			coins.Bounce = 0.35;
			coins.Friction = 0.5;
			coins.Color = Color.Parse( "#ffd166" );
			coins.AlphaOverLife = Curve.Keys( 0, 1, 0.85, 1, 1, 0 );
			"""
		} );

		list.Add( new PicassoEffectPreset
		{
			Name = "Fire trail",
			Category = "World",
			Summary = "Flames curl off your feet as you move, white hot to deep red, swelling as they rise.",
			Source = """
			// Fire trail: flames left behind your feet, white hot to red
			Effect.Name = "Fire trail";
			Effect.Joint = Joint.Ground;

			var fire = Sprite();
			fire.Shader = Shader.Fire;
			fire.Spread = 8;
			fire.Speed = 8;
			fire.Gravity = -60;
			fire.Lifetime = 0.9;
			fire.Size = 9;
			fire.Turbulence = 40;
			fire.TurbulenceScale = 20;
			fire.ColorOverLife = Gradient( 0, Color.White, 0.2, Color.Yellow, 0.55, Color.Orange, 1, Color.Parse( "#5a0a00" ) );
			fire.SizeOverLife = Curve( 0.5, 1.2, 0.3 );

			void OnUpdate( float dt )
			{
				fire.Amount = Player.OnGround && Player.Speed > 20 ? 80 : 0;
			}
			"""
		} );

		list.Add( new PicassoEffectPreset
		{
			Name = "Fireworks",
			Category = "World",
			Summary = "Rockets rise from your hand when you jump and burst into coloured sparks that fall and fade.",
			Source = """
			// Fireworks: a rocket rises, then bursts into coloured sparks
			Effect.Name = "Fireworks";
			Effect.Joint = Joint.RightHand;

			// Rockets climb straight up from the hand (a cone facing up: a plain sprite flies any way), each with a fading tail
			var rocket = Sprite();
			rocket.Amount = 0;
			rocket.ComesFrom = ComesFrom.Cone;
			rocket.Facing = Facing.Up;
			rocket.Angle = 10;
			rocket.Speed = 210;
			rocket.Gravity = 120;
			rocket.Lifetime = 0.6;
			rocket.Size = 1.2;
			rocket.Trail = 0.3;
			rocket.ColorOverLife = Gradient( Color.Parse( "#fff3b0" ), Color.Orange );

			// The burst, about 100 inches over the hand: bright streaking sparks, white hot, then their colour, with a soft glow round each
			var burst = Sprite();
			burst.Amount = 0;
			burst.Speed = 120;
			burst.Gravity = 90;
			burst.Drag = 1.5;
			burst.Lifetime = 1.5;
			burst.Size = 3.5;
			burst.Shader = Shader.Sparks;
			burst.ShaderAmount = 0.7;
			burst.InheritVelocity = 0.2;
			burst.ColorOverLife = Gradient( 0, Color.White, 0.12, Color.Parse( "#fff3b0" ), 0.35, Color.Parse( "#ff2bd6" ), 0.7, Color.Parse( "#00e5ff" ), 1, Color.Parse( "#5b2bff" ) );
			burst.SizeOverLife = Curve( 1.3, 1, 0.4 );
			burst.AlphaOverLife = Curve( 1, 1, 0.8, 0 );
			rocket.SubEmit( burst, On.Die, 28 );

			var glow = Sprite();
			glow.Amount = 0;
			glow.Speed = 100;
			glow.Gravity = 90;
			glow.Drag = 1.5;
			glow.Lifetime = 1.1;
			glow.Size = 10;
			glow.Picture = Picture.Soft;
			glow.InheritVelocity = 0.2;
			glow.ColorOverLife = Gradient( 0, Color.White, 0.3, Color.Parse( "#ff6be6" ), 1, Color.Parse( "#3a0ca3" ) );
			glow.AlphaOverLife = Curve( 0.9, 0.5, 0 );
			rocket.SubEmit( glow, On.Die, 6 );

			void OnJump()
			{
				rocket.Emit( 2 );
			}
			"""
		} );

		list.Add( new PicassoEffectPreset
		{
			Name = "Scorch marks",
			Category = "World",
			Summary = "Every shot that hits leaves a scorch mark and a puff of smoke where it struck.",
			Source = """
			// Scorch marks: a burn on whatever your shots hit
			Effect.Name = "Scorch marks";

			var smoke = Sprite();
			smoke.Amount = 0;
			smoke.Speed = 20;
			smoke.Gravity = -30;
			smoke.Lifetime = 1.2;
			smoke.Size = 2;
			smoke.Solid = true;
			smoke.ColorOverLife = Gradient( Color.Parse( "#ffb347" ), Color.Parse( "#333333" ) );
			smoke.SizeOverLife = Curve( 0.4, 1.5 );

			void OnShoot( Shot shot )
			{
				if ( !shot.Hit ) return;
				Decal( Decal.Scorch, shot.To, 10, shot.Direction * -1, Color.White, 8 );
				smoke.EmitAt( shot.To, 6 );
			}
			"""
		} );
	}
}
