/// <summary>Preset effects for hits: sparks where your shots land, a flash on the part of you that is hit, a crown for a kill (OnShoot, OnHurt, OnKill).</summary>
public static class PicassoPresetsHits
{
	public static void AddTo( List<PicassoEffectPreset> list )
	{
		list.Add( new PicassoEffectPreset
		{
			Name = "Impact sparks",
			Category = "Hits",
			Summary = "Sparks thrown off whatever your shot or swing hits, falling away, and a puff of smoke.",
			Source = """
			// Impact sparks: sparks thrown off whatever your shot or swing hits, falling away, and a puff of smoke
			Effect.Name = "Impact sparks";

			// Change these
			var sparkCount = 24;

			// Sparks where the shot hit, flying out and falling away
			var sparks = Sprite();
			sparks.Shader = Shader.Sparks;
			sparks.ComesFrom = ComesFrom.Sphere;
			sparks.Spread = 1;
			sparks.Picture = Picture.Ember;
			sparks.Color = Color.Parse( "#fff4c8" );
			sparks.ColorEnd = Color.Parse( "#ff9a3a" );
			sparks.Size = 1.8;
			sparks.SizeEnd = 0.4;
			sparks.Speed = 140;
			sparks.Gravity = 320;
			sparks.Lifetime = 0.45;
			sparks.Amount = 0;

			// A little solid smoke there too, drifting up
			var smoke = Sprite();
			smoke.Shader = Shader.Soft;
			smoke.ComesFrom = ComesFrom.Sphere;
			smoke.Spread = 2;
			smoke.Picture = Picture.Soft;
			smoke.Solid = true;
			smoke.Color = Color.Parse( "#8a8a8a" );
			smoke.ColorEnd = Color.Parse( "#4a4a4a" );
			smoke.Size = 3;
			smoke.SizeEnd = 7;
			smoke.Speed = 8;
			smoke.Gravity = -10;
			smoke.Lifetime = 0.6;
			smoke.Amount = 0;

			void OnShoot( Shot shot )
			{
				if ( !shot.Hit ) return;
				sparks.EmitAt( shot.To, sparkCount );
				smoke.EmitAt( shot.To, 3 );
			}
			"""
		} );

		list.Add( new PicassoEffectPreset
		{
			Name = "Hit flash",
			Category = "Hits",
			Summary = "When you are hit, that part of you flashes red for a blink and a ring of red light bursts from it.",
			Source = """
			// Hit flash: when you are hit, that part of you flashes red for a blink and a ring of red light bursts from it
			Effect.Name = "Hit flash";

			// Change these
			var flash = Color.Parse( "#ff3030" );
			var blink = 0.2; // seconds the part stays red

			// A ring of light thrown out of the part that was hit
			var burst = Sprite();
			burst.ComesFrom = ComesFrom.Ring;
			burst.Spread = 3;
			burst.Facing = Facing.Camera;
			burst.Color = flash;
			burst.ColorEnd = Color.Parse( "#ff9a9a" );
			burst.Size = 2;
			burst.SizeEnd = 0.5;
			burst.Speed = 60;
			burst.Lifetime = 0.3;
			burst.Amount = 0;

			void OnHurt( string part, float damage )
			{
				Skin.Part( part ).Color = flash;
				Skin.Revert( blink );
				burst.Joint = Joint.Of( part );
				burst.Emit( Math.Clamp( damage, 8, 32 ) );
			}
			"""
		} );

		list.Add( new PicassoEffectPreset
		{
			Name = "Kill crown",
			Category = "Hits",
			Summary = "A golden crown appears over your head for three seconds after each kill, turning slowly and shedding glitter.",
			Source = """
			// Kill crown: a golden crown appears over your head for three seconds after each kill, turning slowly
			Effect.Name = "Kill crown";
			Effect.Joint = Joint.Crown;
			Effect.Hidden = true;

			// The crown: a band with five points, lying flat over the head
			var crown = Shape();
			crown.Circle( 1, 32 );
			for ( var i = 0; i < 5; i++ )
			{
				var a = i * 72;
				crown.Add( Shapes.Triangle, Math.Cos( a * Math.PI / 180 ) * 1.1, Math.Sin( a * Math.PI / 180 ) * 1.1, 0.35, a - 90 );
			}

			var drawn = Draw( crown );
			drawn.Facing = Facing.Flat;
			drawn.Scale = 4;
			drawn.Width = 0.5;
			drawn.Color = Color.Parse( "#ffd84a" );
			drawn.Spin = 40;
			// The crown is locked to the head; the glitter falls away on its own
			drawn.Bolted = true;

			// Glitter falling off it while it shows
			var glitter = Sprite();
			glitter.Shader = Shader.Glitter;
			glitter.ComesFrom = ComesFrom.Ring;
			glitter.Spread = 4;
			glitter.Color = Color.Parse( "#fff2a0" );
			glitter.Size = 0.8;
			glitter.Gravity = 40;
			glitter.Speed = 4;
			glitter.Lifetime = 0.8;
			glitter.Amount = 20;

			void OnKill()
			{
				Effect.Show( 3 );
			}
			"""
		} );
	}
}
