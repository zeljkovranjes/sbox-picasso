/// <summary>
/// The shared library of built-in presets, every one a different material or motion (pick its colours yourself): the
/// same list wherever items are skinned (weapons, cosmetics) and for anything else that takes finishes. Each is code, so
/// "Edit code" forks it into your own.
/// - Finishes (beside the stock Gold, Silver, Chrome, Copper, Bronze, Gloss, Clay, Matte black): Satin metal, Cast iron,
///   Candy, Ceramic, Neon, Glass.
/// - Skins, one per pattern: Carbon fibre, Camo, Tiger stripe, Hazard stripes, Checker, Polka dots, Wood grain, Marble,
///   Brushed steel, Gradient; one per motion: Colour wheel, Clan tag rain, Clan tag cycle, Scanner, Pulse, Breathing
///   glow, Shimmer, Palette fade. No two share a motion, and none takes an effect preset's name ("Rainbow" is an effect).
/// </summary>
public sealed class PicassoItemPresets
{
	PicassoItemFinishSource _finishCode = new PicassoItemFinishSource();
	PicassoItemSkinSource _skinCode = new PicassoItemSkinSource();
	List<PicassoItemPreset> _all = new List<PicassoItemPreset>();

	public PicassoItemPresets()
	{
		Finish( "Satin metal", "metal with a soft brushed sheen, between mirror and matte", PicassoItemFinish.Shiny, "#c9ccd1", 1f, 0.45f, 0f );
		Finish( "Cast iron", "rough raw metal that barely reflects", PicassoItemFinish.Shiny, "#4a4b4e", 0.85f, 0.9f, 0f );
		Finish( "Candy", "deep glossy colour over metal flake", PicassoItemFinish.Shiny, "#c0102a", 0.6f, 0.08f, 0f );
		Finish( "Ceramic", "glazed: bright clean highlights, no metal", PicassoItemFinish.Plain, "#f1eee8", 0f, 0.12f, 0f );
		Finish( "Neon", "lights itself in its colour", PicassoItemFinish.Plain, "#39ff88", 0f, 0.6f, 1f );
		Finish( "Glass", "see-through, glossy", PicassoItemFinish.Glass, "#bfe6ff", 0f, 0.05f, 0f );

		Skin( "Carbon fibre", "woven carbon under a clear coat", "Gloss", "Carbon", "#3a3a3a", "#0b0b0b", "", 0f, 0 );
		Skin( "Camo", "woodland blotches in two colours", "Clay", "Camo", "#4b5a33", "#2a2a1f", "", 0f, 0 );
		Skin( "Tiger stripe", "torn diagonal stripes", "Clay", "Tiger", "#d9822b", "#1a1410", "", 0f, 0 );
		Skin( "Hazard stripes", "sharp diagonal warning stripes", "Gloss", "Stripes", "#f2c200", "#151515", "", 0f, 0 );
		Skin( "Checker", "a racing chequer", "Gloss", "Checker", "#f4f4f4", "#111111", "", 0f, 0 );
		Skin( "Polka dots", "round dots on a plain ground", "Gloss", "Dots", "#e11103", "#f8ebd4", "", 0f, 0 );
		Skin( "Wood grain", "rings and grain of cut timber", "Clay", "Wood", "#9a6a3c", "#5a3a1e", "", 0f, 0 );
		Skin( "Marble", "stone with thin dark veins", "Ceramic", "Marble", "#ece9e2", "#4b4b52", "", 0f, 0 );
		Skin( "Brushed steel", "fine streaks of brushed metal", "Satin metal", "Brushed", "#d0d3d8", "#8a8d93", "", 0f, 0 );
		Skin( "Gradient", "one colour fading into another", "Gloss", "Gradient", "#295fc4", "#e11103", "", 0f, 0 );

		Skin( "Colour wheel", "the colour wheel flowing along it", "", "", "", "", "Rainbow", 1f, 0 );
		Skin( "Clan tag rain", "World at War's rain: the palette scrolling band by band", "", "", "", "", "Rain", 1f, 0 );
		Skin( "Clan tag cycle", "World at War's cycl: a colour wiping across the bands", "", "", "", "", "Cycl", 1f, 0 );
		Skin( "Scanner", "World at War's cyln: a red eye sweeping back and forth", "", "", "", "", "Cyln", 1f, 0 );
		Skin( "Pulse", "brightening in a colour once a second", "", "", "", "", "Pulse", 1f, 0 );
		Skin( "Breathing glow", "lit from within, breathing", "", "", "", "", "Glow", 1f, 0 );
		Skin( "Shimmer", "a sheen sweeping from back to front", "Gold", "", "", "", "Shimmer", 1f, 0 );
		Skin( "Palette fade", "each colour in turn, fading into the next", "", "", "", "", "Palette", 1f, 0 );
	}

	/// <summary>Every preset, finishes first.</summary>
	public List<PicassoItemPreset> All => _all;

	/// <summary>The preset called <paramref name="name"/>, or null.</summary>
	public PicassoItemPreset Find( string name )
	{
		foreach ( var preset in _all )
			if ( preset.Name == name ) return preset;
		return null;
	}

	/// <summary>The presets of <paramref name="kind"/> ("" for every kind) whose name or description has <paramref name="search"/>.</summary>
	public List<PicassoItemPreset> Matching( string kind, string search )
	{
		var found = new List<PicassoItemPreset>();
		var words = (search ?? "").Trim();
		foreach ( var preset in _all )
		{
			if ( kind != "" && preset.Kind != kind ) continue;
			if ( words != "" && preset.Name.IndexOf( words, System.StringComparison.OrdinalIgnoreCase ) < 0
				&& preset.About.IndexOf( words, System.StringComparison.OrdinalIgnoreCase ) < 0 ) continue;
			found.Add( preset );
		}
		return found;
	}

	void Finish( string name, string about, string basis, string colour, float metalness, float roughness, float glow )
	{
		var finish = new PicassoItemFinish();
		finish.Base = basis;
		finish.Colour = colour;
		finish.Metalness = metalness;
		finish.Roughness = roughness;
		finish.Glow = glow;

		var preset = new PicassoItemPreset();
		preset.Name = name;
		preset.Kind = PicassoItemPreset.FinishKind;
		preset.About = about;
		preset.Source = _finishCode.Write( finish );
		_all.Add( preset );
	}

	void Skin( string name, string about, string finish, string pattern, string colour, string patternColour, string motion, float speed, int bands )
	{
		var look = new PicassoItemLook();
		var whole = look.Whole;
		whole.Finish = finish;
		whole.Pattern = pattern;
		whole.Colour = colour;
		whole.PatternColour = patternColour;
		whole.Motion = motion;
		whole.Speed = motion != "" && speed != 1f ? speed : 0f;
		whole.Bands = bands;

		var preset = new PicassoItemPreset();
		preset.Name = name;
		preset.Kind = PicassoItemPreset.SkinKind;
		preset.About = about;
		preset.Animated = motion != "";
		preset.Source = _skinCode.Write( look );
		_all.Add( preset );
	}
}
