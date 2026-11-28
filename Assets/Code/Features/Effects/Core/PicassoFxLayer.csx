/// <summary>
/// One layer of an effect, made by its script with <c>Sprite()</c>, <c>Light()</c>, <c>Trail()</c>, <c>Draw( shape )</c>,
/// <c>Beam()</c> or <c>Ghost()</c>, and its fields as the script set them (held to their ranges). Sizes and distances
/// are in inches, for the citizen; other bodies get them in proportion. A sprite layer's sprites (and a beam's points)
/// live in <see cref="Swarm"/>. Each frame <see cref="PicassoFxLook"/> works out how much it shows (<see cref="Shown"/>)
/// and what its rhythm does (the <c>Look*</c> fields) for whatever draws it.
/// Members are named apart from engine types (Colour, Turn, ...): a member named like a type hides it in Breen.
/// </summary>
public sealed class PicassoFxLayer
{
	public const int KindSprite = 0;
	public const int KindLight = 1;
	public const int KindTrail = 2;
	public const int KindDraw = 3;
	/// <summary>A beam: a line through its kept points, between two joints (<see cref="ToJointId"/>) or along its shape.</summary>
	public const int KindBeam = 4;
	/// <summary>Afterimages: copies of the body posed as it was, left behind and fading.</summary>
	public const int KindGhost = 5;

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
	public const int MaxBurst = 64;
	public const float MaxShowFor = 10f;
	public const float MaxSweep = 720f;
	public const float MaxAngle = 89f;
	public const int MaxPalette = 32;
	/// <summary>The most seconds between a ghost layer's copies (the fewest: <see cref="PicassoFxCaps.GhostsMadePerSecond"/>).</summary>
	public const float MostEvery = 2f;
	public const float MinSlashArc = 30f;
	public const float MaxSlashArc = 330f;
	public const float MinSlashWidth = 0.05f;
	public const float MaxSlashWidth = 0.6f;
	/// <summary>The points a beam keeps unless it says (Keep), the fewest it can.</summary>
	public const int BeamPoints = 16;
	public const int LeastBeamPoints = 2;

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
	/// <summary>Locked to its joint (<c>layer.Bolted</c>): placed and turned with the joint itself, its sprites kept in the joint's space.</summary>
	public bool Bolted { get; set; }
	public bool Solid { get; set; }
	public int Picture { get; set; }
	/// <summary>The shader it draws with (<see cref="PicassoFxShaders"/>: 0 Default, the engine's sprite), sprite and trail layers.</summary>
	public int ShaderId { get; set; }
	/// <summary>The shader's one knob, 0..1 (what it changes is each shader's: <see cref="PicassoFxShaders.AmountMeaning"/>).</summary>
	public float ShaderAmount { get; set; } = 0.5f;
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

	// ---- Rhythm, colours, alignment and when it shows (the selector's building blocks)

	/// <summary>How it changes over time without code (<c>layer.Rhythm</c>, <see cref="PicassoFxLibrary.RhythmSteady"/> …).</summary>
	public int RhythmId { get; set; }
	/// <summary>Beats a second (a rainbow's turns: one every four seconds at 1).</summary>
	public float RhythmSpeed { get; set; } = 1f;
	/// <summary>How much the rhythm changes it, 0 to 1.</summary>
	public float RhythmAmount { get; set; } = 1f;
	/// <summary>How its sprites (a beam's points) are coloured (<see cref="PicassoFxLibrary.ColorModeFixed"/> …).</summary>
	public int ColourMode { get; set; }
	/// <summary>The colours of <see cref="ColourMode"/>, the first <see cref="PaletteCount"/>; none for the clan tags' own.</summary>
	public float[] PaletteR { get; set; } = new float[MaxPalette];
	public float[] PaletteG { get; set; } = new float[MaxPalette];
	public float[] PaletteB { get; set; } = new float[MaxPalette];
	public int PaletteCount { get; set; }
	/// <summary>The skins' clan tag motions (Rain, Cycl, Cyln) and their frame, made the first time a colour mode needs them.</summary>
	public PicassoSkinAnimator Animator { get; set; }
	public PicassoSkinFrame ColourFrame { get; set; }
	/// <summary>Which way its sprites face (<see cref="PicassoFxLibrary.AlignCamera"/> …).</summary>
	public int AlignId { get; set; }
	/// <summary>When it shows (<see cref="PicassoFxWhen"/>), how many sprites its moment bursts, and for how long it shows after.</summary>
	public int WhenId { get; set; }
	public int Burst { get; set; }
	public float ShowFor { get; set; }
	/// <summary>Until when (the effect's <c>t</c>) a moment keeps it showing; -1 for not.</summary>
	public float ShowUntil { get; set; } = -1f;
	/// <summary>Shows only as much as its place moves: none standing still, fully at a run or a swing.</summary>
	public bool FadeWithSpeed { get; set; }
	/// <summary>How far each sprite turns over its life, degrees (a slash sweeping round).</summary>
	public float Sweep { get; set; }
	/// <summary>The joint a line or a beam runs to; -1 for across the way it faces.</summary>
	public int ToJointId { get; set; } = -1;
	/// <summary>How wide a cone opens, degrees from its middle.</summary>
	public float Angle { get; set; } = 30f;
	/// <summary>A ghost layer: seconds between copies, only while moving, how many out at once, and the held weapon copied too.</summary>
	public float Every { get; set; } = 0.1f;
	public bool OnlyWhenMoving { get; set; } = true;
	public int Copies { get; set; } = PicassoFxCaps.GhostCopiesPerEffect;
	public bool WithWeapon { get; set; }
	/// <summary>How far round a <c>Picture.Slash</c> reaches (degrees) and how thick it is (a share of its radius).</summary>
	public float SlashArc { get; set; } = 150f;
	public float SlashWidth { get; set; } = 0.25f;
	/// <summary>The shape its sprites look like (<c>layer.Picture = Shapes.Star5;</c>), with <see cref="PicassoFxLibrary.PictureOfShape"/>; null for none.</summary>
	public PicassoFxShape PictureShape { get; set; }

