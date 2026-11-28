/// <summary>Preset effects for Sandbox play: a Tesla arc between the hands, a glow on the physgun while it holds something, and weather that follows the season on your own calendar.</summary>
public static class PicassoPresetsSandbox
{
	public static void AddTo( List<PicassoEffectPreset> list )
	{
		list.Add( new PicassoEffectPreset
		{
			Name = "Tesla arc",
			Category = "Sandbox",
			Summary = "Crackling blue lightning jumps between your hands and forks as it goes, with sparks spitting from each palm.",
			Source = """
			// Tesla arc: lightning between your hands, taking a new shape many times a second, with sparks at each palm
			Effect.Name = "Tesla arc";

			// Change these
			var colour = Color.Parse( "#8fd0ff" );
			var forks = 3;

			var arc = Lightning( Joint.LeftHand, Joint.RightHand, forks );
			arc.Width = 1.2;
			arc.Jitter = 5;
			arc.Segments = 16;
			arc.Every = 0.06;
			arc.Color = colour;

			var left = Sprite();
			left.Joint = Joint.LeftHand;
			var right = Sprite();
			right.Joint = Joint.RightHand;
			foreach ( var sparks in new[] { left, right } )
			{
				sparks.Amount = 25;
				sparks.Speed = 40;
				sparks.Gravity = 120;
				sparks.Lifetime = 0.3;
				sparks.Size = 0.6;
				sparks.SizeEnd = 0.1;
				sparks.Color = colour;
			}
			"""
		} );

		list.Add( new PicassoEffectPreset
		{
			Name = "Physgun grip glow",
			Category = "Sandbox",
			Summary = "While your physgun holds something, its muzzle glows, motes swirl where the beam ends (bigger for bigger things), and it flashes as you grab and let go.",
			Source = """
			// Physgun grip glow: a glow on the muzzle and motes at the beam's end while the physgun holds something
			Effect.Name = "Physgun grip glow";

			// Change these
			var tint = Color.Parse( "#7ae0ff" );

			var grip = Sprite();
			grip.Joint = Joint.Muzzle;
			grip.Amount = 0;
			grip.Speed = 6;
			grip.Lifetime = 0.4;
			grip.Size = 2.5;
			grip.SizeEnd = 0.5;
			grip.Color = tint;

			var motes = Sprite();
			motes.Amount = 0;
			motes.Speed = 20;
			motes.Lifetime = 0.5;
			motes.SizeEnd = 0.2;
			motes.Color = tint;

			var snap = Sprite();
			snap.Joint = Joint.Muzzle;
			snap.Amount = 0;
			snap.Speed = 80;
			snap.Lifetime = 0.25;
			snap.Size = 1;
			snap.SizeEnd = 0;
			snap.Color = Color.White;

			void OnUpdate( float dt )
			{
				grip.Amount = Weapon.Grabbing ? 60 : 0;
				if ( !Weapon.Grabbing ) return;
				motes.Size = 1 + Math.Min( Weapon.GrabbedSize, 60 ) * 0.05;
				motes.EmitAt( Weapon.BeamEnd, 2 );
			}

			void OnGrab()
			{
				snap.Emit( 24 );
			}

			void OnDrop()
			{
				snap.Emit( 10 );
			}
			"""
		} );

		list.Add( new PicassoEffectPreset
		{
			Name = "Summer and winter",
			Category = "Sandbox",
			Summary = "Snow drifts round you from December to February, warm sun motes from June to August, and falling leaves the rest of the year, by your own calendar.",
			Source = """
			// Summer and winter: the season on your own calendar picks the weather round you (every player sees it by their own date)
			Effect.Name = "Summer and winter";
			Effect.Joint = Joint.Crown;

			var month = Date.Month;
			var winter = month == 12 || month <= 2;
			var summer = month >= 6 && month <= 8;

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
			snow.Off = !winter;

			var sun = Sprite();
			sun.ComesFrom = ComesFrom.Sphere;
			sun.Spread = 28;
			sun.Speed = 3;
			sun.Gravity = -4;
			sun.Lifetime = 3;
			sun.Amount = 10;
			sun.Size = 1.2;
			sun.Color = Color.Parse( "#ffd36a" );
			sun.Off = !summer;

			var leaves = Sprite();
			leaves.ComesFrom = ComesFrom.Box;
			leaves.Spread = 30;
			leaves.Speed = 4;
			leaves.Gravity = 20;
			leaves.Lifetime = 3;
			leaves.Amount = 8;
			leaves.Size = 1.6;
			leaves.Spin = 90;
			leaves.Color = Color.Parse( "#d9822b" );
			leaves.Off = winter || summer;
			"""
		} );
	}
}
