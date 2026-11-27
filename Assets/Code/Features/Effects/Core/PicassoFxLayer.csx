/// <summary>
/// One layer of an effect, made by its script with <c>Sprite()</c>, <c>Light()</c>, <c>Trail()</c> or
/// <c>Draw( shape )</c>, and its fields as the script set them (held to their ranges). Sizes and distances are in
/// inches, for the citizen; other bodies get them in proportion. A sprite layer's sprites live in <see cref="Swarm"/>.
/// Members are named apart from engine types (Colour, Turn, ...): a member named like a type hides it in Breen.
/// </summary>
public sealed class PicassoFxLayer
{
	public const int KindSprite = 0;
	public const int KindLight = 1;
	public const int KindTrail = 2;
	public const int KindDraw = 3;

	public const float MaxSpread = 48f;
	public const float MaxOffset = 24f;
	public const float MinSize = 0.1f;
	public const float MaxSize = 48f;
	public const float MaxLightSize = 400f;
	public const float MaxSpeed = 200f;
	public const float MaxGravity = 400f;
	public const float MinLifetime = 0.1f;
	public const float MaxLifetime = 5f;
	public const float MaxAmount = 100f;
	public const float MaxBrightness = 4f;
	public const float MaxWidth = 8f;
	public const float MinWidth = 0.05f;
	public const float MaxScale = 48f;
	public const float MaxSpin = 720f;

	public int Kind { get; set; }
	public bool Off { get; set; }
	/// <summary>The joint it comes from (<see cref="PicassoFxJoints"/>); -1 for the effect's own.</summary>
	public int JointId { get; set; } = -1;
	/// <summary>Where it sits from its joint: forward, left, up (the body's directions).</summary>
	public Vector3 Offset { get; set; }
	public Color Colour { get; set; } = new Color( 1f, 1f, 1f, 1f );
	public Color ColourEnd { get; set; } = new Color( 1f, 1f, 1f, 1f );
	public bool HasColourEnd { get; set; }
	public float Size { get; set; } = 2f;
	public float SizeEnd { get; set; } = -1f;
	public float Speed { get; set; } = 10f;
	public float Gravity { get; set; }
	public float Lifetime { get; set; } = 1f;
	public float Amount { get; set; } = 20f;
	public float Spread { get; set; } = 4f;
	public int ComesFrom { get; set; }
	public PicassoFxShape Formation { get; set; }
	public bool Fill { get; set; }
	public int Keep { get; set; }
	public bool Follow { get; set; }
	public bool Solid { get; set; }
	public int Picture { get; set; }
	/// <summary>The script function run for each sprite each frame; -1 for none.</summary>
	public int ParticleFunction { get; set; } = -1;
	public PicassoFxShape Shape { get; set; }
	public float Width { get; set; } = 0.4f;
	/// <summary>A drawn shape's turn: pitch, yaw, roll in degrees, on top of its facing.</summary>
	public Vector3 Turn { get; set; }
	/// <summary>How fast a drawn shape (or a ring or formation of sprites) turns in its plane, degrees a second.</summary>
	public float Spin { get; set; }
	public int Facing { get; set; }
	/// <summary>How many inches one shape unit is, for a drawn shape.</summary>
	public float Scale { get; set; } = 8f;

	public PicassoFxSwarm Swarm { get; set; } = new PicassoFxSwarm();

	public PicassoFxLayer( int kind )
	{
		Kind = kind;
		if ( kind == KindLight )
		{
			Size = 60f;
			Amount = 1f;
		}
		else if ( kind == KindTrail )
		{
			Size = 2f;
			Lifetime = 0.6f;
		}
	}

	/// <summary>What this kind is called, for scripts and the editor.</summary>
	public string KindName => Kind == KindSprite ? "Sprite" : Kind == KindLight ? "Light" : Kind == KindTrail ? "Trail" : "Draw";

	// Setters holding each field to its range; NaN reads as 0
	public void SetSize( float value ) => Size = Math.Clamp( Clean( value ), MinSize, Kind == KindLight ? MaxLightSize : MaxSize );
	public void SetSizeEnd( float value ) => SizeEnd = Math.Clamp( Clean( value ), MinSize, MaxSize );
	public void SetSpeed( float value ) => Speed = Math.Clamp( Clean( value ), 0f, MaxSpeed );
	public void SetGravity( float value ) => Gravity = Math.Clamp( Clean( value ), -MaxGravity, MaxGravity );
	public void SetLifetime( float value ) => Lifetime = Math.Clamp( Clean( value ), MinLifetime, MaxLifetime );
	public void SetAmount( float value ) => Amount = Math.Clamp( Clean( value ), 0f, Kind == KindLight ? MaxBrightness : MaxAmount );
	public void SetSpread( float value ) => Spread = Math.Clamp( Clean( value ), 0f, MaxSpread );
	public void SetKeep( float value ) => Keep = Math.Clamp( (int)Clean( value ), 0, PicassoFxSwarm.Most );
	public void SetWidth( float value ) => Width = Math.Clamp( Clean( value ), MinWidth, MaxWidth );
	public void SetSpin( float value ) => Spin = Math.Clamp( Clean( value ), -MaxSpin, MaxSpin );
	public void SetScale( float value ) => Scale = Math.Clamp( Clean( value ), 0.1f, MaxScale );

	public void SetOffset( Vector3 value ) => Offset = new Vector3(
		Math.Clamp( Clean( value.x ), -MaxOffset, MaxOffset ), Math.Clamp( Clean( value.y ), -MaxOffset, MaxOffset ), Math.Clamp( Clean( value.z ), -MaxOffset, MaxOffset ) );

	public void SetTurn( Vector3 value ) => Turn = new Vector3( Clean( value.x ) % 360f, Clean( value.y ) % 360f, Clean( value.z ) % 360f );

	public static Color CleanColour( Color c ) => new Color( Math.Clamp( Clean( c.r ), 0f, 1f ), Math.Clamp( Clean( c.g ), 0f, 1f ), Math.Clamp( Clean( c.b ), 0f, 1f ), Math.Clamp( Clean( c.a ), 0f, 1f ) );

	static float Clean( float value ) => value != value ? 0f : value;
}