	// ---- This frame, worked out by PicassoFxLook before it is drawn

	/// <summary>How much it shows, 0 to 1: its When, its moment's time left, FadeWithSpeed.</summary>
	public float Shown { get; set; } = 1f;
	/// <summary>Its rhythm's brightness and size, times its own; its rainbow's turn round the wheel (-1: no rainbow); its turn round the joint (degrees) and wobble (inches).</summary>
	public float LookBright { get; set; } = 1f;
	public float LookSize { get; set; } = 1f;
	public float LookRainbow { get; set; } = -1f;
	public float LookTurn { get; set; }
	public Vector3 LookShift { get; set; }
	/// <summary>The effect's <c>t</c> the look was worked out for (colour modes run by it).</summary>
	public float LookTime { get; set; }
	/// <summary>Where it was placed last frame (for FadeWithSpeed and the swing's plane), once <see cref="Placed"/>.</summary>
	public Vector3 LastPlace { get; set; }
	public bool Placed { get; set; }
	/// <summary>How fast its place moved this frame, inches a second.</summary>
	public float PlaceSpeed { get; set; }
	/// <summary>The way its place moved this frame (1 long, or zero): the swing a Swing alignment lies along.</summary>
	public Vector3 PlaceWay { get; set; }

	public PicassoFxSwarm Swarm { get; set; } = new PicassoFxSwarm();

