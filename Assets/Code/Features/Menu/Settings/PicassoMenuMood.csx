/// <summary>
/// One section's mood (<see cref="PicassoMenuMoodSettings"/>): the colours of the studio's three lights, which also tint
/// the backdrop (the key's colour glows behind your character, the rim's along the horizon, the key's in the pool at
/// his feet), and the menu's accent in each theme. Colours are plain tints: brightness comes from
/// <see cref="PicassoMenuLightSettings"/>.
/// </summary>
public sealed class PicassoMenuMood
{
	/// <summary>The key light's colour, from the front side.</summary>
	[Property] public Color Key { get; set; } = new Color( 1f, 0.9f, 0.78f );

	/// <summary>The rim light's colour, along the silhouette and the horizon.</summary>
	[Property] public Color Rim { get; set; } = new Color( 0.78f, 0.86f, 1f );

	/// <summary>The fill's colour, from below.</summary>
	[Property] public Color Fill { get; set; } = new Color( 0.62f, 0.68f, 0.85f );

	/// <summary>The UI accent in the dark theme (marks, fills, focus, selection): at least 4.5:1 on the dark glass.</summary>
	[Property] public Color Accent { get; set; } = new Color( 1f, 1f, 1f );

	/// <summary>The UI accent in the light theme: at least 4.5:1 on the light glass.</summary>
	[Property] public Color AccentLight { get; set; } = new Color( 0f, 0f, 0f );

	/// <summary>A mood of these colours.</summary>
	public static PicassoMenuMood Of( Color key, Color rim, Color fill, Color accent, Color accentLight )
	{
		var mood = new PicassoMenuMood();
		mood.Key = key;
		mood.Rim = rim;
		mood.Fill = fill;
		mood.Accent = accent;
		mood.AccentLight = accentLight;
		return mood;
	}
}
