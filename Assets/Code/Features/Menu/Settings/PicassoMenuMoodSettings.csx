/// <summary>
/// Each section's mood (<see cref="PicassoMoodSystem"/>): warm for Paint and the Dresser, a soft lilac for Customize,
/// electric cyan for Effects, steel for Weapons, periwinkle for the View model, a neutral gallery white for the
/// Workshop, a cool green for the Server, a warm dressing-room white for Models, and a warm-white key against a cool
/// rim with nothing picked. A change eases
/// over <see cref="EaseSeconds"/>. The accents are repeated as `$mood-*` in Core/Controls/PicassoMood.scss: keep both
/// in step.
/// </summary>
public sealed class PicassoMenuMoodSettings
{
	/// <summary>How long a change of mood takes, in seconds.</summary>
	[Property, Range( 0f, 2f )] public float EaseSeconds { get; set; } = 0.4f;

	/// <summary>Nothing picked: warm-white key, cool rim. Accent white / black.</summary>
	[Property] public PicassoMenuMood Home { get; set; } = PicassoMenuMood.Of( new Color( 1f, 0.9f, 0.78f ), new Color( 0.78f, 0.86f, 1f ), new Color( 0.62f, 0.68f, 0.85f ), new Color( 1f, 1f, 1f ), new Color( 0f, 0f, 0f ) );

	/// <summary>Paint: warm amber. Accent #FFA45C / #A64B00.</summary>
	[Property] public PicassoMenuMood Paint { get; set; } = PicassoMenuMood.Of( new Color( 1f, 0.8f, 0.58f ), new Color( 1f, 0.82f, 0.62f ), new Color( 0.75f, 0.58f, 0.5f ), new Color( 1f, 0.643f, 0.361f ), new Color( 0.651f, 0.294f, 0f ) );

	/// <summary>Dresser: warm rose. Accent #FF9A8B / #A63D55.</summary>
	[Property] public PicassoMenuMood Dresser { get; set; } = PicassoMenuMood.Of( new Color( 1f, 0.84f, 0.72f ), new Color( 1f, 0.74f, 0.78f ), new Color( 0.75f, 0.6f, 0.66f ), new Color( 1f, 0.604f, 0.545f ), new Color( 0.651f, 0.239f, 0.333f ) );

	/// <summary>Customize: soft lilac. Accent #C8B4FF / #6B4FC4.</summary>
	[Property] public PicassoMenuMood Customize { get; set; } = PicassoMenuMood.Of( new Color( 1f, 0.9f, 0.82f ), new Color( 0.82f, 0.78f, 1f ), new Color( 0.66f, 0.64f, 0.8f ), new Color( 0.784f, 0.706f, 1f ), new Color( 0.42f, 0.31f, 0.769f ) );

	/// <summary>Effects: electric cyan. Accent #33E6FF / #00788A.</summary>
	[Property] public PicassoMenuMood Effects { get; set; } = PicassoMenuMood.Of( new Color( 0.78f, 0.95f, 1f ), new Color( 0.15f, 0.92f, 1f ), new Color( 0.25f, 0.5f, 0.75f ), new Color( 0.2f, 0.902f, 1f ), new Color( 0f, 0.471f, 0.541f ) );

	/// <summary>Weapons: steel. Accent #A9C3DA / #3D5A73.</summary>
	[Property] public PicassoMenuMood Weapons { get; set; } = PicassoMenuMood.Of( new Color( 0.9f, 0.93f, 1f ), new Color( 0.72f, 0.82f, 0.95f ), new Color( 0.5f, 0.56f, 0.64f ), new Color( 0.663f, 0.765f, 0.855f ), new Color( 0.239f, 0.353f, 0.451f ) );

	/// <summary>View model: periwinkle. Accent #9FB2FF / #3F55B5.</summary>
	[Property] public PicassoMenuMood ViewModel { get; set; } = PicassoMenuMood.Of( new Color( 0.9f, 0.92f, 1f ), new Color( 0.68f, 0.74f, 1f ), new Color( 0.5f, 0.55f, 0.75f ), new Color( 0.624f, 0.698f, 1f ), new Color( 0.247f, 0.333f, 0.71f ) );

	/// <summary>Workshop: a neutral gallery. Accent #EDEDED / #1A1A1A.</summary>
	[Property] public PicassoMenuMood Workshop { get; set; } = PicassoMenuMood.Of( new Color( 1f, 0.97f, 0.94f ), new Color( 0.95f, 0.96f, 1f ), new Color( 0.72f, 0.72f, 0.74f ), new Color( 0.929f, 0.929f, 0.929f ), new Color( 0.102f, 0.102f, 0.102f ) );

	/// <summary>Server: cool green. Accent #6FE3A1 / #1E7A4A.</summary>
	[Property] public PicassoMenuMood Server { get; set; } = PicassoMenuMood.Of( new Color( 0.88f, 1f, 0.93f ), new Color( 0.55f, 1f, 0.78f ), new Color( 0.42f, 0.6f, 0.55f ), new Color( 0.435f, 0.89f, 0.631f ), new Color( 0.118f, 0.478f, 0.29f ) );

	/// <summary>Models (the player model selector): a warm dressing-room white. Accent #F3E6CF / #7A5A2E.</summary>
	[Property] public PicassoMenuMood Models { get; set; } = PicassoMenuMood.Of( new Color( 1f, 0.92f, 0.8f ), new Color( 1f, 0.95f, 0.88f ), new Color( 0.75f, 0.68f, 0.6f ), new Color( 0.953f, 0.902f, 0.812f ), new Color( 0.478f, 0.353f, 0.18f ) );

	/// <summary>The mood of a section ("paint" …); <see cref="Home"/> for "home" or anything unknown.</summary>
	public PicassoMenuMood For( string name )
	{
		switch ( name )
		{
			case "paint": return Paint;
			case "dresser": return Dresser;
			case "customize": return Customize;
			case "effects": return Effects;
			case "weapons": return Weapons;
			case "viewmodel": return ViewModel;
			case "workshop": return Workshop;
			case "server": return Server;
			case "models": return Models;
		}
		return Home;
	}
}
