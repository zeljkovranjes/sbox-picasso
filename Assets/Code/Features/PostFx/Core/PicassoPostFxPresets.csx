/// <summary>
/// Ready-made looks (<see cref="PicassoPostFxSystem.UsePreset"/>), first the plain grades, then the picture styles.
/// "Natural" is the picture as it is. <see cref="Make"/> builds a fresh copy each time, so editing a look never
/// changes a preset. Engine-free.
/// </summary>
public static class PicassoPostFxPresets
{
	public const string Natural = "Natural";

	/// <summary>Every preset's name, in the order to show them.</summary>
	public static List<string> Names()
	{
		return new List<string>
		{
			Natural, "Vivid", "Crisp", "Cinematic", "Warm film", "Cold", "Faded",
			"Noir", "Red noir", "Toon", "Oil paint", "Sketch", "Pixel art", "Retro TV", "Night vision", "Thermal",
			"Glitch", "Miniature", "Dream"
		};
	}

	/// <summary>One sentence on a preset (a card's or a tooltip's line).</summary>
	public static string Summary( string name )
	{
		switch ( name )
		{
			case "Natural": return "The picture as the game draws it.";
			case "Vivid": return "Richer colour and a little more punch.";
			case "Crisp": return "Sharper detail and clean colour.";
			case "Cinematic": return "Teal shadows, warm highlights and dark corners, like a film poster.";
			case "Warm film": return "Golden light, soft blacks and grain, like an old photograph.";
			case "Cold": return "Blue light and quieter colour, like a winter morning.";
			case "Faded": return "Soft, washed out and gentle.";
			case "Red noir": return "Black and white, with the reds left in colour.";
		}
		var style = PicassoPostFxStyles.Find( name );
		return style > 0 ? PicassoPostFxStyles.Summary( style ) : "";
	}

	/// <summary>A new look made as the preset says; null for an unknown name.</summary>
	public static PicassoPostFxLook Make( string name )
	{
		var look = new PicassoPostFxLook();
		switch ( name )
		{
			case "Natural":
				return look;
			case "Vivid":
				return Grade( look, 0f, 0.15f, 0.1f, 0.45f, 0.05f, 0f, 0f, 0f, 0.1f, 0f, 0.25f, 0f );
			case "Crisp":
				return Grade( look, 0f, 0.1f, 0f, 0.2f, 0f, 0f, 0f, 0f, 0f, 0f, 0.6f, 0f );
			case "Cinematic":
				return Grade( look, 0f, 0.25f, -0.1f, 0.1f, 0f, 0f, 0.6f, 0.1f, 0.35f, 0.15f, 0.2f, 0f );
			case "Warm film":
				return Grade( look, 0f, 0.1f, -0.1f, 0f, 0.6f, 0.05f, 0f, 0.35f, 0.3f, 0.35f, 0f, 0f );
			case "Cold":
				return Grade( look, 0f, 0.15f, -0.15f, 0f, -0.4f, 0f, 0f, 0.05f, 0.2f, 0f, 0.1f, 0f );
			case "Faded":
				return Grade( look, 0.1f, -0.2f, -0.25f, 0f, 0.1f, 0f, 0f, 0.6f, 0f, 0.1f, 0f, 0f );
			case "Noir":
				return Styled( Grade( look, 0f, 0.2f, 0f, 0f, 0f, 0f, 0f, 0f, 0.45f, 0.35f, 0.2f, 0f ), PicassoPostFxStyles.Noir, 1f, 0f );
			case "Red noir":
				return Styled( Grade( look, 0f, 0.2f, 0f, 0f, 0f, 0f, 0f, 0f, 0.45f, 0.3f, 0.2f, 0f ), PicassoPostFxStyles.Noir, 1f, 1f );
			case "Toon":
				return Styled( Grade( look, 0f, 0f, 0f, 0.25f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f ), PicassoPostFxStyles.Toon, 1f, 0.4f );
			case "Oil paint":
				return Styled( Grade( look, 0f, 0.1f, 0f, 0.2f, 0.05f, 0f, 0f, 0f, 0.2f, 0f, 0f, 0f ), PicassoPostFxStyles.OilPaint, 1f, 0.5f );
			case "Sketch":
				return Styled( look, PicassoPostFxStyles.Sketch, 1f, 0.4f );
			case "Pixel art":
				return Styled( Grade( look, 0f, 0.1f, 0f, 0.3f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f ), PicassoPostFxStyles.PixelArt, 1f, 0.3f );
			case "Retro TV":
				return Styled( Grade( look, 0.2f, 0.1f, 0f, 0.1f, 0f, 0f, 0f, 0f, 0.2f, 0.15f, 0f, 0.4f ), PicassoPostFxStyles.RetroTv, 1f, 0.4f );
			case "Night vision":
				return Styled( Grade( look, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0.25f, 0f, 0f ), PicassoPostFxStyles.NightVision, 1f, 0.7f );
			case "Thermal":
				return Styled( look, PicassoPostFxStyles.Thermal, 1f, 0.5f );
			case "Glitch":
				return Styled( Grade( look, 0f, 0.1f, 0f, 0.2f, 0f, 0f, 0f, 0f, 0f, 0.1f, 0f, 0.5f ), PicassoPostFxStyles.Glitch, 0.8f, 0.5f );
			case "Miniature":
				return Styled( Grade( look, 0.1f, 0.1f, 0f, 0.3f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f ), PicassoPostFxStyles.Miniature, 1f, 0.5f );
			case "Dream":
				return Styled( Grade( look, 0.1f, 0f, 0f, 0f, 0.1f, 0f, 0f, 0.2f, 0f, 0f, 0f, 0f ), PicassoPostFxStyles.Dream, 1f, 0.5f );
		}
		return null;
	}

	/// <summary>The name of the preset <paramref name="look"/> matches; "" when it matches none (a custom look).</summary>
	public static string NameOf( PicassoPostFxLook look )
	{
		if ( look is null ) return "";
		foreach ( var name in Names() )
		{
			if ( look.SameAs( Make( name ) ) ) return name;
		}
		return "";
	}

	/// <summary>The preset a name means, any case and spacing ("warm film", "WarmFilm"); "" when none does.</summary>
	public static string Find( string text )
	{
		var key = PicassoPostFxLook.Key( text );
		if ( key == "" ) return "";
		foreach ( var name in Names() )
		{
			if ( PicassoPostFxLook.Key( name ) == key ) return name;
		}
		if ( key == "off" || key == "none" || key == "plain" ) return Natural;
		return "";
	}

	static PicassoPostFxLook Grade( PicassoPostFxLook look, float exposure, float contrast, float saturation, float vibrance, float warmth, float tint, float splitTone, float fade, float vignette, float grain, float sharpen, float fringe )
	{
		look.Exposure = exposure;
		look.Contrast = contrast;
		look.Saturation = saturation;
		look.Vibrance = vibrance;
		look.Warmth = warmth;
		look.Tint = tint;
		look.SplitTone = splitTone;
		look.Fade = fade;
		look.Vignette = vignette;
		look.Grain = grain;
		look.Sharpen = sharpen;
		look.Fringe = fringe;
		return look;
	}

	static PicassoPostFxLook Styled( PicassoPostFxLook look, int style, float amount, float size )
	{
		look.Style = style;
		look.StyleAmount = amount;
		look.StyleSize = size;
		return look;
	}
}
