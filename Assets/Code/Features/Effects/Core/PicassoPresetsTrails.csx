/// <summary>Preset effects that follow movement: trails behind the hands and feet, and what the feet leave on the ground.</summary>
public static class PicassoPresetsTrails
{
	public static void AddTo( List<PicassoEffectPreset> list )
	{
		list.Add( new PicassoEffectPreset
		{
			Name = "Speed trail",
			Category = "Trails",
			Summary = "A streak behind each foot that grows longer, wider and whiter the faster you run.",
			Source = """
			// Speed trail: a streak behind each foot that grows longer, wider and whiter the faster you run
			Effect.Name = "Speed trail";
			Effect.Joint = Joint.Hips;

			// Change these
			var streakColor = Color.Parse( "#5ad0ff" );
			var fastColor = Color.Parse( "#ffffff" );
			var fullSpeed = 300; // inches a second at which the streaks show fully

			var leftTrail = Trail();
			leftTrail.Shader = Shader.Ribbon;
			leftTrail.Joint = Joint.LeftFoot;
			var rightTrail = Trail();
			rightTrail.Shader = Shader.Ribbon;
			rightTrail.Joint = Joint.RightFoot;
			var trails = new[] { leftTrail, rightTrail };

			foreach ( var trail in trails )
			{
				trail.Offset = new Vector3( 0, 0, 1 );
				trail.Size = 4;
				trail.Lifetime = 0.35;
			}

			void OnUpdate( float dt )
			{
				// The streaks fade in with speed, whiten, widen and last longer: a colour's fourth number is how opaque it is
				var show = Math.Clamp( speed / fullSpeed, 0, 1 );
				var hot = Color.Lerp( streakColor, fastColor, show * show );
				var c = new Color( hot.R, hot.G, hot.B, show );
				foreach ( var trail in trails )
				{
					trail.Color = c;
					trail.Size = 2 + 4 * show;
					trail.Lifetime = 0.15 + 0.35 * show;
				}
			}
			"""
		} );

		list.Add( new PicassoEffectPreset
		{
			Name = "Hand ribbons",
			Category = "Trails",
			Summary = "Long ribbons of colour from both hands, running through the rainbow on opposite sides of it and breathing in width.",
			Source = """
			// Hand ribbons: long ribbons from both hands, running through the rainbow opposite each other and breathing in width
			Effect.Name = "Hand ribbons";

			// Change these
			var hueSpeed = 60; // degrees of hue a second
			var width = 1.4; // inches
			var length = 0.9; // seconds a ribbon lasts

			var left = Trail();
			left.Shader = Shader.Ribbon;
			left.Joint = Joint.LeftHand;
			var right = Trail();
			right.Shader = Shader.Ribbon;
			right.Joint = Joint.RightHand;

			// A small glow in each hand, the colour of its ribbon
			var leftGlow = Sprite();
			leftGlow.Joint = Joint.LeftHand;
			var rightGlow = Sprite();
			rightGlow.Joint = Joint.RightHand;

			foreach ( var ribbon in new[] { left, right } ) ribbon.Lifetime = length;
			foreach ( var glow in new[] { leftGlow, rightGlow } )
			{
				glow.Size = 2;
				glow.SizeEnd = 0.5;
				glow.Speed = 0;
				glow.Lifetime = 0.3;
				glow.Amount = 20;
				glow.Follow = true;
			}

			void OnUpdate( float dt )
			{
				// Half a turn of hue apart, so the two ribbons are always opposite colours
				var a = Color.FromHsv( t * hueSpeed, 0.8, 1 );
				var b = Color.FromHsv( t * hueSpeed + 180, 0.8, 1 );
				left.Color = a;
				leftGlow.Color = a;
				right.Color = b;
				rightGlow.Color = b;
				var breathe = width * (1 + 0.4 * Math.Sin( t * 4 ));
				left.Size = breathe;
				right.Size = breathe;
			}
			"""
		} );

		list.Add( new PicassoEffectPreset
		{
			Name = "Paintbrush",
			Category = "Trails",
			Summary = "The right hand paints a thick stroke that changes colour through the Picasso palette, dripping paint as it goes.",
			Source = """
			// Paintbrush: the right hand paints a thick stroke through the Picasso palette, dripping paint as it goes
			Effect.Name = "Paintbrush";
			Effect.Joint = Joint.RightHand;

			// Change these
			var palette = new[] { Color.Parse( "#fab103" ), Color.Parse( "#e11103" ), Color.Parse( "#295fc4" ), Color.Parse( "#f8ebd4" ), Color.Parse( "#0a0706" ) };
			var perColour = 1.2; // seconds on each colour
			var stroke = 3; // inches wide

			var paint = Trail();
			paint.Size = stroke;
			paint.Lifetime = 1.4;

			// Drips: solid drops falling from the brush, more when the hand moves
			var drips = Sprite();
			drips.Solid = true;
			drips.Picture = Picture.Soft;
			drips.Spread = 1;
			drips.Size = 1.2;
			drips.SizeEnd = 0.6;
			drips.Speed = 2;
			drips.Gravity = 250;
			drips.Lifetime = 0.6;

			// The loaded brush tip: one solid blob kept at the hand
			var tip = Sprite();
			tip.Solid = true;
			tip.Picture = Picture.Soft;
			tip.Keep = 1;
			tip.Size = 1.8;
			tip.Lifetime = 1;
			tip.Follow = true;

			void OnUpdate( float dt )
			{
				// Which colour now and how far into it, blending into the next over the last fifth
				var at = t / perColour;
				var i = Math.Floor( at ) % palette.Count;
				var next = (i + 1) % palette.Count;
				var c = Color.Lerp( palette[i], palette[next], Math.SmoothStep( 0.8, 1, Math.Frac( at ) ) );
				paint.Color = c;
				drips.Color = c;
				tip.Color = c;
				drips.Amount = moving ? 8 : 2;
			}
			"""
		} );

		list.Add( new PicassoEffectPreset
		{
			Name = "Footstep dust",
			Category = "Feet",
			Summary = "Puffs of dust kicked up by each foot as you run, thicker the faster you go, with a skid cloud when you stop.",
			Source = """
			// Footstep dust: puffs of dust kicked up by each foot as you run, thicker the faster you go, a skid cloud when you stop
			Effect.Name = "Footstep dust";

			// Change these
			var dustColor = Color.Parse( "#a89070" );
			var thickness = 12; // inches a second of speed for each puff a second

			// Solid soft puffs that grow and drift up a little as they fade
			Layer Dust( var joint )
			{
				var d = Sprite();
				d.Shader = Shader.Soft;
				d.Joint = joint;
				d.ComesFrom = ComesFrom.Sphere;
				d.Picture = Picture.Soft;
				d.Solid = true;
				d.Spread = 3;
				d.Color = dustColor;
				d.ColorEnd = new Color( dustColor.R, dustColor.G, dustColor.B, 0 );
				d.Size = 2;
				d.SizeEnd = 7;
				d.Speed = 8;
				d.Gravity = -4;
				d.Lifetime = 0.9;
				d.Amount = 0;
				return d;
			}

			var left = Dust( Joint.LeftFoot );
			var right = Dust( Joint.RightFoot );

			void OnUpdate( float dt )
			{
				var puffs = grounded && moving ? speed / thickness : 0;
				left.Amount = puffs;
				right.Amount = puffs;
			}

			void OnStopMoving()
			{
				if ( !grounded ) return;
				left.Emit( 6 );
				right.Emit( 6 );
			}
			"""
		} );

		list.Add( new PicassoEffectPreset
		{
			Name = "Blossom steps",
			Category = "Feet",
			Summary = "Pink petals tossed up round your feet as you walk, swaying as they flutter down.",
			Source = """
			// Blossom steps: pink petals tossed up round your feet as you walk, swaying as they flutter down
			Effect.Name = "Blossom steps";
			Effect.Joint = Joint.Ground;
			Effect.Offset = new Vector3( 0, 0, 1 );

			// Change these
			var petalColor = Color.Parse( "#ffb3cf" );
			var paleColor = Color.Parse( "#fff0f5" );
			var petals = 8; // petals a second while walking

			var blossom = Sprite();
			blossom.ComesFrom = ComesFrom.Ring;
			blossom.Facing = Facing.Flat;
			blossom.Spread = 10;
			blossom.Picture = Picture.Soft;
			blossom.Solid = true;
			blossom.Color = petalColor;
			blossom.ColorEnd = paleColor;
			blossom.Size = 1.2;
			blossom.Speed = 18;
			blossom.Gravity = 20;
			blossom.Lifetime = 2;

			// Each petal sways side to side as it falls; its Seed (0 to 1, its own) keeps them out of step.
			// This runs for every petal every frame, so it stays one short line
			blossom.Particle = p =>
			{
				p.Offset = new Vector3( Math.Sin( p.Age * 3 + p.Seed * 6 ) * 3, 0, 0 );
			};

			void OnUpdate( float dt )
			{
				blossom.Amount = moving && grounded ? petals : 0;
			}
			"""
		} );

		list.Add( new PicassoEffectPreset
		{
			Name = "Glowing footprints",
			Category = "Feet",
			Summary = "Each step leaves a glowing print on the ground that stays behind you and slowly fades.",
			Source = """
			// Glowing footprints: each step leaves a glowing print on the ground that stays behind you and slowly fades
			Effect.Name = "Glowing footprints";

			// Change these
			var printColor = Color.Parse( "#5af0d0" );
			var stride = 26; // inches between prints
			var stay = 3; // seconds a print lasts

			// A print: one still sprite, made only by Emit and left where it was made (Follow stays off)
			Layer Prints( var joint )
			{
				var p = Sprite();
				p.Joint = joint;
				p.Offset = new Vector3( 0, 0, -1 );
				p.Facing = Facing.Flat;
				p.Picture = Picture.Soft;
				p.Color = printColor;
				p.ColorEnd = Color.Parse( "#103850" );
				p.Size = 3.5;
				p.SizeEnd = 2;
				p.Speed = 0;
				p.Lifetime = stay;
				p.Amount = 0;
				return p;
			}

			var left = Prints( Joint.LeftFoot );
			var right = Prints( Joint.RightFoot );

			// How far you went since the last print, and which foot is next
			var walked = 0;
			var leftNext = true;

			void OnUpdate( float dt )
			{
				if ( !grounded || !moving ) return;
				walked += speed * dt;
				if ( walked < stride ) return;
				walked -= stride;
				if ( leftNext ) left.Emit( 1 );
				else right.Emit( 1 );
				leftNext = !leftNext;
			}
			"""
		} );
	}
}
