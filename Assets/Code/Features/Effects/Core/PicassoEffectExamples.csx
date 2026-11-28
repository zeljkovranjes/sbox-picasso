/// <summary>The effects a new library starts with: each shows part of the language and the shape API, to change or copy from.</summary>
public sealed class PicassoEffectExamples
{
	public List<string> Names { get; set; } = new List<string> { "Halo", "Ember hands", "Wings", "Magic circle", "Heart orbit" };

	public List<string> Sources { get; set; } = new List<string>
	{
		"""
		// A gold ring floating over the head, with sparkles kept round it
		Effect.Name = "Halo";
		Effect.Joint = Joint.Crown;
		Effect.Bolted = true;

		var ring = Shape();
		ring.Circle( 1, 40 );

		var halo = Draw( ring );
		halo.Facing = Facing.Flat;
		halo.Scale = 5;
		halo.Width = 0.6;
		halo.Color = Color.Parse( "#ffd84a" );

		var sparkles = Sprite();
		sparkles.Formation = ring;
		sparkles.Spread = 5;
		sparkles.Facing = Facing.Flat;
		sparkles.Keep = 12;
		sparkles.Size = 1.2;
		sparkles.Color = Color.Parse( "#fff2b0" );

		// Each sprite twinkles on its own
		sparkles.Particle = p =>
		{
			p.Alpha = 0.5 + 0.5 * Math.Sin( t * 4 + p.Index );
		};

		void OnUpdate( float dt )
		{
			halo.Spin = 20;
			sparkles.Spin = 40;
		}
		""",
		"""
		// Embers rising from both hands, and a warm light in each
		Effect.Name = "Ember hands";

		void Embers( var joint )
		{
			var e = Sprite();
			e.Joint = joint;
			e.ComesFrom = ComesFrom.Sphere;
			e.Picture = Picture.Ember;
			e.Spread = 1.5;
			e.Speed = 4;
			e.Gravity = -30;
			e.Amount = 25;
			e.Size = 1.4;
			e.SizeEnd = 0.3;
			e.Color = Color.Parse( "#ffb04a" );
			e.ColorEnd = Color.Parse( "#ff3d00" );

			var glow = Light();
			glow.Joint = joint;
			glow.Color = Color.Parse( "#ff7a1f" );
			glow.Size = 50;
		}

		Embers( Joint.LeftHand );
		Embers( Joint.RightHand );
		""",
		"""
		// Wings on the back: one side drawn and filled, mirrored for the other
		Effect.Name = "Wings";
		Effect.Joint = Joint.Chest;
		Effect.Offset = new Vector3( -6, 0, 2 );

		var wing = Shape();
		var feathers = 6;
		wing.Point( 0.1, 0.2 );
		for ( var k = 0; k <= feathers; k++ )
		{
			var a = k / feathers * Math.PI * 0.75;
			var r = 1 - 0.08 * (k % 2);
			wing.Point( 0.1 + Math.Cos( a - 0.3 ) * r, 0.2 + Math.Sin( a - 0.3 ) * r * 0.8 );
		}

		wing.EndFill();
		wing.Mirror();

		var wings = Draw( wing );
		wings.Facing = Facing.Back;
		wings.Scale = 16;
		wings.Width = 0.3;
		wings.Color = new Color( 1, 1, 1, 0.8 );

		void OnUpdate( float dt )
		{
			// A slow beat, faster when moving
			var beat = moving ? 6 : 2;
			wings.Rotation = new Vector3( 0, 0, Math.Sin( t * beat ) * 6 );
		}
		""",
		"""
		// A magic circle under the feet: a ring, a seven-pointed star and runes kept round it
		Effect.Name = "Magic circle";
		Effect.Joint = Joint.Ground;
		Effect.Offset = new Vector3( 0, 0, 0.5 );

		var circle = Shape();
		circle.Circle( 1, 64 );
		circle.Circle( 0.86, 64 );
		circle.Add( Shapes.Star( 7, 0.45 ), 0, 0, 0.84, 0 );

		var lines = Draw( circle );
		lines.Facing = Facing.Flat;
		lines.Scale = 26;
		lines.Width = 0.35;
		lines.Color = Color.Parse( "#7ad8ff" );

		var runes = Sprite();
		runes.Formation = Shapes.Circle;
		runes.Facing = Facing.Flat;
		runes.Spread = 24;
		runes.Keep = 16;
		runes.Size = 2;
		runes.Color = Color.Parse( "#7ad8ff" );

		var glow = Light();
		glow.Offset = new Vector3( 0, 0, 4 );
		glow.Color = Color.Parse( "#7ad8ff" );
		glow.Size = 80;
		glow.Amount = 0.6;

		void OnUpdate( float dt )
		{
			lines.Spin = 15;
			runes.Spin = -25;
			lines.Off = !grounded;
		}
		""",
		"""
		// Hearts circling the waist, stamped round a ring with Add; a burst of sprites when you land
		Effect.Name = "Heart orbit";
		Effect.Joint = Joint.Hips;

		var ring = Shape();
		var count = 6;
		for ( var k = 0; k < count; k++ )
		{
			var a = k / count * Math.PI * 2;
			ring.Add( Shapes.Heart, Math.Cos( a ), Math.Sin( a ), 0.22, 0 );
		}

		var hearts = Draw( ring );
		hearts.Facing = Facing.Flat;
		hearts.Scale = 16;
		hearts.Width = 0.3;
		hearts.Color = Color.Parse( "#ff5c8a" );

		var pop = Sprite();
		pop.ComesFrom = ComesFrom.Ring;
		pop.Facing = Facing.Flat;
		pop.Spread = 14;
		pop.Speed = 30;
		pop.Amount = 0;
		pop.Color = Color.Parse( "#ff9ab8" );

		void OnUpdate( float dt )
		{
			hearts.Spin = 45;
		}

		void OnLand( float fallSpeed )
		{
			pop.Emit( Math.Min( fallSpeed / 10, 40 ) );
		}
		""",
	};
}
