/// <summary>Preset effects that live with their wearer: flames off the whole body, trails, connected stars, a springy tail, a path, a counter with a text, surface-aware steps and a glow that knows who is near.</summary>
public static class PicassoPresetsLiving
{
	public static void AddTo( List<PicassoEffectPreset> list )
	{
		list.Add( new PicassoEffectPreset
		{
			Name = "Whole-body flames",
			Category = "Living",
			Summary = "Flames lick up off your whole body as it stands, white at the skin, orange, then smoke red.",
			Source = """
			// Whole-body flames: flames rise off every part of your skin, posed as you move
			Effect.Name = "Whole-body flames";

			// Upright flame tongues (the Fire shader) on points all over the body, rising and swelling as they burn out
			var flames = Sprite();
			flames.ComesFrom = ComesFrom.Body;
			flames.Shader = Shader.Fire;
			flames.ShaderAmount = 0.6;
			flames.Amount = 110;
			flames.Speed = 3;
			flames.Gravity = -70;
			flames.Lifetime = 0.55;
			flames.Size = 5;
			flames.Turbulence = 30;
			flames.TurbulenceScale = 10;
			flames.ColorOverLife = Gradient( 0, Color.White, 0.2, Color.Yellow, 0.55, Color.Orange, 1, Color.Parse( "#801000" ) );
			flames.SizeOverLife = Curve( 0.5, 1, 0.3 );

			var embers = Sprite();
			embers.ComesFrom = ComesFrom.Body;
			embers.Amount = 12;
			embers.Speed = 20;
			embers.Gravity = -60;
			embers.Lifetime = 1.2;
			embers.Size = 0.5;
			embers.Picture = Picture.Ember;
			embers.Color = Color.Orange;
			"""
		} );

		list.Add( new PicassoEffectPreset
		{
			Name = "Comet sparks",
			Category = "Living",
			Summary = "Sparks fly from your hand trailing long blue tails, curving down like comets.",
			Source = """
			// Comet sparks: sparks from the right hand, each with a fading tail
			Effect.Name = "Comet sparks";
			Effect.Joint = Joint.RightHand;

			var comets = Sprite();
			comets.Amount = 6;
			comets.Speed = 90;
			comets.Gravity = 140;
			comets.Lifetime = 1.4;
			comets.Size = 1.2;
			comets.Trail = 0.6;
			comets.ColorOverLife = Gradient( Color.White, Color.Cyan, Color.Blue );
			"""
		} );

		list.Add( new PicassoEffectPreset
		{
			Name = "Constellation aura",
			Category = "Living",
			Summary = "Slow stars drift round you and draw thin lines between those close together, like a star chart.",
			Source = """
			// Constellation aura: drifting stars joined by lines when close
			Effect.Name = "Constellation aura";
			Effect.Joint = Joint.Chest;

			var stars = Sprite();
			stars.ComesFrom = ComesFrom.AroundBody;
			stars.Spread = 20;
			stars.Amount = 9;
			stars.Lifetime = 3;
			stars.Speed = 3;
			stars.Turbulence = 20;
			stars.Size = 1.6;
			stars.Follow = true;
			stars.Color = Color.Parse( "#d6e6ff" );
			stars.AlphaOverLife = Curve( 0, 1, 1, 0 );
			stars.Connect = 20;
			stars.Width = 0.3;
			"""
		} );

		list.Add( new PicassoEffectPreset
		{
			Name = "Fox tail",
			Category = "Living",
			Summary = "A bushy orange tail with a white tuft at its tip swings behind you as you walk, jump and turn.",
			Source = """
			// Fox tail: a bushy spring chain from the hips, orange with a white tuft at its tip
			Effect.Name = "Fox tail";

			var tail = Chain( Joint.Hips, 10, 2.8 );
			tail.Direction = new Vector3( -1, 0, -0.3 );
			tail.Stiffness = 0.55;
			tail.Damping = 0.05;
			tail.Color = Color.Parse( "#e8701a" );
			tail.ColorEnd = Color.Parse( "#f6a65c" );
			tail.Width = 6;
			tail.WidthEnd = 3;

			var tuft = Sprite();
			tuft.Joint = tail.Tip;
			tuft.Amount = 14;
			tuft.Speed = 2;
			tuft.Size = 2.2;
			tuft.Lifetime = 0.4;
			tuft.Color = Color.White;
			"""
		} );

		list.Add( new PicassoEffectPreset
		{
			Name = "Heart-path orbit",
			Category = "Living",
			Summary = "Pink motes race round a heart in front of your chest, leaving short tails.",
			Source = """
			// Heart-path orbit: motes ride a heart's outline round the chest
			Effect.Name = "Heart-path orbit";
			Effect.Joint = Joint.Chest;
			Effect.Offset = new Vector3( 10, 0, 0 );

			var motes = Sprite();
			motes.Path = Shapes.Heart;
			motes.Spread = 12;
			motes.PathSpeed = 0.35;
			motes.PathOffset = 1;
			motes.Follow = true;
			motes.Amount = 16;
			motes.Lifetime = 2.5;
			motes.Size = 1;
			motes.Trail = 0.25;
			motes.Color = Color.Parse( "#ff5fa8" );
			"""
		} );

		list.Add( new PicassoEffectPreset
		{
			Name = "Kill streak fire",
			Category = "Living",
			Summary = "Each kill feeds a fire round you and counts it over your head (x2, x3); eight quiet seconds or a death put it out.",
			Source = """
			// Kill streak fire: a counter kept between events, a fire as big as it, its number in the air
			Effect.Name = "Kill streak fire";

			var streak = 0;
			var quiet = 0;

			var fire = Sprite();
			fire.ComesFrom = ComesFrom.Body;
			fire.Shader = Shader.Fire;
			fire.Amount = 0;
			fire.Speed = 4;
			fire.Gravity = -80;
			fire.Lifetime = 0.5;
			fire.Size = 4;
			fire.ColorOverLife = Gradient( Color.Yellow, Color.Orange, Color.Red );

			// The count well above the head, clear of hats and helmets
			var label = Sprite();
			label.Amount = 0;
			label.Joint = Joint.Crown;
			label.Offset = new Vector3( 0, 0, 16 );
			label.Size = 6;
			label.Color = Color.Orange;

			void Cool()
			{
				streak = 0;
				fire.Amount = 0;
				label.Text = "";
			}

			void Second()
			{
				quiet = quiet + 1;
				if ( quiet >= 8 && streak > 0 ) Cool();
			}

			var clock = Every( 1, Second );

			void OnKill()
			{
				streak = streak + 1;
				quiet = 0;
				fire.Amount = Math.Min( 100, streak * 25 );
				if ( streak >= 2 ) label.Text = "x" + streak;
			}

			void OnDeath()
			{
				Cool();
			}
			"""
		} );

		list.Add( new PicassoEffectPreset
		{
			Name = "Surface steps",
			Category = "Living",
			Summary = "Every footstep kicks up what you walk on: dust on dirt, green bits on grass, sparks on metal, flakes on snow, splashes in water.",
			Source = """
			// Surface steps: each step's puff matches the surface under the foot
			Effect.Name = "Surface steps";

			var kick = Sprite();
			kick.Amount = 0;
			kick.Speed = 25;
			kick.Gravity = 200;
			kick.Lifetime = 0.6;
			kick.Size = 1.2;
			kick.Collide = true;
			kick.Bounce = 0.2;

			var splash = Sprite();
			splash.Amount = 0;
			splash.ComesFrom = ComesFrom.Ring;
			splash.Spread = 3;
			splash.Speed = 30;
			splash.Gravity = 300;
			splash.Lifetime = 0.5;
			splash.Size = 0.8;
			splash.Color = Color.Parse( "#9fd4ff" );

			void OnFootstep( Step step )
			{
				if ( step.Surface == "water" )
				{
					splash.EmitAt( step.Place, 10 );
				}
				else
				{
					kick.Color = step.Surface == "grass" ? Color.Green : step.Surface == "snow" ? Color.White : step.Surface == "metal" ? Color.Yellow : step.Surface == "sand" ? Color.Parse( "#e8d39a" ) : Color.Parse( "#a08060" );
					kick.Speed = step.Surface == "metal" ? 70 : 25;
					kick.EmitAt( step.Place, step.Surface == "metal" ? 6 : 4 );
				}
			}
			"""
		} );

		list.Add( new PicassoEffectPreset
		{
			Name = "Friends nearby glow",
			Category = "Living",
			Summary = "A warm glow grows round you as other players come near, and turns towards the nearest one.",
			Source = """
			// Friends nearby glow: brighter with every player within 400 inches, leaning to the nearest
			Effect.Name = "Friends nearby glow";
			Effect.Joint = Joint.Chest;

			var glow = Sprite();
			glow.ComesFrom = ComesFrom.AroundBody;
			glow.Spread = 14;
			glow.Amount = 0;
			glow.Speed = 2;
			glow.Lifetime = 1.5;
			glow.Size = 2;
			glow.Color = Color.Parse( "#ffd27a" );

			var warm = Light();
			warm.Size = 80;
			warm.Amount = 0;
			warm.Color = Color.Parse( "#ffb347" );

			void OnUpdate( float dt )
			{
				var near = Players.Near( 400 );
				glow.Amount = Math.Min( 60, near * 15 );
				warm.Amount = Math.Min( 2, near * 0.5 );
				glow.Offset = Players.NearestDirection * 6;
			}
			"""
		} );
	}
}
