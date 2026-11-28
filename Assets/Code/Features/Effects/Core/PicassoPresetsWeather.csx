/// <summary>Preset effects of personal weather: clouds that snow or rain on you, falling leaves and a rainbow.</summary>
public static class PicassoPresetsWeather
{
	public static void AddTo( List<PicassoEffectPreset> list )
	{
		list.Add( new PicassoEffectPreset
		{
			Name = "Snow cloud",
			Category = "Weather",
			Summary = "A little white cloud over the head, snowing gently on you wherever you go.",
			Source = """
			// Snow cloud: a little white cloud over the head, snowing gently on you wherever you go
			Effect.Name = "Snow cloud";
			Effect.Joint = Joint.Crown;
			Effect.Offset = new Vector3( 0, 0, 10 );

			// Change these
			var cloudColor = Color.Parse( "#f4f6fa" );
			var snowfall = 18; // flakes a second

			// Puffs of solid cloud, moving with the head
			var cloud = Sprite();
			cloud.Shader = Shader.Soft;
			cloud.ComesFrom = ComesFrom.Sphere;
			cloud.Picture = Picture.Soft;
			cloud.Solid = true;
			cloud.Spread = 7;
			cloud.Color = cloudColor;
			cloud.ColorEnd = Color.Parse( "#d8dde6" );
			cloud.Size = 8;
			cloud.SizeEnd = 10;
			cloud.Speed = 1;
			cloud.Lifetime = 2;
			cloud.Amount = 8;
			cloud.Follow = true;

			// Flakes falling slowly out of it; Follow keeps them over you while you walk
			var snow = Sprite();
			snow.ComesFrom = ComesFrom.Sphere;
			snow.Offset = new Vector3( 0, 0, -2 );
			snow.Picture = Picture.Soft;
			snow.Solid = true;
			snow.Spread = 8;
			snow.Color = Color.White;
			snow.Size = 1;
			snow.SizeEnd = 0.7;
			snow.Speed = 3;
			snow.Gravity = 25;
			snow.Lifetime = 2;
			snow.Amount = snowfall;
			snow.Follow = true;
			"""
		} );

		list.Add( new PicassoEffectPreset
		{
			Name = "Rain cloud",
			Category = "Weather",
			Summary = "A grey cloud over the head pouring rain on you, the drops splashing round your feet.",
			Source = """
			// Rain cloud: a grey cloud over the head pouring rain on you, the drops splashing round your feet
			Effect.Name = "Rain cloud";
			Effect.Joint = Joint.Crown;
			Effect.Offset = new Vector3( 0, 0, 10 );

			// Change these
			var cloudColor = Color.Parse( "#5a6270" );
			var rainColor = Color.Parse( "#9fc6ff" );
			var rainfall = 40; // drops a second

			var cloud = Sprite();
			cloud.Shader = Shader.LitSmoke;
			cloud.ComesFrom = ComesFrom.Sphere;
			cloud.Picture = Picture.Soft;
			cloud.Solid = true;
			cloud.Spread = 7;
			cloud.Color = cloudColor;
			cloud.ColorEnd = Color.Parse( "#3a404a" );
			cloud.Size = 8;
			cloud.SizeEnd = 10;
			cloud.Speed = 1;
			cloud.Lifetime = 2;
			cloud.Amount = 8;
			cloud.Follow = true;

			// Drops falling fast: big gravity and a short life
			var rain = Sprite();
			rain.ComesFrom = ComesFrom.Sphere;
			rain.Offset = new Vector3( 0, 0, -3 );
			rain.Spread = 7;
			rain.Color = rainColor;
			rain.Size = 0.7;
			rain.Speed = 0;
			rain.Gravity = 260;
			rain.Lifetime = 0.5;
			rain.Amount = rainfall;
			rain.Follow = true;

			// Splashes: tiny drops jumping up off a ring round the feet. A layer can sit on its own joint; Effect.Offset
			// still adds to every layer, so this one takes it back off
			var splash = Sprite();
			splash.Joint = Joint.Ground;
			splash.Offset = new Vector3( 0, 0, -10 );
			splash.ComesFrom = ComesFrom.Ring;
			splash.Facing = Facing.Flat;
			splash.Spread = 8;
			splash.Color = rainColor;
			splash.Size = 0.5;
			splash.Speed = 12;
			splash.Gravity = 80;
			splash.Lifetime = 0.25;
			splash.Amount = rainfall / 3;
			"""
		} );

		list.Add( new PicassoEffectPreset
		{
			Name = "Autumn leaves",
			Category = "Weather",
			Summary = "Orange and brown leaves drifting down round you from above, rocking side to side as they fall.",
			Source = """
			// Autumn leaves: orange and brown leaves drifting down round you from above, rocking side to side as they fall
			Effect.Name = "Autumn leaves";
			Effect.Joint = Joint.Crown;
			Effect.Offset = new Vector3( 0, 0, 14 );

			// Change these
			var leafColor = Color.Parse( "#e8761a" );
			var oldColor = Color.Parse( "#7a3a12" );
			var leaves = 6; // leaves a second

			var fall = Sprite();
			fall.ComesFrom = ComesFrom.Sphere;
			fall.Picture = Picture.Soft;
			fall.Solid = true;
			fall.Spread = 24;
			fall.Color = leafColor;
			fall.ColorEnd = oldColor;
			fall.Size = 1.6;
			fall.Speed = 2;
			fall.Gravity = 14;
			fall.Lifetime = 3;
			fall.Amount = leaves;

			// A falling leaf rocks: a slow swing sideways, each on its own beat (Seed)
			fall.Particle = p =>
			{
				p.Offset = new Vector3( Math.Sin( p.Age * 2.5 + p.Seed * 6 ) * 5, 0, 0 );
			};
			"""
		} );

		list.Add( new PicassoEffectPreset
		{
			Name = "Rainbow arc",
			Category = "Weather",
			Summary = "Stand still and a rainbow slowly arcs over you band by band, with puffs of cloud at its feet; run and it fades.",
			Source = """
			// Rainbow arc: stand still and a rainbow slowly arcs over you, clouds at its feet; run and it fades
			Effect.Name = "Rainbow arc";
			Effect.Joint = Joint.Chest;
			Effect.Offset = new Vector3( -5, 0, 0 );

			// Change these
			var bands = new[] { Color.Parse( "#ff3030" ), Color.Parse( "#ff9a20" ), Color.Parse( "#ffe830" ), Color.Parse( "#40d040" ), Color.Parse( "#3a7aff" ), Color.Parse( "#9040ff" ) };
			var size = 22; // inches from the middle to the outer band
			var grow = 0.4; // how fast it arcs over, whole arcs a second

			// One shape and one Draw layer a band, each its own colour
			var shapes = new[] { Shape(), Shape(), Shape(), Shape(), Shape(), Shape() };
			var drawn = new[] { Draw( shapes[0] ), Draw( shapes[1] ), Draw( shapes[2] ), Draw( shapes[3] ), Draw( shapes[4] ), Draw( shapes[5] ) };
			for ( var k = 0; k < bands.Count; k++ )
			{
				drawn[k].Scale = size;
				drawn[k].Width = 1;
				drawn[k].Color = bands[k];
			}

			// Puffs of cloud where it touches down, kept two by two at each end
			var clouds = Sprite();
			clouds.Shader = Shader.Soft;
			clouds.Picture = Picture.Soft;
			clouds.Solid = true;
			clouds.Keep = 6;
			clouds.Size = 6;
			clouds.Lifetime = 3;
			clouds.Color = Color.White;
			clouds.Particle = p =>
			{
				var side = p.Index % 2 == 0 ? -1 : 1;
				p.Offset = new Vector3( side * (size - 2 + p.Index), p.Index * 0.6 - 2, 0 );
			};

			// How much of the arc shows, 0 to 1, and how much was drawn last
			var shown = 0;
			var drawnAt = -1;

			void OnUpdate( float dt )
			{
				shown = Math.Clamp( shown + (moving ? -dt * 2 : dt * grow), 0, 1 );
				clouds.Off = shown < 0.95;
				// Redraw the bands only when the arc has grown or shrunk
				if ( Math.Abs( shown - drawnAt ) < 0.01 ) return;
				drawnAt = shown;
				for ( var k = 0; k < 6; k++ )
				{
					shapes[k].Clear();
					drawn[k].Off = shown <= 0;
					// Each band grows from the left foot of the arc over the top (180 to 0 degrees)
					if ( shown > 0 ) shapes[k].Arc( 1 - k * 0.055, 180, 180 - shown * 180, 24 );
				}
			}
			"""
		} );
	}
}
