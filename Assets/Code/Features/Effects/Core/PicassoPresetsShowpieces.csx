/// <summary>Preset effects that show off beams, afterimages, rhythms, colour modes, moments, held keys, the face and body overlays, each a short script to start from.</summary>
public static class PicassoPresetsShowpieces
{
	public static void AddTo( List<PicassoEffectPreset> list )
	{
		Add( list, "Afterimage dash", "Glowing copies of you left behind as you run, fading in half a second.", """
			// Afterimage dash: glowing copies of you left behind as you run
			Effect.Name = "Afterimage dash";

			var ghost = Afterimage();
			ghost.Every = 0.08;
			ghost.Lifetime = 0.5;
			ghost.Copies = 4;
			ghost.Color = Color.Parse( "#5ad1ff" );
			ghost.WithWeapon = true;
			""" );
		Add( list, "Arc beam", "A crackling band of light between your hands, flickering.", """
			// Arc beam: a band of light between your hands, crackling
			Effect.Name = "Arc beam";

			var beam = Beam();
			beam.Joint = Joint.LeftHand;
			beam.ToJoint = Joint.RightHand;
			beam.Color = Color.Parse( "#e8fbff" );
			beam.ColorEnd = Color.Parse( "#7fa8ff" );
			beam.Size = 2;
			beam.SizeEnd = 1.4;
			beam.Rhythm = Rhythm.Flicker;
			beam.RhythmAmount = 0.4;
			// Each point but the ends jumps about a little, most in the middle, so the band crackles
			beam.Particle = p =>
			{
				var middle = Math.Sin( p.Index / 15 * Math.PI );
				p.Offset = new Vector3( Math.Noise( t * 30 + p.Index * 7 ), Math.Noise( t * 30 + p.Index * 7 + 50 ), Math.Noise( t * 30 + p.Index * 7 + 100 ) ) * 1.5 * middle;
			};

			var glow = Light();
			glow.Joint = Joint.RightHand;
			glow.Color = Color.Parse( "#7fb8ff" );
			glow.Size = 40;
			glow.Amount = 0.8;
			""" );
		Add( list, "Rainbow halo", "A ring of lights over your head running round the rainbow.", """
			// Rainbow halo: a ring over your head running round the colour wheel
			Effect.Name = "Rainbow halo";
			Effect.Joint = Joint.Crown;

			var ring = Sprite();
			ring.ComesFrom = ComesFrom.Ring;
			ring.Facing = Facing.Flat;
			ring.Keep = 24;
			ring.Spread = 7;
			ring.Size = 1.4;
			ring.Rhythm = Rhythm.Rainbow;
			ring.RhythmSpeed = 0.6;
			""" );
		Add( list, "Confetti jump", "A burst of confetti in every colour each time you jump.", """
			// Confetti jump: confetti in every colour when you jump
			Effect.Name = "Confetti jump";

			var confetti = Sprite();
			confetti.Amount = 0;
			confetti.When = When.OnJump;
			confetti.Burst = 40;
			confetti.ComesFrom = ComesFrom.Cone;
			confetti.Facing = Facing.Up;
			confetti.Angle = 50;
			confetti.Speed = 120;
			confetti.Gravity = 200;
			confetti.Lifetime = 1.6;
			confetti.Solid = true;
			confetti.Size = 1.2;
			confetti.ColorMode = ColorMode.Mix;
			confetti.Palette = new[] { Color.Parse( "#ff4d6d" ), Color.Parse( "#ffd23f" ), Color.Parse( "#3bceac" ), Color.Parse( "#4d8dff" ), Color.Parse( "#c77dff" ) };
			""" );
		Add( list, "Sword slash", "A white crescent that sweeps along your swing each time you attack.", """
			// Sword slash: a crescent along your swing when you attack
			Effect.Name = "Sword slash";
			Effect.Joint = Joint.RightHand;

			var cut = Sprite();
			cut.Amount = 0;
			cut.When = When.OnShoot;
			cut.Burst = 1;
			cut.Picture = Picture.Slash;
			cut.SlashArc = 160;
			cut.SlashWidth = 0.25;
			cut.Align = Align.Swing;
			cut.Size = 28;
			cut.Speed = 0;
			cut.Lifetime = 0.3;
			cut.Sweep = 90;
			cut.Color = Color.White;
			""" );
		Add( list, "Hologram", "Your whole body drawn again as a flickering blue hologram.", """
			// Hologram: your body as a hologram
			Effect.Name = "Hologram";

			Body.Overlay = "hologram";
			Body.OverlayColor = Color.Parse( "#4fd8ff" );
			Body.OverlayAmount = 0.8;
			""" );
		Add( list, "Big smile", "A wide smile on your face, and a warmer one while you run.", """
			// Big smile: a smile, wider while you run
			Effect.Name = "Big smile";

			void OnUpdate( float dt )
			{
				Face.Set( "smile", sprinting ? 1 : 0.6 );
			}
			""" );
		Add( list, "Held charge", "Hold G to gather light in your hand; let go to release it.", """
			// Held charge: hold G to gather light, let go to release it
			Effect.Name = "Held charge";
			Effect.Joint = Joint.RightHand;

			var gather = Sprite();
			gather.ComesFrom = ComesFrom.Sphere;
			gather.Spread = 6;
			gather.Speed = -10;
			gather.Color = Color.Parse( "#ffe27a" );
			gather.Amount = 40;

			var release = Sprite();
			release.Amount = 0;
			release.ComesFrom = ComesFrom.Sphere;
			release.Speed = 160;
			release.Lifetime = 0.5;
			release.Color = Color.Parse( "#fff6c8" );

			void OnUpdate( float dt )
			{
				gather.Off = !Key.Held( "g" );
				gather.Size = 1 + Math.Min( Key.HeldFor( "g" ), 3 );
			}

			void OnKeyUp( string key )
			{
				if ( key == "g" ) release.Emit( 50 );
			}
			""" );
		Add( list, "Dusty steps", "A little dust kicked up by each step, none on water.", """
			// Dusty steps: dust at each footstep
			Effect.Name = "Dusty steps";
			Effect.Joint = Joint.Ground;

			var dust = Sprite();
			dust.Amount = 0;
			dust.Solid = true;
			dust.Picture = Picture.Soft;
			dust.Color = Color.Parse( "#a89a80" );
			dust.Size = 3;
			dust.SizeEnd = 6;
			dust.Speed = 12;
			dust.Lifetime = 0.8;

			void OnFootstep( Step s )
			{
				if ( !s.InWater ) dust.EmitAt( s.Place, 4 );
			}
			""" );
		Add( list, "Snowfall", "Snowflakes drifting down around you.", """
			// Snowfall: snowflakes drifting down around you
			Effect.Name = "Snowfall";
			Effect.Joint = Joint.Crown;

			var snow = Sprite();
			snow.Picture = Picture.Snowflake;
			snow.ComesFrom = ComesFrom.Box;
			snow.Spread = 30;
			snow.Speed = 2;
			snow.Gravity = 12;
			snow.Lifetime = 4;
			snow.Amount = 12;
			snow.Size = 2;
			snow.Color = Color.White;
			""" );
		Add( list, "Heart burst", "Hearts burst out of you on every kill.", """
			// Heart burst: hearts on every kill
			Effect.Name = "Heart burst";

			var hearts = Sprite();
			hearts.Amount = 0;
			hearts.When = When.OnKill;
			hearts.Burst = 16;
			hearts.Picture = Picture.Heart;
			hearts.ComesFrom = ComesFrom.Sphere;
			hearts.Speed = 50;
			hearts.Gravity = -20;
			hearts.Lifetime = 1.5;
			hearts.Size = 3;
			hearts.Color = Color.Parse( "#ff5a8a" );
			""" );
		Add( list, "Drizzle", "A little cloud of falling drops over your head.", """
			// Drizzle: drops falling from over your head
			Effect.Name = "Drizzle";
			Effect.Joint = Joint.Crown;
			Effect.Offset = new Vector3( 0, 0, 10 );

			var drops = Sprite();
			drops.Picture = Picture.Droplet;
			drops.ComesFrom = ComesFrom.Box;
			drops.Spread = 8;
			drops.Speed = 0;
			drops.Gravity = 200;
			drops.Lifetime = 0.6;
			drops.Amount = 30;
			drops.Size = 1;
			drops.Color = Color.Parse( "#8fc8ff" );
			""" );
		Add( list, "Jet boots", "Flames from your feet while you are in the air.", """
			// Jet boots: flames from your feet in the air
			Effect.Name = "Jet boots";

			var left = Sprite();
			left.Joint = Joint.LeftFoot;
			left.When = When.InAir;
			left.ComesFrom = ComesFrom.Cone;
			left.Facing = Facing.Down;
			left.Angle = 12;
			left.Speed = 90;
			left.Lifetime = 0.3;
			left.Amount = 60;
			left.Picture = Picture.Ember;
			left.Color = Color.Parse( "#ffd36b" );
			left.ColorEnd = Color.Parse( "#ff4a1a" );

			var right = Sprite();
			right.Joint = Joint.RightFoot;
			right.When = When.InAir;
			right.ComesFrom = ComesFrom.Cone;
			right.Facing = Facing.Down;
			right.Angle = 12;
			right.Speed = 90;
			right.Lifetime = 0.3;
			right.Amount = 60;
			right.Picture = Picture.Ember;
			right.Color = Color.Parse( "#ffd36b" );
			right.ColorEnd = Color.Parse( "#ff4a1a" );
			""" );
		Add( list, "Frozen idle", "Stand still for ten seconds and frost creeps over you; move and it melts.", """
			// Frozen idle: frost over you when you stand still
			Effect.Name = "Frozen idle";

			void OnIdle( float seconds )
			{
				Body.Overlay = "frozen";
			}

			void OnWake()
			{
				Body.Overlay = "";
			}
			""" );
		Add( list, "Disco glow", "A light that pulses to the beat and steps through the colours.", """
			// Disco glow: a light pulsing to the beat through the colours
			Effect.Name = "Disco glow";

			var glow = Light();
			glow.Size = 80;
			glow.Amount = 1.5;
			glow.Rhythm = Rhythm.Pulse;
			glow.RhythmSpeed = 2;
			glow.ColorMode = ColorMode.Cycle;
			glow.Palette = new[] { Color.Parse( "#ff3cac" ), Color.Parse( "#784ba0" ), Color.Parse( "#2b86c5" ), Color.Parse( "#3bceac" ) };
			""" );
		Add( list, "Tracer beam", "A bright beam along each shot, fading at once.", """
			// Tracer beam: a beam along each shot
			Effect.Name = "Tracer beam";
			Effect.Joint = Joint.Muzzle;

			var beam = Beam();
			beam.ComesFrom = ComesFrom.Shot;
			beam.When = When.OnShoot;
			beam.ShowFor = 0.12;
			beam.Color = Color.Parse( "#fff1a8" );
			beam.ColorEnd = Color.Parse( "#ff8a3a" );
			beam.Size = 0.8;
			beam.SizeEnd = 0.2;
			""" );
	}

	static void Add( List<PicassoEffectPreset> list, string name, string summary, string source )
	{
		list.Add( new PicassoEffectPreset { Name = name, Category = "Showpieces", Summary = summary, Source = source } );
	}
}
