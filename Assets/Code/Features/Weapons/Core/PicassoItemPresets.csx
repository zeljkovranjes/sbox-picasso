/// <summary>
/// The shared library of built-in presets: the same list wherever items are skinned (weapons, cosmetics) and for anything
/// else that takes finishes. Each is code, so "Edit code" forks it into your own. Four categories (<see cref="Categories"/>):
/// - Finishes (beside the stock Gold, Silver, Chrome, Copper, Bronze, Gloss, Clay, Matte black): materials, each unlike
///   the others.
/// - Patterns: a pattern over a finish, some scaled (PatternScale) or scrolling (PatternScroll).
/// - Motion: colours running along the item (Skin.Motion), with their own speed, bands and palette.
/// - Scripted (<see cref="PicassoItemPresetScripts"/>): skins with a script that runs while the item is held, written to be
///   read and forked.
/// Names are unique, and none takes an effect preset's name ("Rainbow" and "Heartbeat" are effects).
/// </summary>
public sealed class PicassoItemPresets
{
	PicassoItemFinishSource _finishCode = new PicassoItemFinishSource();
	PicassoItemSkinSource _skinCode = new PicassoItemSkinSource();
	List<PicassoItemPreset> _all = new List<PicassoItemPreset>();
	List<string> _categories = new List<string> { PicassoItemPreset.FinishCategory, PicassoItemPreset.PatternCategory, PicassoItemPreset.MotionCategory, PicassoItemPreset.ScriptCategory };

	public PicassoItemPresets()
	{
		Finish( "Satin metal", "metal with a soft brushed sheen, between mirror and matte", PicassoItemFinish.Shiny, "#c9ccd1", 1f, 0.45f, 0f );
		Finish( "Cast iron", "rough raw metal that barely reflects", PicassoItemFinish.Shiny, "#4a4b4e", 0.85f, 0.9f, 0f );
		Finish( "Candy", "deep glossy colour over metal flake", PicassoItemFinish.Shiny, "#c0102a", 0.6f, 0.08f, 0f );
		Finish( "Ceramic", "glazed: bright clean highlights, no metal", PicassoItemFinish.Plain, "#f1eee8", 0f, 0.12f, 0f );
		Finish( "Neon", "lights itself in its colour", PicassoItemFinish.Plain, "#39ff88", 0f, 0.6f, 1f );
		Finish( "Glass", "see-through, glossy", PicassoItemFinish.Glass, "#bfe6ff", 0f, 0.05f, 0f );
		Finish( "Gunmetal", "dark blued steel with a low sheen", PicassoItemFinish.Shiny, "#2c2f34", 0.9f, 0.35f, 0f );
		Finish( "Rose gold", "warm pink metal, polished", PicassoItemFinish.Shiny, "#e7a48f", 1f, 0.22f, 0f );
		Finish( "Anodised blue", "coloured aluminium, satin smooth", PicassoItemFinish.Shiny, "#1f5fd6", 0.85f, 0.32f, 0f );
		Finish( "Pearl", "soft white with a faint lustre", PicassoItemFinish.Plain, "#f3eee6", 0.15f, 0.18f, 0f );
		Finish( "Obsidian", "black volcanic glass, mirror smooth", PicassoItemFinish.Plain, "#0c0c10", 0f, 0.03f, 0f );

		Pattern( "Carbon fibre", "woven carbon under a clear coat", "Gloss", "Carbon", "#3a3a3a", "#0b0b0b", 0f, 0f );
		Pattern( "Wide weave", "carbon woven twice as coarse", "Gloss", "Carbon", "#262626", "#0a0a0a", 0.5f, 0f );
		Pattern( "Camo", "woodland blotches in two colours", "Clay", "Camo", "#4b5a33", "#2a2a1f", 0f, 0f );
		Pattern( "Arctic camo", "snow and ice grey blotches, small", "Clay", "Camo", "#e9eef2", "#8a9aa8", 1.5f, 0f );
		Pattern( "Desert camo", "sand and earth blotches", "Clay", "Camo", "#c8a66e", "#7a5b36", 0f, 0f );
		Pattern( "Tiger stripe", "torn diagonal stripes", "Clay", "Tiger", "#d9822b", "#1a1410", 0f, 0f );
		Pattern( "Gold tiger", "black tiger stripes over gold", "Gold", "Tiger", "#e8b33a", "#141008", 0f, 0f );
		Pattern( "Zebra", "tight black and white stripes", "Gloss", "Tiger", "#f4f4f4", "#101010", 1.5f, 0f );
		Pattern( "Hazard stripes", "sharp diagonal warning stripes", "Gloss", "Stripes", "#f2c200", "#151515", 0f, 0f );
		Pattern( "Pinstripe", "fine light lines on navy", "Gloss", "Stripes", "#1b2340", "#c9ccd6", 4f, 0f );
		Pattern( "Barber pole", "red and white stripes that keep rolling", "Gloss", "Stripes", "#f4f4f4", "#d0202a", 0f, 1f );
		Pattern( "Checker", "a racing chequer", "Gloss", "Checker", "#f4f4f4", "#111111", 0f, 0f );
		Pattern( "Fine checker", "a tiny chequer, grey at a distance", "Gloss", "Checker", "#202020", "#d0d0d0", 4f, 0f );
		Pattern( "Polka dots", "round dots on a plain ground", "Gloss", "Dots", "#e11103", "#f8ebd4", 0f, 0f );
		Pattern( "Pop dots", "big yellow dots on black", "Gloss", "Dots", "#111111", "#ffd400", 0.5f, 0f );
		Pattern( "Wood grain", "rings and grain of cut timber", "Clay", "Wood", "#9a6a3c", "#5a3a1e", 0f, 0f );
		Pattern( "Rosewood", "dark red timber", "Clay", "Wood", "#6b2a1d", "#3a120b", 0f, 0f );
		Pattern( "Marble", "stone with thin dark veins", "Ceramic", "Marble", "#ece9e2", "#4b4b52", 0f, 0f );
		Pattern( "Ink marble", "black stone with white veins", "Ceramic", "Marble", "#141416", "#e8e6e1", 0f, 0f );
		Pattern( "Brushed steel", "fine streaks of brushed metal", "Satin metal", "Brushed", "#d0d3d8", "#8a8d93", 0f, 0f );
		Pattern( "Gradient", "one colour fading into another", "Gloss", "Gradient", "#295fc4", "#e11103", 0f, 0f );

		Moving( "Colour wheel", "the colour wheel flowing along it", "", "", "", "Rainbow", 1f, 0, "" );
		Moving( "Slow spectrum", "four wide bands of colour drifting slowly", "Gloss", "", "", "Rainbow", 0.25f, 4, "" );
		Moving( "Rainbow tiles", "the colour wheel under a black chequer", "Gloss", "Checker", "#111111", "Rainbow", 0.5f, 16, "" );
		Moving( "Clan tag rain", "World at War's rain: the palette scrolling band by band", "", "", "", "Rain", 1f, 0, "" );
		Moving( "Ocean rain", "blues of the sea raining along it", "Gloss", "", "", "Rain", 1f, 12, "#003b6f #0077b6 #00b4d8 #90e0ef" );
		Moving( "Clan tag cycle", "World at War's cycl: a colour wiping across the bands", "", "", "", "Cycl", 1f, 0, "" );
		Moving( "Neon cycle", "fast cyan and pink wipes over many bands", "Gloss", "", "", "Cycl", 2f, 24, "#00ffd5 #ff00c8" );
		Moving( "Scanner", "World at War's cyln: a red eye sweeping back and forth", "", "", "", "Cyln", 1f, 0, "" );
		Moving( "Pulse", "brightening in a colour once a second", "", "", "", "Pulse", 1f, 0, "" );
		Moving( "Gold pulse", "gold that flares slowly", "Gold", "", "", "Pulse", 0.75f, 0, "#ffcc33" );
		Moving( "Breathing glow", "lit from within, breathing", "", "", "", "Glow", 1f, 0, "" );
		Moving( "Shimmer", "a sheen sweeping from back to front", "Gold", "", "", "Shimmer", 1f, 0, "" );
		Moving( "Ice shimmer", "a cold blue sheen over chrome", "Chrome", "", "", "Shimmer", 1f, 0, "#bfe6ff" );
		Moving( "Palette fade", "each colour in turn, fading into the next", "", "", "", "Palette", 1f, 0, "" );
		Moving( "Sunset fade", "orange, pink and violet fading round", "Gloss", "", "", "Palette", 0.5f, 0, "#ff5e3a #ff2a68 #7a2cff" );

		PicassoItemPresetScripts.AddTo( _all );
	}