	/// <summary>Its settings from the effect-code additions (collision, curves, forces, models, sub-emitters).</summary>
	public PicassoFxLayerExtras Extras { get; set; } = new PicassoFxLayerExtras();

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
		else if ( kind == KindBeam )
		{
			Size = 1f;
			Keep = BeamPoints;
			ComesFrom = PicassoFxLibrary.ComesFromLine;
			Spread = 12f;
		}
		else if ( kind == KindGhost )
		{
			Lifetime = 0.5f;
			Colour = new Color( 0.6f, 0.85f, 1f, 1f );
		}
	}

	/// <summary>What this kind is called, for scripts and the editor.</summary>
	public string KindName => Kind == KindSprite ? "Sprite" : Kind == KindLight ? "Light" : Kind == KindTrail ? "Trail" : Kind == KindBeam ? "Beam" : Kind == KindGhost ? "Ghost" : "Draw";

	/// <summary>Whether its look comes from its swarm (sprites, a beam's points).</summary>
	public bool HasSwarm => Kind == KindSprite || Kind == KindBeam;

	// Setters holding each field to its range; NaN and infinities read as 0
	public void SetSize( float value ) => Size = Math.Clamp( Clean( value ), MinSize, Kind == KindLight ? MaxLightSize : Kind == KindBeam ? PicassoFxCaps.BeamMostWidth : MaxSize );
	public void SetSizeEnd( float value ) => SizeEnd = Math.Clamp( Clean( value ), MinSize, MaxSize );
	public void SetSpeed( float value ) => Speed = Math.Clamp( Clean( value ), 0f, MaxSpeed );
	public void SetGravity( float value ) => Gravity = Math.Clamp( Clean( value ), -MaxGravity, MaxGravity );
	public void SetLifetime( float value ) => Lifetime = Math.Clamp( Clean( value ), MinLifetime, Kind == KindGhost ? PicassoFxCaps.GhostMostSeconds : MaxLifetime );
	public void SetAmount( float value ) => Amount = Math.Clamp( Clean( value ), 0f, Kind == KindLight ? MaxBrightness : MaxAmount );
	public void SetSpread( float value ) => Spread = Math.Clamp( Clean( value ), 0f, MaxSpread );
	public void SetKeep( float value ) => Keep = Kind == KindBeam ? Math.Clamp( (int)Clean( value ), LeastBeamPoints, PicassoFxCaps.BeamMostSegments + 1 ) : Math.Clamp( (int)Clean( value ), 0, PicassoFxSwarm.Most );
	public void SetWidth( float value ) => Width = Math.Clamp( Clean( value ), MinWidth, MaxWidth );
	public void SetSpin( float value ) => Spin = Math.Clamp( Clean( value ), -MaxSpin, MaxSpin );
	public void SetShaderAmount( float value ) => ShaderAmount = Math.Clamp( Clean( value ), 0f, 1f );
	public void SetScale( float value ) => Scale = Math.Clamp( Clean( value ), 0.1f, MaxScale );
	public void SetRhythmSpeed( float value ) => RhythmSpeed = Math.Clamp( Clean( value ), PicassoFxCaps.LeastRhythmSpeed, PicassoFxCaps.MostRhythmSpeed );
	public void SetRhythmAmount( float value ) => RhythmAmount = Math.Clamp( Clean( value ), 0f, 1f );
	public void SetBurst( float value ) => Burst = Math.Clamp( (int)Clean( value ), 0, MaxBurst );
	public void SetShowFor( float value ) => ShowFor = Math.Clamp( Clean( value ), 0f, MaxShowFor );
	public void SetSweep( float value ) => Sweep = Math.Clamp( Clean( value ), -MaxSweep, MaxSweep );
	public void SetAngle( float value ) => Angle = Math.Clamp( Clean( value ), 0f, MaxAngle );
	public void SetEvery( float value ) => Every = Math.Clamp( Clean( value ), 1f / PicassoFxCaps.GhostsMadePerSecond, MostEvery );
	public void SetCopies( float value ) => Copies = Math.Clamp( (int)Clean( value ), 1, PicassoFxCaps.GhostCopiesPerEffect );
	public void SetSlashArc( float value ) => SlashArc = Math.Clamp( Clean( value ), MinSlashArc, MaxSlashArc );
	public void SetSlashWidth( float value ) => SlashWidth = Math.Clamp( Clean( value ), MinSlashWidth, MaxSlashWidth );

	/// <summary>Sets the palette from a script's list of colours (non-colours skipped, <see cref="MaxPalette"/> at most).</summary>
	public void SetPalette( PicassoFxList list )
	{
		var count = 0;
		for ( int i = 0; i < list.Count && count < MaxPalette; i++ )
		{
			if ( list.K[i] != PicassoFxOps.KindColour ) continue;
			PaletteR[count] = Math.Clamp( Clean( (float)list.X[i] ), 0f, 1f );
			PaletteG[count] = Math.Clamp( Clean( (float)list.Y[i] ), 0f, 1f );
			PaletteB[count] = Math.Clamp( Clean( (float)list.Z[i] ), 0f, 1f );
			count++;
		}

		PaletteCount = count;
	}

	public void SetOffset( Vector3 value ) => Offset = new Vector3(
		Math.Clamp( Clean( value.x ), -MaxOffset, MaxOffset ), Math.Clamp( Clean( value.y ), -MaxOffset, MaxOffset ), Math.Clamp( Clean( value.z ), -MaxOffset, MaxOffset ) );

	public void SetTurn( Vector3 value ) => Turn = new Vector3( Clean( value.x ) % 360f, Clean( value.y ) % 360f, Clean( value.z ) % 360f );

	public static Color CleanColour( Color c ) => new Color( Math.Clamp( Clean( c.r ), 0f, 1f ), Math.Clamp( Clean( c.g ), 0f, 1f ), Math.Clamp( Clean( c.b ), 0f, 1f ), Math.Clamp( Clean( c.a ), 0f, 1f ) );

	static float Clean( float value ) => float.IsFinite( value ) ? value : 0f;
}
