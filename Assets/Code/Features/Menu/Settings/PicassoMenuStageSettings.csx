/// <summary>
/// The studio's stage (<see cref="PicassoMenuStage"/>): the floor under your character and the backdrop round him,
/// drawn by Picasso's studio shaders (Assets/shaders/picasso). Colours are linear; the backdrop's centre, the pool and
/// the horizon are tinted by the mood's light. Lengths are inches at a 72" character's scale. Read live.
/// </summary>
public sealed class PicassoMenuStageSettings
{
	/// <summary>The floor's colour in the dark theme: a warm near-black.</summary>
	[Property] public Color FloorDark { get; set; } = new Color( 0.016f, 0.015f, 0.014f );

	/// <summary>The floor's colour in the light theme: a mid warm grey that the lights lift to a soft near white without clipping.</summary>
	[Property] public Color FloorLight { get; set; } = new Color( 0.3f, 0.295f, 0.29f );

	/// <summary>
	/// How glossy the floor is round your character (0 a mirror, 1 matte): a satin sheen. Glossier floors catch the
	/// key and rim as hard glints in front of your character.
	/// </summary>
	[Property, Range( 0f, 1f )] public float FloorRoughness { get; set; } = 0.85f;

	/// <summary>How far from your character the floor still reflects, in inches; matte beyond.</summary>
	[Property, Range( 20f, 600f )] public float ReflectReach { get; set; } = 150f;

	/// <summary>The grid lines' glow in the dark theme (linear grey).</summary>
	[Property, Range( 0f, 0.5f )] public float GridGlowDark { get; set; } = 0.12f;

	/// <summary>How much the grid lines darken the floor in the light theme (0 none, 1 black).</summary>
	[Property, Range( 0f, 1f )] public float GridInkLight { get; set; } = 0.45f;

	/// <summary>The grid's spacing, in inches.</summary>
	[Property, Range( 1f, 64f )] public float GridStep { get; set; } = 8f;

	/// <summary>Every how many lines a stronger one falls.</summary>
	[Property, Range( 1f, 16f )] public float GridMajorEvery { get; set; } = 8f;

	/// <summary>How far from your character the grid reaches before it has faded, in inches.</summary>
	[Property, Range( 10f, 600f )] public float GridReach { get; set; } = 150f;

	/// <summary>The pool of light round your character's feet: its glow in the dark theme (linear, times the key's colour).</summary>
	[Property, Range( 0f, 0.5f )] public float PoolDark { get; set; } = 0.06f;

	/// <summary>The pool's glow in the light theme.</summary>
	[Property, Range( 0f, 0.5f )] public float PoolLight { get; set; } = 0.3f;

	/// <summary>The pool's radius, in inches.</summary>
	[Property, Range( 5f, 200f )] public float PoolRadius { get; set; } = 32f;

	/// <summary>Where the haze starts, in inches from the camera.</summary>
	[Property, Range( 0f, 2000f )] public float HazeStart { get; set; } = 140f;

	/// <summary>How quickly the haze thickens past its start: the distance over which it reaches about two thirds, in inches.</summary>
	[Property, Range( 10f, 4000f )] public float HazeDistance { get; set; } = 380f;

	/// <summary>The backdrop round your character in the dark theme (linear, times the key's colour).</summary>
	[Property, Range( 0f, 1f )] public float BackdropDark { get; set; } = 0.04f;

	/// <summary>The backdrop's edges in the dark theme: a near-black with a little blue.</summary>
	[Property] public Color BackdropEdgeDark { get; set; } = new Color( 0.0035f, 0.0038f, 0.0048f );

	/// <summary>The backdrop round your character in the light theme (times a whisper of the key's colour).</summary>
	[Property] public Color BackdropLight { get; set; } = new Color( 1f, 1f, 1f );

	/// <summary>The backdrop's edges in the light theme.</summary>
	[Property] public Color BackdropEdgeLight { get; set; } = new Color( 0.74f, 0.74f, 0.76f );

	/// <summary>How wide the backdrop's glow round your character is (1 − cos of its angle: 0.18 is about 35°).</summary>
	[Property, Range( 0.02f, 1f )] public float BackdropRadius { get; set; } = 0.18f;

	/// <summary>The horizon's glow behind your character in the dark theme (linear, times the rim's colour).</summary>
	[Property, Range( 0f, 1f )] public float HorizonDark { get; set; } = 0.04f;

	/// <summary>The horizon's glow in the light theme (it brightens the light backdrop).</summary>
	[Property, Range( 0f, 1f )] public float HorizonLight { get; set; } = 0.12f;

	/// <summary>Where the horizon's glow sits: the sine of its angle over (+) or under (−) level.</summary>
	[Property, Range( -0.5f, 0.5f )] public float HorizonHeight { get; set; } = -0.01f;

	/// <summary>How thin the horizon's glow is (higher is thinner).</summary>
	[Property, Range( 1f, 100f )] public float HorizonSharpness { get; set; } = 16f;

	/// <summary>How tightly the horizon's glow gathers behind your character (a power of how directly it lies behind him; higher is narrower).</summary>
	[Property, Range( 1f, 64f )] public float HorizonFocus { get; set; } = 24f;

	/// <summary>How much the light theme's backdrop and pool take the key's colour (0 none, 1 all).</summary>
	[Property, Range( 0f, 1f )] public float LightTint { get; set; } = 0.25f;

	/// <summary>The backdrop shell's radius round your character, in inches (beyond the haze, inside the camera's reach).</summary>
	[Property, Range( 500f, 20000f )] public float ShellRadius { get; set; } = 3000f;

	/// <summary>The floor's width, in inches.</summary>
	[Property, Range( 500f, 20000f )] public float FloorSize { get; set; } = 5600f;
}