	/// <summary>Every preset: finishes, then patterns, motion and scripted skins.</summary>
	public List<PicassoItemPreset> All => _all;

	/// <summary>The categories in the order the gallery offers them: finish, pattern, motion, script (<see cref="PicassoItemPreset.CategoryTitle"/>).</summary>
	public List<string> Categories => _categories;

	/// <summary>The presets in <paramref name="category"/>, in library order.</summary>
	public List<PicassoItemPreset> InCategory( string category )
	{
		var found = new List<PicassoItemPreset>();
		foreach ( var preset in _all )
			if ( preset.Category == category ) found.Add( preset );
		return found;
	}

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
		preset.Category = PicassoItemPreset.FinishCategory;
		preset.About = about;
		preset.Source = _finishCode.Write( finish );
		_all.Add( preset );
	}

	// A pattern over a finish; scale 0 for the pattern's own, scroll 0 for still
	void Pattern( string name, string about, string finish, string pattern, string colour, string patternColour, float scale, float scroll )
	{
		var look = new PicassoItemLook();
		var whole = look.Whole;
		whole.Finish = finish;
		whole.Pattern = pattern;
		whole.Colour = colour;
		whole.PatternColour = patternColour;
		whole.PatternScale = scale;
		whole.PatternScroll = scroll;
		Add( name, about, PicassoItemPreset.PatternCategory, scroll != 0f, look );
	}

	// Colours running along the item: speed 1 for the motion's own pace, bands 0 and palette "" for its own
	void Moving( string name, string about, string finish, string pattern, string patternColour, string motion, float speed, int bands, string palette )
	{
		var look = new PicassoItemLook();
		var whole = look.Whole;
		whole.Finish = finish;
		whole.Pattern = pattern;
		whole.PatternColour = patternColour;
		whole.Motion = motion;
		whole.Speed = speed != 1f ? speed : 0f;
		whole.Bands = bands;
		whole.Palette = palette;
		Add( name, about, PicassoItemPreset.MotionCategory, true, look );
	}

	void Add( string name, string about, string category, bool animated, PicassoItemLook look )
	{
		var preset = new PicassoItemPreset();
		preset.Name = name;
		preset.Kind = PicassoItemPreset.SkinKind;
		preset.Category = category;
		preset.About = about;
		preset.Animated = animated;
		preset.Source = _skinCode.Write( look );
		_all.Add( preset );
	}
}
